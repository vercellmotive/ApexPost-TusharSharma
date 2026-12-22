using Android.Content.Res;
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
    }

    static partial void StyleNativeButton() =>
        ButtonHandler.Mapper.AppendToMapping("ApexButton", (handler, _) =>
        {
            // Material's button writes in capitals with wide letter spacing on some versions. Flat, as typed, on all.
            handler.PlatformView.SetAllCaps(false);
            handler.PlatformView.LetterSpacing = 0;
            handler.PlatformView.StateListAnimator = null;
        });
}
