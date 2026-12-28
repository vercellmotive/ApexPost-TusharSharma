using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>The path of a photo in the app's folder to a picture. No photo, or a file that is gone, gives the placeholder.</summary>
public sealed class PhotoPathToImageConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string path && File.Exists(path) ? ImageSource.FromFile(path) : ImageSource.FromFile("photo_none.png");

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
