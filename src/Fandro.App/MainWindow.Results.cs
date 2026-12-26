using System.ComponentModel;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Selection;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using Fandro.Core;

namespace Fandro.App;

/// <summary>
/// The part of the window that works with the results.
/// </summary>
public partial class MainWindow {
    // from this number on, it asks before it opens all of them
    private const int ManyWindows = 11;

    // On a Mac, Ctrl+click is a right-click too, but Avalonia doesn't know that.
    private readonly bool isControlClickRightClick = OperatingSystem.IsMacOS();

    private ResultCollection? sortedResults = null;

    // what was selected before the results got another place
    private HashSet<SearchResult> rememberedSelection = new HashSet<SearchResult>();
    private SearchResult? rememberedAnchor = null;
    private bool hadFocus = false;

    /// <summary>
    /// How this system opens files.
    /// </summary>
    public FileActions FileActions { get; set; } = FileActions.Create();

    private void prepareResults() {
        // The selection that a table makes by itself looks up every selected row again when the order
        // changes. That takes minutes with many rows, and this window puts the selection back itself.
        SelectionModel<SearchResult> selection = new SelectionModel<SearchResult> { SingleSelect = false };
        selection.SelectionChanged += (_, _) => this.updateSelectedCount();
        selection.SourceReset += (_, _) => this.updateSelectedCount();
        this.ResultsTable.Selection = selection;

        // before the rows get them, because these keep Enter for themselves
        this.ResultsTable.AddHandler(KeyDownEvent, this.resultsTable_KeyDown, RoutingStrategies.Tunnel);
        this.ResultsTable.AddHandler(ContextRequestedEvent, this.resultsTable_ContextRequested, RoutingStrategies.Tunnel);

        if (this.isControlClickRightClick) {
            this.ResultsTable.AddHandler(PointerPressedEvent, this.resultsTable_ControlPressed, RoutingStrategies.Tunnel);
            this.ResultsTable.AddHandler(PointerReleasedEvent, this.resultsTable_ControlReleased, RoutingStrategies.Tunnel);
        }
    }

    /// <summary>
    /// The selected results, in the order on the screen and not in the order they were selected.
    /// </summary>
    private List<SearchResult> getSelectedResults() {
        if (this.DataContext is not SearchViewModel viewModel) {
            return new List<SearchResult>();
        }

        return this.ResultsTable.Selection.SelectedIndexes.Order()
            .Where(index => index < viewModel.Results.Count).Select(index => viewModel.Results[index]).ToList();
    }

    private void updateSelectedCount() {
        if (this.DataContext is SearchViewModel viewModel) {
            viewModel.SelectedCount = this.ResultsTable.Selection.Count;
        }
    }

    private void reportProblem(string message) {
        (this.DataContext as SearchViewModel)?.ReportProblem(message);
    }

    #region Sorting

    protected override void OnDataContextChanged(EventArgs e) {
        base.OnDataContextChanged(e);

        if (this.sortedResults != null) {
            this.sortedResults.Reordering -= this.results_Reordering;
            this.sortedResults.Reordered -= this.results_Reordered;
            ((INotifyPropertyChanged)this.sortedResults).PropertyChanged -= this.results_PropertyChanged;
        }

        this.sortedResults = (this.DataContext as SearchViewModel)?.Results;

        if (this.sortedResults != null) {
            this.sortedResults.Reordering += this.results_Reordering;
            this.sortedResults.Reordered += this.results_Reordered;
            ((INotifyPropertyChanged)this.sortedResults).PropertyChanged += this.results_PropertyChanged;
        }
    }

    private void resultsTable_Tapped(object? sender, TappedEventArgs e) {
        // the thumb between two headers is for the width of a column
        if (e.Source is Visual source && source.FindAncestorOfType<Thumb>(true) == null
            && source.FindAncestorOfType<TableViewColumnHeader>(true)?.Column?.Header is SortHeader header) {
            this.sortedResults?.SortBy(header.Column);
        }
    }

    private void results_PropertyChanged(object? sender, PropertyChangedEventArgs e) {
        if (e.PropertyName == nameof(ResultCollection.SortColumn) && this.sortedResults != null) {
            foreach (SortHeader header in this.ResultsTable.Columns.Select(column => column.Header).OfType<SortHeader>()) {
                header.Update(this.sortedResults);
            }
        }
    }

    private void results_Reordering(object? sender, EventArgs e) {
        int anchor = this.ResultsTable.Selection.AnchorIndex;

        this.rememberedSelection = this.getSelectedResults().ToHashSet();
        this.rememberedAnchor = anchor >= 0 && anchor < this.sortedResults!.Count ? this.sortedResults[anchor] : null;
        this.hadFocus = this.ResultsTable.IsKeyboardFocusWithin;
    }

    private void results_Reordered(object? sender, EventArgs e) {
        if (this.sortedResults == null) {
            return;
        }

        if (this.rememberedSelection.Count > 0) {
            int anchor = -1;
            this.ResultsTable.Selection.BeginBatchUpdate();

            for (int i = 0; i < this.sortedResults.Count; i++) {
                if (this.sortedResults[i] == this.rememberedAnchor) {
                    anchor = i;
                }

                if (this.rememberedSelection.Contains(this.sortedResults[i])) {
                    int start = i;

                    while (i + 1 < this.sortedResults.Count && this.rememberedSelection.Contains(this.sortedResults[i + 1])) {
                        i++;

                        if (this.sortedResults[i] == this.rememberedAnchor) {
                            anchor = i;
                        }
                    }

                    this.ResultsTable.Selection.SelectRange(start, i);
                }
            }

            this.ResultsTable.Selection.AnchorIndex = anchor;
            this.ResultsTable.Selection.EndBatchUpdate();
        }

        // the row that had the focus is gone, and without a focus the arrow keys do nothing
        if (this.hadFocus && !this.ResultsTable.IsKeyboardFocusWithin) {
            this.ResultsTable.Focus();
        }

        this.rememberedSelection = new HashSet<SearchResult>();
        this.rememberedAnchor = null;
        this.updateSelectedCount();
    }

    private void focusAnchor() {
        int anchor = this.ResultsTable.Selection.AnchorIndex;

        if (anchor >= 0) {
            this.ResultsTable.ScrollIntoView(anchor);
            this.UpdateLayout();
            this.ResultsTable.ContainerFromIndex(anchor)?.Focus();
        }
    }

    #endregion

    #region Files

    private void resultsTable_ContextRequested(object? sender, ContextRequestedEventArgs e) {
        bool isOnRow = !e.TryGetPosition(this.ResultsTable, out _)
            || (e.Source as Visual)?.FindAncestorOfType<TableViewRow>(true) != null;

        // no menu on the headers, or below the last row
        if (!isOnRow || this.ResultsTable.Selection.Count == 0) {
            e.Handled = true;
            return;
        }

        this.ShowInFolderItem.Header = this.FileActions.ShowInFolderText;
        this.PropertiesItem.IsVisible = this.FileActions.HasProperties;
        this.PropertiesSeparator.IsVisible = this.FileActions.HasProperties;
        this.PropertiesItem.IsEnabled = this.ResultsTable.Selection.Count == 1;
    }

    /// <summary>
    /// Selects the row as a right-click does: when it is selected already, the other rows stay selected.
    /// </summary>
    private void resultsTable_ControlPressed(object? sender, PointerPressedEventArgs e) {
        if (e.KeyModifiers != KeyModifiers.Control || !e.Properties.IsLeftButtonPressed
            || (e.Source as Visual)?.FindAncestorOfType<TableViewRow>(true) is not TableViewRow row) {
            return;
        }

        int index = this.ResultsTable.IndexFromContainer(row);

        if (!this.ResultsTable.Selection.IsSelected(index)) {
            this.ResultsTable.Selection.SelectedIndex = index;
        }

        row.Focus();
        e.Handled = true;
    }

    private void resultsTable_ControlReleased(object? sender, PointerReleasedEventArgs e) {
        if (e.KeyModifiers == KeyModifiers.Control && e.InitialPressMouseButton == MouseButton.Left
            && e.Source is Interactive source && source.FindAncestorOfType<TableViewRow>(true) != null) {
            source.RaiseEvent(new ContextRequestedEventArgs(e));
            e.Handled = true;
        }
    }

    private async void resultsTable_DoubleTapped(object? sender, TappedEventArgs e) {
        if ((e.Source as Visual)?.FindAncestorOfType<TableViewRow>(true) != null) {
            await this.openFilesAsync();
        }
    }

    private async void resultsTable_KeyDown(object? sender, KeyEventArgs e) {
        // after sorting, the table has the focus itself: go on from the row that was selected last
        if (this.ResultsTable.IsFocused && e.Key is Key.Up or Key.Down or Key.PageUp or Key.PageDown) {
            this.focusAnchor();
        }

        KeyModifiers command = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

        // Ctrl+C, or Cmd+C on a Mac
        if (Application.Current?.PlatformSettings?.HotkeyConfiguration.Copy.Any(gesture => gesture.Matches(e)) == true) {
            e.Handled = true;
            await this.copyResultsAsync(result => result.FullPath);
        }
        else if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None) {
            e.Handled = true;
            await this.openFilesAsync();
        }
        else if (e.Key == Key.Enter && e.KeyModifiers == command) {
            e.Handled = true;
            await this.showInFolderAsync();
        }
        else if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.Alt && this.FileActions.HasProperties) {
            e.Handled = true;
            this.showProperties();
        }
    }

    private async Task openFilesAsync() {
        List<SearchResult> results = this.getSelectedResults();

        if (results.Count >= ManyWindows
            && !await ConfirmWindow.AskAsync(this, $"Do you want to open {results.Count:N0} files at once?", "Open")) {
            return;
        }

        foreach (SearchResult result in results) {
            try {
                await MainWindow.checkFileAsync(result);
                await this.FileActions.OpenAsync(result.FullPath);
            }
            catch (Exception ex) {
                this.reportProblem($"Can't open {result.FullPath}: {ex.Message}");
            }
        }
    }

    private async Task showInFolderAsync() {
        List<IGrouping<string, SearchResult>> folders = this.getSelectedResults().GroupBy(result => result.Folder).ToList();

        if (folders.Count >= ManyWindows
            && !await ConfirmWindow.AskAsync(this, $"Do you want to open {folders.Count:N0} folders at once?", "Open")) {
            return;
        }

        foreach (IGrouping<string, SearchResult> folder in folders) {
            List<string> paths = new List<string>();

            foreach (SearchResult result in folder) {
                try {
                    await MainWindow.checkFileAsync(result);
                    paths.Add(result.FullPath);
                }
                catch (Exception ex) {
                    this.reportProblem($"Can't show {result.FullPath}: {ex.Message}");
                }
            }

            if (paths.Count == 0) {
                continue;
            }

            try {
                await this.FileActions.ShowInFolderAsync(folder.Key, paths);
            }
            catch (Exception ex) {
                this.reportProblem($"Can't open {folder.Key}: {ex.Message}");
            }
        }
    }

    private void showProperties() {
        List<SearchResult> results = this.getSelectedResults();

        if (results.Count != 1) {
            return;
        }

        try {
            this.FileActions.ShowProperties(this.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero, results[0].FullPath);
        }
        catch (Exception ex) {
            this.reportProblem($"Can't show the properties of {results[0].FullPath}: {ex.Message}");
        }
    }

    /// <summary>
    /// Looks on another thread, because a network drive that is gone can take a long time to answer.
    /// </summary>
    private static async Task checkFileAsync(SearchResult result) {
        if (!await Task.Run(() => File.Exists(result.FullPath))) {
            throw new FileNotFoundException("the file isn't there anymore");
        }
    }

    private async void openItem_Click(object? sender, RoutedEventArgs e) {
        await this.openFilesAsync();
    }

    private async void showInFolderItem_Click(object? sender, RoutedEventArgs e) {
        await this.showInFolderAsync();
    }

    private void propertiesItem_Click(object? sender, RoutedEventArgs e) {
        this.showProperties();
    }

    private async void openMenuItem_Click(object? sender, EventArgs e) {
        await this.openFilesAsync();
    }

    private async void showInFolderMenuItem_Click(object? sender, EventArgs e) {
        await this.showInFolderAsync();
    }

    private void propertiesMenuItem_Click(object? sender, EventArgs e) {
        this.showProperties();
    }

    #endregion

    #region Copy and export

    /// <summary>
    /// Copies something of every selected result, one on every line.
    /// </summary>
    private async Task copyResultsAsync(Func<SearchResult, string> getText) {
        List<SearchResult> results = this.getSelectedResults();

        if (results.Count > 0) {
            await this.setClipboardAsync(String.Join(Environment.NewLine, results.Select(getText)));
        }
    }

    private async Task setClipboardAsync(string text) {
        try {
            if (this.Clipboard != null) {
                await this.Clipboard.SetTextAsync(text);
            }
        }
        catch (Exception ex) {
            this.reportProblem("Can't copy to the clipboard: " + ex.Message);
        }
    }

    /// <summary>
    /// The selected results, or everything when nothing is selected.
    /// </summary>
    private List<SearchResult> getResultsToExport() {
        List<SearchResult> results = this.getSelectedResults();
        return results.Count > 0 ? results : this.sortedResults?.ToList() ?? new List<SearchResult>();
    }

    private async void copyPathItem_Click(object? sender, RoutedEventArgs e) {
        await this.copyResultsAsync(result => result.FullPath);
    }

    private async void copyNameItem_Click(object? sender, RoutedEventArgs e) {
        await this.copyResultsAsync(result => result.Name);
    }

    private async void copyPathMenuItem_Click(object? sender, EventArgs e) {
        await this.copyResultsAsync(result => result.FullPath);
    }

    private async void copyNameMenuItem_Click(object? sender, EventArgs e) {
        await this.copyResultsAsync(result => result.Name);
    }

    private void selectAllResultsItem_Click(object? sender, RoutedEventArgs e) {
        this.ResultsTable.SelectAll();
    }

    private async void exportFileItem_Click(object? sender, EventArgs e) {
        // what is selected now, also when a search is still going on behind the dialog
        List<SearchResult> results = this.getResultsToExport();

        try {
            FilePickerFileType csv = new FilePickerFileType("CSV files") {
                Patterns = new string[] { "*.csv" },
                AppleUniformTypeIdentifiers = new string[] { "public.comma-separated-values-text" },
                MimeTypes = new string[] { "text/csv" }
            };

            using IStorageFile? file = await this.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions {
                Title = results.Count == 1 ? "Export 1 result" : $"Export {results.Count:N0} results",
                SuggestedFileName = "Fandro results",
                DefaultExtension = "csv",
                FileTypeChoices = new FilePickerFileType[] { csv },
                ShowOverwritePrompt = true
            });

            // null after Cancel
            if (file == null) {
                return;
            }

            string text = await Task.Run(() => ResultExport.ToText(results, ResultExport.SystemSeparator));

            // with a mark for UTF-8 in front, or Excel shows the wrong accents
            await using Stream stream = await file.OpenWriteAsync();
            await using StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(true));
            await writer.WriteAsync(text);
        }
        catch (Exception ex) {
            this.reportProblem("Can't export the results: " + ex.Message);
        }
    }

    private async void exportClipboardItem_Click(object? sender, EventArgs e) {
        List<SearchResult> results = this.getResultsToExport();
        await this.setClipboardAsync(await Task.Run(() => ResultExport.ToText(results, "\t")));
    }

    #endregion
}
