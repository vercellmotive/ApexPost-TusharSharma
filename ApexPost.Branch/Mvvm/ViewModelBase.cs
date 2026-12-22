using System.Diagnostics;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.Mvvm;

/// <summary>
/// What every screen's ViewModel shares: the busy flag, the message shown when a call fails, and a retry. A call to the
/// data service always goes through <see cref="RunAsync"/>, so no screen can forget one of the three. Every command is
/// made here too, so an error in any of them, also in one that only opens a page, becomes a message on the screen.
/// </summary>
public abstract class ViewModelBase : ObservableObject
{
    private readonly List<IRelayCommand> _commands = [];
    private Func<Task>? _lastWork;
    private Func<Task>? _nextLoad;

    protected ViewModelBase() => RetryCommand = BusyCommand(RetryAsync);

    /// <summary>True while a call to the API runs. Every command of the screen is disabled meanwhile.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                RefreshCommands();
            }
        }
    }

    /// <summary>What went wrong with the last call, in words for the person at the counter. Null when nothing did.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>True when trying the same call again could help: the server was unreachable or had a fault.</summary>
    public bool CanRetry
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public AsyncRelayCommand RetryCommand { get; }

    /// <summary>An API command: it cannot run while the screen is busy, nor twice at once.</summary>
    protected AsyncRelayCommand BusyCommand(Func<Task> execute, Func<bool>? canExecute = null) =>
        BusyCommand(_ => execute(), canExecute is null ? null : _ => canExecute());

    protected AsyncRelayCommand BusyCommand(Func<object?, Task> execute, Func<object?, bool>? canExecute = null)
    {
        var command = new AsyncRelayCommand(execute, ShowFault, parameter => !IsBusy && (canExecute?.Invoke(parameter) ?? true));
        _commands.Add(command);
        return command;
    }

    /// <summary>
    /// The command of a page that appears. While another call runs it is not refused, as a button is, but waits and loads when
    /// that call ends: the call may have asked for something else, such as the list before a dashboard card chose a status.
    /// </summary>
    protected RelayCommand AppearingLoad(Func<Task> load) => new(() =>
    {
        if (IsBusy)
        {
            _nextLoad = load;
        }
        else
        {
            _ = RunAsync(load); // It lets no error out.
        }
    });

    /// <summary>A command that opens another page. It works while the screen is loading, because it needs no answer.</summary>
    protected AsyncRelayCommand NavigationCommand(Func<object?, Task> execute) => new(execute, ShowFault);

    protected AsyncRelayCommand NavigationCommand(Func<Task> execute) => NavigationCommand(_ => execute());

    /// <summary>Asks every button of the screen to check again whether it may be pressed.</summary>
    protected void RefreshCommands()
    {
        foreach (var command in _commands)
        {
            command.RaiseCanExecuteChanged();
        }
    }

    /// <summary>
    /// Runs work that calls the API: sets <see cref="IsBusy"/>, clears the old message, and turns a failure into a
    /// message instead of a crash. A load that waited for the work runs after it. Returns whether the last of them finished.
    /// </summary>
    protected async Task<bool> RunAsync(Func<Task> work)
    {
        if (IsBusy)
        {
            return false;
        }

        IsBusy = true;
        try
        {
            var finished = await TryAsync(work);
            while (_nextLoad is { } load)
            {
                _nextLoad = null;
                finished = await TryAsync(load);
            }

            return finished;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task<bool> TryAsync(Func<Task> work)
    {
        _lastWork = work;
        ShowMessage(null);
        try
        {
            await work();
            return true;
        }
        catch (DataServiceException exception) when (exception.Kind == ServiceErrorKind.SessionExpired)
        {
            // App has already put the sign-in page on screen, with the "Session expired" notice. Nothing to show or load here.
            _nextLoad = null;
        }
        catch (DataServiceException exception)
        {
            OnFailed(exception);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            ShowFault(exception);
        }

        return false;
    }

    /// <summary>Shows a failed call. The form screens override it to put validation messages next to their fields.</summary>
    protected virtual void OnFailed(DataServiceException exception) => ShowMessage(exception.Message, exception.CanRetry);

    protected void ShowMessage(string? message, bool canRetry = false)
    {
        Message = message;
        CanRetry = canRetry;
    }

    /// <summary>A fault in the app itself. The person can carry on; the developer sees it in the debug output.</summary>
    private void ShowFault(Exception exception) => ShowMessage("Something went wrong in the app. Try again.");

    private Task RetryAsync() => _lastWork is null ? Task.CompletedTask : RunAsync(_lastWork);
}
