namespace ApexPost.Branch.Services;

/// <summary>
/// A device feature that cannot be used now: no permission, no signal, or no such hardware. Its message is written for the
/// person using the app, and the two flags say which way out the message banner offers. <paramref name="isSolved"/> tells, once
/// the person is back from the settings, whether they allowed it there. Without it, the only way to find out is to try again.
/// </summary>
public sealed class DeviceFeatureException(string message, bool canRetry = false, bool canOpenSettings = false, Func<Task<bool>>? isSolved = null, Exception? innerException = null)
    : Exception(message, innerException)
{
    public bool CanRetry { get; } = canRetry;

    public bool CanOpenSettings { get; } = canOpenSettings;

    public Func<Task<bool>>? IsSolved { get; } = isSolved;
}
