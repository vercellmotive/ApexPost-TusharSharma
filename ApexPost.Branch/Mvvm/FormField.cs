namespace ApexPost.Branch.Mvvm;

/// <summary>
/// One field of a form: what was typed, and the message to show beside it. <paramref name="apiName"/> is the name the
/// API uses for the field in a 400 answer, so its message finds the right field.
/// </summary>
public sealed class FormField(string apiName, Action changed) : ObservableObject
{
    public string ApiName { get; } = apiName;

    /// <summary>Bound two-way. Typing clears the old message, because it was about the old text.</summary>
    public string? Value
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                Error = null;
                changed();
            }
        }
    }

    public string? Error
    {
        get;
        set => SetProperty(ref field, value);
    }

    public bool IsFilled => !string.IsNullOrWhiteSpace(Value);

    public string Text => Value?.Trim() ?? string.Empty;
}
