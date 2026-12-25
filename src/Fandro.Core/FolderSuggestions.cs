namespace Fandro.Core;

/// <summary>
/// A folder that fits what is being typed.
/// </summary>
/// <param name="Folder">The folder, to show in the list.</param>
/// <param name="Text">Everything that is in the box once this folder is chosen.</param>
public sealed record FolderSuggestion(string Folder, string Text) {
    // the box uses this as the text of the suggestion
    public override string ToString() {
        return this.Text;
    }
}

/// <summary>
/// Finds folders for a box where one or more folders are being typed.
/// </summary>
public static class FolderSuggestions {
    private const int MaxCount = 200;

    /// <summary>
    /// The suggestions for the folder at the caret. Folders that can't be read give no suggestions.
    /// This reads the disk, so don't call it on the thread of the window.
    /// </summary>
    public static List<FolderSuggestion> Find(string text, int caret, CancellationToken token) {
        (string before, string typed, string after) = FolderSuggestions.splitAt(text, caret);

        return FolderSuggestions.findFolders(typed, token)
            .Select(folder => new FolderSuggestion(folder, before + folder + after)).ToList();
    }

    /// <summary>
    /// Whether the name of a folder has been started. Right after a separator every subfolder fits,
    /// and then it makes no sense to fill in the first one.
    /// </summary>
    public static bool HasName(string text, int caret) {
        string typed = FolderSuggestions.splitAt(text, caret).Typed;

        return typed.Length > 0 && !FolderSuggestions.isSeparator(typed[^1]);
    }

    private static (string Before, string Typed, string After) splitAt(string text, int caret) {
        caret = Math.Clamp(caret, 0, text.Length);
        int start = caret == 0 ? 0 : text.LastIndexOf(FolderList.Separator, caret - 1) + 1;
        int end = text.IndexOf(FolderList.Separator, caret);

        while (start < caret && text[start] == ' ') {
            start++;
        }

        return (text[..start], text[start..caret], end < 0 ? String.Empty : text[end..]);
    }

    private static bool isSeparator(char c) {
        return c == Path.DirectorySeparatorChar || c == Path.AltDirectorySeparatorChar;
    }

    private static List<string> findFolders(string typed, CancellationToken token) {
        int nameStart = typed.Length;

        while (nameStart > 0 && !FolderSuggestions.isSeparator(typed[nameStart - 1])) {
            nameStart--;
        }

        if (nameStart == 0) {
            return FolderSuggestions.findRoots(typed);
        }

        string parent = typed[..nameStart];
        string name = typed[nameStart..];
        string folder = FolderList.Expand(parent);

        // \\server\ has no folders but shares, and .NET can't list those
        if (!Path.IsPathFullyQualified(folder)
            || (OperatingSystem.IsWindows() && folder.StartsWith(@"\\", StringComparison.Ordinal) && folder.Count(FolderSuggestions.isSeparator) < 4)) {
            return new List<string>();
        }

        EnumerationOptions options = new EnumerationOptions {
            IgnoreInaccessible = true,
            // somebody who types the name of a hidden folder knows that it is there
            AttributesToSkip = name.Length == 0 ? FileAttributes.Hidden | FileAttributes.System : FileAttributes.System
        };

        List<string> found = new List<string>();

        try {
            foreach (string path in Directory.EnumerateDirectories(folder, "*", options)) {
                token.ThrowIfCancellationRequested();
                string subfolder = Path.GetFileName(path);

                if (subfolder.StartsWith(name, StringComparison.CurrentCultureIgnoreCase) && FolderList.CanHold(subfolder)) {
                    found.Add(parent + subfolder);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) {
            // the folder doesn't exist (yet), or can't be read
        }

        found.Sort(StringComparer.CurrentCultureIgnoreCase);
        return found.Take(FolderSuggestions.MaxCount).ToList();
    }

    private static List<string> findRoots(string typed) {
        if (typed.Length == 0) {
            return new List<string>();
        }

        IEnumerable<string> roots = OperatingSystem.IsWindows()
            ? Environment.GetLogicalDrives()
            : new string[] { "~/" };

        return roots.Where(root => root.StartsWith(typed, StringComparison.OrdinalIgnoreCase)).ToList();
    }
}
