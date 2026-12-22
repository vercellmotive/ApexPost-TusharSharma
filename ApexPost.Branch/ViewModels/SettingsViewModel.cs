using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

/// <summary>The Settings page: the theme, where the data comes from, who is signed in, and Sign out.</summary>
public sealed class SettingsViewModel(IShipmentDataService data, Action signOut) : ObservableObject
{
    /// <summary>Bound two-way to the switch.</summary>
    public bool IsDarkTheme
    {
        get => ThemeService.IsDark;
        set
        {
            if (value != ThemeService.IsDark)
            {
                ThemeService.Choose(value);
                OnPropertyChanged();
            }
        }
    }

    public StaffSession? Session { get; } = data.Session;

    public string ApiAddress { get; } = ApiEnvironment.BaseAddress.GetLeftPart(UriPartial.Authority);

    public string Source { get; } = data.Source;

    public RelayCommand SignOutCommand { get; } = new(signOut);
}
