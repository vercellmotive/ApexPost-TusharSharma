using ApexPost.Branch.Models;
using ZXing.Net.Maui;

namespace ApexPost.Branch.Services;

/// <summary>
/// What the app needs from the barcode library besides the camera view: whether live scanning works here, and reading a label
/// from a picture. Together with Controls/ScannerView and Controls/BarcodeView it is the only code that names the library.
/// </summary>
public sealed partial class LabelPictureReader
{
    /// <summary>ZXing.Net.Maui scans with the camera on phones. On Windows it only makes barcodes and reads pictures.</summary>
    public static bool HasLiveScanner { get; } = DeviceInfo.Platform != DevicePlatform.WinUI && MediaPicker.Default.IsCaptureSupported;

    public static BarcodeReaderOptions Options { get; } = new()
    {
        Formats = BarcodeFormat.QrCode | BarcodeFormat.Code128,
        AutoRotate = true,
        TryHarder = true,
        Multiple = false,
    };

    /// <summary>Null when the person closed the dialog.</summary>
    public async Task<ScannedCode?> PickAsync()
    {
        if (await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Picture of a label", FileTypes = FilePickerFileType.Images }) is not { } file)
        {
            return null;
        }

        await using var stream = await file.OpenReadAsync();
        return await DecodeAsync(stream) ?? throw new DeviceFeatureException("No QR code or barcode was found in that picture. Try another one, or type the number.");
    }

    /// <summary>Null when there is no code in the picture. In Platforms, because Windows has to convert the picture first.</summary>
    private static partial Task<ScannedCode?> DecodeAsync(Stream picture);
}
