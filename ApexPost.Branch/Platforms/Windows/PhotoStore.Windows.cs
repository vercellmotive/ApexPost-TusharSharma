using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;

namespace ApexPost.Branch.Services;

public sealed partial class PhotoStore
{
    private static partial async Task<(int Width, int Height, bool IsSamePicture)> ShrinkAsync(string source, string target, int maximumSide, int quality)
    {
        var file = await StorageFile.GetFileFromPathAsync(source);
        using var input = await file.OpenReadAsync();
        var decoder = await BitmapDecoder.CreateAsync(input);
        var scale = Math.Min(1d, (double)maximumSide / Math.Max(decoder.PixelWidth, decoder.PixelHeight));
        var transform = new BitmapTransform
        {
            ScaledWidth = (uint)(decoder.PixelWidth * scale),
            ScaledHeight = (uint)(decoder.PixelHeight * scale),
            InterpolationMode = BitmapInterpolationMode.Fant,
        };
        using var bitmap = await decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, transform, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.DoNotColorManage);

        using var output = new InMemoryRandomAccessStream();
        var options = new BitmapPropertySet { ["ImageQuality"] = new BitmapTypedValue(quality / 100f, Windows.Foundation.PropertyType.Single) };
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, output, options);
        encoder.SetSoftwareBitmap(bitmap);
        await encoder.FlushAsync();

        await using var stream = File.Create(target);
        await output.AsStreamForRead().CopyToAsync(stream);
        var isUpright = (await file.Properties.GetImagePropertiesAsync()).Orientation is PhotoOrientation.Normal or PhotoOrientation.Unspecified;
        return (bitmap.PixelWidth, bitmap.PixelHeight, scale >= 1 && isUpright);
    }
}
