namespace Multimon.Core.Models;

/// <summary>A selectable monitor resolution (width x height), independent of refresh rate.</summary>
public readonly record struct DisplayResolution(int Width, int Height)
{
    public override string ToString() => $"{Width} x {Height}";
}
