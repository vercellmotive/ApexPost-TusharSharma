namespace ApexPost.Branch.Models;

/// <summary>Where the device was, how sure it is, when, and how long it took to find out.</summary>
public sealed record LocationFix(double Latitude, double Longitude, double? AccuracyMetres, DateTimeOffset Time, TimeSpan Took, bool HighAccuracy)
{
    public GeoPoint Place => new(Latitude, Longitude);
}
