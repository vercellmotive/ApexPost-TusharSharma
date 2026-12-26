namespace ApexPost.Branch.Services;

/// <summary>
/// A device feature that cannot be used now: no permission, no signal, or no such hardware. Its message is written for the
/// person using the app, and the two flags say which way out the message banner offers.
/// </summary>
public sealed class DeviceFeatureException(string message, bool canRetry = false, bool canOpenSettings = false, Exception? innerException = null)
    : Exception(message, innerException)
{
    public bool CanRetry { get; } = canRetry;

    public bool CanOpenSettings { get; } = canOpenSettings;
}
