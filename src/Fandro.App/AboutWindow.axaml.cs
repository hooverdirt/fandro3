using System.Reflection;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Fandro.App;

public partial class AboutWindow : Window {
    public AboutWindow() {
        this.InitializeComponent();

        Assembly assembly = typeof(AboutWindow).Assembly;
        this.VersionLabel.Text = "Version " + assembly.GetName().Version?.ToString(3);
        this.CopyrightLabel.Text = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright;
    }

    private void okButton_Click(object? sender, RoutedEventArgs e) {
        this.Close();
    }
}
