using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class IntakePage : ContentPage
{
    public IntakePage(IntakeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
