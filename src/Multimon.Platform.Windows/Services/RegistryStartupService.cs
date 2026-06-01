using Microsoft.Win32;
using Multimon.Core.Abstractions;

namespace Multimon.Platform.Windows.Services;

/// <summary>
/// Enables "start with Windows" via the per-user Run key. Stores the path of the
/// currently running executable, so it stays correct wherever the app is installed.
/// </summary>
public sealed class RegistryStartupService(string valueName = "Multimon") : IStartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private readonly string _valueName = valueName;

    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(_valueName) is not null;
        }
    }

    public void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        if (key is null)
            return;

        if (enabled)
        {
            var exePath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exePath))
                // --tray: at sign-in the app starts hidden in the tray (hotkeys live, no
                // window). A manual launch has no flag and opens the main window.
                key.SetValue(_valueName, $"\"{exePath}\" --tray");
        }
        else if (key.GetValue(_valueName) is not null)
        {
            key.DeleteValue(_valueName, throwOnMissingValue: false);
        }
    }
}
