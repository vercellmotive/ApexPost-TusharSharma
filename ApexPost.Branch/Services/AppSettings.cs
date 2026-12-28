namespace ApexPost.Branch.Services;

/// <summary>
/// What a branch can set for itself, kept with Preferences. The first values are starting points: DECISIONS.md is the place
/// for the branch's own choice and the measurements behind it.
/// </summary>
public sealed class AppSettings
{
    /// <summary>The ends of the stepper in Settings, which works with doubles.</summary>
    public const double SmallestBag = 2;
    public const double LargestBag = 100;

    /// <summary>The longest side and JPEG quality of the photos that are kept.</summary>
    public const int PhotoMaximumSide = 1600;
    public const int PhotoQuality = 80;

    /// <summary>Intake records and their photos are deleted after this many days, when the app starts.</summary>
    public const int IntakeKeptDays = 30;

    /// <summary>The most rows one CSV file may have.</summary>
    public const int ImportMaximumRows = 200;

    public static readonly TimeSpan LocationTimeout = TimeSpan.FromSeconds(20);

    public int BagLimit
    {
        get => Preferences.Default.Get("bag-limit", 20);
        set => Preferences.Default.Set("bag-limit", (int)Math.Clamp(value, SmallestBag, LargestBag));
    }

    /// <summary>Whether an import ends at the first row that is not valid or that the API refuses. Otherwise it goes on with the next.</summary>
    public bool StopImportAtFirstError
    {
        get => Preferences.Default.Get("import-stop", false);
        set => Preferences.Default.Set("import-stop", value);
    }

    /// <summary>High uses GPS; Medium mostly Wi-Fi and mobile masts, which is faster and works better indoors.</summary>
    public bool UseHighAccuracy
    {
        get => Preferences.Default.Get("location-high", true);
        set => Preferences.Default.Set("location-high", value);
    }
}
