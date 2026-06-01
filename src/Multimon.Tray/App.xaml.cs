using System.Threading;
using System.Windows;
using Multimon.Core;
using Multimon.Core.Abstractions;
using Multimon.Platform.Windows.Audio;
using Multimon.Platform.Windows.Display;
using Multimon.Platform.Windows.Services;
using Multimon.Platform.Windows.Storage;
using Wpf.Ui.Appearance;

namespace Multimon.Tray;

/// <summary>
/// Composition root and lifecycle owner. The app is editor-first but tray-resident: launching
/// it opens the main window; closing the window hides to the tray; only the tray's Exit quits.
/// A "--tray" argument (used by the run-at-startup entry) starts hidden. A single-instance
/// guard surfaces the existing window instead of starting a second copy.
/// </summary>
public partial class App : Application
{
    private const string MutexName = @"Local\Multimon.SingleInstance";
    private const string ShowEventName = @"Local\Multimon.ShowWindow";

    private Mutex? _instanceMutex;
    private EventWaitHandle? _showEvent;
    private Thread? _signalThread;
    private volatile bool _signalRun = true;

    private TrayController? _tray;
    private MainWindow? _window;
    private IHotkeyService? _hotkeyService;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceMutex = new Mutex(initiallyOwned: true, MutexName, out var isNew);
        if (!isNew)
        {
            // Already running: ask the live instance to surface its window, then exit.
            try
            {
                EventWaitHandle.OpenExisting(ShowEventName).Set();
            }
            catch
            {
                // The other instance may be mid-startup; nothing more we can do.
            }
            Shutdown();
            return;
        }

        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);

        var startHidden = e.Args.Any(a => string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase));

        // Compose the engine and platform services.
        IProfileStore store = new JsonProfileStore();
        IDisplayProfileService display = new WindowsDisplayProfileService();
        IDisplayModeService modes = new WindowsDisplayModeService();
        IAudioDeviceService audio = new WindowsAudioDeviceService();
        IDisplayHdrService hdr = new WindowsHdrService();
        IHotkeyService hotkeys = new Win32HotkeyService();   // created on the UI thread that pumps messages
        IStartupService startup = new RegistryStartupService();
        IMonitorPowerService monitorPower = new WindowsMonitorPowerService();
        ISettingsStore settings = new JsonSettingsStore();

        _hotkeyService = hotkeys;
        var manager = new ProfileManager(store, display, audio, hdr);
        var switcher = new DisplaySwitcher(manager, display, settings);
        var coordinator = new HotkeyCoordinator(manager, hotkeys, name => switcher.Apply(name));

        _window = new MainWindow(manager, modes, audio, hdr, switcher, coordinator);
        switcher.OwnerProvider = () => _window is { IsVisible: true } ? _window : null;

        _tray = new TrayController(manager, switcher, startup, monitorPower, ShowMainWindow, ExitApp);
        _tray.Start();
        coordinator.Refresh();

        // Match the OS light/dark theme and keep following it.
        ApplicationThemeManager.ApplySystemTheme();
        SystemThemeWatcher.Watch(_window);

        StartSignalListener();

        if (!startHidden)
            ShowMainWindow();
    }

    private void StartSignalListener()
    {
        _signalThread = new Thread(() =>
        {
            while (_signalRun)
            {
                if (_showEvent!.WaitOne(500) && _signalRun)
                    Dispatcher.BeginInvoke(ShowMainWindow);
            }
        })
        {
            IsBackground = true,
            Name = "Multimon.SignalListener",
        };
        _signalThread.Start();
    }

    private void ShowMainWindow()
    {
        if (_window is null)
            return;

        _window.RefreshForShow();
        _window.Show();
        if (_window.WindowState == WindowState.Minimized)
            _window.WindowState = WindowState.Normal;
        _window.Activate();
        // Briefly topmost to pull above the foreground window, then release.
        _window.Topmost = true;
        _window.Topmost = false;
        _window.Focus();
    }

    private void ExitApp()
    {
        if (_window is not null)
            _window.ForceClose = true;
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _signalRun = false;
        _showEvent?.Set();   // wake the listener so it can exit
        _tray?.Dispose();
        (_hotkeyService as IDisposable)?.Dispose();
        _showEvent?.Dispose();
        _instanceMutex?.Dispose();
        base.OnExit(e);
    }
}
