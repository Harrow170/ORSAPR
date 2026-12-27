namespace Jar.ViewModel
{
    using System.Windows.Input;

    /// <summary>Связывает команду интерфейса с действием.</summary>
    /// <param name="execute">Действие команды.</param>
    /// <param name="enabled">Условие доступности команды.</param>
    internal sealed class RelayCommand(Action execute, Func<bool> enabled)
        : ICommand
    {
        /// <summary>
        /// Сигнал WPF о необходимости повторной проверки доступности.
        /// </summary>
        public event EventHandler? CanExecuteChanged;

        /// <summary>Проверяет доступность команды.</summary>
        /// <param name="parameter">Не используется.</param>
        /// <returns>Разрешено ли выполнить действие.</returns>
        public bool CanExecute(object? parameter) => enabled();

        /// <summary>Выполняет доступную команду.</summary>
        /// <param name="parameter">Не используется.</param>
        public void Execute(object? parameter)
        {
            if (enabled())
            {
                execute();
            }
        }

        /// <summary>Уведомляет интерфейс об изменении доступности.</summary>
        public void Refresh() =>
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
