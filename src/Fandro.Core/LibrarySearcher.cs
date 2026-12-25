using FandroSearch.Finders.Matching;
using FandroSearch.Finders.Threading;

namespace Fandro.Core;

/// <summary>
/// Searches with the Fandro library.
/// </summary>
public sealed class LibrarySearcher : ISearcher {
    public Task SearchAsync(SearchRequest request, IProgress<SearchReport> progress, CancellationToken token) {
        FoldersWordFinder finder = new FoldersWordFinder {
            StartFolder = request.Folder,
            Mask = request.Mask,
            Pattern = request.Pattern,
            CaseSensitive = request.CaseSensitive,
            Recursive = request.Recursive,
            IncludeHidden = request.IncludeHidden,
            Conditions = request.Filters ?? new FileFilters()
        };

        return finder.DoWorkAsync(progress, token);
    }
}
