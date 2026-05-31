using Multimon.Core.Models;

namespace Multimon.Core;

/// <summary>
/// Pure operations over a <see cref="DisplaySetup"/> that the platform layer consumes.
/// </summary>
public static class DisplayConfig
{
    /// <summary>
    /// Returns a setup containing only the enabled displays, with mode indices and the
    /// parallel monitor list rebuilt to stay consistent. Applying this turns off every
    /// display that is not present (disabled displays in the profile).
    /// </summary>
    public static DisplaySetup ActiveSubset(DisplaySetup setup)
    {
        var modeMap = new Dictionary<int, int>();
        var modes = new List<DisplayMode>();
        var monitors = new List<MonitorInfo>();

        int Remap(uint oldIndex)
        {
            var old = (int)oldIndex;
            if (modeMap.TryGetValue(old, out var existing))
                return existing;

            var newIndex = modes.Count;
            modes.Add(old >= 0 && old < setup.Modes.Count ? setup.Modes[old] : new DisplayMode());
            monitors.Add(old >= 0 && old < setup.Monitors.Count ? setup.Monitors[old] : new MonitorInfo());
            modeMap[old] = newIndex;
            return newIndex;
        }

        var paths = new List<DisplayPath>();
        foreach (var path in setup.Paths)
        {
            if (!path.Enabled)
                continue;

            var newSource = (uint)Remap(path.Source.ModeInfoIdx);
            var newTarget = (uint)Remap(path.Target.ModeInfoIdx);

            paths.Add(new DisplayPath
            {
                Flags = path.Flags,
                Enabled = true,
                Source = CloneSource(path.Source, newSource),
                Target = CloneTarget(path.Target, newTarget),
            });
        }

        return new DisplaySetup { Paths = paths, Modes = modes, Monitors = monitors };
    }

    private static PathSource CloneSource(PathSource s, uint modeInfoIdx) => new()
    {
        AdapterId = s.AdapterId,
        Id = s.Id,
        ModeInfoIdx = modeInfoIdx,
        StatusFlags = s.StatusFlags,
    };

    private static PathTarget CloneTarget(PathTarget t, uint modeInfoIdx) => new()
    {
        AdapterId = t.AdapterId,
        Id = t.Id,
        ModeInfoIdx = modeInfoIdx,
        OutputTechnology = t.OutputTechnology,
        Rotation = t.Rotation,
        Scaling = t.Scaling,
        RefreshRate = t.RefreshRate,
        ScanLineOrdering = t.ScanLineOrdering,
        TargetAvailable = t.TargetAvailable,
        StatusFlags = t.StatusFlags,
    };
}
