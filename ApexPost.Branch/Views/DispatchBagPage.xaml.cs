using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class DispatchBagPage : ContentPage
{
    public DispatchBagPage(DispatchBagViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
