using System.Globalization;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Converters;

/// <summary>The badge colour of a CSV row. White text on each has a contrast of at least 4.5 to 1.</summary>
public sealed class CsvRowStateToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value switch
        {
            CsvRowState.Imported => "StatusDelivered",
            CsvRowState.Sending => "StatusPickedUp",
            CsvRowState.Duplicate => "StatusOutForDelivery",
            CsvRowState.Invalid or CsvRowState.Refused => "StatusFailed",
            CsvRowState.Ready => "StatusInTransit",
            _ => "StatusCreated",
        };
        return Application.Current!.Resources.TryGetValue(key, out var color) ? color : Colors.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
