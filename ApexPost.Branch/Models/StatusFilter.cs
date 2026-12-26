using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.Models;

/// <summary>One filter chip above the list. A null status means every status.</summary>
public sealed partial class StatusFilter(ShipmentStatus? status) : ObservableObject
{
    public ShipmentStatus? Status { get; } = status;

    public string Text { get; } = status is { } value ? StatusNames.For(value) : "All";

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
