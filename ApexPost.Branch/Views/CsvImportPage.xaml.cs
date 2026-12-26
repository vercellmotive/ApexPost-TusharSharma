using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class CsvImportPage : ContentPage
{
    public CsvImportPage(CsvImportViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
