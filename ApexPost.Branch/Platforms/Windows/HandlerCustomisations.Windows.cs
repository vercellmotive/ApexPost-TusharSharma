using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using NativeBrush = Microsoft.UI.Xaml.Media.SolidColorBrush;

namespace ApexPost.Branch.Handlers;

public static partial class HandlerCustomisations
{
    static partial void RemoveNativeInputBorder()
    {
        var transparent = new NativeBrush(Microsoft.UI.Colors.Transparent);
        var none = new Microsoft.UI.Xaml.Thickness(0);

        // WinUI draws the TextBox border and fill from these theme resources, also while it has the focus.
        EntryHandler.Mapper.AppendToMapping("ApexNoBorder", (handler, _) => Clear(handler.PlatformView, "TextControl"));
        PickerHandler.Mapper.AppendToMapping("ApexNoBorder", (handler, _) => Clear(handler.PlatformView, "ComboBox"));

        void Clear(Microsoft.UI.Xaml.Controls.Control control, string prefix)
        {
            control.BorderThickness = none;
            control.Resources["TextControlBorderThemeThickness"] = none;
            control.Resources["TextControlBorderThemeThicknessFocused"] = none;
            foreach (var state in (string[])["", "PointerOver", "Focused", "Pressed"])
            {
                control.Resources[$"{prefix}Background{state}"] = transparent;
                control.Resources[$"{prefix}BorderBrush{state}"] = transparent;
            }
        }
    }

    // The ring around the button that has the keyboard focus. WinUI draws it black and white; here it has the brand's
    // amber, which stands out on every button colour in both themes.
    static partial void StyleNativeButton() =>
        ButtonHandler.Mapper.AppendToMapping("ApexButton", (handler, _) =>
        {
            handler.PlatformView.UseSystemFocusVisuals = true;
            handler.PlatformView.FocusVisualPrimaryBrush = new NativeBrush(Color.FromArgb("#F2A541").ToWindowsColor());
            handler.PlatformView.FocusVisualPrimaryThickness = new Microsoft.UI.Xaml.Thickness(3);
        });
}
