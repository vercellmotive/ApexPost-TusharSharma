using System.Windows.Input;

namespace ApexPost.Branch.Controls;

/// <summary>
/// An attached property that runs a command each time a page appears: <c>controls:PageEvents.AppearingCommand</c>. Pages
/// load, and reload after coming back from another page, without an event handler in their code-behind.
/// </summary>
public static class PageEvents
{
    public static readonly BindableProperty AppearingCommandProperty = BindableProperty.CreateAttached(
        "AppearingCommand", typeof(ICommand), typeof(PageEvents), null, propertyChanged: OnChanged);

    public static ICommand? GetAppearingCommand(BindableObject page) => (ICommand?)page?.GetValue(AppearingCommandProperty);

    public static void SetAppearingCommand(BindableObject page, ICommand? value) => page?.SetValue(AppearingCommandProperty, value);

    private static void OnChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        if (bindable is Page page)
        {
            page.Appearing -= OnAppearing;
            page.Appearing += OnAppearing;
        }
    }

    private static void OnAppearing(object? sender, EventArgs e)
    {
        var command = GetAppearingCommand((Page)sender!);
        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
        }
    }
}
