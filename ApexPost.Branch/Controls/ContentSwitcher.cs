namespace ApexPost.Branch.Controls;

/// <summary>Shows one of its views at a time: the one at <see cref="SelectedIndex"/>. The details page's two halves use it.</summary>
[ContentProperty(nameof(Views))]
public sealed class ContentSwitcher : ContentView
{
    public static readonly BindableProperty SelectedIndexProperty = BindableProperty.Create(
        nameof(SelectedIndex), typeof(int), typeof(ContentSwitcher), 0, propertyChanged: (bindable, _, _) => ((ContentSwitcher)bindable).Show());

    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public IList<View> Views { get; } = [];

    // The views are added after the constructor has run, so the first one is shown once the switcher has a parent.
    protected override void OnParentSet()
    {
        base.OnParentSet();
        Show();
    }

    private void Show()
    {
        if (SelectedIndex >= 0 && SelectedIndex < Views.Count)
        {
            Content = Views[SelectedIndex];
        }
    }
}
