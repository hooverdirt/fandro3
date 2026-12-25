namespace Fandro.Core.Tests;

/// <summary>
/// The view model together with the real search library and real files.
/// </summary>
public class SearchTests : IDisposable {
    private readonly string directory;

    public SearchTests() {
        this.directory = Path.Combine(Path.GetTempPath(), "Fandro.Core.Tests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(Path.Combine(this.directory, "sub"));
        File.WriteAllText(Path.Combine(this.directory, "one.txt"), "hello world");
        File.WriteAllText(Path.Combine(this.directory, "README"), "Hello without an extension");
        File.WriteAllText(Path.Combine(this.directory, "sub", "two.txt"), "say hello");
        File.WriteAllText(Path.Combine(this.directory, "sub", "three.cs"), "nothing here");
    }

    public void Dispose() {
        Directory.Delete(this.directory, true);
    }

    private static string[] names(SearchViewModel viewModel) {
        return viewModel.Results.Select(result => result.Name).Order(StringComparer.Ordinal).ToArray();
    }

    [Fact]
    public async Task FindsText_InAllFiles() {
        SearchViewModel viewModel = new SearchViewModel { Folder = this.directory, Pattern = "hello" };

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(new string[] { "README", "one.txt", "two.txt" }, SearchTests.names(viewModel));
        Assert.Equal("3 matches", viewModel.MatchesText);
        Assert.Equal("Done: 4 files scanned", viewModel.ActivityText);
        Assert.Empty(viewModel.Errors);

        SearchResult two = viewModel.Results.Single(result => result.Name == "two.txt");
        Assert.Equal(4, two.Position);
        Assert.Equal(9, two.Size);
        Assert.Equal(Path.Combine(this.directory, "sub"), two.Folder);
        Assert.Equal(Path.Combine(this.directory, "sub", "two.txt"), two.FullPath);
    }

    [Fact]
    public async Task UsesTheOptions() {
        SearchViewModel viewModel = new SearchViewModel {
            Folder = this.directory,
            Pattern = "hello",
            CaseSensitive = true,
            Recursive = false
        };

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(new string[] { "one.txt" }, SearchTests.names(viewModel));
    }

    [Theory]
    [InlineData(false, new string[] { "one.txt" })]
    [InlineData(true, new string[] { ".hidden.txt", "one.txt" })]
    public async Task HiddenFiles_OnlyWhenAskedFor(bool includeHidden, string[] expected) {
        string hidden = Path.Combine(this.directory, ".hidden.txt");
        File.WriteAllText(hidden, "hello from the dark");

        if (OperatingSystem.IsWindows()) {
            File.SetAttributes(hidden, FileAttributes.Hidden);
        }

        SearchViewModel viewModel = new SearchViewModel {
            Folder = this.directory,
            Mask = "*.txt",
            Pattern = "hello",
            Recursive = false,
            IncludeHidden = includeHidden
        };

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(expected, SearchTests.names(viewModel));
    }

    [Fact]
    public async Task EmptySearchText_ListsTheFilesOfTheMask() {
        SearchViewModel viewModel = new SearchViewModel { Folder = this.directory, Mask = "*.txt" };

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(new string[] { "one.txt", "two.txt" }, SearchTests.names(viewModel));
        Assert.All(viewModel.Results, result => Assert.Null(result.Position));
    }

    [Fact]
    public async Task MissingFolder_IsReported() {
        string missing = Path.Combine(this.directory, "missing");
        SearchViewModel viewModel = new SearchViewModel { Folder = missing };

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Contains(missing, Assert.Single(viewModel.Errors));
        Assert.Empty(viewModel.Results);
    }

    [Fact]
    public async Task NewSearch_ClearsTheOldOne() {
        SearchViewModel viewModel = new SearchViewModel { Folder = Path.Combine(this.directory, "missing") };
        await viewModel.StartCommand.ExecuteAsync(null);

        viewModel.Folder = this.directory;
        viewModel.Pattern = "hello";
        await viewModel.StartCommand.ExecuteAsync(null);
        Assert.Empty(viewModel.Errors);

        viewModel.Pattern = "nothing";
        await viewModel.StartCommand.ExecuteAsync(null);
        Assert.Equal(new string[] { "three.cs" }, SearchTests.names(viewModel));
    }
}
