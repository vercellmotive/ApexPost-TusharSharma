using ApexPost.Client;

namespace ApexPost.Branch.Models;

/// <summary>What the shipments list asks for. <paramref name="Search"/> is a city or a tracking number.</summary>
public sealed record ShipmentQuery(string? Search, ShipmentStatus? Status, int Page, int PageSize);
