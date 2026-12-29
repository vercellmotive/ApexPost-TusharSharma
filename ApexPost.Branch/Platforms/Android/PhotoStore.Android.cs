using Android.Graphics;
using Android.Media;

namespace ApexPost.Branch.Services;

public sealed partial class PhotoStore
{
    // A 12-megapixel photo takes 48 MB once it is unpacked. InSampleSize reads it at a half or a quarter of its size, which is
    // still larger than what is kept, so an ordinary phone has the memory for it.
    private static partial Task<(int Width, int Height, bool IsSamePicture)> ShrinkAsync(string source, string target, int maximumSide, int quality) => Task.Run(() =>
    {
        using var size = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeFile(source, size);
        var longest = Math.Max(size.OutWidth, size.OutHeight);
        var sample = 1;
        while (longest / (sample * 2) >= maximumSide)
        {
            sample *= 2;
        }

        using var reading = new BitmapFactory.Options { InSampleSize = sample };
        using var bitmap = BitmapFactory.DecodeFile(source, reading) ?? throw new DeviceFeatureException("The photo could not be read. Take it again.", canRetry: true);
        using var matrix = new Matrix();
        var scale = Math.Min(1f, (float)maximumSide / Math.Max(bitmap.Width, bitmap.Height));
        matrix.PostScale(scale, scale);
        var turn = Turn(source);
        matrix.PostRotate(turn);
        using var kept = Bitmap.CreateBitmap(bitmap, 0, 0, bitmap.Width, bitmap.Height, matrix, filter: true);
        using var stream = File.Create(target);
        kept.Compress(Bitmap.CompressFormat.Jpeg!, quality, stream);
        return (kept.Width, kept.Height, sample == 1 && scale >= 1 && turn == 0);
    });

    /// <summary>Phones save a photo as the sensor saw it, with a note about which way is up.</summary>
    private static float Turn(string file)
    {
        using var information = new ExifInterface(file);
        return (Orientation)information.GetAttributeInt(ExifInterface.TagOrientation, (int)Orientation.Normal) switch
        {
            Orientation.Rotate90 => 90,
            Orientation.Rotate180 => 180,
            Orientation.Rotate270 => 270,
            _ => 0,
        };
    }
}
