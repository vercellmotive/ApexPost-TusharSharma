using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.Controls;

/// <summary>
/// The floating bottom bar: three flyout pages, and Scan, which opens the scanner on top of the page it is on. That page says
/// which one it is with <see cref="ActiveRoute"/>; its item is highlighted, and tapping it does nothing.
/// </summary>
public partial class BottomBar : ContentView
{
    public static readonly BindableProperty ActiveRouteProperty = BindableProperty.Create(
        nameof(ActiveRoute), typeof(string), typeof(BottomBar), propertyChanged: (bindable, _, _) => ((BottomBar)bindable).Highlight());

    public BottomBar()
    {
        InitializeComponent();
        Highlight();
    }

    public string? ActiveRoute
    {
        get => (string?)GetValue(ActiveRouteProperty);
        set => SetValue(ActiveRouteProperty, value);
    }

    private void Highlight()
    {
        foreach (var item in Items.Children.OfType<BottomBarItem>())
        {
            item.IsActive = item.Route == ActiveRoute;
        }

        GoCommand.NotifyCanExecuteChanged();
    }

    private bool CanGo(string? route) => route is not null && route != ActiveRoute;

    [RelayCommand(CanExecute = nameof(CanGo))]
    private async Task GoAsync(string? route)
    {
        try
        {
            await Routes.GoToAsync(route == Routes.Scanner ? Routes.For(route, Routes.Purpose, "find") : $"//{route}");
        }
        catch (Exception exception)
        {
            // The bar has no ViewModel to show a message, and an error that leaves a command would close the app.
            System.Diagnostics.Debug.WriteLine(exception);
            await Shell.Current.DisplayAlertAsync("Page not opened", "Something went wrong in the app. Try again.", "OK");
        }
    }
}
