using System;
using System.Collections.Concurrent;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Resolved optical material tokens for <see cref="GlassMenu"/> matching <c>GlassPaneToken</c>,
/// <c>GlassMenuToken</c>, <c>GlassMenuItemToken</c>, and <c>GlassMenuSeparatorToken</c>:
/// backdrop blur, neutral translucent surface tint, higher-opacity <c>NoBackdrop</c> fallback tint,
/// opaque <c>ReduceTransparency</c> surface, top-down glaze, pointer specular sheen, directional 1px rim,
/// floating shadow, and the gliding highlight pill fill &amp; inner pointer glow.
/// </summary>
internal readonly record struct GlassMenuMaterial(
    float BlurRadius,
    float SheenRadius,
    float GlowRadius,
    Color Tint,
    Color FallbackTint,
    Color SolidFill,
    Color SolidStroke,
    Color EdgeLight,
    Color EdgeShade,
    Color Glaze,
    Color Sheen,
    Color LensFill,
    Color SolidHighlightFill)
{
    public const float DefaultBlurRadius = 22f;
    public const float DefaultSheenRadius = 180f;
    public const float DefaultGlowRadius = 90f;
    public const float MenuPadding = 6f;
    public const float DefaultMinWidth = 220f;
    public const float ItemHeight = 36f;
    public const float ItemPaddingX = 10f;
    public const float IconSize = 16f;
    public const float SeparatorMarginX = 10f;
    public const float SeparatorMarginY = 5f;
    public const float SeparatorLineThickness = 1f;
    public const float SeparatorHeight = SeparatorMarginY * 2f + SeparatorLineThickness;
    public const float HeaderHeight = 26f;
    public const float DefaultAnchorGap = 8f;

    // Asymmetric bleed around the DrawingSurface so ShadowFloating (0 22px 55px) never clips.
    public const float BleedLeft = 56f;
    public const float BleedTop = 36f;
    public const float BleedRight = 56f;
    public const float BleedBottom = 76f;

    public static GlassMenuMaterial Resolve(ArcDesignTokens tokens, float blurRadius)
    {
        bool dark = tokens.IsDark;
        Color white = new(1f, 1f, 1f, 1f);
        float safeBlur = float.IsFinite(blurRadius) ? MathF.Max(0f, blurRadius) : DefaultBlurRadius;
        return new GlassMenuMaterial(
            BlurRadius: safeBlur,
            SheenRadius: DefaultSheenRadius,
            GlowRadius: DefaultGlowRadius,
            Tint: ArcSpecialParts.WithAlpha(tokens.Surface, dark ? 0.52f : 0.46f),
            FallbackTint: ArcSpecialParts.WithAlpha(tokens.Surface, dark ? 0.86f : 0.84f),
            SolidFill: tokens.SurfaceRaised,
            SolidStroke: tokens.Border,
            EdgeLight: ArcSpecialParts.WithAlpha(white, dark ? 66f / 255f : 230f / 255f),
            EdgeShade: ArcSpecialParts.WithAlpha(dark ? tokens.Background : tokens.Foreground, dark ? 0.50f : 0.10f),
            Glaze: ArcSpecialParts.WithAlpha(white, dark ? 18f / 255f : 82f / 255f),
            Sheen: ArcSpecialParts.WithAlpha(white, dark ? 34f / 255f : 120f / 255f),
            LensFill: ArcSpecialParts.WithAlpha(white, dark ? 30f / 255f : 150f / 255f),
            SolidHighlightFill: tokens.SurfaceMuted);
    }

    /// <summary>
    /// Resolves the menu outer corner radius: 20px (<c>RadiusStep20</c>) in standard density, scaled
    /// proportionally with <see cref="ArcDesignTokens.RadiusPanel"/> so compact/sharp themes remain coherent.
    /// </summary>
    public static float ResolveOuterRadius(ArcDesignTokens tokens, double? overrideRadius)
    {
        if (overrideRadius is { } custom && double.IsFinite(custom))
        {
            return (float)Math.Max(0.0, custom);
        }
        if (tokens.RadiusPanel <= 0.01)
        {
            return 0f;
        }
        float scaled = (float)Math.Round(20.0 * (tokens.RadiusPanel / 26.0));
        return MathF.Max(0f, scaled);
    }
}

/// <summary>
/// High-fidelity optical renderer for <see cref="GlassMenu"/>:
/// paints real compositor backdrop blur (<see cref="DrawingContext.DrawBackdrop"/>), floating shadow,
/// glass pane tint/glaze/sheen/1px specular rim, and the spring-gliding glass highlight pill with its
/// horizontal pointer-tracked radial glow in a single zero-rebuild pass.
/// </summary>
internal static class GlassMenuOptics
{
    private static readonly ConcurrentDictionary<int, Filter> s_backdropFilterCache = new();

    internal static void PaintMenu(
        DrawingContext dc,
        Rect menuRect,
        float outerRadius,
        float blurRadius,
        bool frosted,
        bool isSolid,
        Point sheenLocalPos,
        float sheenAlpha,
        float sheenIntensity,
        float highlightY,
        float highlightH,
        float highlightOpacity,
        float glowLocalX,
        float glowAlpha,
        ArcDesignTokens tokens)
    {
        if (menuRect.Width <= 1f || menuRect.Height <= 1f)
        {
            return;
        }

        var material = GlassMenuMaterial.Resolve(tokens, blurRadius);
        float radius = MathF.Min(MathF.Max(0f, outerRadius), MathF.Min(menuRect.Width, menuRect.Height) * 0.5f);
        var shape = new RoundRect(menuRect, radius);

        // 1. Frost: compositor backdrop blur BEFORE shadow so the blur never reads the menu's own drop shadow.
        if (frosted && !isSolid && material.BlurRadius > 0.01f)
        {
            dc.DrawBackdrop(shape, GetBackdropFilter(material.BlurRadius), 1f);
        }

        // 2. Floating outer shadow (ShadowFloating: painted outside the shape only).
        DrawFloatingShadow(dc, shape, tokens.IsDark);

        // 3. Pane surface: opaque fallback under ReduceTransparency, else glass tint + glaze + sheen + 1px rim.
        PaintPaneSurface(dc, menuRect, shape, radius, frosted, isSolid, sheenLocalPos, sheenAlpha, sheenIntensity, material);

        // 4. Spring-gliding highlight pill with inner pointer-tracked horizontal radial glow.
        PaintHighlightPill(
            dc,
            menuRect,
            radius,
            isSolid,
            highlightY,
            highlightH,
            highlightOpacity,
            glowLocalX,
            glowAlpha,
            material);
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
        in GlassMenuMaterial material)
    {
        const float edgeWidth = 1f;
        var inner = new RoundRect(rect.Inflate(-edgeWidth * 0.5f), MathF.Max(0f, radius - edgeWidth * 0.5f));

        if (isSolid)
        {
            dc.FillRoundRect(shape, material.SolidFill);
            dc.StrokeRoundRect(inner, material.SolidStroke, new Stroke(edgeWidth));
            return;
        }

        // Neutral glass tint (frosted) or higher-opacity fallback tint (NoBackdrop)
        dc.FillRoundRect(shape, frosted ? material.Tint : material.FallbackTint);

        float effectiveAlpha = Math.Clamp(sheenAlpha * sheenIntensity, 0f, 1f);
        float sheenRadius = MathF.Max(1f, material.SheenRadius);
        float sx = rect.Left + Math.Clamp(sheenLocalPos.X, 0f, rect.Width);
        float sy = rect.Top + Math.Clamp(sheenLocalPos.Y, 0f, rect.Height);

        dc.Save();
        dc.ClipRoundRect(shape);

        // Top-down optical glaze: min(h, max(24, h * 0.6))
        float glazeH = MathF.Min(rect.Height, MathF.Max(24f, rect.Height * 0.6f));
        var glazeBrush = new LinearGradientBrush(
            new Point(rect.Center.X, rect.Top),
            new Point(rect.Center.X, rect.Top + glazeH),
            [
                new GradientStop(0f, material.Glaze),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(material.Glaze, 0f)),
            ]);
        dc.FillRect(new Rect(rect.Left, rect.Top, rect.Width, glazeH), new Paint(glazeBrush));

        // Pointer-driven radial specular sheen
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

        // Directional 1px specular rim bevel (bright top-left -> 35% at 0.45 -> faint shade bottom-right)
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

        // Localized brighter edge highlight near the pointer (reach = sheenRadius * 0.8, opacity = alpha * 0.8)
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

    private static void PaintHighlightPill(
        DrawingContext dc,
        Rect menuRect,
        float outerRadius,
        bool isSolid,
        float highlightY,
        float highlightH,
        float highlightOpacity,
        float glowLocalX,
        float glowAlpha,
        in GlassMenuMaterial material)
    {
        float opacity = Math.Clamp(highlightOpacity, 0f, 1f);
        if (opacity <= 0.001f || highlightH <= 1f)
        {
            return;
        }

        float pad = GlassMenuMaterial.MenuPadding;
        float pillW = menuRect.Width - pad * 2f;
        if (pillW <= 1f)
        {
            return;
        }

        var pillRect = new Rect(menuRect.Left + pad, menuRect.Top + highlightY, pillW, highlightH);
        float concentricRadius = MathF.Max(0f, outerRadius - pad);
        float maxRadius = MathF.Min(pillRect.Width, pillRect.Height) * 0.5f;
        float pillRadius = MathF.Min(concentricRadius, maxRadius);
        var pillShape = new RoundRect(pillRect, pillRadius);

        Color baseFill = isSolid ? material.SolidHighlightFill : material.LensFill;
        dc.FillRoundRect(pillShape, ArcSpecialParts.WithAlpha(baseFill, baseFill.A * opacity));

        // Soft inner pointer glow following the pointer along the active row (Full motion & non-solid only)
        if (!isSolid && glowAlpha > 0.002f)
        {
            float effGlow = Math.Clamp(glowAlpha * opacity, 0f, 1f);
            float r = MathF.Max(1f, material.GlowRadius);
            float gx = Math.Clamp(menuRect.Left + glowLocalX, pillRect.Left, pillRect.Right);
            float gy = pillRect.Center.Y;

            dc.Save();
            dc.ClipRoundRect(pillShape);
            var glowBrush = new RadialGradientBrush(
                new Point(gx, gy),
                r,
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(material.Sheen, material.Sheen.A * effGlow)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(material.Sheen, 0f)),
                ]);
            dc.FillCircle(new Point(gx, gy), r, new Paint(glowBrush));
            dc.Restore();
        }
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
