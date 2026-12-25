using FandroSearch.Finders.Matching;

namespace Fandro.Core.Tests;

/// <summary>
/// The filters, most of them with real files.
/// </summary>
public sealed class FilterTests : IDisposable {
    private const int Created = 0;
    private const int Modified = 1;
    private const int Accessed = 2;
    private const int Size = 3;

    private const int EqualsTo = 0;
    private const int NotEqualsTo = 1;
    private const int GreaterThan = 2;
    private const int LessThan = 3;

    private readonly string root = Directory.CreateTempSubdirectory("fandro").FullName;

    public void Dispose() {
        Directory.Delete(this.root, true);
    }

    private void createFile(string name, int size, DateTime modified) {
        string path = Path.Combine(this.root, name);
        File.WriteAllText(path, new string('x', size));
        File.SetLastWriteTime(path, modified);
    }

    private static FilterRow dateRow(int property, int comparison, DateTime? date) {
        return new FilterRow {
            Property = FilterProperty.All[property],
            Operator = FilterOperator.All[comparison],
            Date = date
        };
    }

    private static FilterRow sizeRow(int comparison, decimal? size, SizeState unit) {
        return new FilterRow {
            Property = FilterProperty.All[FilterTests.Size],
            Operator = FilterOperator.All[comparison],
            Size = size,
            Unit = unit
        };
    }

    private async Task<string> searchAsync(string pattern, bool matchAll, params FilterRow[] rows) {
        SearchViewModel viewModel = new SearchViewModel { Folder = this.root, Pattern = pattern };
        viewModel.Filters.MatchAll = matchAll;

        foreach (FilterRow row in rows) {
            viewModel.Filters.Rows.Add(row);
        }

        await viewModel.StartCommand.ExecuteAsync(null);
        Assert.Empty(viewModel.Errors);

        return String.Join(" ", viewModel.Results.Select(result => result.Name).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(FilterTests.Created, MatcherEnums.MatcherType.FileCreateTime)]
    [InlineData(FilterTests.Modified, MatcherEnums.MatcherType.FileModTime)]
    [InlineData(FilterTests.Accessed, MatcherEnums.MatcherType.FileAccessTime)]
    public void DateRow_MakesADateMatcher(int property, MatcherEnums.MatcherType expected) {
        FilterRow row = FilterTests.dateRow(property, FilterTests.LessThan, new DateTime(2026, 3, 6, 14, 30, 0));

        DateTimeMatcher matcher = Assert.IsType<DateTimeMatcher>(row.CreateMatcher());

        Assert.False(row.IsSize);
        Assert.Equal(expected, matcher.MatcherType);
        Assert.Equal(MatcherEnums.MatcherAction.Less, matcher.MatcherAction);
        Assert.Equal(new DateTime(2026, 3, 6), matcher.CompareValue);
    }

    [Theory]
    [InlineData(FilterTests.EqualsTo, MatcherEnums.MatcherAction.Equals)]
    [InlineData(FilterTests.NotEqualsTo, MatcherEnums.MatcherAction.NotEquals)]
    [InlineData(FilterTests.GreaterThan, MatcherEnums.MatcherAction.Greater)]
    [InlineData(FilterTests.LessThan, MatcherEnums.MatcherAction.Less)]
    public void SizeRow_MakesASizeMatcher(int comparison, MatcherEnums.MatcherAction expected) {
        FilterRow row = FilterTests.sizeRow(comparison, 300, SizeState.KB);

        FileSizeMatcher matcher = Assert.IsType<FileSizeMatcher>(row.CreateMatcher());

        Assert.True(row.IsSize);
        Assert.Equal(expected, matcher.MatcherAction);
        Assert.Equal(300, matcher.CompareValue);
        Assert.Equal(SizeState.KB, matcher.Units);
    }

    [Fact]
    public void ChangingTheProperty_ChangesTheKindOfValue() {
        FilterRow row = new FilterRow();
        List<string?> changes = new List<string?>();
        row.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        Assert.False(row.IsSize);

        row.Property = FilterProperty.All[FilterTests.Size];

        Assert.True(row.IsSize);
        Assert.Contains(nameof(FilterRow.IsSize), changes);
        Assert.IsType<FileSizeMatcher>(row.CreateMatcher());
    }

    [Fact]
    public async Task Search_ByDate() {
        DateTime day = new DateTime(2026, 3, 6);
        this.createFile("before", 1, day.AddMinutes(-1));
        this.createFile("on", 1, day.AddHours(15));
        this.createFile("after", 1, day.AddDays(1));

        async Task<string> find(int comparison) {
            return await this.searchAsync(String.Empty, true, FilterTests.dateRow(FilterTests.Modified, comparison, day));
        }

        Assert.Equal("on", await find(FilterTests.EqualsTo));
        Assert.Equal("after before", await find(FilterTests.NotEqualsTo));
        Assert.Equal("before", await find(FilterTests.LessThan));

        // the day itself too, as in Fandro2
        Assert.Equal("after on", await find(FilterTests.GreaterThan));
    }

    [Fact]
    public async Task Search_GreaterThanToday_FindsAFileOfToday() {
        this.createFile("today", 1, DateTime.Now);

        Assert.Equal("today", await this.searchAsync("x", true,
            FilterTests.dateRow(FilterTests.Modified, FilterTests.GreaterThan, DateTime.Today)));
    }

    [Fact]
    public async Task Search_BySize() {
        this.createFile("empty", 0, DateTime.Now);
        this.createFile("2kb", 2000, DateTime.Now);
        this.createFile("5kb", 5120, DateTime.Now);

        Assert.Equal("empty", await this.searchAsync(String.Empty, true, FilterTests.sizeRow(FilterTests.EqualsTo, 0, SizeState.B)));
        Assert.Equal("2kb", await this.searchAsync(String.Empty, true, FilterTests.sizeRow(FilterTests.EqualsTo, 2, SizeState.KB)));
        Assert.Equal("5kb", await this.searchAsync("x", true, FilterTests.sizeRow(FilterTests.GreaterThan, 2, SizeState.KB)));
    }

    [Fact]
    public async Task Search_TwoFilters_AndOrOr() {
        this.createFile("old-small", 10, new DateTime(2020, 1, 1));
        this.createFile("old-large", 5000, new DateTime(2020, 1, 1));
        this.createFile("new-large", 5000, new DateTime(2026, 1, 1));
        this.createFile("new-small", 10, new DateTime(2026, 1, 1));

        FilterRow[] rows = new FilterRow[] {
            FilterTests.dateRow(FilterTests.Modified, FilterTests.GreaterThan, new DateTime(2025, 1, 1)),
            FilterTests.sizeRow(FilterTests.GreaterThan, 1, SizeState.KB)
        };

        Assert.Equal("new-large", await this.searchAsync("x", true, rows));
        Assert.Equal("new-large new-small old-large", await this.searchAsync("x", false, rows));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Search_WithoutRows_FindsEverything(bool matchAll) {
        this.createFile("a", 1, DateTime.Now);
        this.createFile("b", 0, DateTime.Now);

        Assert.Equal("a b", await this.searchAsync(String.Empty, matchAll));
    }

    [Fact]
    public async Task Search_ARowWithoutValue_IsReported() {
        this.createFile("a", 1, DateTime.Now);
        SearchViewModel viewModel = new SearchViewModel { Folder = this.root };
        viewModel.Filters.Rows.Add(FilterTests.sizeRow(FilterTests.LessThan, 5, SizeState.KB));
        viewModel.Filters.Rows.Add(FilterTests.sizeRow(FilterTests.LessThan, null, SizeState.KB));
        viewModel.Filters.Rows.Add(FilterTests.dateRow(FilterTests.Created, FilterTests.LessThan, null));

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.Single(viewModel.Results);
        Assert.Equal(new string[] {
            "Filter 2 has no value, so it wasn't used", "Filter 3 has no value, so it wasn't used"
        }, viewModel.Errors);
    }

    [Fact]
    public void CreateFilters_IsNotChangedAfterwards() {
        FilterList list = new FilterList();
        Assert.Null(list.CreateFilters());
        list.Rows.Add(FilterTests.sizeRow(FilterTests.EqualsTo, 5, SizeState.B));

        FileFilters filters = list.CreateFilters()!;
        list.Rows[0].Size = 6;
        list.AddCommand.Execute(null);
        list.MatchAll = false;

        Assert.Equal(5, Assert.IsType<FileSizeMatcher>(Assert.Single(filters.Matchers)).CompareValue);
        Assert.Equal(MatcherEnums.MatcherOperator.And, filters.ValidateType);
    }

    [Fact]
    public void Clear_RemovesTheFilters() {
        SearchViewModel viewModel = new SearchViewModel();
        Assert.Equal("File Filters", viewModel.Filters.Title);

        viewModel.Filters.AddCommand.Execute(null);
        viewModel.Filters.AddCommand.Execute(null);
        viewModel.Filters.MatchAll = false;
        Assert.Equal("File Filters (2)", viewModel.Filters.Title);

        viewModel.Filters.RemoveCommand.Execute(viewModel.Filters.Rows[0]);
        Assert.Equal("File Filters (1)", viewModel.Filters.Title);

        viewModel.ClearCommand.Execute(null);
        Assert.Empty(viewModel.Filters.Rows);
        Assert.True(viewModel.Filters.MatchAll);
    }
}
