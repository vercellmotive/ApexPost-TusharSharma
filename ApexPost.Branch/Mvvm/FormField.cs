using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.Mvvm;

/// <summary>
/// One field of a form: what was typed, and the message to show beside it. <paramref name="apiName"/> is the name the
/// API uses for the field in a 400 answer, so its message finds the right field.
/// </summary>
public sealed partial class FormField(string apiName, Action changed) : ObservableObject
{
    public string ApiName { get; } = apiName;

    /// <summary>Bound two-way. Typing clears the old message, because it was about the old text.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFilled))]
    public partial string? Value { get; set; }

    [ObservableProperty]
    public partial string? Error { get; set; }

    public bool IsFilled => !string.IsNullOrWhiteSpace(Value);

    public string Text => Value?.Trim() ?? string.Empty;

    partial void OnValueChanged(string? value)
    {
        Error = null;
        changed();
    }
}
