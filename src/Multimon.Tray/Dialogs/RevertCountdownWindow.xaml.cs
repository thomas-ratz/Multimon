using System.Windows;
using System.Windows.Threading;
using Wpf.Ui.Controls;

namespace Multimon.Tray.Dialogs;

/// <summary>
/// Windows-style "keep these display settings?" safety prompt. Counts down and reverts
/// (returns false) on timeout, so an unusable layout recovers itself even if the user can no
/// longer see or click anything.
/// </summary>
public partial class RevertCountdownWindow : FluentWindow
{
    private const int CountdownSeconds = 15;

    private readonly DispatcherTimer _timer;
    private int _remaining = CountdownSeconds;

    private RevertCountdownWindow(string profileName)
    {
        InitializeComponent();
        HeadlineText.Text = $"Keep the '{profileName}' layout?";
        UpdateCountdownText();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += Timer_Tick;
        _timer.Start();
    }

    /// <summary>
    /// Shows the prompt modally. Returns true to keep the new configuration, false to revert
    /// (chosen explicitly or by timeout).
    /// </summary>
    public static bool Confirm(Window? owner, string profileName)
    {
        var dialog = new RevertCountdownWindow(profileName);
        if (owner is not null && owner.IsVisible)
        {
            dialog.Owner = owner;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
        return dialog.ShowDialog() == true;
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        _remaining--;
        if (_remaining <= 0)
        {
            Finish(keep: false);
            return;
        }
        UpdateCountdownText();
    }

    private void UpdateCountdownText() =>
        CountdownText.Text = $"Reverting to the previous layout in {_remaining} second{(_remaining == 1 ? "" : "s")}…";

    private void Keep_Click(object sender, RoutedEventArgs e) => Finish(keep: true);

    private void Revert_Click(object sender, RoutedEventArgs e) => Finish(keep: false);

    private void Finish(bool keep)
    {
        _timer.Stop();
        DialogResult = keep;
        Close();
    }
}
