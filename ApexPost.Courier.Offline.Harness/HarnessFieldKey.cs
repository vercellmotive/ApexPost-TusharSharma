using System.Runtime.Versioning;
using System.Security.Cryptography;
using ApexPost.Courier.Offline.Storage;

namespace ApexPost.Courier.Offline.Harness;

/// <summary>
/// The harness's field key (SEC-03). The courier app keeps its key in MAUI SecureStorage; the harness is a desktop
/// console app, so it does what SecureStorage does on Windows: the key is encrypted with DPAPI for the current user.
/// On macOS and Linux the file is readable by its owner only. Either way it lives outside the database folder, so
/// copying the database does not copy the key.
/// </summary>
internal static class HarnessFieldKey
{
    public static byte[] LoadOrCreate(string keyFile)
    {
        if (File.Exists(keyFile))
        {
            return Unprotect(File.ReadAllBytes(keyFile));
        }

        var key = AesGcmFieldProtector.NewKey();
        Directory.CreateDirectory(Path.GetDirectoryName(keyFile)!);
        File.WriteAllBytes(keyFile, Protect(key));
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(keyFile, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        return key;
    }

    private static byte[] Protect(byte[] key) => OperatingSystem.IsWindows() ? ProtectWindows(key) : key;

    private static byte[] Unprotect(byte[] stored) => OperatingSystem.IsWindows() ? UnprotectWindows(stored) : stored;

    [SupportedOSPlatform("windows")]
    private static byte[] ProtectWindows(byte[] key) => ProtectedData.Protect(key, null, DataProtectionScope.CurrentUser);

    [SupportedOSPlatform("windows")]
    private static byte[] UnprotectWindows(byte[] stored) => ProtectedData.Unprotect(stored, null, DataProtectionScope.CurrentUser);
}
