namespace ApexPost.Branch.Models;

/// <summary>One branch of branches.json.</summary>
public sealed record PostBranch(string Code, string Name, string City, string Address, string Hours, double Latitude, double Longitude)
{
    public GeoPoint Place => new(Latitude, Longitude);
}

/// <summary>A branch in the finder's list. The distance is null until this device's place is known.</summary>
public sealed record BranchDistance(PostBranch Branch, double? Metres);
