namespace ApexPost.Branch.Controls;

/// <summary>A form field: put an Entry or a Picker inside it, and bind <see cref="Error"/> to the field's message.</summary>
public partial class FormFieldView : ContentView
{
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(FormFieldView));
    public static readonly BindableProperty ErrorProperty = BindableProperty.Create(nameof(Error), typeof(string), typeof(FormFieldView));

    public FormFieldView() => InitializeComponent();

    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Error
    {
        get => (string?)GetValue(ErrorProperty);
        set => SetValue(ErrorProperty, value);
    }
}
