namespace Fandro.Core.Tests;

/// <summary>
/// Everything about selecting folders, with real folders where the disk matters.
/// </summary>
public sealed class FolderTests : IDisposable {
    private readonly string root = Directory.CreateTempSubdirectory("fandro").FullName;

    public void Dispose() {
        Directory.Delete(this.root, true);
    }

    private string createFolder(params string[] names) {
        return Directory.CreateDirectory(Path.Combine(this.root, Path.Combine(names))).FullName;
    }

    private static List<string> suggest(string text, int? caret = null) {
        return FolderSuggestions.Find(text, caret ?? text.Length, CancellationToken.None)
            .Select(suggestion => suggestion.Text).ToList();
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("  ", "")]
    [InlineData(" ; ;; ", "")]
    [InlineData("one", "one")]
    [InlineData(" one ;; two;", "one|two")]
    [InlineData("\"with quotes\"; \"two\"", "with quotes|two")]
    public void Split_LeavesOutWhatIsEmpty(string? text, string expected) {
        Assert.Equal(expected, String.Join("|", FolderList.Split(text)));
    }

    [Fact]
    public void Join_IsTheOppositeOfSplit() {
        Assert.Equal("one;two", FolderList.Join(FolderList.Split("one; two")));
    }

    [Fact]
    public void Combine_KeepsEveryFolderOnce() {
        string one = this.createFolder("one");
        string two = this.createFolder("two");

        Assert.Equal(new string[] { one, two }, FolderList.Combine(
            new string[] { one }, new string[] { one + Path.DirectorySeparatorChar, two, Path.Combine(two, "..", "one") }));
    }

    [Fact]
    public void Compare_UpperAndLowerCase() {
        string folder = this.createFolder("Folder");
        bool ignoresCase = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();

        Assert.Equal(ignoresCase, FolderComparer.Instance.Equals(folder, folder.ToUpperInvariant()));
    }

    [Fact]
    public void Expand_HomeFolder() {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        bool isUsed = !OperatingSystem.IsWindows();

        Assert.Equal(isUsed ? home : "~", FolderList.Expand("~"));
        Assert.Equal(isUsed ? home + "/x" : "~/x", FolderList.Expand("~/x"));
        Assert.Equal("~x", FolderList.Expand("~x"));
    }

    [Fact]
    public void Suggestions_FitWhatIsTyped() {
        string fandro2 = this.createFolder("Fandro2");
        string fandro = this.createFolder("fandro");
        this.createFolder("other");
        File.WriteAllText(Path.Combine(this.root, "fandro.txt"), String.Empty);

        Assert.Equal(new string[] { fandro, fandro2 }, FolderTests.suggest(Path.Combine(this.root, "FAN")));
        Assert.Equal(3, FolderTests.suggest(this.root + Path.DirectorySeparatorChar).Count);
    }

    [Fact]
    public void Suggestions_AfterASeparator() {
        string one = this.createFolder("one");
        string two = this.createFolder("two");
        string typed = Path.Combine(this.root, "t");

        Assert.Equal(one + "; " + two, Assert.Single(FolderTests.suggest(one + "; " + typed)));
        Assert.Empty(FolderTests.suggest(one + ";"));
    }

    [Fact]
    public void Suggestions_InTheMiddleOfTheText() {
        string one = this.createFolder("one");
        string typed = Path.Combine(this.root, "o");

        Assert.Equal(one + ";elsewhere", Assert.Single(FolderTests.suggest(typed + ";elsewhere", typed.Length)));
    }

    [Fact]
    public void Suggestions_HiddenFoldersOnlyByName() {
        string hidden = this.createFolder(".hidden");
        File.SetAttributes(hidden, File.GetAttributes(hidden) | FileAttributes.Hidden);

        Assert.Empty(FolderTests.suggest(this.root + Path.DirectorySeparatorChar));
        Assert.Equal(hidden, Assert.Single(FolderTests.suggest(Path.Combine(this.root, ".h"))));
    }

    [Theory]
    [InlineData("")]
    [InlineData("no path")]
    [InlineData("\0/\0")]
    public void Suggestions_NothingToFind(string text) {
        Assert.Empty(FolderTests.suggest(text));
        Assert.Empty(FolderTests.suggest(Path.Combine(this.root, "missing", "x")));
    }

    [Fact]
    public void HasName_OnlyAfterTheSeparator() {
        string parent = this.root + Path.DirectorySeparatorChar;

        Assert.False(FolderSuggestions.HasName(String.Empty, 0));
        Assert.False(FolderSuggestions.HasName(parent, parent.Length));
        Assert.True(FolderSuggestions.HasName(parent + "x", parent.Length + 1));
        Assert.False(FolderSuggestions.HasName(parent + "x;", parent.Length + 2));
    }

    [Fact]
    public void RecentList_NewestFirstAndNotTooMany() {
        RecentList list = new RecentList(FolderComparer.Instance, new string[] { "/a", "/a/", "/b" });
        Assert.Equal(new string[] { "/a", "/b" }, list.Items);

        list.Use("/b/");
        Assert.Equal(new string[] { "/b/", "/a" }, list.Items);

        for (int i = 0; i < 30; i++) {
            list.Use("/folder" + i);
        }

        Assert.Equal(RecentList.MaxCount, list.Items.Count);
        Assert.Equal("/folder29", list.Items[0]);

        list.Clear();
        Assert.Empty(list.Items);
    }

    [Fact]
    public void Settings_SaveAndLoad() {
        string path = Path.Combine(this.root, "new", "settings.json");
        SettingsFile file = new SettingsFile(path);
        Assert.Empty(file.Load().RecentFolders);

        file.Save(new Settings { RecentFolders = new List<string> { "/first" } });
        file.Save(new Settings { RecentFolders = new List<string> { "/één", "/two" } });

        Assert.Equal(new string[] { "/één", "/two" }, new SettingsFile(path).Load().RecentFolders);
        Assert.Equal(path, Assert.Single(Directory.GetFiles(Path.GetDirectoryName(path)!)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"RecentFolders\": [ \"/a\"")]
    [InlineData("null")]
    [InlineData("{ \"RecentFolders\": null }")]
    [InlineData("{ \"RecentFolders\": [ null, \"\" ] }")]
    [InlineData("{ \"RecentFolders\": 5 }")]
    public void Settings_DamagedFile(string content) {
        string path = Path.Combine(this.root, "settings.json");
        File.WriteAllText(path, content);

        Assert.Empty(new SettingsFile(path).Load().RecentFolders);
    }

    [Fact]
    public void PickFolder_ReplacesOneAndAddsToSeveral() {
        SearchViewModel viewModel = new SearchViewModel();
        Assert.Null(viewModel.FolderLines);

        viewModel.PickFolder("/a");
        viewModel.PickFolder("/b");
        Assert.Equal("/b", viewModel.Folder);
        Assert.False(viewModel.HasSeveralFolders);

        viewModel.SetFolders(new string[] { "/c" }, true);
        viewModel.PickFolder("/d");
        viewModel.PickFolder("/b");
        Assert.Equal("/b;/c;/d", viewModel.Folder);
        Assert.Equal(3, viewModel.FolderCount);
        Assert.Equal(String.Join(Environment.NewLine, "/b", "/c", "/d"), viewModel.FolderLines);

        viewModel.SetFolders(new string[] { "/e", "/f" }, false);
        Assert.Equal("/e;/f", viewModel.Folder);
    }

    [Fact]
    public void PickFolder_WithASeparatorInItsName() {
        SearchViewModel viewModel = new SearchViewModel { Folder = "/a" };

        viewModel.PickFolder("/b;c");

        Assert.Equal("/a", viewModel.Folder);
        Assert.Contains("/b;c", Assert.Single(viewModel.Errors));
    }

    [Fact]
    public async Task Search_InSeveralFolders_AndRemembersThem() {
        string one = this.createFolder("one");
        string two = this.createFolder("two");
        this.createFolder("three");

        foreach (string name in new string[] { "one", "two", "three" }) {
            File.WriteAllText(Path.Combine(this.root, name, name + ".txt"), "text");
        }

        SettingsFile file = new SettingsFile(Path.Combine(this.root, "settings.json"));
        SearchViewModel viewModel = new SearchViewModel(new LibrarySearcher(), file) { Folder = $" \"{one}\" ; {two};" };
        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Equal(new string[] { "one.txt", "two.txt" }, viewModel.Results.Select(result => result.Name).Order());
        Assert.Empty(viewModel.Errors);

        SearchViewModel next = new SearchViewModel(new LibrarySearcher(), file);
        Assert.Equal(new string[] { one, two }, next.RecentFolders.Items);

        next.ClearRecentFolders();
        Assert.Empty(file.Load().RecentFolders);
    }

    [Fact]
    public async Task Search_WhenTheSettingsCantBeSaved() {
        string path = Path.Combine(this.createFolder("one"), "file");
        File.WriteAllText(path, "text");

        // a file is in the way of the folder
        SettingsFile file = new SettingsFile(Path.Combine(path, "settings.json"));
        SearchViewModel viewModel = new SearchViewModel(new LibrarySearcher(), file) { Folder = this.root };
        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Single(viewModel.Results);
        Assert.StartsWith("Can't save the settings", Assert.Single(viewModel.Errors));
    }

    [Fact]
    public void FolderListWindow_AddAndRemove() {
        FolderListViewModel viewModel = new FolderListViewModel("/a; /b;/a");
        Assert.Equal("/a;/b", viewModel.Text);
        Assert.Equal(String.Empty, viewModel.Message);

        viewModel.NewFolder = "/c;/b/";
        viewModel.AddNewFolder();
        Assert.Equal("/a;/b;/c", viewModel.Text);
        Assert.Equal("Already in the list: /b/", viewModel.Message);
        Assert.Equal(String.Empty, viewModel.NewFolder);

        viewModel.Add(new string[] { "/d;e" });
        Assert.Equal(3, viewModel.Rows.Count);
        Assert.Contains("/d;e", viewModel.Message);

        viewModel.Remove(viewModel.Rows.Take(2));
        Assert.Equal("/c", viewModel.Text);
    }

    [Theory]
    [InlineData("b", -1, "b;a;c;d")]
    [InlineData("a", -1, "a;b;c;d")]
    [InlineData("ab", -1, "a;b;c;d")]
    [InlineData("bd", -1, "b;a;d;c")]
    [InlineData("bc", 1, "a;d;b;c")]
    [InlineData("ad", 1, "b;a;c;d")]
    public void FolderListWindow_Move(string selected, int direction, string expected) {
        FolderListViewModel viewModel = new FolderListViewModel("a;b;c;d");

        viewModel.Move(viewModel.Rows.Where(row => selected.Contains(row.Folder)), direction);

        Assert.Equal(expected, viewModel.Text);
    }

    [Fact]
    public async Task FolderRow_MarksAMissingFolder() {
        FolderRow present = new FolderRow(this.root);
        FolderRow missing = new FolderRow(Path.Combine(this.root, "missing"));

        await present.CheckAsync();
        await missing.CheckAsync();

        Assert.False(present.IsMissing);
        Assert.True(missing.IsMissing);
    }
}
