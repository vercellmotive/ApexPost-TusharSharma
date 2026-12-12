using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using ApexPost.Testing.Tracking;
using ApexPost.Tracking.Application;
using ApexPost.Tracking.Domain;

namespace ApexPost.UnitTests.Tracking;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TelemetryCollection
{
    // Activity and meter listeners see the whole process, so these tests do not run beside others.
    public const string Name = "Telemetry";
}

/// <summary>A5: the custom span and the custom metrics of a scan upload.</summary>
[Collection(TelemetryCollection.Name)]
public sealed class TrackingTelemetryTests : IDisposable
{
    private const string Tracking = "APX-77777777";
    private readonly InMemoryShipmentStore _store = new();
    private readonly ShipmentService _service;
    private readonly ConcurrentQueue<Activity> _activities = new();
    private readonly ConcurrentQueue<(string Instrument, long Value, string? Outcome)> _measurements = new();
    private readonly ActivityListener _activityListener;
    private readonly MeterListener _meterListener = new();

    public TrackingTelemetryTests()
    {
        _store.Seed(Make.Shipment(Tracking));
        _service = new ShipmentService(_store, new FakeBranches(), TestTime.NewClock());

        _activityListener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == TrackingTelemetry.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = _activities.Enqueue,
        };
        ActivitySource.AddActivityListener(_activityListener);

        _meterListener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == TrackingTelemetry.Name)
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        _meterListener.SetMeasurementEventCallback<long>((instrument, value, tags, _) => Record(instrument, value, tags));
        _meterListener.SetMeasurementEventCallback<int>((instrument, value, tags, _) => Record(instrument, value, tags));
        _meterListener.Start();
    }

    public void Dispose()
    {
        _activityListener.Dispose();
        _meterListener.Dispose();
    }

    private void Record(Instrument instrument, long value, ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        string? outcome = null;
        foreach (var tag in tags)
        {
            if (tag.Key == "outcome")
            {
                outcome = tag.Value as string;
            }
        }

        _measurements.Enqueue((instrument.Name, value, outcome));
    }

    private static IncomingScan Scan(string? scanId = null) => Make.Scan(scanId);

    [Fact]
    public async Task UploadScans_ThreeNewOneRepeatedOneBad_RecordsSpanWithCountsAndNoPersonalData()
    {
        // Arrange
        var repeated = Make.NewScanId();
        IncomingScan[] batch = [Scan(), Scan(), Scan(repeated), Scan(repeated), Scan("not-a-scan-id")];

        // Act
        await _service.UploadScansAsync(Tracking, batch, Make.CourierId);

        // Assert
        var span = Assert.Single(_activities, activity => activity.OperationName == "UploadScans");
        Assert.Equal(Tracking, span.GetTagItem("apexpost.tracking_number"));
        Assert.Equal(5, span.GetTagItem("apexpost.scans.batch_size"));
        Assert.Equal(3, span.GetTagItem("apexpost.scans.accepted"));
        Assert.Equal(1, span.GetTagItem("apexpost.scans.duplicates"));
        Assert.Equal(1, span.GetTagItem("apexpost.scans.rejected"));
        Assert.DoesNotContain(span.TagObjects, tag => tag.Key.Contains("courier", StringComparison.OrdinalIgnoreCase) || tag.Key.Contains("signature", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task UploadScans_Batch_RecordsBatchSizeAndScansByOutcome()
    {
        // Arrange
        IncomingScan[] batch = [Scan(), Scan(), Scan("not-a-scan-id")];

        // Act
        await _service.UploadScansAsync(Tracking, batch, Make.CourierId);

        // Assert
        Assert.Contains(_measurements, measurement => measurement is ("apexpost.scans.upload.batch_size", 3, null));
        Assert.Contains(_measurements, measurement => measurement is ("apexpost.scans.processed", 2, "accepted"));
        Assert.Contains(_measurements, measurement => measurement is ("apexpost.scans.processed", 1, "rejected"));
    }

    [Fact]
    public async Task UploadScans_UnknownShipment_SpanSaysNotFound()
    {
        // Act
        await _service.UploadScansAsync("APX-00000000", [Scan()], Make.CourierId);

        // Assert
        var span = Assert.Single(_activities, activity => activity.OperationName == "UploadScans");
        Assert.Equal("not_found", span.GetTagItem("apexpost.result"));
    }
}
