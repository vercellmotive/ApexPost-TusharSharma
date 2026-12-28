using ApexPost.Branch.Models;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch;

/// <summary>The signed-in half of the app. Its pages are made by the Shell, from the templates in the XAML and the routes.</summary>
public partial class AppShell : Shell
{
    public AppShell(StaffSession session)
    {
        InitializeComponent();
        BindingContext = new AppShellViewModel(session);
    }
}
