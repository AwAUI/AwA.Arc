using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;

namespace AwA.Arc.Pro;

/// <summary>
/// Geometry and typography tokens of <see cref="SplitBar"/> matching official <c>TKCode.Arc.SplitBarToken</c> 1:1.
/// </summary>
internal static class SplitBarTokens
{
    public const double BarHeight = 44.0;
    public const double BarRadius = 12.0;
    public const double SegmentGap = 2.0;
    public const double SegmentRadius = 4.0;
    public const double HighlightLift = 0.0;
    public const double DimOpacity = 0.5;
    public const double SectionGap = 12.0;
    public const double LegendItemGap = 4.0;
    public const double LegendLineGap = 2.0;
    public const double DotSize = 12.0;
    public const double CapWidth = 3.0;
    public const double FillMix = 0.42;
    public const double HighlightFillMix = 0.62;
    public const double HighlightGrow = 0.045;
    public const double LabelInset = 10.0;
    public const double LabelFitPadding = 24.0;
    public const double LabelNameGap = 5.0;
    public const double LaneNameGap = 4.0;
    public const double LaneHeight = 40.0;
    public const double LaneLabelTop = 18.0;
    public const double LeaderDepth = 15.0;
    public const double LaneLabelGap = 16.0;
    public const double LastLabelExtraWidth = 6.0;
    public const double LaneEdgeInset = 4.0;
    public const double ReadoutSwatchSize = 8.0;
    public const double ReadoutSwatchRadius = 2.0;
    public const double ReadoutSpacing = 8.0;
    public const double HeadColumnGap = 16.0;
    public const double HeadRowGap = 8.0;
    public const double TitleGap = 2.0;

    public const float TitleFontSize = 15f;
    public const float BodyFontSize = 13f;
    public const float ReadoutFontSize = 17f;
    public const float LabelFontSize = 12f;

    public const double TitleLineHeight = 21.0;
    public const double BodyLineHeight = 18.2;
    public const double ReadoutLineHeight = 20.4;
    public const double LabelLineHeight = 16.8; // 12 * 1.4
    public const double LegendShareMinWidth = 33.8;
}

/// <summary>
/// Color resolution and OKLab mixing helpers matching official <c>TKCode.Arc.SplitBarColors</c> 1:1.
/// </summary>
public static class SplitBarColors
{
    /// <summary>
    /// The chart series colors of the default Arc palette as specified in OKLCH before sRGB gamut mapping.
    /// Arc mixes the specified color (more saturated than the gamut-mapped sRGB value for orange and teal),
    /// so segment fills match Arc's CSS <c>color-mix(in oklab, ...)</c> to within ±1 RGB channel.
    /// </summary>
    private static readonly Dictionary<uint, (double L, double C, double H)> s_specified = new()
    {
        [0xFF55ADFF] = (0.73, 0.15, 250.0),
        [0xFF9C37BE] = (0.54, 0.21, 316.0),
        [0xFFE66E00] = (0.665, 0.21, 65.0),
        [0xFF00A861] = (0.63, 0.18, 160.0),
        [0xFF1F7DCF] = (0.58, 0.15, 250.0),
        [0xFF7128A5] = (0.45, 0.19, 307.0),
        [0xFFE58F00] = (0.72, 0.18, 74.0),
        [0xFF009E84] = (0.58, 0.21, 182.0),
    };

    /// <summary>
    /// Default color cycle for <see cref="SplitBar"/>: Series 1..4 followed by two neutrals (<see cref="ArcDesignTokens.TextMuted"/>
    /// and <see cref="ArcDesignTokens.BorderStrong"/>), wrapping every 6 segments — matching <c>SplitBarTrack.SeriesBrush</c>.
    /// </summary>
    public static Color SeriesColor(ArcDesignTokens tokens, int index)
    {
        int i = ((index % 6) + 6) % 6;
        return i switch
        {
            0 => tokens.Series1,
            1 => tokens.Series2,
            2 => tokens.Series3,
            3 => tokens.Series4,
            4 => tokens.TextMuted,
            _ => tokens.BorderStrong,
        };
    }

    /// <summary>
    /// Mixes <paramref name="mix"/> of <paramref name="color"/> over <paramref name="surface"/> in OKLab space,
    /// matching Arc's <c>color-mix(in oklab, color mix%, surface)</c> with sRGB channel clipping.
    /// </summary>
    public static Color Mix(Color color, Color surface, double mix)
    {
        var (l1, a1, b1) = ToOklab(surface);
        double l2, a2, b2;
        uint argb = ToArgb32(color);
        if (s_specified.TryGetValue(argb, out var lch))
        {
            double h = lch.H * Math.PI / 180.0;
            l2 = lch.L;
            a2 = lch.C * Math.Cos(h);
            b2 = lch.C * Math.Sin(h);
        }
        else
        {
            (l2, a2, b2) = ToOklab(color);
        }

        double t = Math.Clamp(mix * Math.Clamp((double)color.A, 0.0, 1.0), 0.0, 1.0);
        return FromOklab(l1 + (l2 - l1) * t, a1 + (a2 - a1) * t, b1 + (b2 - b1) * t);
    }

    internal static string ToCss(Color c, float alpha = 1f)
    {
        int r = (int)Math.Clamp(MathF.Round(c.R * 255f), 0f, 255f);
        int g = (int)Math.Clamp(MathF.Round(c.G * 255f), 0f, 255f);
        int b = (int)Math.Clamp(MathF.Round(c.B * 255f), 0f, 255f);
        float a = Math.Clamp(c.A * alpha, 0f, 1f);
        return a >= 0.999f
            ? string.Format(CultureInfo.InvariantCulture, "rgb({0},{1},{2})", r, g, b)
            : string.Format(CultureInfo.InvariantCulture, "rgba({0},{1},{2},{3:0.###})", r, g, b, a);
    }

    private static uint ToArgb32(Color c)
    {
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }

    private static (double L, double A, double B) ToOklab(Color color)
    {
        double r = Decode(color.R);
        double g = Decode(color.G);
        double b = Decode(color.B);
        double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        double m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        double s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        return (
            0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    private static Color FromOklab(double lightness, double a, double b)
    {
        double l_ = lightness + 0.3963377774 * a + 0.2158037573 * b;
        double m_ = lightness - 0.1055613458 * a - 0.0638541728 * b;
        double s_ = lightness - 0.0894841775 * a - 1.2914855480 * b;
        double l = l_ * l_ * l_;
        double m = m_ * m_ * m_;
        double s = s_ * s_ * s_;
        double r = 4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s;
        double g = -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s;
        double bl = -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s;
        return Color.FromRgba(Encode(r), Encode(g), Encode(bl), 255);
    }

    private static double Decode(double v) => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);

    private static byte Encode(double v)
    {
        v = Math.Clamp(v, 0.0, 1.0);
        double e = v <= 0.0031308 ? 12.92 * v : 1.055 * Math.Pow(v, 1.0 / 2.4) - 0.055;
        return (byte)Math.Round(Math.Clamp(e, 0.0, 1.0) * 255.0);
    }
}
