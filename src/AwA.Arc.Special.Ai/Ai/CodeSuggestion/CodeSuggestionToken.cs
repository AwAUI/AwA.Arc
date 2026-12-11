using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, breakpoints, typography, timing, springs, easing, and DisplayList caching for <see cref="CodeSuggestion"/>
/// (1:1 port of official <c>TKCode.Arc.CodeSuggestionToken</c> + <c>CodeSuggestion.View.cs</c> + <c>CodeSuggestion.Sample.cs</c>).
/// </summary>
internal static class CodeSuggestionToken
{
    // Card & responsive breakpoints (exact TKCode.Arc CodeSuggestionToken.cs)
    public const float CardCornerRadius = 16f;
    public const float CardMaxWidth = 720f;
    public const float CompactWidth = 520f;
    public const float NarrowWidth = 440f;

    // Header
    public const float MarkBoxSize = 28f;
    public const float MarkBoxCornerRadius = 8f;
    public const float MarkSize = 16f;
    public const float TitleFontSize = 14f;
    public const float TitleLineHeight = 20f;
    public const float ModelFontSize = 12f;
    public const float ModelLineHeight = 16f;

    // Editor panel & file tab
    public const float PanelCornerRadius = 12f;
    public const float FocusCornerRadius = 10f;
    public const float TabHeight = 36f;
    public const float FileMarkSize = 16f;
    public const float FileMarkCornerRadius = 4f;
    public const float FileMarkFontSize = 7.5f;
    public const float FileFontSize = 12f;
    public const float CountFontSize = 12f;

    // Drawn code rows & gutter
    public const float RowHeight = 20f;
    public const float CodeFontSize = 13f;
    public const float CodeFontSizeNarrow = 12f;
    public const float GutterWidth = 40f;
    public const float GutterWidthNarrow = 30f;
    public const float SignWidth = 16f;
    public const float CodeInset = 4f;
    public const float CodeEndPadding = 24f;
    public const float CodePaddingY = 8f;

    // Review bar under each hunk
    public const float BarHeight = 38f;
    public const float BarButtonHeight = 26f;
    public const float BarFontSize = 12f;

    // Footer
    public const float FooterMinHeight = 56f;
    public const float StatusGlyphSize = 14f;
    public const float StatusFontSize = 13f;
    public const float StatusDotSize = 7f;
    public const float StatusGap = 8f;
    public const float ActionHeight = 30f;
    public const float HintFontSize = 11f;

    // Animation timings & springs (exact TKCode.Arc CodeSuggestion.View.cs)
    public const double LineOpenSeconds = 0.120;
    public const double TintSeconds = 0.240;
    public const double StatusSwapSeconds = 0.160;
    public const double CopyHoldSeconds = 1.9;
    public const double ShimmerPeriodSeconds = 1.8;

    /// <summary>Review bars open on a critically damped spring (0.24s, no bounce).</summary>
    public static readonly SpringSpec BarOpenSpring = SpringSpec.FromVisual(0.24, 0.0);

    /// <summary>Accept and Reject fold lines and bars on the settle spring (0.26s, no bounce).</summary>
    public static readonly SpringSpec FoldSpring = SpringSpec.FromVisual(0.26, 0.0);

    /// <summary>Copy → Check morph spring.</summary>
    public static readonly SpringSpec QuickSpring = ArcMotionPresets.Quick;

    // Simulation cadence (exact TKCode.Arc CodeSuggestion.Sample.cs)
    public const double SampleThinkingSeconds = 0.800;
    public const double SampleHunkIntervalSeconds = 0.240;
    public const double SampleLineIntervalSeconds = 0.038;
    public const double SampleFirstDecisionSeconds = 1.400;
    public const double SampleDecisionIntervalSeconds = 1.000;
    public const double SampleReplaySeconds = 2.600;

    // Font stacks
    internal static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    internal static readonly string[] MonoFonts = ["Geist Mono", "JetBrains Mono", "SF Mono", "Menlo", "Consolas", "ui-monospace", "monospace"];

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    /// <summary>Arc standard easing: <c>cubic-bezier(0.2, 0, 0, 1)</c>.</summary>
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

/// <summary>Lightweight cache of rasterized <see cref="DisplayList"/>s for monochrome SVG glyphs.</summary>
internal sealed class CodeSuggestionIconCache
{
    private readonly record struct Key(SvgDocument Doc, int SizeTenths, uint Rgba);
    private readonly Dictionary<Key, DisplayList> _cache = new(16);

    public DisplayList Get(SvgDocument doc, float size, Color color)
    {
        var key = new Key(doc, (int)MathF.Round(size * 10f), CodeSuggestionToken.PackRgba(color));
        if (!_cache.TryGetValue(key, out var list))
        {
            if (_cache.Count > 64)
            {
                _cache.Clear();
            }
            list = doc.ToDisplayList(
                new Rect(0f, 0f, size, size),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _cache[key] = list;
        }
        return list;
    }
}
