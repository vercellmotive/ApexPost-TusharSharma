using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>The signed-in half of the app. It hands the data service to the ViewModel of each flyout page.</summary>
public partial class AppShell : Shell
{
    public AppShell(IShipmentDataService data, Action signOut)
    {
        ArgumentNullException.ThrowIfNull(data);
        InitializeComponent();
        BindingContext = new AppShellViewModel(data.Session!);

        // The dashboard shares the list's ViewModel, because its cards open the list with a filter already chosen.
        var shipments = new ShipmentsViewModel(data);
        Dashboard.Content = new DashboardPage(new DashboardViewModel(data, shipments));
        Shipments.Content = new ShipmentsPage(shipments);
        NewShipment.Content = new CreateShipmentPage(new CreateShipmentViewModel(data));
        SettingsContent.Content = new SettingsPage(new SettingsViewModel(data, signOut));
    }
}
