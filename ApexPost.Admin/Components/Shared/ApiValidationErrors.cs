using System.Reflection;
using ApexPost.Admin.Api;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace ApexPost.Admin.Components.Shared;

/// <summary>
/// Puts the field errors of the API's ValidationProblemDetails into the form's EditContext, so each message appears
/// under its own input (ValidationMessage) and in the summary, exactly like the panel's own checks. The API names
/// fields in camelCase ("recipientPhone"); they are matched to the form's properties without regard to case. An
/// error for a field the form does not have is shown in the summary. A field's server message goes away as soon as
/// the user edits that field.
/// </summary>
public sealed class ApiValidationErrors : ComponentBase, IDisposable
{
    private EditContext? _context;
    private ValidationMessageStore? _messages;
    private ApiProblem? _shown;

    [CascadingParameter]
    private EditContext? CurrentEditContext { get; set; }

    [Parameter]
    public ApiProblem? Problem { get; set; }

    protected override void OnParametersSet()
    {
        var context = CurrentEditContext ?? throw new InvalidOperationException($"{nameof(ApiValidationErrors)} must be inside an EditForm.");
        if (!ReferenceEquals(context, _context))
        {
            Detach();
            _context = context;
            _messages = new ValidationMessageStore(context);
            context.OnFieldChanged += FieldChanged;
            context.OnValidationRequested += ValidationRequested;
        }

        if (ReferenceEquals(_shown, Problem))
        {
            return;
        }

        _shown = Problem;
        _messages!.Clear();
        foreach (var (field, errors) in Problem?.FieldErrors ?? new Dictionary<string, string[]>())
        {
            _messages.Add(FieldFor(context.Model, field), errors);
        }

        context.NotifyValidationStateChanged();
    }

    /// <summary>The form field an API error key names, or the whole form when there is no such field.</summary>
    internal static FieldIdentifier FieldFor(object model, string apiField)
    {
        var name = apiField.Split('.', '[').Last().TrimEnd(']');
        var property = model.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        return new FieldIdentifier(model, property?.Name ?? string.Empty);
    }

    private void FieldChanged(object? sender, FieldChangedEventArgs e) => _messages?.Clear(e.FieldIdentifier);

    private void ValidationRequested(object? sender, ValidationRequestedEventArgs e) => _messages?.Clear();

    private void Detach()
    {
        if (_context is not null)
        {
            _context.OnFieldChanged -= FieldChanged;
            _context.OnValidationRequested -= ValidationRequested;
        }
    }

    public void Dispose() => Detach();
}
