using ApexPost.Branch.Mvvm;
using ApexPost.Client;

namespace ApexPost.Branch.Models;

/// <summary>One filter chip above the list. A null status means every status.</summary>
public sealed class StatusFilter(ShipmentStatus? status) : ObservableObject
{
    public ShipmentStatus? Status { get; } = status;

    public string Text { get; } = status is { } value ? StatusNames.For(value) : "All";

    public bool IsSelected
    {
        get;
        set => SetProperty(ref field, value);
    }
}
