using System.Windows;
using Multimon.Core;
using Multimon.Core.Abstractions;
using Multimon.Platform.Windows.Audio;
using Multimon.Platform.Windows.Display;
using Multimon.Platform.Windows.Services;
using Multimon.Platform.Windows.Storage;

namespace Multimon.Tray;

/// <summary>
/// Composition root for the resident tray app. Wires the engine and platform services to
/// the tray controller. No main window: the app lives in the tray and opens dialogs on
/// demand.
/// </summary>
public partial class App : Application
{
    private TrayController? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        IProfileStore store = new JsonProfileStore();
        IDisplayProfileService display = new WindowsDisplayProfileService();
        IDisplayModeService modes = new WindowsDisplayModeService();
        IAudioDeviceService audio = new WindowsAudioDeviceService();
        IDisplayHdrService hdr = new WindowsHdrService();
        IHotkeyService hotkeys = new Win32HotkeyService();   // created on the UI thread that pumps messages
        IStartupService startup = new RegistryStartupService();
        IMonitorPowerService monitorPower = new WindowsMonitorPowerService();

        var manager = new ProfileManager(store, display, audio, hdr);

        _tray = new TrayController(manager, modes, audio, hdr, hotkeys, startup, monitorPower);
        _tray.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        base.OnExit(e);
    }
}
