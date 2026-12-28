using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>
/// The routes of the app and the names of their parameters. The first four are the flyout pages, which AppShell.xaml names
/// with these constants ({x:Static}). The others are registered here and open on top of the current page. WEEK9-DESIGN.md has
/// the table of who goes where with what.
/// </summary>
public static class Routes
{
    public const string Dashboard = "dashboard";
    public const string Shipments = "shipments";
    public const string NewShipment = "newshipment";
    public const string Settings = "settings";

    public const string ShipmentDetails = "shipment-details";
    public const string ShipmentEdit = "shipment-edit";
    public const string Scanner = "scanner";
    public const string Intake = "intake";
    public const string DispatchBag = "dispatch-bag";
    public const string BagSummary = "bag-summary";
    public const string Label = "label";
    public const string CsvImport = "csv-import";
    public const string BranchFinder = "branch-finder";
    public const string DayReport = "day-report";

    /// <summary>In a URI: which shipment.</summary>
    public const string TrackingNumber = "trackingNumber";

    /// <summary>In a URI: the status the shipments list shows. Empty means all.</summary>
    public const string Status = "status";

    /// <summary>In a URI: what the scanner is opened for, a <see cref="Models.ScanPurpose"/>.</summary>
    public const string Purpose = "purpose";

    /// <summary>In ShellNavigationQueryParameters: the text the scanner read, on the way back.</summary>
    public const string Scanned = "scanned";

    /// <summary>In ShellNavigationQueryParameters: a <see cref="Models.DispatchBag"/>.</summary>
    public const string Bag = "bag";

    public static void Register()
    {
        Routing.RegisterRoute(ShipmentDetails, typeof(ShipmentDetailsPage));
        Routing.RegisterRoute(ShipmentEdit, typeof(EditShipmentPage));
        Routing.RegisterRoute(Scanner, typeof(ScannerPage));
        Routing.RegisterRoute(Intake, typeof(IntakePage));
        Routing.RegisterRoute(DispatchBag, typeof(DispatchBagPage));
        Routing.RegisterRoute(BagSummary, typeof(BagSummaryPage));
        Routing.RegisterRoute(Label, typeof(LabelPage));
        Routing.RegisterRoute(CsvImport, typeof(CsvImportPage));
        Routing.RegisterRoute(BranchFinder, typeof(BranchFinderPage));
        Routing.RegisterRoute(DayReport, typeof(DayReportPage));
    }

    /// <summary>
    /// Opens a page. A flyout page needs <c>//</c> before its route; a registered one opens on top of the current page;
    /// <c>..</c> goes back, and <c>../route</c> replaces the current page.
    /// </summary>
    public static Task GoToAsync(string uri, params (string Name, object Value)[] objects)
    {
        if (objects.Length == 0)
        {
            return Shell.Current.GoToAsync(uri);
        }

        // Shell hands these over once and then forgets them, so going back later does not deliver them a second time.
        var parameters = new ShellNavigationQueryParameters();
        foreach (var (name, value) in objects)
        {
            parameters.Add(name, value);
        }

        return Shell.Current.GoToAsync(uri, parameters);
    }

    /// <summary>For example <c>shipment-details?trackingNumber=APX-12345678</c>.</summary>
    public static string For(string route, string name, object value) =>
        $"{route}?{name}={Uri.EscapeDataString(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty)}";

    /// <summary>The text parameter of that name. Shell gives it still escaped on some paths, so it is unescaped here.</summary>
    public static string? Text(IDictionary<string, object> query, string name) =>
        query.TryGetValue(name, out var value) && value is string { Length: > 0 } text ? Uri.UnescapeDataString(text) : null;
}
