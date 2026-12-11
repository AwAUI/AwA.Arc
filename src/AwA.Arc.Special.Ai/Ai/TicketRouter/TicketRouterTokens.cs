using System;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, breakpoint, and motion timing tokens of <see cref="TicketRouter"/>,
/// matching official <c>TKCode.Arc.TicketRouterToken</c> and <c>TicketRouterMotion</c> 1:1.
/// </summary>
internal static class TicketRouterTokens
{
    public static readonly string[] UiFonts =
        ["Inter", "-apple-system", "BlinkMacSystemFont", "SF Pro Text", "Segoe UI", "Roboto", "sans-serif"];

    // ---- Card geometry (from TKCode.Arc TicketRouterToken) ----
    public const float CardPadding = 16f;
    public const float CardMaxWidth = 840f;
    public const float CardCornerRadius = 20f;
    public const float SectionGap = 12f;

    // ---- Header ----
    public const float HeaderHeight = 32f;
    public const float MarkTileSize = 28f;
    public const float MarkGlyphSize = 16f;
    public const float TitleFontSize = 14f;
    public const float MetaFontSize = 12f;
    public const float StatusDotSize = 6f;

    // ---- Incoming ticket card & notice ----
    public const float TicketHeight = 88f;
    public const float TicketPadX = 12f;
    public const float TicketPadY = 10f;
    public const float TicketCornerRadius = 14f;
    public const float ChannelTileSize = 24f;
    public const float ChannelGlyphSize = 14f;
    public const float ChannelTileRadius = 7f;
    public const float SubjectFontSize = 14f;
    public const float PreviewFontSize = 13f;

    // ---- Classifier strip ----
    public const float StripHeight = 32f;
    public const float StripStackedHeight = 64f;
    public const float ChipHeight = 24f;
    public const float ChipPadX = 8f;
    public const float ChipGlyphSize = 13f;
    public const float ChipFontSize = 12f;
    public const float ChipGap = 6f;
    public const float MeterWidth = 44f;
    public const float MeterHeight = 4f;

    // ---- Connector ----
    public const float ConnectorHeight = 24f;
    public const float ConnectorStrokeWidth = 1f;
    public const float PulseStrokeWidth = 2f;

    // ---- Lanes & rows ----
    public const float LaneGap = 8f;
    public const float LanePadding = 8f;
    public const float LaneCornerRadius = 14f;
    public const float LaneHeaderHeight = 24f;
    public const float LaneLabelFontSize = 12f;
    public const float RowHeight = 40f;
    public const float RowGap = 6f;
    public const float RowExtent = RowHeight + RowGap;
    public const float RowPadX = 8f;
    public const float RowCornerRadius = 10f;
    public const float RowAvatarSize = 22f;
    public const float RowSubjectFontSize = 13f;
    public const float RowMetaFontSize = 11f;

    // ---- Responsive breakpoints (from TKCode.Arc TicketRouter) ----
    public const double NarrowWidth = 600.0;
    public const double CompactWidth = 400.0;
    public const int HistoryCap = 80;

    // ---- Motion timings (1:1 with TKCode.Arc TicketRouterMotion) ----
    /// <summary>The ticket card crossfades in: 220 ms.</summary>
    public const double ArriveSeconds = 0.22;

    /// <summary>The simulated classifier's reading time: 700 ms.</summary>
    public const double ClassifySeconds = 0.70;

    /// <summary>Labels fade in (4 × 50 ms stagger + 160 ms) and hold: 560 ms.</summary>
    public const double LabeledSeconds = 0.56;

    /// <summary>Pulse draws along the connector: 240 ms.</summary>
    public const double PulseSeconds = 0.24;

    /// <summary>Pulse fades out after reaching the target lane: 120 ms.</summary>
    public const double PulseFadeSeconds = 0.12;

    /// <summary>Row landing dwell before advancing to next ticket: 360 ms.</summary>
    public const double LandingSeconds = 0.36;

    /// <summary>Stagger between each of the 4 classifier strip elements: 50 ms.</summary>
    public const double StaggerSeconds = 0.05;

    /// <summary>Individual label chip fade-in duration: 160 ms.</summary>
    public const double LabelFadeSeconds = 0.16;

    /// <summary>Ticket card crossfade out (first half): 100 ms.</summary>
    public const double SwapOutSeconds = 0.10;

    /// <summary>Ticket card crossfade in (second half): 160 ms.</summary>
    public const double SwapInSeconds = 0.16;

    /// <summary>Upward rise of the ticket card on enter in Full motion: 4 px.</summary>
    public const float RisePx = 4f;

    /// <summary>Upward rise of classifier chips on enter in Full motion: 2 px.</summary>
    public const float ChipRisePx = 2f;

    /// <summary>Row enter spring duration (bounce-free): 240 ms.</summary>
    public const double RowSpringSeconds = 0.24;

    /// <summary>Landing row highlight hold: 240 ms.</summary>
    public const double HighlightHoldSeconds = 0.24;

    /// <summary>Landing row highlight fade: 900 ms.</summary>
    public const double HighlightFadeSeconds = 0.90;

    /// <summary>Classifying text shimmer period: 1.6 s.</summary>
    public const double ShimmerPeriodSeconds = 1.60;

    /// <summary>Rolling lane counter transition: 180 ms.</summary>
    public const double CounterRollSeconds = 0.18;

    /// <summary>Resolves the responsive layout mode for a given content width.</summary>
    public static TicketRouterLayoutMode LayoutModeFor(double contentWidth) =>
        contentWidth < CompactWidth ? TicketRouterLayoutMode.Compact
        : contentWidth < NarrowWidth ? TicketRouterLayoutMode.Narrow
        : TicketRouterLayoutMode.Wide;

    /// <summary>Computes the horizontal center of column <paramref name="column"/> matching <c>TicketRouterLanePanel.ColumnCenter</c>.</summary>
    public static double ColumnCenter(double width, int columns, double gap, int column)
    {
        int c = Math.Max(1, columns);
        double cell = (width - gap * (c - 1)) / c;
        return column * (cell + gap) + cell * 0.5;
    }

    /// <summary>Extracts 1–2 uppercase initials from a person's display name for lane row avatars.</summary>
    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }
        ReadOnlySpan<char> span = name.AsSpan().Trim();
        char first = char.ToUpperInvariant(span[0]);
        int space = span.IndexOf(' ');
        if (space > 0 && space + 1 < span.Length)
        {
            ReadOnlySpan<char> rest = span[(space + 1)..].TrimStart();
            if (rest.Length > 0 && char.IsLetterOrDigit(rest[0]))
            {
                return string.Create(2, (first, char.ToUpperInvariant(rest[0])), static (dst, pair) =>
                {
                    dst[0] = pair.Item1;
                    dst[1] = pair.Item2;
                });
            }
        }
        return first.ToString();
    }

    /// <summary>Standard cubic easing curve matching <c>ArcEasings.Standard</c> (0.2, 0, 0, 1).</summary>
    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return CubicBezierY(t, 0.2, 0.0, 0.0, 1.0);
    }

    /// <summary>Enter ease-out curve matching <c>ArcEasings.Enter</c> (0.215, 0.61, 0.355, 1).</summary>
    public static double EaseEnter(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return CubicBezierY(t, 0.215, 0.61, 0.355, 1.0);
    }

    /// <summary>Critically damped bounce-free settle curve for row enter springs.</summary>
    public static double CriticallyDamped(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        const double k = 6.5;
        double raw = 1.0 - (1.0 + k * t) * Math.Exp(-k * t);
        double end = 1.0 - (1.0 + k) * Math.Exp(-k);
        return Math.Clamp(raw / end, 0.0, 1.0);
    }

    public static Color LerpColor(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
    }

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    private static double CubicBezierY(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - u;
            double bx = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - (bx - x) / dx, 0.0, 1.0);
        }
        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * y1 + 3.0 * invU * u * u * y2 + u * u * u;
    }
}
