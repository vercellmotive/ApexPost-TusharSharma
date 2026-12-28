using Android.Content.Res;
using Android.Graphics.Drawables;
using Android.Views;
using AndroidX.Core.View;
using ApexPost.Branch.Services;
using ApexPost.Branch.Views;
using Google.Android.Material.AppBar;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace ApexPost.Branch.Handlers;

public static partial class HandlerCustomisations
{
    static partial void RemoveNativeInputBorder()
    {
        // The underline is the background of the EditText, so a transparent tint hides it and keeps its padding.
        var transparent = ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
        EntryHandler.Mapper.AppendToMapping("ApexNoUnderline", (handler, _) => handler.PlatformView.BackgroundTintList = transparent);
        PickerHandler.Mapper.AppendToMapping("ApexNoUnderline", (handler, _) => handler.PlatformView.BackgroundTintList = transparent);
        DatePickerHandler.Mapper.AppendToMapping("ApexNoUnderline", (handler, _) => handler.PlatformView.BackgroundTintList = transparent);
        EditorHandler.Mapper.AppendToMapping("ApexNoUnderline", (handler, _) =>
        {
            handler.PlatformView.BackgroundTintList = transparent;

            // Android centres the text of a field that is taller than it. Notes start at the top.
            handler.PlatformView.Gravity = GravityFlags.Top | GravityFlags.Start;
        });
    }

    static partial void StyleNativeButton() =>
        ButtonHandler.Mapper.AppendToMapping("ApexButton", (handler, _) =>
        {
            // Material's button writes in capitals with wide letter spacing on some versions. Flat, as typed, on all.
            handler.PlatformView.SetAllCaps(false);
            handler.PlatformView.LetterSpacing = 0;
            handler.PlatformView.StateListAnimator = null;
        });

    static partial void ThemeNativeParts()
    {
        // TextColor and Background are themed, so MAUI maps them again on every theme switch. Post waits until it is done.
        RadioButtonHandler.Mapper.AppendToMapping(nameof(ITextStyle.TextColor), (handler, _) => handler.PlatformView.Post(() =>
        {
            if (handler.PlatformView is Android.Widget.CompoundButton circle)
            {
                circle.ButtonTintList = new ColorStateList(
                    [[Android.Resource.Attribute.StateChecked], []],
                    [ThemeColor("Accent"), ThemeColor("SecondaryText")]);
            }
        }));

        StepperHandler.Mapper.AppendToMapping(nameof(IView.Background), (handler, _) => handler.PlatformView.Post(() =>
        {
            // The colour belongs on the two buttons, not on the gap between them.
            handler.PlatformView.Background = null;
            var text = ThemeColor("PrimaryText");
            for (var index = 0; index < handler.PlatformView.ChildCount; index++)
            {
                if (handler.PlatformView.GetChildAt(index) is Android.Widget.Button button)
                {
                    button.BackgroundTintList = ColorStateList.ValueOf(ThemeColor("Outline"));
                    button.SetTextColor(new ColorStateList(
                        [[-Android.Resource.Attribute.StateEnabled], []],
                        [Android.Graphics.Color.Argb(96, text.R, text.G, text.B), text]));
                }
            }
        }));
    }

    static partial void TintStatusBar()
    {
        PageHandler.Mapper.AppendToMapping("ApexStatusBar", (handler, view) =>
        {
            // The Shell makes new bars each time it shows a page.
            handler.PlatformView.ViewAttachedToWindow += (_, _) => PaintAppBars();

            // Pages in the Shell have the navy bar behind the icons. The sign-in page has only its own background.
            if (Platform.CurrentActivity?.Window is { } window)
            {
                WindowCompat.GetInsetsController(window, window.DecorView)!.AppearanceLightStatusBars = view is SignInPage && !ThemeService.IsDark;
            }
        });

        // A page's background is themed, so MAUI maps it again on every theme switch. Post waits until the switch is done.
        PageHandler.Mapper.AppendToMapping(nameof(IView.Background), (handler, _) => handler.PlatformView.Post(PaintAppBars));
    }

    /// <summary>
    /// Android draws the status bar's area with the app bar under it, which the Shell leaves in the colour of colors.xml. The
    /// page has one, and so has the flyout, around its header.
    /// </summary>
    private static void PaintAppBars()
    {
        if (Platform.CurrentActivity?.Window?.DecorView is not ViewGroup root)
        {
            return;
        }

        foreach (var bar in AppBars(root))
        {
            bar.SetBackgroundColor(ThemeColor("BarBackground"));
            if (bar.Id == Resource.Id.flyoutcontent_appbar && bar.Parent is ViewGroup flyout)
            {
                // The flyout's bar starts below the status bar. The strip above it would be the flyout's white, with a white
                // clock on it, so the top of the flyout has the bar's colour too. 64 is more than a status bar is high and less
                // than where the header ends, so the edge is always hidden behind the header.
                var background = new LayerDrawable([new ColorDrawable(ThemeColor("Surface")), new ColorDrawable(ThemeColor("BarBackground"))]);
                background.SetLayerGravity(1, GravityFlags.Top | GravityFlags.FillHorizontal);
                background.SetLayerHeight(1, (int)flyout.Context.ToPixels(64));
                flyout.Background = background;
            }
        }
    }

    private static Android.Graphics.Color ThemeColor(string key) => ((Color)Application.Current!.Resources[key]).ToPlatform();

    private static IEnumerable<AppBarLayout> AppBars(ViewGroup parent)
    {
        for (var index = 0; index < parent.ChildCount; index++)
        {
            switch (parent.GetChildAt(index))
            {
                case AppBarLayout bar:
                    yield return bar;
                    break;
                case ViewGroup group:
                    foreach (var bar in AppBars(group))
                    {
                        yield return bar;
                    }

                    break;
            }
        }
    }
}
