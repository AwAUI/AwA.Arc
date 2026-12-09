using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Geometry and accent-independent colors of <see cref="VoiceRecorder"/> matching official Arc
/// <c>VoiceRecorderToken</c> 1:1.
/// </summary>
internal static class VoiceRecorderTokens
{
    public const double MessageGap = 12.0;
    public const double BubbleHeight = 44.0;
    public const double BubblePaddingLeft = 6.0;
    public const double BubblePaddingRight = 14.0;
    public const double BubblePaddingY = 6.0;
    public const double BubbleGap = 10.0;
    public const double BubbleWaveHeight = 22.0;
    public const double PlaySize = 32.0;
    public const double AvatarSize = 28.0;
    public const double BubbleTimeOpacity = 0.8;

    public const double ComposerHeight = 48.0;
    public const double ComposerGap = 8.0;
    public const double DiscardSize = 40.0;
    public const double LiveWaveHeight = 28.0;
    public const double ReviewWaveHeight = 24.0;
    public const double RecordDotSize = 8.0;
    public const double RecordingRowLeft = 16.0;
    public const double RecordingRowRight = 14.0;
    public const double ReviewRowLeft = 8.0;
    public const double ReviewRowRight = 14.0;
    public const double RowInnerSpacing = 10.0;

    /// <summary>The live bar's tint: the muted surface with 5.5% of the foreground in OKLab.</summary>
    public static Color RecordingBackground(ArcDesignTokens tokens) =>
        Oklch.MixOklab(tokens.SurfaceMuted, tokens.Foreground, 0.055);

    /// <summary>The review bar's tint: SurfaceMuted.</summary>
    public static Color ReviewBackground(ArcDesignTokens tokens) =>
        tokens.SurfaceMuted;

    /// <summary>The record dot and the trash glyph under the pointer: a rose red, apart from the danger color.</summary>
    public static Color RecordColor(ArcDesignTokens tokens) =>
        tokens.IsDark ? Oklch.ToColor(0.71, 0.155, 8) : Oklch.ToColor(0.53, 0.18, 10);
}

/// <summary>
/// Lucide 24×24 SVG glyphs styled identically to <c>VoiceRecorderTheme.axaml</c>:
/// solid filled Play, Pause, and Stop Square (stroke-width 2), bold ArrowUp (stroke-width 2),
/// and standard Mic &amp; Trash2 (stroke-width 1.75).
/// </summary>
internal static class VoiceRecorderGlyphs
{
    public static readonly SvgDocument PlaySolid = BuildGlyph(
        "M5 5a2 2 0 0 1 3.008-1.728l11.997 6.998a2 2 0 0 1 .003 3.458l-12 7A2 2 0 0 1 5 19z",
        filled: true, strokeWidth: "2");

    public static readonly SvgDocument PauseSolid = BuildGlyph(
        "M15 3h3a1 1 0 0 1 1 1v16a1 1 0 0 1 -1 1h-3a1 1 0 0 1 -1 -1v-16a1 1 0 0 1 1 -1z " +
        "M6 3h3a1 1 0 0 1 1 1v16a1 1 0 0 1 -1 1h-3a1 1 0 0 1 -1 -1v-16a1 1 0 0 1 1 -1z",
        filled: true, strokeWidth: "2");

    public static readonly SvgDocument SquareSolid = BuildGlyph(
        "M5 3h14a2 2 0 0 1 2 2v14a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-14a2 2 0 0 1 2 -2z",
        filled: true, strokeWidth: "2");

    public static readonly SvgDocument ArrowUpBold = BuildGlyph(
        "M5 12l7-7 7 7 M12 19V5",
        filled: false, strokeWidth: "2");

    public static readonly SvgDocument Mic = ArcIcons.Mic;

    public static readonly SvgDocument Trash2 = ArcIcons.Trash2;

    private static SvgDocument BuildGlyph(string pathData, bool filled, string strokeWidth) =>
        SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"" + (filled ? "currentColor" : "none") + "\" stroke=\"currentColor\" stroke-width=\"" + strokeWidth + "\" " +
            "stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"" + pathData + "\"/></svg>");
}

/// <summary>
/// Static waveform layout &amp; dual-tone drawing matching official Arc <c>VoiceRecorderBars</c> 1:1.
/// Every bar is drawn twice: at 28% opacity and then, clipped to <c>extent * progress</c>, at full strength,
/// so the played portion fills in smoothly from the left without any layout pass.
/// </summary>
internal static class VoiceRecorderBarsPainter
{
    public const double Gap = 2.0;
    public const double BarWidth = 3.0;
    public const double MinFlexibleBar = 1.5;
    public const double UnplayedOpacity = 0.28;

    /// <summary>Computes the bar layout for <paramref name="count"/> bars in <paramref name="width"/>.</summary>
    public static (int Count, double Bar, double Extent) Fit(int count, double width, bool flexible)
    {
        if (count <= 0 || width <= 0)
        {
            return (0, 0, 0);
        }
        double bar = (width - Gap * (count - 1)) / count;
        if (flexible)
        {
            if (bar < MinFlexibleBar)
            {
                // Fewer bars rather than bars cut off at the right.
                count = Math.Max(1, (int)Math.Floor((width + Gap) / (MinFlexibleBar + Gap)));
                bar = MinFlexibleBar;
            }
            bar = Math.Min(BarWidth, bar);
        }
        else
        {
            bar = Math.Clamp(bar, 0.5, BarWidth);
        }
        return (count, bar, count * bar + (count - 1) * Gap);
    }

    /// <summary>Natural un-squeezed width of <paramref name="count"/> bubble bars.</summary>
    public static double NaturalWidth(int count) =>
        count <= 0 ? 0.0 : count * BarWidth + (count - 1) * Gap;

    /// <summary>
    /// Draws static dual-tone bars inside <paramref name="rect"/> and returns the horizontal extent covered.
    /// </summary>
    public static double Draw(
        DrawingContext dc,
        Rect rect,
        IReadOnlyList<double> peaks,
        double progress,
        Color foreground,
        bool flexible,
        ref double[]? resampledCache,
        ref int resampledForCount)
    {
        if (peaks.Count == 0 || rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return 0.0;
        }
        var (count, bar, extent) = Fit(peaks.Count, rect.Width, flexible);
        if (count <= 0)
        {
            return 0.0;
        }

        IReadOnlyList<double> drawnPeaks;
        if (count == peaks.Count)
        {
            drawnPeaks = peaks;
        }
        else
        {
            if (resampledCache is null || resampledForCount != count)
            {
                resampledCache = VoiceRecorderPeaks.Resample(peaks, count);
                resampledForCount = count;
            }
            drawnPeaks = resampledCache;
        }

        Color unplayed = ArcSpecialParts.WithAlpha(foreground, foreground.A * (float)UnplayedOpacity);
        DrawBars(dc, rect.Left, rect.Top, rect.Height, drawnPeaks, count, bar, unplayed);

        double clamped = Math.Clamp(progress, 0.0, 1.0);
        if (clamped > 0.0)
        {
            dc.Save();
            dc.ClipRect(new Rect(rect.Left, rect.Top, (float)(extent * clamped), rect.Height));
            DrawBars(dc, rect.Left, rect.Top, rect.Height, drawnPeaks, count, bar, foreground);
            dc.Restore();
        }
        return extent;
    }

    private static void DrawBars(
        DrawingContext dc,
        float originX,
        float originY,
        float height,
        IReadOnlyList<double> peaks,
        int count,
        double bar,
        Color color)
    {
        double radius = Math.Min(2.0, bar * 0.5);
        float barF = (float)bar;
        for (int i = 0; i < count; i++)
        {
            double h = Math.Clamp(peaks[i], 0.0, 1.0) * height;
            if (h <= 0.1)
            {
                continue;
            }
            float r = (float)Math.Min(radius, h * 0.5);
            float x = originX + (float)(i * (bar + Gap));
            float y = originY + (float)((height - h) * 0.5);
            dc.FillRoundRect(new RoundRect(new Rect(x, y, barF, (float)h), r), color);
        }
    }
}

/// <summary>
/// Live scrolling waveform matching official Arc <c>VoiceRecorderLiveWave</c> 1:1.
/// Every 90ms sample enters at the right edge as a 3px bar and travels left at 55.56px/s (5px per sample),
/// growing linearly from 3px to its target height over 110ms after a 17ms delay, fading to 25% across the left quarter.
/// Reduced &amp; Off: bars step left one place per sample at full height. Zero allocations per frame.
/// </summary>
internal static class VoiceRecorderLiveWavePainter
{
    public const double Pitch = 5.0;
    public const double Bar = 3.0;
    public const double MinBarHeight = 3.0;
    public const double Interval = 0.09;
    public const double GrowDelay = 0.017;
    public const double GrowTime = 0.11;
    public const double FadeShare = 0.25;
    public const double FadeFloor = 0.25;

    /// <summary>The centre x of sample <paramref name="index"/> at <paramref name="time"/> in a wave <paramref name="width"/> wide.</summary>
    public static double CentreX(int index, double time, double width, bool smooth, int newest)
    {
        double right = width - Bar * 0.5;
        return smooth
            ? right - (time - index * Interval) * (Pitch / Interval)
            : right - (newest - index) * Pitch;
    }

    /// <summary>The drawn height of a sample born <paramref name="age"/> seconds ago whose full height is <paramref name="target"/>.</summary>
    public static double GrownHeight(double target, double age, bool smooth)
    {
        target = Math.Max(MinBarHeight, target);
        if (!smooth)
        {
            return target;
        }
        double t = Math.Clamp((age - GrowDelay) / GrowTime, 0.0, 1.0);
        return MinBarHeight + (target - MinBarHeight) * t;
    }

    /// <summary>The opacity of a bar whose left edge is at <paramref name="left"/>.</summary>
    public static double Alpha(double left, double width) =>
        width <= 0 ? 1.0 : Math.Clamp(left / (FadeShare * width), FadeFloor, 1.0);

    public static void Draw(
        DrawingContext dc,
        Rect rect,
        double[] samples,
        int count,
        double time,
        bool smooth,
        Color foreground)
    {
        if (count <= 0 || rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return;
        }
        int newest = count - 1;
        double scale = Math.Max(MinBarHeight, rect.Height - 4.0);
        float barF = (float)Bar;
        float radius = barF * 0.5f;

        dc.Save();
        dc.ClipRect(rect);
        for (int i = newest; i >= 0; i--)
        {
            double cx = CentreX(i, time, rect.Width, smooth, newest);
            if (cx < -Bar)
            {
                break;
            }
            double level = i < samples.Length ? samples[i] : VoiceRecorderPeaks.Silence;
            double h = GrownHeight(level * scale, time - i * Interval, smooth);
            double left = cx - Bar * 0.5;
            double alpha = Alpha(left, rect.Width);
            Color fill = alpha >= 0.999
                ? foreground
                : ArcSpecialParts.WithAlpha(foreground, foreground.A * (float)alpha);
            float y = rect.Top + (float)((rect.Height - h) * 0.5);
            dc.FillRoundRect(new RoundRect(new Rect(rect.Left + (float)left, y, barF, (float)h), MathF.Min(radius, (float)(h * 0.5))), fill);
        }
        dc.Restore();
    }
}

/// <summary>
/// Shared typography, blur-filter caching, and initials helpers for <see cref="VoiceRecorder"/>.
/// </summary>
internal static class VoiceRecorderTextHelper
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly ConcurrentDictionary<int, Filter> s_blurCache = new();

    public static TextLayout CreateTextLayout(
        TextEngine engine,
        string text,
        float fontSize,
        bool tabular = false,
        FontWeight? weight = null,
        float maxWidth = float.PositiveInfinity,
        bool ellipsis = false)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = weight ?? FontWeight.Normal,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = ellipsis ? "…" : null,
        };
        return engine.CreateLayout(text, para, maxWidth);
    }

    public static Filter? GetBlurFilter(double radiusPx)
    {
        if (radiusPx <= 0.08)
        {
            return null;
        }
        int key = Math.Clamp((int)Math.Round(radiusPx * 20.0), 1, 200);
        return s_blurCache.GetOrAdd(key, static k =>
        {
            float r = k / 20f;
            // Convert CSS blur radius to Gaussian sigma (approx r * 0.577 + 0.3)
            float sigma = r * 0.57735f + 0.25f;
            return new Filter(FilterOperation.Blur(sigma));
        });
    }

    /// <summary>The first letters of the first two words, upper-cased (matches <c>VoiceRecorderAvatar.Initials</c>).</summary>
    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }
        string[] parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return string.Empty;
        }
        string first = char.ToUpperInvariant(parts[0][0]).ToString();
        return parts.Length > 1 ? first + char.ToUpperInvariant(parts[1][0]) : first;
    }
}
