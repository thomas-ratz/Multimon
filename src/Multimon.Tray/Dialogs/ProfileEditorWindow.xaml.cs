using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Multimon.Core;
using Multimon.Core.Abstractions;
using Multimon.Core.Models;

namespace Multimon.Tray.Dialogs;

/// <summary>
/// Visual profile editor: pick a profile, see its monitors as Windows-style tiles, and drag
/// them to rearrange. Edits are written back to the profile's display configuration on save.
/// </summary>
public partial class ProfileEditorWindow : Window
{
    private const double CanvasPadding = 24;

    private static readonly Brush TileBrush = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3D));
    private static readonly Brush SelectedBrush = new SolidColorBrush(Color.FromRgb(0x3D, 0x9B, 0xE9));
    private static readonly Brush TileBorder = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66));

    private const string NoAudioChange = "(Don't change audio)";
    private const string HdrNoChange = "Don't change";
    private const string HdrOn = "On";
    private const string HdrOff = "Off";
    private const string HdrUnsupported = "Not supported";

    private readonly ProfileManager _manager;
    private readonly IDisplayModeService _modeService;
    private readonly IAudioDeviceService _audioService;
    private readonly IDisplayHdrService _hdrService;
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
    private bool _suppressResolutionEvent;
    private bool _suppressRefreshEvent;
    private bool _suppressEnabledEvent;
    private bool _suppressAudioEvent;
    private bool _suppressHdrEvent;
    private List<ScreenMode> _selectedModes = [];

    public ProfileEditorWindow(
        ProfileManager manager,
        IDisplayModeService modeService,
        IAudioDeviceService audioService,
        IDisplayHdrService hdrService)
    {
        InitializeComponent();
        _manager = manager;
        _modeService = modeService;
        _audioService = audioService;
        _hdrService = hdrService;
        LoadProfileList();
    }

    private void LoadProfileList(string? select = null)
    {
        var names = _manager.GetProfiles().Select(p => p.Name).ToList();
        ProfileList.ItemsSource = names;
        if (select is not null && names.Contains(select))
            ProfileList.SelectedItem = select;
        else if (names.Count > 0)
            ProfileList.SelectedIndex = 0;
        else
            ClearEditor();
    }

    // ---- profile selection -------------------------------------------------

    private void ProfileList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ProfileList.SelectedItem is not string name)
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
        SaveButton.IsEnabled = _tiles.Count > 0;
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
        SaveButton.IsEnabled = false;
        UpdateProperties(null);

        _suppressAudioEvent = true;
        ProfileAudio.Items.Clear();
        ProfileAudio.IsEnabled = false;
        _suppressAudioEvent = false;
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
        Canvas.SetLeft(_dragBorder, left);
        Canvas.SetTop(_dragBorder, top);

        _selected.X = (int)Math.Round((left - _offsetX) / _scale);
        _selected.Y = (int)Math.Round((top - _offsetY) / _scale);
        UpdateProperties(_selected);
    }

    private void Tile_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _dragBorder?.ReleaseMouseCapture();
        _dragBorder = null;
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

        if (tile is null)
        {
            PropName.Text = "—";
            PropPosition.Text = "—";
            PropPrimary.Text = "—";
            PrimaryButton.IsEnabled = false;
            PopulateModes(null);
            PopulateHdr(null);
            return;
        }

        PropName.Text = tile.Name;
        PropPosition.Text = $"{tile.X}, {tile.Y}";
        PropPrimary.Text = tile.IsPrimary ? "Yes" : "No";
        PrimaryButton.IsEnabled = tile.Enabled && !tile.IsPrimary;
        PopulateModes(tile);
        PopulateHdr(tile);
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
            MessageBox.Show(this, "A profile must keep at least one display on.", "Multimon",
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

        MessageBox.Show(this, $"Saved arrangement for '{_profileName}'.", "Multimon",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void NewFromCurrent_Click(object sender, RoutedEventArgs e)
    {
        var name = TextInputDialog.Prompt(this, "New Profile",
            "Save the current display configuration as a new profile:", "New Profile");
        if (name is null)
            return;

        if (_manager.Exists(name) &&
            MessageBox.Show(this, $"Profile '{name}' already exists. Overwrite it?", "Multimon",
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
            LoadProfileList(newName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Multimon", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (_profileName is null)
            return;

        if (MessageBox.Show(this, $"Delete profile '{_profileName}'?", "Multimon",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        _manager.Delete(_profileName);
        LoadProfileList();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
