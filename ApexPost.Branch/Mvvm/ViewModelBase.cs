using System.Diagnostics;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.Mvvm;

/// <summary>
/// What every screen's ViewModel shares: the busy flag, the message shown when something fails, a retry, and the way to the
/// device's settings. A call to the data service or to a device feature goes through <see cref="RunAsync"/>, and every step to
/// another page through <see cref="GuardAsync"/>. Neither lets an error out, because the Toolkit's commands would pass it on
/// and the app would close.
/// </summary>
public abstract partial class ViewModelBase : ObservableObject
{
    private Func<Task>? _lastWork;
    private Func<Task>? _nextLoad;
    private Func<Task<bool>>? _isSolved;

    /// <summary>True while a call runs. The screen's buttons are disabled meanwhile.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyCanExecuteChangedFor(nameof(RetryCommand))]
    public partial bool IsBusy { get; private set; }

    /// <summary>What went wrong last, in words for the person at the counter. Null when nothing did.</summary>
    [ObservableProperty]
    public partial string? Message { get; private set; }

    /// <summary>True when trying the same call again could help: the server was unreachable, or there was no GPS fix.</summary>
    [ObservableProperty]
    public partial bool CanRetry { get; private set; }

    /// <summary>True when a permission is missing, so the way out is the app's page in the device's settings.</summary>
    [ObservableProperty]
    public partial bool CanOpenSettings { get; private set; }

    /// <summary>The CanExecute of every command that calls the API.</summary>
    public bool IsIdle => !IsBusy;

    /// <summary>The commands that depend on <see cref="IsIdle"/>. A generated attribute cannot reach them from this class.</summary>
    protected virtual IEnumerable<IRelayCommand> BusyCommands => [];

    /// <summary>Asks every button of the screen to check again whether it may be pressed.</summary>
    protected void RefreshCommands()
    {
        foreach (var command in BusyCommands)
        {
            command.NotifyCanExecuteChanged();
        }
    }

    /// <summary>
    /// Runs work that calls the API or the device: sets <see cref="IsBusy"/>, clears the old message, and turns a failure into
    /// a message. A load that waited for the work runs after it. Returns whether the last of them finished.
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

    /// <summary>
    /// The load of a page that appears. While another call runs it is not refused, as a button is, but waits and loads when
    /// that call ends: the call may have asked for something else, such as the list before a dashboard card chose a status.
    /// </summary>
    protected Task LoadOnAppearingAsync(Func<Task> load)
    {
        if (!IsBusy)
        {
            return RunAsync(load);
        }

        _nextLoad = load;
        return Task.CompletedTask;
    }

    /// <summary>Runs a step that needs no answer from the API, such as opening a page. It works while the screen is loading.</summary>
    protected async Task GuardAsync(Func<Task> step)
    {
        try
        {
            await step();
        }
        catch (Exception exception)
        {
            ShowFault(exception);
        }
    }

    /// <summary>Shows a failed call. The form screens override it to put validation messages next to their fields.</summary>
    protected virtual void OnFailed(DataServiceException exception) => ShowMessage(exception.Message, exception.CanRetry);

    protected void ShowMessage(string? message, bool canRetry = false, bool canOpenSettings = false)
    {
        Message = message;
        CanRetry = canRetry;
        CanOpenSettings = canOpenSettings;
    }

    partial void OnIsBusyChanged(bool value) => RefreshCommands();

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task RetryAsync() => _lastWork is null ? Task.CompletedTask : RunAsync(_lastWork);

    [RelayCommand]
    private Task OpenSettingsAsync() => GuardAsync(() =>
    {
        if (Application.Current?.Windows.FirstOrDefault() is { } window)
        {
            window.Activated -= OnBackFromSettings;
            window.Activated += OnBackFromSettings;
        }

        AppInfo.Current.ShowSettingsUI();
        return Task.CompletedTask;
    });

    /// <summary>
    /// The person is back from the settings. If they allowed there what was missing, the same work runs again, so the page does
    /// not go on saying that it is blocked. If they did not, the message stays and nobody is asked a second time.
    /// </summary>
    private async void OnBackFromSettings(object? sender, EventArgs e)
    {
        ((Window)sender!).Activated -= OnBackFromSettings;
        await GuardAsync(async () =>
        {
            if (CanOpenSettings && IsIdle && (_isSolved is null || await _isSolved()))
            {
                await RetryAsync();
            }
        });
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
        catch (DeviceFeatureException exception)
        {
            _isSolved = exception.IsSolved;
            ShowMessage(exception.Message, exception.CanRetry, exception.CanOpenSettings);
        }
        catch (Exception exception)
        {
            ShowFault(exception);
        }

        return false;
    }

    /// <summary>A fault in the app itself. The person can carry on; the developer sees it in the debug output.</summary>
    private void ShowFault(Exception exception)
    {
        Debug.WriteLine(exception);
        ShowMessage("Something went wrong in the app. Try again.");
    }
}
