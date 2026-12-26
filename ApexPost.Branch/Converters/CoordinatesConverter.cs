using System.Globalization;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Converters;

/// <summary>A place in words: "18.5204° N, 73.8567° E". Four decimals are about eleven metres.</summary>
public sealed class CoordinatesConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is GeoPoint place
        ? string.Create(culture, $"{Math.Abs(place.Latitude):F4}° {(place.Latitude < 0 ? 'S' : 'N')}, {Math.Abs(place.Longitude):F4}° {(place.Longitude < 0 ? 'W' : 'E')}")
        : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
