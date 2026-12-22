namespace ApexPost.Branch.Controls;

/// <summary>A status in words on its own colour. <see cref="Status"/> takes a shipment status or a scan type.</summary>
public partial class StatusBadge : ContentView
{
    public static readonly BindableProperty StatusProperty = BindableProperty.Create(nameof(Status), typeof(object), typeof(StatusBadge));

    public StatusBadge() => InitializeComponent();

    public object? Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }
}
