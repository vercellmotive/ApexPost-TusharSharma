using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class BranchFinderPage : ContentPage
{
    public BranchFinderPage(BranchFinderViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
