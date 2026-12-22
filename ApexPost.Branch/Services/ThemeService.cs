using ApexPost.Branch.Resources.Styles;

namespace ApexPost.Branch.Services;

/// <summary>
/// Switches between the light and dark theme while the app runs. Every themed colour is read with DynamicResource, so
/// replacing the one theme dictionary repaints every open page.
/// </summary>
public static class ThemeService
{
    private const string PreferenceKey = "theme";

    public static bool IsDark { get; private set; }

    /// <summary>At start-up: the theme chosen last time, or the device's.</summary>
    public static void ApplySaved(Application app)
    {
        ArgumentNullException.ThrowIfNull(app);
        Apply(app, Preferences.Default.Get(PreferenceKey, app.PlatformAppTheme == AppTheme.Dark));
    }

    /// <summary>From the Settings page: applies the theme and remembers it.</summary>
    public static void Choose(bool dark)
    {
        Preferences.Default.Set(PreferenceKey, dark);
        Apply(Application.Current!, dark);
    }

    private static void Apply(Application app, bool dark)
    {
        IsDark = dark;
        var dictionaries = app.Resources.MergedDictionaries;
        var old = dictionaries.FirstOrDefault(dictionary => dictionary is LightTheme or DarkTheme);
        dictionaries.Add(dark ? new DarkTheme() : new LightTheme());
        if (old is not null)
        {
            dictionaries.Remove(old);
        }

        // Also tell the platform, so what the app does not draw itself (dialogs, pickers, the title bar) matches.
        app.UserAppTheme = dark ? AppTheme.Dark : AppTheme.Light;
    }
}
