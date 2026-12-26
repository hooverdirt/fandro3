using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Fandro.App;

/// <summary>
/// Asks a question before something happens.
/// </summary>
public partial class ConfirmWindow : Window {
    public ConfirmWindow() {
        this.InitializeComponent();
    }

    /// <param name="owner">The window that asks.</param>
    /// <param name="question">The question.</param>
    /// <param name="action">The text of the button to go on.</param>
    public static async Task<bool> AskAsync(Window owner, string question, string action) {
        ConfirmWindow window = new ConfirmWindow();
        window.QuestionLabel.Text = question;
        window.YesButton.Content = action;
        return await window.ShowDialog<bool>(owner);
    }

    private void yesButton_Click(object? sender, RoutedEventArgs e) {
        this.Close(true);
    }

    private void cancelButton_Click(object? sender, RoutedEventArgs e) {
        this.Close(false);
    }
}
