using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, OKLab/OKLCH palette tokens, easings, and zero-allocation SVG icon DisplayList cache for
/// <see cref="ProviderStatus"/> (1:1 port of official <c>TKCode.Arc.ProviderStatusToken</c>).
/// </summary>
internal static class ProviderStatusTokens
{
    // Card & header geometry
    public const float CardCornerRadius = 20f;
    public const float NarrowWidth = 560f;
    public const float HeaderPadLeft = 20f;
    public const float HeaderPadTop = 16f;
    public const float HeaderPadRight = 14f;
    public const float HeaderPadBottom = 14f;
    public const float TitleFontSize = 15f;
    public const float TitleLineHeight = 22f;
    public const float MetaFontSize = 13f;
    public const float MetaLineHeight = 18f;

    // Overall status beacon
    public const float BeaconSize = 8f;
    public const float BeaconGap = 8f;
    public const float BeaconPulseScale = 2.4f;
    public const double BeaconPulsePeriod = 1.6;
    public const double BeaconPulseShare = 0.75;

    // Countdown ring, spinner & refresh button
    public const float RingSize = 14f;
    public const float RingThickness = 2f;
    public const float RefreshSize = 32f;

    // Rows & columns (exact TKCode.Arc ProviderStatusToken values)
    public const float RowPadLeft = 20f;
    public const float RowPadRight = 14f;
    public const float RowHeight = 60f;
    public const float NarrowRowPadLeft = 16f;
    public const float NarrowRowPadTop = 12f;
    public const float NarrowRowPadRight = 12f;
    public const float NarrowRowPadBottom = 12f;

    public const float MarkSize = 16f;
    public const float MarkGap = 10f;
    public const float MonogramCornerRadius = 4f;
    public const float NameFontSize = 14f;
    public const float NameLineHeight = 20f;
    public const float DetailFontSize = 12f;
    public const float DetailLineHeight = 16f;

    public const float StatusColumnWidth = 112f;
    public const float LatencyColumnWidth = 68f;
    public const float UptimeColumnWidth = 60f;
    public const float ChevronColumnWidth = 16f;
    public const float ColumnGap = 12f;
    public const float NameShare = 0.42f;
    public const float NameMinWidth = 110f;
    public const float NameMaxWidth = 240f;
    public const float NarrowLineGap = 10f;

    public const float ColumnHeaderHeight = 30f;
    public const float ColumnHeaderFontSize = 12f;
    public const float HealthIconSize = 15f;
    public const float HealthGap = 6f;

    // Uptime bar ticks
    public const float TickHeight = 24f;
    public const float NarrowTickHeight = 22f;
    public const float TickGap = 2f;
    public const float TickGapDense = 1f;
    public const float TickCornerRadius = 2f;
    public const float TickLift = 2f;

    // Incident panel & timeline rail
    public const float PanelPadLeft = 46f;
    public const float PanelPadRight = 20f;
    public const float PanelPadBottom = 16f;
    public const float RailWidth = 18f;
    public const float DotSize = 8f;
    public const float DotTop = 6f;
    public const float UpdateGap = 14f;
    public const float UpdateFontSize = 13f;
    public const float UpdateLineHeight = 19f;

    // Day tooltip
    public const float TipPadX = 12f;
    public const float TipPadY = 9f;
    public const float TipGap = 2f;
    public const float TipOffset = 8f;
    public const float TipMaxWidth = 248f;
    public const float TipCornerRadius = 12f;

    // Hover fill
    public const float HoverOpacity = 0.6f;

    // Font stacks
    internal static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    internal static readonly string[] MonoFonts = ["Geist Mono", "JetBrains Mono", "SF Mono", "ui-monospace", "monospace"];

    public static Color ResolveHealthColor(ArcDesignTokens tokens, ProviderStatusHealth? health) => health switch
    {
        ProviderStatusHealth.Operational => tokens.Success,
        ProviderStatusHealth.Degraded => tokens.Warning,
        ProviderStatusHealth.Outage => tokens.Danger,
        _ => tokens.Border,
    };

    public static Color ResolveStageColor(ArcDesignTokens tokens, ProviderStatusStage stage) => stage switch
    {
        ProviderStatusStage.Identified => tokens.Warning,
        ProviderStatusStage.Monitoring => tokens.Accent,
        ProviderStatusStage.Resolved => tokens.Success,
        _ => tokens.Danger,
    };

    public static Color ResolveOverallBeaconColor(
        ArcDesignTokens tokens,
        int operational,
        int degraded,
        int outage,
        bool hasError,
        bool isLoading,
        bool isEmpty)
    {
        if (hasError || outage > 0)
        {
            return tokens.Danger;
        }
        if (degraded > 0)
        {
            return tokens.Warning;
        }
        if (isLoading || isEmpty || operational == 0)
        {
            return tokens.TextMuted;
        }
        return tokens.Success;
    }

    public static Color ResolveHoverFill(ArcDesignTokens tokens, float opacityFactor)
    {
        if (opacityFactor <= 0.002f)
        {
            return Color.Transparent;
        }
        return ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * HoverOpacity * opacityFactor);
    }

    public static Color ResolveMonogramBackground(ArcDesignTokens tokens, Color? markColor)
    {
        if (markColor is { } tint)
        {
            return Oklch.MixOklab(tokens.Surface, tint, tokens.IsDark ? 0.24 : 0.16);
        }
        return tokens.SurfaceMuted;
    }

    public static Color ResolveMonogramForeground(ArcDesignTokens tokens, Color? markColor)
    {
        if (markColor is { } tint)
        {
            return tint;
        }
        return tokens.TextSecondary;
    }

    public static Color ResolveTooltipBackground(ArcDesignTokens tokens)
        => tokens.IsDark
            ? Oklch.MixOklab(tokens.Foreground, tokens.Surface, 0.04)
            : tokens.Foreground;

    public static Color ResolveTooltipBorder(ArcDesignTokens tokens)
        => tokens.IsDark
            ? ArcSpecialAiParts.WithAlpha(tokens.Background, 0.18f)
            : ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.12f);

    public static Color ResolveRegionPillBackground(ArcDesignTokens tokens)
        => Oklch.MixOklab(tokens.SurfaceMuted, tokens.Border, tokens.IsDark ? 0.22 : 0.14);

    public static Color ResolveRegionPillBorder(ArcDesignTokens tokens)
        => tokens.BorderSubtle;

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    /// <summary>Arc standard easing (<c>cubic-bezier(0.2, 0, 0, 1)</c>).</summary>
    public static double StandardEase(double x) => EvalCubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    /// <summary>CSS <c>ease-out</c> (<c>cubic-bezier(0, 0, 0.58, 1)</c>).</summary>
    public static double CssEaseOut(double x) => EvalCubicBezier(x, 0.0, 0.0, 0.58, 1.0);

    private static double EvalCubicBezier(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * x1 + 3.0 * inv * t * t * x2 + t * t * t;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * t * (x2 - x1) + 3.0 * t * t * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }

        double u = 1.0 - t;
        return 3.0 * u * u * t * y1 + 3.0 * u * t * t * y2 + t * t * t;
    }

    /// <summary>Icon for a provider or day health (null = No data).</summary>
    public static SvgDocument IconOf(ProviderStatusHealth? health) => health switch
    {
        ProviderStatusHealth.Operational => ArcIcons.CircleCheck,
        ProviderStatusHealth.Degraded => ArcIcons.TriangleAlert,
        ProviderStatusHealth.Outage => ArcIcons.CircleX,
        _ => ArcIcons.CircleMinus,
    };
}

/// <summary>
/// Zero-allocation steady-state DisplayList cache for Lucide/custom <see cref="SvgDocument"/> marks and status glyphs.
/// </summary>
internal sealed class ProviderStatusIconCache
{
    private const int MaxEntries = 256;

    private readonly record struct Key(SvgDocument Doc, uint ColorKey, int SizeTenths);

    private readonly Dictionary<Key, DisplayList> _cache = new(32);

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = ProviderStatusTokens.PackRgba(color);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new Key(doc, colorKey, sizeTenths);
        if (!_cache.TryGetValue(key, out var list))
        {
            if (_cache.Count >= MaxEntries)
            {
                _cache.Clear();
            }
            list = doc.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _cache[key] = list;
        }
        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public void Clear() => _cache.Clear();
}
