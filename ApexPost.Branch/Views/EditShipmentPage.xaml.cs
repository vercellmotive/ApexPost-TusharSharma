using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class EditShipmentPage : ContentPage
{
    public EditShipmentPage(EditShipmentViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
