using System.Collections.ObjectModel;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Branch.Views;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

/// <summary>One shipment and its scans. It starts with the shipment from the list, then asks the API for the latest.</summary>
public sealed class ShipmentDetailsViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;

    public ShipmentDetailsViewModel(IShipmentDataService data, ShipmentResponse shipment)
    {
        _data = data;
        Shipment = shipment;
        LoadCommand = BusyCommand(() => RunAsync(LoadAsync));
        ShowTabCommand = new RelayCommand(tab => SelectedTab = Convert.ToInt32(tab, System.Globalization.CultureInfo.InvariantCulture));
        EditCommand = BusyCommand(() => Shell.Current.Navigation.PushAsync(new EditShipmentPage(new EditShipmentViewModel(_data, Shipment))));
    }

    public ShipmentResponse Shipment
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public ObservableCollection<ScanResponse> Scans { get; } = [];

    /// <summary>0 for Overview, 1 for Scan history.</summary>
    public int SelectedTab
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public AsyncRelayCommand LoadCommand { get; }

    public RelayCommand ShowTabCommand { get; }

    public AsyncRelayCommand EditCommand { get; }

    private async Task LoadAsync()
    {
        var shipment = _data.GetShipmentAsync(Shipment.TrackingNumber);
        var scans = _data.GetScansAsync(Shipment.TrackingNumber);
        await Task.WhenAll(shipment, scans);

        Shipment = await shipment;
        Scans.Clear();
        foreach (var scan in await scans)
        {
            Scans.Add(scan);
        }
    }
}
