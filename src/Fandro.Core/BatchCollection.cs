using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Fandro.Core;

/// <summary>
/// An ObservableCollection that can add many items with a single notification.
/// </summary>
public sealed class BatchCollection<T> : ObservableCollection<T> {
    public void AddRange(IReadOnlyCollection<T> items) {
        if (items.Count == 0) {
            return;
        }

        this.CheckReentrancy();

        int start = this.Count;
        List<T> added = new List<T>(items);

        foreach (T item in added) {
            this.Items.Add(item);
        }

        this.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.Count)));
        this.OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        this.OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, added, start));
    }
}
