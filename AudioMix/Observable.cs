using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AudioMix
{
    internal abstract class Observable : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void Raise([CallerMemberName] string property = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));

        /// <summary>Stores a value and announces it, only when it differs.</summary>
        protected bool Set<T>(ref T field, T value, [CallerMemberName] string property = null)
        {
            if (Equals(field, value))
            {
                return false;
            }
            field = value;
            Raise(property);
            return true;
        }
    }
}
