using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The dashboard: the counts, the latest shipments, the quick actions and the counter tools.</summary>
public sealed partial class DashboardViewModel(IShipmentDataService data) : ViewModelBase
{
    public string Greeting { get; } = $"Hello, {data.Session?.DisplayName}";

    [ObservableProperty]
    public partial DashboardSummary? Summary { get; private set; }

    /// <summary>The newest shipments, for the rows under the cards.</summary>
    public ObservableCollection<ShipmentResponse> Latest { get; } = [];

    [ObservableProperty]
    public partial DateTime? LoadedAt { get; private set; }

    protected override IEnumerable<IRelayCommand> BusyCommands => [LoadCommand];

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task LoadAsync() => RunAsync(async () =>
    {
        Summary = await data.GetDashboardAsync();
        Latest.Clear();
        foreach (var shipment in Summary.Latest)
        {
            Latest.Add(shipment);
        }

        LoadedAt = DateTime.Now;
    });

    /// <summary>A card opens the list with its status and no search, so the list has as many shipments as the card says.</summary>
    [RelayCommand]
    private Task ShowShipmentsAsync(ShipmentStatus? status) =>
        GuardAsync(() => Routes.GoToAsync(Routes.For($"//{Routes.Shipments}", Routes.Status, status?.ToString() ?? ShipmentsViewModel.EveryStatus)));

    [RelayCommand]
    private Task NewShipmentAsync() => GuardAsync(() => Routes.GoToAsync($"//{Routes.NewShipment}"));

    [RelayCommand]
    private Task OpenShipmentAsync(ShipmentResponse shipment) =>
        GuardAsync(() => Routes.GoToAsync(Routes.For(Routes.ShipmentDetails, Routes.TrackingNumber, shipment.TrackingNumber)));

    /// <summary>Opens one of the counter tools. The parameter is its route.</summary>
    [RelayCommand]
    private Task OpenToolAsync(string route) => GuardAsync(() => Routes.GoToAsync(route));
}
