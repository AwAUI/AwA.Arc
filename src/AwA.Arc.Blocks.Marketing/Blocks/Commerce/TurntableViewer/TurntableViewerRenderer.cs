using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Blocks;

/// <summary>
/// High-craft studio renderer for <see cref="TurntableViewer"/>:
/// renders the Halden One hand-blown glass speaker on a machined brushed-aluminium base at any continuous 360° angle
/// (with 48-frame fractional cross-blending, optional caller-supplied decoded <see cref="Bitmap"/> frame blending,
/// ghost-layer finish crossfade, true 3D cosine-projected micro-perforated grille, rear USB-C/power recess,
/// 3D coaxial woofer/waveguide/tweeter + internal wiring column, distinct Frosted / Clear / Smoked optics in both
/// Light and Dark themes) as well as custom self-drawn glass-pane-over-half-card material swatches.
/// </summary>
internal static class TurntableViewerRenderer
{
    private static readonly Stroke s_stroke1 = new(1f);

    private static readonly GradientStop[] s_metalStopsDark =
    [
        new(0.00f, Color.FromRgb(64, 68, 76)),
        new(0.11f, Color.FromRgb(142, 148, 158)),
        new(0.22f, Color.FromRgb(212, 217, 224)), // Key softbox anisotropic band
        new(0.32f, Color.FromRgb(158, 164, 174)),
        new(0.50f, Color.FromRgb(98, 103, 112)),
        new(0.70f, Color.FromRgb(56, 60, 68)),
        new(0.84f, Color.FromRgb(82, 87, 96)),
        new(0.93f, Color.FromRgb(126, 132, 142)), // Right studio fill rim
        new(1.00f, Color.FromRgb(62, 66, 74)),
    ];

    private static readonly GradientStop[] s_metalStopsLight =
    [
        new(0.00f, Color.FromRgb(126, 131, 139)),
        new(0.10f, Color.FromRgb(192, 197, 204)),
        new(0.22f, Color.FromRgb(246, 248, 251)), // Key softbox specular band
        new(0.33f, Color.FromRgb(210, 214, 221)),
        new(0.52f, Color.FromRgb(168, 173, 181)),
        new(0.72f, Color.FromRgb(120, 125, 134)),
        new(0.86f, Color.FromRgb(154, 159, 168)),
        new(0.94f, Color.FromRgb(198, 203, 210)), // Right bounce rim
        new(1.00f, Color.FromRgb(136, 141, 150)),
    ];

    private static readonly GradientStop[] s_backFrostedDark =
    [
        new(0.00f, Color.FromRgba(170, 180, 196, 52)),
        new(0.28f, Color.FromRgba(110, 118, 132, 42)),
        new(0.75f, Color.FromRgba(72, 78, 90, 48)),
        new(1.00f, Color.FromRgba(148, 158, 174, 58)),
    ];

    private static readonly GradientStop[] s_backFrostedLight =
    [
        new(0.00f, Color.FromRgba(236, 240, 246, 150)),
        new(0.32f, Color.FromRgba(214, 220, 230, 128)),
        new(0.76f, Color.FromRgba(196, 203, 214, 138)),
        new(1.00f, Color.FromRgba(232, 236, 244, 160)),
    ];

    private static readonly GradientStop[] s_backClearDark =
    [
        new(0.00f, Color.FromRgba(200, 214, 232, 34)),
        new(0.25f, Color.FromRgba(140, 156, 176, 14)),
        new(0.80f, Color.FromRgba(90, 104, 122, 16)),
        new(1.00f, Color.FromRgba(190, 208, 228, 36)),
    ];

    private static readonly GradientStop[] s_backClearLight =
    [
        new(0.00f, Color.FromRgba(170, 186, 206, 52)),
        new(0.22f, Color.FromRgba(220, 228, 240, 22)),
        new(0.78f, Color.FromRgba(175, 188, 206, 28)),
        new(1.00f, Color.FromRgba(136, 152, 174, 62)),
    ];

    private static readonly GradientStop[] s_backSmokedDark =
    [
        new(0.00f, Color.FromRgba(52, 56, 66, 188)),
        new(0.30f, Color.FromRgba(18, 20, 25, 178)),
        new(0.76f, Color.FromRgba(10, 11, 15, 198)),
        new(1.00f, Color.FromRgba(44, 48, 56, 192)),
    ];

    private static readonly GradientStop[] s_backSmokedLight =
    [
        new(0.00f, Color.FromRgba(62, 66, 76, 170)),
        new(0.30f, Color.FromRgba(34, 37, 44, 154)),
        new(0.76f, Color.FromRgba(22, 24, 30, 176)),
        new(1.00f, Color.FromRgba(54, 58, 66, 172)),
    ];

    [ThreadStatic] private static PathBuilder? t_scratchPath;
    [ThreadStatic] private static StaticSpeakerPaths? t_cachedPaths;

    private static PathBuilder ScratchPath
    {
        get
        {
            var pb = t_scratchPath ??= new PathBuilder();
            pb.Clear();
            return pb;
        }
    }

    private sealed class StaticSpeakerPaths
    {
        public Rect Bounds;
        public VectorPath CylinderBody = null!;
        public VectorPath BottomRim = null!;
        public VectorPath TopRim = null!;
        public VectorPath OuterDome = null!;
        public VectorPath InnerDome = null!;
        public VectorPath BaseCaustic = null!;
        public VectorPath LeftReflect = null!;
        public VectorPath RightReflect = null!;
        public VectorPath CrownArc = null!;
    }

    private static StaticSpeakerPaths GetOrBuildStaticPaths(
        Rect bounds,
        float cx,
        float baseTopY,
        float baseBottomY,
        float baseR,
        float domeTopY,
        float seatY,
        float domeR,
        float perspRy,
        float scale)
    {
        var cached = t_cachedPaths;
        if (cached is not null
            && cached.Bounds.Left == bounds.Left
            && cached.Bounds.Top == bounds.Top
            && cached.Bounds.Width == bounds.Width
            && cached.Bounds.Height == bounds.Height)
        {
            return cached;
        }

        var topRimPb = new PathBuilder();
        topRimPb.AddEllipse(new Rect(cx - baseR, baseTopY - perspRy, baseR * 2f, perspRy * 2f));

        var crownPb = new PathBuilder();
        crownPb.MoveTo(new Point(cx - domeR * 0.48f, domeTopY + 14f * scale));
        crownPb.CubicTo(
            new Point(cx - domeR * 0.22f, domeTopY + 3.5f * scale),
            new Point(cx + domeR * 0.16f, domeTopY + 3.5f * scale),
            new Point(cx + domeR * 0.36f, domeTopY + 11.5f * scale));

        cached = new StaticSpeakerPaths
        {
            Bounds = bounds,
            CylinderBody = BuildCylinderBodyPath(cx, baseTopY, baseBottomY, baseR, perspRy),
            BottomRim = BuildFrontEllipseArc(cx, baseBottomY - 1.5f * scale, baseR * 0.995f, perspRy * 0.99f),
            TopRim = topRimPb.ToPath(),
            OuterDome = BuildGlassDomePath(cx, domeTopY, seatY, domeR, perspRy * 0.92f),
            InnerDome = BuildGlassDomePath(cx, domeTopY + 3.2f * scale, seatY - 1.0f * scale, domeR - 3.2f * scale, perspRy * 0.87f),
            BaseCaustic = BuildFrontEllipseArc(cx, seatY - 1.5f * scale, domeR * 0.96f, perspRy * 0.86f),
            LeftReflect = BuildReflectionStripPath(cx, domeTopY, seatY, domeR, leftSide: true, scale),
            RightReflect = BuildReflectionStripPath(cx, domeTopY, seatY, domeR, leftSide: false, scale),
            CrownArc = crownPb.ToPath(),
        };
        t_cachedPaths = cached;
        return cached;
    }

    internal enum GlassFinishKind
    {
        Frosted,
        Clear,
        Smoked,
    }

    internal static GlassFinishKind ResolveFinishKind(string? materialId)
    {
        if (string.IsNullOrEmpty(materialId)) return GlassFinishKind.Frosted;
        if (materialId.Contains("clear", StringComparison.OrdinalIgnoreCase)) return GlassFinishKind.Clear;
        if (materialId.Contains("smoked", StringComparison.OrdinalIgnoreCase) ||
            materialId.Contains("smoke", StringComparison.OrdinalIgnoreCase) ||
            materialId.Contains("dark", StringComparison.OrdinalIgnoreCase) ||
            materialId.Contains("obsidian", StringComparison.OrdinalIgnoreCase))
        {
            return GlassFinishKind.Smoked;
        }
        return GlassFinishKind.Frosted;
    }

    /// <summary>
    /// Paints the complete turntable stage: card-matched backdrop, active material at <paramref name="currentView"/>
    /// (with continuous fractional blending between adjacent integer views), and an optional outgoing ghost material
    /// crossfading smoothly at the exact same angle.
    /// </summary>
    internal static void PaintStage(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        TurntableMaterial activeMaterial,
        double currentView,
        int frameCount,
        TurntableMaterial? ghostMaterial,
        double ghostView,
        float ghostOpacity)
    {
        if (bounds.Width < 8f || bounds.Height < 8f) return;

        // Clean card-surface studio backdrop (flattened onto card surface colour per theme)
        dc.FillRect(bounds, tokens.Surface);

        // Subtle studio radial vignette behind the sculpture to give spatial depth without seam edges
        PaintStudioBackdropVignette(dc, bounds, tokens.IsDark);

        // Render active material (real bitmaps if supplied, otherwise procedural 3D sculpture)
        PaintMaterialAtView(dc, bounds, tokens, activeMaterial, currentView, frameCount);

        // Ghost layer during material switch crossfade (frozen outgoing finish at the exact same angle)
        if (ghostMaterial is not null && ghostOpacity > 0.004f)
        {
            float alpha = Math.Clamp(ghostOpacity, 0f, 1f);
            dc.PushLayer(new LayerOptions(alpha, BlendMode.SrcOver, bounds));
            dc.FillRect(bounds, tokens.Surface);
            PaintStudioBackdropVignette(dc, bounds, tokens.IsDark);
            PaintMaterialAtView(dc, bounds, tokens, ghostMaterial, ghostView, frameCount);
            dc.PopLayer();
        }
    }

    /// <summary>
    /// Draws the self-drawn glass-pane-over-half-card material swatch (round sample):
    /// frosted blurs the vertical split seam, clear keeps the seam razor-sharp with specular glint,
    /// smoked tints both halves in rich neutral charcoal glass.
    /// </summary>
    internal static void PaintSwatch(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        TurntableMaterial material)
    {
        if (bounds.Width < 4f || bounds.Height < 4f) return;

        float size = MathF.Min(bounds.Width, bounds.Height);
        float cx = bounds.Left + bounds.Width * 0.5f;
        float cy = bounds.Top + bounds.Height * 0.5f;
        float r = size * 0.5f;
        var circleRect = new Rect(cx - r, cy - r, size, size);
        var clipRound = new RoundRect(circleRect, r);

        dc.Save();
        dc.ClipRoundRect(clipRound);

        // Support optional caller-supplied swatch bitmap
        var customBmp = tokens.IsDark ? material.Swatch?.DarkBitmap : material.Swatch?.LightBitmap;
        if (customBmp is { IsDisposed: false } bmp && bmp.Width > 0 && bmp.Height > 0)
        {
            dc.DrawImage(bmp, new Rect(0, 0, bmp.Width, bmp.Height), circleRect, ImageSampling.Linear, 1f);
            dc.Restore();
            dc.StrokeRoundRect(new RoundRect(circleRect.Inflate(-0.5f), MathF.Max(0f, r - 0.5f)),
                ArcColor.WithOpacity(tokens.Foreground, 0.14), s_stroke1);
            return;
        }

        var kind = ResolveFinishKind(material.Id);
        bool isDark = tokens.IsDark;

        // Half-card backdrop behind the glass sample (dark contrasting left half, bright right half)
        Color darkHalf = isDark ? Color.FromRgb(18, 20, 24) : Color.FromRgb(38, 41, 48);
        Color lightHalf = isDark ? Color.FromRgb(118, 124, 134) : Color.FromRgb(244, 246, 249);

        if (kind == GlassFinishKind.Frosted)
        {
            // Frosted glass blurs the vertical split seam across a wide soft horizontal gradient
            var blurBrush = new LinearGradientBrush(
                new Point(circleRect.Left, cy),
                new Point(circleRect.Right, cy),
                [
                    new GradientStop(0.00f, Color.Lerp(darkHalf, isDark ? Color.FromRgb(140, 148, 160) : Color.FromRgb(220, 224, 232), 0.38f)),
                    new GradientStop(0.28f, Color.Lerp(darkHalf, isDark ? Color.FromRgb(155, 164, 178) : Color.FromRgb(228, 232, 240), 0.48f)),
                    new GradientStop(0.50f, isDark ? Color.FromRgb(136, 144, 156) : Color.FromRgb(210, 215, 224)),
                    new GradientStop(0.72f, Color.Lerp(lightHalf, isDark ? Color.FromRgb(176, 184, 198) : Color.White, 0.42f)),
                    new GradientStop(1.00f, Color.Lerp(lightHalf, isDark ? Color.FromRgb(188, 196, 210) : Color.White, 0.52f)),
                ]);
            dc.FillRect(circleRect, new Paint(blurBrush));

            // Milky satin top-left sheen
            var satinSheen = new RadialGradientBrush(
                new Point(cx - r * 0.25f, cy - r * 0.30f),
                r * 1.15f,
                [
                    new GradientStop(0f, Color.FromRgba(255, 255, 255, isDark ? (byte)76 : (byte)128)),
                    new GradientStop(0.65f, Color.FromRgba(240, 244, 252, isDark ? (byte)28 : (byte)55)),
                    new GradientStop(1f, Color.FromRgba(220, 228, 240, 0)),
                ]);
            dc.FillRect(circleRect, new Paint(satinSheen));
        }
        else if (kind == GlassFinishKind.Clear)
        {
            // Clear glass keeps the vertical half-card split razor-sharp
            dc.FillRect(new Rect(circleRect.Left, circleRect.Top, size * 0.5f, size), darkHalf);
            dc.FillRect(new Rect(cx, circleRect.Top, size * 0.5f, size), lightHalf);

            // Crisp optical refraction glint right next to the seam + diagonal studio reflection
            dc.FillRect(new Rect(cx - 0.5f, circleRect.Top, 1.2f, size), Color.FromRgba(255, 255, 255, 145));
            var glint = new LinearGradientBrush(
                new Point(circleRect.Left + size * 0.14f, circleRect.Top),
                new Point(circleRect.Left + size * 0.56f, circleRect.Bottom),
                [
                    new GradientStop(0.00f, Color.FromRgba(255, 255, 255, 0)),
                    new GradientStop(0.32f, Color.FromRgba(255, 255, 255, 165)),
                    new GradientStop(0.50f, Color.FromRgba(255, 255, 255, 55)),
                    new GradientStop(1.00f, Color.FromRgba(255, 255, 255, 0)),
                ]);
            dc.FillRect(circleRect, new Paint(glint));
        }
        else
        {
            // Smoked glass: deep neutral charcoal tint over the half-card seam
            Color smokedLeft = isDark ? Color.FromRgb(14, 15, 19) : Color.FromRgb(26, 28, 34);
            Color smokedRight = isDark ? Color.FromRgb(48, 52, 60) : Color.FromRgb(82, 86, 96);
            dc.FillRect(new Rect(circleRect.Left, circleRect.Top, size * 0.5f, size), smokedLeft);
            dc.FillRect(new Rect(cx, circleRect.Top, size * 0.5f, size), smokedRight);

            // Subtle tinted glass depth + crisp silver rim highlight
            var smokeWash = new LinearGradientBrush(
                new Point(circleRect.Left, circleRect.Top),
                new Point(circleRect.Right, circleRect.Bottom),
                [
                    new GradientStop(0.0f, Color.FromRgba(255, 255, 255, 56)),
                    new GradientStop(0.35f, Color.FromRgba(28, 30, 36, 95)),
                    new GradientStop(1.0f, Color.FromRgba(10, 11, 14, 130)),
                ]);
            dc.FillRect(circleRect, new Paint(smokeWash));
        }

        // Subtle inner rim catch-light
        dc.StrokeRoundRect(
            new RoundRect(circleRect.Inflate(-1f), MathF.Max(0f, r - 1f)),
            Color.FromRgba(255, 255, 255, kind == GlassFinishKind.Clear ? (byte)135 : (byte)80),
            s_stroke1);

        dc.Restore();

        // Outer hairline ring matching Arc swatch border
        dc.StrokeRoundRect(
            new RoundRect(circleRect.Inflate(-0.5f), MathF.Max(0f, r - 0.5f)),
            ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.22 : 0.14),
            s_stroke1);
    }

    private static void PaintStudioBackdropVignette(DrawingContext dc, Rect bounds, bool isDark)
    {
        var center = new Point(bounds.Left + bounds.Width * 0.5f, bounds.Top + bounds.Height * 0.44f);
        float radius = MathF.Max(bounds.Width, bounds.Height) * 0.62f;
        ReadOnlySpan<GradientStop> glowStops = isDark
            ? [
                new GradientStop(0.0f, Color.FromRgba(255, 255, 255, 16)),
                new GradientStop(0.55f, Color.FromRgba(255, 255, 255, 4)),
                new GradientStop(1.0f, Color.FromRgba(0, 0, 0, 26)),
              ]
            : [
                new GradientStop(0.0f, Color.FromRgba(255, 255, 255, 28)),
                new GradientStop(0.60f, Color.FromRgba(200, 206, 216, 10)),
                new GradientStop(1.0f, Color.FromRgba(120, 130, 146, 18)),
              ];
        var studioGlow = new RadialGradientBrush(center, radius, glowStops);
        dc.FillRect(bounds, new Paint(studioGlow));
    }

    private static void PaintMaterialAtView(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        TurntableMaterial material,
        double view,
        int frameCount)
    {
        var (lowIdx, highIdx, highWeight) = TurntableViewerMath.DecomposeBlendedView(view, frameCount);

        // Path 1: Caller-supplied decoded Bitmap frames for the active theme
        var bitmaps = tokens.IsDark ? material.Frames?.DarkBitmaps : material.Frames?.LightBitmaps;
        if (bitmaps is { Count: > 0 })
        {
            int safeLow = Math.Clamp(lowIdx % bitmaps.Count, 0, bitmaps.Count - 1);
            int safeHigh = Math.Clamp(highIdx % bitmaps.Count, 0, bitmaps.Count - 1);
            var lowBmp = bitmaps[safeLow];
            if (lowBmp is { IsDisposed: false } && lowBmp.Width > 0 && lowBmp.Height > 0)
            {
                dc.DrawImage(lowBmp, new Rect(0, 0, lowBmp.Width, lowBmp.Height), bounds, ImageSampling.Linear, 1f);
                if (highWeight > 0.004f && safeHigh != safeLow)
                {
                    var highBmp = bitmaps[safeHigh];
                    if (highBmp is { IsDisposed: false } && highBmp.Width > 0 && highBmp.Height > 0)
                    {
                        dc.DrawImage(highBmp, new Rect(0, 0, highBmp.Width, highBmp.Height), bounds, ImageSampling.Linear, highWeight);
                    }
                }
                return;
            }
        }

        // Path 2: High-craft 3D-projected procedural Halden One glass speaker.
        // Render directly at the continuous angle during drag/coast/intro (and exact integer view at rest)
        // so 60fps motion stays razor-sharp without a redundant second full-speaker PushLayer pass.
        var finish = ResolveFinishKind(material.Id);
        double continuousAngle = TurntableViewerMath.ViewToDegrees(view, frameCount);
        PaintProceduralSpeaker(dc, bounds, tokens.IsDark, finish, continuousAngle);
    }

    /// <summary>
    /// Renders the Halden One speaker sculpture at exact yaw angle <paramref name="angleDegrees"/>
    /// (0° = front coaxial driver, 90° = right side profile, 180° = rear USB-C/power + acoustic spine, 270° = left side).
    /// Lights and camera stay fixed while the speaker turns on its studio turntable.
    /// </summary>
    internal static void PaintProceduralSpeaker(
        DrawingContext dc,
        Rect bounds,
        bool isDark,
        GlassFinishKind finish,
        double angleDegrees)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        float cx = bounds.Left + w * 0.5f;

        // Speaker proportions tailored cleanly for a 4:5 portrait studio frame with headroom & bottom readout space
        float scale = MathF.Min(w / 404f, h / 505f);
        float baseR = 96f * scale;          // Machined aluminium base outer radius
        float domeR = 91.5f * scale;        // Hand-blown glass dome outer radius (seated inside chamfered lip)
        float baseBottomY = bounds.Top + h * 0.805f;
        float baseHeight = 114f * scale;
        float baseTopY = baseBottomY - baseHeight;
        float domeHeight = 206f * scale;
        float domeTopY = baseTopY - domeHeight + 14f * scale;
        float perspRy = 22.5f * scale;      // Gentle ~13° studio camera elevation ellipse minor radius

        double yawRad = angleDegrees * (Math.PI / 180.0);
        float sinY = (float)Math.Sin(yawRad);
        float cosY = (float)Math.Cos(yawRad);

        var paths = GetOrBuildStaticPaths(
            bounds, cx, baseTopY, baseBottomY, baseR, domeTopY, baseTopY + 5f * scale, domeR, perspRy, scale);

        // 1. Soft studio elliptical contact shadow grounding the speaker
        PaintContactShadow(dc, cx, baseBottomY + 4f * scale, baseR, perspRy, isDark, scale);

        // 2. Machined brushed-aluminium cylindrical base + 3D cosine-projected micro-perforated grille + rear port bay
        PaintAluminiumBase(dc, paths, cx, baseTopY, baseBottomY, baseR, perspRy, yawRad, sinY, cosY, isDark, scale);

        // 3. Hand-blown glass dome: back glass shell -> internal 3D acoustic core -> front glass optics & Fresnel rim
        PaintGlassDomeAndInternals(dc, paths, cx, domeTopY, baseTopY + 5f * scale, domeR, perspRy, yawRad, sinY, cosY, isDark, finish, scale);
    }

    private static void PaintContactShadow(
        DrawingContext dc,
        float cx,
        float cy,
        float baseR,
        float perspRy,
        bool isDark,
        float scale)
    {
        // Wide soft ambient penumbra
        float outerRx = baseR * 1.48f;
        float outerRy = perspRy * 1.65f;
        var penumbraRect = new Rect(cx - outerRx, cy - outerRy * 0.85f, outerRx * 2f, outerRy * 2f);
        var penumbraBrush = new RadialGradientBrush(
            new Point(cx + 6f * scale, cy + 2f * scale),
            outerRx,
            [
                new GradientStop(0.0f, Color.FromRgba(0, 0, 0, isDark ? (byte)150 : (byte)64)),
                new GradientStop(0.48f, Color.FromRgba(0, 0, 0, isDark ? (byte)78 : (byte)28)),
                new GradientStop(1.0f, Color.FromRgba(0, 0, 0, 0)),
            ]);
        dc.FillEllipse(penumbraRect, new Paint(penumbraBrush));

        // Tight contact umbra directly beneath the machined aluminium foot
        float innerRx = baseR * 1.04f;
        float innerRy = perspRy * 1.08f;
        var umbraRect = new Rect(cx - innerRx, cy - innerRy * 0.92f, innerRx * 2f, innerRy * 2f);
        var umbraBrush = new RadialGradientBrush(
            new Point(cx, cy),
            innerRx,
            [
                new GradientStop(0.0f, Color.FromRgba(0, 0, 0, isDark ? (byte)205 : (byte)112)),
                new GradientStop(0.75f, Color.FromRgba(0, 0, 0, isDark ? (byte)115 : (byte)48)),
                new GradientStop(1.0f, Color.FromRgba(0, 0, 0, 0)),
            ]);
        dc.FillEllipse(umbraRect, new Paint(umbraBrush));
    }

    private static void PaintAluminiumBase(
        DrawingContext dc,
        StaticSpeakerPaths paths,
        float cx,
        float topY,
        float bottomY,
        float r,
        float ry,
        double yawRad,
        float sinY,
        float cosY,
        bool isDark,
        float scale)
    {
        // Recessed rubber acoustic foot pad slightly inset under the bottom chamfer
        float footR = r * 0.92f;
        float footRy = ry * 0.92f;
        dc.FillEllipse(
            new Rect(cx - footR, bottomY - footRy + 3.5f * scale, footR * 2f, footRy * 2f),
            isDark ? Color.FromRgb(16, 17, 20) : Color.FromRgb(34, 36, 42));

        // Cylindrical aluminium body path (cached per bounds; zero allocation per yaw frame)
        var bodyPath = paths.CylinderBody;

        // Anisotropic studio brushed-aluminium horizontal specular banding
        var metalStops = isDark ? s_metalStopsDark : s_metalStopsLight;

        var metalBrush = new LinearGradientBrush(new Point(cx - r, topY), new Point(cx + r, topY), metalStops);
        dc.FillPath(bodyPath, new Paint(metalBrush));

        // Vertical subtle brushed shading (slightly brighter near upper chamfer, grounded near foot)
        dc.Save();
        dc.ClipPath(bodyPath);

        var vertShade = new LinearGradientBrush(
            new Point(cx, topY),
            new Point(cx, bottomY + ry),
            [
                new GradientStop(0.00f, Color.FromRgba(255, 255, 255, isDark ? (byte)24 : (byte)38)),
                new GradientStop(0.14f, Color.FromRgba(255, 255, 255, 0)),
                new GradientStop(0.76f, Color.FromRgba(0, 0, 0, 0)),
                new GradientStop(1.00f, Color.FromRgba(0, 0, 0, isDark ? (byte)82 : (byte)46)),
            ]);
        dc.FillRect(new Rect(cx - r - 2f, topY - ry, r * 2f + 4f, (bottomY - topY) + ry * 2.2f), new Paint(vertShade));

        // Subtle fine horizontal lathe/brushed lines across cylinder
        int brushLines = 18;
        Color lineLight = Color.FromRgba(255, 255, 255, isDark ? (byte)11 : (byte)18);
        Color lineDark = Color.FromRgba(0, 0, 0, isDark ? (byte)16 : (byte)10);
        var hairline = new Stroke(MathF.Max(0.6f, 0.75f * scale));
        for (int i = 1; i < brushLines; i++)
        {
            float t = i / (float)brushLines;
            float ly = topY + (bottomY - topY) * t;
            var arc = BuildFrontEllipseArc(cx, ly, r, ry * 0.96f);
            dc.StrokePath(arc, (i & 1) == 0 ? lineLight : lineDark, hairline);
        }

        // True 3D cosine-projected micro-perforated acoustic grille wrapping around the aluminium cylinder!
        PaintMicroPerforatedGrille(dc, cx, topY, bottomY, r, ry, yawRad, isDark, scale);

        // Front minimal status pinhole LED (at 0°, cosY > 0.15)
        if (cosY > 0.15f)
        {
            float ledX = cx + r * 0.985f * sinY;
            float ledY = topY + 17f * scale + ry * 0.95f * cosY;
            float ledW = MathF.Max(1.6f * scale, 3.6f * scale * cosY);
            float ledH = 3.6f * scale;
            dc.FillEllipse(new Rect(ledX - ledW * 0.5f, ledY - ledH * 0.5f, ledW, ledH),
                Color.FromRgba(255, 252, 240, (byte)(190 * cosY)));
            dc.FillEllipse(new Rect(ledX - ledW * 1.3f, ledY - ledH * 1.3f, ledW * 2.6f, ledH * 2.6f),
                Color.FromRgba(255, 244, 214, (byte)(52 * cosY)));
        }

        // Rear recessed USB-C + AC power bay with brass/warm-anodized accent (centered at 180°, cosY < -0.08)
        if (cosY < -0.08f)
        {
            float backVis = MathF.Min(1f, -cosY);
            float portAngleSin = -sinY; // at 180°+δ, back center moves smoothly across the cylinder
            float px = cx + r * 0.97f * portAngleSin;
            float py = topY + (bottomY - topY) * 0.54f + ry * 0.95f * backVis;
            float bayW = 34f * scale * backVis;
            float bayH = 44f * scale;

            if (bayW > 2.2f)
            {
                var bayRect = new Rect(px - bayW * 0.5f, py - bayH * 0.5f, bayW, bayH);
                float bayRad = MathF.Min(bayW * 0.45f, 9f * scale);

                // Machined dark recessed bay
                dc.FillRoundRect(new RoundRect(bayRect, bayRad), Color.FromRgb(26, 28, 33));
                dc.StrokeRoundRect(new RoundRect(bayRect, bayRad),
                    Color.FromRgba(220, 192, 146, (byte)(150 * backVis)),
                    new Stroke(MathF.Max(0.8f, 1.1f * scale)));

                // USB-C oval port with warm brass/anodized collar
                float usbcW = 14f * scale * backVis;
                float usbcH = 5.5f * scale;
                var usbcRect = new Rect(px - usbcW * 0.5f, py - 11f * scale - usbcH * 0.5f, usbcW, usbcH);
                dc.FillRoundRect(new RoundRect(usbcRect, usbcH * 0.5f), Color.FromRgb(10, 11, 13));
                dc.StrokeRoundRect(new RoundRect(usbcRect, usbcH * 0.5f),
                    Color.FromRgb(196, 160, 108),
                    new Stroke(MathF.Max(0.8f, 1.0f * scale)));

                // Recessed AC power socket (figure-8 / circular dual pin)
                float acW = 16f * scale * backVis;
                float acH = 9.5f * scale;
                var acRect = new Rect(px - acW * 0.5f, py + 7f * scale - acH * 0.5f, acW, acH);
                dc.FillRoundRect(new RoundRect(acRect, acH * 0.45f), Color.FromRgb(12, 13, 16));
                dc.StrokeRoundRect(new RoundRect(acRect, acH * 0.45f),
                    Color.FromRgba(170, 176, 188, (byte)(130 * backVis)),
                    new Stroke(MathF.Max(0.7f, 0.9f * scale)));

                if (backVis > 0.35f)
                {
                    float pinDx = 3.2f * scale * backVis;
                    float pinR = MathF.Max(0.9f, 1.4f * scale * backVis);
                    Color brassPin = Color.FromRgb(208, 174, 118);
                    dc.FillCircle(new Point(px - pinDx, py + 7f * scale), pinR, brassPin);
                    dc.FillCircle(new Point(px + pinDx, py + 7f * scale), pinR, brassPin);
                }
            }
        }

        // Bottom chamfer specular rim arc (cached per bounds)
        dc.StrokePath(paths.BottomRim, Color.FromRgba(255, 255, 255, isDark ? (byte)36 : (byte)70), new Stroke(1.1f * scale));

        dc.Restore();

        // Chamfered top lip ellipse of machined aluminium base
        var topRimRect = new Rect(cx - r, topY - ry, r * 2f, ry * 2f);
        ReadOnlySpan<GradientStop> topLipStops = isDark
            ? [
                new GradientStop(0.0f, Color.FromRgb(186, 192, 202)),
                new GradientStop(0.35f, Color.FromRgb(118, 124, 134)),
                new GradientStop(0.78f, Color.FromRgb(70, 74, 82)),
                new GradientStop(1.0f, Color.FromRgb(116, 122, 132)),
              ]
            : [
                new GradientStop(0.0f, Color.FromRgb(248, 250, 252)),
                new GradientStop(0.38f, Color.FromRgb(206, 211, 218)),
                new GradientStop(0.80f, Color.FromRgb(152, 158, 167)),
                new GradientStop(1.0f, Color.FromRgb(204, 209, 216)),
              ];
        var topLipBrush = new LinearGradientBrush(new Point(cx - r, topY - ry), new Point(cx + r, topY + ry), topLipStops);
        dc.FillEllipse(topRimRect, new Paint(topLipBrush));

        // Crisp chamfer highlight stroke around the top lip (cached per bounds)
        dc.StrokePath(paths.TopRim, Color.FromRgba(255, 255, 255, isDark ? (byte)64 : (byte)155), new Stroke(1.1f * scale));

        // Recessed dark acoustic gasket channel where the glass dome seats into the aluminium base
        float seatR = r * 0.945f;
        float seatRy = ry * 0.91f;
        var seatRect = new Rect(cx - seatR, topY - seatRy + 1.2f * scale, seatR * 2f, seatRy * 2f);
        ReadOnlySpan<GradientStop> seatStops = isDark
            ? [new GradientStop(0f, Color.FromRgb(18, 20, 24)), new GradientStop(1f, Color.FromRgb(42, 45, 52))]
            : [new GradientStop(0f, Color.FromRgb(46, 50, 58)), new GradientStop(1f, Color.FromRgb(86, 91, 100))];
        var seatBrush = new LinearGradientBrush(new Point(cx, topY - seatRy), new Point(cx, topY + seatRy), seatStops);
        dc.FillEllipse(seatRect, new Paint(seatBrush));
    }

    private static void PaintMicroPerforatedGrille(
        DrawingContext dc,
        float cx,
        float topY,
        float bottomY,
        float r,
        float ry,
        double yawRad,
        bool isDark,
        float scale)
    {
        const int columns = 40;
        const int rows = 6;
        float grilleTop = topY + (bottomY - topY) * 0.30f;
        float grilleSpan = (bottomY - topY) * 0.46f;
        float baseHoleR = 1.65f * scale;

        for (int row = 0; row < rows; row++)
        {
            float rowT = rows > 1 ? row / (float)(rows - 1) : 0.5f;
            float rowYBase = grilleTop + grilleSpan * rowT;
            double rowPhaseOffset = (row & 1) == 1 ? (Math.PI / columns) : 0.0;

            for (int col = 0; col < columns; col++)
            {
                // Model-space azimuth around cylinder (0 = front, PI = back)
                double modelPhi = (col / (double)columns) * (Math.PI * 2.0) + rowPhaseOffset;
                double normModel = modelPhi % (Math.PI * 2.0);
                if (normModel < 0.0) normModel += Math.PI * 2.0;

                // Keep a clean machined border around the rear port bay (centered at PI)
                double distFromBack = Math.Abs(normModel - Math.PI);
                if (distFromBack < 0.36) continue;

                // Rotate into camera space
                double camPhi = modelPhi + yawRad;
                float cosCam = (float)Math.Cos(camPhi);
                if (cosCam <= 0.14f) continue; // Back-facing side of cylinder

                float sinCam = (float)Math.Sin(camPhi);
                float hx = cx + r * 0.985f * sinCam;
                float hy = rowYBase + ry * 0.96f * cosCam;

                // Perspective foreshortening of circular micro-perforation on curved cylinder
                float rxHole = MathF.Max(0.45f, baseHoleR * cosCam);
                float ryHole = baseHoleR;

                byte alpha = (byte)Math.Clamp((int)((isDark ? 195 : 155) * MathF.Pow(cosCam, 0.72f)), 24, 220);
                Color holeColor = isDark
                    ? Color.FromRgba(12, 14, 18, alpha)
                    : Color.FromRgba(44, 48, 56, alpha);

                dc.FillEllipse(new Rect(hx - rxHole, hy - ryHole, rxHole * 2f, ryHole * 2f), holeColor);

                // Tiny lower micro-chamfer catch-light on front-facing holes for tactile CNC precision
                if (cosCam > 0.55f)
                {
                    byte rimAlpha = (byte)Math.Clamp((int)((isDark ? 50 : 95) * (cosCam - 0.45f)), 0, 110);
                    dc.FillEllipse(
                        new Rect(hx - rxHole * 0.8f, hy + ryHole * 0.55f, rxHole * 1.6f, MathF.Max(0.5f, 0.85f * scale)),
                        Color.FromRgba(255, 255, 255, rimAlpha));
                }
            }
        }
    }

    private static void PaintGlassDomeAndInternals(
        DrawingContext dc,
        StaticSpeakerPaths paths,
        float cx,
        float domeTopY,
        float seatY,
        float domeR,
        float perspRy,
        double yawRad,
        float sinY,
        float cosY,
        bool isDark,
        GlassFinishKind finish,
        float scale)
    {
        var domePath = paths.OuterDome;

        dc.Save();
        dc.ClipPath(domePath);

        // 1. Back wall interior glass tint (sets optical tone before drawing internal acoustics)
        PaintGlassBackVolume(dc, cx, domeTopY, seatY, domeR, isDark, finish);

        // 2. 3D-projected internal acoustic architecture (rotates continuously with yaw!)
        PaintInternalAcoustics(dc, cx, domeTopY, seatY, domeR, perspRy, yawRad, sinY, cosY, isDark, finish, scale);

        // 3. Front optical glass finish veil (Frosted diffusion / Clear optical purity / Smoked charcoal tint)
        PaintGlassFrontOptics(dc, paths, cx, domeTopY, seatY, domeR, perspRy, isDark, finish, scale);

        dc.Restore();

        // 4. Exterior Fresnel rim refraction & studio key/fill specular contour strokes
        PaintGlassFresnelRim(dc, paths, domePath, cx, domeTopY, seatY, domeR, perspRy, isDark, finish, scale);
    }

    private static void PaintGlassBackVolume(
        DrawingContext dc,
        float cx,
        float topY,
        float seatY,
        float domeR,
        bool isDark,
        GlassFinishKind finish)
    {
        var rect = new Rect(cx - domeR - 2f, topY - 2f, domeR * 2f + 4f, (seatY - topY) + 32f);
        GradientStop[] stops = finish switch
        {
            GlassFinishKind.Frosted => isDark ? s_backFrostedDark : s_backFrostedLight,
            GlassFinishKind.Clear => isDark ? s_backClearDark : s_backClearLight,
            _ => isDark ? s_backSmokedDark : s_backSmokedLight,
        };

        var brush = new LinearGradientBrush(new Point(cx - domeR, topY), new Point(cx + domeR, topY), stops);
        dc.FillRect(rect, new Paint(brush));
    }

    private static void PaintInternalAcoustics(
        DrawingContext dc,
        float cx,
        float domeTopY,
        float seatY,
        float domeR,
        float perspRy,
        double yawRad,
        float sinY,
        float cosY,
        bool isDark,
        GlassFinishKind finish,
        float scale)
    {
        // Visibility contrast multiplier by glass finish (Clear = razor crisp, Frosted = soft veiled, Smoked = moody attenuated)
        float clarity = finish switch
        {
            GlassFinishKind.Clear => 1.0f,
            GlassFinishKind.Frosted => 0.56f,
            _ => 0.72f,
        };

        bool pushedLayer = clarity < 0.999f;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions(clarity, BlendMode.SrcOver,
                new Rect(cx - domeR - 4f, domeTopY - 4f, domeR * 2f + 8f, (seatY - domeTopY) + 30f)));
        }

        float driverCenterY = domeTopY + (seatY - domeTopY) * 0.45f;
        float stemTopY = driverCenterY + 26f * scale;
        float stemBottomY = seatY + 8f * scale;

        // 1. Central machined acoustic support column descending into the aluminium base
        float colW = 16f * scale;
        var colBrush = new LinearGradientBrush(
            new Point(cx - colW * 0.5f, stemTopY),
            new Point(cx + colW * 0.5f, stemTopY),
            [
                new GradientStop(0.0f, Color.FromRgb(46, 50, 58)),
                new GradientStop(0.32f, Color.FromRgb(176, 182, 192)),
                new GradientStop(0.68f, Color.FromRgb(82, 86, 96)),
                new GradientStop(1.0f, Color.FromRgb(38, 42, 48)),
            ]);
        dc.FillRect(new Rect(cx - colW * 0.5f, stemTopY, colW, stemBottomY - stemTopY), new Paint(colBrush));

        // 2. Offset internal shielded wiring column (positioned at rear-right azimuth 158° in model space)
        // Orbits smoothly left/right across the dome interior as you turn 360°!
        double wirePhi = 2.75 + yawRad;
        float wireSin = (float)Math.Sin(wirePhi);
        float wireCos = (float)Math.Cos(wirePhi);
        float wireX = cx + domeR * 0.34f * wireSin;
        float wireW = 6.2f * scale;
        bool wireInFront = wireCos >= 0f;

        void PaintWireColumn()
        {
            var wirePath = ScratchPath;
            wirePath.MoveTo(new Point(wireX, driverCenterY + 12f * scale));
            wirePath.CubicTo(
                new Point(wireX + wireSin * 5f * scale, driverCenterY + 46f * scale),
                new Point(wireX - wireSin * 4f * scale, seatY - 34f * scale),
                new Point(cx + domeR * 0.24f * wireSin, seatY + 4f * scale));

            Color sheathColor = isDark ? Color.FromRgb(74, 78, 86) : Color.FromRgb(56, 60, 68);
            dc.StrokePath(wirePath.ToPathShared(), sheathColor, new Stroke(wireW, StrokeCap.Round));

            // Warm copper/brass acoustic collar bands along the shielded cable
            Color brassRing = Color.FromRgb(198, 158, 102);
            dc.FillRoundRect(
                new RoundRect(new Rect(wireX - wireW * 0.65f, driverCenterY + 42f * scale, wireW * 1.3f, 5f * scale), 2f * scale),
                brassRing);
            dc.FillRoundRect(
                new RoundRect(new Rect(cx + domeR * 0.27f * wireSin - wireW * 0.6f, seatY - 20f * scale, wireW * 1.2f, 4.5f * scale), 2f * scale),
                brassRing);
        }

        if (!wireInFront) PaintWireColumn();

        // 3. Acoustic speaker enclosure capsule + coaxial woofer/waveguide/tweeter (true 3D yaw projection!)
        float driverRadius = 56f * scale;
        float housingDepth = 36f * scale; // Axial depth of the suspended acoustic pod

        float frontFaceX = cx + housingDepth * 0.52f * sinY;
        float rearFaceX = cx - housingDepth * 0.52f * sinY;
        float faceRx = MathF.Max(4.5f * scale, driverRadius * MathF.Abs(cosY));
        float faceRy = driverRadius * 0.985f;

        // Suspended acoustic drum / barrel connecting rear acoustic housing to front waveguide ring
        float barrelLeft = MathF.Min(frontFaceX, rearFaceX);
        float barrelRight = MathF.Max(frontFaceX, rearFaceX);
        float barrelSpan = barrelRight - barrelLeft;

        // Draw back-facing face first, then cylindrical housing barrel, then front-facing face
        bool frontVisible = cosY >= 0f;

        void PaintBarrel()
        {
            if (barrelSpan < 1.5f) return;
            var barrelRect = new Rect(barrelLeft, driverCenterY - faceRy * 0.92f, barrelSpan, faceRy * 1.84f);
            var barrelBrush = new LinearGradientBrush(
                new Point(barrelLeft, driverCenterY - faceRy),
                new Point(barrelLeft, driverCenterY + faceRy),
                [
                    new GradientStop(0.00f, Color.FromRgb(148, 154, 166)),
                    new GradientStop(0.24f, Color.FromRgb(74, 79, 90)),
                    new GradientStop(0.55f, Color.FromRgb(36, 39, 46)),
                    new GradientStop(0.84f, Color.FromRgb(58, 62, 72)),
                    new GradientStop(1.00f, Color.FromRgb(26, 28, 34)),
                ]);
            dc.FillRect(barrelRect, new Paint(barrelBrush));

            // Machined side acoustic vent slots visible on side profiles (90° & 270°)
            float sideVis = MathF.Abs(sinY);
            if (sideVis > 0.35f)
            {
                float midX = (barrelLeft + barrelRight) * 0.5f;
                for (int v = -2; v <= 2; v++)
                {
                    float vy = driverCenterY + v * 11f * scale;
                    float vw = MathF.Max(2f, barrelSpan * 0.52f);
                    dc.FillRoundRect(
                        new RoundRect(new Rect(midX - vw * 0.5f, vy - 1.5f * scale, vw, 3f * scale), 1.5f * scale),
                        Color.FromRgba(16, 18, 22, (byte)(185 * sideVis)));
                }
            }
        }

        void PaintRearHousing()
        {
            var rearRect = new Rect(rearFaceX - faceRx, driverCenterY - faceRy, faceRx * 2f, faceRy * 2f);
            var rearBrush = new RadialGradientBrush(
                new Point(rearFaceX - faceRx * 0.25f, driverCenterY - faceRy * 0.25f),
                MathF.Max(faceRx, faceRy) * 1.15f,
                [
                    new GradientStop(0.0f, Color.FromRgb(124, 130, 142)),
                    new GradientStop(0.45f, Color.FromRgb(64, 68, 78)),
                    new GradientStop(0.88f, Color.FromRgb(34, 37, 44)),
                    new GradientStop(1.0f, Color.FromRgb(20, 22, 27)),
                ]);
            dc.FillEllipse(rearRect, new Paint(rearBrush));

            // Rear machined radial cooling flutes + brass center acoustic medallion (clearly visible at 180°!)
            if (cosY < -0.15f)
            {
                float backVis = -cosY;
                float medRx = 14f * scale * backVis;
                float medRy = 14f * scale;
                dc.FillEllipse(
                    new Rect(rearFaceX - medRx, driverCenterY - medRy, medRx * 2f, medRy * 2f),
                    Color.FromRgb(184, 148, 96));
                dc.FillEllipse(
                    new Rect(rearFaceX - medRx * 0.55f, driverCenterY - medRy * 0.55f, medRx * 1.1f, medRy * 1.1f),
                    Color.FromRgb(42, 44, 52));

                // Machined ring detail
                var ringPb = ScratchPath;
                ringPb.AddEllipse(new Rect(rearFaceX - faceRx * 0.72f, driverCenterY - faceRy * 0.72f, faceRx * 1.44f, faceRy * 1.44f));
                dc.StrokePath(ringPb.ToPathShared(), Color.FromRgba(214, 220, 232, (byte)(95 * backVis)), new Stroke(1.2f * scale));
            }
        }

        void PaintFrontCoaxialDriver()
        {
            var outerRect = new Rect(frontFaceX - faceRx, driverCenterY - faceRy, faceRx * 2f, faceRy * 2f);

            // Outer machined aluminium acoustic waveguide ring
            var waveBrush = new LinearGradientBrush(
                new Point(frontFaceX - faceRx, driverCenterY - faceRy),
                new Point(frontFaceX + faceRx, driverCenterY + faceRy),
                [
                    new GradientStop(0.00f, Color.FromRgb(226, 230, 238)),
                    new GradientStop(0.32f, Color.FromRgb(144, 150, 162)),
                    new GradientStop(0.72f, Color.FromRgb(64, 68, 78)),
                    new GradientStop(1.00f, Color.FromRgb(152, 158, 170)),
                ]);
            dc.FillEllipse(outerRect, new Paint(waveBrush));

            // Elastomer surround ring (dark satin)
            float surRx = faceRx * 0.85f;
            float surRy = faceRy * 0.85f;
            dc.FillEllipse(
                new Rect(frontFaceX - surRx, driverCenterY - surRy, surRx * 2f, surRy * 2f),
                Color.FromRgb(26, 28, 34));

            // Recessed woofer cone (shifts slightly inward along -sinY to give true 3D cone depth!)
            float coneShiftX = -7.5f * scale * sinY;
            float coneRx = faceRx * 0.72f;
            float coneRy = faceRy * 0.72f;
            var coneBrush = new RadialGradientBrush(
                new Point(frontFaceX + coneShiftX - coneRx * 0.22f, driverCenterY - coneRy * 0.22f),
                MathF.Max(coneRx, coneRy) * 1.15f,
                [
                    new GradientStop(0.00f, Color.FromRgb(94, 100, 112)),
                    new GradientStop(0.42f, Color.FromRgb(46, 50, 58)),
                    new GradientStop(0.84f, Color.FromRgb(24, 26, 32)),
                    new GradientStop(1.00f, Color.FromRgb(14, 15, 19)),
                ]);
            dc.FillEllipse(
                new Rect(frontFaceX + coneShiftX - coneRx, driverCenterY - coneRy, coneRx * 2f, coneRy * 2f),
                new Paint(coneBrush));

            // Concentric acoustic stiffness ribs on woofer cone
            var ribStroke = new Stroke(MathF.Max(0.7f, 0.9f * scale));
            for (int rib = 1; rib <= 2; rib++)
            {
                float rf = rib == 1 ? 0.56f : 0.42f;
                var ribPb = ScratchPath;
                ribPb.AddEllipse(new Rect(frontFaceX + coneShiftX - faceRx * rf, driverCenterY - faceRy * rf, faceRx * rf * 2f, faceRy * rf * 2f));
                dc.StrokePath(ribPb.ToPathShared(), Color.FromRgba(175, 182, 196, 52), ribStroke);
            }

            // Coaxial tweeter phase-plug dome (protrudes slightly forward along +sinY!)
            float twShiftX = 2.5f * scale * sinY;
            float twRx = MathF.Max(2.2f * scale, faceRx * 0.26f);
            float twRy = faceRy * 0.26f;
            var twBrush = new RadialGradientBrush(
                new Point(frontFaceX + twShiftX - twRx * 0.28f, driverCenterY - twRy * 0.28f),
                MathF.Max(twRx, twRy) * 1.1f,
                [
                    new GradientStop(0.00f, Color.FromRgb(248, 244, 236)),
                    new GradientStop(0.45f, Color.FromRgb(182, 168, 146)),
                    new GradientStop(0.85f, Color.FromRgb(88, 82, 74)),
                    new GradientStop(1.00f, Color.FromRgb(44, 42, 40)),
                ]);
            dc.FillEllipse(
                new Rect(frontFaceX + twShiftX - twRx, driverCenterY - twRy, twRx * 2f, twRy * 2f),
                new Paint(twBrush));

            // Crisp waveguide rim highlight
            var wavePb = ScratchPath;
            wavePb.AddEllipse(outerRect);
            dc.StrokePath(wavePb.ToPathShared(), Color.FromRgba(255, 255, 255, 128), new Stroke(MathF.Max(0.8f, 1.1f * scale)));
        }

        if (frontVisible)
        {
            PaintRearHousing();
            PaintBarrel();
            PaintFrontCoaxialDriver();
        }
        else
        {
            PaintFrontCoaxialDriver();
            PaintBarrel();
            PaintRearHousing();
        }

        if (wireInFront) PaintWireColumn();

        // 4. Upper secondary ambient tweeter dome / acoustic diffuser cap near the crown
        float crownY = domeTopY + 34f * scale;
        float capR = 24f * scale;
        float capRy = 7.5f * scale;
        var capBrush = new LinearGradientBrush(
            new Point(cx - capR, crownY),
            new Point(cx + capR, crownY),
            [
                new GradientStop(0.0f, Color.FromRgb(64, 68, 76)),
                new GradientStop(0.30f, Color.FromRgb(194, 200, 210)),
                new GradientStop(0.75f, Color.FromRgb(78, 82, 92)),
                new GradientStop(1.0f, Color.FromRgb(136, 142, 154)),
            ]);
        dc.FillEllipse(new Rect(cx - capR, crownY - capRy, capR * 2f, capRy * 2f), new Paint(capBrush));

        if (pushedLayer)
        {
            dc.PopLayer();
        }
    }

    private static void PaintGlassFrontOptics(
        DrawingContext dc,
        StaticSpeakerPaths paths,
        float cx,
        float domeTopY,
        float seatY,
        float domeR,
        float perspRy,
        bool isDark,
        GlassFinishKind finish,
        float scale)
    {
        float domeH = seatY - domeTopY;
        var fullRect = new Rect(cx - domeR - 2f, domeTopY - 2f, domeR * 2f + 4f, domeH + perspRy * 1.4f);

        if (finish == GlassFinishKind.Frosted)
        {
            // Satin-diffused milky translucent veil softening the internal driver silhouette
            ReadOnlySpan<GradientStop> frostStops = isDark
                ? [
                    new GradientStop(0.00f, Color.FromRgba(214, 224, 238, 128)),
                    new GradientStop(0.18f, Color.FromRgba(172, 184, 202, 86)),
                    new GradientStop(0.48f, Color.FromRgba(134, 144, 160, 68)),
                    new GradientStop(0.82f, Color.FromRgba(166, 178, 196, 82)),
                    new GradientStop(1.00f, Color.FromRgba(210, 220, 236, 130)),
                  ]
                : [
                    new GradientStop(0.00f, Color.FromRgba(255, 255, 255, 206)),
                    new GradientStop(0.18f, Color.FromRgba(244, 247, 252, 144)),
                    new GradientStop(0.50f, Color.FromRgba(234, 238, 246, 118)),
                    new GradientStop(0.82f, Color.FromRgba(240, 244, 250, 148)),
                    new GradientStop(1.00f, Color.FromRgba(255, 255, 255, 204)),
                  ];
            var frostVeil = new LinearGradientBrush(new Point(cx - domeR, domeTopY), new Point(cx + domeR, domeTopY), frostStops);
            dc.FillRect(fullRect, new Paint(frostVeil));

            // Broad satin softbox highlight on upper-left dome curvature
            var satinSoftbox = new RadialGradientBrush(
                new Point(cx - domeR * 0.44f, domeTopY + domeH * 0.30f),
                domeR * 1.05f,
                [
                    new GradientStop(0.00f, Color.FromRgba(255, 255, 255, isDark ? (byte)96 : (byte)158)),
                    new GradientStop(0.52f, Color.FromRgba(246, 249, 255, isDark ? (byte)36 : (byte)64)),
                    new GradientStop(1.00f, Color.FromRgba(255, 255, 255, 0)),
                ]);
            dc.FillRect(fullRect, new Paint(satinSoftbox));
        }
        else if (finish == GlassFinishKind.Clear)
        {
            // Crystal-clear glass: subtle rim thickness tint + razor-sharp studio softbox strips
            ReadOnlySpan<GradientStop> clearStops = isDark
                ? [
                    new GradientStop(0.00f, Color.FromRgba(226, 238, 255, 110)),
                    new GradientStop(0.08f, Color.FromRgba(185, 205, 228, 24)),
                    new GradientStop(0.50f, Color.FromRgba(255, 255, 255, 0)),
                    new GradientStop(0.92f, Color.FromRgba(185, 205, 228, 26)),
                    new GradientStop(1.00f, Color.FromRgba(226, 238, 255, 116)),
                  ]
                : [
                    new GradientStop(0.00f, Color.FromRgba(124, 142, 166, 92)),
                    new GradientStop(0.09f, Color.FromRgba(255, 255, 255, 36)),
                    new GradientStop(0.50f, Color.FromRgba(255, 255, 255, 0)),
                    new GradientStop(0.91f, Color.FromRgba(255, 255, 255, 34)),
                    new GradientStop(1.00f, Color.FromRgba(120, 138, 164, 96)),
                  ];
            var edgeRefract = new LinearGradientBrush(new Point(cx - domeR, domeTopY), new Point(cx + domeR, domeTopY), clearStops);
            dc.FillRect(fullRect, new Paint(edgeRefract));

            // Crisp narrow left key softbox reflection strip following the dome contour
            var keyStrip = paths.LeftReflect;
            var keyBrush = new LinearGradientBrush(
                new Point(cx - domeR * 0.78f, domeTopY + 12f * scale),
                new Point(cx - domeR * 0.78f, seatY - 12f * scale),
                [
                    new GradientStop(0.00f, Color.FromRgba(255, 255, 255, isDark ? (byte)215 : (byte)242)),
                    new GradientStop(0.45f, Color.FromRgba(255, 255, 255, isDark ? (byte)155 : (byte)210)),
                    new GradientStop(0.88f, Color.FromRgba(255, 255, 255, isDark ? (byte)64 : (byte)96)),
                    new GradientStop(1.00f, Color.FromRgba(255, 255, 255, 0)),
                ]);
            dc.FillPath(keyStrip, new Paint(keyBrush));

            // Crisp right studio fill reflection strip
            dc.FillPath(paths.RightReflect, Color.FromRgba(255, 255, 255, isDark ? (byte)86 : (byte)128));
        }
        else
        {
            // Smoked glass: deep neutral-charcoal translucent filter + moody warm-cool rim speculars
            ReadOnlySpan<GradientStop> smokeStops = isDark
                ? [
                    new GradientStop(0.00f, Color.FromRgba(78, 84, 96, 148)),
                    new GradientStop(0.14f, Color.FromRgba(18, 20, 26, 152)),
                    new GradientStop(0.50f, Color.FromRgba(10, 11, 15, 136)),
                    new GradientStop(0.86f, Color.FromRgba(18, 20, 26, 154)),
                    new GradientStop(1.00f, Color.FromRgba(72, 76, 86, 150)),
                  ]
                : [
                    new GradientStop(0.00f, Color.FromRgba(52, 56, 66, 156)),
                    new GradientStop(0.15f, Color.FromRgba(28, 30, 36, 128)),
                    new GradientStop(0.50f, Color.FromRgba(20, 22, 27, 112)),
                    new GradientStop(0.85f, Color.FromRgba(28, 30, 36, 134)),
                    new GradientStop(1.00f, Color.FromRgba(48, 52, 62, 160)),
                  ];
            var smokeVeil = new LinearGradientBrush(new Point(cx - domeR, domeTopY), new Point(cx + domeR, domeTopY), smokeStops);
            dc.FillRect(fullRect, new Paint(smokeVeil));

            // Sleek cool-silver specular highlight strip on smoked glass
            var smokedKeyBrush = new LinearGradientBrush(
                new Point(cx - domeR * 0.78f, domeTopY + 14f * scale),
                new Point(cx - domeR * 0.78f, seatY - 14f * scale),
                [
                    new GradientStop(0.00f, Color.FromRgba(236, 240, 248, 178)),
                    new GradientStop(0.50f, Color.FromRgba(210, 218, 232, 92)),
                    new GradientStop(1.00f, Color.FromRgba(190, 200, 216, 0)),
                ]);
            dc.FillPath(paths.LeftReflect, new Paint(smokedKeyBrush));

            // Warm-cool secondary bounce rim on the right edge
            dc.FillPath(paths.RightReflect, Color.FromRgba(226, 218, 208, 66));
        }

        // Glass wall thickness caustic arc where glass seats into the machined base
        Color causticColor = finish switch
        {
            GlassFinishKind.Frosted => Color.FromRgba(255, 255, 255, isDark ? (byte)112 : (byte)175),
            GlassFinishKind.Clear => Color.FromRgba(255, 255, 255, isDark ? (byte)150 : (byte)205),
            _ => Color.FromRgba(204, 212, 224, isDark ? (byte)90 : (byte)120),
        };
        dc.StrokePath(paths.BaseCaustic, causticColor, new Stroke(2.2f * scale, StrokeCap.Round));
    }

    private static void PaintGlassFresnelRim(
        DrawingContext dc,
        StaticSpeakerPaths paths,
        VectorPath domePath,
        float cx,
        float domeTopY,
        float seatY,
        float domeR,
        float perspRy,
        bool isDark,
        GlassFinishKind finish,
        float scale)
    {
        // Outer refractive contour stroke
        Color outerRim = finish switch
        {
            GlassFinishKind.Frosted => isDark
                ? Color.FromRgba(226, 234, 246, 130)
                : Color.FromRgba(158, 168, 184, 128),
            GlassFinishKind.Clear => isDark
                ? Color.FromRgba(228, 240, 255, 165)
                : Color.FromRgba(116, 134, 158, 135),
            _ => isDark
                ? Color.FromRgba(170, 178, 194, 138)
                : Color.FromRgba(34, 38, 46, 155),
        };
        dc.StrokePath(domePath, outerRim, new Stroke(MathF.Max(1.0f, 1.4f * scale)));

        // Inner glass wall thickness highlight (cached per bounds)
        Color innerRim = finish switch
        {
            GlassFinishKind.Frosted => Color.FromRgba(255, 255, 255, isDark ? (byte)64 : (byte)135),
            GlassFinishKind.Clear => Color.FromRgba(255, 255, 255, isDark ? (byte)108 : (byte)172),
            _ => Color.FromRgba(220, 226, 238, isDark ? (byte)76 : (byte)86),
        };
        dc.StrokePath(paths.InnerDome, innerRim, new Stroke(MathF.Max(0.8f, 1.05f * scale)));

        // Studio overhead crown arc reflection (cached per bounds)
        dc.StrokePath(
            paths.CrownArc,
            Color.FromRgba(255, 255, 255, finish == GlassFinishKind.Clear ? (byte)195 : (byte)128),
            new Stroke(2.0f * scale, StrokeCap.Round));
    }

    private static VectorPath BuildCylinderBodyPath(float cx, float topY, float bottomY, float r, float ry)
    {
        const float k = 0.55228475f;
        float kr = r * k;
        float kry = ry * k;
        var pb = new PathBuilder();
        pb.MoveTo(new Point(cx - r, topY));
        pb.LineTo(new Point(cx - r, bottomY));
        pb.CubicTo(
            new Point(cx - r, bottomY + kry),
            new Point(cx - kr, bottomY + ry),
            new Point(cx, bottomY + ry));
        pb.CubicTo(
            new Point(cx + kr, bottomY + ry),
            new Point(cx + r, bottomY + kry),
            new Point(cx + r, bottomY));
        pb.LineTo(new Point(cx + r, topY));
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath BuildGlassDomePath(float cx, float topY, float seatY, float r, float seatRy)
    {
        const float k = 0.55228475f;
        float shoulderY = topY + r * 0.96f;
        float kr = r * k;
        float kry = seatRy * k;

        var pb = new PathBuilder();
        pb.MoveTo(new Point(cx - r, seatY));
        pb.LineTo(new Point(cx - r, shoulderY));
        // Left dome shoulder up to crown
        pb.CubicTo(
            new Point(cx - r, topY + r * 0.36f),
            new Point(cx - kr, topY),
            new Point(cx, topY));
        // Crown down to right dome shoulder
        pb.CubicTo(
            new Point(cx + kr, topY),
            new Point(cx + r, topY + r * 0.36f),
            new Point(cx + r, shoulderY));
        pb.LineTo(new Point(cx + r, seatY));
        // Front perspective curve along base gasket seat
        pb.CubicTo(
            new Point(cx + r, seatY + kry),
            new Point(cx + kr, seatY + seatRy),
            new Point(cx, seatY + seatRy));
        pb.CubicTo(
            new Point(cx - kr, seatY + seatRy),
            new Point(cx - r, seatY + kry),
            new Point(cx - r, seatY));
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath BuildFrontEllipseArc(float cx, float cy, float r, float ry)
    {
        const float k = 0.55228475f;
        float kr = r * k;
        float kry = ry * k;
        var pb = new PathBuilder();
        pb.MoveTo(new Point(cx - r, cy));
        pb.CubicTo(new Point(cx - r, cy + kry), new Point(cx - kr, cy + ry), new Point(cx, cy + ry));
        pb.CubicTo(new Point(cx + kr, cy + ry), new Point(cx + r, cy + kry), new Point(cx + r, cy));
        return pb.ToPath();
    }

    private static VectorPath BuildReflectionStripPath(float cx, float topY, float seatY, float domeR, bool leftSide, float scale)
    {
        float dir = leftSide ? -1f : 1f;
        float outerF = leftSide ? 0.81f : 0.87f;
        float innerF = leftSide ? 0.65f : 0.79f;
        float shoulderY = topY + domeR * 0.94f;
        float stripTopY = topY + (leftSide ? 24f : 34f) * scale;
        float stripBotY = seatY - 12f * scale;

        var pb = new PathBuilder();
        pb.MoveTo(new Point(cx + dir * domeR * (outerF * 0.72f), stripTopY));
        pb.CubicTo(
            new Point(cx + dir * domeR * outerF, shoulderY - 16f * scale),
            new Point(cx + dir * domeR * outerF, shoulderY + 12f * scale),
            new Point(cx + dir * domeR * outerF, stripBotY));
        pb.LineTo(new Point(cx + dir * domeR * innerF, stripBotY));
        pb.CubicTo(
            new Point(cx + dir * domeR * innerF, shoulderY + 10f * scale),
            new Point(cx + dir * domeR * (innerF * 0.98f), shoulderY - 14f * scale),
            new Point(cx + dir * domeR * (innerF * 0.78f), stripTopY + 4f * scale));
        pb.Close();
        return pb.ToPath();
    }
}
