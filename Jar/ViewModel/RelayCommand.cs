namespace Jar.ViewModel
{
    using System.Windows.Input;

    /// <summary>Связывает команду интерфейса с действием.</summary>
    internal sealed class RelayCommand(Action execute, Func<bool> enabled) : ICommand
    {
        public event EventHandler? CanExecuteChanged;
        /// <summary>Проверяет доступность команды.</summary>
        public bool CanExecute(object? parameter) => enabled();
        /// <summary>Выполняет доступную команду.</summary>
        public void Execute(object? parameter)
        {
            if (enabled())
            {
                execute();
            }
        }

        /// <summary>Уведомляет интерфейс об изменении доступности.</summary>
        public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
