using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentDetailsPage : ContentPage
{
    public ShipmentDetailsPage(ShipmentDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
