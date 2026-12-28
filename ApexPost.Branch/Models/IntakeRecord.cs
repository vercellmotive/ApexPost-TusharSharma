using System.Text.Json.Serialization;

namespace ApexPost.Branch.Models;

[JsonConverter(typeof(JsonStringEnumConverter<ParcelCondition>))]
public enum ParcelCondition
{
    Good,
    Damaged,
    Wet,
    Opened,
}

/// <summary>
/// A parcel received at the counter. It is kept on this device only, because the API has nowhere to put it. PhotoFile is a
/// file name and not a path: the app's folder can move when the app is updated.
/// </summary>
public sealed record IntakeRecord
{
    public required string TrackingNumber { get; init; }

    public required DateTimeOffset ReceivedAt { get; init; }

    public ParcelCondition Condition { get; init; }

    public string? Notes { get; init; }

    public double? Latitude { get; init; }

    public double? Longitude { get; init; }

    public double? AccuracyMetres { get; init; }

    public string? PhotoFile { get; init; }

    public string? ReceivedBy { get; init; }

    [JsonIgnore]
    public string? PhotoPath => PhotoFile is null ? null : Path.Combine(Services.IntakeStore.PhotoFolder, PhotoFile);

    [JsonIgnore]
    public GeoPoint? Place => Latitude is { } latitude && Longitude is { } longitude ? new GeoPoint(latitude, longitude) : null;
}

/// <summary>A place on the map, in degrees.</summary>
public readonly record struct GeoPoint(double Latitude, double Longitude);
