using System.Windows.Input;

namespace Jar.ViewModel;

internal sealed class RelayCommand(Action execute, Func<bool> enabled) : ICommand
{
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => enabled();
    public void Execute(object? parameter)
    {
        if (enabled()) execute();
    }

    public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
