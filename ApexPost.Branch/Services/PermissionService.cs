using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// Asks for a permission at the moment a feature needs it, and never at start-up. A refusal becomes a
/// <see cref="DeviceFeatureException"/> with a message and the Open settings action.
/// </summary>
public sealed class PermissionService
{
    public Task RequireCameraAsync() => RequireAsync<Permissions.Camera>(
        "Camera",
        "ApexPost Branch uses the camera to read labels and to photograph parcels at the counter.",
        "You can still type the tracking number.");

    public Task RequireLocationAsync() => RequireAsync<Permissions.LocationWhenInUse>(
        "Location",
        "ApexPost Branch uses your location to record where a parcel was received and to find the nearest branch.",
        "Everything else still works.");

    private static async Task RequireAsync<TPermission>(string name, string reason, string otherwise)
        where TPermission : Permissions.BasePermission, new()
    {
        var refusedKey = $"refused-{name}";
        if (await IsAllowedAsync())
        {
            Preferences.Default.Remove(refusedKey);
            return;
        }

        // Android asks for this after one refusal: say why, before its own question comes a second time.
        var refusedBefore = Permissions.ShouldShowRationale<TPermission>() || Preferences.Default.Get(refusedKey, false);
        if (Permissions.ShouldShowRationale<TPermission>())
        {
            await Shell.Current.DisplayAlertAsync($"{name} access", reason, "Continue");
        }

        // MAUI calls it granted when Android's question was closed without an answer, so that is looked up once more.
        var answer = await Permissions.RequestAsync<TPermission>();
        if (IsEnough(answer) && (answer != PermissionStatus.Granted || await IsAllowedAsync()))
        {
            return;
        }

        var refusal = PermissionRefusals.Read(Permissions.ShouldShowRationale<TPermission>(), refusedBefore, asksAgain: DeviceInfo.Platform == DevicePlatform.Android);
        if (refusal == PermissionRefusal.Once)
        {
            Preferences.Default.Set(refusedKey, true);
        }

        throw refusal switch
        {
            PermissionRefusal.NotAnswered => new DeviceFeatureException($"{name} access was not allowed yet. Try again and choose, or open the settings. {otherwise}", canRetry: true, canOpenSettings: true, isSolved: IsAllowedAsync),
            PermissionRefusal.Once => new DeviceFeatureException($"{name} access was refused. Try again to allow it, or open the settings. {otherwise}", canRetry: true, canOpenSettings: true, isSolved: IsAllowedAsync),
            _ => new DeviceFeatureException($"{name} access is blocked, so the app can no longer ask. Open the settings and allow it there. {otherwise}", canOpenSettings: true, isSolved: IsAllowedAsync),
        };

        static async Task<bool> IsAllowedAsync() => IsEnough(await Permissions.CheckStatusAsync<TPermission>());
    }

    /// <summary>Restricted is Android's "approximate location only": less exact, but an answer all the same.</summary>
    private static bool IsEnough(PermissionStatus status) => status is PermissionStatus.Granted or PermissionStatus.Limited or PermissionStatus.Restricted;
}
