using System;
using System.Collections.Concurrent;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Resolved optical and geometric tokens for <see cref="GlassTabBar"/> matching <c>GlassPaneToken</c>,
/// <c>GlassTabBarToken</c>, and <c>GlassTabToken</c>: neutral translucent tint, NoBackdrop fallback tint,
/// ReduceTransparency opaque fill/stroke, top-down optical glaze, pointer specular sheen, directional 1px
/// edge bevel, and lifted selection lens fill/rim.
/// </summary>
internal readonly record struct GlassTabBarMaterial(
    float BlurRadius,
    float SheenRadius,
    Color Tint,
    Color FallbackTint,
    Color SolidFill,
    Color SolidStroke,
    Color EdgeLight,
    Color EdgeShade,
    Color Glaze,
    Color Sheen,
    Color LensFill,
    Color LensRim,
    Color LensSolidFill,
    Color LensSolidStroke)
{
    public const float DefaultBlurRadius = 22f;
    public const float DefaultSheenRadius = 180f;
    public const float DefaultBarInset = 5f;
    public const float DefaultLensSwell = 3f;
    public const float TabMinWidth = 64f;
    public const float TabHeight = 52f;
    public const float CompactTabHeight = 44f;
    public const float TabHorizontalPadding = 12f;
    public const float IconSize = 22f;
    public const float LabelGap = 2f;
    public const float LabelFontSize = 11f;
    public const float BadgeHeight = 16f;
    public const float BadgeDotSize = 8f;
    public const float BadgeFontSize = 10f;
    public const float SurfaceBleed = 56f;

    public static GlassTabBarMaterial Resolve(ArcDesignTokens tokens, float blurRadius)
    {
        bool dark = tokens.IsDark;
        Color white = new(1f, 1f, 1f, 1f);
        float safeBlur = float.IsFinite(blurRadius) ? MathF.Max(0f, blurRadius) : DefaultBlurRadius;

        return new GlassTabBarMaterial(
            BlurRadius: safeBlur,
            SheenRadius: DefaultSheenRadius,
            Tint: ArcSpecialParts.WithAlpha(tokens.Surface, dark ? 0.52f : 0.46f),
            FallbackTint: ArcSpecialParts.WithAlpha(tokens.Surface, dark ? 0.86f : 0.84f),
            SolidFill: tokens.SurfaceRaised,
            SolidStroke: tokens.Border,
            EdgeLight: ArcSpecialParts.WithAlpha(white, dark ? 66f / 255f : 230f / 255f),
            EdgeShade: ArcSpecialParts.WithAlpha(dark ? tokens.Background : tokens.Foreground, dark ? 0.50f : 0.10f),
            Glaze: ArcSpecialParts.WithAlpha(white, dark ? 18f / 255f : 82f / 255f),
            Sheen: ArcSpecialParts.WithAlpha(white, dark ? 34f / 255f : 120f / 255f),
            LensFill: ArcSpecialParts.WithAlpha(white, dark ? 30f / 255f : 150f / 255f),
            LensRim: ArcSpecialParts.WithAlpha(white, dark ? 72f / 255f : 255f / 255f),
            LensSolidFill: tokens.Surface,
            LensSolidStroke: tokens.BorderStrong);
    }
}

/// <summary>
/// High-fidelity optical renderer for <see cref="GlassTabBar"/>:
/// paints the floating frosted-glass pill (<see cref="DrawingContext.DrawBackdrop"/> + floating outer shadow +
/// neutral tint + top glaze + pointer sheen + directional 1px specular rim + localized rim glow) and the
/// lifted refractive active-tab selection lens capsule with press swell and vertical specular rim.
/// </summary>
internal static class GlassTabBarOptics
{
    private static readonly ConcurrentDictionary<int, Filter> s_backdropFilterCache = new();

    internal static void PaintBarAndLens(
        DrawingContext dc,
        Rect barRect,
        float blurRadius,
        bool frosted,
        bool isSolid,
        Point sheenLocalPos,
        float sheenAlpha,
        float sheenIntensity,
        bool hasLens,
        Rect lensRectBarLocal,
        float lensOpacity,
        float lensLift,
        float lensSwell,
        ArcDesignTokens tokens)
    {
        if (barRect.Width <= 1f || barRect.Height <= 1f)
        {
            return;
        }

        var material = GlassTabBarMaterial.Resolve(tokens, blurRadius);
        float barRadius = ClampPillRadius(barRect, (float)tokens.RadiusPill);
        var barShape = new RoundRect(barRect, barRadius);

        // 1. Frost: real compositor backdrop blur on the main surface BEFORE outer shadow so the shadow is never blurred into the glass.
        if (frosted && !isSolid && material.BlurRadius > 0.01f)
        {
            dc.DrawBackdrop(barShape, GetBackdropFilter(material.BlurRadius), 1f);
        }

        // 2. Floating outer shadow (hollowed outside barShape so it never darkens translucent glass).
        DrawFloatingShadow(dc, barShape, tokens.IsDark);

        // 3. Bar surface (opaque fallback or frosted/NoBackdrop gloss + directional 1px specular rim + pointer sheen).
        PaintPaneSurface(
            dc,
            barRect,
            barShape,
            barRadius,
            frosted,
            isSolid,
            sheenLocalPos,
            sheenAlpha,
            sheenIntensity,
            in material);

        // 4. Lifted active-tab glass lens capsule inside the bar.
        if (hasLens && lensOpacity > 0.001f && lensRectBarLocal.Width > 0.5f && lensRectBarLocal.Height > 0.5f)
        {
            float safeLift = Math.Clamp(lensLift, 0f, 1.5f);
            float safeSwell = float.IsFinite(lensSwell) ? MathF.Max(0f, lensSwell) : GlassTabBarMaterial.DefaultLensSwell;
            float grow = safeLift * safeSwell;

            var grownRect = new Rect(
                barRect.Left + lensRectBarLocal.Left - grow,
                barRect.Top + lensRectBarLocal.Top - grow,
                lensRectBarLocal.Width + grow * 2f,
                lensRectBarLocal.Height + grow * 2f);

            PaintLensCapsule(
                dc,
                grownRect,
                ClampPillRadius(grownRect, (float)tokens.RadiusPill),
                Math.Clamp(lensOpacity, 0f, 1f),
                safeLift,
                isSolid,
                tokens.IsDark,
                in material);
        }
    }

    private static void DrawFloatingShadow(DrawingContext dc, in RoundRect shape, bool isDark)
    {
        if (isDark)
        {
            // Mirrors ArcDesignTokens.ShadowFloating (dark): 0 22px 55px 0 rgba(0, 0, 0, 0.34)
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 22f, 55f, 0f, new Color(0f, 0f, 0f, 0.34f)));
        }
        else
        {
            // Mirrors ArcDesignTokens.ShadowFloating (light): 0 20px 48px 0 rgba(0, 0, 0, 0.11), 0 3px 10px 0 rgba(0, 0, 0, 0.04)
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 20f, 48f, 0f, new Color(0f, 0f, 0f, 0.11f)));
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 3f, 10f, 0f, new Color(0f, 0f, 0f, 0.04f)));
        }
    }

    private static void PaintPaneSurface(
        DrawingContext dc,
        Rect rect,
        in RoundRect shape,
        float radius,
        bool frosted,
        bool isSolid,
        Point sheenLocalPos,
        float sheenAlpha,
        float sheenIntensity,
        in GlassTabBarMaterial material)
    {
        const float edgeWidth = 1f;
        var inner = new RoundRect(rect.Inflate(-edgeWidth * 0.5f), MathF.Max(0f, radius - edgeWidth * 0.5f));

        if (isSolid)
        {
            dc.FillRoundRect(shape, material.SolidFill);
            dc.StrokeRoundRect(inner, material.SolidStroke, new Stroke(edgeWidth));
            return;
        }

        // 1. Neutral translucent tint (frosted) or higher-opacity fallback tint (NoBackdrop)
        dc.FillRoundRect(shape, frosted ? material.Tint : material.FallbackTint);

        float effectiveAlpha = Math.Clamp(sheenAlpha * sheenIntensity, 0f, 1f);
        float sheenRadius = MathF.Max(1f, material.SheenRadius);
        float sx = rect.Left + sheenLocalPos.X;
        float sy = rect.Top + sheenLocalPos.Y;

        dc.Save();
        dc.ClipRoundRect(shape);

        // 2. Top-down optical glaze fading down from upper edge (GlassPaneGloss: min(h, max(24, h * 0.6)))
        float glazeH = MathF.Min(rect.Height, MathF.Max(24f, rect.Height * 0.6f));
        var glazeBrush = new LinearGradientBrush(
            new Point(rect.Center.X, rect.Top),
            new Point(rect.Center.X, rect.Top + glazeH),
            [
                new GradientStop(0f, material.Glaze),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(material.Glaze, 0f)),
            ]);
        dc.FillRect(new Rect(rect.Left, rect.Top, rect.Width, glazeH), new Paint(glazeBrush));

        // 3. Pointer-driven radial specular sheen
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

        // 5. Localized brighter edge highlight near pointer (reach = sheenRadius * 0.8, opacity = alpha * 0.8)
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

    private static void PaintLensCapsule(
        DrawingContext dc,
        Rect rect,
        float radius,
        float opacity,
        float lift,
        bool isSolid,
        bool isDark,
        in GlassTabBarMaterial material)
    {
        var shape = new RoundRect(rect, radius);
        var inner = new RoundRect(rect.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f));

        bool pushedLayer = opacity < 0.999f;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions(opacity, BlendMode.SrcOver, rect.Inflate(16f)));
        }

        try
        {
            // Resting shadow (ShadowResting) that subtly deepens when the lens lifts during press/scrub
            float shadowY = 1f + lift * 3f;
            float shadowBlur = 2f + lift * 8f;
            float shadowAlpha = isDark ? (0.18f + lift * 0.12f) : (0.04f + lift * 0.05f);
            dc.DrawBoxShadow(shape, new BoxShadow(0f, shadowY, shadowBlur, 0f, new Color(0f, 0f, 0f, shadowAlpha)));

            if (isSolid)
            {
                dc.FillRoundRect(shape, material.LensSolidFill);
                dc.StrokeRoundRect(inner, material.LensSolidStroke, new Stroke(1f));
                return;
            }

            // Brighter refractive glass capsule fill (matches GlassLens.Fill)
            Color lensFill = lift > 0.01f
                ? ArcSpecialParts.WithAlpha(material.LensFill, MathF.Min(1f, material.LensFill.A * (1f + 0.14f * lift)))
                : material.LensFill;
            dc.FillRoundRect(shape, lensFill);

            // Subtle upper specular highlight inside the lens capsule for crisp glass convexity
            dc.Save();
            dc.ClipRoundRect(shape);
            float topHighlightH = rect.Height * 0.52f;
            Color white = new(1f, 1f, 1f, 1f);
            float sheenPeak = (isDark ? 0.09f : 0.24f) * (1f + 0.25f * lift);
            var lensGlaze = new LinearGradientBrush(
                new Point(rect.Center.X, rect.Top),
                new Point(rect.Center.X, rect.Top + topHighlightH),
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(white, sheenPeak)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(white, 0f)),
                ]);
            dc.FillRect(new Rect(rect.Left, rect.Top, rect.Width, topHighlightH), new Paint(lensGlaze));
            dc.Restore();

            // Vertical directional specular rim (GlassLens.EnsureBrushes: 1.0 @ 0 -> 0.25 @ 0.6 -> 0.50 @ 1.0)
            // Modulated by (0.75 + 0.25 * lift) so the rim brightens cleanly while pressed or dragged.
            float rimMod = Math.Clamp(0.75f + 0.25f * lift, 0f, 1f);
            Color rimTop = ArcSpecialParts.WithAlpha(material.LensRim, material.LensRim.A * rimMod);
            Color rimMid = ArcSpecialParts.WithAlpha(material.LensRim, material.LensRim.A * 0.25f * rimMod);
            Color rimBot = ArcSpecialParts.WithAlpha(material.LensRim, material.LensRim.A * 0.50f * rimMod);
            var rimBrush = new LinearGradientBrush(
                new Point(rect.Center.X, rect.Top),
                new Point(rect.Center.X, rect.Bottom),
                [
                    new GradientStop(0.0f, rimTop),
                    new GradientStop(0.6f, rimMid),
                    new GradientStop(1.0f, rimBot),
                ]);
            dc.StrokeRoundRect(inner, new Paint(rimBrush), new Stroke(1f));
        }
        finally
        {
            if (pushedLayer)
            {
                dc.PopLayer();
            }
        }
    }

    private static float ClampPillRadius(Rect rect, float radiusPill)
    {
        float maxR = MathF.Min(rect.Width, rect.Height) * 0.5f;
        float safePill = float.IsFinite(radiusPill) ? MathF.Max(0f, radiusPill) : maxR;
        return MathF.Min(safePill, maxR);
    }

    private static Filter GetBackdropFilter(float blurRadius)
    {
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
}
