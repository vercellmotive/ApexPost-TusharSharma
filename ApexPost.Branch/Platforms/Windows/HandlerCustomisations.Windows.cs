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
        EditorHandler.Mapper.AppendToMapping("ApexNoBorder", (handler, _) => Clear(handler.PlatformView, "TextControl"));
        DatePickerHandler.Mapper.AppendToMapping("ApexNoBorder", (handler, _) =>
        {
            // MAUI has already set this control's theme resources, and WinUI refuses to set them twice (0x800F0902).
            handler.PlatformView.BorderThickness = none;
            handler.PlatformView.Background = transparent;
        });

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

    static partial void TintWindowButtons() =>
        WindowHandler.Mapper.AppendToMapping("ApexWindowButtons", (handler, _) =>
        {
            var window = handler.PlatformView;
            Tint();

            // Windows colours them again when the window's theme changes, so they are tinted again after that.
            if (window.Content is Microsoft.UI.Xaml.FrameworkElement content)
            {
                content.ActualThemeChanged += (_, _) => window.DispatcherQueue.TryEnqueue(Tint);
            }

            void Tint()
            {
                if (window.AppWindow?.TitleBar is { } bar)
                {
                    bar.ButtonForegroundColor = bar.ButtonHoverForegroundColor = bar.ButtonPressedForegroundColor = Microsoft.UI.Colors.White;
                    bar.ButtonInactiveForegroundColor = Microsoft.UI.Colors.LightGray;
                    bar.ButtonHoverBackgroundColor = bar.ButtonPressedBackgroundColor = Microsoft.UI.ColorHelper.FromArgb(60, 255, 255, 255);
                }
            }
        });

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
