using ApexPost.Client;

namespace ApexPost.Branch.Models;

/// <summary>The dashboard's numbers. Only <paramref name="CreatedToday"/> is about today; see MAUI-DESIGN.md, section 9.</summary>
public sealed record DashboardSummary(
    int CreatedToday,
    int AwaitingPickup,
    int InTransit,
    int OutForDelivery,
    int Delivered,
    int Failed,
    IReadOnlyList<ShipmentResponse> Latest);
