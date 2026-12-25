using FandroSearch.Finders.Threading;

namespace Fandro.Core;

/// <summary>
/// Runs one search in the background. Reports arrive on the thread that searches.
/// </summary>
public interface ISearcher {
    Task SearchAsync(SearchRequest request, IProgress<SearchReport> progress, CancellationToken token);
}
