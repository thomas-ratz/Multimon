namespace Multimon.Core.Models;

/// <summary>
/// An editor-friendly projection of a single monitor within a profile: its identity, its
/// position in the virtual desktop, and its resolution. The editor manipulates these and
/// writes the changes back into the underlying <see cref="DisplaySetup"/>.
/// </summary>
public sealed class MonitorTile
{
    /// <summary>Stable target id, used to map the tile back to its path on save.</summary>
    public required uint TargetId { get; init; }

    /// <summary>Low part of the adapter id at capture time (display only; drifts across reboots).</summary>
    public uint AdapterLow { get; init; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Top-left position in virtual-desktop pixels. Mutable: the editor drags these.</summary>
    public int X { get; set; }
    public int Y { get; set; }

    public int Width { get; set; }
    public int Height { get; set; }

    /// <summary>Refresh rate in whole Hz (0 when unknown).</summary>
    public int RefreshHz { get; set; }

    /// <summary>The primary monitor sits at the virtual-desktop origin (0,0).</summary>
    public bool IsPrimary { get; set; }

    /// <summary>Whether this display is on in the profile. Disabled displays are turned off on apply.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Desired HDR state: null = leave unchanged, true = on, false = off.</summary>
    public bool? HdrEnabled { get; set; }

    /// <summary>Whether the connected monitor supports HDR (live, not persisted).</summary>
    public bool HdrSupported { get; set; }

    public override string ToString() => $"{Name} ({Width}x{Height} @ {X},{Y})";
}
