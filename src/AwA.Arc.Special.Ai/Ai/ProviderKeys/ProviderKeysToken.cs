using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, OKLab/OKLCH palette helpers, easings, custom SVG icons, and zero-allocation DisplayList icon cache for
/// <see cref="ProviderKeys"/> (1:1 port of official <c>TKCode.Arc.ProviderKeysToken</c>).
/// </summary>
internal static class ProviderKeysTokens
{
    // Card & header geometry (exact TKCode.Arc ProviderKeysToken values)
    public const float CardCornerRadius = 20f;
    public const float NarrowBreakpoint = 560f;
    public const float HeaderPadX = 20f;
    public const float HeaderPadTop = 18f;
    public const float HeaderPadBottom = 12f;
    public const float TitleFontSize = 16f;
    public const float TitleLineHeight = 24f;
    public const float DescriptionFontSize = 13f;
    public const float DescriptionLineHeight = 20f;

    // Row geometry
    public const float RowPadX = 20f;
    public const float RowPadY = 14f;
    public const float RowPadXNarrow = 16f;
    public const float RowPadYNarrow = 12f;

    // Provider mark
    public const float MarkSize = 32f;
    public const float MarkCornerRadius = 9f;
    public const float MarkGlyphSize = 17f;
    public const float MarkFontSize = 12.5f;
    public const float MarkGap = 12f;

    // Typography
    public const float NameFontSize = 14f;
    public const float NameLineHeight = 20f;
    public const float KeyFontSize = 12.5f;
    public const float MetaFontSize = 12f;
    public const float StatusFontSize = 13f;
    public const float TextLineHeight = 20f;

    // Status column
    public const float StatusGlyphSize = 14f;
    public const float StatusGap = 6f;
    public const float StatusColumnWidth = 138f;
    public const float StatusHeight = 40f;

    // Actions column
    public const float IconButtonSize = 32f;
    public const float IconGlyphSize = 16f;
    public const float ActionGap = 2f;
    public const float ActionsColumnWidth = 4f * IconButtonSize + 3f * ActionGap;

    // Rings
    public const float RevealRingSize = 28f;
    public const float RevealRingThickness = 1.25f;
    public const float UndoRingSize = 14f;
    public const float UndoRingThickness = 1.5f;

    // Inline form
    public const float FormHeightWide = 86f;
    public const float FormHeightNarrow = 124f;
    public const float HelperHeight = 22f;
    public const float HelperFontSize = 12f;
    public const float HelperGlyphSize = 14f;
    public const float HelperGap = 6f;

    // Footer
    public const float FooterPadX = 20f;
    public const float FooterPadTop = 12f;
    public const float FooterPadBottom = 14f;
    public const float FooterFontSize = 12f;
    public const float FooterGlyphSize = 13f;

    // Placeholder skeleton bars
    public const float PlaceholderBarHeight = 10f;
    public const float PlaceholderCornerRadius = 5f;

    // Animation timings
    public const double SwapDuration = 0.16;
    public const double CrossfadeDuration = 0.16;
    public const double CheckDrawDuration = 0.24;
    public const double SpinnerPeriodFull = 0.8;
    public const double SpinnerPeriodReduced = 1.6;
    public const double CopyFeedbackDuration = 1.5;
    public const double ConnectedHoldSeconds = 0.65;

    // Font stacks
    internal static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    internal static readonly string[] MonoFonts = ["Geist Mono", "JetBrains Mono", "SF Mono", "ui-monospace", "monospace"];

    /// <summary>Lucide <c>circle-dashed</c>: the status of a row without a key.</summary>
    internal static readonly SvgDocument CircleDashed = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M10.1 2.182a10 10 0 0 1 3.8 0\"/>" +
        "<path d=\"M13.9 21.818a10 10 0 0 1-3.8 0\"/>" +
        "<path d=\"M17.609 3.721a10 10 0 0 1 2.69 2.7\"/>" +
        "<path d=\"M2.182 13.9a10 10 0 0 1 0-3.8\"/>" +
        "<path d=\"M20.279 17.609a10 10 0 0 1-2.7 2.69\"/>" +
        "<path d=\"M21.818 10.1a10 10 0 0 1 0 3.8\"/>" +
        "<path d=\"M3.721 6.391a10 10 0 0 1 2.7-2.69\"/>" +
        "<path d=\"M6.391 20.279a10 10 0 0 1-2.69-2.7\"/>" +
        "</svg>");

    public static Color ResolveMarkBackground(ArcDesignTokens tokens, Color? markColor)
    {
        if (markColor is { } tint)
        {
            return Oklch.MixOklab(tokens.Surface, tint, tokens.IsDark ? 0.22 : 0.14);
        }
        return tokens.SurfaceMuted;
    }

    public static Color ResolveMarkForeground(ArcDesignTokens tokens, Color? markColor)
    {
        if (markColor is { } tint)
        {
            return tokens.IsDark
                ? Oklch.MixOklab(tint, Color.White, 0.18)
                : tint;
        }
        return tokens.Foreground;
    }

    public static (Color Icon, Color Text) ResolveStatusColors(ArcDesignTokens tokens, string kind) => kind switch
    {
        "connected" => (tokens.Success, tokens.Foreground),
        "valid" => (tokens.Success, tokens.TextMuted),
        "invalid" => (tokens.Danger, tokens.Danger),
        "testing" => (tokens.TextSecondary, tokens.TextSecondary),
        _ => (tokens.TextMuted, tokens.TextMuted),
    };

    public static Color ResolveShimmerColor(ArcDesignTokens tokens, float phase)
    {
        float wave = 0.5f + 0.5f * MathF.Sin(phase * MathF.Tau);
        return Oklch.MixOklab(tokens.SurfaceMuted, tokens.Border, (tokens.IsDark ? 0.28 : 0.36) * wave);
    }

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
}

/// <summary>
/// Zero-allocation steady-state DisplayList cache for Lucide/custom <see cref="SvgDocument"/> glyphs.
/// </summary>
internal sealed class ProviderKeysIconCache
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
        uint colorKey = ProviderKeysTokens.PackRgba(color);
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
