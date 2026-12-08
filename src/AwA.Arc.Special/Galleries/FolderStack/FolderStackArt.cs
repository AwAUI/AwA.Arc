using System;
using System.Collections.Generic;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Editorial landscape scene and placeholder artwork renderer for <see cref="FolderStack"/>, ported 1:1 from
/// official ArcGallery <c>PhotosDemoArt.PaintScene</c>, <c>FolderStackPreviewDemo.CreateMoodboardFiles</c>,
/// and <c>TKCode.Arc.FolderStackCard</c> OKLab placeholder gradients.
/// </summary>
internal static class FolderStackArt
{
    private sealed record ScenePalette(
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
        float SunHeight = 0.32f);

    private static readonly ScenePalette[] s_palettes =
    [
        new("Dawn ridge",   Hex(0xF6C9A8), Hex(0xFCE8D2), Hex(0xFFF4E0), Hex(0xC99A9E), Hex(0x8F6E86), Hex(0x4E4560), Hex(0x2F2B3D)),
        new("Harbour dusk", Hex(0x2E3E6E), Hex(0xF09A6B), Hex(0xFFD7A3), Hex(0x5B5A86), Hex(0x3F4470), Hex(0x2A2F52), Hex(0x1E2746), Water: true, SunHeight: 0.52f),
        new("Pine valley",  Hex(0xBFE0E4), Hex(0xEEF6EC), Hex(0xFFFFFF), Hex(0x9CC3B6), Hex(0x5E9481), Hex(0x2F6152), Hex(0x1F4237), Trees: true),
        new("Dune noon",    Hex(0x7DB8E8), Hex(0xD8ECF7), Hex(0xFFF8E1), Hex(0xE9C48E), Hex(0xD9A066), Hex(0xB97A43), Hex(0x9A5F33), SunHeight: 0.18f),
        new("Night pass",   Hex(0x0C1430), Hex(0x26305E), Hex(0xF3F0D8), Hex(0x2C3A6B), Hex(0x1F2A52), Hex(0x141C3B), Hex(0x0B1028), Stars: true, SunHeight: 0.20f),
        new("Meadow",       Hex(0x9FD3F0), Hex(0xE6F4F9), Hex(0xFFFDF2), Hex(0xA9C98E), Hex(0x7DB06A), Hex(0x4F8F48), Hex(0x3C7A3A), Trees: true, SunHeight: 0.16f),
        new("Snow peaks",   Hex(0xB9CCE6), Hex(0xEEF3FA), Hex(0xFFFFFF), Hex(0xDCE5F0), Hex(0xAFC0D6), Hex(0x7D91AE), Hex(0xE9EEF5)),
        new("Still lake",   Hex(0xF2B7A6), Hex(0xF9DCC4), Hex(0xFFF1DD), Hex(0xB98C9A), Hex(0x7F6A86), Hex(0x4D4A6A), Hex(0x3A3B5C), Water: true, SunHeight: 0.46f),
        new("Canyon",       Hex(0xF4A261), Hex(0xFBD9A0), Hex(0xFFF0C9), Hex(0xD9774B), Hex(0xB4573A), Hex(0x7F3B2C), Hex(0x5C2A22), SunHeight: 0.22f),
        new("Aurora",       Hex(0x06182A), Hex(0x0F3C4C), Hex(0x9EF0C9), Hex(0x173B4F), Hex(0x10293A), Hex(0x0A1C29), Hex(0x071420), Stars: true, SunHeight: 0.12f),
        new("Lagoon",       Hex(0x5EC6D9), Hex(0xC9F0EE), Hex(0xFFFBEA), Hex(0x7FCBB7), Hex(0x3FA68F), Hex(0x1F7F6E), Hex(0x2AA3B5), Water: true, SunHeight: 0.14f),
        new("Fog hills",    Hex(0xC9CDD3), Hex(0xECEDEF), Hex(0xF7F7F5), Hex(0xB5B9C0), Hex(0x9298A3), Hex(0x6B7280), Hex(0x555B66), SunHeight: 0.40f),
    ];

    private static readonly Color[] s_placeholderPalette =
    [
        Hex(0xC96A4B),
        Hex(0x3D7A68),
        Hex(0x5C8AA6),
        Hex(0xD49B3E),
        Hex(0x8C5A7A),
        Hex(0x6E7B6B),
        Hex(0xB87D5E),
    ];

    private static IReadOnlyList<FolderStackItem>? s_defaultMoodboard;

    /// <summary>The official seven ArcGallery Moodboard files (<c>FolderStackPreviewDemo.CreateMoodboardFiles</c>).</summary>
    public static IReadOnlyList<FolderStackItem> DefaultMoodboard => s_defaultMoodboard ??= BuildMoodboard();

    private static IReadOnlyList<FolderStackItem> BuildMoodboard() =>
    [
        new FolderStackItem { Id = "lounge-chair", Title = "lounge-chair.jpg", Alt = "Oak lounge chair", SceneIndex = 0, AccentColor = Hex(0xC96A4B) },
        new FolderStackItem { Id = "ceramic-lamp", Title = "ceramic-lamp.jpg", Alt = "Ceramic lamp", SceneIndex = 1, AccentColor = Hex(0x2E4A7D) },
        new FolderStackItem { Id = "terracotta-waves", Title = "terracotta-waves.jpg", Alt = "Terracotta waves", SceneIndex = 8, AccentColor = Hex(0xD49B3E) },
        new FolderStackItem { Id = "linen-throw", Title = "linen-throw.jpg", Alt = "Linen throws", SceneIndex = 3, AccentColor = Hex(0xB89F8D) },
        new FolderStackItem { Id = "stoneware-cups", Title = "stoneware-cups.jpg", Alt = "Stoneware cups", SceneIndex = 5, AccentColor = Hex(0x3D7A68) },
        new FolderStackItem { Id = "bedroom", Title = "bedroom.jpg", Alt = "Oak headboard bedroom", SceneIndex = 6, AccentColor = Hex(0x5C8AA6) },
        new FolderStackItem { Id = "sunroom", Title = "sunroom.jpg", Alt = "Sunroom dining table", SceneIndex = 7, AccentColor = Hex(0x7A4978) },
    ];

    /// <summary>
    /// Paints one card's artwork into <paramref name="bounds"/>: uses <see cref="FolderStackItem.Image"/>
    /// (with UniformToFill crop), or <see cref="FolderStackItem.Painter"/>, or <see cref="FolderStackItem.SceneIndex"/>
    /// (official ArcGallery landscape scene), or falls back to the exact OKLab editorial gradient placeholder.
    /// </summary>
    public static void PaintCardContent(
        DrawingContext dc,
        Rect bounds,
        FolderStackItem item,
        int slotIndex,
        bool isDark,
        Color surfaceMuted)
    {
        if (item.Image is { Width: > 0, Height: > 0 } bmp)
        {
            PaintBitmapUniformToFill(dc, bmp, bounds);
            return;
        }

        if (item.Painter is { } painter)
        {
            painter(dc, bounds);
            return;
        }

        if (item.SceneIndex is { } scene)
        {
            PaintScene(dc, bounds, scene);
            return;
        }

        PaintPlaceholder(dc, bounds, item, slotIndex, isDark, surfaceMuted);
    }

    /// <summary>
    /// Draws the official <c>TKCode.Arc.FolderStackCard</c> OKLab placeholder gradient and seeded circular highlight
    /// when a file has no image or scene assigned.
    /// </summary>
    public static void PaintPlaceholder(
        DrawingContext dc,
        Rect bounds,
        FolderStackItem item,
        int slotIndex,
        bool isDark,
        Color surfaceMuted)
    {
        int seed = item.StableSeed(slotIndex);
        Color baseTone = item.AccentColor ?? s_placeholderPalette[Math.Abs(seed) % s_placeholderPalette.Length];

        Color topColor = Oklch.MixOklab(baseTone, surfaceMuted, isDark ? 0.32 : 0.24);
        Color bottomColor = Oklch.MixOklab(baseTone, isDark ? Color.Black : Color.White, isDark ? 0.42 : 0.30);

        var grad = new LinearGradientBrush(
            new Point(bounds.X + bounds.Width * 0.15f, bounds.Y),
            new Point(bounds.X + bounds.Width * 0.85f, bounds.Bottom),
            [
                new GradientStop(0f, topColor),
                new GradientStop(1f, bottomColor),
            ]);
        dc.FillRect(bounds, new Paint(grad));

        Color glowColor = Oklch.WithAlpha(
            Oklch.MixOklab(baseTone, Color.White, isDark ? 0.28 : 0.55),
            isDark ? 0.24 : 0.34);
        float cx = bounds.X + bounds.Width * (0.28f + (seed % 45) * 0.01f);
        float cy = bounds.Y + bounds.Height * (0.26f + ((seed >> 4) % 35) * 0.01f);
        float r = bounds.Width * 0.52f;
        dc.FillCircle(new Point(cx, cy), r, glowColor);
    }

    /// <summary>
    /// Renders one of the 12 official <c>PhotosDemoArt.PaintScene</c> editorial landscapes natively in vector space
    /// so cards stay razor-sharp at every fan and preview zoom level.
    /// </summary>
    public static void PaintScene(DrawingContext dc, Rect bounds, int scene)
    {
        var p = s_palettes[Math.Abs(scene) % s_palettes.Length];
        int seed = scene;
        float x0 = bounds.X;
        float y0 = bounds.Y;
        float w = bounds.Width;
        float h = bounds.Height;
        float horizon = h * 0.62f;

        // Sky gradient
        var sky = new LinearGradientBrush(
            new Point(x0 + w * 0.5f, y0),
            new Point(x0 + w * 0.5f, y0 + horizon + 2f),
            [
                new GradientStop(0f, p.SkyTop),
                new GradientStop(1f, p.SkyBottom),
            ]);
        dc.FillRect(new Rect(x0, y0, w, horizon + 2f), new Paint(sky));

        // Stars
        if (p.Stars)
        {
            Color starColor = ArcSpecialParts.WithAlpha(Color.White, 0.80f);
            for (int i = 0; i < 90; i++)
            {
                float r = 0.6f + Noise(seed, i * 3) * 1.6f;
                float sx = x0 + Noise(seed, i) * w;
                float sy = y0 + Noise(seed, i + 500) * horizon * 0.8f;
                dc.FillCircle(new Point(sx, sy), r, starColor);
            }
        }

        // Aurora bands
        if (string.Equals(p.Name, "Aurora", StringComparison.Ordinal))
        {
            for (int band = 0; band < 3; band++)
            {
                var pb = new PathBuilder();
                pb.MoveTo(x0, y0 + h * (0.22f + band * 0.06f));
                for (int s = 0; s <= 24; s++)
                {
                    float fx = s / 24f;
                    float px = x0 + fx * w;
                    float py = y0 + h * (0.18f + band * 0.07f) + MathF.Sin(fx * 7f + band) * h * 0.05f;
                    pb.LineTo(px, py);
                }
                pb.LineTo(x0 + w, y0 + h * (0.42f + band * 0.04f));
                pb.LineTo(x0, y0 + h * (0.42f + band * 0.04f));
                pb.Close();
                dc.FillPath(pb.ToPath(), ArcSpecialParts.WithAlpha(p.Sun, 0.16f - band * 0.03f));
            }
        }

        // Sun + atmospheric halo
        float sunRadius = MathF.Min(w, h) * 0.075f;
        var sunCenter = new Point(x0 + w * (0.28f + Noise(seed, 7) * 0.44f), y0 + h * p.SunHeight);
        dc.FillCircle(sunCenter, sunRadius * 1.9f, ArcSpecialParts.WithAlpha(p.Sun, 0.28f));
        dc.FillCircle(sunCenter, sunRadius, p.Sun);

        // Far and mid mountain ridges
        DrawRidge(dc, x0, y0 + horizon, w, h * 0.26f, p.Far, seed, layer: 0, peaks: 9);
        DrawRidge(dc, x0, y0 + horizon + h * 0.04f, w, h * 0.20f, p.Mid, seed, layer: 1, peaks: 7);

        if (p.Water)
        {
            Color deepWater = new(p.Ground.R * 0.5f, p.Ground.G * 0.5f, p.Ground.B * 0.5f, 1f);
            var waterRect = new Rect(x0, y0 + horizon + h * 0.06f, w, h - (horizon + h * 0.06f));
            var waterGrad = new LinearGradientBrush(
                new Point(waterRect.Center.X, waterRect.Top),
                new Point(waterRect.Center.X, waterRect.Bottom),
                [
                    new GradientStop(0f, p.Ground),
                    new GradientStop(1f, deepWater),
                ]);
            dc.FillRect(waterRect, new Paint(waterGrad));

            // Sun shimmer path across water
            Color glint = ArcSpecialParts.WithAlpha(p.Sun, 0.50f);
            for (int i = 0; i < 9; i++)
            {
                float gy = y0 + horizon + h * (0.09f + i * 0.03f);
                float half = sunRadius * (0.9f - i * 0.07f);
                if (half > 0.5f)
                {
                    dc.FillRect(new Rect(sunCenter.X - half, gy, half * 2f, MathF.Max(1f, h * 0.008f)), glint);
                }
            }

            DrawRidge(dc, x0, y0 + horizon + h * 0.08f, w * 0.45f, h * 0.10f, p.Near, seed, layer: 2, peaks: 4);
            return;
        }

        // Near ridge + foreground ground
        DrawRidge(dc, x0, y0 + horizon + h * 0.12f, w, h * 0.16f, p.Near, seed, layer: 2, peaks: 5);
        dc.FillRect(new Rect(x0, y0 + horizon + h * 0.24f, w, h), p.Ground);

        // Foreground pines
        if (p.Trees)
        {
            for (int i = 0; i < 16; i++)
            {
                float tx = x0 + Noise(seed, i + 40) * w;
                float baseY = y0 + horizon + h * (0.20f + Noise(seed, i + 80) * 0.18f);
                float tall = h * (0.08f + Noise(seed, i + 120) * 0.10f);
                var pb = new PathBuilder();
                pb.MoveTo(tx, baseY - tall);
                pb.LineTo(tx + tall * 0.32f, baseY);
                pb.LineTo(tx - tall * 0.32f, baseY);
                pb.Close();
                dc.FillPath(pb.ToPath(), p.Ground);
            }
        }
    }

    private static void DrawRidge(
        DrawingContext dc,
        float x0,
        float baseY,
        float width,
        float amplitude,
        Color color,
        int seed,
        int layer,
        int peaks)
    {
        var pb = new PathBuilder();
        pb.MoveTo(x0, baseY + amplitude);
        for (int i = 0; i <= peaks; i++)
        {
            float px = x0 + width * i / peaks;
            float py = baseY - amplitude * (0.25f + Noise(seed * 7 + layer, i) * 0.75f) * (i % 2 == 0 ? 1f : 0.55f);
            pb.LineTo(px, py);
        }
        pb.LineTo(x0 + width, baseY + amplitude * 3f);
        pb.LineTo(x0, baseY + amplitude * 3f);
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }

    private static void PaintBitmapUniformToFill(DrawingContext dc, Bitmap bitmap, Rect dest)
    {
        float bw = bitmap.Width;
        float bh = bitmap.Height;
        if (bw <= 0f || bh <= 0f || dest.Width <= 0f || dest.Height <= 0f)
        {
            return;
        }

        float targetRatio = dest.Width / dest.Height;
        float srcRatio = bw / bh;
        Rect src;
        if (srcRatio > targetRatio)
        {
            float cropW = bh * targetRatio;
            src = new Rect((bw - cropW) * 0.5f, 0f, cropW, bh);
        }
        else
        {
            float cropH = bw / targetRatio;
            src = new Rect(0f, (bh - cropH) * 0.5f, bw, cropH);
        }

        dc.DrawImage(bitmap, src, dest, ImageSampling.Linear, 1f);
    }

    private static float Noise(int seed, int i)
    {
        double x = Math.Sin(seed * 12.9898 + i * 78.233) * 43758.5453;
        return (float)(x - Math.Floor(x));
    }

    private static Color Hex(uint rgb)
    {
        float r = ((rgb >> 16) & 0xFF) / 255f;
        float g = ((rgb >> 8) & 0xFF) / 255f;
        float b = (rgb & 0xFF) / 255f;
        return new Color(r, g, b, 1f);
    }
}
