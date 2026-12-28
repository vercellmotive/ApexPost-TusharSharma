using System.Text.Json;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>The branches in Resources/Raw/branches.json, which is part of the app, so the list works without a network.</summary>
public sealed class BranchDirectory
{
    private IReadOnlyList<PostBranch>? _branches;

    public async Task<IReadOnlyList<PostBranch>> GetAsync()
    {
        if (_branches is null)
        {
            await using var stream = await FileSystem.OpenAppPackageFileAsync("branches.json");
            _branches = await JsonSerializer.DeserializeAsync<List<PostBranch>>(stream, JsonSerializerOptions.Web) ?? [];
        }

        return _branches;
    }

    /// <summary>In a straight line, not along the road.</summary>
    public static double MetresBetween(GeoPoint from, GeoPoint to) =>
        1000 * Location.CalculateDistance(from.Latitude, from.Longitude, to.Latitude, to.Longitude, DistanceUnits.Kilometers);
}
