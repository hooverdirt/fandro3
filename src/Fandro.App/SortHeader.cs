using CommunityToolkit.Mvvm.ComponentModel;
using Fandro.Core;

namespace Fandro.App;

/// <summary>
/// The header of a column that can be sorted.
/// </summary>
public sealed partial class SortHeader : ObservableObject {
    public string Text { get; set; } = String.Empty;
    public ResultColumn Column { get; set; }

    [ObservableProperty]
    public partial bool IsAscending { get; private set; } = false;

    [ObservableProperty]
    public partial bool IsDescending { get; private set; } = false;

    /// <summary>
    /// Shows the arrow when the results are sorted on this column.
    /// </summary>
    public void Update(ResultCollection results) {
        bool isSorted = results.SortColumn == this.Column;
        this.IsAscending = isSorted && !results.IsDescending;
        this.IsDescending = isSorted && results.IsDescending;
    }
}
