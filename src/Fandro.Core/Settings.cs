namespace Fandro.Core;

/// <summary>
/// Everything the app remembers between two sessions.
/// </summary>
public sealed class Settings {
    public List<string> RecentFolders { get; set; } = new List<string>();
}
