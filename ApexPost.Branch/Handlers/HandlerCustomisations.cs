namespace ApexPost.Branch.Handlers;

/// <summary>
/// Changes to the native controls behind the MAUI ones, made once at start-up through the handler mappers. The platform
/// halves are in Platforms/Android and Platforms/Windows, so this file has no platform code. See MAUI-DESIGN.md and WEEK9-DESIGN.md.
/// </summary>
public static partial class HandlerCustomisations
{
    public static void Apply()
    {
        RemoveNativeInputBorder();
        StyleNativeButton();
        ThemeNativeParts();
        TintStatusBar();
        TintWindowButtons();
    }

    /// <summary>
    /// Entry and Picker, and since Week 9 Editor (the intake notes) and DatePicker (the report's day): FormFieldView draws the
    /// border and the error state, so the native line or box goes.
    /// </summary>
    static partial void RemoveNativeInputBorder();

    /// <summary>Button: flat, with its text as written, on Android; an amber keyboard focus ring on Windows.</summary>
    static partial void StyleNativeButton();

    /// <summary>
    /// RadioButton and Stepper, both new in Week 9, Android only: the circle and the two buttons follow the app's theme. Android
    /// colours them once, from the device's theme, so Dark chosen on a light device would leave dark circles on a dark card.
    /// </summary>
    static partial void ThemeNativeParts();

    /// <summary>
    /// Page, Android only: the bar behind the clock follows the theme, also above the flyout, and the clock and battery icons
    /// are dark where the page behind them is light.
    /// </summary>
    static partial void TintStatusBar();

    /// <summary>
    /// Window, Windows only: minimise, maximise and close are white, because the title bar has the app bar's navy in both
    /// themes. Windows would draw them black in the light theme.
    /// </summary>
    static partial void TintWindowButtons();
}
