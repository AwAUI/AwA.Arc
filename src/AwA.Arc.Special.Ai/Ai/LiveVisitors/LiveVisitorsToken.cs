using System;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry and OKLab/OKLCH palette tokens of <see cref="LiveVisitors"/> (1:1 port of official
/// <c>TKCode.Arc.LiveVisitorsToken</c>): the card (at most 640 wide, radius 20, 20 padding, 16 below 520), header,
/// rolling count, map dots/pings, row lists/bars, and accent-independent land dot color.
/// </summary>
internal static class LiveVisitorsTokens
{
    // Card geometry
    public const float CardMaxWidth = 640f;
    public const float CardCornerRadius = 20f;
    public const float CardPadding = 20f;
    public const float NarrowCardPadding = 16f;
    public const float NarrowWidth = 520f;
    public const float SectionGap = 16f;
    public const float ColumnGap = 24f;
    public const float StackedGap = 16f;

    // Header
    public const float HeaderHeight = 28f;
    public const float StatusDotSize = 8f;
    public const float StatusPulseScale = 2.6f;
    public const float StatusFontSize = 12f;
    public const float StatusGap = 8f;

    // Pause button
    public const float PauseButtonSize = 28f;
    public const float PauseGlyphSize = 14f;
    public const float PauseCornerRadius = 8f;

    // Rolling count
    public const float CountFontSize = 36f;
    public const float CountLineHeight = 40f;
    public const float CountLetterSpacing = -1f;
    public const float CountLabelGap = 8f;
    public const float CountPlaceholderWidth = 72f;

    // Map
    public const float PingDot = 2.5f;
    public const float EventPingDot = 3.5f;
    public const float RingReach = 12f;
    public const float EventRingReach = 18f;
    public const float RingThickness = 1.25f;
    public const float EventRingThickness = 2f;
    public const float MapLabelFontSize = 11f;

    // Lists & rows
    public const float HeadingFontSize = 12f;
    public const float HeadingLineHeight = 16f;
    public const float HeadingGap = 8f;
    public const float RowHeight = 32f;
    public const float BarHeight = 28f;
    public const float BarCornerRadius = 6f;
    public const float RowFontSize = 13f;
    public const float RowInset = 10f;
    public const float CountColumnWidth = 44f;

    // Event code chip & time column
    public const float CodeChipWidth = 24f;
    public const float CodeChipHeight = 16f;
    public const float CodeChipCornerRadius = 4f;
    public const float CodeChipFontSize = 10f;
    public const float EventGap = 10f;
    public const float TimeColumnWidth = 36f;

    /// <summary>The land dots: foreground mixed into surface in OKLab (16% Light, 22% Dark; accent-independent).</summary>
    public static Color ResolveLandColor(ArcDesignTokens tokens)
        => Oklch.MixOklab(tokens.Surface, tokens.Foreground, tokens.IsDark ? 0.22 : 0.16);

    /// <summary>The status dot color: paused always wins (TextMuted), then NoData/Connecting (TextMuted), Reconnecting (Warning), Offline (Danger), Live (Success).</summary>
    public static Color ResolveStatusColor(
        ArcDesignTokens tokens,
        LiveVisitorsConnection connection,
        bool isPaused,
        bool isEmpty)
    {
        if (isPaused || isEmpty)
        {
            return tokens.TextMuted;
        }
        return connection switch
        {
            LiveVisitorsConnection.Connecting => tokens.TextMuted,
            LiveVisitorsConnection.Reconnecting => tokens.Warning,
            LiveVisitorsConnection.Offline => tokens.Danger,
            _ => tokens.Success,
        };
    }

    /// <summary>Hover highlight tint for page bars (slightly elevated accent mix in OKLab).</summary>
    public static Color ResolveBarHoverColor(ArcDesignTokens tokens)
        => Oklch.MixOklab(tokens.AccentSubtle, tokens.Accent, tokens.IsDark ? 0.18 : 0.14);

    /// <summary>Pack a <see cref="Color"/> into a 32-bit RGBA key for DisplayList cache validation.</summary>
    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    /// <summary>
    /// Exact CSS <c>ease-out</c> (<c>cubic-bezier(0, 0, 0.58, 1)</c>) evaluated analytically via Newton-Raphson,
    /// matching <c>AiHeightBox.EaseOut</c> in official <c>TKCode.Arc</c>.
    /// </summary>
    public static double CssEaseOut(double x) => EvalCubicBezier(x, 0.0, 0.0, 0.58, 1.0);

    /// <summary>
    /// Arc standard easing (<c>cubic-bezier(0.2, 0, 0, 1)</c>), matching <c>ArcEasings.Standard</c>.
    /// </summary>
    public static double StandardEase(double x) => EvalCubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    private static double EvalCubicBezier(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Solve Bx(t) = x for t in [0, 1] using Newton-Raphson with bisection fallback.
        double cx = 3.0 * x1;
        double bx = 3.0 * (x2 - x1) - cx;
        double ax = 1.0 - cx - bx;

        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double xEst = ((ax * t + bx) * t + cx) * t - x;
            if (Math.Abs(xEst) < 1e-7)
            {
                break;
            }
            double dx = (3.0 * ax * t + 2.0 * bx) * t + cx;
            if (Math.Abs(dx) < 1e-7)
            {
                break;
            }
            t -= xEst / dx;
        }

        if (t < 0.0 || t > 1.0)
        {
            double lo = 0.0, hi = 1.0;
            t = x;
            for (int i = 0; i < 20; i++)
            {
                double xEst = ((ax * t + bx) * t + cx) * t;
                if (Math.Abs(xEst - x) < 1e-7) break;
                if (xEst < x) lo = t; else hi = t;
                t = 0.5 * (lo + hi);
            }
        }

        double cy = 3.0 * y1;
        double by = 3.0 * (y2 - y1) - cy;
        double ay = 1.0 - cy - by;
        return ((ay * t + by) * t + cy) * t;
    }
}
