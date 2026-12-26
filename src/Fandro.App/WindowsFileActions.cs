using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Fandro.App;

[SupportedOSPlatform("windows")]
internal sealed class WindowsFileActions : FileActions {
    // no program is registered for this kind of file
    private const int ErrorNoAssociation = 1155;

    // the user closed a question from Windows, for example about a program from the internet
    private const int ErrorCancelled = 1223;

    private const uint ObjectIsFilePath = 2;

    public override bool HasProperties {
        get { return true; }
    }

    public override Task OpenAsync(string path) {
        return WindowsFileActions.runAsync(() => {
            try {
                WindowsFileActions.start(path, String.Empty);
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorNoAssociation) {
                // as Explorer does: let the user choose a program
                WindowsFileActions.start(path, "openas");
            }
        });
    }

    public override Task ShowInFolderAsync(string folder, IReadOnlyList<string> paths) {
        return WindowsFileActions.runAsync(() => WindowsFileActions.selectInExplorer(folder, paths));
    }

    public override void ShowProperties(IntPtr window, string path) {
        if (!SHObjectProperties(window, ObjectIsFilePath, path, null)) {
            throw new InvalidOperationException("Windows can't show the properties");
        }
    }

    private static void start(string path, string verb) {
        try {
            using Process? process = Process.Start(new ProcessStartInfo(path) {
                UseShellExecute = true,
                Verb = verb,
                WorkingDirectory = Path.GetDirectoryName(path) ?? String.Empty
            });
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled) {
            // that was a choice, not a problem
        }
    }

    /// <summary>
    /// "explorer.exe /select" can't deal with a comma in a name, and selects only one file.
    /// </summary>
    private static void selectInExplorer(string folder, IReadOnlyList<string> paths) {
        List<IntPtr> items = new List<IntPtr>();
        IntPtr folderItem = IntPtr.Zero;

        try {
            Marshal.ThrowExceptionForHR(SHParseDisplayName(folder, IntPtr.Zero, out folderItem, 0, out _));

            foreach (string path in paths) {
                Marshal.ThrowExceptionForHR(SHParseDisplayName(path, IntPtr.Zero, out IntPtr item, 0, out _));
                items.Add(item);
            }

            // the last part of every item is the file within its folder
            IntPtr[] children = items.Select(ILFindLastID).ToArray();
            Marshal.ThrowExceptionForHR(SHOpenFolderAndSelectItems(folderItem, (uint)children.Length, children, 0));
        }
        finally {
            foreach (IntPtr item in items.Append(folderItem)) {
                Marshal.FreeCoTaskMem(item);
            }
        }
    }

    /// <summary>
    /// The shell needs a thread of its own kind (STA). It isn't the one of the window, because a network
    /// drive that is gone can take a long time to answer.
    /// </summary>
    private static Task runAsync(Action action) {
        TaskCompletionSource completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        Thread thread = new Thread(() => {
            try {
                action();
                completion.SetResult();
            }
            catch (Exception ex) {
                completion.SetException(ex);
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        return completion.Task;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHParseDisplayName(string name, IntPtr bindContext, out IntPtr item, uint attributesIn, out uint attributesOut);

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern IntPtr ILFindLastID(IntPtr item);

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern int SHOpenFolderAndSelectItems(IntPtr folder, uint count, [In] IntPtr[] items, uint flags);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SHObjectProperties(IntPtr window, uint objectType, string name, string? page);
}
