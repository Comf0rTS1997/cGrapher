using System.ComponentModel;

namespace CGrapher.Core.Common;

/// <summary>Minimal <see cref="INotifyPropertyChanged"/> base for UI-shared state.</summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Stores the value and raises PropertyChanged when it differs; returns whether it changed.</summary>
    protected bool SetProperty<T>(ref T storage, T value, string propertyName)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
        {
            return false;
        }

        storage = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
