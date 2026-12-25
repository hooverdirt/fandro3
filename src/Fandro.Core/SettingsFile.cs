using System.Text.Json;

namespace Fandro.Core;

/// <summary>
/// Reads and writes the settings as JSON.
/// </summary>
public sealed class SettingsFile {
    private static readonly JsonSerializerOptions options = new JsonSerializerOptions { WriteIndented = true };

    private readonly string path;

    public SettingsFile(string path) {
        this.path = path;
    }

    /// <summary>
    /// The settings of this user: in %APPDATA%\Fandro on Windows, and in
    /// ~/Library/Application Support/Fandro on a Mac.
    /// </summary>
    public static SettingsFile ForUser() {
        string folder = Environment.GetFolderPath(
            Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify);

        return new SettingsFile(Path.Combine(folder, "Fandro", "settings.json"));
    }

    /// <summary>
    /// Without a file, or with a damaged one, the app starts with the defaults.
    /// </summary>
    public Settings Load() {
        try {
            Settings settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(this.path)) ?? new Settings();

            // the file can say null, also where the code says that it is never null
            settings.RecentFolders = settings.RecentFolders?.Where(folder => !String.IsNullOrWhiteSpace(folder)).ToList()
                ?? new List<string>();

            return settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) {
            return new Settings();
        }
    }

    /// <summary>
    /// Writes a temporary file first, so a crash halfway can't damage the real one.
    /// </summary>
    public void Save(Settings settings) {
        string temporary = this.path + ".tmp";

        Directory.CreateDirectory(Path.GetDirectoryName(this.path)!);
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings, SettingsFile.options));
        File.Move(temporary, this.path, true);
    }
}
