using System.Windows.Input;

namespace ApexPost.Branch.Mvvm;

/// <summary>A command whose CanExecute answer can be announced as changed, so its button enables or disables.</summary>
public interface IRelayCommand : ICommand
{
    void RaiseCanExecuteChanged();
}

/// <summary>A command that runs a short, synchronous method.</summary>
public sealed class RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null) : IRelayCommand
{
    public RelayCommand(Action execute, Func<bool>? canExecute = null)
        : this(_ => execute(), canExecute is null ? null : _ => canExecute())
    {
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => canExecute?.Invoke(parameter) ?? true;

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            execute(parameter);
        }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
