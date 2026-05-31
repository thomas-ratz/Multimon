using System.Windows;
using System.Windows.Input;
using Multimon.Core.Models;

namespace Multimon.Tray.Dialogs;

/// <summary>
/// Captures a global hotkey combination from live key presses. The result distinguishes
/// "set this hotkey", "clear the hotkey", and "cancel" (see <see cref="Outcome"/>).
/// </summary>
public partial class HotkeyCaptureDialog : Window
{
    public enum Outcome { Cancel, Set, Clear }

    private Hotkey? _captured;

    public HotkeyCaptureDialog(Hotkey? existing)
    {
        InitializeComponent();
        _captured = existing;
        ComboText.Text = existing?.ToString() ?? "(none)";
    }

    public Outcome Result { get; private set; } = Outcome.Cancel;

    /// <summary>The captured hotkey when <see cref="Result"/> is <see cref="Outcome.Set"/>.</summary>
    public Hotkey? Hotkey => _captured;

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Alt-combos arrive as Key.System with the real key in SystemKey.
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (IsModifier(key))
            return;

        e.Handled = true;

        var mods = Keyboard.Modifiers;
        var ctrl = mods.HasFlag(ModifierKeys.Control);
        var alt = mods.HasFlag(ModifierKeys.Alt);
        var shift = mods.HasFlag(ModifierKeys.Shift);
        var win = mods.HasFlag(ModifierKeys.Windows);

        if (!ctrl && !alt && !shift && !win)
        {
            ComboText.Text = "(needs a modifier)";
            return;
        }

        _captured = new Hotkey(ctrl, alt, shift, win, KeyToToken(key));
        ComboText.Text = _captured.ToString();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (_captured is null)
        {
            Result = Outcome.Clear;
        }
        else
        {
            Result = Outcome.Set;
        }
        DialogResult = true;
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        _captured = null;
        Result = Outcome.Clear;
        DialogResult = true;
    }

    private static bool IsModifier(Key key) => key is
        Key.LeftCtrl or Key.RightCtrl or
        Key.LeftAlt or Key.RightAlt or
        Key.LeftShift or Key.RightShift or
        Key.LWin or Key.RWin or
        Key.System;

    private static string KeyToToken(Key key)
    {
        if (key is >= Key.D0 and <= Key.D9)
            return ((char)('0' + (key - Key.D0))).ToString();
        if (key is >= Key.NumPad0 and <= Key.NumPad9)
            return ((char)('0' + (key - Key.NumPad0))).ToString();
        return key.ToString();
    }
}
