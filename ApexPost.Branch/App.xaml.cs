using ApexPost.Branch.Services;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>Decides which of the app's two halves is on screen: the sign-in page, or the Shell once somebody has signed in.</summary>
public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services, IShipmentDataService data, IntakeStore intake)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(intake);
        InitializeComponent();
        ThemeService.ApplySaved(this);

        _services = services;
        data.SessionStarted += Show<AppShell>;
        data.SessionEnded += Show<SignInPage>;
        _ = intake.CleanUpAsync(); // It lets no error out, and nothing waits for it.
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(_services.GetRequiredService<SignInPage>()) { Title = "ApexPost Branch" };
        if (DeviceInfo.Idiom == DeviceIdiom.Desktop)
        {
            (window.Width, window.Height, window.MinimumWidth, window.MinimumHeight) = (1180, 860, 760, 600);

            // The Shell puts its Back button in the title bar, in the colour it has on the app bar. So both bars look the same.
            var titleBar = new TitleBar { Title = window.Title };
            titleBar.SetDynamicResource(VisualElement.BackgroundColorProperty, "BarBackground");
            titleBar.SetDynamicResource(TitleBar.ForegroundColorProperty, "OnBar");
            window.TitleBar = titleBar;
        }

        return window;
    }

    private void Show<TPage>()
        where TPage : Page => Windows[0].Page = _services.GetRequiredService<TPage>();
}
