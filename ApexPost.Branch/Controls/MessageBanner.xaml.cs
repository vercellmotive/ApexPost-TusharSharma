using System.Windows.Input;

namespace ApexPost.Branch.Controls;

/// <summary>What went wrong, in a box that is only there when there is a message, with Retry when that could help.</summary>
public partial class MessageBanner : ContentView
{
    public static readonly BindableProperty MessageProperty = BindableProperty.Create(nameof(Message), typeof(string), typeof(MessageBanner));
    public static readonly BindableProperty CanRetryProperty = BindableProperty.Create(nameof(CanRetry), typeof(bool), typeof(MessageBanner), false);
    public static readonly BindableProperty RetryCommandProperty = BindableProperty.Create(nameof(RetryCommand), typeof(ICommand), typeof(MessageBanner));

    public MessageBanner() => InitializeComponent();

    public string? Message
    {
        get => (string?)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public bool CanRetry
    {
        get => (bool)GetValue(CanRetryProperty);
        set => SetValue(CanRetryProperty, value);
    }

    public ICommand? RetryCommand
    {
        get => (ICommand?)GetValue(RetryCommandProperty);
        set => SetValue(RetryCommandProperty, value);
    }
}
