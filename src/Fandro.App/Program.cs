using Avalonia;

namespace Fandro.App;

internal static class Program {
    [STAThread]
    public static void Main(string[] args) {
        Program.BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // The previewer in the IDE calls this method too, so keep its name.
    public static AppBuilder BuildAvaloniaApp() {
        return AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
    }
}
