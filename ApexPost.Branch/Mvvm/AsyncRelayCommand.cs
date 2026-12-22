using System.Diagnostics;

namespace ApexPost.Branch.Mvvm;

/// <summary>
/// A command that runs an asynchronous method and refuses to start again until it has finished. A double tap on Save
/// therefore sends one request: the second tap finds <see cref="IsRunning"/> set and does nothing. An error that the method
/// lets out goes to <paramref name="onError"/>, which has no default, so no command can forget to say where it is shown.
/// </summary>
public sealed class AsyncRelayCommand(Func<object?, Task> execute, Action<Exception> onError, Func<object?, bool>? canExecute = null) : IRelayCommand
{

    public event EventHandler? CanExecuteChanged;

    public bool IsRunning { get; private set; }

    public bool CanExecute(object? parameter) => !IsRunning && (canExecute?.Invoke(parameter) ?? true);

    // ICommand.Execute returns void, so this is the one place an async void is right. Nobody can catch what an async void
    // throws, and the app would close, so ExecuteAsync lets nothing out.
    public async void Execute(object? parameter) => await ExecuteAsync(parameter);

    public async Task ExecuteAsync(object? parameter = null)
    {
        if (!CanExecute(parameter))
        {
            return;
        }

        IsRunning = true;
        RaiseCanExecuteChanged();
        try
        {
            await execute(parameter);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            onError(exception);
        }
        finally
        {
            IsRunning = false;
            RaiseCanExecuteChanged();
        }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
