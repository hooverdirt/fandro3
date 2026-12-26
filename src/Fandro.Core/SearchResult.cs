namespace Fandro.Core;

/// <summary>
/// One row in the results.
/// </summary>
public sealed class SearchResult {
    public string Name { get; }
    public string Folder { get; }

    public string FullPath {
        get { return Path.Combine(this.Folder, this.Name); }
    }

    /// <summary>
    /// The byte position of the first match, or null when there was no text to search for.
    /// </summary>
    public long? Position { get; }

    public long Size { get; }
    public DateTime Modified { get; }
    public DateTime Created { get; }
    public DateTime Accessed { get; }

    public SearchResult(
        string name, string folder, long? position, long size, DateTime modified, DateTime created, DateTime accessed) {

        this.Name = name;
        this.Folder = folder;
        this.Position = position;
        this.Size = size;
        this.Modified = modified;
        this.Created = created;
        this.Accessed = accessed;
    }

    /// <summary>
    /// Reads everything from the file straight away, so the window never has to touch the disk.
    /// </summary>
    public SearchResult(FileInfo file, long position) {
        this.Name = file.Name;
        this.Folder = file.DirectoryName ?? String.Empty;
        this.Position = position < 0 ? null : position;
        this.Size = file.Length;
        this.Modified = file.LastWriteTime;
        this.Created = file.CreationTime;
        this.Accessed = file.LastAccessTime;
    }
}
