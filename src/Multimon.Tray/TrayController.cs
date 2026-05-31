using System.Windows;
using System.Windows.Controls;
using H.NotifyIcon;
using H.NotifyIcon.Core;
using Multimon.Core;
using Multimon.Core.Abstractions;
using Multimon.Core.Models;
using Multimon.Tray.Dialogs;

namespace Multimon.Tray;

/// <summary>
/// Owns the tray icon and its context menu, translates menu/hotkey actions into engine
/// calls, and keeps global hotkeys in sync with saved profiles. The menu is rebuilt on
/// every open so it always reflects the current profiles.
/// </summary>
public sealed class TrayController(
    ProfileManager manager,
    IDisplayModeService modeService,
    IAudioDeviceService audioService,
    IDisplayHdrService hdrService,
    IHotkeyService hotkeys,
    IStartupService startup,
    IMonitorPowerService monitorPower) : IDisposable
{
    private readonly ProfileManager _manager = manager;
    private readonly IDisplayModeService _modeService = modeService;
    private readonly IAudioDeviceService _audioService = audioService;
    private readonly IDisplayHdrService _hdrService = hdrService;
    private readonly IHotkeyService _hotkeys = hotkeys;
    private readonly IStartupService _startup = startup;
    private readonly IMonitorPowerService _monitorPower = monitorPower;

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
        _icon.PreviewTrayContextMenuOpen += (_, _) => RebuildMenu();

        RebuildMenu();
        RefreshHotkeys();
        _icon.ForceCreate();
    }

    // ---- menu --------------------------------------------------------------

    private void RebuildMenu()
    {
        if (_menu is null)
            return;

        var profiles = _manager.GetProfiles();
        _menu.Items.Clear();

        _menu.Items.Add(new MenuItem { Header = "Load Profile", IsEnabled = false });
        _menu.Items.Add(new Separator());

        if (profiles.Count == 0)
        {
            _menu.Items.Add(new MenuItem { Header = "(no profiles yet)", IsEnabled = false });
        }
        else
        {
            foreach (var profile in profiles)
                _menu.Items.Add(MenuItem(profile.Name, () => ApplyProfile(profile.Name)));
        }

        _menu.Items.Add(new Separator());
        _menu.Items.Add(BuildSaveMenu(profiles));
        _menu.Items.Add(BuildDeleteMenu(profiles));
        _menu.Items.Add(BuildHotkeyMenu(profiles));
        _menu.Items.Add(MenuItem("Edit Profiles...", OpenEditor));

        _menu.Items.Add(new Separator());
        _menu.Items.Add(MenuItem("Turn Off All Monitors", TurnOffAllMonitors));

        _menu.Items.Add(new Separator());
        var startupItem = new MenuItem { Header = "Start with Windows", IsCheckable = true, IsChecked = _startup.IsEnabled };
        startupItem.Click += (_, _) => ToggleStartup();
        _menu.Items.Add(startupItem);
        _menu.Items.Add(MenuItem("About", ShowAbout));
        _menu.Items.Add(MenuItem("Exit", ExitApp));
    }

    private MenuItem BuildSaveMenu(IReadOnlyList<Profile> profiles)
    {
        var save = new MenuItem { Header = "Save Profile" };
        save.Items.Add(MenuItem("New Profile...", SaveAsNew));
        if (profiles.Count > 0)
        {
            save.Items.Add(new Separator());
            foreach (var profile in profiles)
                save.Items.Add(MenuItem(profile.Name, () => SaveOver(profile.Name)));
        }
        return save;
    }

    private MenuItem BuildDeleteMenu(IReadOnlyList<Profile> profiles)
    {
        var delete = new MenuItem { Header = "Delete Profile", IsEnabled = profiles.Count > 0 };
        foreach (var profile in profiles)
            delete.Items.Add(MenuItem(profile.Name, () => DeleteProfile(profile.Name)));
        return delete;
    }

    private MenuItem BuildHotkeyMenu(IReadOnlyList<Profile> profiles)
    {
        var hotkey = new MenuItem { Header = "Set Hotkeys", IsEnabled = profiles.Count > 0 };
        foreach (var profile in profiles)
        {
            var label = profile.Hotkey is null ? $"{profile.Name}  (no hotkey)" : $"{profile.Name}  ({profile.Hotkey})";
            hotkey.Items.Add(MenuItem(label, () => SetHotkey(profile.Name)));
        }
        return hotkey;
    }

    private static MenuItem MenuItem(string header, Action onClick)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => onClick();
        return item;
    }

    // ---- actions -----------------------------------------------------------

    private void ApplyProfile(string name)
    {
        var result = _manager.Apply(name);
        if (result.Success)
            Notify($"Applied profile '{name}'.", NotificationIcon.Info);
        else
            Notify($"Couldn't apply '{name}'. {result.Message}", NotificationIcon.Error);
    }

    private void Notify(string message, NotificationIcon icon) =>
        _icon?.ShowNotification("Multimon", message, icon, (IntPtr?)null, false, true, true, false, (TimeSpan?)null);

    private void SaveAsNew()
    {
        var name = TextInputDialog.Prompt(null, "Save Profile", "Enter a name for the new profile:", "New Profile");
        if (name is null)
            return;

        if (_manager.Exists(name)
            && MessageBox.Show($"Profile '{name}' already exists. Overwrite it?", "Multimon",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        var existing = FindProfile(name);
        _manager.SaveCurrentAs(name, existing?.Hotkey);
        RefreshHotkeys();
    }

    private void SaveOver(string name)
    {
        if (MessageBox.Show($"Overwrite profile '{name}' with the current display configuration?", "Multimon",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        var existing = FindProfile(name);
        _manager.SaveCurrentAs(name, existing?.Hotkey);   // preserve the existing hotkey
        RefreshHotkeys();
    }

    private void DeleteProfile(string name)
    {
        if (MessageBox.Show($"Delete profile '{name}'?", "Multimon",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        _manager.Delete(name);
        RefreshHotkeys();
    }

    private void SetHotkey(string name)
    {
        var existing = FindProfile(name)?.Hotkey;
        var dialog = new HotkeyCaptureDialog(existing);
        if (dialog.ShowDialog() != true)
            return;

        if (dialog.Result == HotkeyCaptureDialog.Outcome.Set)
            _manager.SetHotkey(name, dialog.Hotkey);
        else if (dialog.Result == HotkeyCaptureDialog.Outcome.Clear)
            _manager.SetHotkey(name, null);

        RefreshHotkeys();
    }

    private void OpenEditor()
    {
        new ProfileEditorWindow(_manager, _modeService, _audioService, _hdrService).ShowDialog();
        RefreshHotkeys();
    }

    private void ToggleStartup() => _startup.SetEnabled(!_startup.IsEnabled);

    private void TurnOffAllMonitors() =>
        // Brief delay so the user can take their hand off the mouse before monitors sleep.
        Task.Delay(500).ContinueWith(_ => _monitorPower.TurnOffAllMonitors());

    private static void ShowAbout() =>
        MessageBox.Show(
            "Multimon\nMulti-monitor profile switcher\n\nSave and restore display layouts, with global hotkeys.",
            "About Multimon", MessageBoxButton.OK, MessageBoxImage.Information);

    private static void ExitApp() => Application.Current.Shutdown();

    // ---- helpers -----------------------------------------------------------

    private void RefreshHotkeys()
    {
        _hotkeys.UnregisterAll();
        foreach (var profile in _manager.GetProfiles())
        {
            if (profile.Hotkey is { } hotkey)
                _hotkeys.Register(profile.Name, hotkey, () => ApplyProfile(profile.Name));
        }
    }

    private Profile? FindProfile(string name) =>
        _manager.GetProfiles().FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));

    public void Dispose()
    {
        _icon?.Dispose();
        (_hotkeys as IDisposable)?.Dispose();
    }
}
