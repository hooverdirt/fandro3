namespace Fandro.App;

internal sealed class MacFileActions : FileActions {
    private const string OpenProgram = "/usr/bin/open";

    public override string ShowInFolderText {
        get { return "Show in _Finder"; }
    }

    public override Task OpenAsync(string path) {
        return FileActions.RunAsync(OpenProgram, path);
    }

    public override Task ShowInFolderAsync(string folder, IReadOnlyList<string> paths) {
        return FileActions.RunAsync(OpenProgram, paths.Prepend("-R").ToArray());
    }
}
