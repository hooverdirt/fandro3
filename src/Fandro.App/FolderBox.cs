using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Fandro.Core;

namespace Fandro.App;

/// <summary>
/// A box to type one or more folders in, with a ; between them. While typing, it suggests folders
/// and fills in the rest of the name, as the folder box of Fandro2 did.
/// </summary>
public sealed class FolderBox : AutoCompleteBox {
    // the look of a normal AutoCompleteBox
    protected override Type StyleKeyOverride => typeof(AutoCompleteBox);

    private TextBox? textBox = null;

    // goes up when suggestions that are still being looked up aren't wanted anymore
    private int version = 0;

    // the user is walking through the suggestions with the arrow keys
    private bool isChoosing = false;

    public FolderBox() {
        this.FilterMode = AutoCompleteFilterMode.None;
        this.MinimumPrefixLength = 1;
        this.AsyncPopulator = this.findSuggestionsAsync;

        // before the text box gets them
        this.AddHandler(KeyDownEvent, this.folderBox_PreviewKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>
    /// Puts the caret at the end, where the folder that was added last is.
    /// </summary>
    public void ShowEnd() {
        this.textBox?.ClearSelection();
        this.CaretIndex = this.Text?.Length ?? 0;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e) {
        base.OnApplyTemplate(e);
        this.textBox = e.NameScope.Find<TextBox>("PART_TextBox");

        // a click on a button closes the suggestions, but it should also press that button
        if (e.NameScope.Find<Popup>("PART_Popup") is Popup popup) {
            popup.OverlayDismissEventPassThrough = true;
        }
    }

    private async Task<IEnumerable<object>> findSuggestionsAsync(string? text, CancellationToken token) {
        string typed = text ?? String.Empty;
        int caret = this.CaretIndex;
        int current = ++this.version;

        this.isChoosing = false;
        List<FolderSuggestion> suggestions;

        try {
            suggestions = await Task.Run(() => FolderSuggestions.Find(typed, caret, token), token);
        }
        catch (OperationCanceledException) {
            return Array.Empty<object>();
        }

        if (current != this.version) {
            return Array.Empty<object>();
        }

        this.IsTextCompletionEnabled = FolderSuggestions.HasName(typed, caret);
        return suggestions;
    }

    private void folderBox_PreviewKeyDown(object? sender, KeyEventArgs e) {
        if (e.Key is Key.Up or Key.Down && this.IsDropDownOpen && this.SelectionAdapter != null) {
            // The text box would use the first press to clear the selection of the name that was filled
            // in. Go to the list right away, and start at the folder that is in the box already.
            this.isChoosing = true;
            this.SelectionAdapter.SelectedItem ??= this.SelectedItem;
            this.SelectionAdapter.HandleKeyDown(e);
            this.ShowEnd();
        }
        else if (e.Key == Key.Enter) {
            this.version++;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e) {
        bool isDone = e.Key == Key.Enter && !this.isChoosing;
        this.isChoosing = this.isChoosing && e.Key != Key.Enter;
        base.OnKeyDown(e);

        // Enter closes the suggestions. Without a choice from the list it also does what it does
        // in the other boxes, so nobody has to press it twice.
        if (isDone) {
            e.Handled = false;
        }
    }
}
