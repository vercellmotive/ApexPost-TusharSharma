using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>A parcel photo as it is kept, and how large it was when the camera made it.</summary>
public sealed record ParcelPhoto(string FileName, long OriginalBytes, long KeptBytes, int Width, int Height)
{
    public string Path => System.IO.Path.Combine(IntakeStore.PhotoFolder, FileName);
}

/// <summary>
/// Takes a photo with MediaPicker and keeps a smaller copy in the app's folder. The camera's own file is measured, for the
/// line under the photo, and then deleted. What is kept has no metadata: the place is in the intake record, not in the picture.
/// </summary>
public sealed partial class PhotoStore(PermissionService permissions)
{
    /// <summary>A computer has a file with the photo more often than a camera that can see the parcel.</summary>
    public static bool UsesCamera { get; } = DeviceInfo.Platform != DevicePlatform.WinUI;

    /// <summary>Null when the person closed the camera without a photo.</summary>
    public async Task<ParcelPhoto?> TakeAsync()
    {
        if (!UsesCamera)
        {
            var picked = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { Title = "Photo of the parcel", SelectionLimit = 1 });
            return picked.FirstOrDefault() is { } file ? await KeepAsync(file, deleteOriginal: false) : null;
        }

        if (!MediaPicker.Default.IsCaptureSupported)
        {
            throw new DeviceFeatureException("This device has no camera. The parcel can be received without a photo.");
        }

        await permissions.RequireCameraAsync();
        return await MediaPicker.Default.CapturePhotoAsync() is { } photo ? await KeepAsync(photo, deleteOriginal: true) : null;
    }

    public static void Delete(ParcelPhoto photo) => File.Delete(photo.Path);

    private static async Task<ParcelPhoto> KeepAsync(FileResult photo, bool deleteOriginal)
    {
        Directory.CreateDirectory(IntakeStore.PhotoFolder);
        var name = $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.jpg";
        var target = System.IO.Path.Combine(IntakeStore.PhotoFolder, name);
        var (width, height, isSamePicture) = await ShrinkAsync(photo.FullPath, target, AppSettings.PhotoMaximumSide, AppSettings.PhotoQuality);
        var originalBytes = new FileInfo(photo.FullPath).Length;

        // A small photo can grow when it is written again. Then its own bytes are kept, without the metadata.
        if (isSamePicture && originalBytes < new FileInfo(target).Length
            && JpegMetadata.Remove(await File.ReadAllBytesAsync(photo.FullPath)) is { } own)
        {
            await File.WriteAllBytesAsync(target, own);
        }

        var kept = new ParcelPhoto(name, originalBytes, new FileInfo(target).Length, width, height);
        if (deleteOriginal)
        {
            File.Delete(photo.FullPath);
        }

        return kept;
    }

    /// <summary>
    /// Writes a JPEG that is no longer than <paramref name="maximumSide"/> on its longest side, upright. IsSamePicture is true
    /// when the photo was small and upright already, so nothing but the file was written again.
    /// </summary>
    private static partial Task<(int Width, int Height, bool IsSamePicture)> ShrinkAsync(string source, string target, int maximumSide, int quality);
}
