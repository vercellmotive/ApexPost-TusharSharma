using ApexPost.Observability;
using Serilog.Events;
using Serilog.Parsing;

namespace ApexPost.UnitTests.Observability;

/// <summary>
/// A5: <see cref="SensitiveDataMaskingEnricher"/> on log events built by hand, so every shape of value a sink can
/// receive is covered: structures, sequences and dictionaries, nested, changed and unchanged.
/// </summary>
public sealed class SensitiveDataEnricherTests
{
    private const string Jwt = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJTVEY5MDEifQ.c2lnbmF0dXJlLXBhcnQ";
    private readonly SensitiveDataMaskingEnricher _enricher = new();

    [Fact]
    public void Enrich_StructureWithSensitiveAndNestedValues_MasksThemAndKeepsTheRest()
    {
        // Arrange
        var structure = new StructureValue(
        [
            new LogEventProperty("TrackingNumber", new ScalarValue("APX-10000001")),
            new LogEventProperty("RecipientName", new ScalarValue("Mia Fictional")),
            new LogEventProperty("Inner", new StructureValue([new LogEventProperty("Note", new ScalarValue("Bearer " + Jwt))])),
        ], "Shipment");
        var logEvent = Event(("Shipment", structure));

        // Act
        _enricher.Enrich(logEvent, null!);

        // Assert
        var result = Assert.IsType<StructureValue>(logEvent.Properties["Shipment"]);
        Assert.Equal("Shipment", result.TypeTag);
        Assert.Equal("APX-10000001", Scalar(result.Properties[0].Value));
        Assert.Equal(SensitiveData.Mask, Scalar(result.Properties[1].Value));
        var inner = Assert.IsType<StructureValue>(result.Properties[2].Value);
        Assert.DoesNotContain(Jwt, Scalar(inner.Properties[0].Value), StringComparison.Ordinal);
    }

    [Fact]
    public void Enrich_SequenceHoldingAToken_ScrubsOnlyThatElement()
    {
        // Arrange
        var logEvent = Event(("Values", new SequenceValue([new ScalarValue("plain"), new ScalarValue("token " + Jwt), new ScalarValue(42)])));

        // Act
        _enricher.Enrich(logEvent, null!);

        // Assert
        var result = Assert.IsType<SequenceValue>(logEvent.Properties["Values"]);
        Assert.Equal("plain", Scalar(result.Elements[0]));
        Assert.Equal("token " + SensitiveData.Mask, Scalar(result.Elements[1]));
        Assert.Equal(42, ((ScalarValue)result.Elements[2]).Value);
    }

    [Fact]
    public void Enrich_DictionaryWithSensitiveKeys_MasksTheirValues()
    {
        // Arrange
        var headers = new DictionaryValue(
        [
            new KeyValuePair<ScalarValue, LogEventPropertyValue>(new ScalarValue("Authorization"), new ScalarValue("Bearer " + Jwt)),
            new KeyValuePair<ScalarValue, LogEventPropertyValue>(new ScalarValue("X-Api-Key"), new ScalarValue("partner-key-value")),
            new KeyValuePair<ScalarValue, LogEventPropertyValue>(new ScalarValue("Accept"), new ScalarValue("application/json")),
            new KeyValuePair<ScalarValue, LogEventPropertyValue>(new ScalarValue(7), new ScalarValue("number key")),
        ]);
        var logEvent = Event(("Headers", headers));

        // Act
        _enricher.Enrich(logEvent, null!);

        // Assert
        var result = Assert.IsType<DictionaryValue>(logEvent.Properties["Headers"]);
        var values = result.Elements.ToDictionary(pair => pair.Key.Value!.ToString()!, pair => Scalar(pair.Value));
        Assert.Equal(SensitiveData.Mask, values["Authorization"]);
        Assert.Equal(SensitiveData.Mask, values["X-Api-Key"]);
        Assert.Equal("application/json", values["Accept"]);
        Assert.Equal("number key", values["7"]);
    }

    [Fact]
    public void Enrich_ValuesWithNothingToMask_AreLeftAsTheSameInstances()
    {
        // Arrange
        var structure = new StructureValue([new LogEventProperty("StaffId", new ScalarValue("STF901"))]);
        var sequence = new SequenceValue([new ScalarValue("B001"), new ScalarValue(3)]);
        var dictionary = new DictionaryValue([new KeyValuePair<ScalarValue, LogEventPropertyValue>(new ScalarValue("Status"), new ScalarValue("Created"))]);
        var scalar = new ScalarValue("APX-10000001");
        var logEvent = Event(("Structure", structure), ("Sequence", sequence), ("Dictionary", dictionary), ("TrackingNumber", scalar));

        // Act
        _enricher.Enrich(logEvent, null!);

        // Assert
        Assert.Same(structure, logEvent.Properties["Structure"]);
        Assert.Same(sequence, logEvent.Properties["Sequence"]);
        Assert.Same(dictionary, logEvent.Properties["Dictionary"]);
        Assert.Same(scalar, logEvent.Properties["TrackingNumber"]);
    }

    [Fact]
    public void Enrich_SensitivePropertyName_IsReplacedWhateverItsValue()
    {
        // Arrange
        var logEvent = Event(("Password", new StructureValue([new LogEventProperty("Length", new ScalarValue(12))])));

        // Act
        _enricher.Enrich(logEvent, null!);

        // Assert
        Assert.Equal(SensitiveData.Mask, Scalar(logEvent.Properties["Password"]));
    }

    [Fact]
    public void Guards_NullArguments_Throw()
    {
        // Arrange
        var policy = new SensitiveDataDestructuringPolicy();
        Action[] calls =
        [
            () => _enricher.Enrich(null!, null!),
            () => SensitiveData.IsSensitiveName(null!),
            () => SensitiveData.ShouldMask("Email", null!),
            () => SensitiveData.Scrub(null!),
            () => policy.TryDestructure(null!, null!, out _),
        ];

        // Act
        var thrown = calls.Select(Record.Exception).ToList();

        // Assert
        Assert.All(thrown, exception => Assert.IsType<ArgumentNullException>(exception));
    }

    private static LogEvent Event(params (string Name, LogEventPropertyValue Value)[] properties) =>
        new(DateTimeOffset.UtcNow, LogEventLevel.Information, exception: null, new MessageTemplateParser().Parse("test"),
            properties.Select(property => new LogEventProperty(property.Name, property.Value)));

    private static string Scalar(LogEventPropertyValue value) => Assert.IsType<ScalarValue>(value).Value?.ToString() ?? string.Empty;
}
