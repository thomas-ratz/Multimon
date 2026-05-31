using Multimon.Core.Models;

namespace Multimon.Core;

/// <summary>
/// Projects a <see cref="DisplaySetup"/> into editable monitor tiles and writes tile edits
/// (position, and later resolution) back into a setup. Pure data transformation over the
/// domain DTOs; no interop, fully testable.
/// </summary>
public static class DisplayArrangement
{
    /// <summary>Builds the editable monitor list from a profile's display configuration.</summary>
    public static List<MonitorTile> FromSetup(DisplaySetup setup)
    {
        var tiles = new List<MonitorTile>();

        foreach (var path in setup.Paths)
        {
            var srcIdx = (int)path.Source.ModeInfoIdx;
            if (srcIdx < 0 || srcIdx >= setup.Modes.Count)
                continue;

            var source = setup.Modes[srcIdx].Source;
            if (source is null)
                continue;

            tiles.Add(new MonitorTile
            {
                TargetId = path.Target.Id,
                AdapterLow = path.Target.AdapterId.Low,
                Name = ResolveName(setup, (int)path.Target.ModeInfoIdx, tiles.Count + 1),
                X = source.PositionX,
                Y = source.PositionY,
                Width = (int)source.Width,
                Height = (int)source.Height,
                RefreshHz = RoundHz(path.Target.RefreshRate),
                IsPrimary = source.PositionX == 0 && source.PositionY == 0,
                Enabled = path.Enabled,
                HdrEnabled = path.HdrEnabled,
            });
        }

        return tiles;
    }

    /// <summary>
    /// Returns a copy of <paramref name="setup"/> with each monitor's source-mode position
    /// (and size) updated from the matching tile. Positions are normalised so the primary
    /// monitor sits at the origin, which SetDisplayConfig requires.
    /// </summary>
    public static DisplaySetup WithPositions(DisplaySetup setup, IReadOnlyList<MonitorTile> tiles)
    {
        var normalised = Normalise(tiles);

        var sourceUpdates = new Dictionary<int, MonitorTile>();
        var targetUpdates = new Dictionary<int, TargetUpdate>();
        foreach (var path in setup.Paths)
        {
            var tile = normalised.FirstOrDefault(t => t.TargetId == path.Target.Id);
            if (tile is null)
                continue;

            var srcIdx = (int)path.Source.ModeInfoIdx;
            sourceUpdates[srcIdx] = tile;

            // Only touch the captured target timing when resolution or refresh actually
            // changed, so plain drags leave it exactly as-is.
            var original = srcIdx >= 0 && srcIdx < setup.Modes.Count ? setup.Modes[srcIdx].Source : null;
            var resChanged = original is not null && (original.Width != (uint)tile.Width || original.Height != (uint)tile.Height);
            var refreshChanged = tile.RefreshHz > 0 && RoundHz(path.Target.RefreshRate) != tile.RefreshHz;
            if (resChanged || refreshChanged)
                targetUpdates[(int)path.Target.ModeInfoIdx] = new TargetUpdate(tile, resChanged, refreshChanged);
        }

        var modes = new List<DisplayMode>(setup.Modes.Count);
        for (var i = 0; i < setup.Modes.Count; i++)
        {
            var mode = setup.Modes[i];

            if (sourceUpdates.TryGetValue(i, out var srcTile) && mode.Source is not null)
                modes.Add(WithSource(mode, srcTile));
            else if (targetUpdates.TryGetValue(i, out var update) && mode.Target is not null)
                modes.Add(UpdateTarget(mode, update));
            else
                modes.Add(mode);
        }

        // Rebuild paths so enabled flags and refresh rate are written back.
        var paths = setup.Paths
            .Select(p =>
            {
                var tile = normalised.FirstOrDefault(t => t.TargetId == p.Target.Id);
                if (tile is null)
                    return p;

                var refreshChanged = targetUpdates.TryGetValue((int)p.Target.ModeInfoIdx, out var u) && u.RefreshChanged;
                var target = refreshChanged ? WithRefresh(p.Target, tile.RefreshHz) : p.Target;
                return new DisplayPath
                {
                    Source = p.Source,
                    Target = target,
                    Flags = p.Flags,
                    Enabled = tile.Enabled,
                    HdrEnabled = tile.HdrEnabled,
                };
            })
            .ToList();

        return new DisplaySetup
        {
            Paths = paths,
            Modes = modes,
            Monitors = setup.Monitors,
        };
    }

    private readonly record struct TargetUpdate(MonitorTile Tile, bool ResChanged, bool RefreshChanged);

    private static DisplayMode WithSource(DisplayMode mode, MonitorTile tile) => new()
    {
        InfoType = mode.InfoType,
        Id = mode.Id,
        AdapterId = mode.AdapterId,
        Source = new SourceMode
        {
            Width = (uint)tile.Width,
            Height = (uint)tile.Height,
            PixelFormat = mode.Source!.PixelFormat,
            PositionX = tile.X,
            PositionY = tile.Y,
        },
    };

    private static DisplayMode UpdateTarget(DisplayMode mode, TargetUpdate update)
    {
        var signal = mode.Target!.VideoSignal;
        var size = update.ResChanged
            ? new Region2D { Cx = (uint)update.Tile.Width, Cy = (uint)update.Tile.Height }
            : null;

        return new DisplayMode
        {
            InfoType = mode.InfoType,
            Id = mode.Id,
            AdapterId = mode.AdapterId,
            Target = new TargetMode
            {
                VideoSignal = new VideoSignalInfo
                {
                    PixelRate = signal.PixelRate,
                    HSyncFreq = signal.HSyncFreq,
                    VSyncFreq = update.RefreshChanged
                        ? new Rational { Numerator = (uint)update.Tile.RefreshHz, Denominator = 1 }
                        : signal.VSyncFreq,
                    ActiveSize = size ?? signal.ActiveSize,
                    TotalSize = size ?? signal.TotalSize,
                    VideoStandard = signal.VideoStandard,
                    ScanLineOrdering = signal.ScanLineOrdering,
                },
            },
        };
    }

    private static PathTarget WithRefresh(PathTarget target, int hz) => new()
    {
        AdapterId = target.AdapterId,
        Id = target.Id,
        ModeInfoIdx = target.ModeInfoIdx,
        OutputTechnology = target.OutputTechnology,
        Rotation = target.Rotation,
        Scaling = target.Scaling,
        RefreshRate = new Rational { Numerator = (uint)hz, Denominator = 1 },
        ScanLineOrdering = target.ScanLineOrdering,
        TargetAvailable = target.TargetAvailable,
        StatusFlags = target.StatusFlags,
    };

    private static int RoundHz(Rational rate) =>
        rate.Denominator == 0 ? 0 : (int)Math.Round((double)rate.Numerator / rate.Denominator);

    /// <summary>
    /// Translates the arrangement so the primary monitor (or, if none, the top-left-most
    /// one) sits at (0,0). Returns fresh tiles; the inputs are not mutated.
    /// </summary>
    public static IReadOnlyList<MonitorTile> Normalise(IReadOnlyList<MonitorTile> tiles)
    {
        if (tiles.Count == 0)
            return tiles;

        var anchor = tiles.FirstOrDefault(t => t.IsPrimary);
        var offsetX = anchor?.X ?? tiles.Min(t => t.X);
        var offsetY = anchor?.Y ?? tiles.Min(t => t.Y);

        return tiles
            .Select(t => new MonitorTile
            {
                TargetId = t.TargetId,
                AdapterLow = t.AdapterLow,
                Name = t.Name,
                X = t.X - offsetX,
                Y = t.Y - offsetY,
                Width = t.Width,
                Height = t.Height,
                RefreshHz = t.RefreshHz,
                IsPrimary = t.IsPrimary,
                Enabled = t.Enabled,
                HdrEnabled = t.HdrEnabled,
                HdrSupported = t.HdrSupported,
            })
            .ToList();
    }

    private static string ResolveName(DisplaySetup setup, int targetModeIdx, int ordinal)
    {
        if (targetModeIdx >= 0 && targetModeIdx < setup.Monitors.Count)
        {
            var name = setup.Monitors[targetModeIdx].FriendlyName;
            if (!string.IsNullOrWhiteSpace(name))
                return name;
        }
        return $"Display {ordinal}";
    }
}
