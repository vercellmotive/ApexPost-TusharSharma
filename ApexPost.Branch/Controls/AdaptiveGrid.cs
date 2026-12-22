namespace ApexPost.Branch.Controls;

/// <summary>
/// A Grid with as many equal columns as fit its own width. Its children fill the cells in reading order. So the same page
/// has one column on a phone, more in a wide window, and changes while the window is resized.
/// </summary>
public sealed class AdaptiveGrid : Grid
{
    public static readonly BindableProperty MinimumColumnWidthProperty = BindableProperty.Create(
        nameof(MinimumColumnWidth), typeof(double), typeof(AdaptiveGrid), 200d, propertyChanged: (bindable, _, _) => ((AdaptiveGrid)bindable).Arrange());

    public static readonly BindableProperty MaximumColumnsProperty = BindableProperty.Create(
        nameof(MaximumColumns), typeof(int), typeof(AdaptiveGrid), 2, propertyChanged: (bindable, _, _) => ((AdaptiveGrid)bindable).Arrange());

    /// <summary>A column is never narrower than this, unless there is only one.</summary>
    public double MinimumColumnWidth
    {
        get => (double)GetValue(MinimumColumnWidthProperty);
        set => SetValue(MinimumColumnWidthProperty, value);
    }

    public int MaximumColumns
    {
        get => (int)GetValue(MaximumColumnsProperty);
        set => SetValue(MaximumColumnsProperty, value);
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        Arrange();
    }

    private void Arrange()
    {
        if (Width <= 0)
        {
            return;
        }

        var fitting = (int)((Width + ColumnSpacing) / (MinimumColumnWidth + ColumnSpacing));
        var columns = Math.Clamp(fitting, 1, MaximumColumns);
        if (columns == ColumnDefinitions.Count)
        {
            return;
        }

        var rows = (Children.Count + columns - 1) / columns;
        ColumnDefinitions = [.. Enumerable.Range(0, columns).Select(_ => new ColumnDefinition(GridLength.Star))];
        RowDefinitions = [.. Enumerable.Range(0, rows).Select(_ => new RowDefinition(GridLength.Auto))];
        for (var index = 0; index < Children.Count; index++)
        {
            this.SetRow(Children[index], index / columns);
            this.SetColumn(Children[index], index % columns);
        }
    }
}
