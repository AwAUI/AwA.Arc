using System;
using System.Collections.Concurrent;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Resolved optical tokens for <see cref="GlassCard"/> matching <c>GlassPaneToken</c> and <c>GlassCardToken</c>:
/// neutral surface tint, fallback tint (without backdrop blur), opaque solid fallback (reduced transparency),
/// top-down optical glaze, pointer specular sheen, directional 1px edge light/shade, and outer shadow.
/// </summary>
internal readonly record struct GlassCardMaterial(
    float BlurRadius,
    float SheenRadius,
    Color Tint,
    Color FallbackTint,
    Color SolidFill,
    Color SolidStroke,
    Color EdgeLight,
    Color EdgeShade,
    Color Glaze,
    Color Sheen)
{
    public const float DefaultBlurRadius = 22f;
    public const float DefaultSheenRadius = 180f;
    public const float DefaultCardPadding = 24f;
    public const float DefaultTiltDepth = 1200f;
    public const float SurfaceBleed = 32f;
    public const float ShadowBleed = 26f;

    public static GlassCardMaterial Resolve(ArcDesignTokens tokens, float blurRadius)
    {
        bool dark = tokens.IsDark;
        Color white = new(1f, 1f, 1f, 1f);
        float safeBlur = float.IsFinite(blurRadius) ? MathF.Max(0f, blurRadius) : DefaultBlurRadius;
        return new GlassCardMaterial(
            BlurRadius: safeBlur,
            SheenRadius: DefaultSheenRadius,
            Tint: ArcSpecialParts.WithAlpha(tokens.Surface, dark ? 0.52f : 0.46f),
            FallbackTint: ArcSpecialParts.WithAlpha(tokens.Surface, dark ? 0.86f : 0.84f),
            SolidFill: tokens.SurfaceRaised,
            SolidStroke: tokens.Border,
            EdgeLight: ArcSpecialParts.WithAlpha(white, dark ? 66f / 255f : 230f / 255f),
            EdgeShade: ArcSpecialParts.WithAlpha(dark ? tokens.Background : tokens.Foreground, dark ? 0.50f : 0.10f),
            Glaze: ArcSpecialParts.WithAlpha(white, dark ? 18f / 255f : 82f / 255f),
            Sheen: ArcSpecialParts.WithAlpha(white, dark ? 34f / 255f : 120f / 255f));
    }
}

/// <summary>
/// High-fidelity optical renderer for <see cref="GlassCard"/>.
/// Supports true compositor backdrop blur (<see cref="DrawingContext.DrawBackdrop"/>) in both flat and
/// 3D perspective-tilted states (by clipping the main-surface backdrop pass to the exact perspective-projected
/// rounded silhouette before compositing the perspective-tilted gloss layer on top).
/// </summary>
internal static class GlassCardOptics
{
    private const int CornerArcSegments = 8;
    private static readonly ConcurrentDictionary<int, Filter> s_backdropFilterCache = new();

    /// <summary>
    /// Computes the exact CSS-matching 4×4 perspective tilt matrix around <paramref name="cardRect"/>'s center
    /// corresponding to <c>transform: perspective(depth) rotateY(angleY deg) rotateX(angleX deg)</c>.
    /// </summary>
    internal static Matrix4x4 BuildTiltMatrix(Rect cardRect, float angleYDeg, float angleXDeg, float depth)
    {
        float cx = cardRect.Center.X;
        float cy = cardRect.Center.Y;
        float d = float.IsFinite(depth) && depth >= 1f ? depth : GlassCardMaterial.DefaultTiltDepth;
        const float degToRad = MathF.PI / 180f;

        var persp = Matrix4x4.Identity;
        persp.M34 = -1f / d;

        return Matrix4x4.CreateTranslation(-cx, -cy, 0f)
             * Matrix4x4.CreateRotationX(angleXDeg * degToRad)
             * Matrix4x4.CreateRotationY(angleYDeg * degToRad)
             * persp
             * Matrix4x4.CreateTranslation(cx, cy, 0f);
    }

    /// <summary>
    /// Projects a rounded rectangle's boundary through <paramref name="transform"/> to produce an exact
    /// screen-space <see cref="VectorPath"/> and its conservative bounding rectangle for backdrop clipping.
    /// </summary>
    internal static VectorPath BuildProjectedRoundRect(
        Rect rect,
        float radius,
        in Matrix4x4 transform,
        out Rect projectedBounds)
    {
        float r = MathF.Min(MathF.Max(0f, radius), MathF.Min(rect.Width, rect.Height) * 0.5f);
        float left = rect.Left;
        float top = rect.Top;
        float right = rect.Right;
        float bottom = rect.Bottom;

        float minX = float.PositiveInfinity;
        float minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float maxY = float.NegativeInfinity;

        Matrix4x4 matrix = transform;
        var pb = new PathBuilder();
        bool started = false;

        void AddPoint(float lx, float ly)
        {
            ProjectPoint(lx, ly, in matrix, out float sx, out float sy);
            if (sx < minX) minX = sx;
            if (sy < minY) minY = sy;
            if (sx > maxX) maxX = sx;
            if (sy > maxY) maxY = sy;

            if (!started)
            {
                pb.MoveTo(sx, sy);
                started = true;
            }
            else
            {
                pb.LineTo(sx, sy);
            }
        }

        void AddCornerArc(float arcCx, float arcCy, float startAngle, float endAngle)
        {
            if (r <= 0.1f)
            {
                AddPoint(arcCx, arcCy);
                return;
            }
            for (int i = 0; i <= CornerArcSegments; i++)
            {
                float a = startAngle + (endAngle - startAngle) * (i / (float)CornerArcSegments);
                AddPoint(arcCx + MathF.Cos(a) * r, arcCy + MathF.Sin(a) * r);
            }
        }

        // Clockwise: Top-Left -> Top-Right -> Bottom-Right -> Bottom-Left
        AddCornerArc(left + r, top + r, MathF.PI, MathF.PI * 1.5f);
        AddCornerArc(right - r, top + r, MathF.PI * 1.5f, MathF.PI * 2.0f);
        AddCornerArc(right - r, bottom - r, 0f, MathF.PI * 0.5f);
        AddCornerArc(left + r, bottom - r, MathF.PI * 0.5f, MathF.PI);
        pb.Close();

        projectedBounds = started && float.IsFinite(minX) && float.IsFinite(maxX)
            ? Rect.FromLTRB(minX, minY, maxX, maxY)
            : rect;
        return pb.ToPath();
    }

    internal static void PaintCard(
        DrawingContext dc,
        Rect cardRect,
        float radius,
        float blurRadius,
        bool frosted,
        bool isSolid,
        float leanXDeg,
        float leanYDeg,
        float tiltDepth,
        Point sheenNorm,
        float sheenAlpha,
        float sheenIntensity,
        ArcDesignTokens tokens)
    {
        if (cardRect.Width <= 1f || cardRect.Height <= 1f)
        {
            return;
        }

        float clampedRadius = MathF.Min(MathF.Max(0f, radius), MathF.Min(cardRect.Width, cardRect.Height) * 0.5f);
        var material = GlassCardMaterial.Resolve(tokens, blurRadius);
        var shape = new RoundRect(cardRect, clampedRadius);
        bool hasLean = MathF.Abs(leanXDeg) >= 0.001f || MathF.Abs(leanYDeg) >= 0.001f;

        if (!hasLean)
        {
            // 1. Frost: real compositor backdrop blur on the main surface before shadow so shadow is never blurred into the glass.
            if (frosted && !isSolid && material.BlurRadius > 0.01f)
            {
                dc.DrawBackdrop(shape, GetBackdropFilter(material.BlurRadius), 1f);
            }

            // 2. Outer shadow (hollowed inside shape so it never darkens translucent glass).
            DrawRaisedShadow(dc, shape, tokens.IsDark);

            // 3. Surface gloss or opaque solid fallback.
            PaintSurfaceLayer(dc, cardRect, shape, clampedRadius, frosted, isSolid, sheenNorm, sheenAlpha, sheenIntensity, material);
            return;
        }

        // 3D perspective-tilted path:
        // AwAUI's PushPerspectiveLayer isolates children into a fresh offscreen surface, so DrawBackdrop
        // inside PushPerspectiveLayer cannot see the background behind the card. We clip the main-surface
        // DrawBackdrop to the exact perspective-projected rounded silhouette FIRST, then composite the
        // perspective-tilted outer shadow + glass gloss layer directly over it!
        var tiltMatrix = BuildTiltMatrix(cardRect, leanXDeg, leanYDeg, tiltDepth);

        if (frosted && !isSolid && material.BlurRadius > 0.01f)
        {
            var projectedPath = BuildProjectedRoundRect(cardRect, clampedRadius, in tiltMatrix, out var projectedBounds);
            if (!projectedBounds.IsEmpty)
            {
                dc.Save();
                dc.ClipPath(projectedPath, antiAlias: true);
                dc.DrawBackdrop(new RoundRect(projectedBounds, 0f), GetBackdropFilter(material.BlurRadius), 1f);
                dc.Restore();
            }
        }

        var perspectiveBounds = cardRect.Inflate(GlassCardMaterial.ShadowBleed);
        dc.PushPerspectiveLayer(in tiltMatrix, new LayerOptions(1f, BlendMode.SrcOver, perspectiveBounds), backfaceHidden: false);
        try
        {
            DrawRaisedShadow(dc, shape, tokens.IsDark);
            PaintSurfaceLayer(dc, cardRect, shape, clampedRadius, frosted, isSolid, sheenNorm, sheenAlpha, sheenIntensity, material);
        }
        finally
        {
            dc.PopLayer();
        }
    }

    private static void DrawRaisedShadow(DrawingContext dc, in RoundRect shape, bool isDark)
    {
        if (isDark)
        {
            // Mirrors ArcDesignTokens.ShadowRaised (dark): 0 8px 22px 0 rgba(0, 0, 0, 0.22)
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 8f, 22f, 0f, new Color(0f, 0f, 0f, 0.22f)));
        }
        else
        {
            // Mirrors ArcDesignTokens.ShadowRaised (light): 0 6px 18px 0 rgba(0, 0, 0, 0.07), 0 1px 3px 0 rgba(0, 0, 0, 0.04)
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 6f, 18f, 0f, new Color(0f, 0f, 0f, 0.07f)));
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 1f, 3f, 0f, new Color(0f, 0f, 0f, 0.04f)));
        }
    }

    private static void PaintSurfaceLayer(
        DrawingContext dc,
        Rect rect,
        in RoundRect shape,
        float radius,
        bool frosted,
        bool isSolid,
        Point sheenNorm,
        float sheenAlpha,
        float sheenIntensity,
        in GlassCardMaterial material)
    {
        const float edgeWidth = 1f;
        var inner = new RoundRect(rect.Inflate(-edgeWidth * 0.5f), MathF.Max(0f, radius - edgeWidth * 0.5f));

        if (isSolid)
        {
            dc.FillRoundRect(shape, material.SolidFill);
            dc.StrokeRoundRect(inner, material.SolidStroke, new Stroke(edgeWidth));
            return;
        }

        // 1. Neutral glass tint (frosted) or higher-opacity fallback tint (NoBackdrop)
        dc.FillRoundRect(shape, frosted ? material.Tint : material.FallbackTint);

        float effectiveAlpha = Math.Clamp(sheenAlpha * sheenIntensity, 0f, 1f);
        float sheenRadius = MathF.Max(1f, material.SheenRadius);
        float sx = rect.Left + Math.Clamp(sheenNorm.X, 0f, 1f) * rect.Width;
        float sy = rect.Top + Math.Clamp(sheenNorm.Y, 0f, 1f) * rect.Height;

        dc.Save();
        dc.ClipRoundRect(shape);

        // 2. Top-down optical glaze fading smoothly down from the upper edge (GlassPaneGloss: min(h, max(24, h * 0.6)))
        float glazeH = MathF.Min(rect.Height, MathF.Max(24f, rect.Height * 0.6f));
        var glazeBrush = new LinearGradientBrush(
            new Point(rect.Center.X, rect.Top),
            new Point(rect.Center.X, rect.Top + glazeH),
            [
                new GradientStop(0f, material.Glaze),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(material.Glaze, 0f)),
            ]);
        dc.FillRect(new Rect(rect.Left, rect.Top, rect.Width, glazeH), new Paint(glazeBrush));

        // 3. Pointer / tilt-driven radial specular sheen
        if (effectiveAlpha > 0.002f)
        {
            Color centerCol = ArcSpecialParts.WithAlpha(material.Sheen, material.Sheen.A * effectiveAlpha);
            Color midCol = ArcSpecialParts.WithAlpha(material.Sheen, material.Sheen.A * 0.4f * effectiveAlpha);
            Color outerCol = ArcSpecialParts.WithAlpha(material.Sheen, 0f);
            var sheenBrush = new RadialGradientBrush(
                new Point(sx, sy),
                sheenRadius,
                [
                    new GradientStop(0.00f, centerCol),
                    new GradientStop(0.45f, midCol),
                    new GradientStop(1.00f, outerCol),
                ]);
            dc.FillCircle(new Point(sx, sy), sheenRadius, new Paint(sheenBrush));
        }

        dc.Restore();

        // 4. Directional 1px specular rim bevel (bright top-left -> 35% at 0.45 -> faint shade bottom-right)
        Color edgeLight = material.EdgeLight;
        Color edgeMid = ArcSpecialParts.WithAlpha(edgeLight, edgeLight.A * 0.35f);
        var edgeBrush = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [
                new GradientStop(0.00f, edgeLight),
                new GradientStop(0.45f, edgeMid),
                new GradientStop(1.00f, material.EdgeShade),
            ]);
        dc.StrokeRoundRect(inner, new Paint(edgeBrush), new Stroke(edgeWidth));

        // 5. Localized brighter edge highlight near the pointer / tilt light (reach = sheenRadius * 0.8, opacity = alpha * 0.8)
        if (effectiveAlpha > 0.002f)
        {
            float reach = sheenRadius * 0.8f;
            Color pureLight = new(edgeLight.R, edgeLight.G, edgeLight.B, 1f);
            var glowBrush = new RadialGradientBrush(
                new Point(sx, sy),
                reach,
                [
                    new GradientStop(0.00f, ArcSpecialParts.WithAlpha(pureLight, effectiveAlpha * 0.80f)),
                    new GradientStop(0.50f, ArcSpecialParts.WithAlpha(pureLight, effectiveAlpha * 0.36f)),
                    new GradientStop(1.00f, ArcSpecialParts.WithAlpha(pureLight, 0f)),
                ]);
            dc.StrokeRoundRect(inner, new Paint(glowBrush), new Stroke(edgeWidth * 1.5f));
        }
    }

    private static Filter GetBackdropFilter(float blurRadius)
    {
        // Map GlassPaneToken BlurRadius (22px in Avalonia Skia radius -> Gaussian sigma ≈ radius * 0.58 + 0.5 ≈ 13.3px)
        // with subtle saturation boost so colorful backdrops refract richly without washing out.
        int key = Math.Clamp((int)MathF.Round(blurRadius * 10f), 1, 1000);
        return s_backdropFilterCache.GetOrAdd(key, static k =>
        {
            float r = k / 10f;
            float sigma = r * 0.57735f + 0.5f;
            return new Filter(
                FilterOperation.Blur(sigma),
                FilterOperation.Saturate(1.22f));
        });
    }

    private static void ProjectPoint(float x, float y, in Matrix4x4 m, out float sx, out float sy)
    {
        float px = x * m.M11 + y * m.M21 + m.M41;
        float py = x * m.M12 + y * m.M22 + m.M42;
        float pw = x * m.M14 + y * m.M24 + m.M44;
        float invW = 1f / MathF.Max(pw, 1e-4f);
        sx = px * invW;
        sy = py * invW;
    }
}
