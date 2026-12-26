using System.Collections.Specialized;
using System.Globalization;

namespace Fandro.Core.Tests;

/// <summary>
/// Sorting and exporting the results.
/// </summary>
public class ResultTests {
    private static readonly DateTime day = new DateTime(2026, 12, 26, 6, 21, 0);

    private static SearchResult create(string name, long size = 0, long? position = null, string folder = "/f", int days = 0) {
        return new SearchResult(name, folder, position, size, day.AddDays(days), day.AddDays(-days), day.AddDays(days * 2));
    }

    private static string names(IEnumerable<SearchResult> results) {
        return String.Join(" ", results.Select(result => result.Name));
    }

    [Theory]
    [InlineData(ResultColumn.Name, "a B c", "c B a")]
    [InlineData(ResultColumn.Folder, "c a B", "B a c")]
    [InlineData(ResultColumn.Position, "a c B", "B c a")]
    [InlineData(ResultColumn.Size, "B c a", "a c B")]
    [InlineData(ResultColumn.Modified, "a B c", "c B a")]
    [InlineData(ResultColumn.Created, "c B a", "a B c")]
    [InlineData(ResultColumn.Accessed, "a B c", "c B a")]
    public void SortBy_EveryColumnBothWays(ResultColumn column, string ascending, string descending) {
        ResultCollection results = new ResultCollection();
        results.AddRange(new SearchResult[] {
            ResultTests.create("c", 2, 5, "/One", 3),
            ResultTests.create("a", 3, null, "/two/x", 1),
            ResultTests.create("B", 1, 70, "/Two/y", 2)
        });

        results.SortBy(column);
        Assert.Equal(ascending, ResultTests.names(results));
        Assert.Equal(column, results.SortColumn);
        Assert.False(results.IsDescending);

        results.SortBy(column);
        Assert.Equal(descending, ResultTests.names(results));
        Assert.True(results.IsDescending);

        results.ClearSorting();
        Assert.Equal("c a B", ResultTests.names(results));
        Assert.Null(results.SortColumn);
    }

    [Fact]
    public void SortBy_AnotherColumnStartsAscending() {
        ResultCollection results = new ResultCollection();
        results.SortBy(ResultColumn.Name);
        results.SortBy(ResultColumn.Name);

        results.SortBy(ResultColumn.Size);

        Assert.False(results.IsDescending);
    }

    [Theory]
    [InlineData(false, "a1 a2 a3 b1 b2")]
    [InlineData(true, "b1 b2 a1 a2 a3")]
    public void SortBy_EqualValuesStayInTheOrderOfFinding(bool isDescending, string expected) {
        ResultCollection results = new ResultCollection();
        results.SortBy(ResultColumn.Size);

        if (isDescending) {
            results.SortBy(ResultColumn.Size);
        }

        results.AddRange(new SearchResult[] { ResultTests.create("b1", 2), ResultTests.create("a1", 1) });
        results.AddRange(new SearchResult[] { ResultTests.create("a2", 1), ResultTests.create("b2", 2), ResultTests.create("a3", 1) });

        Assert.Equal(expected, ResultTests.names(results));
    }

    [Theory]
    [InlineData(ResultColumn.Name, false)]
    [InlineData(ResultColumn.Size, true)]
    [InlineData(ResultColumn.Position, false)]
    public void AddRange_InPartsGivesTheSameOrderAsAtOnce(ResultColumn column, bool isDescending) {
        Random random = new Random(5);
        List<SearchResult> all = Enumerable.Range(0, 2000).Select(i => ResultTests.create(
            "n" + random.Next(300), random.Next(50), random.Next(4) == 0 ? null : random.Next(100))).ToList();

        ResultCollection inParts = new ResultCollection();
        inParts.SortBy(column);
        ResultCollection atOnce = new ResultCollection();
        atOnce.AddRange(all);
        atOnce.SortBy(column);

        if (isDescending) {
            inParts.SortBy(column);
            atOnce.SortBy(column);
        }

        for (int i = 0; i < all.Count;) {
            int count = Math.Min(random.Next(1, 200), all.Count - i);
            inParts.AddRange(all.GetRange(i, count));
            i += count;
        }

        Assert.Equal(atOnce, inParts);

        inParts.ClearSorting();
        Assert.Equal(all, inParts);
    }

    [Fact]
    public void Events_AreRaisedAroundAChangeOfPlaces() {
        ResultCollection results = new ResultCollection();
        List<string> events = new List<string>();
        results.Reordering += (_, _) => events.Add("before " + ResultTests.names(results));
        results.Reordered += (_, _) => events.Add("after " + ResultTests.names(results));
        results.CollectionChanged += (_, e) => events.Add(e.Action.ToString());

        results.AddRange(new SearchResult[] { ResultTests.create("b"), ResultTests.create("a") });
        Assert.Equal(new string[] { nameof(NotifyCollectionChangedAction.Add) }, events);

        events.Clear();
        results.SortBy(ResultColumn.Name);
        Assert.Equal(new string[] { "before b a", nameof(NotifyCollectionChangedAction.Reset), "after a b" }, events);
    }

    [Fact]
    public void ANewSearchKeepsTheOrder_ClearDoesNot() {
        SearchViewModel viewModel = new SearchViewModel();
        viewModel.Results.SortBy(ResultColumn.Name);

        viewModel.Results.Clear();
        viewModel.Results.AddRange(new SearchResult[] { ResultTests.create("b"), ResultTests.create("a") });
        Assert.Equal("a b", ResultTests.names(viewModel.Results));

        viewModel.ClearCommand.Execute(null);
        viewModel.Results.AddRange(new SearchResult[] { ResultTests.create("b"), ResultTests.create("a") });
        Assert.Equal("b a", ResultTests.names(viewModel.Results));
    }

    [Fact]
    public void Export_WritesEveryColumn() {
        string text = ResultExport.ToText(new SearchResult[] {
            ResultTests.create("a.txt", 1234567, 5, "/folder"), ResultTests.create("b", 0, null, "/f", 1)
        }, ";");

        Assert.Equal(
            "Filename;Folder;Position;Size;Date Modified;Date Created;Date Accessed\r\n"
            + "a.txt;/folder;5;1234567;2026-12-26 06:21:00;2026-12-26 06:21:00;2026-12-26 06:21:00\r\n"
            + "b;/f;;0;2026-12-27 06:21:00;2026-12-25 06:21:00;2026-12-28 06:21:00\r\n", text);
    }

    [Theory]
    [InlineData("a,b", ",", "\"a,b\"")]
    [InlineData("a,b", ";", "a,b")]
    [InlineData("a\tb", "\t", "\"a\tb\"")]
    [InlineData("say \"hi\"", ",", "\"say \"\"hi\"\"\"")]
    [InlineData("two\nlines", ",", "\"two\nlines\"")]
    [InlineData("één", ",", "één")]
    public void Export_QuotesWhatNeedsIt(string name, string separator, string expected) {
        string line = ResultExport.ToText(new SearchResult[] { ResultTests.create(name) }, separator).Split("\r\n")[1];

        Assert.StartsWith(expected + separator + "/f" + separator, line);
    }

    [Fact]
    public void Export_WithoutResults_HasOnlyTheTitles() {
        Assert.Single(ResultExport.ToText(Array.Empty<SearchResult>(), ",").TrimEnd().Split("\r\n"));
    }

    [Theory]
    [InlineData("en-CA", ",")]
    [InlineData("nl-NL", ";")]
    public void Export_UsesTheSeparatorOfTheSystem(string culture, string expected) {
        CultureInfo before = CultureInfo.CurrentCulture;

        try {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            Assert.Equal(expected, ResultExport.SystemSeparator);
        }
        finally {
            CultureInfo.CurrentCulture = before;
        }
    }
}
