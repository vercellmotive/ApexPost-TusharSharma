using System.Collections.Concurrent;
using System.Reflection;
using System.Text.RegularExpressions;
using Serilog.Core;
using Serilog.Events;

namespace ApexPost.Observability;

/// <summary>
/// What is never logged (OBSERVABILITY.md): secrets (passwords, tokens, API keys, signing keys, connection strings,
/// cookies) and personal data (names, emails, phones, addresses, signature names, notes, document and card numbers).
/// A property is treated as sensitive when its name contains one of these words, whatever its case or separators.
/// Staff ids, courier ids and tracking numbers are not personal data on their own and stay visible, because a log
/// without them cannot be used to diagnose anything.
/// </summary>
public static partial class SensitiveData
{
    /// <summary>What a sensitive value is replaced with.</summary>
    public const string Mask = "***";

    private static readonly string[] Words =
    [
        "password", "passwd", "secret", "token", "apikey", "authorization", "cookie", "signingkey", "connectionstring",
        "recipient", "signature", "email", "phone", "address", "notes", "documentnumber", "cardnumber", "dateofbirth",
    ];

    /// <summary>True when a property with this name must be masked.</summary>
    public static bool IsSensitiveName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var normalised = name.Replace("_", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal);
        return Words.Any(word => normalised.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// True when this property must be masked. One exception to the name rule: an "address" that is an http(s) URL,
    /// such as Kestrel's "Now listening on: {address}", is a server address, not a person's. Street addresses
    /// (RecipientAddress), emails and IP addresses stay masked.
    /// </summary>
    public static bool ShouldMask(string name, LogEventPropertyValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!IsSensitiveName(name))
        {
            return false;
        }

        var serverUrl = string.Equals(name, "address", StringComparison.OrdinalIgnoreCase)
            && value is ScalarValue { Value: string text }
            && Uri.TryCreate(text, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        return !serverUrl;
    }

    /// <summary>Removes bearer tokens and JWTs that ended up inside free text, such as an exception message.</summary>
    public static string Scrub(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return BearerPattern().Replace(JwtPattern().Replace(text, Mask), "Bearer " + Mask);
    }

    [GeneratedRegex(@"eyJ[A-Za-z0-9_-]{5,}\.[A-Za-z0-9_-]{5,}\.[A-Za-z0-9_-]*", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex JwtPattern();

    [GeneratedRegex(@"(?i)\bbearer\s+[A-Za-z0-9._~+/=*-]+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex BearerPattern();
}

/// <summary>
/// Destructuring policy for <c>{@Object}</c>: an object is turned into its properties with every sensitive property
/// replaced by <see cref="SensitiveData.Mask"/>, so the value is never even read. Framework types are left to
/// Serilog's defaults.
/// </summary>
public sealed class SensitiveDataDestructuringPolicy : IDestructuringPolicy
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Properties = new();

    public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, out LogEventPropertyValue result)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(propertyValueFactory);
        var type = value.GetType();
        if (!IsApplicationType(type))
        {
            result = null!;
            return false;
        }

        var properties = Properties.GetOrAdd(type, static candidate => candidate
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
            .ToArray());
        result = new StructureValue(
            properties.Select(property => new LogEventProperty(
                property.Name,
                SensitiveData.IsSensitiveName(property.Name)
                    ? new ScalarValue(SensitiveData.Mask)
                    : propertyValueFactory.CreatePropertyValue(property.GetValue(value), destructureObjects: true))),
            type.IsAnonymousType() ? null : type.Name);
        return true;
    }

    // ApexPost types and anonymous objects; strings, primitives, collections and framework types keep Serilog's handling.
    private static bool IsApplicationType(Type type) =>
        type.IsClass && type != typeof(string) && (type.IsAnonymousType() || type.Namespace?.StartsWith("ApexPost", StringComparison.Ordinal) == true);
}

/// <summary>
/// The last enricher in the pipeline, so it also sees properties added by LogContext, the request logging middleware
/// and other enrichers. It masks every sensitive property, at any depth, and scrubs tokens out of text values.
/// </summary>
public sealed class SensitiveDataMaskingEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        foreach (var (name, value) in logEvent.Properties.ToList())
        {
            var masked = SensitiveData.ShouldMask(name, value) ? new ScalarValue(SensitiveData.Mask) : MaskValue(value);
            if (!ReferenceEquals(masked, value))
            {
                logEvent.AddOrUpdateProperty(new LogEventProperty(name, masked));
            }
        }
    }

    internal static LogEventPropertyValue MaskValue(LogEventPropertyValue value) => value switch
    {
        ScalarValue { Value: string text } when SensitiveData.Scrub(text) is var scrubbed && scrubbed != text => new ScalarValue(scrubbed),
        StructureValue structure => MaskStructure(structure),
        SequenceValue sequence => MaskSequence(sequence),
        DictionaryValue dictionary => MaskDictionary(dictionary),
        _ => value,
    };

    private static LogEventPropertyValue MaskStructure(StructureValue structure)
    {
        var changed = false;
        var properties = structure.Properties.Select(property =>
        {
            var masked = SensitiveData.IsSensitiveName(property.Name) ? new ScalarValue(SensitiveData.Mask) : MaskValue(property.Value);
            changed |= !ReferenceEquals(masked, property.Value);
            return new LogEventProperty(property.Name, masked);
        }).ToList();
        return changed ? new StructureValue(properties, structure.TypeTag) : structure;
    }

    private static LogEventPropertyValue MaskSequence(SequenceValue sequence)
    {
        var elements = sequence.Elements.Select(MaskValue).ToList();
        return elements.Where((element, index) => !ReferenceEquals(element, sequence.Elements[index])).Any() ? new SequenceValue(elements) : sequence;
    }

    private static LogEventPropertyValue MaskDictionary(DictionaryValue dictionary)
    {
        var changed = false;
        var elements = dictionary.Elements.Select(pair =>
        {
            var masked = pair.Key.Value is string key && SensitiveData.IsSensitiveName(key) ? new ScalarValue(SensitiveData.Mask) : MaskValue(pair.Value);
            changed |= !ReferenceEquals(masked, pair.Value);
            return new KeyValuePair<ScalarValue, LogEventPropertyValue>(pair.Key, masked);
        }).ToList();
        return changed ? new DictionaryValue(elements) : dictionary;
    }
}

internal static class TypeExtensions
{
    public static bool IsAnonymousType(this Type type) =>
        type.Name.Contains("AnonymousType", StringComparison.Ordinal) && type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), inherit: false);
}
