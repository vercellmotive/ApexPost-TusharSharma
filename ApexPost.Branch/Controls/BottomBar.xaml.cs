using ApexPost.Branch.Mvvm;

namespace ApexPost.Branch.Controls;

/// <summary>
/// The floating bottom bar. The page it is on says which page that is with <see cref="ActiveRoute"/>; that item is
/// highlighted, and tapping it does nothing, because its page is already open.
/// </summary>
public partial class BottomBar : ContentView
{
    public static readonly BindableProperty ActiveRouteProperty = BindableProperty.Create(
        nameof(ActiveRoute), typeof(string), typeof(BottomBar), propertyChanged: (bindable, _, _) => ((BottomBar)bindable).Highlight());

    public BottomBar()
    {
        // Set before the XAML is loaded, because the items bind to it.
        GoCommand = new AsyncRelayCommand(
            route => Routes.GoToAsync((string)route!),
            _ => Shell.Current.DisplayAlertAsync("Page not opened", "Something went wrong in the app. Try again.", "OK"),
            route => route is string target && target != ActiveRoute);
        InitializeComponent();
        Highlight();
    }

    public string? ActiveRoute
    {
        get => (string?)GetValue(ActiveRouteProperty);
        set => SetValue(ActiveRouteProperty, value);
    }

    public AsyncRelayCommand GoCommand { get; }

    private void Highlight()
    {
        foreach (var item in Items.Children.OfType<BottomBarItem>())
        {
            item.IsActive = item.Route == ActiveRoute;
        }

        GoCommand.RaiseCanExecuteChanged();
    }
}
