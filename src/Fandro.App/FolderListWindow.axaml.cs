using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Fandro.Core;

namespace Fandro.App;

/// <summary>
/// Edits a list of folders. The result is the text for the folder box, or null after Cancel.
/// </summary>
public partial class FolderListWindow : Window {
    public FolderListWindow() {
        this.InitializeComponent();

        DragDrop.AddDragOverHandler(this, this.window_DragOver);
        DragDrop.AddDropHandler(this, this.window_Drop);
    }

    private FolderListViewModel? viewModel {
        get { return this.DataContext as FolderListViewModel; }
    }

    protected override void OnOpened(EventArgs e) {
        base.OnOpened(e);
        this.NewFolderBox.Focus();
    }

    private List<FolderRow> getSelectedRows() {
        return this.FolderRows.SelectedItems?.OfType<FolderRow>().ToList() ?? new List<FolderRow>();
    }

    private void newFolderBox_KeyDown(object? sender, KeyEventArgs e) {
        // in an empty box Enter means OK
        if (e.Key == Key.Enter && !String.IsNullOrWhiteSpace(this.viewModel?.NewFolder)) {
            this.viewModel.AddNewFolder();
            e.Handled = true;
        }
    }

    private void enterButton_Click(object? sender, RoutedEventArgs e) {
        this.viewModel?.AddNewFolder();
        this.NewFolderBox.Focus();
    }

    private void folderRows_KeyDown(object? sender, KeyEventArgs e) {
        // a Mac keyboard has no Delete, only a key that sends Back
        if (e.Key is Key.Delete or Key.Back) {
            this.viewModel?.Remove(this.getSelectedRows());
            e.Handled = true;
        }
    }

    private async void addButton_Click(object? sender, RoutedEventArgs e) {
        if (this.viewModel == null) {
            return;
        }

        try {
            this.viewModel.Add(await FolderDialog.ShowAsync(
                this, "Select folders to search", this.viewModel.Rows.LastOrDefault()?.Folder, true));
        }
        catch (Exception ex) {
            this.viewModel.ReportProblem("Can't select a folder: " + ex.Message);
        }
    }

    private void removeButton_Click(object? sender, RoutedEventArgs e) {
        this.viewModel?.Remove(this.getSelectedRows());
    }

    private void upButton_Click(object? sender, RoutedEventArgs e) {
        this.move(-1);
    }

    private void downButton_Click(object? sender, RoutedEventArgs e) {
        this.move(1);
    }

    private void move(int direction) {
        List<FolderRow> rows = this.getSelectedRows();
        this.viewModel?.Move(rows, direction);

        // a row that moves loses its selection
        this.FolderRows.SelectedItems?.Clear();

        foreach (FolderRow row in rows) {
            this.FolderRows.SelectedItems?.Add(row);
        }
    }

    private void window_DragOver(object? sender, DragEventArgs e) {
        FolderDrop.Accept(e);
    }

    private void window_Drop(object? sender, DragEventArgs e) {
        this.viewModel?.Add(FolderDrop.GetFolders(e));
        e.Handled = true;
    }

    private void okButton_Click(object? sender, RoutedEventArgs e) {
        // a folder that was typed, but not added yet, is meant to be in the list
        this.viewModel?.AddNewFolder();
        this.Close(this.viewModel?.Text);
    }

    private void cancelButton_Click(object? sender, RoutedEventArgs e) {
        this.Close(null);
    }
}
