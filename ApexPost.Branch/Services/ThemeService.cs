using ApexPost.Branch.Resources.Styles;

namespace ApexPost.Branch.Services;

public enum ThemeMode
{
    /// <summary>Follows the device, also while the app is open.</summary>
    System,
    Light,
    Dark,
}

/// <summary>
/// Switches between the light and dark theme while the app runs. App.xaml merges both dictionaries, which have the same keys,
/// and the last one counts. So the chosen one is moved to the end, and DynamicResource repaints every open page.
/// </summary>
public static class ThemeService
{
    private const string PreferenceKey = "theme-mode";

    /// <summary>Weeks 7 and 8 kept true for dark under this key. It is read once, so nobody has to choose again.</summary>
    private const string OldPreferenceKey = "theme";

    public static ThemeMode Mode { get; private set; }

    public static bool IsDark { get; private set; }

    /// <summary>At start-up: the mode chosen last time, or System. From then on the app hears about the device's own switch.</summary>
    public static void ApplySaved(Application app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (Preferences.Default.ContainsKey(OldPreferenceKey))
        {
            Remember(Preferences.Default.Get(OldPreferenceKey, false) ? ThemeMode.Dark : ThemeMode.Light);
            Preferences.Default.Remove(OldPreferenceKey);
        }

        Mode = Enum.TryParse<ThemeMode>(Preferences.Default.Get(PreferenceKey, string.Empty), out var saved) ? saved : ThemeMode.System;
        Apply(app);
        app.RequestedThemeChanged += OnDeviceThemeChanged;
    }

    /// <summary>
    /// A static method, not a lambda: MAUI holds this event's handlers weakly, so a lambda that captures a variable is
    /// collected as garbage after a while, and the app would no longer follow the device.
    /// </summary>
    private static void OnDeviceThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        if (Mode == ThemeMode.System && Application.Current is { } app)
        {
            Paint(app);
        }
    }

    /// <summary>From the Settings page: applies the mode and remembers it.</summary>
    public static void Choose(ThemeMode mode)
    {
        if (mode != Mode)
        {
            Mode = mode;
            Remember(mode);
            Apply(Application.Current!);
        }
    }

    private static void Remember(ThemeMode mode) => Preferences.Default.Set(PreferenceKey, mode.ToString());

    private static void Apply(Application app)
    {
        // Also tell the platform, so AppThemeBinding and what the app does not draw itself (dialogs, pickers) match.
        app.UserAppTheme = Mode switch
        {
            ThemeMode.Light => AppTheme.Light,
            ThemeMode.Dark => AppTheme.Dark,
            _ => AppTheme.Unspecified,
        };
        Paint(app);
    }

    private static void Paint(Application app)
    {
        IsDark = Mode == ThemeMode.Dark || (Mode == ThemeMode.System && app.PlatformAppTheme == AppTheme.Dark);
        var dictionaries = app.Resources.MergedDictionaries;
        var chosen = dictionaries.First(dictionary => IsDark ? dictionary is DarkTheme : dictionary is LightTheme);
        dictionaries.Remove(chosen);
        dictionaries.Add(chosen);
    }
}
