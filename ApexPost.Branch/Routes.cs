namespace ApexPost.Branch;

/// <summary>
/// The Shell routes. AppShell.xaml names its FlyoutItems with these constants ({x:Static}) and every GoToAsync uses them
/// too, so a route in code cannot differ from the one in the flyout.
/// </summary>
public static class Routes
{
    public const string Dashboard = "dashboard";
    public const string Shipments = "shipments";
    public const string NewShipment = "newshipment";
    public const string Settings = "settings";

    /// <summary>Goes to a flyout page by its absolute route.</summary>
    public static Task GoToAsync(string route) => Shell.Current.GoToAsync($"//{route}");
}
