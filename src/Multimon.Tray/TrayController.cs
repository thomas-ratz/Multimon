using System.Windows;
using System.Windows.Controls;
using H.NotifyIcon;
using H.NotifyIcon.Core;
using Multimon.Core;
using Multimon.Core.Abstractions;
using Multimon.Core.Models;

namespace Multimon.Tray;

/// <summary>
/// Owns the tray icon and its context menu. Since profile management now lives in the main
/// window, the menu is intentionally lean: quick-apply any profile (with an active marker),
/// open the window, turn the monitors off, toggle run-at-startup, and exit. The menu is
/// rebuilt on every open so it always reflects the current profiles and active state.
/// </summary>
public sealed class TrayController(
    ProfileManager manager,
    DisplaySwitcher switcher,
    IStartupService startup,
    IMonitorPowerService monitorPower,
    Action openWindow,
    Action exitApp) : IDisposable
{
    private readonly ProfileManager _manager = manager;
    private readonly DisplaySwitcher _switcher = switcher;
    private readonly IStartupService _startup = startup;
    private readonly IMonitorPowerService _monitorPower = monitorPower;
    private readonly Action _openWindow = openWindow;
    private readonly Action _exitApp = exitApp;

    private TaskbarIcon? _icon;
    private ContextMenu? _menu;

    public void Start()
    {
        _menu = new ContextMenu();
        _icon = new TaskbarIcon
        {
            ToolTipText = "Multimon",
            IconSource = TrayIconFactory.CreateMonitorIcon(),
            MenuActivation = PopupActivationMode.LeftOrRightClick,
            ContextMenu = _menu,
        };
        _icon.TrayMouseDoubleClick += (_, _) => _openWindow();
        _icon.PreviewTrayContextMenuOpen += (_, _) => RebuildMenu();

        _switcher.Notified += OnNotified;
        _switcher.Applied += UpdateTooltip;

        RebuildMenu();
        UpdateTooltip();
        _icon.ForceCreate();
    }

    // ---- menu --------------------------------------------------------------

    private void RebuildMenu()
    {
        if (_menu is null)
            return;

        var profiles = _manager.GetProfiles();
        var active = _switcher.ComputeActive();
        _menu.Items.Clear();

        _menu.Items.Add(new MenuItem { Header = "Apply Profile", IsEnabled = false });
        _menu.Items.Add(new Separator());

        if (profiles.Count == 0)
        {
            _menu.Items.Add(new MenuItem { Header = "(no profiles yet)", IsEnabled = false });
        }
        else
        {
            foreach (var profile in profiles)
                _menu.Items.Add(ProfileItem(profile, active));
        }

        _menu.Items.Add(new Separator());
        _menu.Items.Add(MenuItem("Open Multimon", () => _openWindow()));
        _menu.Items.Add(MenuItem("Turn Off All Monitors", TurnOffAllMonitors));

        _menu.Items.Add(new Separator());
        var startupItem = new MenuItem { Header = "Start with Windows", IsCheckable = true, IsChecked = _startup.IsEnabled };
        startupItem.Click += (_, _) => ToggleStartup();
        _menu.Items.Add(startupItem);
        _menu.Items.Add(MenuItem("Exit", () => _exitApp()));
    }

    private MenuItem ProfileItem(Profile profile, string? active)
    {
        var header = profile.Hotkey is null ? profile.Name : $"{profile.Name}   ({profile.Hotkey})";
        var item = new MenuItem
        {
            Header = header,
            IsCheckable = true,
            IsChecked = string.Equals(profile.Name, active, StringComparison.OrdinalIgnoreCase),
            StaysOpenOnClick = false,
        };
        // Re-check on toggle attempt is meaningless here; treat any click as "apply".
        item.Click += (_, _) => _switcher.Apply(profile.Name);
        return item;
    }

    private static MenuItem MenuItem(string header, Action onClick)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => onClick();
        return item;
    }

    // ---- actions -----------------------------------------------------------

    private void OnNotified(string message, bool success) =>
        Notify(message, success ? NotificationIcon.Info : NotificationIcon.Error);

    public void Notify(string message, NotificationIcon icon) =>
        _icon?.ShowNotification("Multimon", message, icon, (IntPtr?)null, false, true, true, false, (TimeSpan?)null);

    private void UpdateTooltip()
    {
        if (_icon is null)
            return;
        var active = _switcher.ComputeActive();
        _icon.ToolTipText = active is null ? "Multimon" : $"Multimon — {active}";
    }

    private void ToggleStartup() => _startup.SetEnabled(!_startup.IsEnabled);

    private void TurnOffAllMonitors() =>
        // Brief delay so the user can take their hand off the mouse before monitors sleep.
        Task.Delay(500).ContinueWith(_ => _monitorPower.TurnOffAllMonitors());

    public void Dispose() => _icon?.Dispose();
}
