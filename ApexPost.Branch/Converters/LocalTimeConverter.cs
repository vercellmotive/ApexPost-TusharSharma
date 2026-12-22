using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>The API's UTC times on this device's clock. The binding's StringFormat decides how they look.</summary>
public sealed class LocalTimeConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is DateTimeOffset time ? time.LocalDateTime : value;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
