using System.Runtime.InteropServices;
using Multimon.Core.Abstractions;
using Multimon.Core.Models;

namespace Multimon.Platform.Windows.Services;

/// <summary>
/// Registers global hotkeys against a message-only window using Win32 RegisterHotKey.
/// Must be constructed on a thread that pumps messages (the WPF UI thread); WM_HOTKEY is
/// then delivered to the hidden window and dispatched to the registered callback.
/// </summary>
public sealed class Win32HotkeyService : IHotkeyService, IDisposable
{
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModWin = 0x0008;
    private const uint ModNoRepeat = 0x4000;
    private const uint WmHotkey = 0x0312;

    private static readonly IntPtr HwndMessage = new(-3);

    private readonly WndProc _wndProc;          // kept alive to root the native callback
    private readonly string _className;
    private readonly IntPtr _hInstance;
    private readonly IntPtr _hwnd;
    private readonly Dictionary<int, Action> _actions = [];
    private int _nextId = 1;
    private bool _disposed;

    public Win32HotkeyService()
    {
        _wndProc = WindowProc;
        _className = "MultimonHotkeyWindow_" + Guid.NewGuid().ToString("N");
        _hInstance = GetModuleHandleW(null);

        var wndClass = new WNDCLASSEXW
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEXW>(),
            lpfnWndProc = _wndProc,
            hInstance = _hInstance,
            lpszClassName = _className,
        };
        if (RegisterClassExW(ref wndClass) == 0)
            throw new InvalidOperationException("Failed to register the hotkey window class.");

        _hwnd = CreateWindowExW(0, _className, "Multimon", 0, 0, 0, 0, 0, HwndMessage, IntPtr.Zero, _hInstance, IntPtr.Zero);
        if (_hwnd == IntPtr.Zero)
            throw new InvalidOperationException("Failed to create the hotkey message window.");
    }

    public void Register(string profileName, Hotkey hotkey, Action onPressed)
    {
        if (!VirtualKeys.TryResolve(hotkey.Key, out var vk))
            return; // unknown key token; silently skip rather than crash the host

        var modifiers = ModNoRepeat;
        if (hotkey.Ctrl) modifiers |= ModControl;
        if (hotkey.Alt) modifiers |= ModAlt;
        if (hotkey.Shift) modifiers |= ModShift;
        if (hotkey.Win) modifiers |= ModWin;

        var id = _nextId++;
        if (RegisterHotKey(_hwnd, id, modifiers, vk))
            _actions[id] = onPressed;
    }

    public void UnregisterAll()
    {
        foreach (var id in _actions.Keys)
            UnregisterHotKey(_hwnd, id);
        _actions.Clear();
    }

    private IntPtr WindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WmHotkey && _actions.TryGetValue(wParam.ToInt32(), out var action))
        {
            action();
            return IntPtr.Zero;
        }
        return DefWindowProcW(hWnd, msg, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        UnregisterAll();
        if (_hwnd != IntPtr.Zero)
            DestroyWindow(_hwnd);
        UnregisterClassW(_className, _hInstance);
    }

    // ---- native interop ----------------------------------------------------

    private delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEXW
    {
        public uint cbSize;
        public uint style;
        public WndProc lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        [MarshalAs(UnmanagedType.LPWStr)] public string? lpszMenuName;
        [MarshalAs(UnmanagedType.LPWStr)] public string lpszClassName;
        public IntPtr hIconSm;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern ushort RegisterClassExW(ref WNDCLASSEXW lpwcx);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowExW(
        uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle,
        int x, int y, int width, int height, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterClassW(string lpClassName, IntPtr hInstance);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandleW(string? lpModuleName);
}
