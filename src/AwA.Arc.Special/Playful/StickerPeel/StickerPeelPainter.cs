using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// High-fidelity vector &amp; lighting painter for <see cref="StickerPeel"/> underlay (screen-downward contact/lift
/// shadow clipped to the stuck side + keyboard focus ring) and overlay (glossy vinyl fold sheen, downward flap cast
/// shadows, matte/silver-white paper adhesive backing with bend shading, and optional subtle translucent face bleed).
/// Matches official <c>TKCode.Arc.StickerPeelPaper</c> and <c>StickerPeelToken</c>.
/// </summary>
internal static class StickerPeelPainter
{
    public const float Bleed = 64f;
    public const float DieCutPadding = 6f;
    public const float RoundedRadius = 14f;
    public const float DefaultMinHeight = 280f;

    private static readonly float[] s_flapShadowOffsets = [0.7f, 1.6f, 2.8f, 4.3f, 6.2f, 8.6f];
    private static readonly float[] s_flapShadowAlphasLight = [0.12f, 0.10f, 0.08f, 0.06f, 0.04f, 0.025f];
    private static readonly float[] s_flapShadowAlphasDark = [0.20f, 0.16f, 0.12f, 0.09f, 0.06f, 0.035f];

    public static Color DieCutColor(bool isDark)
        => isDark ? Color.FromRgb(0xF3, 0xF1, 0xEC) : Color.White;

    public static Color BackingColor(bool isDark)
        => isDark ? Color.FromRgb(0xD4, 0xD0, 0xC7) : Color.FromRgb(0xEF, 0xEC, 0xE6);

    /// <summary>Paints the sticker underlay: screen-downward contact/lift drop shadow and keyboard focus ring, clipped to the stuck side when folded.</summary>
    public static void PaintUnderlay(
        DrawingContext dc,
        StickerPeelMotion motion,
        float width,
        float height,
        float outlineRadius,
        bool showFocusRing,
        ArcDesignTokens tokens)
    {
        if (width <= 1f || height <= 1f)
        {
            return;
        }

        bool dark = tokens.IsDark;
        float s = (float)Math.Clamp(motion.Shadow, 0.0, 1.0);
        // The shadow falls straight down on the screen whatever the sticker's angle.
        var down = StickerPeelGeometry.Rotate(new StickerVec2(0.0, 1.0 + 9.0 * s), -motion.Rotation);
        float blur = 3f + 19f * s;
        float alpha = dark
            ? (54f + 54f * s) / 255f
            : (40f + 40f * s) / 255f;

        var rect = new Rect(0f, 0f, width, height);
        var shadow = new BoxShadow((float)down.X, (float)down.Y, blur, 0f, new Color(0f, 0f, 0f, alpha));

        dc.Save();
        dc.Translate(Bleed, Bleed);

        if (motion.HasFold)
        {
            dc.ClipPath(BuildStuckSidePath(motion, width, height));
        }

        dc.DrawBoxShadow(new RoundRect(rect, outlineRadius), shadow);

        if (showFocusRing)
        {
            dc.StrokeRoundRect(
                new RoundRect(rect.Inflate(4f), outlineRadius + 4f),
                tokens.FocusRing,
                new Stroke(2f));
        }

        dc.Restore();
    }

    /// <summary>
    /// Paints the sticker overlay when folded: glossy vinyl sheen sweeping across the stuck face near the fold crease,
    /// soft downward flap cast shadows, and the mirrored paper/adhesive flap with bend shading and subtle specular rim.
    /// </summary>
    public static void PaintOverlay(
        DrawingContext dc,
        StickerPeelMotion motion,
        float width,
        float height,
        Bitmap? faceSnapshot,
        ArcDesignTokens tokens)
    {
        var flapPoints = motion.FlapPoints;
        if (!motion.HasFold || flapPoints.Length < 3 || width <= 1f || height <= 1f)
        {
            return;
        }

        bool dark = tokens.IsDark;
        var t = motion.FoldTangent;
        var n = motion.FoldNormal;
        var m = motion.FoldOrigin;
        var foldFrame = new Matrix3x2(
            (float)t.X, (float)t.Y,
            (float)n.X, (float)n.Y,
            (float)m.X, (float)m.Y);

        float peelStrength = (float)Math.Clamp(motion.Fold.Length / 26.0, 0.25, 1.0);

        dc.Save();
        dc.Translate(Bleed, Bleed);

        var flapPath = BuildPolygonPath(flapPoints);
        float maxFlapY = 12f;
        for (int i = 0; i < flapPoints.Length; i++)
        {
            float py = (float)flapPoints[i].Y;
            if (py > maxFlapY)
            {
                maxFlapY = py;
            }
        }

        // 1. Glossy vinyl specular sheen sweeping across the exposed stuck face near the peel bend
        var outline = motion.Outline;
        if (outline.Length >= 3)
        {
            var outlinePath = BuildPolygonPath(outline);
            float span = (float)(width + height) + 32f;
            float faceSheenStart = MathF.Max(0f, maxFlapY * 0.55f);
            float faceSheenLen = MathF.Max(26f, MathF.Min(width + height, 44f));

            dc.Save();
            dc.ClipPath(outlinePath);
            dc.Transform(foldFrame);

            // Soft glossy reflection across the laminated stuck face where vinyl tension catches light
            var sheenRect = new Rect(-span, faceSheenStart, span * 2f, faceSheenLen);
            var sheenGrad = CreateLinearGradient(
                new Point(0f, faceSheenStart),
                new Point(0f, faceSheenStart + faceSheenLen),
                [
                    new GradientStop(0.00f, new Color(1f, 1f, 1f, 0f)),
                    new GradientStop(0.32f, new Color(1f, 1f, 1f, (dark ? 0.18f : 0.26f) * peelStrength)),
                    new GradientStop(0.62f, new Color(1f, 1f, 1f, (dark ? 0.08f : 0.12f) * peelStrength)),
                    new GradientStop(1.00f, new Color(1f, 1f, 1f, 0f)),
                ]);
            dc.FillRect(sheenRect, new Paint(sheenGrad));
            dc.Restore();
        }

        // 2. Canonical fold frame for the mirrored flap & its downward cast shadows
        var down = StickerPeelGeometry.Rotate(new StickerVec2(0.0, 1.0), -motion.Rotation);
        float dx = (float)StickerPeelGeometry.Dot(down, t);
        float dy = (float)StickerPeelGeometry.Dot(down, n);
        float[] alphas = dark ? s_flapShadowAlphasDark : s_flapShadowAlphasLight;

        dc.Save();
        dc.Transform(foldFrame);

        // Soft layered downward cast shadows (always falling straight down on screen regardless of sticker rotation)
        for (int i = s_flapShadowOffsets.Length - 1; i >= 0; i--)
        {
            float k = s_flapShadowOffsets[i] * (0.55f + 0.45f * peelStrength);
            dc.Save();
            dc.Translate(dx * k, dy * k);
            dc.FillPath(flapPath, new Color(0f, 0f, 0f, alphas[i] * (0.65f + 0.35f * peelStrength)));
            dc.Restore();
        }

        // Matte silver-white paper/adhesive backing with crease trough shade and cylindrical curl highlight crest
        Color backing = BackingColor(dark);
        float shadeFactor = dark ? 0.70f : 0.76f;
        Color bendShade = new(backing.R * shadeFactor, backing.G * shadeFactor, backing.B * shadeFactor, backing.A);
        Color curlCrest = ArcSpecialParts.LerpColor(backing, Color.White, dark ? 0.44f : 0.78f);
        float gradLen = MathF.Max(24f, MathF.Min(maxFlapY, 92f));
        float crestStop = Math.Clamp(7.5f / gradLen, 0.10f, 0.34f);
        float settleStop = Math.Clamp(22f / gradLen, crestStop + 0.18f, 0.88f);

        var paperGrad = CreateLinearGradient(
            new Point(0f, 0f),
            new Point(0f, gradLen),
            [
                new GradientStop(0.00f, bendShade),
                new GradientStop(crestStop, curlCrest),
                new GradientStop(settleStop, backing),
                new GradientStop(1.00f, ArcSpecialParts.LerpColor(backing, bendShade, 0.10f)),
            ]);
        dc.FillPath(flapPath, new Paint(paperGrad));

        // Optional ultra-subtle mirrored face bleed-through (real translucent vinyl-paper underside when snapshot available)
        if (faceSnapshot is not null && !faceSnapshot.Size.IsEmpty)
        {
            dc.Save();
            dc.ClipPath(flapPath);
            var mirrorToCanonical = new Matrix3x2(
                (float)t.X, (float)(-n.X),
                (float)t.Y, (float)(-n.Y),
                (float)(-(m.X * t.X + m.Y * t.Y)),
                (float)(m.X * n.X + m.Y * n.Y));
            dc.Transform(mirrorToCanonical);
            dc.DrawImage(faceSnapshot, new Rect(0f, 0f, width, height), ImageSampling.Linear, opacity: 0.09f);
            dc.Restore();
        }

        // Glossy vinyl specular reflection band along the curved fold crest
        float curlBand = MathF.Min(maxFlapY, 18f);
        if (curlBand > 2f)
        {
            float span = (float)(width + height) + 32f;
            dc.Save();
            dc.ClipPath(flapPath);
            var curlSheen = CreateLinearGradient(
                new Point(0f, 0f),
                new Point(0f, curlBand),
                [
                    new GradientStop(0.00f, new Color(0f, 0f, 0f, (dark ? 0.24f : 0.15f) * peelStrength)),
                    new GradientStop(0.24f, new Color(1f, 1f, 1f, (dark ? 0.38f : 0.58f) * peelStrength)),
                    new GradientStop(0.58f, new Color(1f, 1f, 1f, (dark ? 0.10f : 0.18f) * peelStrength)),
                    new GradientStop(1.00f, new Color(1f, 1f, 1f, 0f)),
                ]);
            dc.FillRect(new Rect(-span, 0f, span * 2f, curlBand), new Paint(curlSheen));
            dc.Restore();
        }

        // Crisp die-cut rim edge: subtle contrast hairline + bright inner specular bevel for clean separation on light & dark
        Color edgeHairline = dark
            ? new Color(0f, 0f, 0f, 0.24f)
            : new Color(0f, 0f, 0f, 0.13f);
        dc.StrokePath(flapPath, edgeHairline, new Stroke(0.9f));

        dc.Save();
        dc.ClipPath(flapPath);
        Color innerRim = dark
            ? new Color(1f, 1f, 1f, 0.34f)
            : new Color(1f, 1f, 1f, 0.72f);
        dc.StrokePath(flapPath, innerRim, new Stroke(1.25f));
        dc.Restore();

        dc.Restore();
        dc.Restore();
    }

    private static VectorPath BuildStuckSidePath(StickerPeelMotion motion, float width, float height)
    {
        var m = motion.FoldOrigin;
        var t = motion.FoldTangent;
        var n = motion.FoldNormal;
        double l = 4.0 * (width + height) + 200.0;
        var pb = new PathBuilder();
        pb.MoveTo((float)(m.X + t.X * l), (float)(m.Y + t.Y * l));
        pb.LineTo((float)(m.X - t.X * l), (float)(m.Y - t.Y * l));
        pb.LineTo((float)(m.X - t.X * l + n.X * l), (float)(m.Y - t.Y * l + n.Y * l));
        pb.LineTo((float)(m.X + t.X * l + n.X * l), (float)(m.Y + t.Y * l + n.Y * l));
        pb.Close();
        return pb.ToPath();
    }

    private static LinearGradientBrush CreateLinearGradient(Point start, Point end, ReadOnlySpan<GradientStop> stops)
        => new(start, end, ExpandStops16(stops));

    /// <summary>
    /// Expands a gradient stop list to 16 stops (preserving every original stop verbatim with exact premultiplied-alpha
    /// interpolation) so AwAUI's 16-slot pooled LUT array is always 100% populated.
    /// </summary>
    private static GradientStop[] ExpandStops16(ReadOnlySpan<GradientStop> stops)
    {
        const int TargetCount = 16;
        if (stops.Length == 0)
        {
            return [];
        }
        if (stops.Length >= TargetCount)
        {
            return stops.ToArray();
        }
        if (stops.Length == 1)
        {
            var single = new GradientStop[TargetCount];
            for (int i = 0; i < TargetCount; i++)
            {
                single[i] = new GradientStop(i / (float)(TargetCount - 1), stops[0].Color);
            }
            return single;
        }

        int intervals = stops.Length - 1;
        Span<int> counts = stackalloc int[intervals];
        counts.Fill(1);
        int totalSegments = intervals;
        while (totalSegments < TargetCount - 1)
        {
            int best = 0;
            float bestSpan = -1f;
            for (int i = 0; i < intervals; i++)
            {
                float span = MathF.Max(0f, stops[i + 1].Offset - stops[i].Offset) / counts[i];
                if (span > bestSpan)
                {
                    bestSpan = span;
                    best = i;
                }
            }
            counts[best]++;
            totalSegments++;
        }

        var result = new GradientStop[TargetCount];
        int dst = 0;
        result[dst++] = stops[0];
        for (int i = 0; i < intervals; i++)
        {
            var a = stops[i];
            var b = stops[i + 1];
            int segs = counts[i];
            for (int s = 1; s <= segs; s++)
            {
                if (s == segs)
                {
                    result[dst++] = b;
                }
                else
                {
                    float u = s / (float)segs;
                    float offset = a.Offset + (b.Offset - a.Offset) * u;
                    result[dst++] = new GradientStop(offset, LerpPremultiplied(a.Color, b.Color, u));
                }
            }
        }
        return result;
    }

    private static Color LerpPremultiplied(Color a, Color b, float u)
    {
        float oa = a.A + (b.A - a.A) * u;
        if (oa <= 1e-6f)
        {
            return new Color(0f, 0f, 0f, 0f);
        }
        float r = (a.R * a.A + (b.R * b.A - a.R * a.A) * u) / oa;
        float g = (a.G * a.A + (b.G * b.A - a.G * a.A) * u) / oa;
        float bl = (a.B * a.A + (b.B * b.A - a.B * a.A) * u) / oa;
        return new Color(Math.Clamp(r, 0f, 1f), Math.Clamp(g, 0f, 1f), Math.Clamp(bl, 0f, 1f), Math.Clamp(oa, 0f, 1f));
    }

    private static VectorPath BuildPolygonPath(ReadOnlySpan<StickerVec2> pts)
    {
        var pb = new PathBuilder();
        pb.MoveTo((float)pts[0].X, (float)pts[0].Y);
        for (int i = 1; i < pts.Length; i++)
        {
            pb.LineTo((float)pts[i].X, (float)pts[i].Y);
        }
        pb.Close();
        return pb.ToPath();
    }
}
