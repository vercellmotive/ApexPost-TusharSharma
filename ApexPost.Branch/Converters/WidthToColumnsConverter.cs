using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>
/// A width to the number of list columns that fit it, three at most. The parameter is the narrowest a column may be. The
/// shipments list uses it, because the columns of a CollectionView are a number and not grid definitions.
/// </summary>
public sealed class WidthToColumnsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is double width && double.TryParse(parameter as string, NumberStyles.Float, CultureInfo.InvariantCulture, out var minimum)
            ? Math.Clamp((int)(width / minimum), 1, 3)
            : 1;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
