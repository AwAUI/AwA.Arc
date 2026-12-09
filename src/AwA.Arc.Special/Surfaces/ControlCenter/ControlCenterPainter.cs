using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>How a <see cref="ControlCenterSwapState{T}"/> animates between outgoing and incoming content.</summary>
internal enum ControlCenterSwapKind
{
    /// <summary>Text blur-roll: outgoing rises 8px and blurs/fades out; incoming rises from +8px on ω≈42 spring and unblurs.</summary>
    Roll,

    /// <summary>Icon blur-pop: outgoing shrinks to 0.7 and blurs/fades out; incoming grows from 0.7 on ω≈14 spring and unblurs.</summary>
    Pop,
}

/// <summary>
/// Retargetable zero-allocation swap state for text blur-roll and icon blur-pop transitions,
/// matching <c>ControlCenterSwap.cs</c> from official <c>TKCode.Arc</c>.
/// </summary>
internal sealed class ControlCenterSwapState<T>
{
    private readonly ControlCenterSwapKind _kind;

    public T Current { get; private set; }
    public T? Outgoing { get; private set; }
    public bool HasOutgoing { get; private set; }

    private double _inElapsed = 1.0;
    private double _inDuration = 0.2;
    private double _outElapsed = 1.0;
    private const double OutDuration = 0.2;

    private double _travel;
    private double _travelVel;
    private bool _fullMotion;

    public ControlCenterSwapState(ControlCenterSwapKind kind, T initial)
    {
        _kind = kind;
        Current = initial;
    }

    public bool IsAnimating => HasOutgoing || _inElapsed < _inDuration || Math.Abs(_travel) > 0.002 || Math.Abs(_travelVel) > 0.01;

    public bool Set(T next, bool animate, ArcMotionLevel motion)
    {
        if (EqualityComparer<T>.Default.Equals(Current, next))
        {
            return false;
        }

        if (!animate || motion == ArcMotionLevel.Off)
        {
            Current = next;
            Outgoing = default;
            HasOutgoing = false;
            _inElapsed = _inDuration;
            _outElapsed = OutDuration;
            _travel = 0.0;
            _travelVel = 0.0;
            return true;
        }

        Outgoing = Current;
        HasOutgoing = true;
        Current = next;
        _fullMotion = motion == ArcMotionLevel.Full;
        _inDuration = _kind == ControlCenterSwapKind.Pop ? 0.150 : 0.200;
        _inElapsed = 0.0;
        _outElapsed = 0.0;
        _travel = _fullMotion ? 1.0 : 0.0;
        _travelVel = 0.0;
        return true;
    }

    public void Jump(T next)
    {
        Current = next;
        Outgoing = default;
        HasOutgoing = false;
        _inElapsed = _inDuration;
        _outElapsed = OutDuration;
        _travel = 0.0;
        _travelVel = 0.0;
    }

    public bool Step(double dt)
    {
        bool active = false;

        if (_inElapsed < _inDuration)
        {
            _inElapsed = Math.Min(_inDuration, _inElapsed + dt);
            if (_inElapsed < _inDuration) active = true;
        }

        if (HasOutgoing)
        {
            _outElapsed = Math.Min(OutDuration, _outElapsed + dt);
            if (_outElapsed >= OutDuration)
            {
                HasOutgoing = false;
                Outgoing = default;
            }
            else
            {
                active = true;
            }
        }

        if (_fullMotion && (Math.Abs(_travel) > 0.002 || Math.Abs(_travelVel) > 0.01))
        {
            var spec = _kind == ControlCenterSwapKind.Pop ? ControlCenterMath.PopSpring : ControlCenterMath.RollSpring;
            if (ArcSpecialParts.StepSpring(ref _travel, ref _travelVel, 0.0, dt, spec))
            {
                active = true;
            }
        }
        else
        {
            _travel = 0.0;
            _travelVel = 0.0;
        }

        return active;
    }

    public (double Opacity, double OffsetY, double Scale, double Blur) CurrentFrame()
    {
        if (!HasOutgoing && _inElapsed >= _inDuration && Math.Abs(_travel) <= 0.002)
        {
            return (1.0, 0.0, 1.0, 0.0);
        }

        double inT = ControlCenterMath.EaseEnter(Math.Clamp(_inElapsed / _inDuration, 0.0, 1.0));
        double travel = _fullMotion ? _travel : 0.0;
        bool pop = _kind == ControlCenterSwapKind.Pop;
        double y = pop ? 0.0 : 8.0 * travel;
        double scale = pop && _fullMotion ? 1.0 - 0.3 * travel : 1.0;
        double blur = HasOutgoing ? 2.0 * (1.0 - inT) : 0.0;
        double opacity = HasOutgoing ? inT : 1.0;
        return (opacity, y, scale, blur);
    }

    public (double Opacity, double OffsetY, double Scale, double Blur) OutgoingFrame()
    {
        if (!HasOutgoing)
        {
            return (0.0, 0.0, 1.0, 0.0);
        }

        double t = ControlCenterMath.EaseOut(Math.Clamp(_outElapsed / OutDuration, 0.0, 1.0));
        double fade = Math.Clamp(t / 0.6, 0.0, 1.0);
        bool pop = _kind == ControlCenterSwapKind.Pop;
        double y = pop || !_fullMotion ? 0.0 : -8.0 * t;
        double scale = pop && _fullMotion ? 1.0 - 0.3 * fade : 1.0;
        return (1.0 - fade, y, scale, 2.0 * fade);
    }
}

/// <summary>
/// Precision vector and typography painter for <see cref="ControlCenter"/> surfaces, tiles, meters,
/// circular dial, mode pill bar, switches, buttons, and OKLCH people avatars.
/// </summary>
internal static class ControlCenterPainter
{
    private static readonly string[] s_displayFonts = ["Geist", "Inter", "SF Pro Display", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly record struct TextKey(
        string Text,
        bool Display,
        int FontSizeTenths,
        FontWeight Weight,
        int TrackingHundredths,
        int MaxWidthTenths,
        bool Tabular,
        int MaxLines,
        int Align);

    private static readonly ConditionalWeakTable<TextEngine, ConcurrentDictionary<TextKey, TextLayout>> s_textCache = new();
    private static readonly ConcurrentDictionary<int, Filter> s_blurFilterCache = new();

    private static Filter? GetBlurFilter(double blurPx)
    {
        if (blurPx < 0.15) return null;
        int quantizedTenths = (int)Math.Round(blurPx * 4.0); // 0.25px quantization
        if (quantizedTenths <= 0) return null;
        return s_blurFilterCache.GetOrAdd(quantizedTenths, static q =>
        {
            float px = q * 0.25f;
            // CSS blur radius ~= 2 * sigma; keep crisp subtle blur matching Arc's 2px swap blur
            return new Filter(FilterOperation.Blur(px * 0.65f));
        });
    }

    public static TextLayout GetText(
        TextEngine engine,
        string text,
        bool display,
        float fontSize,
        FontWeight weight,
        float letterSpacingPx,
        float maxWidth,
        bool tabular = true,
        int maxLines = 1,
        TextAlign align = TextAlign.Left)
    {
        var cache = s_textCache.GetOrCreateValue(engine);
        bool bounded = float.IsFinite(maxWidth);
        var key = new TextKey(
            text,
            display,
            (int)MathF.Round(fontSize * 10f),
            weight,
            (int)MathF.Round(letterSpacingPx * 100f),
            bounded ? (int)MathF.Round(maxWidth * 10f) : -1,
            tabular,
            maxLines,
            (int)align);

        if (cache.TryGetValue(key, out var existing))
        {
            return existing;
        }

        if (cache.Count > 512)
        {
            cache.Clear();
        }

        var style = new ParagraphStyle
        {
            TextAlign = align,
            MaxLines = maxLines,
            Ellipsis = bounded ? "…" : null,
            TextStyle = new TextStyle
            {
                FontFamilies = display ? s_displayFonts : s_bodyFonts,
                FontSize = MathF.Max(1f, fontSize),
                FontWeight = weight,
                LetterSpacing = letterSpacingPx,
                Color = Color.Black,
                Features = tabular ? s_tabularFeatures : null,
            },
        };

        var layout = engine.CreateLayout(text, style, bounded ? maxWidth : float.PositiveInfinity);
        cache[key] = layout;
        return layout;
    }

    public static void DrawShadowFloating(DrawingContext dc, in RoundRect shape, bool isDark)
    {
        if (isDark)
        {
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 22f, 55f, 0f, Color.FromRgba(0, 0, 0, (byte)(0.34f * 255f))));
        }
        else
        {
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 20f, 48f, 0f, Color.FromRgba(0, 0, 0, (byte)(0.11f * 255f))));
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 3f, 10f, 0f, Color.FromRgba(0, 0, 0, (byte)(0.04f * 255f))));
        }
    }

    public static void DrawShadowRaised(DrawingContext dc, in RoundRect shape, bool isDark)
    {
        if (isDark)
        {
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 8f, 22f, 0f, Color.FromRgba(0, 0, 0, (byte)(0.22f * 255f))));
        }
        else
        {
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 6f, 18f, 0f, Color.FromRgba(0, 0, 0, (byte)(0.07f * 255f))));
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 1f, 3f, 0f, Color.FromRgba(0, 0, 0, (byte)(0.04f * 255f))));
        }
    }

    public static void DrawShadowResting(DrawingContext dc, in RoundRect shape, bool isDark, float alphaScale = 1f)
    {
        if (alphaScale <= 0.01f) return;
        float a = (isDark ? 0.18f : 0.06f) * Math.Clamp(alphaScale, 0f, 1f);
        dc.DrawBoxShadow(shape, new BoxShadow(0f, 1f, 2f, 0f, Color.FromRgba(0, 0, 0, (byte)MathF.Round(a * 255f))));
    }

    public static void DrawControlThumbShadow(DrawingContext dc, in RoundRect shape, bool isDark)
    {
        if (isDark)
        {
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 1f, 2f, 0f, Color.FromRgba(0, 0, 0, (byte)(0.35f * 255f))));
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, (byte)(0.20f * 255f))));
        }
        else
        {
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 1f, 2f, 0f, Color.FromRgba(0, 0, 0, (byte)(0.14f * 255f))));
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, (byte)(0.06f * 255f))));
        }
    }

    public static void PaintPanelSurface(DrawingContext dc, Rect rect, ArcDesignTokens tokens, bool isFlush)
    {
        if (isFlush || rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }

        var outer = new RoundRect(new Rect(0f, 0f, rect.Width, rect.Height), (float)ControlCenterMath.PanelCornerRadius);
        DrawShadowFloating(dc, outer, tokens.IsDark);
        dc.FillRoundRect(outer, tokens.SurfaceRaised);

        var borderRect = new RoundRect(new Rect(0.5f, 0.5f, MathF.Max(0f, rect.Width - 1f), MathF.Max(0f, rect.Height - 1f)),
            (float)ControlCenterMath.PanelCornerRadius - 0.5f);
        dc.StrokeRoundRect(borderRect, tokens.Border, new Stroke(1f));
    }

    public static void PaintTile(
        DrawingContext dc,
        Rect rect,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool wide,
        bool compact,
        double onAmount,
        bool focusVisible,
        ControlCenterSwapState<SvgDocument> iconSwap,
        string title,
        ControlCenterSwapState<string> statusSwap)
    {
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        float r = (float)ControlCenterMath.TileCornerRadius;
        var shape = new RoundRect(new Rect(0f, 0f, rect.Width, rect.Height), r);
        dc.FillRoundRect(shape, tokens.SurfaceMuted);

        float tint = (float)(Math.Clamp(onAmount, 0.0, 1.0) * ControlCenterMath.TileOnTint);
        if (tint > 0.001f)
        {
            dc.FillRoundRect(shape, ArcSpecialParts.WithAlpha(tokens.Accent, tint));
        }

        // Badge geometry
        float padLeft = compact ? 10f : 14f;
        float padTop = compact ? 10f : 12f;
        float padBottom = compact ? 10f : 12f;
        float padRight = wide ? 56f : (compact ? 10f : 14f);

        const float badgeSize = 36f;
        float badgeX = padLeft;
        float badgeY = wide ? (rect.Height - badgeSize) * 0.5f : padTop;
        PaintBadge(dc, new Rect(badgeX, badgeY, badgeSize, badgeSize), tokens, onAmount, iconSwap);

        // Title + Status text geometry
        float textX = wide ? padLeft + badgeSize + 12f : padLeft;
        float textMaxW = MathF.Max(20f, rect.Width - textX - padRight);

        var titleLayout = GetText(engine, title, display: false, (float)tokens.TypeSM, FontWeight.Medium, 0f, textMaxW, tabular: true);
        float statusH = 16f;
        float stackH = titleLayout.Height + 1f + statusH;

        float textTop = wide
            ? (rect.Height - stackH) * 0.5f
            : rect.Height - padBottom - stackH;

        titleLayout.Paint(dc, new Point(textX, textTop), new Paint(tokens.Foreground));

        float statusY = textTop + titleLayout.Height + 1f;
        PaintSwapText(dc, engine, statusSwap, new Rect(textX, statusY, textMaxW, statusH), (float)tokens.TypeXS, tokens.TextSecondary, TextAlign.Left);

        // Keyboard focus ring: 2px stroke, 2px gap outside tile -> -4px outset, radius 26
        if (focusVisible)
        {
            var ring = new RoundRect(new Rect(-3f, -3f, rect.Width + 6f, rect.Height + 6f), (float)ControlCenterMath.TileFocusRingRadius - 1f);
            dc.StrokeRoundRect(ring, tokens.FocusRing, new Stroke(2f));
        }
    }

    public static void PaintBadge(
        DrawingContext dc,
        Rect badgeRect,
        ArcDesignTokens tokens,
        double onAmount,
        ControlCenterSwapState<SvgDocument> iconSwap)
    {
        float t = (float)Math.Clamp(onAmount, 0.0, 1.0);
        var circle = new RoundRect(badgeRect, badgeRect.Width * 0.5f);

        if (1f - t > 0.01f)
        {
            DrawShadowResting(dc, circle, tokens.IsDark, 1f - t);
        }

        Color bg = ArcColor.LerpOklab(tokens.SurfaceRaised, tokens.Accent, t);
        dc.FillRoundRect(circle, bg);

        Color iconInk = ArcColor.LerpOklab(tokens.TextSecondary, tokens.AccentForeground, t);
        PaintSwapIcon(dc, iconSwap, badgeRect, 20f, iconInk);
    }

    public static void PaintSwapIcon(
        DrawingContext dc,
        ControlCenterSwapState<SvgDocument> swap,
        Rect hostRect,
        float iconSize,
        Color color)
    {
        float cx = hostRect.Left + hostRect.Width * 0.5f;
        float cy = hostRect.Top + hostRect.Height * 0.5f;

        if (swap.HasOutgoing && swap.Outgoing is { } outDoc)
        {
            var (op, dy, scale, blur) = swap.OutgoingFrame();
            DrawTransformedIcon(dc, outDoc, cx, cy + (float)dy, iconSize, (float)scale, (float)op, blur, color);
        }

        if (swap.Current is { } curDoc)
        {
            var (op, dy, scale, blur) = swap.CurrentFrame();
            DrawTransformedIcon(dc, curDoc, cx, cy + (float)dy, iconSize, (float)scale, (float)op, blur, color);
        }
    }

    private static void DrawTransformedIcon(
        DrawingContext dc,
        SvgDocument doc,
        float cx,
        float cy,
        float size,
        float scale,
        float opacity,
        double blurPx,
        Color color)
    {
        if (opacity <= 0.01f || scale <= 0.05f) return;

        float drawSize = size * scale;
        var dest = new Rect(cx - drawSize * 0.5f, cy - drawSize * 0.5f, drawSize, drawSize);
        var filter = GetBlurFilter(blurPx);
        bool useLayer = filter is not null || opacity < 0.995f;

        if (useLayer)
        {
            float pad = filter is not null ? 6f : 1f;
            var layerBounds = new Rect(dest.Left - pad, dest.Top - pad, dest.Width + pad * 2f, dest.Height + pad * 2f);
            dc.PushLayer(new LayerOptions(Math.Clamp(opacity, 0f, 1f), BlendMode.SrcOver, layerBounds, filter));
            doc.Draw(dc, dest, new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            dc.PopLayer();
        }
        else
        {
            doc.Draw(dc, dest, new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
        }
    }

    public static void PaintSwapText(
        DrawingContext dc,
        TextEngine engine,
        ControlCenterSwapState<string> swap,
        Rect slot,
        float fontSize,
        Color color,
        TextAlign align)
    {
        if (swap.HasOutgoing && !string.IsNullOrEmpty(swap.Outgoing))
        {
            var (op, dy, _, blur) = swap.OutgoingFrame();
            DrawBlurredText(dc, engine, swap.Outgoing, slot, (float)dy, (float)op, blur, fontSize, color, align);
        }

        if (!string.IsNullOrEmpty(swap.Current))
        {
            var (op, dy, _, blur) = swap.CurrentFrame();
            DrawBlurredText(dc, engine, swap.Current, slot, (float)dy, (float)op, blur, fontSize, color, align);
        }
    }

    private static void DrawBlurredText(
        DrawingContext dc,
        TextEngine engine,
        string text,
        Rect slot,
        float offsetY,
        float opacity,
        double blurPx,
        float fontSize,
        Color color,
        TextAlign align)
    {
        if (opacity <= 0.01f) return;

        // Measure with Left align and center explicitly once using layout.Width to avoid double-centering.
        var layout = GetText(engine, text, display: false, fontSize, FontWeight.Normal, 0f, slot.Width, tabular: true, maxLines: 1, align: TextAlign.Left);
        float x = align == TextAlign.Center
            ? slot.Left + MathF.Max(0f, (slot.Width - layout.Width) * 0.5f)
            : slot.Left;
        float y = slot.Top + (slot.Height - layout.Height) * 0.5f + offsetY;

        var filter = GetBlurFilter(blurPx);
        if (filter is not null)
        {
            var layerRect = new Rect(x - 6f, y - 6f, layout.Width + 12f, layout.Height + 12f);
            dc.PushLayer(new LayerOptions(Math.Clamp(opacity, 0f, 1f), BlendMode.SrcOver, layerRect, filter));
            layout.Paint(dc, new Point(x, y), new Paint(color));
            dc.PopLayer();
        }
        else
        {
            Color c = opacity >= 0.995f ? color : ArcSpecialParts.WithAlpha(color, color.A * Math.Clamp(opacity, 0f, 1f));
            layout.Paint(dc, new Point(x, y), new Paint(c));
        }
    }

    public static void PaintChevronButton(
        DrawingContext dc,
        Rect rect,
        ArcDesignTokens tokens,
        bool hovered,
        bool focusVisible)
    {
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        var circle = new RoundRect(new Rect(0f, 0f, rect.Width, rect.Height), rect.Width * 0.5f);
        if (hovered)
        {
            dc.FillRoundRect(circle, ArcSpecialParts.WithAlpha(tokens.Foreground, 0.06f));
        }

        Color ink = hovered ? tokens.Foreground : tokens.TextSecondary;
        var dest = new Rect((rect.Width - 16f) * 0.5f, (rect.Height - 16f) * 0.5f, 16f, 16f);
        ArcIcons.ChevronRight.Draw(dc, dest, new SvgRenderOptions { CurrentColor = ink, ClipToViewport = false });

        if (focusVisible)
        {
            var ring = new RoundRect(new Rect(-3f, -3f, rect.Width + 6f, rect.Height + 6f), (rect.Width + 6f) * 0.5f);
            dc.StrokeRoundRect(ring, tokens.FocusRing, new Stroke(2f));
        }
    }

    public static void PaintCloseButton(
        DrawingContext dc,
        Rect rect,
        ArcDesignTokens tokens,
        bool hovered,
        double pressScale,
        bool focusVisible)
    {
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        float s = (float)Math.Clamp(pressScale, 0.85, 1.0);
        dc.Save();
        if (MathF.Abs(s - 1f) > 0.001f)
        {
            float cx = rect.Width * 0.5f;
            float cy = rect.Height * 0.5f;
            dc.Transform(Matrix3x2.CreateTranslation(-cx, -cy) * Matrix3x2.CreateScale(s, s) * Matrix3x2.CreateTranslation(cx, cy));
        }

        var circle = new RoundRect(new Rect(0f, 0f, rect.Width, rect.Height), rect.Width * 0.5f);
        DrawShadowResting(dc, circle, tokens.IsDark);
        dc.FillRoundRect(circle, tokens.SurfaceRaised);

        Color ink = hovered ? tokens.Foreground : tokens.TextSecondary;
        var dest = new Rect((rect.Width - 16f) * 0.5f, (rect.Height - 16f) * 0.5f, 16f, 16f);
        ArcIcons.X.Draw(dc, dest, new SvgRenderOptions { CurrentColor = ink, ClipToViewport = false });
        dc.Restore();

        if (focusVisible)
        {
            var ring = new RoundRect(new Rect(-3f, -3f, rect.Width + 6f, rect.Height + 6f), (rect.Width + 6f) * 0.5f);
            dc.StrokeRoundRect(ring, tokens.FocusRing, new Stroke(2f));
        }
    }

    public static void PaintMeterHeader(
        DrawingContext dc,
        Rect rect,
        TextEngine engine,
        ArcDesignTokens tokens,
        ControlCenterSwapState<SvgDocument>? iconSwap,
        SvgDocument? staticIcon,
        string label,
        string? previewText,
        double previewScale,
        string valueText)
    {
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        float h = rect.Height;
        var iconSlot = new Rect(0f, (h - 16f) * 0.5f, 16f, 16f);
        if (iconSwap is not null)
        {
            PaintSwapIcon(dc, iconSwap, iconSlot, 16f, tokens.Foreground);
        }
        else if (staticIcon is not null)
        {
            staticIcon.Draw(dc, iconSlot, new SvgRenderOptions { CurrentColor = tokens.Foreground, ClipToViewport = false });
        }

        // Right-aligned value text (12px TextSecondary tnum)
        var valueLayout = GetText(engine, valueText, display: false, (float)tokens.TypeXS, FontWeight.Normal, 0f, float.PositiveInfinity, tabular: true);
        float valueX = rect.Width - valueLayout.Width;
        valueLayout.Paint(dc, new Point(valueX, (h - valueLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));

        float rightBoundary = valueX - 8f;

        // Optional 26px preview slot ("Aa") scaled by DisplayedValue / 100
        if (!string.IsNullOrEmpty(previewText))
        {
            float slotX = rightBoundary - 26f;
            float cx = slotX + 13f;
            float cy = h * 0.5f;
            var previewLayout = GetText(engine, previewText, display: false, (float)tokens.TypeSM, FontWeight.Medium, 0f, float.PositiveInfinity, tabular: false);
            float scale = (float)Math.Clamp(previewScale, 0.5, 2.0);
            dc.Save();
            dc.Transform(Matrix3x2.CreateTranslation(-cx, -cy) * Matrix3x2.CreateScale(scale, scale) * Matrix3x2.CreateTranslation(cx, cy));
            previewLayout.Paint(dc, new Point(cx - previewLayout.Width * 0.5f, cy - previewLayout.Height * 0.5f), new Paint(tokens.Foreground));
            dc.Restore();
            rightBoundary = slotX - 8f;
        }

        // Label (14px Foreground)
        float labelX = 16f + 8f;
        float labelMaxW = MathF.Max(20f, rightBoundary - labelX);
        var labelLayout = GetText(engine, label, display: false, (float)tokens.TypeSM, FontWeight.Normal, 0f, labelMaxW, tabular: true);
        labelLayout.Paint(dc, new Point(labelX, (h - labelLayout.Height) * 0.5f), new Paint(tokens.Foreground));
    }

    public static void PaintMeterTrack(
        DrawingContext dc,
        Rect rect,
        ArcDesignTokens tokens,
        double displayedValue,
        double minimum,
        double maximum,
        double swell,
        double stretch,
        bool focusVisible)
    {
        float width = rect.Width;
        float height = rect.Height;
        if (width <= 1f || height <= 1f) return;

        float fStretch = (float)stretch;
        float fSwell = (float)swell;

        // Scale about center, then shift by half the stretch: far edge reaches toward finger, near edge stays anchored.
        var matrix =
            Matrix3x2.CreateTranslation(-width * 0.5f, -height * 0.5f) *
            Matrix3x2.CreateScale(1f + MathF.Abs(fStretch) / width, fSwell) *
            Matrix3x2.CreateTranslation(width * 0.5f + fStretch * 0.5f, height * 0.5f);

        float segment = (float)ControlCenterMath.SegmentWidth(width);
        float pitch = segment + (float)ControlCenterMath.MeterGap;

        Color trackColor = ArcSpecialParts.WithAlpha(tokens.Foreground, 0.11f);
        Color fillEven = tokens.Foreground;
        Color fillOdd = ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * 0.88f);

        dc.Save();
        dc.Transform(matrix);

        for (int i = 0; i < ControlCenterMath.MeterSegments; i++)
        {
            dc.FillRoundRect(new RoundRect(new Rect(i * pitch, 0f, segment, height), 2f), trackColor);
        }

        float filled = (float)(ControlCenterMath.MeterFraction(displayedValue, minimum, maximum) * width);
        if (filled > 0.01f)
        {
            dc.Save();
            dc.ClipRect(new Rect(0f, 0f, filled, height));
            for (int i = 0; i < ControlCenterMath.MeterSegments && i * pitch < filled; i++)
            {
                dc.FillRoundRect(new RoundRect(new Rect(i * pitch, 0f, segment, height), 2f), (i & 1) == 1 ? fillOdd : fillEven);
            }
            dc.Restore();
        }

        dc.Restore();

        if (focusVisible)
        {
            var ring = new RoundRect(new Rect(-3f, -3f, width + 6f, height + 6f), 5f);
            dc.StrokeRoundRect(ring, tokens.FocusRing, new Stroke(2f));
        }
    }

    public static void PaintModeBar(
        DrawingContext dc,
        Rect rect,
        TextEngine engine,
        ArcDesignTokens tokens,
        IReadOnlyList<ControlCenterFocusMode> modes,
        int selectedIndex,
        double pillIndex,
        int focusVisibleIndex)
    {
        float width = rect.Width;
        float height = rect.Height;
        if (width <= 1f || height <= 1f) return;

        // Well: 36px pill, Foreground at 6%
        var well = new RoundRect(new Rect(0f, 0f, width, height), height * 0.5f);
        dc.FillRoundRect(well, ArcSpecialParts.WithAlpha(tokens.Foreground, 0.06f));

        int count = modes.Count;
        if (count == 0) return;

        float segW = (width - 6f) / count;
        float segH = height - 6f;

        // Gliding raised highlight pill
        if (selectedIndex >= 0 && selectedIndex < count)
        {
            float pillX = 3f + (float)pillIndex * segW;
            var pillShape = new RoundRect(new Rect(pillX, 3f, segW, segH), segH * 0.5f);
            DrawShadowResting(dc, pillShape, tokens.IsDark);
            dc.FillRoundRect(pillShape, tokens.SurfaceRaised);
        }

        for (int i = 0; i < count; i++)
        {
            float segX = 3f + i * segW;
            // Smoothly blend foreground intensity based on pill proximity
            double prox = Math.Clamp(1.0 - Math.Abs(pillIndex - i), 0.0, 1.0);
            Color ink = ArcColor.LerpOklab(tokens.TextSecondary, tokens.Foreground, prox);

            var layout = GetText(engine, modes[i].Label, display: false, (float)tokens.TypeXS, FontWeight.Medium, 0f, MathF.Max(10f, segW - 12f), tabular: false);
            float tx = segX + (segW - layout.Width) * 0.5f;
            float ty = 3f + (segH - layout.Height) * 0.5f;
            layout.Paint(dc, new Point(tx, ty), new Paint(ink));

            if (focusVisibleIndex == i)
            {
                var ring = new RoundRect(new Rect(segX - 3f, 0f, segW + 6f, height), height * 0.5f);
                dc.StrokeRoundRect(ring, tokens.FocusRing, new Stroke(2f));
            }
        }
    }

    public static void PaintDial(
        DrawingContext dc,
        Rect rect,
        TextEngine engine,
        ArcDesignTokens tokens,
        double knobMinutes,
        string unitText,
        string untilText,
        bool focusVisible)
    {
        float size = MathF.Min(rect.Width, rect.Height);
        if (size <= 4f) return;

        const float viewBox = 200f;
        const float trackRadiusVb = 94f;
        const float knobDiameter = 22f;

        float k = size / viewBox;
        float cx = rect.Width * 0.5f;
        float cy = rect.Height * 0.5f;
        float radius = trackRadiusVb * k;

        Color trackColor = ArcSpecialParts.WithAlpha(tokens.Foreground, 0.08f);
        Color majorColor = ArcSpecialParts.WithAlpha(tokens.Foreground, 0.36f);
        Color minorColor = ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.36f : 0.16f);

        // Track ring
        ArcSpecialParts.StrokeCircle(dc, cx, cy, radius, trackColor, new Stroke(4f * k));

        // 24 ticks (major every 45° / i % 3 == 0)
        var majorStroke = new Stroke(2f * k, StrokeCap.Round);
        var minorStroke = new Stroke(1.5f * k, StrokeCap.Round);
        for (int i = 0; i < 24; i++)
        {
            bool major = i % 3 == 0;
            double a = i * 15.0 * Math.PI / 180.0;
            float sin = (float)Math.Sin(a);
            float cos = (float)Math.Cos(a);
            float inner = (major ? 76f : 80f) * k;
            float outer = 86f * k;
            dc.DrawLine(
                new Point(cx + inner * sin, cy - inner * cos),
                new Point(cx + outer * sin, cy - outer * cos),
                major ? majorColor : minorColor,
                major ? majorStroke : minorStroke);
        }

        // Accent arc from 12 o'clock clockwise
        double arcFrac = ControlCenterMath.DialArc(knobMinutes);
        var arcStroke = new Stroke(4f * k, StrokeCap.Round);
        if (arcFrac >= 0.9999)
        {
            ArcSpecialParts.StrokeCircle(dc, cx, cy, radius, tokens.Accent, arcStroke);
        }
        else if (arcFrac > 0.0001)
        {
            var arcPath = ArcSpecialParts.BuildArcPath(cx, cy, radius, -Math.PI * 0.5, arcFrac * Math.PI * 2.0, 96);
            dc.StrokePath(arcPath, tokens.Accent, arcStroke);
        }

        // Center text: 36px number (-1.08px tracking) + 4px gap + "min" (14px TextSecondary), plus "Until ..." (12px TextSecondary, +2px margin)
        int shownNumber = ControlCenterMath.DialNumber(knobMinutes);
        string numStr = shownNumber.ToString(CultureInfo.InvariantCulture);
        string unitStr = unitText ?? "";

        var numLayout = GetText(engine, numStr, display: true, 36f, FontWeight.Normal, -1.08f, float.PositiveInfinity, tabular: true);
        var unitLayout = unitStr.Length > 0
            ? GetText(engine, unitStr, display: false, 14f, FontWeight.Normal, 0f, float.PositiveInfinity, tabular: true)
            : null;
        var untilLayout = GetText(engine, untilText, display: false, 12f, FontWeight.Normal, 0f, float.PositiveInfinity, tabular: true);

        float unitGap = unitLayout is not null ? 4f : 0f;
        float topRowW = numLayout.Width + unitGap + (unitLayout?.Width ?? 0f);
        float topRowH = numLayout.Height;
        float totalH = topRowH + 2f + untilLayout.Height;
        float topY = cy - totalH * 0.5f;
        float numX = cx - topRowW * 0.5f;

        numLayout.Paint(dc, new Point(numX, topY), new Paint(tokens.Foreground));
        if (unitLayout is not null)
        {
            // Baseline-align "min" near the bottom of the 36px numeral
            float unitY = topY + numLayout.Height - unitLayout.Height - 5f;
            unitLayout.Paint(dc, new Point(numX + numLayout.Width + unitGap, unitY), new Paint(tokens.TextSecondary));
        }
        if (!string.IsNullOrEmpty(untilText))
        {
            untilLayout.Paint(dc, new Point(cx - untilLayout.Width * 0.5f, topY + topRowH + 2f), new Paint(tokens.TextSecondary));
        }

        // Knob sitting on the track at knobMinutes * 3° clockwise from 12 o'clock (passes 12 o'clock in overshoot!)
        double knobAngle = knobMinutes * ControlCenterMath.DegreesPerMinute * Math.PI / 180.0;
        float kx = cx + radius * (float)Math.Sin(knobAngle);
        float ky = cy - radius * (float)Math.Cos(knobAngle);
        float half = knobDiameter * 0.5f;
        var knobShape = new RoundRect(new Rect(kx - half, ky - half, knobDiameter, knobDiameter), half);
        DrawShadowRaised(dc, knobShape, tokens.IsDark);
        dc.FillRoundRect(knobShape, tokens.Surface);
        ArcSpecialParts.StrokeCircle(dc, kx, ky, half - 1.5f, tokens.Accent, new Stroke(3f));

        if (focusVisible)
        {
            ArcSpecialParts.StrokeCircle(dc, cx, cy, size * 0.5f + 3f, tokens.FocusRing, new Stroke(2f));
        }
    }

    public static void PaintSwitch(
        DrawingContext dc,
        Rect rect,
        ArcDesignTokens tokens,
        double progress,
        bool hovered,
        bool focusVisible)
    {
        float w = rect.Width;
        float h = rect.Height;
        if (w <= 1f || h <= 1f) return;

        float t = (float)Math.Clamp(progress, 0.0, 1.0);
        var trackShape = new RoundRect(new Rect(0f, 0f, w, h), h * 0.5f);
        Color offBg = hovered ? tokens.ControlTrackHover : tokens.ControlTrack;
        Color trackColor = ArcColor.LerpOklab(offBg, tokens.ControlOn, t);
        dc.FillRoundRect(trackShape, trackColor);

        float thumbDia = h - 4f;
        float travel = MathF.Max(0f, w - thumbDia - 4f);
        float thumbX = 2f + travel * t;
        var thumbShape = new RoundRect(new Rect(thumbX, 2f, thumbDia, thumbDia), thumbDia * 0.5f);
        DrawControlThumbShadow(dc, thumbShape, tokens.IsDark);
        Color thumbColor = ArcColor.LerpOklab(tokens.ControlThumb, tokens.ControlThumbOn, t);
        dc.FillRoundRect(thumbShape, thumbColor);

        if (focusVisible)
        {
            var ring = new RoundRect(new Rect(-3f, -3f, w + 6f, h + 6f), (h + 6f) * 0.5f);
            dc.StrokeRoundRect(ring, tokens.FocusRing, new Stroke(2f));
        }
    }

    public static void PaintActionButton(
        DrawingContext dc,
        Rect rect,
        TextEngine engine,
        ArcDesignTokens tokens,
        string label,
        bool primary,
        double pressScale,
        bool focusVisible)
    {
        float w = rect.Width;
        float h = rect.Height;
        if (w <= 1f || h <= 1f) return;

        float s = (float)Math.Clamp(pressScale, 0.90, 1.0);
        dc.Save();
        if (MathF.Abs(s - 1f) > 0.001f)
        {
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            dc.Transform(Matrix3x2.CreateTranslation(-cx, -cy) * Matrix3x2.CreateScale(s, s) * Matrix3x2.CreateTranslation(cx, cy));
        }

        var shape = new RoundRect(new Rect(0f, 0f, w, h), h * 0.5f);
        if (primary)
        {
            dc.FillRoundRect(shape, tokens.Foreground);
        }
        else
        {
            dc.FillRoundRect(shape, tokens.Surface);
            dc.StrokeRoundRect(new RoundRect(new Rect(0.5f, 0.5f, w - 1f, h - 1f), (h - 1f) * 0.5f), tokens.Border, new Stroke(1f));
        }

        Color textColor = primary ? tokens.Background : tokens.Foreground;
        var layout = GetText(engine, label, display: false, (float)tokens.TypeSM, FontWeight.Medium, 0f, MathF.Max(16f, w - 20f), tabular: false);
        layout.Paint(dc, new Point((w - layout.Width) * 0.5f, (h - layout.Height) * 0.5f), new Paint(textColor));
        dc.Restore();

        if (focusVisible)
        {
            var ring = new RoundRect(new Rect(-3f, -3f, w + 6f, h + 6f), (h + 6f) * 0.5f);
            dc.StrokeRoundRect(ring, tokens.FocusRing, new Stroke(2f));
        }
    }

    public static void PaintPeopleAvatars(
        DrawingContext dc,
        Rect rect,
        TextEngine engine,
        ArcDesignTokens tokens,
        IReadOnlyList<ControlCenterPerson> people)
    {
        if (people.Count == 0 || rect.Width <= 1f || rect.Height <= 1f) return;

        const float diameter = 28f;
        const float pitch = 20f;
        float top = (rect.Height - diameter) * 0.5f;

        for (int i = 0; i < people.Count; i++)
        {
            float x = i * pitch;
            var avatarRect = new Rect(x, top, diameter, diameter);
            float cx = x + diameter * 0.5f;
            float cy = top + diameter * 0.5f;
            var circle = new RoundRect(avatarRect, diameter * 0.5f);

            if (people[i].Avatar is { } bmp)
            {
                dc.Save();
                dc.ClipRoundRect(circle);
                dc.DrawImage(bmp, avatarRect);
                dc.Restore();
            }
            else
            {
                Color series = (i % 4) switch
                {
                    0 => tokens.Series1,
                    1 => tokens.Series2,
                    2 => tokens.Series3,
                    _ => tokens.Series4,
                };
                Color c0 = Oklch.MixOklab(series, Color.White, 0.28);
                Color c1 = Oklch.MixOklab(series, Color.Black, 0.12);
                var grad = new LinearGradientBrush(
                    new Point(avatarRect.Left, avatarRect.Top),
                    new Point(avatarRect.Right, avatarRect.Bottom),
                    [new GradientStop(0f, c0), new GradientStop(1f, c1)]);
                dc.FillRoundRect(circle, new Paint(grad));

                string initials = ControlCenterMath.Initials(people[i].Name);
                if (initials.Length > 0)
                {
                    var layout = GetText(engine, initials, display: false, 10f, FontWeight.SemiBold, 0f, float.PositiveInfinity, tabular: false);
                    layout.Paint(dc, new Point(cx - layout.Width * 0.5f, cy - layout.Height * 0.5f), new Paint(Color.White));
                }
            }

            // 2px cutout ring in SurfaceMuted just outside the circle so neighbors appear cut out of one another
            ArcSpecialParts.StrokeCircle(dc, cx, cy, diameter * 0.5f + 1f, tokens.SurfaceMuted, new Stroke(2f));
        }
    }
}
