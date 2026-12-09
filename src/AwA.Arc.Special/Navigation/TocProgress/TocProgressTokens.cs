using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Geometry, typography, and motion tokens for <see cref="TocProgress"/>,
/// mirroring <c>TKCode.Arc.Special/Navigation/TocProgress/TocProgressToken.cs</c> and <c>TocProgressTheme.axaml</c> 1:1.
/// </summary>
internal static class TocProgressTokens
{
    /// <summary>Space between the header row and the list (10px).</summary>
    public const float HeaderGap = 10f;

    /// <summary>Width of the line's track (the unread part, 1.5px).</summary>
    public const float RailThickness = 1.5f;

    /// <summary>Width of the line's read part (2px).</summary>
    public const float FillThickness = 2.0f;

    /// <summary>Room from the list's left edge to the text of a top-level row; the line runs inside it (22px).</summary>
    public const float RailGutter = 22f;

    /// <summary>Extra indent per level below the first; the line's lane moves by the same step (12px).</summary>
    public const float LevelIndent = 12f;

    /// <summary>Distance from the list's left edge to the centre of the top-level lane (5px).</summary>
    public const float LaneStart = 5f;

    /// <summary>Height of the cubic S-bend where the line moves between the lanes of two levels (14px).</summary>
    public const float BendHeight = 14f;

    /// <summary>Line segments per S-bend (16).</summary>
    public const int BendSteps = 16;

    /// <summary>Diameter of the marker at the tip of the read part (7px).</summary>
    public const float DotSize = 7f;

    /// <summary>Clear gap the marker cuts into the line around itself (2px).</summary>
    public const float DotGap = 2f;

    /// <summary>Vertical padding around a row's text (4px top/bottom).</summary>
    public const float RowPaddingTop = 4f;
    public const float RowPaddingRight = 8f;
    public const float RowPaddingBottom = 4f;

    /// <summary>Text size of a row and header title (13px).</summary>
    public const float RowFontSize = 13f;

    /// <summary>Line height of a row's text (18px).</summary>
    public const float RowLineHeight = 18f;

    /// <summary>Letter spacing of a row's text (-0.13px).</summary>
    public const float RowLetterSpacing = -0.13f;

    /// <summary>Fallback row height before layout measurement (18 + 4 + 4 = 26px).</summary>
    public const float DefaultRowHeight = RowLineHeight + RowPaddingTop + RowPaddingBottom;

    /// <summary>Space between the check and the word in the finished state of the time left (4px).</summary>
    public const float TimeGap = 4f;

    /// <summary>Size of the check in the finished state of the time left (14px).</summary>
    public const float CheckSize = 14f;

    /// <summary>Height of the compact button (40px).</summary>
    public const float CompactHeight = 40f;

    /// <summary>Inner padding of the compact button (10px left, 14px right).</summary>
    public const float CompactPaddingLeft = 10f;
    public const float CompactPaddingRight = 14f;

    /// <summary>Diameter of the progress ring in the compact button (20px).</summary>
    public const float CompactRingSize = 20f;

    /// <summary>Stroke of the progress ring in the compact button (2.5px).</summary>
    public const float CompactRingThickness = 2.5f;

    /// <summary>Maximum width of the compact active section label (220px).</summary>
    public const float CompactTextMaxWidth = 220f;

    /// <summary>Width of the popup that holds the list in compact mode (300px).</summary>
    public const float PopupWidth = 300f;

    /// <summary>Inner padding of the popup (16px horizontal, 14px vertical).</summary>
    public const float PopupPaddingX = 16f;
    public const float PopupPaddingY = 14f;

    /// <summary>Gap between compact trigger button and popup surface (8px).</summary>
    public const float PopupAnchorGap = 8f;

    /// <summary>Viewport width below which <see cref="TocProgressDisplayMode.Auto"/> switches to Compact (640px).</summary>
    public const float CompactViewportBreakpoint = 640f;

    /// <summary>
    /// Critically damped spring (ω ≈ 17 rad/s: halfway in ~100ms, settled in ~0.4s) for the reading position.
    /// Exact values from <c>TKCode.Arc.TocProgress.ReadingSpring</c>.
    /// </summary>
    public static readonly SpringSpec ReadingSpring = SpringSpec.FromPhysical(296.0, 34.4);

    /// <summary>Smooth spring used when gliding the article scroll viewer to a chosen heading.</summary>
    public static readonly SpringSpec ScrollGlideSpring = ArcMotionPresets.Smooth;

    /// <summary>Duration of the P3 directional roll swap for the time-left readout (240ms).</summary>
    public const double RollDurationSec = 0.24;

    /// <summary>Vertical travel distance of the P3 directional roll swap (8px).</summary>
    public const float RollTravelPx = 8f;

    /// <summary>Label swap enter/exit durations matching <c>ArcContentSwap Mode="Label"</c>.</summary>
    public const double LabelSwapExitSec = 0.10;
    public const double LabelSwapEnterSec = 0.16;
    public const float LabelSwapEnterOffsetPx = 2f;

    /// <summary>Popup enter/exit durations matching Arc overlay transitions.</summary>
    public const double PopupEnterSec = 0.22;
    public const double PopupExitSec = 0.14;

    /// <summary>Track color of the unread rail: a neutral between the border and muted text.</summary>
    public static Color TrackColor(ArcDesignTokens tokens)
        => tokens.IsDark ? tokens.BorderStrong : tokens.ControlTrackHover;

    /// <summary>Quiet fill behind a row with keyboard focus (foreground at 11/255 ≈ 4.3%).</summary>
    public static Color FocusFill(ArcDesignTokens tokens)
        => ArcSpecialParts.WithAlpha(tokens.Foreground, 11f / 255f);

    /// <summary>Arc standard cubic-bezier(0.22, 1, 0.36, 1) ease-out curve.</summary>
    public static double EaseStandard(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        // Exact Newton-Raphson solve for cubic-bezier(0.22, 1, 0.36, 1)
        const double x1 = 0.22, y1 = 1.0, x2 = 0.36, y2 = 1.0;
        double u = t;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - u;
            double x = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - (x - t) / dx, 0.0, 1.0);
        }
        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * y1 + 3.0 * invU * u * u * y2 + u * u * u;
    }
}
