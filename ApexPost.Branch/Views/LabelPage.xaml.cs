using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class LabelPage : ContentPage
{
    public LabelPage(LabelViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
