using CommunityToolkit.Mvvm.ComponentModel;
using FandroSearch.Finders.Matching;

namespace Fandro.Core;

/// <summary>
/// What a filter looks at, with the names of Fandro2.
/// </summary>
public sealed record FilterProperty(string Name, MatcherEnums.MatcherType Type) {
    public static IReadOnlyList<FilterProperty> All { get; } = new FilterProperty[] {
        new FilterProperty("Creation date", MatcherEnums.MatcherType.FileCreateTime),
        new FilterProperty("Modification date", MatcherEnums.MatcherType.FileModTime),
        new FilterProperty("Access date", MatcherEnums.MatcherType.FileAccessTime),
        new FilterProperty("Size", MatcherEnums.MatcherType.FileSize)
    };

    public bool IsSize {
        get { return this.Type == MatcherEnums.MatcherType.FileSize; }
    }
}

/// <summary>
/// How a filter compares, with the names of Fandro2.
/// </summary>
public sealed record FilterOperator(string Name, MatcherEnums.MatcherAction Action) {
    public static IReadOnlyList<FilterOperator> All { get; } = new FilterOperator[] {
        new FilterOperator("equals to", MatcherEnums.MatcherAction.Equals),
        new FilterOperator("not equals to", MatcherEnums.MatcherAction.NotEquals),
        new FilterOperator("greater than", MatcherEnums.MatcherAction.Greater),
        new FilterOperator("less than", MatcherEnums.MatcherAction.Less)
    };
}

/// <summary>
/// One filter: a property, an operator and a value.
/// </summary>
public sealed partial class FilterRow : ObservableObject {
    public static IReadOnlyList<SizeState> AllUnits { get; } = Enum.GetValues<SizeState>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSize))]
    public partial FilterProperty Property { get; set; } = FilterProperty.All[0];

    [ObservableProperty]
    public partial FilterOperator Operator { get; set; } = FilterOperator.All[0];

    /// <summary>
    /// The value for a date, or null when the box is empty.
    /// </summary>
    [ObservableProperty]
    public partial DateTime? Date { get; set; } = DateTime.Today;

    /// <summary>
    /// The value for a size, or null when the box is empty.
    /// </summary>
    [ObservableProperty]
    public partial decimal? Size { get; set; } = 0;

    [ObservableProperty]
    public partial SizeState Unit { get; set; } = SizeState.B;

    /// <summary>
    /// Whether the value is a size. Otherwise it is a date.
    /// </summary>
    public bool IsSize {
        get { return this.Property.IsSize; }
    }

    /// <summary>
    /// Makes what the library needs for this filter, or returns null without a value.
    /// </summary>
    public Matcher? CreateMatcher() {
        if (this.IsSize) {
            return this.Size == null ? null : new FileSizeMatcher {
                MatcherType = this.Property.Type,
                MatcherAction = this.Operator.Action,
                CompareValue = (long)this.Size.Value,
                Units = this.Unit
            };
        }

        // Without a time, so "greater than" a day includes the files of that day itself. That is on
        // purpose: Fandro2 did it like this.
        return this.Date == null ? null : new DateTimeMatcher {
            MatcherType = this.Property.Type,
            MatcherAction = this.Operator.Action,
            CompareValue = this.Date.Value.Date
        };
    }
}
