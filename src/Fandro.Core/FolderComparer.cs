using System.Diagnostics.CodeAnalysis;

namespace Fandro.Core;

/// <summary>
/// Two folders are the same when their full paths are. A separator at the end makes no difference,
/// and neither do upper and lower case on Windows and macOS.
/// </summary>
public sealed class FolderComparer : IEqualityComparer<string> {
    public static FolderComparer Instance { get; } = new FolderComparer();

    private readonly StringComparer comparer = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private FolderComparer() {
    }

    public bool Equals(string? x, string? y) {
        return x == null || y == null
            ? x == y
            : this.comparer.Equals(FolderComparer.normalize(x), FolderComparer.normalize(y));
    }

    public int GetHashCode([DisallowNull] string obj) {
        return this.comparer.GetHashCode(FolderComparer.normalize(obj));
    }

    private static string normalize(string folder) {
        try {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(FolderList.Expand(folder)));
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException) {
            // not a path at all, so it is only the same as itself
            return folder;
        }
    }
}
