using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class DayReportPage : ContentPage
{
    public DayReportPage(DayReportViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
