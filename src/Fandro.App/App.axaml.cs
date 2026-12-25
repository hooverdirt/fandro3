using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Fandro.Core;

namespace Fandro.App;

public partial class App : Application {
    public override void Initialize() {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted() {
        if (this.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
            desktop.MainWindow = new MainWindow {
                DataContext = new SearchViewModel(new LibrarySearcher(), SettingsFile.ForUser())
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void aboutItem_Click(object? sender, EventArgs e) {
        if (this.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: MainWindow window }) {
            window.ShowAbout();
        }
    }
}
