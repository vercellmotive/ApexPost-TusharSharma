using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ScannerPage : ContentPage
{
    public ScannerPage(ScannerViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
