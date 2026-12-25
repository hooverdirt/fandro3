using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FandroSearch.Finders.Matching;

namespace Fandro.Core;

/// <summary>
/// The filters on the File Filters tab.
/// </summary>
public sealed partial class FilterList : ObservableObject {
    public ObservableCollection<FilterRow> Rows { get; } = new ObservableCollection<FilterRow>();

    /// <summary>
    /// A file has to match all filters (AND), or just one of them (OR).
    /// </summary>
    [ObservableProperty]
    public partial bool MatchAll { get; set; } = true;

    public FilterList() {
        this.Rows.CollectionChanged += (_, _) => this.OnPropertyChanged(nameof(this.Title));
    }

    /// <summary>
    /// The title of the tab, which also shows on the other tab that there are filters.
    /// </summary>
    public string Title {
        get { return this.Rows.Count == 0 ? "File Filters" : $"File Filters ({this.Rows.Count})"; }
    }

    [RelayCommand]
    private void Add() {
        this.Rows.Add(new FilterRow());
    }

    [RelayCommand]
    private void Remove(FilterRow row) {
        this.Rows.Remove(row);
    }

    [RelayCommand]
    private void Clear() {
        this.Rows.Clear();
        this.MatchAll = true;
    }

    /// <summary>
    /// The numbers of the filters that have no value, starting at 1. They can't be used.
    /// </summary>
    public IReadOnlyList<int> GetRowsWithoutValue() {
        return Enumerable.Range(1, this.Rows.Count)
            .Where(number => this.Rows[number - 1].CreateMatcher() == null).ToList();
    }

    /// <summary>
    /// Makes what the library needs for one search, or returns null when there is nothing to filter.
    /// Changing the filters afterwards has no effect on that search.
    /// </summary>
    public FileFilters? CreateFilters() {
        List<Matcher> matchers = this.Rows.Select(row => row.CreateMatcher()).OfType<Matcher>().ToList();

        if (matchers.Count == 0) {
            return null;
        }

        return new FileFilters {
            Matchers = matchers,
            ValidateType = this.MatchAll ? MatcherEnums.MatcherOperator.And : MatcherEnums.MatcherOperator.Or
        };
    }
}
