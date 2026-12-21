using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Blocks;

/// <summary>
/// Procedural Cycles-inspired optical glass artwork renderer and hairline-ring checkmark painter
/// for <see cref="GlassSplitSignIn"/>.
/// </summary>
internal static class GlassSplitArtworkPainter
{
    private const float DesignWidth = 1280f;
    private const float DesignHeight = 1536f;
    private static readonly Stroke s_checkRingStroke = new(1.25f);
    [ThreadStatic] private static PathBuilder? t_checkPath;

    private readonly record struct GlassPaneSpec(
        float OriginX,
        float OriginY,
        float Width,
        float Height,
        float Radius,
        float AngleDeg,
        float Thickness,
        float RefractDx,
        float RefractDy,
        float RefractScale,
        float WarmRimBias,
        float CoolTintAlpha);

    // Four thick bevelled clear glass panes fanning into the top-right corner,
    // positioned to match the official 1280x1536 Cycles studio render while keeping
    // the lower-left testimonial zone completely calm and unobstructed at all split widths.
    private static readonly GlassPaneSpec[] Panes =
    [
        // Pane 0 (backmost, largest — cropped off top edge, BL cleanly above/right of lower-left quote)
        new(435f, -180f, 650f, 1110f, 70f, -12.7f, 13.0f, -34f, 18f, 1.035f, 0.15f, 0.34f),
        // Pane 1 (second — TL visible upper-mid, TR visible near top-right)
        new(675f, 200f, 560f, 920f, 62f, -12.5f, 11.5f, -26f, -14f, 1.045f, 0.35f, 0.22f),
        // Pane 2 (third — stepping diagonally down-right, cropped off right edge)
        new(855f, 430f, 515f, 830f, 54f, -12.3f, 10.5f, 22f, -22f, 1.055f, 0.62f, 0.16f),
        // Pane 3 (frontmost, smallest — stepping into lower-right edge)
        new(1008f, 625f, 465f, 755f, 48f, -12.1f, 9.5f, 30f, -28f, 1.065f, 0.88f, 0.12f),
    ];

    /// <summary>
    /// Paints the procedural Cycles-inspired fanned clear glass panes over luminous blue-violet,
    /// coral, and amber color fields, pinned to top-right (or vertically centered at 34% in top-strip mode).
    /// </summary>
    public static void PaintGlassArtwork(DrawingContext dc, Rect bounds, bool isDark)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        // Calm opaque base tone filling the entire media panel (no scrim needed in lower-left)
        Color baseColor = isDark
            ? FromRgb(0x11, 0x12, 0x18)
            : FromRgb(0xF5, 0xF6, 0xFA);

        dc.Save();
        dc.ClipRect(bounds);
        dc.FillRect(bounds, baseColor);

        // Compute object-fit: cover + top-right pinning (100% 0 wide, 100% 34% in slim top-strip mode).
        // When wider than 5:6 in split mode, keep height-driven scale so only the calm lower-left grows.
        bool isStrip = bounds.Height <= 165f;
        float scaleX = bounds.Width / DesignWidth;
        float scaleY = bounds.Height / DesignHeight;
        float scale = isStrip
            ? MathF.Max(scaleX, scaleY)
            : MathF.Max(scaleY, MathF.Min(scaleX, scaleY * 1.08f));

        float scaledW = DesignWidth * scale;
        float scaledH = DesignHeight * scale;
        float offsetX = bounds.Right - scaledW;
        float offsetY = isStrip
            ? bounds.Top + (bounds.Height - scaledH) * 0.34f
            : bounds.Top;

        var viewTransform = Matrix3x2.CreateScale(scale, scale) * Matrix3x2.CreateTranslation(offsetX, offsetY);
        dc.Transform(in viewTransform);

        // 1. Soft out-of-focus emissive backdrop color fields behind the glass stack
        PaintBackdropFields(dc, isDark, dx: 0f, dy: 0f, intensity: 1.0f);

        // 2. Four thick bevelled clear glass panes rendered back-to-front
        for (int i = 0; i < Panes.Length; i++)
        {
            PaintGlassPane(dc, Panes[i], i, isDark);
        }

        // 3. Subtle edge vignette on far top-right so cropped edges blend naturally with surface border
        if (isDark)
        {
            var topRightAtmosphere = new RadialGradientBrush(
                new Point(DesignWidth * 0.96f, DesignHeight * 0.04f),
                520f,
                [
                    new GradientStop(0f, WithAlpha(FromRgb(0x3D, 0x43, 0xC8), 0.16f)),
                    new GradientStop(1f, WithAlpha(FromRgb(0x3D, 0x43, 0xC8), 0f)),
                ]);
            dc.FillRect(new Rect(0f, 0f, DesignWidth, DesignHeight), new Paint(topRightAtmosphere, BlendMode.Screen));
        }

        dc.Restore();
    }

    private static void PaintBackdropFields(DrawingContext dc, bool isDark, float dx, float dy, float intensity)
    {
        // All emissive color fields are kept strictly toward the right/upper-right/lower-right
        // so the lower-left quadrant (x < 480, y > 780) remains pure calm base tone for the quote.
        if (!isDark)
        {
            // Light mode: airy translucent pastels on warm-cool alabaster base
            // A. Primary luminous blue-violet across top-right
            DrawGlow(dc, 1135f + dx, 185f + dy, 810f,
                WithAlpha(FromRgb(0x5E, 0x5B, 0xE6), 0.86f * intensity),
                WithAlpha(FromRgb(0x88, 0x87, 0xF3), 0.44f * intensity),
                WithAlpha(FromRgb(0xC6, 0xC7, 0xFA), 0.12f * intensity));

            // B. Secondary soft periwinkle halo expanding smoothly left behind Panes 0 & 1
            DrawGlow(dc, 860f + dx, 410f + dy, 590f,
                WithAlpha(FromRgb(0x90, 0x92, 0xF2), 0.34f * intensity),
                WithAlpha(FromRgb(0xC8, 0xCA, 0xF8), 0.14f * intensity),
                WithAlpha(FromRgb(0xF5, 0xF6, 0xFA), 0f));

            // C. Soft coral-rose field behind lower Panes 2 & 3
            DrawGlow(dc, 1125f + dx, 940f + dy, 560f,
                WithAlpha(FromRgb(0xE2, 0x95, 0x80), 0.72f * intensity),
                WithAlpha(FromRgb(0xEE, 0xB4, 0x9F), 0.38f * intensity),
                WithAlpha(FromRgb(0xF6, 0xDC, 0xCC), 0.08f * intensity));

            // D. Warm honey-amber field flowing into lower-right corner
            DrawGlow(dc, 1210f + dx, 1215f + dy, 470f,
                WithAlpha(FromRgb(0xEE, 0xC0, 0x7A), 0.72f * intensity),
                WithAlpha(FromRgb(0xF5, 0xD9, 0xA6), 0.34f * intensity),
                WithAlpha(FromRgb(0xF7, 0xEC, 0xD6), 0f));

            // E. Subtle cool-ivory/pale-sage light absorption glow on far-left face of Pane 0
            DrawGlow(dc, 555f + dx, 440f + dy, 440f,
                WithAlpha(FromRgb(0xEB, 0xF1, 0xE6), 0.48f * intensity),
                WithAlpha(FromRgb(0xF1, 0xF4, 0xEE), 0.18f * intensity),
                WithAlpha(FromRgb(0xF5, 0xF6, 0xFA), 0f));
        }
        else
        {
            // Dark mode: deeper, moodier nocturnal indigo, burnt coral, and warm amber tones
            // A. Deep royal blue-violet top-right
            DrawGlow(dc, 1110f + dx, 210f + dy, 830f,
                WithAlpha(FromRgb(0x31, 0x35, 0xB8), 0.88f * intensity),
                WithAlpha(FromRgb(0x25, 0x28, 0x8C), 0.48f * intensity),
                WithAlpha(FromRgb(0x16, 0x18, 0x46), 0.14f * intensity));

            // B. Secondary indigo diffusion behind Panes 0 & 1
            DrawGlow(dc, 840f + dx, 460f + dy, 580f,
                WithAlpha(FromRgb(0x2A, 0x2F, 0x9C), 0.42f * intensity),
                WithAlpha(FromRgb(0x1A, 0x1D, 0x52), 0.16f * intensity),
                WithAlpha(FromRgb(0x11, 0x12, 0x18), 0f));

            // C. Moody terracotta coral mid-lower right
            DrawGlow(dc, 1105f + dx, 945f + dy, 540f,
                WithAlpha(FromRgb(0xB4, 0x5D, 0x41), 0.78f * intensity),
                WithAlpha(FromRgb(0x88, 0x44, 0x31), 0.42f * intensity),
                WithAlpha(FromRgb(0x42, 0x22, 0x1D), 0.10f * intensity));

            // D. Deep warm amber glow lower-right
            DrawGlow(dc, 1210f + dx, 1225f + dy, 460f,
                WithAlpha(FromRgb(0xBD, 0x8C, 0x3E), 0.74f * intensity),
                WithAlpha(FromRgb(0x8A, 0x62, 0x28), 0.34f * intensity),
                WithAlpha(FromRgb(0x34, 0x26, 0x15), 0f));
        }
    }

    private static void PaintGlassPane(DrawingContext dc, in GlassPaneSpec pane, int index, bool isDark)
    {
        float rad = pane.AngleDeg * (MathF.PI / 180f);
        var paneMatrix = Matrix3x2.CreateRotation(rad) * Matrix3x2.CreateTranslation(pane.OriginX, pane.OriginY);
        var invPaneMatrix = Matrix3x2.CreateTranslation(-pane.OriginX, -pane.OriginY) * Matrix3x2.CreateRotation(-rad);

        var outerRect = new Rect(0f, 0f, pane.Width, pane.Height);
        var outerRR = new RoundRect(outerRect, pane.Radius);

        float t = pane.Thickness;
        var innerRect = outerRect.Inflate(-t);
        var innerRR = new RoundRect(innerRect, MathF.Max(8f, pane.Radius - t * 0.85f));

        // 3D extruded bevel offset (creates real physical slab thickness along the left & bottom-left walls)
        float slabDx = -t * 0.56f;
        float slabDy = t * 0.24f;
        var slabRect = new Rect(slabDx, slabDy, pane.Width, pane.Height);
        var slabRR = new RoundRect(slabRect, pane.Radius);

        dc.Save();
        dc.Transform(in paneMatrix);

        // 1. Subtle ambient shadow cast by the glass slab onto layers behind it
        Color shadowColor = isDark
            ? WithAlpha(FromRgb(0x05, 0x06, 0x0C), 0.44f)
            : WithAlpha(FromRgb(0x30, 0x35, 0x64), 0.08f);
        dc.DrawBoxShadow(outerRR, new BoxShadow(-10f, 16f, 34f, 0f, shadowColor));

        // 2. Extruded 3D thick glass slab edge (visible on left & bottom-left) with dark flag & refracted bands
        dc.Save();
        ReadOnlySpan<GradientStop> slabStops = isDark
            ? [
                new GradientStop(0.00f, WithAlpha(FromRgb(0x05, 0x06, 0x0B), 0.92f)),
                new GradientStop(0.28f, WithAlpha(FromRgb(0x3A, 0x45, 0xBA), 0.65f)),
                new GradientStop(0.58f, WithAlpha(FromRgb(0x10, 0x12, 0x1F), 0.88f)),
                new GradientStop(0.84f, WithAlpha(FromRgb(0xD4, 0x90, 0x56), 0.72f)),
                new GradientStop(1.00f, WithAlpha(FromRgb(0x28, 0x30, 0x80), 0.65f)),
            ]
            : [
                new GradientStop(0.00f, WithAlpha(FromRgb(0x24, 0x28, 0x36), 0.82f)),
                new GradientStop(0.32f, WithAlpha(FromRgb(0x6D, 0x7A, 0xC8), 0.58f)),
                new GradientStop(0.62f, WithAlpha(FromRgb(0x2C, 0x32, 0x44), 0.78f)),
                new GradientStop(0.84f, WithAlpha(FromRgb(0xC9, 0x8F, 0x6E), 0.62f)),
                new GradientStop(1.00f, WithAlpha(FromRgb(0x60, 0x6A, 0xB8), 0.56f)),
            ];
        var slabRimGrad = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(pane.Width * 0.45f, pane.Height),
            slabStops);
        dc.StrokeRoundRect(slabRR, new Paint(slabRimGrad), new Stroke(t * 0.72f));
        dc.Restore();

        // 3. Refracted glass body (clipped to outer pane silhouette)
        dc.Save();
        dc.ClipRoundRect(outerRR);

        // 3a. Re-render the backdrop fields displaced & slightly magnified (simulating IOR 1.5 glass refraction)
        dc.Save();
        dc.Transform(in invPaneMatrix);
        var refractMatrix =
            Matrix3x2.CreateTranslation(-DesignWidth * 0.75f, -DesignHeight * 0.5f) *
            Matrix3x2.CreateScale(pane.RefractScale, pane.RefractScale) *
            Matrix3x2.CreateTranslation(DesignWidth * 0.75f + pane.RefractDx, DesignHeight * 0.5f + pane.RefractDy);
        dc.Transform(in refractMatrix);
        // Subtle base lift/shift so the pane boundary reads clearly even in calm regions
        dc.FillRect(
            new Rect(-200f, -200f, DesignWidth + 400f, DesignHeight + 400f),
            isDark
                ? WithAlpha(FromRgb(0x13, 0x15, 0x22), 0.30f)
                : WithAlpha(FromRgb(0xF3, 0xF5, 0xF0), pane.CoolTintAlpha));
        PaintBackdropFields(dc, isDark, dx: pane.RefractDx * 0.65f, dy: pane.RefractDy * 0.65f, intensity: isDark ? 0.58f : 0.44f);
        dc.Restore();

        // 3b. Subtle optical glass body gradient (faint cool absorption + studio strip-light sheen)
        ReadOnlySpan<GradientStop> bodyStops = isDark
            ? [
                new GradientStop(0.00f, WithAlpha(FromRgb(0xD8, 0xE2, 0xFF), 0.055f)),
                new GradientStop(0.28f, WithAlpha(FromRgb(0x74, 0x82, 0xE8), 0.030f)),
                new GradientStop(0.65f, WithAlpha(FromRgb(0x0A, 0x0C, 0x16), 0.075f)),
                new GradientStop(1.00f, WithAlpha(FromRgb(0xFF, 0xC4, 0x88), 0.045f)),
            ]
            : [
                new GradientStop(0.00f, WithAlpha(FromRgb(0xFF, 0xFF, 0xFA), 0.34f)),
                new GradientStop(0.32f, WithAlpha(FromRgb(0xEE, 0xF3, 0xEE), 0.14f)),
                new GradientStop(0.66f, WithAlpha(FromRgb(0xFF, 0xFF, 0xFF), 0.04f)),
                new GradientStop(1.00f, WithAlpha(FromRgb(0xFF, 0xF4, 0xEA), 0.16f)),
            ];
        var bodyGlaze = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(pane.Width, pane.Height * 0.85f),
            bodyStops);
        dc.FillRoundRect(outerRR, new Paint(bodyGlaze));

        // 3c. Diagonal studio soft-strip reflection across glass face
        var stripSheen = new LinearGradientBrush(
            new Point(pane.Width * 0.08f, 0f),
            new Point(pane.Width * 0.72f, pane.Height * 0.62f),
            [
                new GradientStop(0.00f, WithAlpha(Color.White, 0f)),
                new GradientStop(0.34f, WithAlpha(Color.White, isDark ? 0.05f : 0.22f)),
                new GradientStop(0.46f, WithAlpha(Color.White, isDark ? 0.015f : 0.08f)),
                new GradientStop(1.00f, WithAlpha(Color.White, 0f)),
            ]);
        dc.FillRoundRect(outerRR, new Paint(stripSheen, BlendMode.Screen));

        // 3d. Internal chamfer refraction band (concentrated color trapped inside the thick bevelled rim)
        ReadOnlySpan<GradientStop> bevelStops = isDark
            ? [
                new GradientStop(0.00f, WithAlpha(FromRgb(0x6D, 0x7A, 0xFF), 0.56f)),
                new GradientStop(0.38f, WithAlpha(FromRgb(0x3B, 0x45, 0xD8), 0.36f)),
                new GradientStop(0.72f, WithAlpha(FromRgb(0xE0, 0x82, 0x52), 0.62f)),
                new GradientStop(1.00f, WithAlpha(FromRgb(0xF5, 0xBD, 0x62), 0.68f)),
            ]
            : [
                new GradientStop(0.00f, WithAlpha(FromRgb(0x6B, 0x72, 0xEA), 0.44f)),
                new GradientStop(0.40f, WithAlpha(FromRgb(0x88, 0x90, 0xF2), 0.34f)),
                new GradientStop(0.74f, WithAlpha(FromRgb(0xE0, 0x94, 0x78), 0.50f)),
                new GradientStop(1.00f, WithAlpha(FromRgb(0xEC, 0xB8, 0x72), 0.54f)),
            ];
        var bevelTrappedColor = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(pane.Width * 0.85f, pane.Height),
            bevelStops);
        dc.StrokeRoundRect(new RoundRect(outerRect.Inflate(-t * 0.55f), MathF.Max(8f, pane.Radius - t * 0.5f)),
            new Paint(bevelTrappedColor), new Stroke(t * 1.15f));

        // 3e. Chromatic edge dispersion (cool cyan-indigo fringe offset one side, warm coral-amber opposite)
        Color coolDispersion = isDark
            ? WithAlpha(FromRgb(0x5A, 0x8A, 0xFF), 0.46f)
            : WithAlpha(FromRgb(0x5B, 0x78, 0xF2), 0.36f);
        Color warmDispersion = isDark
            ? WithAlpha(FromRgb(0xFF, 0xAC, 0x66), 0.48f * (0.55f + 0.45f * pane.WarmRimBias))
            : WithAlpha(FromRgb(0xF0, 0x9E, 0x6B), 0.34f * (0.55f + 0.45f * pane.WarmRimBias));
        dc.StrokeRoundRect(
            new RoundRect(new Rect(-2.2f, 1.4f, pane.Width, pane.Height).Inflate(-t * 0.62f), MathF.Max(8f, pane.Radius - t * 0.55f)),
            coolDispersion,
            new Stroke(3.2f));
        dc.StrokeRoundRect(
            new RoundRect(new Rect(2.2f, -1.4f, pane.Width, pane.Height).Inflate(-t * 0.62f), MathF.Max(8f, pane.Radius - t * 0.55f)),
            warmDispersion,
            new Stroke(2.8f));

        // 3f. Internal dark negative-fill flag shadow band along left edge (gives crisp glass thickness!)
        var leftFlagGrad = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(t * 2.2f, 0f),
            [
                new GradientStop(0.00f, WithAlpha(isDark ? FromRgb(0x04, 0x05, 0x0A) : FromRgb(0x18, 0x1C, 0x28), isDark ? 0.80f : 0.46f)),
                new GradientStop(0.35f, WithAlpha(isDark ? FromRgb(0x1D, 0x22, 0x45) : FromRgb(0x4C, 0x54, 0x7A), isDark ? 0.34f : 0.16f)),
                new GradientStop(1.00f, WithAlpha(Color.Black, 0f)),
            ]);
        dc.FillRect(new Rect(0f, 0f, t * 2.4f, pane.Height), new Paint(leftFlagGrad));

        // 3g. Bottom-left internal refraction caustic striations (characteristic thick glass edge banding)
        float striationTop = pane.Height * 0.72f;
        float striationBottom = pane.Height - pane.Radius * 0.55f;
        for (int s = 0; s < 7; s++)
        {
            float y = striationTop + (striationBottom - striationTop) * (s / 6f);
            Color bandColor = (s % 2 == 0)
                ? WithAlpha(isDark ? FromRgb(0x9A, 0xB8, 0xFF) : FromRgb(0x28, 0x30, 0x48), isDark ? 0.42f : 0.36f)
                : WithAlpha(isDark ? FromRgb(0xFF, 0xC6, 0x86) : FromRgb(0xFF, 0xFF, 0xFF), isDark ? 0.38f : 0.66f);
            dc.DrawLine(new Point(1.5f, y), new Point(t * 0.92f, y + 2.5f), bandColor, new Stroke(2.2f));
        }

        dc.Restore(); // end pane body clip

        // 4. Inner bevel wall specular rim (crisp double-wall optical chamfer)
        ReadOnlySpan<GradientStop> innerRimStops = isDark
            ? [
                new GradientStop(0.00f, WithAlpha(FromRgb(0xE8, 0xC4, 0x9C), 0.72f * (0.45f + 0.55f * pane.WarmRimBias))),
                new GradientStop(0.24f, WithAlpha(FromRgb(0xC2, 0xCE, 0xFF), 0.52f)),
                new GradientStop(0.55f, WithAlpha(FromRgb(0x3B, 0x44, 0x8C), 0.32f)),
                new GradientStop(0.84f, WithAlpha(FromRgb(0xF6, 0xC6, 0x86), 0.68f)),
                new GradientStop(1.00f, WithAlpha(FromRgb(0x9E, 0xB4, 0xFF), 0.56f)),
            ]
            : [
                new GradientStop(0.00f, WithAlpha(Color.White, 0.94f)),
                new GradientStop(0.28f, WithAlpha(FromRgb(0xE8, 0xEC, 0xFF), 0.76f)),
                new GradientStop(0.56f, WithAlpha(FromRgb(0x76, 0x80, 0xB8), 0.42f)),
                new GradientStop(0.85f, WithAlpha(Color.White, 0.88f)),
                new GradientStop(1.00f, WithAlpha(FromRgb(0xE8, 0xD8, 0xC8), 0.74f)),
            ];
        var innerRimGrad = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(pane.Width, pane.Height),
            innerRimStops);
        dc.StrokeRoundRect(innerRR, new Paint(innerRimGrad), new Stroke(2.4f));

        // 5. Outer studio rim: crisp black negative-fill flag contour + razor-bright specular strip-light highlights
        ReadOnlySpan<GradientStop> outerContourStops = isDark
            ? [
                new GradientStop(0.00f, WithAlpha(FromRgb(0x04, 0x05, 0x0A), 0.96f)),
                new GradientStop(0.14f, WithAlpha(FromRgb(0x64, 0x72, 0xE8), 0.64f)),
                new GradientStop(0.45f, WithAlpha(FromRgb(0xF0, 0xC2, 0x90), 0.78f * (0.5f + 0.5f * pane.WarmRimBias))),
                new GradientStop(0.78f, WithAlpha(FromRgb(0xF6, 0xF8, 0xFF), 0.88f)),
                new GradientStop(1.00f, WithAlpha(FromRgb(0x16, 0x1A, 0x38), 0.85f)),
            ]
            : [
                new GradientStop(0.00f, WithAlpha(FromRgb(0x1E, 0x22, 0x30), 0.84f)),
                new GradientStop(0.16f, WithAlpha(FromRgb(0x56, 0x62, 0x94), 0.56f)),
                new GradientStop(0.48f, WithAlpha(Color.White, 0.95f)),
                new GradientStop(0.82f, WithAlpha(FromRgb(0xFF, 0xFA, 0xF4), 0.96f)),
                new GradientStop(1.00f, WithAlpha(FromRgb(0x36, 0x3E, 0x5E), 0.72f)),
            ];
        var outerContourGrad = new LinearGradientBrush(
            new Point(0f, pane.Height * 0.25f),
            new Point(pane.Width * 0.92f, pane.Height * 0.12f),
            outerContourStops);
        dc.StrokeRoundRect(outerRR, new Paint(outerContourGrad), new Stroke(3.2f));

        // 6. Bright top-edge specular strip-light glint (gives the unmistakable studio glass gleam)
        float glintY = 1.6f;
        var topGlint = new LinearGradientBrush(
            new Point(pane.Radius * 0.6f, glintY),
            new Point(pane.Width - pane.Radius * 0.6f, glintY),
            [
                new GradientStop(0.00f, WithAlpha(Color.White, 0f)),
                new GradientStop(0.20f, WithAlpha(isDark ? FromRgb(0xFF, 0xD2, 0x9B) : Color.White, isDark ? 0.78f : 0.95f)),
                new GradientStop(0.55f, WithAlpha(Color.White, isDark ? 0.58f : 0.88f)),
                new GradientStop(0.88f, WithAlpha(isDark ? FromRgb(0xD8, 0xE6, 0xFF) : Color.White, isDark ? 0.88f : 0.96f)),
                new GradientStop(1.00f, WithAlpha(Color.White, 0f)),
            ]);
        dc.DrawLine(
            new Point(pane.Radius * 0.7f, glintY),
            new Point(pane.Width - pane.Radius * 0.7f, glintY),
            new Paint(topGlint, BlendMode.Screen),
            new Stroke(3.4f, StrokeCap.Round));

        // 7. Bottom-edge refracted specular rim glint (especially luminous on Panes 1..3 where coral/amber hits!)
        float botY = pane.Height - 2.0f;
        var botGlint = new LinearGradientBrush(
            new Point(pane.Radius * 0.5f, botY),
            new Point(pane.Width - pane.Radius * 0.5f, botY),
            [
                new GradientStop(0.00f, WithAlpha(Color.White, 0f)),
                new GradientStop(0.24f, WithAlpha(isDark ? FromRgb(0x7B, 0x94, 0xFF) : FromRgb(0x6D, 0x7A, 0xE8), isDark ? 0.72f : 0.55f)),
                new GradientStop(0.62f, WithAlpha(isDark ? FromRgb(0xFF, 0xBE, 0x7A) : Color.White, isDark ? 0.74f : 0.88f)),
                new GradientStop(1.00f, WithAlpha(Color.White, 0f)),
            ]);
        dc.DrawLine(
            new Point(pane.Radius * 0.6f, botY),
            new Point(pane.Width - pane.Radius * 0.6f, botY),
            new Paint(botGlint, BlendMode.Screen),
            new Stroke(3.2f, StrokeCap.Round));

        // 8. Corner specular catchlights (curved chamfer highlights on visible TL and BL rounded corners)
        if (index >= 1)
        {
            PaintCornerCatchlight(dc, pane.Radius * 0.34f, pane.Radius * 0.34f, 34f, isDark, warm: true);
        }
        PaintCornerCatchlight(dc, pane.Radius * 0.34f, pane.Height - pane.Radius * 0.34f, 32f, isDark, warm: index >= 2);

        dc.Restore();
    }

    private static void PaintCornerCatchlight(DrawingContext dc, float cx, float cy, float radius, bool isDark, bool warm)
    {
        Color core = warm
            ? (isDark ? FromRgb(0xFF, 0xD4, 0x9E) : FromRgb(0xFF, 0xFF, 0xFF))
            : (isDark ? FromRgb(0xB4, 0xC8, 0xFF) : FromRgb(0xFF, 0xFF, 0xFF));
        var brush = new RadialGradientBrush(
            new Point(cx, cy),
            radius,
            [
                new GradientStop(0.0f, WithAlpha(core, isDark ? 0.55f : 0.72f)),
                new GradientStop(0.5f, WithAlpha(core, isDark ? 0.16f : 0.24f)),
                new GradientStop(1.0f, WithAlpha(core, 0f)),
            ]);
        dc.FillCircle(new Point(cx, cy), radius, new Paint(brush, BlendMode.Screen));
    }

    private static void DrawGlow(DrawingContext dc, float cx, float cy, float radius, Color inner, Color mid, Color outer)
    {
        var brush = new RadialGradientBrush(
            new Point(cx, cy),
            radius,
            [
                new GradientStop(0.00f, inner),
                new GradientStop(0.46f, mid),
                new GradientStop(0.78f, outer),
                new GradientStop(1.00f, WithAlpha(outer, 0f)),
            ]);
        dc.FillCircle(new Point(cx, cy), radius, new Paint(brush));
    }

    /// <summary>
    /// Paints the signed-in confirmation badge: a crisp 1px hairline ring with an animated drawn checkmark
    /// whose stroke progresses smoothly from 0 to 1.
    /// </summary>
    public static void PaintCheckRing(DrawingContext dc, Rect bounds, float progress, ArcDesignTokens tokens)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        float size = MathF.Min(bounds.Width, bounds.Height);
        float cx = bounds.X + bounds.Width * 0.5f;
        float cy = bounds.Y + bounds.Height * 0.5f;
        float r = size * 0.5f - 1.25f;

        // Hairline ring via GPU analytic SDF fast path (zero PathBuilder allocation)
        var ringRound = new RoundRect(new Rect(cx - r, cy - r, r * 2f, r * 2f), r);
        dc.StrokeRoundRect(ringRound, tokens.BorderStrong, s_checkRingStroke);

        float p = Math.Clamp(progress, 0f, 1f);
        if (p <= 0.005f)
        {
            return;
        }

        // Checkmark geometry scaled cleanly to the ring (matches 48px icon proportions)
        float scale = size / 48f;
        var p0 = new Point(cx - 8.5f * scale, cy + 0.5f * scale);
        var p1 = new Point(cx - 2.5f * scale, cy + 6.5f * scale);
        var p2 = new Point(cx + 9.5f * scale, cy - 6.0f * scale);

        float len1 = Distance(p0, p1);
        float len2 = Distance(p1, p2);
        float total = len1 + len2;
        float drawn = total * p;

        var pb = t_checkPath ??= new PathBuilder();
        pb.Clear();
        pb.MoveTo(p0);
        if (drawn <= len1)
        {
            float t = drawn / MathF.Max(0.001f, len1);
            pb.LineTo(Lerp(p0, p1, t));
        }
        else
        {
            pb.LineTo(p1);
            float t = Math.Clamp((drawn - len1) / MathF.Max(0.001f, len2), 0f, 1f);
            pb.LineTo(Lerp(p1, p2, t));
        }

        dc.StrokePath(
            pb.ToPathShared(),
            tokens.Foreground,
            new Stroke(MathF.Max(1.6f, 2.0f * scale), StrokeCap.Round, StrokeJoin.Round));
    }

    private static float Distance(Point a, Point b)
    {
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static Point Lerp(Point a, Point b, float t)
        => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

    private static Color FromRgb(byte r, byte g, byte b)
        => new(r / 255f, g / 255f, b / 255f, 1f);

    private static Color WithAlpha(Color c, float alpha)
        => new(c.R, c.G, c.B, Math.Clamp(alpha, 0f, 1f));
}
