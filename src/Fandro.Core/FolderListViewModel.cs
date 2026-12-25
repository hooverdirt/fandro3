using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Fandro.Core;

/// <summary>
/// A folder in the folder list window.
/// </summary>
public sealed partial class FolderRow : ObservableObject {
    public string Folder { get; }

    /// <summary>
    /// The folder isn't there now. It may stay in the list, because a disk can be disconnected for a while.
    /// </summary>
    [ObservableProperty]
    public partial bool IsMissing { get; private set; } = false;

    public FolderRow(string folder) {
        this.Folder = folder;
    }

    /// <summary>
    /// Looks on another thread, because a network drive that is gone can take a long time to answer.
    /// </summary>
    public async Task CheckAsync() {
        string folder = FolderList.Expand(this.Folder);
        this.IsMissing = !await Task.Run(() => Directory.Exists(folder));
    }
}

/// <summary>
/// The state of the folder list window.
/// </summary>
public sealed partial class FolderListViewModel : ObservableObject {
    public ObservableCollection<FolderRow> Rows { get; } = new ObservableCollection<FolderRow>();

    /// <summary>
    /// The box where a folder can be typed.
    /// </summary>
    [ObservableProperty]
    public partial string NewFolder { get; set; } = String.Empty;

    /// <summary>
    /// Why a folder wasn't added.
    /// </summary>
    [ObservableProperty]
    public partial string Message { get; private set; } = String.Empty;

    public FolderListViewModel(string folders) {
        this.Add(FolderList.Split(folders));
        this.Message = String.Empty;
    }

    /// <summary>
    /// All folders, with a ; between them.
    /// </summary>
    public string Text {
        get { return FolderList.Join(this.Rows.Select(row => row.Folder)); }
    }

    public void Add(IEnumerable<string> folders) {
        this.Message = String.Empty;

        foreach (string folder in folders) {
            if (!FolderList.CanHold(folder)) {
                this.Message = SearchViewModel.DescribeSeparatorProblem(folder);
            }
            else if (this.Rows.Any(row => FolderComparer.Instance.Equals(row.Folder, folder))) {
                this.Message = "Already in the list: " + folder;
            }
            else {
                FolderRow row = new FolderRow(folder);
                this.Rows.Add(row);
                _ = row.CheckAsync();
            }
        }
    }

    /// <summary>
    /// Adds what is in the box. That can be several folders, with a ; between them.
    /// </summary>
    public void AddNewFolder() {
        this.Add(FolderList.Split(this.NewFolder));
        this.NewFolder = String.Empty;
    }

    public void ReportProblem(string message) {
        this.Message = message;
    }

    public void Remove(IEnumerable<FolderRow> rows) {
        foreach (FolderRow row in rows.ToList()) {
            this.Rows.Remove(row);
        }
    }

    /// <summary>
    /// Moves the rows one place up (-1) or down (1). Rows that are already at the end stay there.
    /// </summary>
    public void Move(IEnumerable<FolderRow> rows, int direction) {
        HashSet<FolderRow> moving = rows.ToHashSet();
        IEnumerable<int> indexes = Enumerable.Range(0, this.Rows.Count);

        // start at the side they move to, so they don't jump over each other
        foreach (int index in direction < 0 ? indexes : indexes.Reverse()) {
            int target = index + direction;

            if (target >= 0 && target < this.Rows.Count
                && moving.Contains(this.Rows[index]) && !moving.Contains(this.Rows[target])) {
                this.Rows.Move(index, target);
            }
        }
    }
}
