using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Fandro.Core;

namespace Fandro.App;

public partial class MainWindow : Window {
    // The text box or the results: whatever had the focus last. A menu takes the focus away for a
    // moment, but Cut, Copy and Paste are still meant for this one.
    private Control? editTarget = null;

    // the keys such as Shift that were down at the last click or key press
    private KeyModifiers modifiers = KeyModifiers.None;

    public MainWindow() {
        this.InitializeComponent();

        DragDrop.AddDragOverHandler(this.FolderBox, this.folderBox_DragOver);
        DragDrop.AddDropHandler(this.FolderBox, this.folderBox_Drop);

        this.AddHandler(GotFocusEvent, this.window_GotFocus, RoutingStrategies.Bubble, true);
        this.AddHandler(PointerReleasedEvent, this.window_PointerReleased, RoutingStrategies.Tunnel, true);
    }

    protected override void OnOpened(EventArgs e) {
        base.OnOpened(e);
        this.FolderBox.Focus();

        // once the window is on the screen and has nothing better to do
        Dispatcher.UIThread.Post(this.prepareResultsTable, DispatcherPriority.Background);
    }

    /// <summary>
    /// Builds a screen full of rows once, and takes them away again before they are drawn. The first
    /// rows are slow, and without this the window would freeze for a moment in the first search.
    /// </summary>
    private void prepareResultsTable() {
        if (this.DataContext is not SearchViewModel viewModel || viewModel.IsSearching || Environment.ProcessPath == null) {
            return;
        }

        SearchResult example = new SearchResult(new FileInfo(Environment.ProcessPath), 0);

        // SetCurrentValue leaves the binding in place
        this.ResultsTable.SetCurrentValue(TableView.ItemsSourceProperty, Enumerable.Repeat(example, 100).ToList());
        this.UpdateLayout();
        this.ResultsTable.SetCurrentValue(TableView.ItemsSourceProperty, viewModel.Results);
        this.UpdateLayout();
    }

    protected override void OnClosed(EventArgs e) {
        if (this.DataContext is SearchViewModel viewModel && viewModel.StopCommand.CanExecute(null)) {
            viewModel.StopCommand.Execute(null);
        }

        base.OnClosed(e);
    }

    public void ShowAbout() {
        AboutWindow about = new AboutWindow();
        about.ShowDialog(this);
    }

    private void window_GotFocus(object? sender, RoutedEventArgs e) {
        Control? source = e.Source as Control;

        this.editTarget = source?.FindAncestorOfType<TextBox>(true)
            ?? (Control?)source?.FindAncestorOfType<TableView>(true)
            ?? this.editTarget;
    }

    private void window_PointerReleased(object? sender, PointerReleasedEventArgs e) {
        this.modifiers = e.KeyModifiers;
    }

    #region Search

    private void start(bool keepResults) {
        if (this.DataContext is not SearchViewModel viewModel) {
            return;
        }

        this.finishDate();

        if (keepResults && viewModel.StartAndKeepResultsCommand.CanExecute(null)) {
            viewModel.StartAndKeepResultsCommand.Execute(null);
        }
        else if (!keepResults && viewModel.StartCommand.CanExecute(null)) {
            viewModel.StartCommand.Execute(null);
        }
    }

    /// <summary>
    /// A date box only takes over a typed date when it loses the focus, and the toolbar doesn't take
    /// the focus away. Without this the search would use the date that was there before.
    /// </summary>
    private void finishDate() {
        if (this.FocusManager?.GetFocusedElement() is Control focused
            && focused.FindAncestorOfType<CalendarDatePicker>(true) != null) {
            this.FocusManager.Focus(null);
            focused.Focus();
        }
    }

    private void addFilterButton_Click(object? sender, RoutedEventArgs e) {
        if (this.DataContext is SearchViewModel viewModel) {
            viewModel.Filters.AddCommand.Execute(null);
            Dispatcher.UIThread.Post(this.FilterScroller.ScrollToEnd, DispatcherPriority.Background);
        }
    }

    private void startButton_Click(object? sender, RoutedEventArgs e) {
        this.start(this.modifiers.HasFlag(KeyModifiers.Shift));
    }

    private void startItem_Click(object? sender, EventArgs e) {
        this.start(false);
    }

    private void searchPanel_KeyDown(object? sender, KeyEventArgs e) {
        if (e.Key == Key.Enter && e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift) {
            this.start(e.KeyModifiers == KeyModifiers.Shift);
            e.Handled = true;
        }
    }

    #endregion

    #region Folders

    private async void browseButton_Click(object? sender, RoutedEventArgs e) {
        if (this.DataContext is not SearchViewModel viewModel) {
            return;
        }

        try {
            string? start = FolderList.Split(viewModel.Folder).LastOrDefault();
            IReadOnlyList<string> folders = await FolderDialog.ShowAsync(this, "Select a folder to search", start, false);

            if (folders.Count > 0) {
                viewModel.PickFolder(folders[0]);
                this.FolderBox.ShowEnd();
            }
        }
        catch (Exception ex) {
            viewModel.ReportProblem("Can't select a folder: " + ex.Message);
        }
    }

    private async void folderListButton_Click(object? sender, RoutedEventArgs e) {
        if (this.DataContext is not SearchViewModel viewModel) {
            return;
        }

        FolderListWindow window = new FolderListWindow { DataContext = new FolderListViewModel(viewModel.Folder) };
        string? folders = await window.ShowDialog<string?>(this);

        // null after Cancel
        if (folders != null) {
            viewModel.Folder = folders;
            this.FolderBox.ShowEnd();
        }
    }

    private void recentFoldersButton_Click(object? sender, RoutedEventArgs e) {
        if (this.DataContext is not SearchViewModel viewModel || sender is not Control button) {
            return;
        }

        MenuFlyout menu = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedRight };

        foreach (string folder in viewModel.RecentFolders.Items) {
            // in a TextBlock, because a menu leaves out the first _ of a plain text
            MenuItem item = new MenuItem { Header = new TextBlock { Text = folder } };
            item.Click += (_, _) => {
                viewModel.PickFolder(folder);
                this.FolderBox.ShowEnd();
            };
            menu.Items.Add(item);
        }

        if (menu.Items.Count == 0) {
            menu.Items.Add(new MenuItem { Header = "No recent folders yet", IsEnabled = false });
        }
        else {
            MenuItem clearItem = new MenuItem { Header = "_Clear this list" };
            clearItem.Click += (_, _) => viewModel.ClearRecentFolders();
            menu.Items.Add(new Separator());
            menu.Items.Add(clearItem);
        }

        menu.ShowAt(button);
    }

    private void folderBox_DragOver(object? sender, DragEventArgs e) {
        FolderDrop.Accept(e);
    }

    private void folderBox_Drop(object? sender, DragEventArgs e) {
        List<string> folders = FolderDrop.GetFolders(e);

        if (this.DataContext is SearchViewModel viewModel && folders.Count > 0) {
            // on a Mac, Ctrl has another meaning while dragging
            KeyModifiers addKey = OperatingSystem.IsMacOS() ? KeyModifiers.Alt : KeyModifiers.Control;
            viewModel.SetFolders(folders, e.KeyModifiers.HasFlag(addKey));
            this.FolderBox.ShowEnd();
        }

        e.Handled = true;
    }

    #endregion

    #region Edit

    private void cut() {
        (this.editTarget as TextBox)?.Cut();
    }

    private async Task copyAsync() {
        if (this.editTarget is TextBox textBox) {
            textBox.Copy();
        }
        else if (this.editTarget == this.ResultsTable) {
            await this.copyPathsAsync();
        }
    }

    private void paste() {
        (this.editTarget as TextBox)?.Paste();
    }

    private void selectAll() {
        if (this.editTarget is TextBox textBox) {
            textBox.SelectAll();
        }
        else if (this.editTarget == this.ResultsTable) {
            this.ResultsTable.SelectAll();
        }
    }

    /// <summary>
    /// Copies the full paths of the selected files, one on every line.
    /// </summary>
    private async Task copyPathsAsync() {
        if (this.DataContext is not SearchViewModel viewModel || this.Clipboard == null) {
            return;
        }

        // in the order of the table, not in the order they were selected
        HashSet<SearchResult> selected = this.ResultsTable.SelectedItems?.OfType<SearchResult>().ToHashSet() ?? new HashSet<SearchResult>();

        if (selected.Count == 0) {
            return;
        }

        try {
            await this.Clipboard.SetTextAsync(String.Join(
                Environment.NewLine, viewModel.Results.Where(selected.Contains).Select(result => result.FullPath)));
        }
        catch (Exception ex) {
            viewModel.ReportProblem("Can't copy to the clipboard: " + ex.Message);
        }
    }

    private async void resultsTable_KeyDown(object? sender, KeyEventArgs e) {
        // Ctrl+C, or Cmd+C on a Mac
        if (Application.Current?.PlatformSettings?.HotkeyConfiguration.Copy.Any(gesture => gesture.Matches(e)) == true) {
            e.Handled = true;
            await this.copyPathsAsync();
        }
    }

    private void cutItem_Click(object? sender, EventArgs e) {
        this.cut();
    }

    private async void copyItem_Click(object? sender, EventArgs e) {
        await this.copyAsync();
    }

    private void pasteItem_Click(object? sender, EventArgs e) {
        this.paste();
    }

    private void selectAllItem_Click(object? sender, EventArgs e) {
        this.selectAll();
    }

    private void cutButton_Click(object? sender, RoutedEventArgs e) {
        this.cut();
    }

    private async void copyButton_Click(object? sender, RoutedEventArgs e) {
        await this.copyAsync();
    }

    private void pasteButton_Click(object? sender, RoutedEventArgs e) {
        this.paste();
    }

    #endregion

    private void exitItem_Click(object? sender, EventArgs e) {
        this.Close();
    }

    private void aboutItem_Click(object? sender, EventArgs e) {
        this.ShowAbout();
    }
}
