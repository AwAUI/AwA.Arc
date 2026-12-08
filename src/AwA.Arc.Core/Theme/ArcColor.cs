using System;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Color blending for controls that draw themselves: sRGB channel lerp and OKLab perceptual mixing.
/// Ported from TKCode.Arc.Core/Theme/ArcColor.cs.
/// </summary>
public static class ArcColor
{
    /// <summary>Mixes <paramref name="from"/> towards <paramref name="to"/> channel by channel in sRGB.</summary>
    public static Color Lerp(Color from, Color to, double t)
    {
        t = double.IsNaN(t) ? 0 : Math.Clamp(t, 0, 1);
        return Color.Lerp(from, to, (float)t);
    }

    /// <summary>Mixes in OKLab (<see cref="Oklch.MixOklab"/>), <paramref name="t"/> clamped to 0..1.</summary>
    public static Color LerpOklab(Color from, Color to, double t)
        => Oklch.MixOklab(from, to, double.IsNaN(t) ? 0 : Math.Clamp(t, 0, 1));

    /// <summary><paramref name="color"/> with its alpha multiplied by <paramref name="opacity"/> (clamped to 0..1).</summary>
    public static Color WithOpacity(Color color, double opacity)
    {
        double f = double.IsNaN(opacity) ? 0 : Math.Clamp(opacity, 0, 1);
        return new Color(color.R, color.G, color.B, (float)(color.A * f));
    }
}
