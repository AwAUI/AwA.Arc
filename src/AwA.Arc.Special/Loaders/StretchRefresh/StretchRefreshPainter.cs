using System;
using System.Numerics;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

internal enum StretchRefreshHeaderIconKind
{
    Idle,
    Done,
    Failed,
}

/// <summary>
/// Pure <see cref="DrawingContext"/> painters for <see cref="StretchRefresh"/>:
/// the 72×3 pill stretch meter, the 16 px spinning/morphing header glyph, the 14 px stroke-drawn result mark,
/// seeded OKLCH avatars, seeded 4:3 landscape photos, and 20 px activity tone glyphs.
/// </summary>
internal static class StretchRefreshPainter
{
    private static readonly (float X, float Y)[] s_avatarGlowCentres =
    [
        (0.25f, 0.30f),
        (0.80f, 0.35f),
        (0.45f, 0.85f),
    ];

    public static double Hue(int seed, int k)
        => ((seed * 83.0) + k * (95 + (seed % 4) * 20) + 3600.0) % 360.0;

    public static Color Tint(int seed, int k, double l = 0.78, double c = 0.16, double alpha = 1.0)
        => Oklch.ToColor(l, c, Hue(seed, k), alpha);

    /// <summary>
    /// Draws the official 72 × 3 pill stretch meter: scaled track pill clipping a centred fill bar (with pull→armed ink blend)
    /// and a 40% running segment oscillating across [0, 1.5] segment widths.
    /// </summary>
    public static void DrawMeter(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        double trackScale,
        double trackOpacity,
        double fillScale,
        double fillOpacity,
        double armedMix,
        double runPosition,
        double runOpacity,
        double runPulse)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 0f || h <= 0f || trackOpacity <= 0.001)
        {
            return;
        }

        float meterW = MathF.Min(w, (float)StretchRefreshMath.MeterWidth);
        float meterH = MathF.Min(h, (float)StretchRefreshMath.MeterThickness);
        float ox = (w - meterW) * 0.5f;
        float oy = (h - meterH) * 0.5f;
        float radius = meterH * 0.5f;
        float scale = (float)Math.Max(0.0, trackScale);
        float tOp = (float)Math.Clamp(trackOpacity, 0.0, 1.0);

        bool pushedLayer = tOp < 0.999f;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions(tOp));
        }

        dc.Save();
        dc.Translate(ox, oy);
        if (MathF.Abs(scale - 1f) > 0.0005f)
        {
            dc.Transform(Matrix3x2.CreateScale(scale, 1f, new Vector2(meterW * 0.5f, meterH * 0.5f)));
        }

        var trackRect = new Rect(0f, 0f, meterW, meterH);
        var shape = new RoundRect(trackRect, radius);
        dc.FillRoundRect(shape, tokens.Border);

        dc.Save();
        dc.ClipRoundRect(shape);

        if (fillOpacity > 0.001 && fillScale > 0.0)
        {
            float fw = meterW * (float)Math.Clamp(fillScale, 0.0, 1.0);
            var fillBase = ArcSpecialParts.LerpColor(tokens.TextMuted, tokens.Foreground, (float)Math.Clamp(armedMix, 0.0, 1.0));
            var fillColor = ArcSpecialParts.WithAlpha(fillBase, fillBase.A * (float)Math.Clamp(fillOpacity, 0.0, 1.0));
            dc.FillRoundRect(new RoundRect(new Rect((meterW - fw) * 0.5f, 0f, fw, meterH), radius), fillColor);
        }

        double effectiveRunOp = Math.Clamp(runOpacity * runPulse, 0.0, 1.0);
        if (effectiveRunOp > 0.001)
        {
            float rw = meterW * (float)StretchRefreshMath.RunWidth;
            float rx = (float)runPosition * rw;
            var runColor = ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * (float)effectiveRunOp);
            dc.FillRoundRect(new RoundRect(new Rect(rx, 0f, rw, meterH), radius), runColor);
        }

        dc.Restore();
        dc.Restore();

        if (pushedLayer)
        {
            dc.PopLayer();
        }
    }

    /// <summary>
    /// Draws the 16 px header button glyph (RotateCw spinning, Check, or X) with smooth scale/blur/fade icon swaps.
    /// </summary>
    public static void DrawHeaderIcon(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        bool hovered,
        bool busy,
        StretchRefreshHeaderIconKind currentKind,
        double spinAngleDeg,
        double spinOpacity,
        double currentFade,
        double currentScale,
        double currentBlur,
        StretchRefreshHeaderIconKind? leavingKind,
        double leavingFade,
        double leavingScale,
        double leavingBlur)
    {
        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        const float glyphSize = 16f;

        if (leavingKind is { } oldKind && leavingFade > 0.005)
        {
            DrawHeaderIconSingle(dc, cx, cy, glyphSize, tokens, hovered, busy, oldKind, spinAngleDeg,
                leavingFade, leavingScale, leavingBlur);
        }

        double effOpacity = currentKind == StretchRefreshHeaderIconKind.Idle
            ? currentFade * spinOpacity
            : currentFade;

        if (effOpacity > 0.005)
        {
            DrawHeaderIconSingle(dc, cx, cy, glyphSize, tokens, hovered, busy, currentKind, spinAngleDeg,
                effOpacity, currentScale, currentBlur);
        }
    }

    private static void DrawHeaderIconSingle(
        DrawingContext dc,
        float cx,
        float cy,
        float glyphSize,
        ArcDesignTokens tokens,
        bool hovered,
        bool busy,
        StretchRefreshHeaderIconKind kind,
        double spinAngleDeg,
        double opacity,
        double scale,
        double blur)
    {
        float op = (float)Math.Clamp(opacity, 0.0, 1.0);
        float sc = (float)Math.Max(0.01, scale);
        float bl = (float)Math.Max(0.0, blur);

        bool useLayer = op < 0.999f || bl > 0.05f;
        if (useLayer)
        {
            Filter? filter = bl > 0.05f ? new Filter(FilterOperation.Blur(bl)) : null;
            dc.PushLayer(new LayerOptions(op, BlendMode.SrcOver, bounds: null, filter: filter));
        }

        dc.Save();
        if (MathF.Abs(sc - 1f) > 0.001f)
        {
            dc.Transform(Matrix3x2.CreateScale(sc, sc, new Vector2(cx, cy)));
        }

        if (kind == StretchRefreshHeaderIconKind.Idle)
        {
            if (Math.Abs(spinAngleDeg) > 0.01)
            {
                float rad = (float)(spinAngleDeg * Math.PI / 180.0);
                dc.Transform(Matrix3x2.CreateRotation(rad, new Vector2(cx, cy)));
            }
            var ink = hovered && !busy ? tokens.Foreground : tokens.TextSecondary;
            DrawRotateCw(dc, cx - glyphSize * 0.5f, cy - glyphSize * 0.5f, glyphSize, ink, 2.0f);
        }
        else if (kind == StretchRefreshHeaderIconKind.Done)
        {
            var ink = StretchRefreshMath.SuccessColor(tokens.IsDark);
            DrawCheck(dc, cx - glyphSize * 0.5f, cy - glyphSize * 0.5f, glyphSize, ink, 2.2f, 1.0);
        }
        else
        {
            var ink = StretchRefreshMath.DangerColor(tokens.IsDark);
            DrawCross(dc, cx - glyphSize * 0.5f, cy - glyphSize * 0.5f, glyphSize, ink, 2.2f, 1.0);
        }

        dc.Restore();
        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    /// <summary>
    /// Draws the 14 px status mark (Check or X) in the well next to the result text, with progressive stroke draw,
    /// scale spring, opacity fade, and blur.
    /// </summary>
    public static void DrawStatusMark(
        DrawingContext dc,
        Rect bounds,
        bool isDark,
        bool failed,
        double fade,
        double scale,
        double blur,
        double strokeProgress)
    {
        float op = (float)Math.Clamp(fade, 0.0, 1.0);
        if (op <= 0.005f || strokeProgress <= 0.005)
        {
            return;
        }

        float size = MathF.Min(bounds.Width, bounds.Height);
        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        float sc = (float)Math.Max(0.01, scale);
        float bl = (float)Math.Max(0.0, blur);

        bool useLayer = op < 0.999f || bl > 0.05f;
        if (useLayer)
        {
            Filter? filter = bl > 0.05f ? new Filter(FilterOperation.Blur(bl)) : null;
            dc.PushLayer(new LayerOptions(op, BlendMode.SrcOver, bounds: null, filter: filter));
        }

        dc.Save();
        if (MathF.Abs(sc - 1f) > 0.001f)
        {
            dc.Transform(Matrix3x2.CreateScale(sc, sc, new Vector2(cx, cy)));
        }

        var ink = failed ? StretchRefreshMath.DangerColor(isDark) : StretchRefreshMath.SuccessColor(isDark);
        if (failed)
        {
            DrawCross(dc, cx - size * 0.5f, cy - size * 0.5f, size, ink, 2.4f, strokeProgress);
        }
        else
        {
            DrawCheck(dc, cx - size * 0.5f, cy - size * 0.5f, size, ink, 2.4f, strokeProgress);
        }

        dc.Restore();
        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    /// <summary>
    /// Draws the 32 px seeded OKLCH avatar disc (1:1 port of official StretchRefreshAvatar):
    /// diagonal base blend + 3 soft overlapping radial glow ellipses.
    /// </summary>
    public static void DrawAvatar(DrawingContext dc, Rect bounds, int seed)
    {
        float size = MathF.Min(bounds.Width, bounds.Height);
        if (size <= 0f)
        {
            return;
        }

        var rect = new Rect((bounds.Width - size) * 0.5f, (bounds.Height - size) * 0.5f, size, size);
        var clip = VectorPath.FromEllipse(rect);

        dc.Save();
        dc.ClipPath(clip);

        var baseBrush = new LinearGradientBrush(
            new Point(rect.Left, rect.Top),
            new Point(rect.Right, rect.Bottom),
            [
                new GradientStop(0f, Tint(seed, 0, 0.80, 0.14)),
                new GradientStop(1f, Tint(seed, 3, 0.72, 0.17)),
            ]);
        dc.FillRect(rect, new Paint(baseBrush));

        float r = size * 0.6f;
        for (int i = 0; i < s_avatarGlowCentres.Length; i++)
        {
            int idx = ((i + seed) % s_avatarGlowCentres.Length + s_avatarGlowCentres.Length) % s_avatarGlowCentres.Length;
            var (rx, ry) = s_avatarGlowCentres[idx];
            var center = new Point(rect.Left + rect.Width * rx, rect.Top + rect.Height * ry);
            var col = Tint(seed, i + 1, 0.76, 0.19);
            var glow = new RadialGradientBrush(
                center,
                r,
                [
                    new GradientStop(0f, col),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(col, 0f)),
                ]);
            dc.FillRect(rect, new Paint(glow));
        }

        dc.Restore();
    }

    /// <summary>
    /// Draws the 4:3 seeded OKLCH landscape photo attachment (1:1 port of official StretchRefreshPhoto):
    /// sky gradient, low sun, two mountain ridges, lake band, 12 px rounded corners, and 1 px inner 8% foreground outline.
    /// </summary>
    public static void DrawPhoto(DrawingContext dc, Rect bounds, int seed, Color outlineForeground, float corner = 12f)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 0f || h <= 0f)
        {
            return;
        }

        var rect = new Rect(0f, 0f, w, h);
        var shape = new RoundRect(rect, corner);

        dc.Save();
        dc.ClipRoundRect(shape);

        var sky = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(0f, h),
            [
                new GradientStop(0f, Tint(seed, 0, 0.82, 0.08)),
                new GradientStop(0.7f, Tint(seed, 1, 0.90, 0.06)),
                new GradientStop(1f, Tint(seed, 1, 0.90, 0.06)),
            ]);
        dc.FillRect(rect, new Paint(sky));

        float sunR = w * 0.08f;
        dc.FillCircle(new Point(w * 0.7f, h * 0.3f), sunR, Tint(seed, 2, 0.93, 0.09));

        float shift = (seed % 5) / 10f;
        var farPath = BuildRidgePath(w, h, 0.52f,
            [0.18f + shift / 3f, 0.42f, 0.66f - shift / 4f, 0.86f],
            [0.30f, 0.44f, 0.34f, 0.47f]);
        dc.FillPath(farPath, Tint(seed, 3, 0.62, 0.07));

        var nearPath = BuildRidgePath(w, h, 0.72f,
            [0.08f, 0.34f + shift / 4f, 0.58f, 0.90f - shift / 5f],
            [0.58f, 0.50f, 0.62f, 0.55f]);
        dc.FillPath(nearPath, Tint(seed, 3, 0.44, 0.06));

        dc.FillRect(new Rect(0f, h * 0.84f, w, h * 0.16f), Tint(seed, 0, 0.70, 0.07));

        dc.Restore();

        var outlineColor = ArcSpecialParts.WithAlpha(outlineForeground, 0.08f);
        var innerRect = new Rect(0.5f, 0.5f, MathF.Max(0f, w - 1f), MathF.Max(0f, h - 1f));
        dc.StrokeRoundRect(new RoundRect(innerRect, MathF.Max(0f, corner - 0.5f)), outlineColor, new Stroke(1f));
    }

    /// <summary>
    /// Draws the 20 px activity row status glyph centered in the 32 × 32 lead slot (stroke 1.75 px).
    /// </summary>
    public static void DrawToneGlyph(DrawingContext dc, Rect bounds, StretchRefreshActivityTone tone, ArcDesignTokens tokens)
    {
        const float glyphSize = 20f;
        const float strokeW = 1.75f;
        float ox = (bounds.Width - glyphSize) * 0.5f;
        float oy = (bounds.Height - glyphSize) * 0.5f;

        switch (tone)
        {
            case StretchRefreshActivityTone.Success:
                DrawCircleCheck(dc, ox, oy, glyphSize, StretchRefreshMath.SuccessColor(tokens.IsDark), strokeW);
                break;
            case StretchRefreshActivityTone.Danger:
                DrawCircleX(dc, ox, oy, glyphSize, StretchRefreshMath.DangerColor(tokens.IsDark), strokeW);
                break;
            case StretchRefreshActivityTone.Neutral:
                DrawReceipt(dc, ox, oy, glyphSize, tokens.TextSecondary, strokeW);
                break;
        }
    }

    private static VectorPath BuildRidgePath(float w, float h, float baseY, ReadOnlySpan<float> xs, ReadOnlySpan<float> ys)
    {
        var pb = new PathBuilder();
        pb.MoveTo(0f, h * baseY);
        for (int i = 0; i < xs.Length; i++)
        {
            pb.LineTo(w * xs[i], h * ys[i]);
        }
        pb.LineTo(w, h * baseY);
        pb.LineTo(w, h);
        pb.LineTo(0f, h);
        pb.Close();
        return pb.ToPath();
    }

    /// <summary>Lucide rotate-cw (24×24): M21 12a9 9 0 1 1-9-9c2.52 0 4.93 1 6.74 2.74L21 8 M21 3v5h-5.</summary>
    private static void DrawRotateCw(DrawingContext dc, float ox, float oy, float size, Color color, float strokeWidth)
    {
        float s = size / 24f;
        var stroke = new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round);

        // 270° clockwise arc from (21,12) around (12,12) r=9 to (12,3), then cubic to (18.74, 5.74) -> line to (21,8)
        var pb = new PathBuilder();
        float cx = ox + 12f * s;
        float cy = oy + 12f * s;
        float r = 9f * s;
        const int arcSteps = 32;
        for (int i = 0; i <= arcSteps; i++)
        {
            double a = (i / (double)arcSteps) * (Math.PI * 1.5); // 0 -> 270° clockwise (in y-down screen coords)
            float x = cx + (float)Math.Cos(a) * r;
            float y = cy + (float)Math.Sin(a) * r;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        // c2.52 0 4.93 1 6.74 2.74 from (12,3)
        pb.CubicTo(
            new Point(ox + 14.52f * s, oy + 3f * s),
            new Point(ox + 16.93f * s, oy + 4f * s),
            new Point(ox + 18.74f * s, oy + 5.74f * s));
        pb.LineTo(ox + 21f * s, oy + 8f * s);
        dc.StrokePath(pb.ToPath(), color, stroke);

        // Arrowhead: M21 3v5h-5
        var arrow = new PathBuilder();
        arrow.MoveTo(ox + 21f * s, oy + 3f * s);
        arrow.LineTo(ox + 21f * s, oy + 8f * s);
        arrow.LineTo(ox + 16f * s, oy + 8f * s);
        dc.StrokePath(arrow.ToPath(), color, stroke);
    }

    /// <summary>Lucide check (24×24): M4 12 L9 17 L20 6 (drawn left-to-right for natural stroke-draw progress).</summary>
    private static void DrawCheck(DrawingContext dc, float ox, float oy, float size, Color color, float strokeWidth, double progress)
    {
        double p = Math.Clamp(progress, 0.0, 1.0);
        if (p <= 0.001) return;

        float s = size / 24f;
        var p0 = new Point(ox + 4f * s, oy + 12f * s);
        var p1 = new Point(ox + 9f * s, oy + 17f * s);
        var p2 = new Point(ox + 20f * s, oy + 6f * s);

        double len1 = Math.Sqrt(5.0 * 5.0 + 5.0 * 5.0);
        double len2 = Math.Sqrt(11.0 * 11.0 + 11.0 * 11.0);
        double total = len1 + len2;
        double target = p * total;

        var pb = new PathBuilder();
        pb.MoveTo(p0);
        if (target <= len1)
        {
            float t = (float)(target / len1);
            pb.LineTo(new Point(p0.X + (p1.X - p0.X) * t, p0.Y + (p1.Y - p0.Y) * t));
        }
        else
        {
            pb.LineTo(p1);
            float t = (float)Math.Clamp((target - len1) / len2, 0.0, 1.0);
            pb.LineTo(new Point(p1.X + (p2.X - p1.X) * t, p1.Y + (p2.Y - p1.Y) * t));
        }

        dc.StrokePath(pb.ToPath(), color, new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round));
    }

    /// <summary>Lucide x (24×24): M18 6 6 18 M6 6 18 18.</summary>
    private static void DrawCross(DrawingContext dc, float ox, float oy, float size, Color color, float strokeWidth, double progress)
    {
        double p = Math.Clamp(progress, 0.0, 1.0);
        if (p <= 0.001) return;

        float s = size / 24f;
        var stroke = new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round);

        float t1 = (float)Math.Clamp(p * 2.0, 0.0, 1.0);
        var a0 = new Point(ox + 18f * s, oy + 6f * s);
        var a1 = new Point(ox + 6f * s, oy + 18f * s);
        var pb1 = new PathBuilder();
        pb1.MoveTo(a0);
        pb1.LineTo(new Point(a0.X + (a1.X - a0.X) * t1, a0.Y + (a1.Y - a0.Y) * t1));
        dc.StrokePath(pb1.ToPath(), color, stroke);

        if (p > 0.5)
        {
            float t2 = (float)Math.Clamp((p - 0.5) * 2.0, 0.0, 1.0);
            var b0 = new Point(ox + 6f * s, oy + 6f * s);
            var b1 = new Point(ox + 18f * s, oy + 18f * s);
            var pb2 = new PathBuilder();
            pb2.MoveTo(b0);
            pb2.LineTo(new Point(b0.X + (b1.X - b0.X) * t2, b0.Y + (b1.Y - b0.Y) * t2));
            dc.StrokePath(pb2.ToPath(), color, stroke);
        }
    }

    /// <summary>Lucide circle-check (24×24): circle(12,12,r=10) + M8 12 L10.5 14.5 L16 9.</summary>
    private static void DrawCircleCheck(DrawingContext dc, float ox, float oy, float size, Color color, float strokeWidth)
    {
        float s = size / 24f;
        var stroke = new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round);
        ArcSpecialParts.StrokeCircle(dc, ox + 12f * s, oy + 12f * s, 10f * s, color, stroke);

        var pb = new PathBuilder();
        pb.MoveTo(ox + 8f * s, oy + 12f * s);
        pb.LineTo(ox + 10.5f * s, oy + 14.5f * s);
        pb.LineTo(ox + 16f * s, oy + 9f * s);
        dc.StrokePath(pb.ToPath(), color, stroke);
    }

    /// <summary>Lucide circle-x (24×24): circle(12,12,r=10) + M15 9 9 15 M9 9 15 15.</summary>
    private static void DrawCircleX(DrawingContext dc, float ox, float oy, float size, Color color, float strokeWidth)
    {
        float s = size / 24f;
        var stroke = new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round);
        ArcSpecialParts.StrokeCircle(dc, ox + 12f * s, oy + 12f * s, 10f * s, color, stroke);

        var pb1 = new PathBuilder();
        pb1.MoveTo(ox + 15f * s, oy + 9f * s);
        pb1.LineTo(ox + 9f * s, oy + 15f * s);
        dc.StrokePath(pb1.ToPath(), color, stroke);

        var pb2 = new PathBuilder();
        pb2.MoveTo(ox + 9f * s, oy + 9f * s);
        pb2.LineTo(ox + 15f * s, oy + 15f * s);
        dc.StrokePath(pb2.ToPath(), color, stroke);
    }

    /// <summary>
    /// Lucide receipt (24×24): M4 2v20l2-1 2 1 2-1 2 1 2-1 2 1 2-1 2 1V2l-2 1-2-1-2 1-2-1-2 1-2-1-2 1Z
    /// M16 8h-6a2 2 0 1 0 0 4h4a2 2 0 1 1 0 4H8 M12 17.5v-11.
    /// </summary>
    private static void DrawReceipt(DrawingContext dc, float ox, float oy, float size, Color color, float strokeWidth)
    {
        float s = size / 24f;
        var stroke = new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round);

        // Serrated receipt paper outline
        var outline = new PathBuilder();
        outline.MoveTo(ox + 4f * s, oy + 2f * s);
        outline.LineTo(ox + 4f * s, oy + 22f * s);
        outline.LineTo(ox + 6f * s, oy + 21f * s);
        outline.LineTo(ox + 8f * s, oy + 22f * s);
        outline.LineTo(ox + 10f * s, oy + 21f * s);
        outline.LineTo(ox + 12f * s, oy + 22f * s);
        outline.LineTo(ox + 14f * s, oy + 21f * s);
        outline.LineTo(ox + 16f * s, oy + 22f * s);
        outline.LineTo(ox + 18f * s, oy + 21f * s);
        outline.LineTo(ox + 20f * s, oy + 22f * s);
        outline.LineTo(ox + 20f * s, oy + 2f * s);
        outline.LineTo(ox + 18f * s, oy + 3f * s);
        outline.LineTo(ox + 16f * s, oy + 2f * s);
        outline.LineTo(ox + 14f * s, oy + 3f * s);
        outline.LineTo(ox + 12f * s, oy + 2f * s);
        outline.LineTo(ox + 10f * s, oy + 3f * s);
        outline.LineTo(ox + 8f * s, oy + 2f * s);
        outline.LineTo(ox + 6f * s, oy + 3f * s);
        outline.Close();
        dc.StrokePath(outline.ToPath(), color, stroke);

        // Dollar S curve: M16 8 H10, semicircular arc left around (10,10) r=2 to (10,12), H14, semicircular arc right around (14,14) r=2 to (14,16), H8
        var dollar = new PathBuilder();
        dollar.MoveTo(ox + 16f * s, oy + 8f * s);
        dollar.LineTo(ox + 10f * s, oy + 8f * s);
        const int halfArc = 10;
        for (int i = 1; i <= halfArc; i++)
        {
            // From top (-pi/2) counter-clockwise via left (-pi) to bottom (-3pi/2)
            double a = -Math.PI * 0.5 - (i / (double)halfArc) * Math.PI;
            dollar.LineTo(ox + (10f + 2f * (float)Math.Cos(a)) * s, oy + (10f + 2f * (float)Math.Sin(a)) * s);
        }
        dollar.LineTo(ox + 14f * s, oy + 12f * s);
        for (int i = 1; i <= halfArc; i++)
        {
            // From top (-pi/2) clockwise via right (0) to bottom (+pi/2)
            double a = -Math.PI * 0.5 + (i / (double)halfArc) * Math.PI;
            dollar.LineTo(ox + (14f + 2f * (float)Math.Cos(a)) * s, oy + (14f + 2f * (float)Math.Sin(a)) * s);
        }
        dollar.LineTo(ox + 8f * s, oy + 16f * s);
        dc.StrokePath(dollar.ToPath(), color, stroke);

        // Vertical bar: M12 17.5 V6.5
        var bar = new PathBuilder();
        bar.MoveTo(ox + 12f * s, oy + 17.5f * s);
        bar.LineTo(ox + 12f * s, oy + 6.5f * s);
        dc.StrokePath(bar.ToPath(), color, stroke);
    }
}
