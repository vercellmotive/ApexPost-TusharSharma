using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The sign-in page. App passes the method that puts the Shell on screen, because before a sign-in there is no Shell to navigate with.</summary>
public sealed partial class SignInViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private readonly Action _signedIn;

    public SignInViewModel(IShipmentDataService data, Action signedIn, string? notice = null)
    {
        _data = data;
        _signedIn = signedIn;
        Notice = notice;
        Email = new FormField("email", RefreshCommands);
        Password = new FormField("password", RefreshCommands);
    }

    public FormField Email { get; }

    public FormField Password { get; }

    /// <summary>Why the person is back here, such as "Session expired". Null on a normal start.</summary>
    [ObservableProperty]
    public partial string? Notice { get; private set; }

    protected override IEnumerable<IRelayCommand> BusyCommands => [SignInCommand];

    protected override void OnFailed(DataServiceException exception)
    {
        Email.Error = exception.FieldErrors.GetValueOrDefault(Email.ApiName);
        Password.Error = exception.FieldErrors.GetValueOrDefault(Password.ApiName);
        base.OnFailed(exception);
    }

    private bool CanSignIn() => IsIdle && Email.IsFilled && Password.IsFilled;

    [RelayCommand(CanExecute = nameof(CanSignIn))]
    private Task SignInAsync() => RunAsync(async () =>
    {
        Notice = null;
        await _data.SignInAsync(Email.Text, Password.Value!);
        Password.Value = null;
        _signedIn();
    });
}
