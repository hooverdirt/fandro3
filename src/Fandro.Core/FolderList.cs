namespace Fandro.Core;

/// <summary>
/// Several folders in one text, with a ; between them. The search library reads them the same way.
/// </summary>
public static class FolderList {
    public const char Separator = ';';

    /// <summary>
    /// The folders in the text, without empty parts, and without the quotes that "Copy as path" in
    /// Explorer puts around them.
    /// </summary>
    public static List<string> Split(string? text) {
        List<string> folders = new List<string>();

        foreach (string part in (text ?? String.Empty).Split(FolderList.Separator)) {
            string folder = part.Trim();

            if (folder.Length >= 2 && folder[0] == '"' && folder[^1] == '"') {
                folder = folder[1..^1].Trim();
            }

            if (folder.Length > 0) {
                folders.Add(folder);
            }
        }

        return folders;
    }

    public static string Join(IEnumerable<string> folders) {
        return String.Join(FolderList.Separator, folders);
    }

    /// <summary>
    /// A folder with a ; in its name can't be searched: it would be read as two folders.
    /// </summary>
    public static bool CanHold(string folder) {
        return !folder.Contains(FolderList.Separator);
    }

    /// <summary>
    /// Both lists after each other, every folder once.
    /// </summary>
    public static List<string> Combine(IEnumerable<string> folders, IEnumerable<string> extra) {
        return folders.Concat(extra).Distinct(FolderComparer.Instance).ToList();
    }

    /// <summary>
    /// Replaces a ~ at the start with the home folder, as the terminal does on a Mac and on Linux.
    /// </summary>
    public static string Expand(string folder) {
        if (OperatingSystem.IsWindows() || (folder != "~" && !folder.StartsWith("~/", StringComparison.Ordinal))) {
            return folder;
        }

        return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + folder[1..];
    }
}
