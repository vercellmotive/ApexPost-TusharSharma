using System.Globalization;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Converters;

/// <summary>How full the bag is, as the colour of its counter: calm, amber-brown from four fifths on, and red when it is full.</summary>
public sealed class BagFillToColorConverter : IValueConverter
{
    private const double NearlyFull = 0.8;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value switch
        {
            BagFill { IsFull: true } => "StatusFailed",
            BagFill { Share: >= NearlyFull } => "StatusOutForDelivery",
            _ => "StatusInTransit",
        };
        return Application.Current!.Resources.TryGetValue(key, out var color) ? color : Colors.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
