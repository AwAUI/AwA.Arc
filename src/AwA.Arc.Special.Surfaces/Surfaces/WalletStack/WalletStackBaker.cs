using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// A pre-baked outer shadow bitmap paired with its logical outer rect (relative to card top-left)
/// and the completely transparent interior hole rect that can be skipped via 4 hollow strips.
/// </summary>
internal readonly record struct BakedShadow(Bitmap Bitmap, Rect LogicalBounds, Rect TransparentHole);

/// <summary>
/// Pre-bakes expensive static card textures for <see cref="WalletStack"/> once and caches them as
/// premultiplied RGBA8888 <see cref="Bitmap"/>s so every animation frame composites pure GPU quads
/// with zero per-frame Gaussian blurs, zero 3,000-vertex path rasterizations, zero offscreen
/// blend-mode <c>PushLayer</c> render targets, and minimal overdraw.
/// </summary>
internal static class WalletStackBaker
{
    public const float SoftShadowMarginLeft = 96f;
    public const float SoftShadowMarginTop = 48f;
    public const float SoftShadowMarginRight = 96f;
    public const float SoftShadowMarginBottom = 110f;
    public const float ContactShadowMargin = 12f;

    private const float SoftShadowBakeScale = 0.5f;
    private const float ContactShadowBakeScale = 1.0f;

    private readonly record struct ShadowKey(int WidthTenths, int HeightTenths, bool IsDark);
    private readonly record struct SurfaceKey(WalletStackMaterial Material, uint TintRgba, bool IsDark, int WidthTenths, int ScaleHundredths, bool IncludeRestLight);
    private readonly record struct ChipKey(bool Gold, int ScaleHundredths);
    private readonly record struct ContactlessKey(uint InkRgba, int ScaleHundredths);

    private static readonly ConcurrentDictionary<ShadowKey, BakedShadow> s_softShadows = new();
    private static readonly ConcurrentDictionary<ShadowKey, BakedShadow> s_contactShadows = new();
    private static readonly ConcurrentDictionary<SurfaceKey, Bitmap> s_surfaces = new();
    private static readonly ConcurrentDictionary<ChipKey, Bitmap> s_chips = new();
    private static readonly ConcurrentDictionary<ContactlessKey, Bitmap> s_contactless = new();

    private static readonly Color[] s_metalSpokeColors = BuildMetalSpokeColors();
    private static readonly Color[] s_goldChipColors = BuildChipColors(gold: true);
    private static readonly Color[] s_silverChipColors = BuildChipColors(gold: false);

    private static Color[] BuildMetalSpokeColors()
    {
        ReadOnlySpan<double> lightness = [0.86, 0.96, 0.79, 0.93, 0.83, 0.97, 0.86];
        ReadOnlySpan<double> chroma = [0.004, 0.002, 0.006, 0.003, 0.005, 0.002, 0.004];
        var colors = new Color[7];
        for (int i = 0; i < 7; i++)
        {
            colors[i] = Oklch.ToColor(lightness[i], chroma[i], 260);
        }
        return colors;
    }

    private static Color[] BuildChipColors(bool gold)
    {
        ReadOnlySpan<double> values = gold
            ? [0.90, 0.08, 90, 0.76, 0.11, 78, 0.93, 0.06, 95, 0.70, 0.10, 70, 0.84, 0.09, 85]
            : [0.95, 0.004, 260, 0.74, 0.006, 260, 0.97, 0.003, 260, 0.68, 0.006, 260, 0.86, 0.005, 260];
        var colors = new Color[5];
        for (int i = 0; i < 5; i++)
        {
            colors[i] = Oklch.ToColor(values[i * 3], values[i * 3 + 1], values[i * 3 + 2]);
        }
        return colors;
    }

    private static uint PackColor(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (a << 24) | (b << 16) | (g << 8) | r;
    }

    private static void TrimCache<TKey, TVal>(ConcurrentDictionary<TKey, TVal> cache, int maxEntries) where TKey : notnull
    {
        if (cache.Count <= maxEntries)
        {
            return;
        }
        foreach (var kv in cache)
        {
            if (cache.TryRemove(kv.Key, out _))
            {
                break;
            }
        }
    }

    /// <summary>
    /// Draws a <see cref="BakedShadow"/> as 4 non-overlapping strips around its completely transparent
    /// interior hole, eliminating 60–85% of transparent overdraw on both GPU and Software backends.
    /// </summary>
    public static void DrawHollowShadow(DrawingContext dc, Point cardOrigin, in BakedShadow shadow, float opacity)
    {
        var bmp = shadow.Bitmap;
        var bounds = shadow.LogicalBounds;
        var hole = shadow.TransparentHole;
        float destX = cardOrigin.X + bounds.Left;
        float destY = cardOrigin.Y + bounds.Top;
        float bw = bounds.Width;
        float bh = bounds.Height;
        if (bw <= 0f || bh <= 0f)
        {
            return;
        }

        if (hole.Width <= 4f || hole.Height <= 4f)
        {
            dc.DrawImage(bmp, new Rect(destX, destY, bw, bh), ImageSampling.Linear, opacity);
            return;
        }

        float sx = bmp.Width / bw;
        float sy = bmp.Height / bh;

        // Coordinates of hole relative to shadow bounds
        float hl = Math.Clamp(hole.Left - bounds.Left, 0f, bw);
        float ht = Math.Clamp(hole.Top - bounds.Top, 0f, bh);
        float hr = Math.Clamp(hole.Right - bounds.Left, hl, bw);
        float hb = Math.Clamp(hole.Bottom - bounds.Top, ht, bh);

        // Top strip
        if (ht > 0.5f)
        {
            dc.DrawImage(bmp, new Rect(0f, 0f, bw * sx, ht * sy), new Rect(destX, destY, bw, ht), ImageSampling.Linear, opacity);
        }
        // Bottom strip
        if (bh - hb > 0.5f)
        {
            float h = bh - hb;
            dc.DrawImage(bmp, new Rect(0f, hb * sy, bw * sx, h * sy), new Rect(destX, destY + hb, bw, h), ImageSampling.Linear, opacity);
        }
        // Middle height band (left & right strips)
        float midH = hb - ht;
        if (midH > 0.5f)
        {
            if (hl > 0.5f)
            {
                dc.DrawImage(bmp, new Rect(0f, ht * sy, hl * sx, midH * sy), new Rect(destX, destY + ht, hl, midH), ImageSampling.Linear, opacity);
            }
            if (bw - hr > 0.5f)
            {
                float w = bw - hr;
                dc.DrawImage(bmp, new Rect(hr * sx, ht * sy, w * sx, midH * sy), new Rect(destX + hr, destY + ht, w, midH), ImageSampling.Linear, opacity);
            }
        }
    }

    // -------------------------------------------------------------------------
    // 1. Pre-baked Soft Drop Shadow (replaces 2 massive 34px/60px BoxShadows)
    // -------------------------------------------------------------------------

    public static BakedShadow? GetSoftShadow(float cardWidth, float cardHeight, bool isDark)
    {
        if (cardWidth < 1f || cardHeight < 1f)
        {
            return null;
        }
        var key = new ShadowKey((int)MathF.Round(cardWidth * 10f), (int)MathF.Round(cardHeight * 10f), isDark);
        if (s_softShadows.TryGetValue(key, out var existing) && !existing.Bitmap.IsDisposed)
        {
            return existing;
        }
        TrimCache(s_softShadows, 16);
        var baked = BakeSoftShadow(cardWidth, cardHeight, isDark);
        s_softShadows[key] = baked;
        return baked;
    }

    private static BakedShadow BakeSoftShadow(float cardWidth, float cardHeight, bool isDark)
    {
        const float s = SoftShadowBakeScale;
        float logicalW = cardWidth + SoftShadowMarginLeft + SoftShadowMarginRight;
        float logicalH = cardHeight + SoftShadowMarginTop + SoftShadowMarginBottom;
        int pw = Math.Max(4, (int)MathF.Ceiling(logicalW * s));
        int ph = Math.Max(4, (int)MathF.Ceiling(logicalH * s));
        int count = pw * ph;

        float q = cardWidth / 100f;
        float bodyL = SoftShadowMarginLeft + 5f * q;
        float bodyT = SoftShadowMarginTop + 5.04f * q;
        float bodyW = MathF.Max(1f, cardWidth - 10f * q);
        float bodyH = MathF.Max(1f, cardHeight - 5.04f * q);
        float rx = bodyW * 0.12f;
        float ry = bodyH * 0.12f;

        float[] layer1 = ArrayPool<float>.Shared.Rent(count);
        float[] layer2 = ArrayPool<float>.Shared.Rent(count);
        float[] scratch = ArrayPool<float>.Shared.Rent(count);
        try
        {
            // Layer 1: offsetY=18, blur=34 (sigma=17), spread=-8
            FillEllipticalRoundRectCoverage(
                layer1, pw, ph, s,
                bodyL + 8f, bodyT + 18f + 8f,
                MathF.Max(0.5f, bodyW - 16f), MathF.Max(0.5f, bodyH - 16f),
                MathF.Max(0f, rx - 8f), MathF.Max(0f, ry - 8f));
            BlurFloat(layer1, scratch, pw, ph, 17f * s);

            // Layer 2: offsetY=30, blur=60 (sigma=30), spread=-20
            FillEllipticalRoundRectCoverage(
                layer2, pw, ph, s,
                bodyL + 20f, bodyT + 30f + 20f,
                MathF.Max(0.5f, bodyW - 40f), MathF.Max(0.5f, bodyH - 40f),
                MathF.Max(0f, rx - 20f), MathF.Max(0f, ry - 20f));
            BlurFloat(layer2, scratch, pw, ph, 30f * s);

            Color baseColor = WalletStackMaterialStyle.SoftShadowColor(isDark);
            float baseA = baseColor.A;
            float baseR = baseColor.R;
            float baseG = baseColor.G;
            float baseB = baseColor.B;

            float cx = (bodyL + bodyW * 0.5f) * s;
            float cy = (bodyT + bodyH * 0.5f) * s;
            float hx = bodyW * 0.5f * s;
            float hy = bodyH * 0.5f * s;
            float crx = rx * s;
            float cry = ry * s;

            // Compute final alpha into layer1 and find tight non-zero bounding box to trim dead space.
            int minX = pw, maxX = -1, minY = ph, maxY = -1;
            for (int y = 0; y < ph; y++)
            {
                int rowOff = y * pw;
                float dy = y + 0.5f - cy;
                for (int x = 0; x < pw; x++)
                {
                    int idx = rowOff + x;
                    float c1 = layer1[idx];
                    float c2 = layer2[idx];
                    if (c1 <= 0.001f && c2 <= 0.001f)
                    {
                        layer1[idx] = 0f;
                        continue;
                    }
                    float inside = EllipticalRoundRectCoverage(x + 0.5f - cx, dy, hx, hy, crx, cry);
                    float outside = 1f - inside;
                    float a1 = Math.Clamp(c1 * outside * baseA, 0f, 1f);
                    float a2 = Math.Clamp(c2 * outside * baseA, 0f, 1f);
                    float a = a1 + a2 * (1f - a1);
                    layer1[idx] = a;
                    if (a >= (0.5f / 255f))
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                minX = minY = 0;
                maxX = maxY = 1;
            }
            else
            {
                // 1px transparent padding around trimmed bounds for clean bilinear edge clamp
                minX = Math.Max(0, minX - 1);
                minY = Math.Max(0, minY - 1);
                maxX = Math.Min(pw - 1, maxX + 1);
                maxY = Math.Min(ph - 1, maxY + 1);
            }

            int tw = maxX - minX + 1;
            int th = maxY - minY + 1;
            var bitmap = new Bitmap(new PixelSize(tw, th), PixelFormat.Rgba8888);
            for (int y = 0; y < th; y++)
            {
                var row = bitmap.GetRow(y);
                int srcOff = (minY + y) * pw + minX;
                for (int x = 0; x < tw; x++)
                {
                    float a = layer1[srcOff + x];
                    byte ai = ToByte(a);
                    int o = x * 4;
                    row[o] = Math.Min(ai, ToByte(baseR * a));
                    row[o + 1] = Math.Min(ai, ToByte(baseG * a));
                    row[o + 2] = Math.Min(ai, ToByte(baseB * a));
                    row[o + 3] = ai;
                }
            }
            bitmap.Invalidate();

            float invS = 1f / s;
            var logicalBounds = new Rect(
                minX * invS - SoftShadowMarginLeft,
                minY * invS - SoftShadowMarginTop,
                tw * invS,
                th * invS);
            // Largest axis-aligned rectangle guaranteed 100% inside the elliptical ShadowBody (alpha == 0).
            float padX = rx + 2f * invS;
            float padY = ry + 2f * invS;
            var hole = new Rect(
                5f * q + padX,
                5.04f * q + padY,
                MathF.Max(0f, bodyW - 2f * padX),
                MathF.Max(0f, bodyH - 2f * padY));
            return new BakedShadow(bitmap, logicalBounds, hole);
        }
        finally
        {
            ArrayPool<float>.Shared.Return(layer1);
            ArrayPool<float>.Shared.Return(layer2);
            ArrayPool<float>.Shared.Return(scratch);
        }
    }

    // -------------------------------------------------------------------------
    // 2. Pre-baked Contact Shadow (replaces 2 contact BoxShadows per card)
    // -------------------------------------------------------------------------

    public static BakedShadow? GetContactShadow(float cardWidth, float cardHeight, bool isDark)
    {
        if (cardWidth < 1f || cardHeight < 1f)
        {
            return null;
        }
        var key = new ShadowKey((int)MathF.Round(cardWidth * 10f), (int)MathF.Round(cardHeight * 10f), isDark);
        if (s_contactShadows.TryGetValue(key, out var existing) && !existing.Bitmap.IsDisposed)
        {
            return existing;
        }
        TrimCache(s_contactShadows, 16);
        var baked = BakeContactShadow(cardWidth, cardHeight, isDark);
        s_contactShadows[key] = baked;
        return baked;
    }

    private static BakedShadow BakeContactShadow(float cardWidth, float cardHeight, bool isDark)
    {
        const float s = ContactShadowBakeScale;
        const float m = ContactShadowMargin;
        float corner = (float)(cardWidth / 100.0 * WalletStackGeometry.CornerCqw);
        int pw = Math.Max(4, (int)MathF.Ceiling((cardWidth + 2f * m) * s));
        int ph = Math.Max(4, (int)MathF.Ceiling((cardHeight + 2f * m) * s));
        int count = pw * ph;

        float[] layer1 = ArrayPool<float>.Shared.Rent(count);
        float[] layer2 = ArrayPool<float>.Shared.Rent(count);
        float[] scratch = ArrayPool<float>.Shared.Rent(count);
        try
        {
            // Layer 1: offsetY=1, blur=1 (sigma=0.5), spread=0
            FillRoundRectCoverage(layer1, pw, ph, s, m, m + 1f, cardWidth, cardHeight, corner);
            BlurFloat(layer1, scratch, pw, ph, 0.5f * s);

            // Layer 2: offsetY=3, blur=8 (sigma=4.0), spread=-3
            FillRoundRectCoverage(
                layer2, pw, ph, s,
                m + 3f, m + 3f + 3f,
                MathF.Max(0.5f, cardWidth - 6f), MathF.Max(0.5f, cardHeight - 6f),
                MathF.Max(0f, corner - 3f));
            BlurFloat(layer2, scratch, pw, ph, 4.0f * s);

            Color contact = WalletStackMaterialStyle.ContactShadowColor(isDark);
            float baseA = contact.A;
            float cx = (m + cardWidth * 0.5f) * s;
            float cy = (m + cardHeight * 0.5f) * s;
            float hx = cardWidth * 0.5f * s;
            float hy = cardHeight * 0.5f * s;
            float cr = corner * s;

            int minX = pw, maxX = -1, minY = ph, maxY = -1;
            for (int y = 0; y < ph; y++)
            {
                int rowOff = y * pw;
                float dy = y + 0.5f - cy;
                for (int x = 0; x < pw; x++)
                {
                    int idx = rowOff + x;
                    float c1 = layer1[idx];
                    float c2 = layer2[idx];
                    if (c1 <= 0.001f && c2 <= 0.001f)
                    {
                        layer1[idx] = 0f;
                        continue;
                    }
                    float inside = RoundRectCoverage(x + 0.5f - cx, dy, hx, hy, cr);
                    float outside = 1f - inside;
                    float a1 = Math.Clamp(c1 * outside * baseA, 0f, 1f);
                    float a2 = Math.Clamp(c2 * outside * baseA, 0f, 1f);
                    float a = a1 + a2 * (1f - a1);
                    layer1[idx] = a;
                    if (a >= (0.5f / 255f))
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                minX = minY = 0;
                maxX = maxY = 1;
            }
            else
            {
                minX = Math.Max(0, minX - 1);
                minY = Math.Max(0, minY - 1);
                maxX = Math.Min(pw - 1, maxX + 1);
                maxY = Math.Min(ph - 1, maxY + 1);
            }

            int tw = maxX - minX + 1;
            int th = maxY - minY + 1;
            var bitmap = new Bitmap(new PixelSize(tw, th), PixelFormat.Rgba8888);
            for (int y = 0; y < th; y++)
            {
                var row = bitmap.GetRow(y);
                int srcOff = (minY + y) * pw + minX;
                for (int x = 0; x < tw; x++)
                {
                    byte ai = ToByte(layer1[srcOff + x]);
                    int o = x * 4;
                    row[o] = 0;
                    row[o + 1] = 0;
                    row[o + 2] = 0;
                    row[o + 3] = ai;
                }
            }
            bitmap.Invalidate();

            float invS = 1f / s;
            var logicalBounds = new Rect(minX * invS - m, minY * invS - m, tw * invS, th * invS);
            float pad = corner + 1.5f;
            var hole = new Rect(pad, pad, MathF.Max(0f, cardWidth - 2f * pad), MathF.Max(0f, cardHeight - 2f * pad));
            return new BakedShadow(bitmap, logicalBounds, hole);
        }
        finally
        {
            ArrayPool<float>.Shared.Return(layer1);
            ArrayPool<float>.Shared.Return(layer2);
            ArrayPool<float>.Shared.Return(scratch);
        }
    }

    // -------------------------------------------------------------------------
    // 3. Pre-baked Card Material Surface (Base + Noise + Guilloche + Sweep + Bevels + optional RestLight)
    // -------------------------------------------------------------------------

    public static Bitmap? GetCardSurface(float cardWidth, float cardHeight, float scale, WalletStackMaterialStyle style, Color? tint, bool includeRestLight)
    {
        if (cardWidth < 1f || cardHeight < 1f)
        {
            return null;
        }
        // Black guilloche benefits from full 2.0x Retina crispness; soft gradients/brushed finishes are razor-sharp at 1.5x.
        float maxScale = style.Kind == WalletStackMaterial.Black ? 2.0f : 1.5f;
        float effScale = float.IsFinite(scale) && scale > 0.25f ? MathF.Min(scale, maxScale) : 1f;
        uint tintRgba = style.Kind == WalletStackMaterial.Color
            ? PackColor(tint ?? WalletStackSamples.BrickTint)
            : 0u;
        var key = new SurfaceKey(
            style.Kind,
            tintRgba,
            style.IsDark,
            (int)MathF.Round(cardWidth * 10f),
            (int)MathF.Round(effScale * 100f),
            includeRestLight);

        if (s_surfaces.TryGetValue(key, out var existing) && !existing.IsDisposed)
        {
            return existing;
        }
        TrimCache(s_surfaces, 32);
        var bmp = BakeCardSurface(cardWidth, cardHeight, effScale, style, includeRestLight);
        s_surfaces[key] = bmp;
        return bmp;
    }

    private static Bitmap BakeCardSurface(float cardWidth, float cardHeight, float effScale, WalletStackMaterialStyle style, bool includeRestLight)
    {
        int pw = Math.Clamp((int)MathF.Ceiling(cardWidth * effScale), 2, 640);
        int ph = Math.Clamp((int)MathF.Ceiling(cardHeight * effScale), 2, 420);
        float sx = cardWidth / pw;
        float sy = cardHeight / ph;
        float actualScale = pw / MathF.Max(1f, cardWidth);

        float[]? guillocheCov = null;
        if (style.Kind == WalletStackMaterial.Black)
        {
            guillocheCov = ArrayPool<float>.Shared.Rent(pw * ph);
            Array.Clear(guillocheCov, 0, pw * ph);
            RasterizeGuilloche(guillocheCov, pw, ph, cardWidth, cardHeight, actualScale);
        }

        try
        {
            var bitmap = new Bitmap(new PixelSize(pw, ph), PixelFormat.Rgba8888);
            float corner = (float)(cardWidth / 100.0 * WalletStackGeometry.CornerCqw);
            float hx = cardWidth * 0.5f;
            float hy = cardHeight * 0.5f;
            float invPixel = actualScale;

            var kind = style.Kind;
            bool isDark = style.IsDark;
            float noiseAlpha = (float)Math.Clamp(style.NoiseOpacity, 0.0, 1.0);
            bool noiseOverlay = style.NoiseBlend == BlendMode.Overlay;
            bool isBrushed = style.NoiseKind == WalletStackNoise.Brushed;
            int noiseSeed = style.NoiseSeed;
            float noiseFx = isBrushed ? 0.003f / actualScale : (float)style.NoiseFrequency / actualScale;
            float noiseFy = (float)style.NoiseFrequency / actualScale;

            Color black0 = default, black1 = default, black2 = default, guillocheColor = default;
            Color glass0 = default, glass1 = default, glass2 = default, glassCyan = default;
            Color color0 = default, color1 = default, color2 = default, colorGlow = default;
            if (kind == WalletStackMaterial.Black)
            {
                black0 = Oklch.ToColor(0.29, 0.03, 265);
                black1 = Oklch.ToColor(0.17, 0.022, 265);
                black2 = Oklch.ToColor(0.12, 0.016, 265);
                guillocheColor = Oklch.ToColor(0.8, 0.03, 250, 0.20);
            }
            else if (kind == WalletStackMaterial.Glass)
            {
                if (isDark)
                {
                    glass0 = Oklch.ToColor(0.72, 0.03, 220, 0.42);
                    glass1 = Oklch.ToColor(0.52, 0.04, 235, 0.34);
                    glass2 = Oklch.ToColor(0.64, 0.04, 260, 0.40);
                }
                else
                {
                    glass0 = Oklch.ToColor(0.97, 0.02, 215, 0.80);
                    glass1 = Oklch.ToColor(0.91, 0.035, 225, 0.64);
                    glass2 = Oklch.ToColor(0.94, 0.03, 250, 0.74);
                }
                glassCyan = Oklch.ToColor(0.8, 0.08, 200, 0.28);
            }
            else if (kind == WalletStackMaterial.Color)
            {
                var (l, c, h) = Oklch.FromColor(style.TintColor);
                color0 = Oklch.ToColor(Math.Min(1.0, l + 0.12), c, h);
                color1 = Oklch.ToColor(l, c, h);
                color2 = Oklch.ToColor(Math.Max(0.0, l - 0.14), c * 0.85, h);
                colorGlow = Oklch.ToColor(Math.Min(1.0, l + 0.16), c, h + 24.0, 0.30);
            }

            ComputeCssLineProjection(
                kind switch
                {
                    WalletStackMaterial.Black => 118f,
                    WalletStackMaterial.Glass => 160f,
                    WalletStackMaterial.Color => 112f,
                    _ => 104f,
                },
                cardWidth, cardHeight,
                out float swDx, out float swDy, out float swInvLen);

            ComputeCssLineProjection(135f, cardWidth, cardHeight, out float glDx, out float glDy, out float glInvLen);

            float metalCx = cardWidth * 0.58f;
            float metalCy = cardHeight * 0.46f;
            const float metalStartRad = (215f - 90f) * (MathF.PI / 180f);
            const float invTwoPi = 1f / (MathF.PI * 2f);

            Color edgeTop = style.EdgeTop;
            Color edgeBottom = style.EdgeBottom;
            Color edgeLine = style.EdgeLine;

            // Resting specular light constants (baked into resting surface so unhovered cards do ZERO specular passes!)
            float restLightRadius = MathF.Sqrt(cardWidth * cardWidth + cardHeight * cardHeight);
            float invRestRadius = restLightRadius > 1e-4f ? 1f / restLightRadius : 0f;
            float restCenterA = (float)(style.LightStops.Center * WalletStackLayout.RestLight);
            float restMidA = (float)(style.LightStops.Mid * WalletStackLayout.RestLight);
            BlendMode lightBlend = style.LightBlend;

            int seed1 = noiseSeed * 1274126177;
            int seed2 = (noiseSeed + 17) * 1274126177;

            for (int py = 0; py < ph; py++)
            {
                var row = bitmap.GetRow(py);
                int rowOff = py * pw;
                float ly = (py + 0.5f) * sy;
                float dyCenter = ly - hy;

                // Hoist Y noise coordinates and row hashes outside the X loop!
                float yy = py * noiseFy;
                int y0 = (int)yy;
                float fy = yy - y0;
                float ty = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
                int y0h1 = y0 * 668265263 + seed1;
                int y1h1 = y0h1 + 668265263;

                float yy2 = yy * 2f;
                int y0_2 = (int)yy2;
                float fy2 = yy2 - y0_2;
                float ty2 = fy2 * fy2 * fy2 * (fy2 * (fy2 * 6f - 15f) + 10f);
                int y0h2 = y0_2 * 668265263 + seed2;
                int y1h2 = y0h2 + 668265263;

                bool nearYEdge = ly < 3f || ly > cardHeight - 3f;
                float dyCenterSq = dyCenter * dyCenter;

                for (int px = 0; px < pw; px++)
                {
                    float lx = (px + 0.5f) * sx;
                    float dxCenter = lx - hx;

                    // 1. Base gradient
                    float r, g, b, a;
                    switch (kind)
                    {
                        case WalletStackMaterial.Black:
                        {
                            float ux = (lx - cardWidth * 0.08f) / (cardWidth * 1.1f);
                            float uy = ly / (cardHeight * 1.3f);
                            float t = MathF.Sqrt(ux * ux + uy * uy);
                            Eval3Stops(t, 0.55f, black0, black1, black2, out r, out g, out b, out a);
                            break;
                        }
                        case WalletStackMaterial.Glass:
                        {
                            float t = (dxCenter * glDx + dyCenter * glDy) * glInvLen + 0.5f;
                            Eval3Stops(t, 0.55f, glass0, glass1, glass2, out r, out g, out b, out a);
                            break;
                        }
                        case WalletStackMaterial.Color:
                        {
                            float ux = (lx - cardWidth * 0.12f) / (cardWidth * 1.3f);
                            float uy = ly / (cardHeight * 1.2f);
                            float t = MathF.Sqrt(ux * ux + uy * uy);
                            Eval3Stops(t, 0.48f, color0, color1, color2, out r, out g, out b, out a);
                            break;
                        }
                        default:
                        {
                            float angle = MathF.Atan2(ly - metalCy, lx - metalCx) - metalStartRad;
                            if (angle < 0f) angle += MathF.PI * 2f;
                            else if (angle >= MathF.PI * 2f) angle -= MathF.PI * 2f;
                            float ct = angle * invTwoPi * 6f;
                            int seg = Math.Clamp((int)ct, 0, 5);
                            float frac = ct - seg;
                            Color c0 = s_metalSpokeColors[seg];
                            Color c1 = s_metalSpokeColors[seg + 1];
                            r = c0.R + (c1.R - c0.R) * frac;
                            g = c0.G + (c1.G - c0.G) * frac;
                            b = c0.B + (c1.B - c0.B) * frac;
                            a = 1f;

                            float ux = (lx - cardWidth * 0.22f) / (cardWidth * 1.2f);
                            float uy = (ly - cardHeight * 0.12f) / (cardHeight * 0.9f);
                            float rt = MathF.Sqrt(ux * ux + uy * uy);
                            if (rt < 0.5f)
                            {
                                float ha = 0.80f * (1f - rt * 2f);
                                float invHa = 1f - ha;
                                r = ha + r * invHa;
                                g = ha + g * invHa;
                                b = ha + b * invHa;
                            }
                            break;
                        }
                    }

                    float pr = r * a;
                    float pg = g * a;
                    float pb = b * a;
                    float pa = a;

                    // 2. Hoisted-row procedural value noise
                    float xx = px * noiseFx;
                    float n1 = ValueNoiseRow(xx, y0h1, y1h1, ty);
                    float n2 = ValueNoiseRow(xx * 2f, y0h2, y1h2, ty2);
                    float n = 0.62f * n1 + 0.38f * n2;
                    float gray = Math.Clamp(0.5f + (n - 0.5f) * 0.9f, 0f, 1f);
                    if (noiseOverlay)
                    {
                        BlendOverlayGray(ref pr, ref pg, ref pb, ref pa, gray, noiseAlpha);
                    }
                    else
                    {
                        float gPre = gray * noiseAlpha;
                        float invNa = 1f - noiseAlpha;
                        pr = gPre + pr * invNa;
                        pg = gPre + pg * invNa;
                        pb = gPre + pb * invNa;
                        pa = noiseAlpha + pa * invNa;
                    }

                    // 3. Engraved guilloche rosette (Black card only)
                    if (guillocheCov is not null)
                    {
                        float cov = guillocheCov[rowOff + px];
                        if (cov > 0.001f)
                        {
                            float ga = guillocheColor.A * cov;
                            SrcOverPremul(ref pr, ref pg, ref pb, ref pa, guillocheColor.R, guillocheColor.G, guillocheColor.B, ga);
                        }
                    }

                    // 4. Static reflection sweep bands
                    float swT = (dxCenter * swDx + dyCenter * swDy) * swInvLen + 0.5f;
                    switch (kind)
                    {
                        case WalletStackMaterial.Black:
                        {
                            float sa = EvalTriangleAlpha(swT, 0.30f, 0.44f, 0.58f, 0.07f);
                            if (sa > 0.0005f) SrcOverWhite(ref pr, ref pg, ref pb, ref pa, sa);
                            break;
                        }
                        case WalletStackMaterial.Glass:
                        {
                            if (swT < 0.38f)
                            {
                                float sa = 0.35f * (1f - Math.Max(0f, swT) / 0.38f);
                                if (sa > 0.0005f) SrcOverWhite(ref pr, ref pg, ref pb, ref pa, sa);
                            }
                            float ux = (lx - cardWidth) / (cardWidth * 0.9f);
                            float uy = (ly - cardHeight) / (cardHeight * 0.7f);
                            float rt = MathF.Sqrt(ux * ux + uy * uy);
                            if (rt < 0.7f)
                            {
                                float ca = glassCyan.A * (1f - rt / 0.7f);
                                SrcOverPremul(ref pr, ref pg, ref pb, ref pa, glassCyan.R, glassCyan.G, glassCyan.B, ca);
                            }
                            break;
                        }
                        case WalletStackMaterial.Color:
                        {
                            float sa = 0f;
                            if (swT > 0.22f && swT < 0.64f)
                            {
                                if (swT <= 0.38f) sa = 0.16f * ((swT - 0.22f) / 0.16f);
                                else if (swT <= 0.52f) sa = 0.16f + (0.03f - 0.16f) * ((swT - 0.38f) / 0.14f);
                                else sa = 0.03f * (1f - (swT - 0.52f) / 0.12f);
                            }
                            if (sa > 0.0005f) SrcOverWhite(ref pr, ref pg, ref pb, ref pa, sa);

                            float ux = (lx - cardWidth) / (cardWidth * 0.7f);
                            float uy = (ly - cardHeight * 1.1f) / (cardHeight * 0.6f);
                            float rt = MathF.Sqrt(ux * ux + uy * uy);
                            if (rt < 0.7f)
                            {
                                float ga = colorGlow.A * (1f - rt / 0.7f);
                                SrcOverPremul(ref pr, ref pg, ref pb, ref pa, colorGlow.R, colorGlow.G, colorGlow.B, ga);
                            }
                            break;
                        }
                        default:
                        {
                            float sa = EvalTriangleAlpha(swT, 0.38f, 0.47f, 0.58f, 0.34f);
                            if (sa > 0.0005f) SrcOverWhite(ref pr, ref pg, ref pb, ref pa, sa);
                            break;
                        }
                    }

                    // 5. Inset 1px bevel lips + 0.5px inner hairline (only near card perimeter)
                    if (nearYEdge || lx < 3f || lx > cardWidth - 3f || (MathF.Abs(dxCenter) > hx - corner - 2f && MathF.Abs(dyCenter) > hy - corner - 2f))
                    {
                        float sdf = RoundRectSdf(dxCenter, dyCenter, hx, hy, corner);
                        if (sdf < 0.5f && sdf > -2.5f)
                        {
                            if (!edgeTop.IsTransparent)
                            {
                                float cov = Math.Clamp(RoundRectSdf(dxCenter, dyCenter - 1f, hx, hy, corner) * invPixel + 0.5f, 0f, 1f);
                                if (cov > 0.001f)
                                    SrcOverPremul(ref pr, ref pg, ref pb, ref pa, edgeTop.R, edgeTop.G, edgeTop.B, edgeTop.A * cov);
                            }
                            if (!edgeBottom.IsTransparent)
                            {
                                float cov = Math.Clamp(RoundRectSdf(dxCenter, dyCenter + 1f, hx, hy, corner) * invPixel + 0.5f, 0f, 1f);
                                if (cov > 0.001f)
                                    SrcOverPremul(ref pr, ref pg, ref pb, ref pa, edgeBottom.R, edgeBottom.G, edgeBottom.B, edgeBottom.A * cov);
                            }
                            {
                                float covL = Math.Clamp(RoundRectSdf(dxCenter - 1f, dyCenter, hx, hy, corner) * invPixel + 0.5f, 0f, 1f);
                                if (covL > 0.001f)
                                    SrcOverWhite(ref pr, ref pg, ref pb, ref pa, 0.12f * covL);

                                float covR = Math.Clamp(RoundRectSdf(dxCenter + 1f, dyCenter, hx, hy, corner) * invPixel + 0.5f, 0f, 1f);
                                if (covR > 0.001f)
                                    SrcOverPremul(ref pr, ref pg, ref pb, ref pa, 0f, 0f, 0f, 0.06f * covR);
                            }
                            float hairlineDist = MathF.Abs(sdf + 0.25f) * invPixel;
                            float halfStrokePx = 0.25f * invPixel;
                            float hCov = Math.Clamp(halfStrokePx + 0.5f - hairlineDist, 0f, 1f) * MathF.Min(1f, 0.5f * invPixel);
                            if (hCov > 0.001f)
                                SrcOverPremul(ref pr, ref pg, ref pb, ref pa, edgeLine.R, edgeLine.G, edgeLine.B, edgeLine.A * hCov);
                        }
                    }

                    // 6. Optional resting specular light baked directly into unhovered card surfaces
                    //    (eliminates per-frame Overlay/SoftLight radial gradient pass on all unhovered cards!)
                    if (includeRestLight)
                    {
                        float rt = MathF.Sqrt(dxCenter * dxCenter + dyCenterSq) * invRestRadius;
                        if (rt < 0.36f)
                        {
                            float la = rt <= 0.18f
                                ? restCenterA + (restMidA - restCenterA) * (rt / 0.18f)
                                : restMidA * (1f - (rt - 0.18f) / 0.18f);
                            if (la > 0.0005f)
                            {
                                if (lightBlend == BlendMode.Overlay)
                                    BlendOverlayWhite(ref pr, ref pg, ref pb, ref pa, la);
                                else if (lightBlend == BlendMode.SoftLight)
                                    BlendSoftLightWhite(ref pr, ref pg, ref pb, ref pa, la);
                                else
                                    SrcOverWhite(ref pr, ref pg, ref pb, ref pa, la);
                            }
                        }
                    }

                    byte ai = ToByte(pa);
                    int o = px * 4;
                    row[o] = Math.Min(ai, ToByte(pr));
                    row[o + 1] = Math.Min(ai, ToByte(pg));
                    row[o + 2] = Math.Min(ai, ToByte(pb));
                    row[o + 3] = ai;
                }
            }

            bitmap.Invalidate();
            return bitmap;
        }
        finally
        {
            if (guillocheCov is not null)
            {
                ArrayPool<float>.Shared.Return(guillocheCov);
            }
        }
    }

    // -------------------------------------------------------------------------
    // 4. Pre-baked EMV Chip (replaces BoxShadow + 3 Gradients + 8 Lines + 2 Strokes)
    // -------------------------------------------------------------------------

    public static Bitmap? GetChip(bool gold, float scale)
    {
        float effScale = float.IsFinite(scale) && scale > 0.25f ? MathF.Min(scale, 2.5f) : 1f;
        var key = new ChipKey(gold, (int)MathF.Round(effScale * 100f));
        if (s_chips.TryGetValue(key, out var existing) && !existing.IsDisposed)
        {
            return existing;
        }
        TrimCache(s_chips, 12);
        var bmp = BakeChip(gold, effScale);
        s_chips[key] = bmp;
        return bmp;
    }

    public const float ChipBleedDesign = 2f;

    private static Bitmap BakeChip(bool gold, float effScale)
    {
        float pxPerUnit = effScale * 1.0f;
        int pw = Math.Max(8, (int)MathF.Ceiling(54f * pxPerUnit));
        int ph = Math.Max(8, (int)MathF.Ceiling(42f * pxPerUnit));
        float invPx = 1f / pxPerUnit;

        var colors = gold ? s_goldChipColors : s_silverChipColors;
        var bitmap = new Bitmap(new PixelSize(pw, ph), PixelFormat.Rgba8888);

        for (int py = 0; py < ph; py++)
        {
            var row = bitmap.GetRow(py);
            float dy = (py + 0.5f) * invPx - ChipBleedDesign;
            for (int px = 0; px < pw; px++)
            {
                float dx = (px + 0.5f) * invPx - ChipBleedDesign;

                float pr = 0f, pg = 0f, pb = 0f, pa = 0f;

                float shadowSdf = RoundRectSdf(dx - 25f, dy - 19.5f, 24.5f, 18.5f, 7f);
                float plateSdf = RoundRectSdf(dx - 25f, dy - 19f, 24.5f, 18.5f, 7f);
                if (shadowSdf < 2.0f && plateSdf > -0.5f)
                {
                    float sh = 0.5f - 0.5f * MathF.Tanh(shadowSdf * 1.15f);
                    float outPlate = Math.Clamp(plateSdf * pxPerUnit + 0.5f, 0f, 1f);
                    float sa = 0.28f * sh * outPlate;
                    if (sa > 0.001f) pa = sa;
                }

                float plateCov = Math.Clamp(0.5f - plateSdf * pxPerUnit, 0f, 1f);
                if (plateCov > 0.001f)
                {
                    float tPlate = ((dx - 0.5f) * 49f + (dy - 0.5f) * 37f) / (49f * 49f + 37f * 37f);
                    Eval5Stops(tPlate, colors, out float cr, out float cg, out float cb);

                    float padSdf = RoundRectSdf(dx - 25f, dy - 19f, 9f, 11f, 3.5f);
                    float padCov = Math.Clamp(0.5f - padSdf * pxPerUnit, 0f, 1f);
                    if (padCov > 0.001f)
                    {
                        float tPad = ((dx - 34f) * (-18f) + (dy - 8f) * 22f) / (18f * 18f + 22f * 22f);
                        Eval5Stops(tPad, colors, out float rr, out float rg, out float rb);
                        cr += (rr - cr) * padCov;
                        cg += (rg - cg) * padCov;
                        cb += (rb - cb) * padCov;
                    }

                    float lineDist = MathF.Abs(padSdf);
                    if (dx >= 0.5f && dx <= 16f)
                    {
                        lineDist = MathF.Min(lineDist, MathF.Abs(dy - 12.5f));
                        lineDist = MathF.Min(lineDist, MathF.Abs(dy - 25.5f));
                    }
                    if (dx >= 34f && dx <= 49.5f)
                    {
                        lineDist = MathF.Min(lineDist, MathF.Abs(dy - 12.5f));
                        lineDist = MathF.Min(lineDist, MathF.Abs(dy - 25.5f));
                    }
                    if (dy >= 0.5f && dy <= 8f) lineDist = MathF.Min(lineDist, MathF.Abs(dx - 25f));
                    if (dy >= 30f && dy <= 37.5f) lineDist = MathF.Min(lineDist, MathF.Abs(dx - 25f));
                    if (dx >= 13f && dx <= 16f) lineDist = MathF.Min(lineDist, MathF.Abs(dy - 19f));
                    if (dx >= 34f && dx <= 37f) lineDist = MathF.Min(lineDist, MathF.Abs(dy - 19f));

                    float lineCov = Math.Clamp((0.35f - lineDist) * pxPerUnit + 0.5f, 0f, 1f);
                    if (lineCov > 0.001f)
                    {
                        float la = 0.32f * lineCov;
                        cr *= 1f - la;
                        cg *= 1f - la;
                        cb *= 1f - la;
                    }

                    float tGloss = (dy - 0.5f) / 37f;
                    if (tGloss < 0.45f)
                    {
                        float ga = 0.55f * (1f - Math.Max(0f, tGloss) / 0.45f);
                        cr = ga + cr * (1f - ga);
                        cg = ga + cg * (1f - ga);
                        cb = ga + cb * (1f - ga);
                    }

                    float borderCov = Math.Clamp((0.35f - MathF.Abs(plateSdf)) * pxPerUnit + 0.5f, 0f, 1f);
                    if (borderCov > 0.001f)
                    {
                        float ba = 0.28f * borderCov;
                        cr *= 1f - ba;
                        cg *= 1f - ba;
                        cb *= 1f - ba;
                    }

                    SrcOverPremul(ref pr, ref pg, ref pb, ref pa, cr, cg, cb, plateCov);
                }

                byte ai = ToByte(pa);
                int o = px * 4;
                row[o] = Math.Min(ai, ToByte(pr));
                row[o + 1] = Math.Min(ai, ToByte(pg));
                row[o + 2] = Math.Min(ai, ToByte(pb));
                row[o + 3] = ai;
            }
        }
        bitmap.Invalidate();
        return bitmap;
    }

    // -------------------------------------------------------------------------
    // 5. Pre-baked Contactless 4-Arc Mark (replaces semi-transparent StrokePath!)
    // -------------------------------------------------------------------------

    public static Bitmap? GetContactless(Color ink, float scale)
    {
        float effScale = float.IsFinite(scale) && scale > 0.25f ? MathF.Min(scale, 2.5f) : 1f;
        var key = new ContactlessKey(PackColor(ink), (int)MathF.Round(effScale * 100f));
        if (s_contactless.TryGetValue(key, out var existing) && !existing.IsDisposed)
        {
            return existing;
        }
        TrimCache(s_contactless, 16);
        var bmp = BakeContactless(ink, effScale);
        s_contactless[key] = bmp;
        return bmp;
    }

    private static Bitmap BakeContactless(Color ink, float effScale)
    {
        int size = Math.Clamp((int)MathF.Ceiling(24f * effScale), 16, 64);
        float pxPerUnit = size / 24f;
        float invPx = 1f / pxPerUnit;
        const float halfStroke = 1.7f * 0.5f;

        ReadOnlySpan<float> xs = [5.5f, 9.0f, 12.5f, 16.0f];
        ReadOnlySpan<float> hs = [6.0f, 11.0f, 16.0f, 21.0f];
        Span<float> cxs = stackalloc float[4];
        Span<float> radii = stackalloc float[4];
        Span<float> halfAngles = stackalloc float[4];
        Span<float> endX = stackalloc float[4];
        Span<float> endY = stackalloc float[4];
        for (int i = 0; i < 4; i++)
        {
            float half = hs[i] * 0.5f;
            float r = hs[i] * 0.62f;
            float dx = MathF.Sqrt(MathF.Max(0f, r * r - half * half));
            cxs[i] = xs[i] - dx;
            radii[i] = r;
            halfAngles[i] = MathF.Asin(Math.Clamp(half / r, -1f, 1f));
            endX[i] = xs[i];
            endY[i] = half;
        }

        var bitmap = new Bitmap(new PixelSize(size, size), PixelFormat.Rgba8888);
        for (int py = 0; py < size; py++)
        {
            var row = bitmap.GetRow(py);
            float uy = (py + 0.5f) * invPx;
            float ay = MathF.Abs(uy - 12f);
            for (int px = 0; px < size; px++)
            {
                float ux = (px + 0.5f) * invPx;
                float minDist = 1e9f;
                for (int i = 0; i < 4; i++)
                {
                    float rx = ux - cxs[i];
                    float ang = MathF.Atan2(ay, rx);
                    float d;
                    if (ang <= halfAngles[i])
                    {
                        d = MathF.Abs(MathF.Sqrt(rx * rx + ay * ay) - radii[i]);
                    }
                    else
                    {
                        float ex = ux - endX[i];
                        float ey = ay - endY[i];
                        d = MathF.Sqrt(ex * ex + ey * ey);
                    }
                    if (d < minDist) minDist = d;
                }

                float cov = Math.Clamp((halfStroke - minDist) * pxPerUnit + 0.5f, 0f, 1f);
                float a = ink.A * cov;
                byte ai = ToByte(a);
                int o = px * 4;
                row[o] = Math.Min(ai, ToByte(ink.R * a));
                row[o + 1] = Math.Min(ai, ToByte(ink.G * a));
                row[o + 2] = Math.Min(ai, ToByte(ink.B * a));
                row[o + 3] = ai;
            }
        }
        bitmap.Invalidate();
        return bitmap;
    }

    // -------------------------------------------------------------------------
    // Fast Raster Helpers (Guilloche, SDF, Separable Blur, Hoisted Noise, Blend)
    // -------------------------------------------------------------------------

    private static void RasterizeGuilloche(float[] cov, int pw, int ph, float cardWidth, float cardHeight, float scale)
    {
        const int rings = 14;
        const int lobes = 9;
        const int segments = 216;
        const float cx = 616f, cy = 216f, inner = 70f, outer = 304f, aspect = 0.78f, amplitude = 9.5f;

        float fit = MathF.Max(cardWidth / 856f, cardHeight / 540f);
        float ox = (cardWidth - 856f * fit) * 0.5f;
        float oy = (cardHeight - 540f * fit) * 0.5f;
        float mapScale = fit * scale;
        float mapOx = ox * scale;
        float mapOy = oy * scale;
        float halfStroke = 1.7f * 0.5f * mapScale;
        float reach = halfStroke + 1.0f;

        for (int ring = 0; ring < rings; ring++)
        {
            float radius = inner + (outer - inner) * ring / (rings - 1);
            float phase = ring * 0.21f;
            float prevX = 0f, prevY = 0f;
            for (int s = 0; s <= segments; s++)
            {
                float t = s * (MathF.PI * 2f / segments);
                float r = radius + amplitude * MathF.Sin(lobes * t + phase) * (0.6f + 0.4f * MathF.Cos(2f * t - phase));
                float curX = (cx + r * MathF.Cos(t)) * mapScale + mapOx;
                float curY = (cy + r * aspect * MathF.Sin(t)) * mapScale + mapOy;
                if (s > 0)
                {
                    StampSegment(cov, pw, ph, prevX, prevY, curX, curY, halfStroke, reach);
                }
                prevX = curX;
                prevY = curY;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void StampSegment(float[] cov, int pw, int ph, float x0, float y0, float x1, float y1, float halfStroke, float reach)
    {
        float minX = MathF.Min(x0, x1) - reach;
        float maxX = MathF.Max(x0, x1) + reach;
        float minY = MathF.Min(y0, y1) - reach;
        float maxY = MathF.Max(y0, y1) + reach;
        if (maxX < 0f || minX >= pw || maxY < 0f || minY >= ph)
        {
            return;
        }
        int ix0 = Math.Max(0, (int)MathF.Floor(minX));
        int ix1 = Math.Min(pw - 1, (int)MathF.Ceiling(maxX));
        int iy0 = Math.Max(0, (int)MathF.Floor(minY));
        int iy1 = Math.Min(ph - 1, (int)MathF.Ceiling(maxY));

        float vx = x1 - x0;
        float vy = y1 - y0;
        float lenSq = vx * vx + vy * vy;
        float invLenSq = lenSq > 1e-6f ? 1f / lenSq : 0f;

        for (int y = iy0; y <= iy1; y++)
        {
            float py = y + 0.5f - y0;
            int rowOff = y * pw;
            for (int x = ix0; x <= ix1; x++)
            {
                float px = x + 0.5f - x0;
                float h = Math.Clamp((px * vx + py * vy) * invLenSq, 0f, 1f);
                float dx = px - vx * h;
                float dy = py - vy * h;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                float c = Math.Clamp(halfStroke + 0.5f - d, 0f, 1f);
                if (c > cov[rowOff + x])
                {
                    cov[rowOff + x] = c;
                }
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float RoundRectSdf(float dx, float dy, float hx, float hy, float r)
    {
        float qx = MathF.Abs(dx) - (hx - r);
        float qy = MathF.Abs(dy) - (hy - r);
        float ox = MathF.Max(qx, 0f);
        float oy = MathF.Max(qy, 0f);
        return MathF.Sqrt(ox * ox + oy * oy) + MathF.Min(MathF.Max(qx, qy), 0f) - r;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float RoundRectCoverage(float dx, float dy, float hx, float hy, float r)
        => Math.Clamp(0.5f - RoundRectSdf(dx, dy, hx, hy, r), 0f, 1f);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float EllipticalRoundRectCoverage(float dx, float dy, float hx, float hy, float rx, float ry)
    {
        float ax = MathF.Abs(dx);
        float ay = MathF.Abs(dy);
        if (ax >= hx + 0.5f || ay >= hy + 0.5f) return 0f;
        float qx = ax - (hx - rx);
        float qy = ay - (hy - ry);
        if (qx <= 0f || qy <= 0f || rx <= 0.01f || ry <= 0.01f)
        {
            float d = MathF.Max(ax - hx, ay - hy);
            return d <= -0.5f ? 1f : Math.Clamp(0.5f - d, 0f, 1f);
        }
        float nx = qx / rx;
        float ny = qy / ry;
        float distNorm = MathF.Sqrt(nx * nx + ny * ny);
        float grad = MathF.Sqrt((nx / rx) * (nx / rx) + (ny / ry) * (ny / ry));
        float dApprox = grad > 1e-6f ? (distNorm - 1f) / grad : 0f;
        return Math.Clamp(0.5f - dApprox, 0f, 1f);
    }

    private static void FillRoundRectCoverage(float[] buf, int pw, int ph, float scale, float left, float top, float width, float height, float r)
    {
        float cx = (left + width * 0.5f) * scale;
        float cy = (top + height * 0.5f) * scale;
        float hx = width * 0.5f * scale;
        float hy = height * 0.5f * scale;
        float cr = r * scale;
        for (int y = 0; y < ph; y++)
        {
            int rowOff = y * pw;
            float dy = y + 0.5f - cy;
            if (MathF.Abs(dy) >= hy + 0.5f)
            {
                Array.Clear(buf, rowOff, pw);
                continue;
            }
            for (int x = 0; x < pw; x++)
            {
                buf[rowOff + x] = RoundRectCoverage(x + 0.5f - cx, dy, hx, hy, cr);
            }
        }
    }

    private static void FillEllipticalRoundRectCoverage(float[] buf, int pw, int ph, float scale, float left, float top, float width, float height, float rx, float ry)
    {
        float cx = (left + width * 0.5f) * scale;
        float cy = (top + height * 0.5f) * scale;
        float hx = width * 0.5f * scale;
        float hy = height * 0.5f * scale;
        float crx = rx * scale;
        float cry = ry * scale;
        for (int y = 0; y < ph; y++)
        {
            int rowOff = y * pw;
            float dy = y + 0.5f - cy;
            if (MathF.Abs(dy) >= hy + 0.5f)
            {
                Array.Clear(buf, rowOff, pw);
                continue;
            }
            for (int x = 0; x < pw; x++)
            {
                buf[rowOff + x] = EllipticalRoundRectCoverage(x + 0.5f - cx, dy, hx, hy, crx, cry);
            }
        }
    }

    private static void BlurFloat(float[] data, float[] scratch, int w, int h, float sigma)
    {
        if (sigma <= 0.1f) return;
        if (sigma <= 3.0f)
        {
            int radius = Math.Max(1, (int)MathF.Ceiling(sigma * 3f));
            Span<float> kernel = stackalloc float[radius * 2 + 1];
            float inv2s2 = 1f / (2f * sigma * sigma);
            float sum = 0f;
            for (int k = -radius; k <= radius; k++)
            {
                float weight = MathF.Exp(-k * k * inv2s2);
                kernel[k + radius] = weight;
                sum += weight;
            }
            float invSum = 1f / sum;
            for (int i = 0; i < kernel.Length; i++) kernel[i] *= invSum;

            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    float acc = 0f;
                    for (int k = -radius; k <= radius; k++)
                    {
                        int sx = x + k;
                        if ((uint)sx < (uint)w) acc += data[row + sx] * kernel[k + radius];
                    }
                    scratch[row + x] = acc;
                }
            }
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    float acc = 0f;
                    for (int k = -radius; k <= radius; k++)
                    {
                        int sy = y + k;
                        if ((uint)sy < (uint)h) acc += scratch[sy * w + x] * kernel[k + radius];
                    }
                    data[row + x] = acc;
                }
            }
            return;
        }

        float wIdeal = MathF.Sqrt(4f * sigma * sigma + 1f);
        int wl = (int)MathF.Floor(wIdeal);
        if ((wl & 1) == 0) wl--;
        int wu = wl + 2;
        float mIdeal = (12f * sigma * sigma - 3f * wl * wl - 12f * wl - 9f) / (-4f * wl - 4f);
        int m = Math.Clamp((int)MathF.Round(mIdeal), 0, 3);

        for (int pass = 0; pass < 3; pass++)
        {
            int boxW = pass < m ? wl : wu;
            int r = Math.Max(1, (boxW - 1) / 2);
            BoxBlurH(data, scratch, w, h, r);
            BoxBlurV(scratch, data, w, h, r);
        }
    }

    private static void BoxBlurH(float[] src, float[] dst, int w, int h, int r)
    {
        float inv = 1f / (2 * r + 1);
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            float sum = 0f;
            int initMax = Math.Min(w - 1, r);
            for (int x = 0; x <= initMax; x++) sum += src[row + x];
            for (int x = 0; x < w; x++)
            {
                dst[row + x] = sum * inv;
                int addIdx = x + r + 1;
                if (addIdx < w) sum += src[row + addIdx];
                int remIdx = x - r;
                if (remIdx >= 0) sum -= src[row + remIdx];
            }
        }
    }

    private static void BoxBlurV(float[] src, float[] dst, int w, int h, int r)
    {
        float inv = 1f / (2 * r + 1);
        for (int x = 0; x < w; x++)
        {
            float sum = 0f;
            int initMax = Math.Min(h - 1, r);
            for (int y = 0; y <= initMax; y++) sum += src[y * w + x];
            for (int y = 0; y < h; y++)
            {
                dst[y * w + x] = sum * inv;
                int addIdx = y + r + 1;
                if (addIdx < h) sum += src[addIdx * w + x];
                int remIdx = y - r;
                if (remIdx >= 0) sum -= src[remIdx * w + x];
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float ValueNoiseRow(float x, int y0h, int y1h, float ty)
    {
        int x0 = (int)x;
        float fx = x - x0;
        float tx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
        int x0h = x0 * 374761393;
        int x1h = x0h + 374761393;
        float a = HashFloat(x0h + y0h);
        float b = HashFloat(x1h + y0h);
        float c = HashFloat(x0h + y1h);
        float d = HashFloat(x1h + y1h);
        float top = a + (b - a) * tx;
        float bottom = c + (d - c) * tx;
        return top + (bottom - top) * ty;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float HashFloat(int combined)
    {
        unchecked
        {
            uint h = (uint)combined;
            h = (h ^ (h >> 13)) * 1103515245u;
            h ^= h >> 16;
            return (h & 0xFFFFFFu) * (1f / 0xFFFFFFu);
        }
    }

    private static void ComputeCssLineProjection(float degrees, float w, float h, out float dx, out float dy, out float invLen)
    {
        float rad = degrees * (MathF.PI / 180f);
        dx = MathF.Sin(rad);
        dy = -MathF.Cos(rad);
        float len = MathF.Abs(w * dx) + MathF.Abs(h * dy);
        invLen = len > 1e-6f ? 1f / len : 0f;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Eval3Stops(float t, float midPos, Color c0, Color c1, Color c2, out float r, out float g, out float b, out float a)
    {
        if (t <= 0f) { r = c0.R; g = c0.G; b = c0.B; a = c0.A; return; }
        if (t >= 1f) { r = c2.R; g = c2.G; b = c2.B; a = c2.A; return; }
        if (t <= midPos)
        {
            float u = t / midPos;
            r = c0.R + (c1.R - c0.R) * u;
            g = c0.G + (c1.G - c0.G) * u;
            b = c0.B + (c1.B - c0.B) * u;
            a = c0.A + (c1.A - c0.A) * u;
        }
        else
        {
            float u = (t - midPos) / (1f - midPos);
            r = c1.R + (c2.R - c1.R) * u;
            g = c1.G + (c2.G - c1.G) * u;
            b = c1.B + (c2.B - c1.B) * u;
            a = c1.A + (c2.A - c1.A) * u;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Eval5Stops(float t, Color[] stops, out float r, out float g, out float b)
    {
        float scaled = Math.Clamp(t, 0f, 1f) * 4f;
        int seg = Math.Clamp((int)scaled, 0, 3);
        float frac = scaled - seg;
        Color c0 = stops[seg];
        Color c1 = stops[seg + 1];
        r = c0.R + (c1.R - c0.R) * frac;
        g = c0.G + (c1.G - c0.G) * frac;
        b = c0.B + (c1.B - c0.B) * frac;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float EvalTriangleAlpha(float t, float t0, float tMid, float t1, float peak)
    {
        if (t <= t0 || t >= t1) return 0f;
        if (t <= tMid) return peak * ((t - t0) / (tMid - t0));
        return peak * (1f - (t - tMid) / (t1 - tMid));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void BlendOverlayGray(ref float pr, ref float pg, ref float pb, ref float pa, float cs, float sa)
    {
        float invDa = 1f - pa;
        float invSa = 1f - sa;
        float csPre = cs * sa;
        if (pa > 1e-5f)
        {
            float invA = 1f / pa;
            float br = pr * invA;
            float bg = pg * invA;
            float bb = pb * invA;
            float sada = sa * pa;
            float or = br <= 0.5f ? 2f * br * cs : 1f - 2f * (1f - br) * (1f - cs);
            float og = bg <= 0.5f ? 2f * bg * cs : 1f - 2f * (1f - bg) * (1f - cs);
            float ob = bb <= 0.5f ? 2f * bb * cs : 1f - 2f * (1f - bb) * (1f - cs);
            pr = csPre * invDa + pr * invSa + sada * or;
            pg = csPre * invDa + pg * invSa + sada * og;
            pb = csPre * invDa + pb * invSa + sada * ob;
        }
        else
        {
            pr = csPre;
            pg = csPre;
            pb = csPre;
        }
        pa = sa + pa * invSa;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void BlendOverlayWhite(ref float pr, ref float pg, ref float pb, ref float pa, float sa)
    {
        // Overlay(cb, 1.0) = cb <= 0.5 ? 2*cb : 1.0
        float invDa = 1f - pa;
        float invSa = 1f - sa;
        if (pa > 1e-5f)
        {
            float invA = 1f / pa;
            float br = pr * invA;
            float bg = pg * invA;
            float bb = pb * invA;
            float sada = sa * pa;
            float or = br <= 0.5f ? 2f * br : 1f;
            float og = bg <= 0.5f ? 2f * bg : 1f;
            float ob = bb <= 0.5f ? 2f * bb : 1f;
            pr = sa * invDa + pr * invSa + sada * or;
            pg = sa * invDa + pg * invSa + sada * og;
            pb = sa * invDa + pb * invSa + sada * ob;
        }
        else
        {
            pr = sa;
            pg = sa;
            pb = sa;
        }
        pa = sa + pa * invSa;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void BlendSoftLightWhite(ref float pr, ref float pg, ref float pb, ref float pa, float sa)
    {
        // W3C SoftLight(cb, 1.0) = cb + (D(cb) - cb) = D(cb), where D(cb) = cb <= 0.25 ? ((16cb-12)cb+4)cb : sqrt(cb)
        float invDa = 1f - pa;
        float invSa = 1f - sa;
        if (pa > 1e-5f)
        {
            float invA = 1f / pa;
            float br = pr * invA;
            float bg = pg * invA;
            float bb = pb * invA;
            float sada = sa * pa;
            pr = sa * invDa + pr * invSa + sada * SoftLightD(br);
            pg = sa * invDa + pg * invSa + sada * SoftLightD(bg);
            pb = sa * invDa + pb * invSa + sada * SoftLightD(bb);
        }
        else
        {
            pr = sa;
            pg = sa;
            pb = sa;
        }
        pa = sa + pa * invSa;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float SoftLightD(float cb)
        => cb <= 0.25f ? ((16f * cb - 12f) * cb + 4f) * cb : MathF.Sqrt(cb);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SrcOverWhite(ref float pr, ref float pg, ref float pb, ref float pa, float sa)
    {
        float inv = 1f - sa;
        pr = sa + pr * inv;
        pg = sa + pg * inv;
        pb = sa + pb * inv;
        pa = sa + pa * inv;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SrcOverPremul(ref float pr, ref float pg, ref float pb, ref float pa, float sr, float sg, float sb, float sa)
    {
        float inv = 1f - sa;
        pr = sr * sa + pr * inv;
        pg = sg * sa + pg * inv;
        pb = sb * sa + pb * inv;
        pa = sa + pa * inv;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte ToByte(float v) => (byte)Math.Clamp((int)(v * 255f + 0.5f), 0, 255);
}
