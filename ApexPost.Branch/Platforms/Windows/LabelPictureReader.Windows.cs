using ApexPost.Branch.Models;
using Windows.Graphics.Imaging;
using ZXing;

namespace ApexPost.Branch.Services;

public sealed partial class LabelPictureReader
{
    /// <summary>
    /// The library's own reader refuses a PNG whose pixels are not 8 bits BGRA, such as the label this app saves. So Windows
    /// converts the picture first, upright and small enough to be quick, and the library's decoder gets plain pixels.
    /// </summary>
    private static async partial Task<ScannedCode?> DecodeAsync(Stream picture)
    {
        var decoder = await BitmapDecoder.CreateAsync(picture.AsRandomAccessStream());
        var scale = Math.Min(1, 1600.0 / Math.Max(decoder.PixelWidth, decoder.PixelHeight));
        var transform = new BitmapTransform { ScaledWidth = (uint)(decoder.PixelWidth * scale), ScaledHeight = (uint)(decoder.PixelHeight * scale), InterpolationMode = BitmapInterpolationMode.Fant };
        var pixels = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, transform, ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage);
        var bytes = pixels.DetachPixelData();

        // AutoRotate tries all four ways up, so the picture's own orientation mark is not needed.
        var reader = new BarcodeReaderGeneric { AutoRotate = true };
        reader.Options.TryHarder = true;
        reader.Options.PossibleFormats = [BarcodeFormat.QR_CODE, BarcodeFormat.CODE_128];
        var code = await Task.Run(() => reader.Decode(bytes, (int)transform.ScaledWidth, (int)transform.ScaledHeight, RGBLuminanceSource.BitmapFormat.BGRA32));
        return code is null ? null : new ScannedCode(code.Text, code.BarcodeFormat == BarcodeFormat.QR_CODE ? "QrCode" : "Code128");
    }
}
