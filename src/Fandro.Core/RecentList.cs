using System.Collections.ObjectModel;

namespace Fandro.Core;

/// <summary>
/// The texts that were used last, the newest first.
/// </summary>
public sealed class RecentList {
    public const int MaxCount = 20;

    private readonly ObservableCollection<string> items = new ObservableCollection<string>();
    private readonly IEqualityComparer<string> comparer;

    public ReadOnlyObservableCollection<string> Items { get; }

    public RecentList(IEqualityComparer<string> comparer, IEnumerable<string> items) {
        this.comparer = comparer;
        this.Items = new ReadOnlyObservableCollection<string>(this.items);

        foreach (string item in items.Distinct(comparer).Take(RecentList.MaxCount)) {
            this.items.Add(item);
        }
    }

    /// <summary>
    /// Puts the text at the top. It is never in the list twice.
    /// </summary>
    public void Use(string item) {
        for (int i = this.items.Count - 1; i >= 0; i--) {
            if (this.comparer.Equals(this.items[i], item)) {
                this.items.RemoveAt(i);
            }
        }

        this.items.Insert(0, item);

        while (this.items.Count > RecentList.MaxCount) {
            this.items.RemoveAt(this.items.Count - 1);
        }
    }

    public void Clear() {
        this.items.Clear();
    }
}
