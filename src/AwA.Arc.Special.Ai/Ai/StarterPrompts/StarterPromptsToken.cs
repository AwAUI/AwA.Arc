using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Design metrics, timing presets, easing curves, spring integrator, and Lucide shuffle glyph
/// for <see cref="StarterPrompts"/> (1:1 parity with <c>TKCode.Arc.StarterPromptsToken</c>).
/// </summary>
internal static class StarterPromptsToken
{
    public static readonly string[] UiFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];

    // Surface & responsive breakpoints (1:1 TKCode.Arc.StarterPromptsToken)
    public const float SurfaceCornerRadius = 28f;
    public const float SurfaceCornerRadiusNarrow = 20f;
    public const float SurfacePadding = 28f;
    public const float SurfacePaddingNarrow = 18f;
    public const float NarrowWidth = 480f;
    public const float CompactShuffleWidth = 440f;
    public const float TwoColumnMinWidth = 560f;

    // Typography
    public const float GreetingFontSize = 24f;
    public const float GreetingLineHeight = 30f;
    public const float GreetingFontSizeNarrow = 20f;
    public const float GreetingLineHeightNarrow = 26f;
    public const float GreetingLetterSpacing = -0.4f;
    public const float DescriptionFontSize = 14f;
    public const float DescriptionLineHeight = 20f;

    // Toolbar & tabs
    public const float TabTrackPadding = 3f;
    public const float TabIconSize = 14f;
    public const float TabIconGap = 6f;

    // Grid & card geometry
    public const float GridGap = 10f;
    public const float CardCornerRadius = 16f;
    public const float CardPaddingX = 14f;
    public const float CardPaddingY = 13f;
    public const float CardFocusRingRadius = 19f;
    public const float CardHeight = 106f;

    public const float MarkSize = 26f;
    public const float MarkCornerRadius = 8f;
    public const float MarkGlyphSize = 14f;

    public const float AppFontSize = 12f;
    public const float AppLineHeight = 16f;
    public const float TitleMarginTop = 10f;
    public const float TitleFontSize = 14f;
    public const float TitleLineHeight = 20f;
    public const float CardDescriptionFontSize = 13f;
    public const float CardDescriptionLineHeight = 18f;

    public const float SkeletonTitleHeight = 12f;
    public const float SkeletonLineHeight = 10f;
    public const float SkeletonCornerRadius = 5f;

    // Composer & footer
    public const float ComposerCornerRadius = 20f;
    public const float FooterHeight = 32f;
    public const float ModelMarkSize = 14f;
    public const float StatusFontSize = 12f;
    public const float StatusGlyphSize = 14f;
    public const float SendSize = 32f;
    public const float SendGlyphSize = 16f;

    // Motion timing (1:1 Arc motion presets)
    public const double StaggerItemSeconds = 0.035;     // 35ms item stagger
    public const double CardOutSeconds = 0.100;         // 100ms old content fade-out
    public const double CardInSeconds = 0.160;          // 160ms new content fade-in + rise
    public const float CardRisePx = 2f;                 // 2px vertical rise on swap
    public const float CardHoverLiftPx = 2f;            // 2px subtle hover lift
    public const double TextFadeSeconds = 0.160;        // 160ms composer text fade-in on pick
    public const double SendMorphSeconds = 0.160;       // 160ms ArrowUp <-> Stop square crossfade
    public const double StatusFadeSeconds = 0.160;      // 160ms status line crossfade
    public const double SkeletonBreathPeriodSec = 1.6;  // 1.6s skeleton opacity breathing cycle
    public const double ShuffleSpinSeconds = 0.36;      // 360ms crisp shuffle spin kick
    public const double SettleOmega = 24.0;             // ~0.26s critically damped bounce-free settle spring
    public const double HoverOmega = 28.0;              // Snappy hover lift & arrow reveal spring

    public static bool IsDarkPalette(ArcDesignTokens tokens)
    {
        float lum = 0.2126f * tokens.Surface.R + 0.7152f * tokens.Surface.G + 0.0722f * tokens.Surface.B;
        return lum < 0.45f;
    }

    /// <summary>Standard ease-out curve (Arc standard tween).</summary>
    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Decelerating enter curve (Arc enter tween).</summary>
    public static double EaseEnter(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv * inv;
    }

    /// <summary>Exact analytical critically damped spring integrator (bounce-free, frame-rate independent).</summary>
    public static bool StepCriticallyDamped(
        ref double value,
        ref double velocity,
        double target,
        double dt,
        double omega,
        double posEpsilon,
        double velEpsilon)
    {
        if (dt <= 0.0) return false;
        dt = Math.Min(dt, 0.05);
        double x = value - target;
        double e = Math.Exp(-omega * dt);
        double c1 = x;
        double c2 = velocity + omega * x;
        value = target + (c1 + c2 * dt) * e;
        velocity = (c2 - omega * (c1 + c2 * dt)) * e;

        if (Math.Abs(value - target) <= posEpsilon && Math.Abs(velocity) <= velEpsilon)
        {
            value = target;
            velocity = 0.0;
        }
        return true;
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
}

/// <summary>Lucide shuffle glyph (1:1 from official <c>StarterPromptsIcons.Shuffle</c>).</summary>
internal static class StarterPromptsIcons
{
    private const string ShuffleData =
        "M18 14l4 4-4 4 M18 2l4 4-4 4 M2 18h1.973a4 4 0 0 0 3.3-1.7l5.454-7.6a4 4 0 0 1 3.3-1.7H22 " +
        "M2 6h1.972a4 4 0 0 1 3.256 1.677 M22 18h-6.041a4 4 0 0 1-3.3-1.8l-.359-.45";

    private static SvgDocument? s_shuffle;

    public static SvgDocument Shuffle => s_shuffle ??= SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"" + ShuffleData + "\"/></svg>");
}

/// <summary>Zero-allocation steady-state DisplayList cache for Lucide/custom <see cref="SvgDocument"/> marks and icons.</summary>
internal sealed class StarterPromptsIconCache
{
    private const int MaxEntries = 192;

    private readonly record struct Key(SvgDocument Doc, uint ColorKey, int SizeTenths);

    private readonly Dictionary<Key, DisplayList> _cache = new(32);

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = StarterPromptsToken.PackRgba(color);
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
