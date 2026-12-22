using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Branch.Views;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

/// <summary>The dashboard: the counts, the latest shipments and the quick actions.</summary>
public sealed class DashboardViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;

    public DashboardViewModel(IShipmentDataService data, ShipmentsViewModel shipments)
    {
        _data = data;
        Greeting = $"Hello, {data.Session?.DisplayName}";
        LoadCommand = BusyCommand(() => RunAsync(async () =>
        {
            Summary = await _data.GetDashboardAsync();
            LoadedAt = DateTime.Now;
        }));

        // A card opens the list already filtered to its status. The parameter is the status, or nothing for all.
        ShowShipmentsCommand = new AsyncRelayCommand(status =>
        {
            shipments.Filter(status as ShipmentStatus?);
            return Routes.GoToAsync(Routes.Shipments);
        });
        NewShipmentCommand = new AsyncRelayCommand(() => Routes.GoToAsync(Routes.NewShipment));
        OpenShipmentCommand = new AsyncRelayCommand(shipment =>
            Shell.Current.Navigation.PushAsync(new ShipmentDetailsPage(new ShipmentDetailsViewModel(_data, (ShipmentResponse)shipment!))));
    }

    public string Greeting { get; }

    public DashboardSummary? Summary
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public DateTime? LoadedAt
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public AsyncRelayCommand LoadCommand { get; }

    public AsyncRelayCommand ShowShipmentsCommand { get; }

    public AsyncRelayCommand NewShipmentCommand { get; }

    public AsyncRelayCommand OpenShipmentCommand { get; }
}
