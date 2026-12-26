using System.Diagnostics;

namespace Fandro.App;

/// <summary>
/// What the system can do with files that were found. Every system has its own way.
/// The methods throw when it didn't work, with a message for the user.
/// </summary>
public abstract class FileActions {
    /// <summary>
    /// The text of the menu item for <see cref="ShowInFolderAsync"/>.
    /// </summary>
    public virtual string ShowInFolderText {
        get { return "Open _Folder"; }
    }

    /// <summary>
    /// Whether the system has a window with the properties of a file.
    /// </summary>
    public virtual bool HasProperties {
        get { return false; }
    }

    public static FileActions Create() {
        if (OperatingSystem.IsWindows()) {
            return new WindowsFileActions();
        }

        return OperatingSystem.IsMacOS() ? new MacFileActions() : new LinuxFileActions();
    }

    /// <summary>
    /// Opens the file in its own program.
    /// </summary>
    public abstract Task OpenAsync(string path);

    /// <summary>
    /// Opens the folder in the file manager and selects the files in it, where the system can do that.
    /// </summary>
    public abstract Task ShowInFolderAsync(string folder, IReadOnlyList<string> paths);

    /// <param name="window">The handle of the window that asks for it.</param>
    /// <param name="path">The file.</param>
    public virtual void ShowProperties(IntPtr window, string path) {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Runs a small program that hands the file over to the right app, and waits until it has done that.
    /// The files are separate arguments, so nothing in their names can be read as an option or a command.
    /// </summary>
    protected static async Task RunAsync(string program, params string[] arguments) {
        ProcessStartInfo start = new ProcessStartInfo(program, arguments) { RedirectStandardError = true };

        using Process process = Process.Start(start) ?? throw new InvalidOperationException(program + " didn't start");
        string error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0) {
            string message = error.Trim();
            throw new InvalidOperationException(message.Length == 0 ? $"{program} failed ({process.ExitCode})" : message);
        }
    }
}
