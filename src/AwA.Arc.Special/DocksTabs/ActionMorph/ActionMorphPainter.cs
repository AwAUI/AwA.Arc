using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Vector painters for <see cref="ActionMorph"/> rendered on <see cref="DrawingSurface"/> elements with zero per-frame
/// DOM rebuilds:
/// <list type="bullet">
///   <item>The shared morphing surface (interpolated Raised↔Floating shadow, rounded fill, 1 px inner hairline).</item>
///   <item>The trigger button glyphs (rotating/scaling <c>+</c> and progressive stroke-drawn <c>✓</c>).</item>
///   <item>The menu's spring-gliding row highlight.</item>
///   <item>The composer radio group's spring-gliding pill thumb.</item>
///   <item>The submit button's busy spinner arc.</item>
/// </list>
/// </summary>
internal static class ActionMorphPainter
{
    /// <summary>
    /// Paints the single shared rounded surface anchored at the control's corner with smoothly interpolated
    /// shadow elevation (ShadowRaised ↔ ShadowFloating), fill color, and 1 px inner border.
    /// </summary>
    public static void PaintSurface(
        DrawingContext dc,
        Rect surfaceRect,
        float radius,
        Color fill,
        Color borderColor,
        float shadowElevation,
        bool isDark)
    {
        if (surfaceRect.Width <= 0.5f || surfaceRect.Height <= 0.5f)
        {
            return;
        }

        float clampedRadius = MathF.Min(MathF.Max(0f, radius), MathF.Min(surfaceRect.Width, surfaceRect.Height) * 0.5f);
        var shape = new RoundRect(surfaceRect, clampedRadius);

        // Interpolate ShadowRaised (elevation = 0) -> ShadowFloating (elevation = 1)
        float t = Math.Clamp(shadowElevation, 0f, 1f);
        if (isDark)
        {
            float y = Lerp(8f, 22f, t);
            float blur = Lerp(22f, 55f, t);
            float alpha = Lerp(0.22f, 0.34f, t);
            dc.DrawBoxShadow(shape, new BoxShadow(0f, y, blur, 0f, new Color(0f, 0f, 0f, alpha)));
        }
        else
        {
            // Ambient key shadow: (0, 6, 18, 0.07) -> (0, 20, 48, 0.11)
            float y1 = Lerp(6f, 20f, t);
            float blur1 = Lerp(18f, 48f, t);
            float alpha1 = Lerp(0.07f, 0.11f, t);
            dc.DrawBoxShadow(shape, new BoxShadow(0f, y1, blur1, 0f, new Color(0f, 0f, 0f, alpha1)));

            // Contact shadow: (0, 1, 3, 0.04) -> (0, 3, 10, 0.04)
            float y2 = Lerp(1f, 3f, t);
            float blur2 = Lerp(3f, 10f, t);
            dc.DrawBoxShadow(shape, new BoxShadow(0f, y2, blur2, 0f, new Color(0f, 0f, 0f, 0.04f)));
        }

        // Fill
        dc.FillRoundRect(shape, fill);

        // 1 px inner hairline border (deflated by 0.5 px matching TKCode.Arc ActionMorphSurface.Render)
        if (borderColor.A > 0.002f)
        {
            var innerRect = surfaceRect.Inflate(-0.5f);
            if (innerRect.Width > 0f && innerRect.Height > 0f)
            {
                float innerRadius = MathF.Max(0f, clampedRadius - 0.5f);
                dc.StrokeRoundRect(new RoundRect(innerRect, innerRadius), borderColor, new Stroke(1f));
            }
        }
    }

    /// <summary>
    /// Paints the trigger face's <c>+</c> and stroke-drawn <c>✓</c> glyphs centered inside <paramref name="box"/>.
    /// Matches <c>ActionMorphTrigger</c> (22 px glyph, 2 px stroke in 24-unit viewBox, -90° plus turn-in, 0.6..1.0 scale,
    /// and progressive check stroke draw).
    /// </summary>
    public static void PaintTriggerGlyphs(
        DrawingContext dc,
        Rect box,
        float plusProgress,
        float checkProgress,
        float checkDrawProgress,
        Color plusColor,
        Color checkColor)
    {
        float cx = box.X + box.Width * 0.5f;
        float cy = box.Y + box.Height * 0.5f;
        float glyphScale = (float)(ActionMorphTokens.ButtonGlyphSize / 24.0);
        float strokeWidth = (float)(ActionMorphTokens.ButtonGlyphStroke * glyphScale);

        // 1. Plus glyph: M5 12h14 M12 5v14 in 24×24 viewBox (centered at 12,12 -> radius 7 units)
        if (plusProgress > 0.001f)
        {
            float p = Math.Clamp(plusProgress, 0f, 1f);
            float scale = 0.6f + 0.4f * p;
            float angleRad = (float)(-90.0 * (1.0 - p) * (Math.PI / 180.0));
            float cos = MathF.Cos(angleRad);
            float sin = MathF.Sin(angleRad);
            float halfArm = 7f * glyphScale * scale;
            var color = ArcSpecialParts.WithAlpha(plusColor, plusColor.A * p);
            var stroke = new Stroke(strokeWidth * scale, StrokeCap.Round, StrokeJoin.Round);

            // Horizontal bar rotated by angleRad
            float hx = cos * halfArm;
            float hy = sin * halfArm;
            dc.DrawLine(new Point(cx - hx, cy - hy), new Point(cx + hx, cy + hy), color, stroke);

            // Vertical bar rotated by angleRad
            float vx = -sin * halfArm;
            float vy = cos * halfArm;
            dc.DrawLine(new Point(cx - vx, cy - vy), new Point(cx + vx, cy + vy), color, stroke);
        }

        // 2. Check glyph: progressive stroke-draw from left to right: (4, 12) -> (9, 17) -> (20, 6) in 24×24 viewBox
        if (checkProgress > 0.001f && checkDrawProgress > 0.001f)
        {
            float p = Math.Clamp(checkProgress, 0f, 1f);
            float draw = Math.Clamp(checkDrawProgress, 0f, 1f);
            float scale = 0.6f + 0.4f * p;
            float unit = glyphScale * scale;
            var color = ArcSpecialParts.WithAlpha(checkColor, checkColor.A * p);
            var stroke = new Stroke(strokeWidth * scale, StrokeCap.Round, StrokeJoin.Round);

            Point p0 = new(cx + (4f - 12f) * unit, cy + (12f - 12f) * unit);
            Point p1 = new(cx + (9f - 12f) * unit, cy + (17f - 12f) * unit);
            Point p2 = new(cx + (20f - 12f) * unit, cy + (6f - 12f) * unit);

            float len1 = Distance(p0, p1);
            float len2 = Distance(p1, p2);
            float total = len1 + len2;
            float targetDist = total * draw;

            var pb = new PathBuilder();
            pb.MoveTo(p0.X, p0.Y);
            if (targetDist <= len1)
            {
                float frac = len1 > 0.001f ? targetDist / len1 : 1f;
                pb.LineTo(Lerp(p0.X, p1.X, frac), Lerp(p0.Y, p1.Y, frac));
            }
            else
            {
                pb.LineTo(p1.X, p1.Y);
                float rem = targetDist - len1;
                float frac = len2 > 0.001f ? Math.Clamp(rem / len2, 0f, 1f) : 1f;
                pb.LineTo(Lerp(p1.X, p2.X, frac), Lerp(p1.Y, p2.Y, frac));
            }

            dc.StrokePath(pb.ToPath(), color, stroke);
        }
    }

    /// <summary>
    /// Paints the menu's gliding highlight behind the active row (<c>HighlightFill</c>, <c>RadiusControl</c>).
    /// </summary>
    public static void PaintGlidingHighlight(
        DrawingContext dc,
        Rect highlightRect,
        float radius,
        float opacity,
        Color fill)
    {
        if (opacity <= 0.002f || highlightRect.Width <= 0.5f || highlightRect.Height <= 0.5f)
        {
            return;
        }
        float clampedR = MathF.Min(radius, MathF.Min(highlightRect.Width, highlightRect.Height) * 0.5f);
        var color = ArcSpecialParts.WithAlpha(fill, fill.A * Math.Clamp(opacity, 0f, 1f));
        dc.FillRoundRect(new RoundRect(highlightRect, clampedR), color);
    }

    /// <summary>
    /// Paints the composer radio group's gliding pill thumb (<c>SurfaceRaised</c>, 1 px <c>Border</c>, <c>ShadowResting</c>).
    /// </summary>
    public static void PaintChoicesThumb(
        DrawingContext dc,
        Rect thumbRect,
        Color fill,
        Color border,
        bool isDark)
    {
        if (thumbRect.Width <= 1f || thumbRect.Height <= 1f)
        {
            return;
        }
        float r = thumbRect.Height * 0.5f;
        var shape = new RoundRect(thumbRect, r);
        var shadow = isDark
            ? new BoxShadow(0f, 1f, 2f, 0f, new Color(0f, 0f, 0f, 0.18f))
            : new BoxShadow(0f, 1f, 2f, 0f, new Color(0f, 0f, 0f, 0.04f));
        dc.DrawBoxShadow(shape, shadow);
        dc.FillRoundRect(shape, fill);

        var inner = thumbRect.Inflate(-0.5f);
        if (inner.Width > 0f && inner.Height > 0f)
        {
            dc.StrokeRoundRect(new RoundRect(inner, MathF.Max(0f, r - 0.5f)), border, new Stroke(1f));
        }
    }

    /// <summary>Paints the 14 × 14 busy spinner inside the submit button.</summary>
    public static void PaintSubmitSpinner(
        DrawingContext dc,
        Rect box,
        double angleRad,
        Color color)
    {
        float size = MathF.Min(box.Width, box.Height);
        if (size <= 2f || color.A <= 0.002f)
        {
            return;
        }
        float cx = box.X + box.Width * 0.5f;
        float cy = box.Y + box.Height * 0.5f;
        float radius = size * 0.5f - 1.4f;
        var stroke = new Stroke(1.75f, StrokeCap.Round, StrokeJoin.Round);

        // Subtle track ring
        ArcSpecialParts.StrokeCircle(dc, cx, cy, radius, ArcSpecialParts.WithAlpha(color, color.A * 0.24f), stroke);

        // Spinning 250-degree arc
        var arc = ArcSpecialParts.BuildArcPath(cx, cy, radius, angleRad, Math.PI * 1.4, segments: 32);
        dc.StrokePath(arc, color, stroke);
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    private static float Distance(Point a, Point b)
    {
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}
