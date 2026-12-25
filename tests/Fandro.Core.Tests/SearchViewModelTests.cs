using System.Collections.Specialized;
using FandroSearch.Finders.Threading;

namespace Fandro.Core.Tests;

/// <summary>
/// The view model on its own, with a searcher that does what the test tells it to.
/// </summary>
public class SearchViewModelTests {
    private sealed class FakeSearcher : ISearcher {
        private readonly TaskCompletionSource finish = new TaskCompletionSource();

        public SearchRequest? Request { get; private set; }
        public List<SearchReport> Reports { get; } = new List<SearchReport>();

        public async Task SearchAsync(SearchRequest request, IProgress<SearchReport> progress, CancellationToken token) {
            this.Request = request;

            foreach (SearchReport report in this.Reports) {
                progress.Report(report);
            }

            await this.finish.Task.WaitAsync(token);
        }

        public void Finish() {
            this.finish.TrySetResult();
        }

        public void Fail(Exception exception) {
            this.finish.TrySetException(exception);
        }
    }

    private static FileMatchReport match() {
        return new FileMatchReport(new FileInfo(typeof(SearchViewModelTests).Assembly.Location), 5);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("somewhere", true)]
    public void Start_NeedsAFolder(string folder, bool expected) {
        SearchViewModel viewModel = new SearchViewModel(new FakeSearcher()) { Folder = folder };

        Assert.Equal(expected, viewModel.StartCommand.CanExecute(null));
        Assert.False(viewModel.StopCommand.CanExecute(null));
    }

    [Fact]
    public async Task WhileSearching_OnlyStopIsAvailable() {
        FakeSearcher searcher = new FakeSearcher();
        SearchViewModel viewModel = new SearchViewModel(searcher) { Folder = "somewhere" };

        Task search = viewModel.StartCommand.ExecuteAsync(null);

        Assert.True(viewModel.IsSearching);
        Assert.False(viewModel.StartCommand.CanExecute(null));
        Assert.True(viewModel.StopCommand.CanExecute(null));

        searcher.Finish();
        await search;

        Assert.False(viewModel.IsSearching);
        Assert.True(viewModel.StartCommand.CanExecute(null));
        Assert.False(viewModel.StopCommand.CanExecute(null));
    }

    [Theory]
    [InlineData("", "*")]
    [InlineData("  ", "*")]
    [InlineData("*.*", "*")]
    [InlineData(" *.cs ", "*.cs")]
    public async Task Start_CleansUpTheMask(string mask, string expected) {
        FakeSearcher searcher = new FakeSearcher();
        searcher.Finish();
        SearchViewModel viewModel = new SearchViewModel(searcher) { Folder = " somewhere ", Mask = mask, Pattern = " x " };

        await viewModel.StartCommand.ExecuteAsync(null);

        // spaces in the search text are part of what the user is looking for
        Assert.Equal(new SearchRequest("somewhere", expected, " x ", false, true, false), searcher.Request);
    }

    [Fact]
    public async Task Stop_KeepsTheResults() {
        FakeSearcher searcher = new FakeSearcher();
        searcher.Reports.Add(SearchViewModelTests.match());
        SearchViewModel viewModel = new SearchViewModel(searcher) { Folder = "somewhere" };

        Task search = viewModel.StartCommand.ExecuteAsync(null);
        viewModel.StopCommand.Execute(null);
        await search;

        Assert.Single(viewModel.Results);
        Assert.Equal("1 match", viewModel.MatchesText);
        Assert.Equal("Stopped", viewModel.ActivityText);
        Assert.Empty(viewModel.Errors);
    }

    [Fact]
    public async Task Clear_PutsEverythingBack() {
        FakeSearcher searcher = new FakeSearcher();
        searcher.Reports.Add(SearchViewModelTests.match());
        searcher.Reports.Add(new ErrorReport("Something went wrong"));
        SearchViewModel viewModel = new SearchViewModel(searcher) {
            Folder = "somewhere",
            Mask = "*.cs",
            Pattern = "x",
            CaseSensitive = true,
            Recursive = false,
            IncludeHidden = true
        };

        Task search = viewModel.StartCommand.ExecuteAsync(null);
        Assert.False(viewModel.ClearCommand.CanExecute(null));

        searcher.Finish();
        await search;
        Assert.True(viewModel.ClearCommand.CanExecute(null));
        viewModel.ClearCommand.Execute(null);

        SearchViewModel fresh = new SearchViewModel(searcher);
        Assert.Equal(fresh.Folder, viewModel.Folder);
        Assert.Equal(fresh.Mask, viewModel.Mask);
        Assert.Equal(fresh.Pattern, viewModel.Pattern);
        Assert.Equal(fresh.CaseSensitive, viewModel.CaseSensitive);
        Assert.Equal(fresh.Recursive, viewModel.Recursive);
        Assert.Equal(fresh.IncludeHidden, viewModel.IncludeHidden);
        Assert.Equal(fresh.MatchesText, viewModel.MatchesText);
        Assert.Equal(fresh.ElapsedText, viewModel.ElapsedText);
        Assert.Equal(fresh.ActivityText, viewModel.ActivityText);
        Assert.Empty(viewModel.Results);
        Assert.Empty(viewModel.Errors);
    }

    [Fact]
    public async Task StartAndKeepResults_AddsToTheResults() {
        FakeSearcher searcher = new FakeSearcher();
        searcher.Reports.Add(SearchViewModelTests.match());
        searcher.Finish();
        SearchViewModel viewModel = new SearchViewModel(searcher);
        Assert.False(viewModel.StartAndKeepResultsCommand.CanExecute(null));
        viewModel.Folder = "somewhere";

        await viewModel.StartCommand.ExecuteAsync(null);
        await viewModel.StartAndKeepResultsCommand.ExecuteAsync(null);
        Assert.Equal(2, viewModel.Results.Count);
        Assert.Equal("2 matches", viewModel.MatchesText);

        await viewModel.StartCommand.ExecuteAsync(null);
        Assert.Single(viewModel.Results);
    }

    [Fact]
    public async Task Status_ShowsTheFolderDuringASearch() {
        FakeSearcher searcher = new FakeSearcher();
        searcher.Reports.Add(new StatusReport("Processing: the current folder"));
        SearchViewModel viewModel = new SearchViewModel(searcher) { Folder = "somewhere" };
        Assert.Equal("Ready", viewModel.ActivityText);

        Task search = viewModel.StartCommand.ExecuteAsync(null);
        Assert.Equal("the current folder", viewModel.ActivityText);
        Assert.Equal("0 matches", viewModel.MatchesText);
        Assert.NotEqual(String.Empty, viewModel.ElapsedText);

        searcher.Finish();
        await search;
        Assert.Equal("Done", viewModel.ActivityText);
    }

    [Fact]
    public async Task UnexpectedFailure_IsShown() {
        FakeSearcher searcher = new FakeSearcher();
        searcher.Fail(new IOException("The disk is gone"));
        SearchViewModel viewModel = new SearchViewModel(searcher) { Folder = "somewhere" };

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal("The disk is gone", Assert.Single(viewModel.Errors));
        Assert.Equal("Failed", viewModel.ActivityText);
        Assert.True(viewModel.StartCommand.CanExecute(null));
    }

    [Fact]
    public async Task Results_ArriveInOneBatch() {
        FakeSearcher searcher = new FakeSearcher();
        searcher.Finish();

        for (int i = 0; i < 1000; i++) {
            searcher.Reports.Add(SearchViewModelTests.match());
        }

        SearchViewModel viewModel = new SearchViewModel(searcher) { Folder = "somewhere" };
        List<int> batches = new List<int>();
        viewModel.Results.CollectionChanged += (sender, e) => {
            if (e.Action == NotifyCollectionChangedAction.Add) {
                batches.Add(e.NewItems!.Count);
            }
        };

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(1000, Assert.Single(batches));
        Assert.Equal(1000, viewModel.Results.Count);
    }
}
