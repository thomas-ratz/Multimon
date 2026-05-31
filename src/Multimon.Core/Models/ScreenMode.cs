namespace Multimon.Core.Models;

/// <summary>A supported display mode: a resolution at a refresh rate.</summary>
public readonly record struct ScreenMode(int Width, int Height, int RefreshHz)
{
    public override string ToString() => $"{Width} x {Height} @ {RefreshHz} Hz";
}
