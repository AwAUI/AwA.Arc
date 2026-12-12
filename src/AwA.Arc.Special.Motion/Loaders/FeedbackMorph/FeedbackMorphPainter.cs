using System;
using System.Collections.Concurrent;
using System.Numerics;
using AwA.Arc.Primitives;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// High-DPI vector painter for <see cref="FeedbackMorph"/>: morphing surface + interpolated multi-layer shadows,
/// Lucide <c>message-square-text</c> trigger bubble, 5 official 24-unit stroked mood faces (and custom SVG paths),
/// gliding circular mood highlight, close X, send arrow, rotating spinner, danger alert, and stroke-drawn success ring + check.
/// </summary>
internal static class FeedbackMorphPainter
{
    // Lucide "message-square-text" from FeedbackMorphTrigger.BubbleGlyph
    private const string BubblePathData =
        "M22 17a2 2 0 0 1-2 2H6.828a2 2 0 0 0-1.414.586l-2.202 2.202A.71.71 0 0 1 2 21.286V5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2z M7 11h10 M7 15h6 M7 7h8";

    private static readonly ConcurrentDictionary<string, VectorPath> s_customGlyphCache = new(StringComparer.Ordinal);
    private static readonly VectorPath s_bubblePath = BuildScaledPath(BubblePathData, 1f);

    /// <summary>Paints the morphing rounded surface, its interpolated multi-layer shadows, and its 1 px inset hairline.</summary>
    public static void PaintSurface(
        DrawingContext dc,
        Rect bounds,
        in FeedbackMorphPalette palette,
        FeedbackMorphState shadowFrom,
        FeedbackMorphState shadowTo,
        double shadowProgress)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f) return;

        float radius = MathF.Min((float)FeedbackMorphTokens.SurfaceCornerRadius, MathF.Min(bounds.Width, bounds.Height) * 0.5f);
        var shape = new RoundRect(bounds, radius);

        var fromPair = palette.ShadowFor(shadowFrom);
        var toPair = palette.ShadowFor(shadowTo);
        var shadow = shadowFrom == shadowTo || shadowProgress >= 0.999
            ? toPair
            : FeedbackShadowPair.Lerp(fromPair, toPair, shadowProgress);

        if (!shadow.Primary.Color.IsTransparent && shadow.Primary.Color.A > 0.002f)
        {
            dc.DrawBoxShadow(shape, shadow.Primary);
        }
        if (!shadow.Secondary.Color.IsTransparent && shadow.Secondary.Color.A > 0.002f)
        {
            dc.DrawBoxShadow(shape, shadow.Secondary);
        }

        dc.FillRoundRect(shape, palette.SurfaceFill);

        var inset = new Rect(bounds.X + 0.5f, bounds.Y + 0.5f, MathF.Max(0f, bounds.Width - 1f), MathF.Max(0f, bounds.Height - 1f));
        float insetRadius = MathF.Max(0f, radius - 0.5f);
        dc.StrokeRoundRect(new RoundRect(inset, insetRadius), palette.Border, new Stroke(1f));
    }

    /// <summary>Paints the 16 × 16 speech-bubble glyph of the trigger pill.</summary>
    public static void PaintBubbleGlyph(DrawingContext dc, Rect bounds, Color strokeColor)
    {
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= 0.5f) return;

        float scale = side / 24f;
        dc.Save();
        dc.Translate(bounds.X + (bounds.Width - side) * 0.5f, bounds.Y + (bounds.Height - side) * 0.5f);
        dc.Transform(Matrix3x2.CreateScale(scale, scale));
        dc.StrokePath(s_bubblePath, strokeColor, new Stroke(1.9f, StrokeCap.Round, StrokeJoin.Round));
        dc.Restore();
    }

    /// <summary>Paints the gliding 48 × 48 circular highlight behind the picked mood face.</summary>
    public static void PaintMoodHighlight(
        DrawingContext dc,
        Rect bounds,
        double x,
        double opacity,
        in FeedbackMorphPalette palette)
    {
        if (opacity <= 0.005 || bounds.Width <= 0.5f || bounds.Height <= 0.5f) return;

        float d = (float)FeedbackMorphTokens.MoodHighlightSize;
        float top = (bounds.Height - d) * 0.5f;
        float op = (float)Math.Clamp(opacity, 0.0, 1.0);
        float scale = 0.86f + 0.14f * op;

        float cx = (float)x + d * 0.5f;
        float cy = top + d * 0.5f;
        float sd = d * scale;
        var rect = new Rect(cx - sd * 0.5f, cy - sd * 0.5f, sd, sd);
        var rr = new RoundRect(rect, sd * 0.5f);

        dc.FillRoundRect(rr, ArcSpecialParts.WithAlpha(palette.HighlightFill, palette.HighlightFill.A * op));

        var inset = new Rect(rect.X + 0.5f, rect.Y + 0.5f, MathF.Max(0f, rect.Width - 1f), MathF.Max(0f, rect.Height - 1f));
        dc.StrokeRoundRect(
            new RoundRect(inset, MathF.Max(0f, sd * 0.5f - 0.5f)),
            ArcSpecialParts.WithAlpha(palette.BorderSubtle, palette.BorderSubtle.A * op),
            new Stroke(1f));
    }

    /// <summary>
    /// Paints one of the 5 built-in 24-unit mood faces (or custom <paramref name="customGlyphPath"/>)
    /// using the exact vector geometry from <c>TKCode.Arc/FeedbackFaceGlyph</c>.
    /// </summary>
    public static void PaintMoodFace(
        DrawingContext dc,
        Rect bounds,
        FeedbackFace face,
        string? customGlyphPath,
        double scaleFactor,
        double opacity,
        Color color)
    {
        if (opacity <= 0.004 || scaleFactor <= 0.01) return;

        float targetSize = (float)FeedbackMorphTokens.MoodGlyphSize * (float)scaleFactor;
        float unitScale = targetSize / 24f;
        float ox = bounds.Center.X - targetSize * 0.5f;
        float oy = bounds.Center.Y - targetSize * 0.5f;

        Color ink = opacity >= 0.999 ? color : ArcSpecialParts.WithAlpha(color, color.A * (float)Math.Clamp(opacity, 0.0, 1.0));
        var stroke = new Stroke(1.75f, StrokeCap.Round, StrokeJoin.Round);

        dc.Save();
        dc.Translate(ox, oy);
        dc.Transform(Matrix3x2.CreateScale(unitScale, unitScale));

        if (!string.IsNullOrWhiteSpace(customGlyphPath))
        {
            var custom = s_customGlyphCache.GetOrAdd(customGlyphPath, static p => BuildScaledPath(p, 1f));
            dc.StrokePath(custom, ink, stroke);
            dc.Restore();
            return;
        }

        // Head circle r = 10 at (12, 12)
        ArcSpecialParts.StrokeCircle(dc, 12f, 12f, 10f, ink, stroke);

        switch (face)
        {
            case FeedbackFace.Upset:
                // Angled brows: M7.4 8.2 L10.1 9.4  M16.6 8.2 L13.9 9.4
                dc.DrawLine(new Point(7.4f, 8.2f), new Point(10.1f, 9.4f), ink, stroke);
                dc.DrawLine(new Point(16.6f, 8.2f), new Point(13.9f, 9.4f), ink, stroke);
                // Dot eyes: (9, 11.4), (15, 11.4)
                ArcSpecialParts.DrawCircle(dc, 9f, 11.4f, 0.95f, ink);
                ArcSpecialParts.DrawCircle(dc, 15f, 11.4f, 0.95f, ink);
                // Deep frown: M8.2 17 Q12 13.6 15.8 17
                {
                    var pb = new PathBuilder();
                    pb.MoveTo(8.2f, 17f);
                    pb.QuadTo(new Point(12f, 13.6f), new Point(15.8f, 17f));
                    dc.StrokePath(pb.ToPath(), ink, stroke);
                }
                break;

            case FeedbackFace.Sad:
                // Dot eyes: (9, 9.6), (15, 9.6)
                ArcSpecialParts.DrawCircle(dc, 9f, 9.6f, 0.95f, ink);
                ArcSpecialParts.DrawCircle(dc, 15f, 9.6f, 0.95f, ink);
                // Gentle frown: M8.6 16.4 Q12 14 15.4 16.4
                {
                    var pb = new PathBuilder();
                    pb.MoveTo(8.6f, 16.4f);
                    pb.QuadTo(new Point(12f, 14f), new Point(15.4f, 16.4f));
                    dc.StrokePath(pb.ToPath(), ink, stroke);
                }
                break;

            case FeedbackFace.Neutral:
                // Dot eyes: (9, 9.6), (15, 9.6)
                ArcSpecialParts.DrawCircle(dc, 9f, 9.6f, 0.95f, ink);
                ArcSpecialParts.DrawCircle(dc, 15f, 9.6f, 0.95f, ink);
                // Straight mouth: M8.6 15.4 L15.4 15.4
                dc.DrawLine(new Point(8.6f, 15.4f), new Point(15.4f, 15.4f), ink, stroke);
                break;

            case FeedbackFace.Happy:
                // Dot eyes: (9, 9.6), (15, 9.6)
                ArcSpecialParts.DrawCircle(dc, 9f, 9.6f, 0.95f, ink);
                ArcSpecialParts.DrawCircle(dc, 15f, 9.6f, 0.95f, ink);
                // Soft smile: M8.2 14 Q12 17.8 15.8 14
                {
                    var pb = new PathBuilder();
                    pb.MoveTo(8.2f, 14f);
                    pb.QuadTo(new Point(12f, 17.8f), new Point(15.8f, 14f));
                    dc.StrokePath(pb.ToPath(), ink, stroke);
                }
                break;

            case FeedbackFace.Delighted:
                // Closed smiling eyes: M7.6 10.2 Q9 8.6 10.4 10.2  M13.6 10.2 Q15 8.6 16.4 10.2
                {
                    var eyes = new PathBuilder();
                    eyes.MoveTo(7.6f, 10.2f);
                    eyes.QuadTo(new Point(9f, 8.6f), new Point(10.4f, 10.2f));
                    eyes.MoveTo(13.6f, 10.2f);
                    eyes.QuadTo(new Point(15f, 8.6f), new Point(16.4f, 10.2f));
                    dc.StrokePath(eyes.ToPath(), ink, stroke);

                    // Open grin: M7.8 13.4 L16.2 13.4 Q15.6 18.4 12 18.4 Q8.4 18.4 7.8 13.4 Z
                    var mouth = new PathBuilder();
                    mouth.MoveTo(7.8f, 13.4f);
                    mouth.LineTo(16.2f, 13.4f);
                    mouth.QuadTo(new Point(15.6f, 18.4f), new Point(12f, 18.4f));
                    mouth.QuadTo(new Point(8.4f, 18.4f), new Point(7.8f, 13.4f));
                    mouth.Close();
                    dc.StrokePath(mouth.ToPath(), ink, stroke);
                }
                break;
        }

        dc.Restore();
    }

    /// <summary>Paints a crisp 16 × 16 close X glyph.</summary>
    public static void PaintCloseGlyph(DrawingContext dc, Rect bounds, Color color)
    {
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= 0.5f) return;
        float scale = side / 24f;
        var stroke = new Stroke(2f, StrokeCap.Round, StrokeJoin.Round);

        dc.Save();
        dc.Translate(bounds.X + (bounds.Width - side) * 0.5f, bounds.Y + (bounds.Height - side) * 0.5f);
        dc.Transform(Matrix3x2.CreateScale(scale, scale));
        dc.DrawLine(new Point(18f, 6f), new Point(6f, 18f), color, stroke);
        dc.DrawLine(new Point(6f, 6f), new Point(18f, 18f), color, stroke);
        dc.Restore();
    }

    /// <summary>Paints a crisp 16 × 16 ArrowUp glyph for the Send button.</summary>
    public static void PaintSendArrow(DrawingContext dc, Rect bounds, Color color)
    {
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= 0.5f) return;
        float scale = side / 24f;
        var stroke = new Stroke(2f, StrokeCap.Round, StrokeJoin.Round);

        dc.Save();
        dc.Translate(bounds.X + (bounds.Width - side) * 0.5f, bounds.Y + (bounds.Height - side) * 0.5f);
        dc.Transform(Matrix3x2.CreateScale(scale, scale));
        var pb = new PathBuilder();
        pb.MoveTo(5f, 12f);
        pb.LineTo(12f, 5f);
        pb.LineTo(19f, 12f);
        pb.MoveTo(12f, 19f);
        pb.LineTo(12f, 5f);
        dc.StrokePath(pb.ToPath(), color, stroke);
        dc.Restore();
    }

    /// <summary>Paints a smooth rotating 16 × 16 spinner arc matching <c>ArcSpinner</c>.</summary>
    public static void PaintSpinner(DrawingContext dc, Rect bounds, double angleRad, Color color)
    {
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= 0.5f) return;

        float cx = bounds.Center.X;
        float cy = bounds.Center.Y;
        float r = side * 0.5f - 1.5f;
        var trackColor = ArcSpecialParts.WithAlpha(color, color.A * 0.24f);
        var stroke = new Stroke(1.75f, StrokeCap.Round, StrokeJoin.Round);

        ArcSpecialParts.StrokeCircle(dc, cx, cy, r, trackColor, stroke);

        var arc = ArcSpecialParts.BuildArcPath(cx, cy, r, angleRad, Math.PI * 1.45, 36);
        dc.StrokePath(arc, color, stroke);
    }

    /// <summary>Paints a crisp 16 × 16 CircleAlert glyph for the error status line.</summary>
    public static void PaintErrorGlyph(DrawingContext dc, Rect bounds, Color color)
    {
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= 0.5f) return;
        float scale = side / 24f;
        var stroke = new Stroke(2f, StrokeCap.Round, StrokeJoin.Round);

        dc.Save();
        dc.Translate(bounds.X + (bounds.Width - side) * 0.5f, bounds.Y + (bounds.Height - side) * 0.5f);
        dc.Transform(Matrix3x2.CreateScale(scale, scale));
        ArcSpecialParts.StrokeCircle(dc, 12f, 12f, 10f, color, stroke);
        dc.DrawLine(new Point(12f, 8f), new Point(12f, 12f), color, stroke);
        ArcSpecialParts.DrawCircle(dc, 12f, 16f, 1.0f, color);
        dc.Restore();
    }

    /// <summary>
    /// Paints the 22 × 22 thank-you confirmation mark: soft success disc + clockwise stroke-drawn ring (0..1)
    /// + left-to-right stroke-drawn checkmark (0..1), matching <c>FeedbackMorphSentFace</c> 1:1.
    /// </summary>
    public static void PaintSentMark(
        DrawingContext dc,
        Rect bounds,
        double ringProgress,
        double checkProgress,
        in FeedbackMorphPalette palette)
    {
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= 0.5f) return;

        float cx = bounds.Center.X;
        float cy = bounds.Center.Y;

        // Soft success disc (Margin = 1.8 inside 22px -> radius ≈ 9.2px)
        float discR = MathF.Max(0f, side * 0.5f - 1.8f * (side / 22f));
        ArcSpecialParts.DrawCircle(dc, cx, cy, discR, palette.SuccessDisc);

        float scale = side / 24f;
        float strokeW = 1.85f * scale;
        var stroke = new Stroke(strokeW, StrokeCap.Round, StrokeJoin.Round);

        // Clockwise ring starting at 12 o'clock (-π/2), r = 10 in 24-unit coords
        double rp = Math.Clamp(ringProgress, 0.0, 1.0);
        if (rp > 0.005)
        {
            float ringR = 10f * scale;
            if (rp >= 0.995)
            {
                ArcSpecialParts.StrokeCircle(dc, cx, cy, ringR, palette.Success, stroke);
            }
            else
            {
                var arc = ArcSpecialParts.BuildArcPath(cx, cy, ringR, -Math.PI * 0.5, Math.PI * 2.0 * rp, 48);
                dc.StrokePath(arc, palette.Success, stroke);
            }
        }

        // Checkmark M7.9 12.4 L10.7 15.1 L16.2 9.4 (exact points from FeedbackMorphSentFace.CheckGlyph)
        double cp = Math.Clamp(checkProgress, 0.0, 1.0);
        if (cp > 0.005)
        {
            float ox = bounds.X + (bounds.Width - side) * 0.5f;
            float oy = bounds.Y + (bounds.Height - side) * 0.5f;
            var p0 = new Vector2(ox + 7.9f * scale, oy + 12.4f * scale);
            var p1 = new Vector2(ox + 10.7f * scale, oy + 15.1f * scale);
            var p2 = new Vector2(ox + 16.2f * scale, oy + 9.4f * scale);

            float len1 = Vector2.Distance(p0, p1);
            float len2 = Vector2.Distance(p1, p2);
            float total = len1 + len2;
            float drawLen = total * (float)cp;

            var pb = new PathBuilder();
            pb.MoveTo(p0.X, p0.Y);
            if (drawLen <= len1)
            {
                float t = len1 > 0f ? drawLen / len1 : 1f;
                var mid = Vector2.Lerp(p0, p1, t);
                pb.LineTo(mid.X, mid.Y);
            }
            else
            {
                pb.LineTo(p1.X, p1.Y);
                float t = len2 > 0f ? MathF.Min(1f, (drawLen - len1) / len2) : 1f;
                var end = Vector2.Lerp(p1, p2, t);
                pb.LineTo(end.X, end.Y);
            }
            dc.StrokePath(pb.ToPath(), palette.Success, stroke);
        }
    }

    private static VectorPath BuildScaledPath(string pathData, float scale)
    {
        var contours = ArcPathMorph.ParseAndResample(pathData, 32);
        return ArcPathMorph.InterpolateToPath(contours, contours, 0.0, scale);
    }
}
