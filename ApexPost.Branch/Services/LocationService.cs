using System.Diagnostics;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>One GPS fix, with the permission, the accuracy from Settings, and a time limit. It never uses an old position.</summary>
public sealed class LocationService(PermissionService permissions, AppSettings settings)
{
    public async Task<LocationFix> GetAsync(CancellationToken cancellationToken = default)
    {
        await permissions.RequireLocationAsync();
        var high = settings.UseHighAccuracy;
        var request = new GeolocationRequest(high ? GeolocationAccuracy.High : GeolocationAccuracy.Medium, AppSettings.LocationTimeout);
        var watch = Stopwatch.StartNew();
        Location? location;
        try
        {
            location = await Geolocation.Default.GetLocationAsync(request, cancellationToken);
        }
        catch (FeatureNotEnabledException exception)
        {
            throw new DeviceFeatureException("Location is switched off on this device. Switch it on and try again.", canRetry: true, innerException: exception);
        }
        catch (FeatureNotSupportedException exception)
        {
            throw new DeviceFeatureException("Location is not available on this device.", innerException: exception);
        }
        catch (PermissionException exception)
        {
            throw new DeviceFeatureException("Location access is blocked on this device. Open the settings and allow it there.", canRetry: true, canOpenSettings: true, innerException: exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            // Windows, when location is off for desktop apps.
            throw new DeviceFeatureException("Windows does not let apps use the location. Allow it in the settings, or go on without it.", canRetry: true, canOpenSettings: true, innerException: exception);
        }

        return location is null
            ? throw new DeviceFeatureException($"No location found in {AppSettings.LocationTimeout.TotalSeconds:F0} seconds. Go near a window or outside and try again.", canRetry: true)
            : new LocationFix(location.Latitude, location.Longitude, location.Accuracy, location.Timestamp, watch.Elapsed, high);
    }
}
