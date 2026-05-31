using System.Runtime.InteropServices;
using Multimon.Core.Abstractions;

namespace Multimon.Platform.Windows.Services;

/// <summary>Puts all monitors into standby by broadcasting WM_SYSCOMMAND / SC_MONITORPOWER.</summary>
public sealed class WindowsMonitorPowerService : IMonitorPowerService
{
    private const int HwndBroadcast = 0xFFFF;
    private const uint WmSysCommand = 0x0112;
    private const int ScMonitorPower = 0xF170;
    private const int MonitorOff = 2;

    public void TurnOffAllMonitors() =>
        PostMessage(new IntPtr(HwndBroadcast), WmSysCommand, new IntPtr(ScMonitorPower), new IntPtr(MonitorOff));

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
}
