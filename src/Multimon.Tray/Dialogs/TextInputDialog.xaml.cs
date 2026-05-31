using System.Windows;
using System.Windows.Input;

namespace Multimon.Tray.Dialogs;

/// <summary>A small modal prompt for a single line of text (used for "save as new profile").</summary>
public partial class TextInputDialog : Window
{
    public TextInputDialog(string title, string prompt, string initialValue = "")
    {
        InitializeComponent();
        Title = title;
        PromptText.Text = prompt;
        InputBox.Text = initialValue;
        Loaded += (_, _) => { InputBox.SelectAll(); InputBox.Focus(); };
    }

    public string Value => InputBox.Text.Trim();

    private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void InputBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            DialogResult = true;
    }

    /// <summary>Shows the dialog and returns the entered text, or null if cancelled/empty.</summary>
    public static string? Prompt(Window? owner, string title, string promptText, string initialValue = "")
    {
        var dialog = new TextInputDialog(title, promptText, initialValue);
        if (owner is not null)
            dialog.Owner = owner;

        return dialog.ShowDialog() == true && dialog.Value.Length > 0 ? dialog.Value : null;
    }
}
