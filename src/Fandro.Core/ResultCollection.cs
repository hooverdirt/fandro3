using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Fandro.Core;

/// <summary>
/// The columns of the results.
/// </summary>
public enum ResultColumn {
    Name,
    Folder,
    Position,
    Size,
    Modified,
    Created,
    Accessed
}

/// <summary>
/// The results of the searches, in the order in which they were found, or sorted on a column.
/// New results go to their place in that order.
/// </summary>
public sealed class ResultCollection : ObservableCollection<SearchResult> {
    // everything in the order in which it was found
    private readonly List<SearchResult> found = new List<SearchResult>();

    private IComparer<SearchResult>? comparer = null;

    /// <summary>
    /// The column that the results are sorted on, or null for the order in which they were found.
    /// </summary>
    public ResultColumn? SortColumn { get; private set; } = null;

    public bool IsDescending { get; private set; } = false;

    /// <summary>
    /// Right before results that are already there get another place. A list on the screen forgets
    /// its selection then, so this is the moment to remember it.
    /// </summary>
    public event EventHandler? Reordering;

    /// <summary>
    /// Right after results got another place.
    /// </summary>
    public event EventHandler? Reordered;

    /// <summary>
    /// Sorts on the column, or turns the order around when that is the column already.
    /// </summary>
    public void SortBy(ResultColumn column) {
        this.IsDescending = this.SortColumn == column && !this.IsDescending;
        this.SortColumn = column;
        this.comparer = ResultCollection.createComparer(column, this.IsDescending);

        // Order keeps results with the same value in the order in which they were found
        this.replaceItems(this.found.Order(this.comparer).ToList());
        this.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.SortColumn)));
    }

    /// <summary>
    /// Goes back to the order in which the results were found.
    /// </summary>
    public void ClearSorting() {
        if (this.SortColumn == null) {
            return;
        }

        this.IsDescending = false;
        this.SortColumn = null;
        this.comparer = null;
        this.replaceItems(this.found);
        this.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.SortColumn)));
    }

    /// <summary>
    /// Adds many results with a single notification.
    /// </summary>
    public void AddRange(IReadOnlyCollection<SearchResult> results) {
        if (results.Count == 0) {
            return;
        }

        this.found.AddRange(results);

        if (this.comparer != null) {
            this.replaceItems(ResultCollection.merge(this.Items, results.Order(this.comparer), this.comparer, this.found.Count));
            return;
        }

        this.CheckReentrancy();

        int start = this.Count;
        List<SearchResult> added = new List<SearchResult>(results);
        ((List<SearchResult>)this.Items).AddRange(added);

        this.reportCount();
        this.OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, added, start));
    }

    protected override void ClearItems() {
        this.found.Clear();
        base.ClearItems();
    }

    protected override void InsertItem(int index, SearchResult item) {
        throw new NotSupportedException("Use AddRange, so the result ends up in the right place.");
    }

    protected override void SetItem(int index, SearchResult item) {
        throw new NotSupportedException();
    }

    protected override void RemoveItem(int index) {
        throw new NotSupportedException();
    }

    protected override void MoveItem(int oldIndex, int newIndex) {
        throw new NotSupportedException("Use SortBy.");
    }

    private void replaceItems(IReadOnlyCollection<SearchResult> items) {
        this.CheckReentrancy();
        this.Reordering?.Invoke(this, EventArgs.Empty);

        List<SearchResult> list = (List<SearchResult>)this.Items;
        list.Clear();
        list.AddRange(items);

        this.reportCount();
        this.OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        this.Reordered?.Invoke(this, EventArgs.Empty);
    }

    private void reportCount() {
        this.OnPropertyChanged(new PropertyChangedEventArgs(nameof(this.Count)));
        this.OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
    }

    /// <summary>
    /// Puts a few sorted results between many sorted ones. Much faster than sorting everything again
    /// for every handful of new results.
    /// </summary>
    private static List<SearchResult> merge(
        IList<SearchResult> current, IEnumerable<SearchResult> added, IComparer<SearchResult> comparer, int count) {

        List<SearchResult> source = (List<SearchResult>)current;
        List<SearchResult> merged = new List<SearchResult>(count);
        int copied = 0;

        foreach (SearchResult result in added) {
            // the first one that has to come after it, so equal ones keep the order of finding
            int low = copied;
            int high = source.Count;

            while (low < high) {
                int middle = low + (high - low) / 2;

                if (comparer.Compare(source[middle], result) <= 0) {
                    low = middle + 1;
                }
                else {
                    high = middle;
                }
            }

            merged.AddRange(source.GetRange(copied, low - copied));
            merged.Add(result);
            copied = low;
        }

        merged.AddRange(source.GetRange(copied, source.Count - copied));
        return merged;
    }

    private static IComparer<SearchResult> createComparer(ResultColumn column, bool isDescending) {
        StringComparer text = StringComparer.CurrentCultureIgnoreCase;

        Comparison<SearchResult> compare = column switch {
            ResultColumn.Name => (x, y) => text.Compare(x.Name, y.Name),
            ResultColumn.Folder => (x, y) => text.Compare(x.Folder, y.Folder),
            // null, so without a position, is less than any number
            ResultColumn.Position => (x, y) => Nullable.Compare(x.Position, y.Position),
            ResultColumn.Size => (x, y) => x.Size.CompareTo(y.Size),
            ResultColumn.Modified => (x, y) => x.Modified.CompareTo(y.Modified),
            ResultColumn.Created => (x, y) => x.Created.CompareTo(y.Created),
            ResultColumn.Accessed => (x, y) => x.Accessed.CompareTo(y.Accessed),
            _ => throw new ArgumentOutOfRangeException(nameof(column))
        };

        return Comparer<SearchResult>.Create(isDescending ? (x, y) => compare(y, x) : compare);
    }
}
