using System;
using System.Windows.Input;

namespace AudioMix
{
    /// <summary>An action that a button can carry out. It is always available.</summary>
    internal sealed class Command : ICommand
    {
        private readonly Action _action;

        public Command(Action action)
        {
            _action = action;
        }

        event EventHandler ICommand.CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object parameter) => true;

        public void Execute(object parameter = null) => _action();
    }
}
