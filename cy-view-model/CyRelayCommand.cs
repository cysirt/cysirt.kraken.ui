using System.Windows.Input;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Command that runs an action, re-evaluated by WPF on input.
    /// </summary>
    internal sealed class CyRelayCommand(Action execute, Func<bool>? canExecute = null) : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;

        public void Execute(object? parameter) => execute();
    }
}
