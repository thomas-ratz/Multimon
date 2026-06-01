using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Multimon.Core;
using Multimon.Core.Abstractions;
using Multimon.Core.Models;
using Multimon.Tray.Dialogs;
using Wpf.Ui.Controls;
using Button = System.Windows.Controls.Button;
using TextBlock = System.Windows.Controls.TextBlock;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxResult = System.Windows.MessageBoxResult;

namespace Multimon.Tray;

/// <summary>
/// The main Multimon window: manage profiles, arrange displays, assign hotkeys and audio,
/// and apply a profile (with the safe-apply countdown). Closing it hides to the tray; the
/// app keeps running. Replaces the former modal profile editor.
/// </summary>
public partial class MainWindow : FluentWindow
{
    private const double CanvasPadding = 24;
    private const double SnapDevicePixels = 10;

    private static readonly Brush TileBrush = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3D));
    private static readonly Brush TileBorder = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66));

    /// <summary>The PC accent colour (falls back to a blue if the resource is unavailable).</summary>
    private static Brush SelectedBrush =>
        Application.Current?.TryFindResource("AccentFillColorDefaultBrush") as Brush
        ?? new SolidColorBrush(Color.FromRgb(0x3D, 0x9B, 0xE9));

    private const string NoAudioChange = "(Don't change audio)";
    private const string HdrNoChange = "Don't change";
    private const string HdrOn = "On";
    private const string HdrOff = "Off";
    private const string HdrUnsupported = "Not supported";

    private readonly ProfileManager _manager;
    private readonly IDisplayModeService _modeService;
    private readonly IAudioDeviceService _audioService;
    private readonly IDisplayHdrService _hdrService;
    private readonly DisplaySwitcher _switcher;
    private readonly HotkeyCoordinator _hotkeys;
    private readonly Dictionary<MonitorTile, Border> _borders = [];

    private List<MonitorTile> _tiles = [];
    private MonitorTile? _selected;
    private string? _profileName;

    private double _scale = 1;
    private double _offsetX;
    private double _offsetY;

    private Border? _dragBorder;
    private Point _dragStart;
    private Point _dragOrigin;
    private bool _suppressListEvent;
    private bool _suppressResolutionEvent;
    private bool _suppressRefreshEvent;
    private bool _suppressEnabledEvent;
    private bool _suppressAudioEvent;
    private bool _suppressHdrEvent;
    private bool _suppressPositionEvent;
    private bool _capturingHotkey;
    private List<ScreenMode> _selectedModes = [];

    /// <summary>When true, an actual close is allowed (app exit). Otherwise close hides to tray.</summary>
    public bool ForceClose { get; set; }

    public MainWindow(
        ProfileManager manager,
        IDisplayModeService modeService,
        IAudioDeviceService audioService,
        IDisplayHdrService hdrService,
        DisplaySwitcher switcher,
        HotkeyCoordinator hotkeys)
    {
        InitializeComponent();
        _manager = manager;
        _modeService = modeService;
        _audioService = audioService;
        _hdrService = hdrService;
        _switcher = switcher;
        _hotkeys = hotkeys;

        _switcher.Applied += OnAppliedExternally;
        LoadProfileList();
    }

    /// <summary>Reloads profiles and active markers; call before re-showing the window.</summary>
    public void RefreshForShow()
    {
        var current = SelectedName();
        LoadProfileList(current);
    }

    private void OnAppliedExternally()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(RefreshActiveMarkers);
            return;
        }
        RefreshActiveMarkers();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!ForceClose)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }

    // ---- profile list ------------------------------------------------------

    private void LoadProfileList(string? select = null)
    {
        var active = _switcher.ComputeActive();
        var rows = _manager.GetProfiles()
            .Select(p => new ProfileRow
            {
                Name = p.Name,
                HotkeyText = p.Hotkey?.ToString(),
                IsActive = string.Equals(p.Name, active, StringComparison.OrdinalIgnoreCase),
            })
            .ToList();

        _suppressListEvent = true;
        ProfileList.ItemsSource = rows;
        if (rows.Count > 0)
        {
            var match = select is null ? null : rows.FirstOrDefault(r => r.Name == select);
            ProfileList.SelectedItem = match ?? rows[0];
        }
        _suppressListEvent = false;

        EmptyState.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        if (rows.Count == 0)
            ClearEditor();
        else
            LoadSelectedProfile();
    }

    private void RefreshActiveMarkers()
    {
        var active = _switcher.ComputeActive();
        if (ProfileList.ItemsSource is not IEnumerable<ProfileRow> rows)
            return;
        foreach (var row in rows)
            row.IsActive = string.Equals(row.Name, active, StringComparison.OrdinalIgnoreCase);
    }

    private string? SelectedName() => (ProfileList.SelectedItem as ProfileRow)?.Name;

    private void ProfileList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressListEvent)
            return;
        if (_capturingHotkey)
            CancelHotkeyCapture();
        LoadSelectedProfile();
    }

    private void LoadSelectedProfile()
    {
        var name = SelectedName();
        if (name is null)
        {
            ClearEditor();
            return;
        }

        var profile = _manager.GetProfile(name);
        if (profile is null)
        {
            ClearEditor();
            return;
        }

        _profileName = name;
        _tiles = DisplayArrangement.FromSetup(profile.Display);
        _selected = null;

        ApplyButton.IsEnabled = true;
        RenameButton.IsEnabled = true;
        DeleteButton.IsEnabled = true;
        HotkeyRecordButton.IsEnabled = true;
        SaveButton.IsEnabled = _tiles.Count > 0;

        UpdateHotkeyDisplay(profile.Hotkey);
        RenderArrangement();
        UpdateProperties(null);
        PopulateAudio(profile);
    }

    private void ClearEditor()
    {
        _profileName = null;
        _tiles = [];
        _selected = null;
        _borders.Clear();
        ArrangeCanvas.Children.Clear();

        ApplyButton.IsEnabled = false;
        RenameButton.IsEnabled = false;
        DeleteButton.IsEnabled = false;
        HotkeyRecordButton.IsEnabled = false;
        HotkeyClearButton.IsEnabled = false;
        SaveButton.IsEnabled = false;
        UpdateHotkeyDisplay(null);
        UpdateProperties(null);

        _suppressAudioEvent = true;
        ProfileAudio.Items.Clear();
        ProfileAudio.IsEnabled = false;
        _suppressAudioEvent = false;
    }

    // ---- apply -------------------------------------------------------------

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (_profileName is null)
            return;
        _switcher.Apply(_profileName);
        RefreshActiveMarkers();
    }

    // ---- hotkeys -----------------------------------------------------------

    private void UpdateHotkeyDisplay(Hotkey? hotkey)
    {
        HotkeyText.Text = hotkey?.ToString() ?? "—";
        HotkeyClearButton.IsEnabled = hotkey is not null;
    }

    private void RecordHotkey_Click(object sender, RoutedEventArgs e)
    {
        if (_profileName is null || _capturingHotkey)
            return;
        BeginHotkeyCapture();
    }

    private void BeginHotkeyCapture()
    {
        _capturingHotkey = true;
        // Pause the global hotkeys so the combo we record can't fire (and apply) an existing
        // binding, and so the keys reach this window instead of being swallowed by RegisterHotKey.
        _hotkeys.Suspend();
        HotkeyText.Text = "Listening for input…  (Esc to cancel)";
        HotkeyRecordButton.Content = "Listening…";
        HotkeyRecordButton.IsEnabled = false;
        HotkeyClearButton.IsEnabled = false;
        Keyboard.Focus(this);
    }

    private void CancelHotkeyCapture()
    {
        if (!_capturingHotkey)
            return;
        _capturingHotkey = false;
        _hotkeys.Resume();
        HotkeyRecordButton.Content = "Set";
        HotkeyRecordButton.IsEnabled = _profileName is not null;
        UpdateHotkeyDisplay(_profileName is null ? null : _manager.GetProfile(_profileName)?.Hotkey);
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_capturingHotkey)
            return;

        // Alt-combos arrive as Key.System with the real key in SystemKey.
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key == Key.Escape)
        {
            e.Handled = true;
            CancelHotkeyCapture();
            return;
        }

        if (IsModifier(key))
        {
            e.Handled = true;   // keep waiting for the non-modifier key
            return;
        }

        e.Handled = true;

        var mods = Keyboard.Modifiers;
        var ctrl = mods.HasFlag(ModifierKeys.Control);
        var alt = mods.HasFlag(ModifierKeys.Alt);
        var shift = mods.HasFlag(ModifierKeys.Shift);
        var win = mods.HasFlag(ModifierKeys.Windows);

        if (!ctrl && !alt && !shift && !win)
        {
            HotkeyText.Text = "Add a modifier (Ctrl / Alt / Shift / Win)…";
            return;
        }

        var hotkey = new Hotkey(ctrl, alt, shift, win, KeyToToken(key));
        _capturingHotkey = false;
        HotkeyRecordButton.Content = "Set";
        HotkeyRecordButton.IsEnabled = true;
        ApplyHotkeyChange(hotkey);   // saves, then Refresh re-registers (resuming the listener)
    }

    private void ClearHotkey_Click(object sender, RoutedEventArgs e)
    {
        if (_capturingHotkey)
            CancelHotkeyCapture();
        if (_profileName is not null)
            ApplyHotkeyChange(null);
    }

    private void ApplyHotkeyChange(Hotkey? hotkey)
    {
        if (_profileName is null)
            return;

        _manager.SetHotkey(_profileName, hotkey);
        _hotkeys.Refresh();
        UpdateHotkeyDisplay(hotkey);
        SyncHotkeyRows();
    }

    /// <summary>Refreshes every row's hotkey label from storage (a reassignment can clear another).</summary>
    private void SyncHotkeyRows()
    {
        if (ProfileList.ItemsSource is not IEnumerable<ProfileRow> rows)
            return;
        foreach (var row in rows)
            row.HotkeyText = _manager.GetProfile(row.Name)?.Hotkey?.ToString();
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

    // ---- audio -------------------------------------------------------------

    private void PopulateAudio(Profile profile)
    {
        _suppressAudioEvent = true;
        ProfileAudio.Items.Clear();
        ProfileAudio.Items.Add(NoAudioChange);

        var devices = _audioService.GetOutputDevices();
        foreach (var device in devices)
            ProfileAudio.Items.Add(device);

        object selection = NoAudioChange;
        if (profile.Audio?.OutputDeviceId is { Length: > 0 } id)
        {
            var match = devices.FirstOrDefault(d => d.Id == id);
            if (match is not null)
                selection = match;
        }
        ProfileAudio.SelectedItem = selection;

        ProfileAudio.IsEnabled = true;
        _suppressAudioEvent = false;
    }

    private void Audio_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressAudioEvent || _profileName is null)
            return;

        var audio = ProfileAudio.SelectedItem is AudioDevice device
            ? new AudioSetup { OutputDeviceId = device.Id, OutputDeviceName = device.Name }
            : null;

        _manager.SetAudioOutput(_profileName, audio);
    }

    // ---- canvas rendering --------------------------------------------------

    private void ArrangeCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => RenderArrangement();

    private void RenderArrangement()
    {
        ArrangeCanvas.Children.Clear();
        _borders.Clear();

        if (_tiles.Count == 0 || ArrangeCanvas.ActualWidth <= 0 || ArrangeCanvas.ActualHeight <= 0)
            return;

        ComputeTransform();

        for (var i = 0; i < _tiles.Count; i++)
            AddTileBorder(_tiles[i], i + 1);
    }

    private void ComputeTransform()
    {
        var minX = _tiles.Min(t => t.X);
        var minY = _tiles.Min(t => t.Y);
        var maxX = _tiles.Max(t => t.X + t.Width);
        var maxY = _tiles.Max(t => t.Y + t.Height);

        double contentW = Math.Max(1, maxX - minX);
        double contentH = Math.Max(1, maxY - minY);
        var availW = ArrangeCanvas.ActualWidth - (2 * CanvasPadding);
        var availH = ArrangeCanvas.ActualHeight - (2 * CanvasPadding);

        _scale = Math.Min(availW / contentW, availH / contentH);
        if (_scale <= 0 || double.IsInfinity(_scale))
            _scale = 0.05;

        _offsetX = CanvasPadding + ((availW - (contentW * _scale)) / 2) - (minX * _scale);
        _offsetY = CanvasPadding + ((availH - (contentH * _scale)) / 2) - (minY * _scale);
    }

    private void AddTileBorder(MonitorTile tile, int number)
    {
        var border = new Border
        {
            Width = Math.Max(24, tile.Width * _scale),
            Height = Math.Max(18, tile.Height * _scale),
            Background = tile == _selected ? SelectedBrush : TileBrush,
            BorderBrush = TileBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Tag = tile,
            Cursor = Cursors.SizeAll,
            Opacity = tile.Enabled ? 1.0 : 0.4,   // disabled displays are dimmed
        };

        var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(new TextBlock
        {
            Text = number.ToString(),
            FontSize = Math.Clamp(border.Height * 0.35, 12, 30),
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        stack.Children.Add(new TextBlock
        {
            Text = tile.Name + (tile.IsPrimary ? "  ★" : string.Empty) + (tile.Enabled ? string.Empty : "  (off)"),
            FontSize = 10,
            Foreground = new SolidColorBrush(Color.FromRgb(0xDD, 0xDD, 0xDD)),
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = Math.Max(20, border.Width - 8),
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        border.Child = stack;

        Canvas.SetLeft(border, (tile.X * _scale) + _offsetX);
        Canvas.SetTop(border, (tile.Y * _scale) + _offsetY);

        border.MouseLeftButtonDown += Tile_MouseLeftButtonDown;
        border.MouseMove += Tile_MouseMove;
        border.MouseLeftButtonUp += Tile_MouseLeftButtonUp;

        ArrangeCanvas.Children.Add(border);
        _borders[tile] = border;
    }

    // ---- drag --------------------------------------------------------------

    private void Tile_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border border || border.Tag is not MonitorTile tile)
            return;

        Select(tile);
        _dragBorder = border;
        _dragStart = e.GetPosition(ArrangeCanvas);
        _dragOrigin = new Point(Canvas.GetLeft(border), Canvas.GetTop(border));
        border.CaptureMouse();
    }

    private void Tile_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragBorder is null || sender != _dragBorder || _selected is null)
            return;

        var p = e.GetPosition(ArrangeCanvas);
        var left = _dragOrigin.X + (p.X - _dragStart.X);
        var top = _dragOrigin.Y + (p.Y - _dragStart.Y);

        var vx = (int)Math.Round((left - _offsetX) / _scale);
        var vy = (int)Math.Round((top - _offsetY) / _scale);
        (vx, vy) = SnapToNeighbours(_selected, vx, vy);

        _selected.X = vx;
        _selected.Y = vy;
        Canvas.SetLeft(_dragBorder, (vx * _scale) + _offsetX);
        Canvas.SetTop(_dragBorder, (vy * _scale) + _offsetY);
        UpdateProperties(_selected);
    }

    private void Tile_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _dragBorder?.ReleaseMouseCapture();
        _dragBorder = null;
    }

    /// <summary>Snaps the moving tile's edges to nearby neighbours so layouts line up cleanly.</summary>
    private (int X, int Y) SnapToNeighbours(MonitorTile moving, int x, int y)
    {
        var threshold = SnapDevicePixels / _scale;
        var w = moving.Width;
        var h = moving.Height;

        foreach (var other in _tiles)
        {
            if (other == moving)
                continue;

            // Horizontal: align left edges, align right edges, or abut left/right.
            if (Math.Abs(x - other.X) <= threshold) x = other.X;
            else if (Math.Abs((x + w) - (other.X + other.Width)) <= threshold) x = other.X + other.Width - w;
            else if (Math.Abs(x - (other.X + other.Width)) <= threshold) x = other.X + other.Width;
            else if (Math.Abs((x + w) - other.X) <= threshold) x = other.X - w;

            // Vertical: align top edges, align bottom edges, or abut top/bottom.
            if (Math.Abs(y - other.Y) <= threshold) y = other.Y;
            else if (Math.Abs((y + h) - (other.Y + other.Height)) <= threshold) y = other.Y + other.Height - h;
            else if (Math.Abs(y - (other.Y + other.Height)) <= threshold) y = other.Y + other.Height;
            else if (Math.Abs((y + h) - other.Y) <= threshold) y = other.Y - h;
        }

        return (x, y);
    }

    private void Select(MonitorTile tile)
    {
        if (_selected is not null && _borders.TryGetValue(_selected, out var prev))
            prev.Background = TileBrush;

        _selected = tile;
        if (_borders.TryGetValue(tile, out var border))
            border.Background = SelectedBrush;

        UpdateProperties(tile);
    }

    // ---- properties panel --------------------------------------------------

    private void UpdateProperties(MonitorTile? tile)
    {
        PropertiesPanel.IsEnabled = tile is not null;

        _suppressEnabledEvent = true;
        PropEnabled.IsChecked = tile?.Enabled ?? false;
        _suppressEnabledEvent = false;

        _suppressPositionEvent = true;
        PropX.Value = tile?.X ?? 0;
        PropY.Value = tile?.Y ?? 0;
        _suppressPositionEvent = false;

        if (tile is null)
        {
            PropName.Text = "—";
            PropX.IsEnabled = false;
            PropY.IsEnabled = false;
            PrimaryButton.IsEnabled = false;
            PopulateModes(null);
            PopulateHdr(null);
            return;
        }

        PropName.Text = tile.Name + (tile.IsPrimary ? "  (primary)" : string.Empty);
        PropX.IsEnabled = true;
        PropY.IsEnabled = true;
        PrimaryButton.IsEnabled = tile.Enabled && !tile.IsPrimary;
        PopulateModes(tile);
        PopulateHdr(tile);
    }

    private void Position_ValueChanged(object sender, RoutedEventArgs e)
    {
        if (_suppressPositionEvent || _selected is null)
            return;

        _selected.X = (int)(PropX.Value ?? _selected.X);
        _selected.Y = (int)(PropY.Value ?? _selected.Y);

        if (_borders.TryGetValue(_selected, out var border))
        {
            Canvas.SetLeft(border, (_selected.X * _scale) + _offsetX);
            Canvas.SetTop(border, (_selected.Y * _scale) + _offsetY);
        }
    }

    private void PopulateHdr(MonitorTile? tile)
    {
        _suppressHdrEvent = true;
        PropHdr.Items.Clear();

        if (tile is null)
        {
            PropHdr.IsEnabled = false;
            _suppressHdrEvent = false;
            return;
        }

        tile.HdrSupported = SafeIsHdrSupported(tile.Name);
        if (!tile.HdrSupported)
        {
            PropHdr.Items.Add(HdrUnsupported);
            PropHdr.SelectedIndex = 0;
            PropHdr.IsEnabled = false;
        }
        else
        {
            PropHdr.Items.Add(HdrNoChange);
            PropHdr.Items.Add(HdrOn);
            PropHdr.Items.Add(HdrOff);
            PropHdr.SelectedItem = tile.HdrEnabled switch { true => HdrOn, false => HdrOff, null => HdrNoChange };
            PropHdr.IsEnabled = true;
        }

        _suppressHdrEvent = false;
    }

    private void Hdr_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressHdrEvent || _selected is null)
            return;

        _selected.HdrEnabled = PropHdr.SelectedItem switch
        {
            HdrOn => true,
            HdrOff => false,
            _ => null,
        };
    }

    private bool SafeIsHdrSupported(string name)
    {
        try
        {
            return _hdrService.IsSupported(name);
        }
        catch
        {
            return false;
        }
    }

    private void Enabled_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressEnabledEvent || _selected is null)
            return;

        var enable = PropEnabled.IsChecked == true;

        if (!enable && _tiles.Count(t => t.Enabled) <= 1)
        {
            // Never let a profile turn off every display.
            _suppressEnabledEvent = true;
            PropEnabled.IsChecked = true;
            _suppressEnabledEvent = false;
            System.Windows.MessageBox.Show(this, "A profile must keep at least one display on.", "Multimon",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _selected.Enabled = enable;

        // If the primary was just disabled, promote another enabled display.
        if (!enable && _selected.IsPrimary)
        {
            _selected.IsPrimary = false;
            var replacement = _tiles.FirstOrDefault(t => t.Enabled);
            if (replacement is not null)
                replacement.IsPrimary = true;
        }

        RenderArrangement();
        UpdateProperties(_selected);
    }

    private void SetPrimary_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null || !_selected.Enabled)
            return;

        foreach (var tile in _tiles)
            tile.IsPrimary = false;
        _selected.IsPrimary = true;

        RenderArrangement();
        UpdateProperties(_selected);
    }

    private void PopulateModes(MonitorTile? tile)
    {
        // Real choices for connected monitors; empty for a monitor that is not attached,
        // in which case the dropdowns fall back to the stored resolution / refresh.
        _selectedModes = tile is null ? [] : _modeService.GetSupportedModes(tile.Name).ToList();

        _suppressResolutionEvent = true;
        PropResolution.Items.Clear();
        if (tile is not null)
        {
            var current = new DisplayResolution(tile.Width, tile.Height);
            var resolutions = _selectedModes
                .Select(m => new DisplayResolution(m.Width, m.Height))
                .Distinct()
                .OrderByDescending(r => (long)r.Width * r.Height)
                .ThenByDescending(r => r.Width)
                .ToList();
            if (!resolutions.Contains(current))
                resolutions.Insert(0, current);

            foreach (var resolution in resolutions)
                PropResolution.Items.Add(resolution);
            PropResolution.SelectedItem = current;
        }
        _suppressResolutionEvent = false;

        PopulateRefreshRates(tile);
    }

    private void PopulateRefreshRates(MonitorTile? tile)
    {
        _suppressRefreshEvent = true;
        PropRefresh.Items.Clear();
        if (tile is not null)
        {
            var rates = _selectedModes
                .Where(m => m.Width == tile.Width && m.Height == tile.Height && m.RefreshHz > 0)
                .Select(m => m.RefreshHz)
                .Distinct()
                .OrderByDescending(hz => hz)
                .ToList();
            if (tile.RefreshHz > 0 && !rates.Contains(tile.RefreshHz))
                rates.Insert(0, tile.RefreshHz);

            foreach (var hz in rates)
                PropRefresh.Items.Add(hz);
            PropRefresh.SelectedItem = rates.Contains(tile.RefreshHz) ? tile.RefreshHz : rates.FirstOrDefault();
        }
        _suppressRefreshEvent = false;
    }

    private void Resolution_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressResolutionEvent || _selected is null || PropResolution.SelectedItem is not DisplayResolution resolution)
            return;
        if (_selected.Width == resolution.Width && _selected.Height == resolution.Height)
            return;

        _selected.Width = resolution.Width;
        _selected.Height = resolution.Height;

        // Default to the highest refresh available at the new resolution.
        _selected.RefreshHz = _selectedModes
            .Where(m => m.Width == resolution.Width && m.Height == resolution.Height && m.RefreshHz > 0)
            .Select(m => m.RefreshHz)
            .DefaultIfEmpty(_selected.RefreshHz)
            .Max();

        RenderArrangement();          // resize the tile to reflect the new resolution
        UpdateProperties(_selected);
    }

    private void Refresh_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressRefreshEvent || _selected is null || PropRefresh.SelectedItem is not int hz)
            return;
        _selected.RefreshHz = hz;
    }

    // ---- commands ----------------------------------------------------------

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_profileName is null || _tiles.Count == 0)
            return;

        _manager.SaveArrangement(_profileName, _tiles);
        // Reflect the normalised positions back in the editor.
        var refreshed = _manager.GetProfile(_profileName);
        if (refreshed is not null)
        {
            _tiles = DisplayArrangement.FromSetup(refreshed.Display);
            _selected = null;
            RenderArrangement();
            UpdateProperties(null);
        }

        RefreshActiveMarkers();
        ShowInfo($"Saved arrangement for '{_profileName}'.");
    }

    private void NewFromCurrent_Click(object sender, RoutedEventArgs e)
    {
        var name = TextInputDialog.Prompt(this, "New Profile",
            "Save the current display configuration as a new profile:", "New Profile");
        if (name is null)
            return;

        if (_manager.Exists(name) &&
            System.Windows.MessageBox.Show(this, $"Profile '{name}' already exists. Overwrite it?", "Multimon",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        _manager.SaveCurrentAs(name);
        LoadProfileList(name);
    }

    private void RenameProfile_Click(object sender, RoutedEventArgs e)
    {
        if (_profileName is null)
            return;

        var newName = TextInputDialog.Prompt(this, "Rename Profile", "Enter a new name:", _profileName);
        if (newName is null || newName == _profileName)
            return;

        try
        {
            _manager.Rename(_profileName, newName);
            _hotkeys.Refresh();
            LoadProfileList(newName);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this, ex.Message, "Multimon", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (_profileName is null)
            return;

        if (System.Windows.MessageBox.Show(this, $"Delete profile '{_profileName}'?", "Multimon",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        _manager.Delete(_profileName);
        _hotkeys.Refresh();
        LoadProfileList();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    // ---- helpers -----------------------------------------------------------

    private void ShowInfo(string message) =>
        System.Windows.MessageBox.Show(this, message, "Multimon", MessageBoxButton.OK, MessageBoxImage.Information);
}

/// <summary>Row shown in the profiles list; raises change notifications for live markers.</summary>
public sealed class ProfileRow : INotifyPropertyChanged
{
    private bool _isActive;
    private string? _hotkeyText;

    public required string Name { get; init; }

    public string? HotkeyText
    {
        get => _hotkeyText;
        set { _hotkeyText = value; OnChanged(nameof(HotkeyText)); }
    }

    public bool IsActive
    {
        get => _isActive;
        set { _isActive = value; OnChanged(nameof(IsActive)); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnChanged(string property) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
