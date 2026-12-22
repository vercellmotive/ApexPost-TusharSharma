using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class CreateShipmentPage : ContentPage
{
    public CreateShipmentPage(CreateShipmentViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
