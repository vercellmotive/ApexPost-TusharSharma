using ApexPost.Client;

namespace ApexPost.Branch.Models;

/// <summary>The API's statuses and scan types as words, in one place.</summary>
public static class StatusNames
{
    public static string For(ShipmentStatus status) => status switch
    {
        ShipmentStatus.PickedUp => "Picked up",
        ShipmentStatus.InTransit => "In transit",
        ShipmentStatus.OutForDelivery => "Out for delivery",
        _ => status.ToString(),
    };

    public static string For(ScanType type) => type == ScanType.InTransit ? "In transit" : type.ToString();
}
