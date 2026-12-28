namespace ApexPost.Branch.Services;

/// <summary>
/// The one place that knows where the API is. The compiler picks the address for the platform being built, so neither
/// build contains the other's address.
/// </summary>
public static class ApiEnvironment
{
#if ANDROID
    /// <summary>
    /// The emulator's own "localhost" is the emulator itself; it reaches the developer's machine as 10.0.2.2. A phone on a USB
    /// cable reaches it as localhost once "adb reverse tcp:5180 tcp:5180" has run. Neither trusts the development certificate,
    /// so this is plain HTTP, for development only (README, "Branch app").
    /// </summary>
    private static readonly string Address = DeviceInfo.DeviceType == DeviceType.Virtual ? "http://10.0.2.2:5180" : "http://localhost:5180";
#elif WINDOWS
    /// <summary>The API's https launch profile. Windows trusts the development certificate.</summary>
    private const string Address = "https://localhost:7180";
#else
#error Set the API address for this platform.
#endif

    public static Uri BaseAddress { get; } = new(Address);
}
