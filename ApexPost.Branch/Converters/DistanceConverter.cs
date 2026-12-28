using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>Metres as people say them: "850 m", "2.4 km", "118 km".</summary>
public sealed class DistanceConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        double metres when metres < 995 => string.Create(culture, $"{Math.Round(metres / 10) * 10:F0} m"),
        double metres when metres < 99_500 => string.Create(culture, $"{metres / 1000:F1} km"),
        double metres => string.Create(culture, $"{metres / 1000:N0} km"),
        _ => null,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
