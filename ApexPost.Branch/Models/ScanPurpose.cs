namespace ApexPost.Branch.Models;

/// <summary>What the one scanner page is opened for. It is the purpose parameter of the scanner route.</summary>
public enum ScanPurpose
{
    /// <summary>Open the shipment, or offer to create it.</summary>
    Find,

    /// <summary>Hand the tracking number back to the intake page.</summary>
    Intake,

    /// <summary>Keep scanning, and put every parcel into the dispatch bag.</summary>
    Bag,
}

/// <summary>What the camera, or a picture of a label, showed.</summary>
public sealed record ScannedCode(string Value, string Format);

/// <summary>The colour flash over the scanner after a scan.</summary>
public enum ScanSignal
{
    None,
    Accepted,
    Rejected,
}
