using System.Globalization;

namespace ApexPost.Branch.Behaviors;

/// <summary>
/// Marks an Entry whose text is not a number from <see cref="Minimum"/> to <see cref="Maximum"/>. It changes no text and stops
/// nobody: the API decides about the value, this only says early that it will be refused.
/// </summary>
public sealed class NumericRangeBehavior : Behavior<Entry>
{
    public static readonly BindableProperty MinimumProperty = BindableProperty.Create(nameof(Minimum), typeof(double), typeof(NumericRangeBehavior), double.MinValue);
    public static readonly BindableProperty MaximumProperty = BindableProperty.Create(nameof(Maximum), typeof(double), typeof(NumericRangeBehavior), double.MaxValue);

    private static readonly BindablePropertyKey IsInvalidKey = BindableProperty.CreateReadOnly(
        nameof(IsInvalid), typeof(bool), typeof(NumericRangeBehavior), false);

    public static readonly BindableProperty IsInvalidProperty = IsInvalidKey.BindableProperty;

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public bool IsInvalid
    {
        get => (bool)GetValue(IsInvalidProperty);
        private set => SetValue(IsInvalidKey, value);
    }

    protected override void OnAttachedTo(Entry bindable)
    {
        base.OnAttachedTo(bindable);
        bindable.TextChanged += OnTextChanged;
        Check(bindable.Text);
    }

    protected override void OnDetachingFrom(Entry bindable)
    {
        bindable.TextChanged -= OnTextChanged;
        base.OnDetachingFrom(bindable);
    }

    private void OnTextChanged(object? sender, TextChangedEventArgs e) => Check(e.NewTextValue);

    private void Check(string? text)
    {
        var isNumber = double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var number)
            || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
        IsInvalid = !string.IsNullOrWhiteSpace(text) && !(isNumber && number >= Minimum && number <= Maximum);
    }
}
