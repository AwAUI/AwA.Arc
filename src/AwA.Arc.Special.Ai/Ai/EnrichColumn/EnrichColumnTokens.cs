using System;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, and motion timing tokens of <see cref="EnrichColumn"/>,
/// matching official <c>TKCode.Arc.EnrichColumnToken</c>, <c>EnrichColumnStatusGlyph</c>,
/// <c>EnrichColumnRowView</c>, and <c>EnrichColumnRunner</c> 1:1.
/// </summary>
internal static class EnrichColumnTokens
{
    public static readonly string[] UiFonts =
        ["Inter", "-apple-system", "BlinkMacSystemFont", "SF Pro Text", "Segoe UI", "Roboto", "sans-serif"];

    // ---- Card geometry (from TKCode.Arc EnrichColumnToken) ----
    public const float CardCornerRadius = 16f;
    public const float Gutter = 20f;
    public const float NarrowGutter = 16f;
    public const float TopBarHeight = 56f;
    public const float HeaderHeight = 52f;
    public const float RowHeight = 44f;
    public const float NarrowRowHeight = 60f;
    public const float ColumnGap = 16f;
    public const float LogoSize = 16f;
    public const float LogoCornerRadius = 4f;
    public const float StatusSize = 16f;
    public const float CellGap = 8f;
    public const float CellFontSize = 13f;
    public const float CellLineHeight = 18f;
    public const float MetaFontSize = 12f;
    public const float IconButtonSize = 26f;
    public const float IconSize = 14f;
    public const float IconButtonCornerRadius = 8f;
    public const float ActionHeight = 30f;
    public const float FooterHeight = 44f;
    public const float ProgressHairlineHeight = 2f;

    // ---- Responsive breakpoints (from TKCode.Arc EnrichColumn) ----
    public const float CompactWidth = 560f;
    public const float NarrowWidth = 440f;

    // ---- Motion timings (1:1 with TKCode.Arc) ----
    /// <summary>Worker stagger delay between concurrent starts: 140 ms.</summary>
    public static readonly TimeSpan WorkerStagger = TimeSpan.FromMilliseconds(140);

    /// <summary>One turn of the running spinner at full motion: 800 ms (half speed in Reduced).</summary>
    public const double SpinnerTurnSeconds = 0.800;

    /// <summary>Status glyph crossfade duration: 120 ms.</summary>
    public const double StatusSwapFadeSeconds = 0.120;

    /// <summary>Status glyph scale settle spring duration: 220 ms (bounce-free).</summary>
    public const double StatusScaleSpringSeconds = 0.220;

    /// <summary>Done checkmark stroke draw-in duration: 240 ms (standard curve).</summary>
    public const double CheckDrawSeconds = 0.240;

    /// <summary>Cell content swap: old out in 100 ms, new in 160 ms rising 2 px.</summary>
    public const double CellSwapOutSeconds = 0.100;
    public const double CellSwapInSeconds = 0.160;
    public const float CellSwapRisePx = 2f;

    /// <summary>Running activity shimmer sweep period: 1.6 s.</summary>
    public const double ShimmerPeriodSeconds = 1.600;

    /// <summary>Progress hairline fill ease-out duration: 240 ms.</summary>
    public const double ProgressEaseSeconds = 0.240;

    /// <summary>Rolling footer counter digit transition: 180 ms.</summary>
    public const double CounterRollSeconds = 0.180;

    /// <summary>Column editor height spring duration: 250 ms (critically damped, no bounce).</summary>
    public const double EditorSpringSeconds = 0.250;

    /// <summary>Expanded editor content height in px.</summary>
    public const float EditorExpandedHeight = 178f;

    public static EnrichColumnDensity DensityFor(double width) =>
        width < NarrowWidth ? EnrichColumnDensity.Narrow
        : width < CompactWidth ? EnrichColumnDensity.Compact
        : EnrichColumnDensity.Regular;
}
