using ApexPost.Branch.Models;

namespace ApexPost.Branch.Behaviors;

/// <summary>
/// Keeps an Entry on the way to a tracking number: upper case, and nothing but APX- and eight digits. While the text is not
/// yet a whole number <see cref="IsInvalid"/> is true, and the field around the Entry shows it. An empty field is not wrong.
/// </summary>
public sealed class TrackingNumberBehavior : Behavior<Entry>
{
    private static readonly BindablePropertyKey IsInvalidKey = BindableProperty.CreateReadOnly(
        nameof(IsInvalid), typeof(bool), typeof(TrackingNumberBehavior), false);

    public static readonly BindableProperty IsInvalidProperty = IsInvalidKey.BindableProperty;

    public bool IsInvalid
    {
        get => (bool)GetValue(IsInvalidProperty);
        private set => SetValue(IsInvalidKey, value);
    }

    protected override void OnAttachedTo(Entry bindable)
    {
        base.OnAttachedTo(bindable);
        bindable.TextChanged += OnTextChanged;
        Check(bindable, bindable.Text);
    }

    protected override void OnDetachingFrom(Entry bindable)
    {
        bindable.TextChanged -= OnTextChanged;
        base.OnDetachingFrom(bindable);
    }

    private void OnTextChanged(object? sender, TextChangedEventArgs e) => Check((Entry)sender!, e.NewTextValue);

    private void Check(Entry entry, string? text)
    {
        var allowed = ShipmentRules.TowardsTrackingNumber(text);
        if (!string.IsNullOrEmpty(text) && text != allowed)
        {
            // This raises TextChanged once more, now with text that needs no change.
            entry.Text = allowed;
            entry.CursorPosition = allowed.Length;
            return;
        }

        IsInvalid = allowed.Length > 0 && !ShipmentRules.IsTrackingNumber(allowed);
    }
}
