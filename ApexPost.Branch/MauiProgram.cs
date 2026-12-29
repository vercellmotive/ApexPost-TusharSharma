using ApexPost.Branch.Handlers;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Storage;
using ZXing.Net.Maui.Controls;

namespace ApexPost.Branch;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseBarcodeReader()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });
        AddServices(builder.Services);
        HandlerCustomisations.Apply();
        Routes.Register();
        return builder.Build();
    }

    /// <summary>
    /// A route names a type of page, so the Shell has to be able to make the page itself. It asks this container, which gives
    /// the page its ViewModel and the ViewModel its services. Pages are made new each time; services live as long as the app.
    /// </summary>
    private static void AddServices(IServiceCollection services)
    {
        // The one place that chooses the data: the live API, or sample data in a build with -p:SampleData=true.
#if SAMPLE_DATA
        services.AddSingleton<IShipmentDataService, InMemoryShipmentDataService>();
#else
        services.AddSingleton<IShipmentDataService>(_ => new ApiShipmentDataService(ApiEnvironment.BaseAddress));
#endif
        services.AddSingleton<AppSettings>();
        services.AddSingleton<PermissionService>();
        services.AddSingleton<LocationService>();
        services.AddSingleton<ScanFeedback>();
        services.AddSingleton<PhotoStore>();
        services.AddSingleton<IntakeStore>();
        services.AddSingleton<BranchDirectory>();
        services.AddSingleton<LabelPictureReader>();
        services.AddSingleton<OpenBag>();
        services.AddSingleton(FileSaver.Default);

        services.AddTransient<SignInPage>().AddTransient<SignInViewModel>();
        services.AddTransient<AppShell>().AddTransient<AppShellViewModel>();
        services.AddTransient<DashboardPage>().AddTransient<DashboardViewModel>();
        services.AddTransient<ShipmentsPage>().AddTransient<ShipmentsViewModel>();
        services.AddTransient<CreateShipmentPage>().AddTransient<CreateShipmentViewModel>();
        services.AddTransient<SettingsPage>().AddTransient<SettingsViewModel>();
        services.AddTransient<ShipmentDetailsPage>().AddTransient<ShipmentDetailsViewModel>();
        services.AddTransient<EditShipmentPage>().AddTransient<EditShipmentViewModel>();
        services.AddTransient<ScannerPage>().AddTransient<ScannerViewModel>();
        services.AddTransient<IntakePage>().AddTransient<IntakeViewModel>();
        services.AddTransient<DispatchBagPage>().AddTransient<DispatchBagViewModel>();
        services.AddTransient<BagSummaryPage>().AddTransient<BagSummaryViewModel>();
        services.AddTransient<LabelPage>().AddTransient<LabelViewModel>();
        services.AddTransient<CsvImportPage>().AddTransient<CsvImportViewModel>();
        services.AddTransient<BranchFinderPage>().AddTransient<BranchFinderViewModel>();
        services.AddTransient<DayReportPage>().AddTransient<DayReportViewModel>();
    }
}
