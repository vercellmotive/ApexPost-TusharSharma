using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>
/// Creates the one data service, and decides which of the app's two halves is on screen: the sign-in page, or the Shell
/// once somebody has signed in.
/// </summary>
public partial class App : Application
{
    private readonly IShipmentDataService _data;

    public App()
    {
        InitializeComponent();
        ThemeService.ApplySaved(this);

        // The one line that chooses the data: InMemoryShipmentDataService() for Week 7's sample data, or the live API.
        _data = new ApiShipmentDataService(ApiEnvironment.BaseAddress);
        _data.SessionExpired += (_, _) => ShowSignIn("Session expired. Sign in again.");
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(SignIn()) { Title = "ApexPost Branch" };
        if (DeviceInfo.Idiom == DeviceIdiom.Desktop)
        {
            (window.Width, window.Height, window.MinimumWidth, window.MinimumHeight) = (1180, 860, 760, 600);
        }

        return window;
    }

    private SignInPage SignIn(string? notice = null) => new(new SignInViewModel(_data, ShowShell, notice));

    private void ShowSignIn(string? notice = null) => Windows[0].Page = SignIn(notice);

    private void ShowShell() => Windows[0].Page = new AppShell(_data, SignOut);

    private void SignOut()
    {
        _data.SignOut();
        ShowSignIn();
    }
}
