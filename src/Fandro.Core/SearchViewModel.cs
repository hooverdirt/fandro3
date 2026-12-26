using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Fandro.Core;

/// <summary>
/// The state and commands of the search window.
/// </summary>
public sealed partial class SearchViewModel : ObservableObject {
    // how often the results and the status are brought up to date during a search
    private static readonly TimeSpan updateInterval = TimeSpan.FromMilliseconds(100);

    private const string EveryFile = "*.*";

    private readonly ISearcher searcher;
    private readonly SettingsFile? settingsFile;
    private CancellationTokenSource? cancellation = null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    [NotifyPropertyChangedFor(nameof(HasSeveralFolders))]
    [NotifyPropertyChangedFor(nameof(FolderCount))]
    [NotifyPropertyChangedFor(nameof(FolderLines))]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    [NotifyCanExecuteChangedFor(nameof(StartAndKeepResultsCommand))]
    public partial string Folder { get; set; } = String.Empty;

    [ObservableProperty]
    public partial string Mask { get; set; } = EveryFile;

    [ObservableProperty]
    public partial string Pattern { get; set; } = String.Empty;

    [ObservableProperty]
    public partial bool CaseSensitive { get; set; } = false;

    [ObservableProperty]
    public partial bool Recursive { get; set; } = true;

    [ObservableProperty]
    public partial bool IncludeHidden { get; set; } = false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    [NotifyCanExecuteChangedFor(nameof(StartAndKeepResultsCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
    public partial bool IsSearching { get; private set; } = false;

    /// <summary>
    /// Status bar: the number of rows in the results.
    /// </summary>
    [ObservableProperty]
    public partial string MatchesText { get; private set; } = String.Empty;

    /// <summary>
    /// Status bar: how long the search takes, or took.
    /// </summary>
    [ObservableProperty]
    public partial string ElapsedText { get; private set; } = String.Empty;

    /// <summary>
    /// Status bar: the folder that is being searched and, at the end, how the search went.
    /// </summary>
    [ObservableProperty]
    public partial string ActivityText { get; private set; } = "Ready";

    public ResultCollection Results { get; } = new ResultCollection();

    /// <summary>
    /// How many results are selected. The window keeps this up to date, for the menu.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOneSelected))]
    public partial int SelectedCount { get; set; } = 0;

    public bool HasOneSelected {
        get { return this.SelectedCount == 1; }
    }

    public BatchCollection<string> Errors { get; } = new BatchCollection<string>();

    public FilterList Filters { get; } = new FilterList();

    /// <summary>
    /// The folders of the last searches.
    /// </summary>
    public RecentList RecentFolders { get; }

    public SearchViewModel() : this(new LibrarySearcher()) {
    }

    /// <param name="searcher">Does the searching.</param>
    /// <param name="settingsFile">Where the recent folders are kept. Without it they are forgotten.</param>
    public SearchViewModel(ISearcher searcher, SettingsFile? settingsFile = null) {
        this.searcher = searcher;
        this.settingsFile = settingsFile;

        Settings settings = settingsFile?.Load() ?? new Settings();
        this.RecentFolders = new RecentList(FolderComparer.Instance, settings.RecentFolders);
    }

    public bool CanStart {
        get { return !this.IsSearching && this.FolderCount > 0; }
    }

    public int FolderCount {
        get { return FolderList.Split(this.Folder).Count; }
    }

    public bool HasSeveralFolders {
        get { return this.FolderCount > 1; }
    }

    /// <summary>
    /// The folders, one on every line, or null when there are none.
    /// </summary>
    public string? FolderLines {
        get { return this.FolderCount == 0 ? null : String.Join(Environment.NewLine, FolderList.Split(this.Folder)); }
    }

    /// <summary>
    /// A folder that was picked replaces the one in the box. When there are several, it is added to them.
    /// </summary>
    public void PickFolder(string folder) {
        this.SetFolders(new string[] { folder }, this.HasSeveralFolders);
    }

    /// <summary>
    /// Puts the folders in the box: added to what is there, or instead of it.
    /// </summary>
    public void SetFolders(IEnumerable<string> folders, bool add) {
        List<string> usable = new List<string>();

        foreach (string folder in folders) {
            if (FolderList.CanHold(folder)) {
                usable.Add(folder);
            }
            else {
                this.ReportProblem(SearchViewModel.DescribeSeparatorProblem(folder));
            }
        }

        if (usable.Count > 0) {
            this.Folder = FolderList.Join(FolderList.Combine(
                add ? FolderList.Split(this.Folder) : new List<string>(), usable));
        }
    }

    internal static string DescribeSeparatorProblem(string folder) {
        return $"Can't search a folder with a {FolderList.Separator} in its name: {folder}";
    }

    public void ClearRecentFolders() {
        this.RecentFolders.Clear();
        this.saveSettings();
    }

    private void rememberFolders() {
        // backwards, so the first folder ends up at the top
        foreach (string folder in Enumerable.Reverse(FolderList.Split(this.Folder))) {
            this.RecentFolders.Use(folder);
        }

        this.saveSettings();
    }

    private void saveSettings() {
        try {
            this.settingsFile?.Save(new Settings { RecentFolders = this.RecentFolders.Items.ToList() });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            this.ReportProblem("Can't save the settings: " + ex.Message);
        }
    }

    private bool canStop() {
        return this.IsSearching;
    }

    private bool canClear() {
        return !this.IsSearching;
    }

    /// <summary>
    /// Puts everything back to how the app starts.
    /// </summary>
    [RelayCommand(CanExecute = nameof(canClear))]
    private void Clear() {
        this.Folder = String.Empty;
        this.Mask = EveryFile;
        this.Pattern = String.Empty;
        this.CaseSensitive = false;
        this.Recursive = true;
        this.IncludeHidden = false;
        this.Filters.ClearCommand.Execute(null);

        this.Results.Clear();
        this.Results.ClearSorting();
        this.Errors.Clear();
        this.MatchesText = String.Empty;
        this.ElapsedText = String.Empty;
        this.ActivityText = "Ready";
    }

    /// <summary>
    /// Shows a problem that didn't come from the search library.
    /// </summary>
    public void ReportProblem(string message) {
        this.Errors.Add(message);
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartAsync() {
        this.Results.Clear();
        await this.searchAsync();
    }

    /// <summary>
    /// Adds the new results to the ones that are already there.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartAndKeepResultsAsync() {
        await this.searchAsync();
    }

    private async Task searchAsync() {
        SearchCollector collector = new SearchCollector();
        Stopwatch stopwatch = Stopwatch.StartNew();
        string outcome = "Done";

        this.Errors.Clear();
        this.rememberFolders();
        this.reportFiltersWithoutValue();
        this.IsSearching = true;

        using CancellationTokenSource source = new CancellationTokenSource();
        this.cancellation = source;

        try {
            Task search = this.searcher.SearchAsync(this.createRequest(), collector, source.Token);

            // the awaits come back on the thread of the window, so it can be updated from here
            while (!search.IsCompleted) {
                this.update(collector, stopwatch.Elapsed);
                this.ActivityText = collector.CurrentFolder.Length == 0 ? "Searching" : collector.CurrentFolder;
                await Task.WhenAny(search, Task.Delay(updateInterval));
            }

            await search;
        }
        catch (OperationCanceledException) {
            outcome = "Stopped";
        }
        catch (Exception ex) {
            outcome = "Failed";
            this.Errors.Add(ex.Message);
        }
        finally {
            this.cancellation = null;
            this.update(collector, stopwatch.Elapsed);
            this.ActivityText = collector.Completed == null
                ? outcome : $"{outcome}: {collector.Completed.TotalFilesScanned:N0} files scanned";
            this.IsSearching = false;
        }
    }

    [RelayCommand(CanExecute = nameof(canStop))]
    private void Stop() {
        this.cancellation?.Cancel();
    }

    private void reportFiltersWithoutValue() {
        foreach (int number in this.Filters.GetRowsWithoutValue()) {
            this.ReportProblem($"Filter {number} has no value, so it wasn't used");
        }
    }

    private SearchRequest createRequest() {
        string mask = this.Mask.Trim();

        // For .NET "*.*" only means names with a dot in them, which leaves out files like
        // "README" or "Makefile". People mean every file, as it always was on Windows.
        if (mask.Length == 0 || mask == EveryFile) {
            mask = "*";
        }

        string folders = FolderList.Join(FolderList.Split(this.Folder).Select(FolderList.Expand));

        return new SearchRequest(folders, mask, this.Pattern, this.CaseSensitive, this.Recursive, this.IncludeHidden,
            this.Filters.CreateFilters());
    }

    private void update(SearchCollector collector, TimeSpan elapsed) {
        this.Results.AddRange(collector.TakeResults());
        this.Errors.AddRange(collector.TakeErrors());
        this.MatchesText = this.Results.Count == 1 ? "1 match" : $"{this.Results.Count:N0} matches";
        this.ElapsedText = SearchViewModel.formatElapsed(elapsed);
    }

    private static string formatElapsed(TimeSpan elapsed) {
        return elapsed.TotalMinutes < 1
            ? $"{elapsed.TotalSeconds:0.0} s"
            : elapsed.ToString(elapsed.TotalHours < 1 ? @"m\:ss" : @"h\:mm\:ss");
    }
}
