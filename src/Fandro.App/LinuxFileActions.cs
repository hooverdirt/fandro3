namespace Fandro.App;

internal sealed class LinuxFileActions : FileActions {
    private const string OpenProgram = "xdg-open";

    public override Task OpenAsync(string path) {
        return LinuxFileActions.startAsync(path);
    }

    /// <summary>
    /// Linux has many file managers, and no way to select a file that works in all of them.
    /// </summary>
    public override Task ShowInFolderAsync(string folder, IReadOnlyList<string> paths) {
        return LinuxFileActions.startAsync(folder);
    }

    private static async Task startAsync(string path) {
        Task run = FileActions.RunAsync(OpenProgram, path);

        // without a desktop, xdg-open stays until the program that it opened is closed
        if (await Task.WhenAny(run, Task.Delay(TimeSpan.FromSeconds(3))) == run) {
            await run;
        }
        else {
            // it is running, so what happens later is not for us
            _ = run.ContinueWith(task => task.Exception, TaskScheduler.Default);
        }
    }
}
