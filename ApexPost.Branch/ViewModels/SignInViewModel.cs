using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

/// <summary>The sign-in page. App passes the method that puts the Shell on screen, to be called after a sign-in.</summary>
public sealed class SignInViewModel : ViewModelBase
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
        SignInCommand = BusyCommand(SignInAsync, () => Email.IsFilled && Password.IsFilled);
    }

    public FormField Email { get; }

    public FormField Password { get; }

    /// <summary>Why the person is back here, such as "Session expired". Null on a normal start.</summary>
    public string? Notice
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public AsyncRelayCommand SignInCommand { get; }

    protected override void OnFailed(DataServiceException exception)
    {
        Email.Error = exception.FieldErrors.GetValueOrDefault(Email.ApiName);
        Password.Error = exception.FieldErrors.GetValueOrDefault(Password.ApiName);
        base.OnFailed(exception);
    }

    private Task SignInAsync() => RunAsync(async () =>
    {
        Notice = null;
        await _data.SignInAsync(Email.Text, Password.Value!);
        Password.Value = null;
        _signedIn();
    });
}
