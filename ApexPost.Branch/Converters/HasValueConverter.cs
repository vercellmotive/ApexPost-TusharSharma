using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>True when there is something to show: used to hide a message or a row that is empty. Invert swaps the answer.</summary>
public sealed class HasValueConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var hasValue = value switch
        {
            null => false,
            string text => text.Length > 0,
            bool flag => flag,
            _ => true,
        };
        return hasValue != Invert;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
