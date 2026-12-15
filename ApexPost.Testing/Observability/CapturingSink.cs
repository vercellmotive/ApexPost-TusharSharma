using System.Collections.Concurrent;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace ApexPost.Testing.Observability;

/// <summary>
/// Keeps every Serilog event, so a test can check what would have reached the console and the file. Register it as an
/// <see cref="ILogEventSink"/> in DI: ApexPost.Observability reads sinks from the container.
/// </summary>
public sealed class CapturingSink : ILogEventSink
{
    public ConcurrentQueue<LogEvent> Events { get; } = new();

    public void Emit(LogEvent logEvent) => Events.Enqueue(logEvent);

    /// <summary>Every event as the rolling file sink writes it (compact JSON): message, properties and exception.</summary>
    public string AllAsJson()
    {
        var formatter = new CompactJsonFormatter();
        using var writer = new StringWriter();
        foreach (var logEvent in Events)
        {
            formatter.Format(logEvent, writer);
        }

        return writer.ToString();
    }
}
