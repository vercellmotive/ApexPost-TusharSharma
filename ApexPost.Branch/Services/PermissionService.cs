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
        if (await IsAllowedAsync())
        {
            return;
        }

        // Android asks for this after one refusal: say why, before its own question comes a second time.
        if (Permissions.ShouldShowRationale<TPermission>())
        {
            await Shell.Current.DisplayAlertAsync($"{name} access", reason, "Continue");
        }

        if (IsEnough(await Permissions.RequestAsync<TPermission>()))
        {
            return;
        }

        // After a refusal Android would explain and ask again, unless the refusal is permanent. Then it never shows its
        // question again, and only the settings can change the answer. Windows has no second question either.
        throw Permissions.ShouldShowRationale<TPermission>()
            ? new DeviceFeatureException($"{name} access was refused. Try again to allow it, or open the settings. {otherwise}", canRetry: true, canOpenSettings: true, isSolved: IsAllowedAsync)
            : new DeviceFeatureException($"{name} access is blocked, so the app can no longer ask. Open the settings and allow it there. {otherwise}", canOpenSettings: true, isSolved: IsAllowedAsync);

        static async Task<bool> IsAllowedAsync() => IsEnough(await Permissions.CheckStatusAsync<TPermission>());
    }

    /// <summary>Restricted is Android's "approximate location only": less exact, but an answer all the same.</summary>
    private static bool IsEnough(PermissionStatus status) => status is PermissionStatus.Granted or PermissionStatus.Limited or PermissionStatus.Restricted;
}
