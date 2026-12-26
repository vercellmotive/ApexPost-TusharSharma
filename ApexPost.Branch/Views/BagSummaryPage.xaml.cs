using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class BagSummaryPage : ContentPage
{
    public BagSummaryPage(BagSummaryViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
