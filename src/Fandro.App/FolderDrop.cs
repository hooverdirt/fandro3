using Avalonia.Input;
using Avalonia.Platform.Storage;

namespace Fandro.App;

/// <summary>
/// Folders that are dragged from Explorer or Finder.
/// </summary>
public static class FolderDrop {
    /// <summary>
    /// The folders that are being dragged. Files are left out.
    /// </summary>
    public static List<string> GetFolders(DragEventArgs e) {
        return (e.DataTransfer.TryGetFiles() ?? Array.Empty<IStorageItem>())
            .OfType<IStorageFolder>().Select(folder => folder.TryGetLocalPath()).OfType<string>().ToList();
    }

    /// <summary>
    /// Shows whether there is something that can be dropped here.
    /// </summary>
    public static void Accept(DragEventArgs e) {
        // always Copy: after Move, Explorer may think that it has to remove the folder
        e.DragEffects = FolderDrop.GetFolders(e).Count > 0 ? e.DragEffects & DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }
}
