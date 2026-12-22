namespace ApexPost.Branch.Handlers;

/// <summary>
/// Changes to the native controls behind the MAUI ones, made once at start-up through the handler mappers. The platform
/// halves are in Platforms/Android and Platforms/Windows, so this file has no platform code. See MAUI-DESIGN.md.
/// </summary>
public static partial class HandlerCustomisations
{
    public static void Apply()
    {
        RemoveNativeInputBorder();
        StyleNativeButton();
        TintStatusBar();
    }

    /// <summary>Entry and Picker: FormFieldView draws the border and the error state, so the native line or box goes.</summary>
    static partial void RemoveNativeInputBorder();

    /// <summary>Button: flat, with its text as written, on Android; an amber keyboard focus ring on Windows.</summary>
    static partial void StyleNativeButton();

    /// <summary>
    /// Page, Android only: the bar behind the clock follows the theme, also above the flyout, and the clock and battery icons
    /// are dark where the page behind them is light.
    /// </summary>
    static partial void TintStatusBar();
}
