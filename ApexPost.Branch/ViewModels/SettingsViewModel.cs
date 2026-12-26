using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The Settings page: the theme, the counter tools, where the data comes from, who is signed in, and Sign out.</summary>
public sealed partial class SettingsViewModel(IShipmentDataService data, AppSettings settings) : ObservableObject
{
    /// <summary>Bound two-way to the three theme choices, whose group works with objects.</summary>
    [ObservableProperty]
    public partial object Theme { get; set; } = ThemeService.Mode;

    /// <summary>Bound two-way to the stepper, which works with doubles.</summary>
    [ObservableProperty]
    public partial double BagLimit { get; set; } = settings.BagLimit;

    /// <summary>Bound two-way to the switch.</summary>
    [ObservableProperty]
    public partial bool UseHighAccuracy { get; set; } = settings.UseHighAccuracy;

    public StaffSession? Session { get; } = data.Session;

    public string ApiAddress { get; } = ApiEnvironment.BaseAddress.GetLeftPart(UriPartial.Authority);

    public string Source { get; } = data.Source;

    partial void OnThemeChanged(object value)
    {
        if (value is ThemeMode mode)
        {
            ThemeService.Choose(mode);
        }
    }

    partial void OnBagLimitChanged(double value) => settings.BagLimit = (int)value;

    partial void OnUseHighAccuracyChanged(bool value) => settings.UseHighAccuracy = value;

    [RelayCommand]
    private void SignOut() => data.SignOut();
}
