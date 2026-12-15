using System;
using System.Collections.Generic;
using AwAUI.Graphics;
using AwAUI;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Bounded per-surface <see cref="TextLayout"/> cache and safe vector helpers for Showpiece canvases.
/// Always materializes independent <see cref="VectorPath"/> instances via <see cref="PathBuilder.ToPath()"/>
/// so paths queued in a <see cref="DrawingContext"/> never alias or overwrite earlier draw commands.
/// </summary>
internal sealed class ShowpieceCanvasText
{
    private static readonly string[] s_sansFonts = ["-apple-system", "SF Pro Text", "Inter", "Segoe UI", "Helvetica Neue", "Arial", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new("tnum", 1)];

    private TextEngine? _lastEngine;
    private readonly Dictionary<(string Text, float Size, FontWeight Weight, bool Tabular, float MaxWidth), TextLayout> _cache = new();

    public TextLayout? Get(
        TextEngine? engine,
        string text,
        float fontSize,
        FontWeight? weight = null,
        bool tabular = false,
        float maxWidth = float.PositiveInfinity)
    {
        if (engine is null || string.IsNullOrEmpty(text)) return null;
        FontWeight w = weight ?? FontWeight.Normal;

        if (!ReferenceEquals(_lastEngine, engine))
        {
            _lastEngine = engine;
            _cache.Clear();
        }
        else if (_cache.Count > 256)
        {
            _cache.Clear();
        }

        float quantizedW = float.IsInfinity(maxWidth)
            ? float.PositiveInfinity
            : MathF.Max(8f, MathF.Round(maxWidth * 2f) * 0.5f);

        var key = (text, MathF.Round(fontSize * 2f) * 0.5f, w, tabular, quantizedW);
        if (_cache.TryGetValue(key, out var cached)) return cached;

        var style = new TextStyle
        {
            FontFamilies = s_sansFonts,
            FontSize = key.Item2,
            FontWeight = w,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : [],
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            MaxLines = 1,
            Ellipsis = float.IsInfinity(quantizedW) ? null : ParagraphStyle.HorizontalEllipsis,
        };

        var layout = engine.CreateLayout(text, para, quantizedW);
        _cache[key] = layout;
        return layout;
    }

    public void Draw(
        DrawingContext dc,
        TextEngine? engine,
        string text,
        Point origin,
        Color color,
        float fontSize,
        FontWeight? weight = null,
        bool tabular = false,
        float maxWidth = float.PositiveInfinity,
        float alignX = 0f,
        float alignY = 0f)
    {
        if (color.IsTransparent) return;
        var layout = Get(engine, text, fontSize, weight, tabular, maxWidth);
        if (layout is null) return;

        float x = origin.X - layout.Width * alignX;
        float y = origin.Y - layout.Height * alignY;
        layout.Paint(dc, new Point(x, y), new Paint(color));
    }

    /// <summary>Draws a small hint caption on a translucent surface pill anchored to the stage's bottom-left corner.</summary>
    public void DrawHintPill(DrawingContext dc, TextEngine? engine, Rect bounds, string text, ArcDesignTokens tokens)
    {
        var layout = Get(engine, text, 9.5f, FontWeight.Normal, tabular: false, maxWidth: MathF.Max(60f, bounds.Width - 40f));
        if (layout is null) return;
        const float padX = 8f;
        const float padY = 4f;
        var pill = new Rect(bounds.Left + 10f, bounds.Bottom - 10f - layout.Height - padY * 2f, layout.Width + padX * 2f, layout.Height + padY * 2f);
        dc.FillRoundRect(new RoundRect(pill, pill.Height * 0.5f), ArcColor.WithOpacity(tokens.Surface, 0.9));
        dc.StrokeRoundRect(new RoundRect(pill, pill.Height * 0.5f), ArcColor.WithOpacity(tokens.Border, 0.8), new Stroke(1f));
        layout.Paint(dc, new Point(pill.Left + padX, pill.Top + padY), new Paint(tokens.TextMuted));
    }

    /// <summary>Draws a crisp floating tooltip card clamped within <paramref name="bounds"/>.</summary>
    public void DrawTooltipCard(
        DrawingContext dc,
        TextEngine? engine,
        Rect bounds,
        Point anchor,
        string title,
        string subtitle,
        Color accent,
        ArcDesignTokens tokens,
        string? badge = null)
    {
        var titleLayout = Get(engine, title, 11.5f, FontWeight.SemiBold, tabular: false, maxWidth: 210f);
        var subLayout = Get(engine, subtitle, 10.5f, FontWeight.Normal, tabular: true, maxWidth: 210f);
        var badgeLayout = !string.IsNullOrEmpty(badge) ? Get(engine, badge, 10f, FontWeight.SemiBold, tabular: true, maxWidth: 90f) : null;

        float padX = 10f;
        float padY = 7f;
        float dotW = 12f;
        float row1W = dotW + (titleLayout?.Width ?? 0f) + (badgeLayout is not null ? badgeLayout.Width + 14f : 0f);
        float row2W = subLayout?.Width ?? 0f;
        float cardW = MathF.Max(110f, MathF.Max(row1W, row2W) + padX * 2f);
        float cardH = padY * 2f + (titleLayout?.Height ?? 14f) + (subLayout is not null ? 3f + subLayout.Height : 0f);

        float x = anchor.X + 12f;
        float y = anchor.Y - cardH - 10f;
        if (x + cardW > bounds.Right - 8f) x = anchor.X - cardW - 12f;
        if (x < bounds.Left + 8f) x = bounds.Left + 8f;
        if (y < bounds.Top + 8f) y = anchor.Y + 14f;
        if (y + cardH > bounds.Bottom - 8f) y = bounds.Bottom - cardH - 8f;

        var cardRect = new Rect(x, y, cardW, cardH);
        var shadowRect = new Rect(x, y + 2f, cardW, cardH);
        dc.FillRoundRect(new RoundRect(shadowRect, 8f), Color.FromRgba(0, 0, 0, 34));
        dc.FillRoundRect(new RoundRect(cardRect, 8f), ArcColor.WithOpacity(tokens.Surface, 0.96));
        dc.StrokeRoundRect(new RoundRect(cardRect, 8f), ArcColor.WithOpacity(tokens.BorderStrong, 0.85), new Stroke(1f));

        float ty = y + padY;
        float titleH = titleLayout?.Height ?? 14f;
        dc.FillCircle(new Point(x + padX + 3.5f, ty + titleH * 0.5f), 3.5f, accent);
        titleLayout?.Paint(dc, new Point(x + padX + dotW, ty), new Paint(tokens.Foreground));

        if (badgeLayout is not null)
        {
            float bx = x + cardW - padX - badgeLayout.Width - 6f;
            var pillRect = new Rect(bx, ty - 1f, badgeLayout.Width + 8f, titleH + 2f);
            dc.FillRoundRect(new RoundRect(pillRect, 4f), ArcColor.WithOpacity(accent, 0.14));
            badgeLayout.Paint(dc, new Point(bx + 4f, ty + (titleH - badgeLayout.Height) * 0.5f), new Paint(accent));
        }

        if (subLayout is not null)
        {
            subLayout.Paint(dc, new Point(x + padX, ty + titleH + 3f), new Paint(tokens.TextSecondary));
        }
    }

    public static void FillQuad(DrawingContext dc, Point a, Point b, Point c, Point d, Color fill, Color? stroke = null, float strokeWidth = 0.7f)
    {
        var pb = new PathBuilder();
        pb.MoveTo(a);
        pb.LineTo(b);
        pb.LineTo(c);
        pb.LineTo(d);
        pb.Close();
        var path = pb.ToPath();
        dc.FillPath(path, fill);
        if (stroke is { IsTransparent: false } s && strokeWidth > 0f)
        {
            dc.StrokePath(path, s, new Stroke(strokeWidth));
        }
    }

    public static void StrokeQuad(DrawingContext dc, Point a, Point b, Point c, Point d, Color stroke, float strokeWidth = 1f)
    {
        var pb = new PathBuilder();
        pb.MoveTo(a);
        pb.LineTo(b);
        pb.LineTo(c);
        pb.LineTo(d);
        pb.Close();
        dc.StrokePath(pb.ToPath(), stroke, new Stroke(strokeWidth));
    }

    public static void StrokeCircle(DrawingContext dc, Point center, float radius, Color stroke, float strokeWidth = 1f)
    {
        if (radius <= 0.1f || stroke.IsTransparent) return;
        var pb = new PathBuilder();
        pb.AddCircle(center, radius);
        dc.StrokePath(pb.ToPath(), stroke, new Stroke(strokeWidth));
    }
}
