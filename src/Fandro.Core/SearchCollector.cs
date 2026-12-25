using System.Collections.Concurrent;
using FandroSearch.Finders.Threading;

namespace Fandro.Core;

/// <summary>
/// Takes the reports from the searching thread and holds them until the window asks for them.
/// </summary>
internal sealed class SearchCollector : IProgress<SearchReport> {
    // what the library puts in front of the folder it is working on
    private const string FolderPrefix = "Processing: ";

    private readonly ConcurrentQueue<SearchResult> results = new ConcurrentQueue<SearchResult>();
    private readonly ConcurrentQueue<string> errors = new ConcurrentQueue<string>();
    private volatile string currentFolder = String.Empty;
    private volatile SearchCompletedReport? completed = null;

    public string CurrentFolder {
        get { return this.currentFolder; }
    }

    /// <summary>
    /// Set once the library has finished by itself, so not after Stop.
    /// </summary>
    public SearchCompletedReport? Completed {
        get { return this.completed; }
    }

    public void Report(SearchReport value) {
        switch (value) {
            case FileMatchReport match:
                this.results.Enqueue(new SearchResult(match.FileInfo, match.Position));
                break;
            case ErrorReport error:
                this.errors.Enqueue(error.Message);
                break;
            case StatusReport status when status.Text.StartsWith(FolderPrefix, StringComparison.Ordinal):
                this.currentFolder = status.Text.Substring(FolderPrefix.Length);
                break;
            case SearchCompletedReport report:
                this.completed = report;
                break;
        }
    }

    public List<SearchResult> TakeResults() {
        return SearchCollector.takeAll(this.results);
    }

    public List<string> TakeErrors() {
        return SearchCollector.takeAll(this.errors);
    }

    private static List<T> takeAll<T>(ConcurrentQueue<T> queue) {
        List<T> items = new List<T>();

        while (queue.TryDequeue(out T? item)) {
            items.Add(item);
        }

        return items;
    }
}
