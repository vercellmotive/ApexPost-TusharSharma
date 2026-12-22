using System.Globalization;
using ApexPost.Client;

namespace ApexPost.Branch.Converters;

/// <summary>The badge colour of a shipment status, or of a scan type: the resource named "Status" plus the value.</summary>
public sealed class StatusToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var name = value switch
        {
            ScanType.Pickup => nameof(ShipmentStatus.PickedUp),
            null => nameof(ShipmentStatus.Created),
            _ => value.ToString(),
        };
        return Application.Current!.Resources.TryGetValue($"Status{name}", out var color) ? color : Colors.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
