using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Procedural editorial landscape photography and distortion-free crop renderer for <see cref="LightboxGallery"/>,
/// ported 1:1 from official ArcGallery <c>PhotosDemoArt.PaintScene</c> and <c>PhotosDemoData.Landscapes</c>.
/// Supports real <see cref="Bitmap"/> images, custom vector painters, and all 12 offline ArcGallery landscapes.
/// </summary>
internal static class LightboxGalleryArt
{
    internal sealed record LandscapePalette(
        string Name,
        Color SkyTop,
        Color SkyBottom,
        Color Sun,
        Color Far,
        Color Mid,
        Color Near,
        Color Ground,
        bool Water = false,
        bool Stars = false,
        bool Trees = false,
        double SunHeight = 0.32);

    private static readonly LandscapePalette[] s_palettes =
    [
        new("Dawn ridge",   Rgb(0xF6, 0xC9, 0xA8), Rgb(0xFC, 0xE8, 0xD2), Rgb(0xFF, 0xF4, 0xE0), Rgb(0xC9, 0x9A, 0x9E), Rgb(0x8F, 0x6E, 0x86), Rgb(0x4E, 0x45, 0x60), Rgb(0x2F, 0x2B, 0x3D)),
        new("Harbour dusk", Rgb(0x2E, 0x3E, 0x6E), Rgb(0xF0, 0x9A, 0x6B), Rgb(0xFF, 0xD7, 0xA3), Rgb(0x5B, 0x5A, 0x86), Rgb(0x3F, 0x44, 0x70), Rgb(0x2A, 0x2F, 0x52), Rgb(0x1E, 0x27, 0x46), Water: true, SunHeight: 0.52),
        new("Pine valley",  Rgb(0xBF, 0xE0, 0xE4), Rgb(0xEE, 0xF6, 0xEC), Rgb(0xFF, 0xFF, 0xFF), Rgb(0x9C, 0xC3, 0xB6), Rgb(0x5E, 0x94, 0x81), Rgb(0x2F, 0x61, 0x52), Rgb(0x1F, 0x42, 0x37), Trees: true),
        new("Dune noon",    Rgb(0x7D, 0xB8, 0xE8), Rgb(0xD8, 0xEC, 0xF7), Rgb(0xFF, 0xF8, 0xE1), Rgb(0xE9, 0xC4, 0x8E), Rgb(0xD9, 0xA0, 0x66), Rgb(0xB9, 0x7A, 0x43), Rgb(0x9A, 0x5F, 0x33), SunHeight: 0.18),
        new("Night pass",   Rgb(0x0C, 0x14, 0x30), Rgb(0x26, 0x30, 0x5E), Rgb(0xF3, 0xF0, 0xD8), Rgb(0x2C, 0x3A, 0x6B), Rgb(0x1F, 0x2A, 0x52), Rgb(0x14, 0x1C, 0x3B), Rgb(0x0B, 0x10, 0x28), Stars: true, SunHeight: 0.20),
        new("Meadow",       Rgb(0x9F, 0xD3, 0xF0), Rgb(0xE6, 0xF4, 0xF9), Rgb(0xFF, 0xFD, 0xF2), Rgb(0xA9, 0xC9, 0x8E), Rgb(0x7D, 0xB0, 0x6A), Rgb(0x4F, 0x8F, 0x48), Rgb(0x3C, 0x7A, 0x3A), Trees: true, SunHeight: 0.16),
        new("Snow peaks",   Rgb(0xB9, 0xCC, 0xE6), Rgb(0xEE, 0xF3, 0xFA), Rgb(0xFF, 0xFF, 0xFF), Rgb(0xDC, 0xE5, 0xF0), Rgb(0xAF, 0xC0, 0xD6), Rgb(0x7D, 0x91, 0xAE), Rgb(0xE9, 0xEE, 0xF5)),
        new("Still lake",   Rgb(0xF2, 0xB7, 0xA6), Rgb(0xF9, 0xDC, 0xC4), Rgb(0xFF, 0xF1, 0xDD), Rgb(0xB9, 0x8C, 0x9A), Rgb(0x7F, 0x6A, 0x86), Rgb(0x4D, 0x4A, 0x6A), Rgb(0x3A, 0x3B, 0x5C), Water: true, SunHeight: 0.46),
        new("Canyon",       Rgb(0xF4, 0xA2, 0x61), Rgb(0xFB, 0xD9, 0xA0), Rgb(0xFF, 0xF0, 0xC9), Rgb(0xD9, 0x77, 0x4B), Rgb(0xB4, 0x57, 0x3A), Rgb(0x7F, 0x3B, 0x2C), Rgb(0x5C, 0x2A, 0x22), SunHeight: 0.22),
        new("Aurora",       Rgb(0x06, 0x18, 0x2A), Rgb(0x0F, 0x3C, 0x4C), Rgb(0x9E, 0xF0, 0xC9), Rgb(0x17, 0x3B, 0x4F), Rgb(0x10, 0x29, 0x3A), Rgb(0x0A, 0x1C, 0x29), Rgb(0x07, 0x14, 0x20), Stars: true, SunHeight: 0.12),
        new("Lagoon",       Rgb(0x5E, 0xC6, 0xD9), Rgb(0xC9, 0xF0, 0xEE), Rgb(0xFF, 0xFB, 0xEA), Rgb(0x7F, 0xCB, 0xB7), Rgb(0x3F, 0xA6, 0x8F), Rgb(0x1F, 0x7F, 0x6E), Rgb(0x2A, 0xA3, 0xB5), Water: true, SunHeight: 0.14),
        new("Fog hills",    Rgb(0xC9, 0xCD, 0xD3), Rgb(0xEC, 0xED, 0xEF), Rgb(0xF7, 0xF7, 0xF5), Rgb(0xB5, 0xB9, 0xC0), Rgb(0x92, 0x98, 0xA3), Rgb(0x6B, 0x72, 0x80), Rgb(0x55, 0x5B, 0x66), SunHeight: 0.40),
    ];

    private static readonly string[] s_captions =
    [
        "First light on the ridge, from the hut at 2,100 m",
        "Boats coming home as the harbour lights come on",
        "Pine valley after the rain",
        "Wind lines on the dunes at noon",
        "Clear night over the pass",
        "Wildflowers along the old cart road",
        "Fresh snow on the three sisters",
        "The lake before the wind gets up",
        "Late sun in the red canyon",
        "Green lights over the fjord",
        "Shallow water at the lagoon",
        "Morning fog in the low hills",
    ];

    private static readonly (int Width, int Height)[] s_shapes =
    [
        (900, 600), (600, 800), (900, 600), (1000, 560), (700, 700), (900, 600),
        (600, 900), (900, 600), (800, 600), (1000, 500), (900, 675), (640, 800),
    ];

    private static IReadOnlyList<LightboxGalleryImage>? s_defaultLandscapes;

    public static int SceneCount => s_palettes.Length;

    /// <summary>The official twelve ArcGallery landscapes with captions and mixed portrait/landscape/square aspect ratios.</summary>
    public static IReadOnlyList<LightboxGalleryImage> DefaultLandscapes => s_defaultLandscapes ??= BuildDefaultLandscapes();

    private static IReadOnlyList<LightboxGalleryImage> BuildDefaultLandscapes()
    {
        var items = new LightboxGalleryImage[s_palettes.Length];
        for (int i = 0; i < s_palettes.Length; i++)
        {
            var (w, h) = s_shapes[i];
            items[i] = new LightboxGalleryImage
            {
                Id = $"landscape-{i + 1}",
                Title = s_palettes[i].Name,
                Caption = s_captions[i],
                AspectRatio = (double)w / h,
                SceneIndex = i,
            };
        }
        return items;
    }

    /// <summary>
    /// Resolves the natural width/height aspect ratio of <paramref name="image"/>: prefers an explicit
    /// <see cref="LightboxGalleryImage.AspectRatio"/>, then natural bitmap dimensions, then default 1.45.
    /// </summary>
    public static double ResolveNaturalAspectRatio(LightboxGalleryImage image)
    {
        if (image.HasExplicitAspectRatio && double.IsFinite(image.AspectRatio) && image.AspectRatio > 0.0)
        {
            return image.AspectRatio;
        }
        var bmp = image.Source ?? image.Thumbnail;
        if (bmp is { Width: > 0, Height: > 0 })
        {
            return (double)bmp.Width / bmp.Height;
        }
        return double.IsFinite(image.AspectRatio) && image.AspectRatio > 0.0 ? image.AspectRatio : 1.45;
    }

    /// <summary>
    /// Paints <paramref name="image"/> into <paramref name="dest"/> using distortion-free UniformToFill
    /// center-cropping (so a square tile or a mid-flight stretched box always reveals the undistorted photo crop).
    /// </summary>
    public static void PaintCropped(
        DrawingContext dc,
        Rect dest,
        LightboxGalleryImage image,
        int fallbackIndex,
        bool preferThumbnail,
        float cornerRadius = 0f,
        float opacity = 1f)
    {
        if (dest.Width <= 0.1f || dest.Height <= 0.1f || opacity <= 0.001f)
        {
            return;
        }

        dc.Save();
        if (cornerRadius > 0.05f)
        {
            float r = MathF.Min(cornerRadius, MathF.Min(dest.Width, dest.Height) * 0.5f);
            dc.ClipRoundRect(new RoundRect(dest, r));
        }
        else
        {
            dc.ClipRect(dest);
        }

        var bmp = preferThumbnail ? (image.Thumbnail ?? image.Source) : (image.Source ?? image.Thumbnail);
        if (bmp is { Width: > 0, Height: > 0 })
        {
            double destRatio = dest.Width / (double)dest.Height;
            Rect src = LightboxFlightMath.ComputeCropRect(bmp.Width, bmp.Height, destRatio);
            dc.DrawImage(bmp, src, dest, ImageSampling.Linear, opacity);
            dc.Restore();
            return;
        }

        // Virtual natural frame mapped UniformToFill onto dest (distortion-free crop expansion during flight!).
        double naturalRatio = ResolveNaturalAspectRatio(image);
        float destW = dest.Width;
        float destH = dest.Height;
        double destAspect = destW / (double)destH;

        float virtualW;
        float virtualH;
        if (naturalRatio > destAspect)
        {
            virtualH = destH;
            virtualW = (float)(destH * naturalRatio);
        }
        else
        {
            virtualW = destW;
            virtualH = (float)(destW / naturalRatio);
        }

        Rect virtualRect = new(
            dest.X + (destW - virtualW) * 0.5f,
            dest.Y + (destH - virtualH) * 0.5f,
            virtualW,
            virtualH);

        if (opacity < 0.999f)
        {
            dc.PushLayer(new LayerOptions(opacity));
        }

        if (image.Painter is { } painter)
        {
            dc.Translate(virtualRect.X, virtualRect.Y);
            painter(dc, new Rect(0f, 0f, virtualRect.Width, virtualRect.Height));
        }
        else
        {
            int sceneIdx = image.SceneIndex ?? fallbackIndex;
            PaintLandscapeScene(dc, virtualRect, sceneIdx, image.AccentColor);
        }

        if (opacity < 0.999f)
        {
            dc.PopLayer();
        }

        dc.Restore();
    }

    /// <summary>Deterministic noise matching <c>PhotosDemoArt.Noise</c>.</summary>
    private static double Noise(int seed, int i)
    {
        double x = Math.Sin(seed * 12.9898 + i * 78.233) * 43758.5453;
        return x - Math.Floor(x);
    }

    /// <summary>
    /// Exact 1:1 vector port of <c>PhotosDemoArt.PaintScene</c> with Retina-crisp radial sun glow,
    /// layered mountain ridges, starfield, aurora ribbons, water glints, and conifer trees.
    /// </summary>
    public static void PaintLandscapeScene(DrawingContext dc, Rect bounds, int sceneIndex, Color? accentOverride = null)
    {
        int safeIdx = ((sceneIndex % s_palettes.Length) + s_palettes.Length) % s_palettes.Length;
        var p = s_palettes[safeIdx];

        Color skyTop = accentOverride is { } accent
            ? ArcSpecialParts.LerpColor(p.SkyTop, accent, 0.45f)
            : p.SkyTop;

        float x0 = bounds.X;
        float y0 = bounds.Y;
        float w = bounds.Width;
        float h = bounds.Height;
        float horizon = h * 0.62f;

        // 1. Sky vertical gradient
        var skyBrush = new LinearGradientBrush(
            new Point(x0 + w * 0.5f, y0),
            new Point(x0 + w * 0.5f, y0 + horizon + 2f),
            [new GradientStop(0f, skyTop), new GradientStop(1f, p.SkyBottom)]);
        dc.FillRect(new Rect(x0, y0, w, horizon + 2f), new Paint(skyBrush));

        // 2. Stars (Night pass & Aurora)
        if (p.Stars)
        {
            Color starColor = ArcSpecialParts.WithAlpha(Color.White, 0.80f);
            float scaleFactor = MathF.Max(0.45f, MathF.Min(w, h) / 600f);
            for (int i = 0; i < 90; i++)
            {
                float r = (float)(0.6 + Noise(safeIdx, i * 3) * 1.6) * scaleFactor;
                float sx = x0 + (float)(Noise(safeIdx, i) * w);
                float sy = y0 + (float)(Noise(safeIdx, i + 500) * horizon * 0.80);
                dc.FillCircle(new Point(sx, sy), MathF.Max(0.55f, r), starColor);
            }
        }

        // 3. Aurora wave bands
        if (safeIdx == 9)
        {
            for (int band = 0; band < 3; band++)
            {
                var pb = new PathBuilder();
                pb.MoveTo(x0, y0 + h * (0.22f + band * 0.06f));
                const int steps = 28;
                for (int s = 0; s <= steps; s++)
                {
                    float t = (float)s / steps;
                    float px = x0 + t * w;
                    float py = y0 + h * (0.18f + band * 0.07f) + MathF.Sin(t * 7f + band) * h * 0.05f;
                    pb.LineTo(px, py);
                }
                pb.LineTo(x0 + w, y0 + h * (0.42f + band * 0.04f));
                pb.LineTo(x0, y0 + h * (0.42f + band * 0.04f));
                pb.Close();
                dc.FillPath(pb.ToPath(), ArcSpecialParts.WithAlpha(p.Sun, 0.16f - band * 0.03f));
            }
        }

        // 4. Sun + soft radial halo
        float sunRadius = MathF.Min(w, h) * 0.075f;
        var sunCenter = new Point(
            x0 + (float)(w * (0.28 + Noise(safeIdx, 7) * 0.44)),
            y0 + (float)(h * p.SunHeight));

        float haloR = sunRadius * 2.15f;
        var haloBrush = new RadialGradientBrush(
            sunCenter,
            haloR,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(p.Sun, 0.36f)),
                new GradientStop(0.55f, ArcSpecialParts.WithAlpha(p.Sun, 0.14f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(p.Sun, 0f)),
            ]);
        dc.FillCircle(sunCenter, haloR, new Paint(haloBrush));
        dc.FillCircle(sunCenter, sunRadius, p.Sun);

        // 5. Far and mid mountain ridges
        PaintRidge(dc, x0, y0, w, horizon, h * 0.26f, p.Far, safeIdx, 0, 9);
        PaintRidge(dc, x0, y0, w, horizon + h * 0.04f, h * 0.20f, p.Mid, safeIdx, 1, 7);

        // 6. Water body with tapered shoreline headland & shimmering sun glints (Harbour dusk, Still lake, Lagoon)
        if (p.Water)
        {
            float waterTop = y0 + horizon + h * 0.06f;
            float waterH = MathF.Max(1f, y0 + h - waterTop);
            Color deepWater = new(p.Ground.R * 0.5f, p.Ground.G * 0.5f, p.Ground.B * 0.5f, 1f);
            var waterBrush = new LinearGradientBrush(
                new Point(x0 + w * 0.5f, waterTop),
                new Point(x0 + w * 0.5f, y0 + h),
                [new GradientStop(0f, p.Ground), new GradientStop(1f, deepWater)]);
            dc.FillRect(new Rect(x0, waterTop, w, waterH), new Paint(waterBrush));

            // Tapered shoreline headland on the left that slopes naturally down into the water.
            PaintHeadland(dc, x0, y0, w * 0.42f, horizon + h * 0.07f, h * 0.09f, p.Near, safeIdx);

            // Shimmering sun path on the water surface.
            float glintCenterX = MathF.Max(sunCenter.X, x0 + w * 0.50f);
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                float gy = y0 + horizon + h * (0.095f + i * 0.028f);
                float half = sunRadius * (0.95f - i * 0.075f);
                float gh = MathF.Max(1.2f, h * 0.0085f);
                float alpha = 0.54f - t * 0.24f;
                float jitter = (float)(Noise(safeIdx + 3, i) - 0.5) * sunRadius * 0.35f;
                dc.FillRoundRect(
                    new RoundRect(new Rect(glintCenterX + jitter - half, gy, half * 2f, gh), gh * 0.5f),
                    ArcSpecialParts.WithAlpha(p.Sun, alpha));
            }
            return;
        }

        // 7. Foreground ridge + ground
        PaintRidge(dc, x0, y0, w, horizon + h * 0.12f, h * 0.16f, p.Near, safeIdx, 2, 5);
        float groundTop = y0 + horizon + h * 0.24f;
        dc.FillRect(new Rect(x0, groundTop, w, MathF.Max(1f, y0 + h - groundTop)), p.Ground);

        // 8. Conifer pine tree silhouettes (Pine valley, Meadow)
        if (p.Trees)
        {
            for (int i = 0; i < 16; i++)
            {
                float tx = x0 + (float)(Noise(safeIdx, i + 40) * w);
                float baseY = y0 + horizon + h * (float)(0.20 + Noise(safeIdx, i + 80) * 0.18);
                float tall = h * (float)(0.08 + Noise(safeIdx, i + 120) * 0.10);
                var pb = new PathBuilder();
                pb.MoveTo(tx, baseY - tall);
                pb.LineTo(tx + tall * 0.32f, baseY);
                pb.LineTo(tx - tall * 0.32f, baseY);
                pb.Close();
                dc.FillPath(pb.ToPath(), p.Ground);
            }
        }
    }

    private static void PaintRidge(
        DrawingContext dc,
        float x0,
        float y0,
        float w,
        float baseY,
        float amplitude,
        Color color,
        int seed,
        int layer,
        int peaks)
    {
        var pb = new PathBuilder();
        pb.MoveTo(x0, y0 + baseY + amplitude);
        for (int i = 0; i <= peaks; i++)
        {
            float px = x0 + w * i / peaks;
            double factor = (0.25 + Noise(seed * 7 + layer, i) * 0.75) * (i % 2 == 0 ? 1.0 : 0.55);
            float py = y0 + baseY - (float)(amplitude * factor);
            pb.LineTo(px, py);
        }
        pb.LineTo(x0 + w, y0 + baseY + amplitude * 3f);
        pb.LineTo(x0, y0 + baseY + amplitude * 3f);
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }

    private static void PaintHeadland(
        DrawingContext dc,
        float x0,
        float y0,
        float width,
        float waterlineY,
        float amplitude,
        Color color,
        int seed)
    {
        const int steps = 5;
        var pb = new PathBuilder();
        pb.MoveTo(x0, y0 + waterlineY + amplitude * 0.65f);
        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            float taper = 1f - t * t;
            float px = x0 + width * t;
            double factor = (0.35 + Noise(seed * 7 + 2, i) * 0.65) * taper;
            float py = y0 + waterlineY - (float)(amplitude * factor);
            pb.LineTo(px, py);
        }
        pb.LineTo(x0 + width * 1.04f, y0 + waterlineY + amplitude * 0.25f);
        pb.LineTo(x0, y0 + waterlineY + amplitude * 0.65f);
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }

    private static Color Rgb(byte r, byte g, byte b) => new(r / 255f, g / 255f, b / 255f, 1f);
}
