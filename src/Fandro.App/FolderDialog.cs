using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Fandro.Core;

namespace Fandro.App;

/// <summary>
/// The folder dialog of the system.
/// </summary>
public static class FolderDialog {
    /// <summary>
    /// The folders that were selected, or none after Cancel.
    /// </summary>
    public static async Task<IReadOnlyList<string>> ShowAsync(Window owner, string title, string? startFolder, bool allowMultiple) {
        IStorageFolder? start = null;

        if (startFolder != null) {
            string path = FolderList.Expand(startFolder);

            // on another thread, because a network drive that is gone can take a long time to answer
            if (await Task.Run(() => Directory.Exists(path))) {
                start = await owner.StorageProvider.TryGetFolderFromPathAsync(path);
            }
        }

        IReadOnlyList<IStorageFolder> folders = await owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions {
            Title = title,
            SuggestedStartLocation = start,
            AllowMultiple = allowMultiple
        });

        return folders.Select(folder => folder.TryGetLocalPath()).OfType<string>().ToList();
    }
}
