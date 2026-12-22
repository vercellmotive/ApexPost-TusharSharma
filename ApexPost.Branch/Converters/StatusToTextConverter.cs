using System.Globalization;
using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Converters;

/// <summary>A status or scan type in words: "InTransit" becomes "In transit".</summary>
public sealed class StatusToTextConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        ShipmentStatus status => StatusNames.For(status),
        ScanType type => StatusNames.For(type),
        _ => value?.ToString(),
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
