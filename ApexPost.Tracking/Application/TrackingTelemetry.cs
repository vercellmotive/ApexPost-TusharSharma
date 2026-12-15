using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace ApexPost.Tracking.Application;

/// <summary>
/// Week 6 (A5): the custom span and metrics of the tracking service. They use only System.Diagnostics, so this project
/// does not depend on OpenTelemetry: the host decides where they go (ApexPost.Observability exports every "ApexPost.*"
/// source and meter). Tags carry counts and the tracking number only: never a courier's or recipient's details.
/// </summary>
public static class TrackingTelemetry
{
    public const string Name = "ApexPost.Tracking";

    public static readonly ActivitySource Source = new(Name, "1.0");

    private static readonly Meter Meter = new(Name, "1.0");

    /// <summary>Scans in uploads, by outcome: accepted, duplicate or rejected.</summary>
    public static readonly Counter<long> ScansProcessed =
        Meter.CreateCounter<long>("apexpost.scans.processed", unit: "{scan}", description: "Scans received in uploads, by outcome.");

    /// <summary>How many scans each upload carried.</summary>
    public static readonly Histogram<int> UploadBatchSize =
        Meter.CreateHistogram<int>("apexpost.scans.upload.batch_size", unit: "{scan}", description: "Scans per upload batch.");

    internal static void RecordUpload(Activity? activity, int batchSize, ScanUploadOutcome outcome)
    {
        UploadBatchSize.Record(batchSize);
        ScansProcessed.Add(outcome.Accepted, new KeyValuePair<string, object?>("outcome", "accepted"));
        ScansProcessed.Add(outcome.DuplicatesSkipped, new KeyValuePair<string, object?>("outcome", "duplicate"));
        ScansProcessed.Add(outcome.Rejected, new KeyValuePair<string, object?>("outcome", "rejected"));
        activity?.SetTag("apexpost.scans.accepted", outcome.Accepted);
        activity?.SetTag("apexpost.scans.duplicates", outcome.DuplicatesSkipped);
        activity?.SetTag("apexpost.scans.rejected", outcome.Rejected);
    }
}
