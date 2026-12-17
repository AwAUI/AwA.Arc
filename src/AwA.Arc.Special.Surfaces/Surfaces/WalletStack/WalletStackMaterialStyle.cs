using System;
using System.Collections.Concurrent;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>Procedural surface noise kinds for card faces.</summary>
internal enum WalletStackNoise
{
    /// <summary>Fine isotropic grain (black, glass, and color cards).</summary>
    Grain,

    /// <summary>Anisotropic noise stretched horizontally (brushed metal).</summary>
    Brushed,
}

/// <summary>
/// Theme-dependent shadow tokens and literal OKLCH material parameters for <see cref="WalletStack"/>
/// (Arc Wallet stack, design reference).
/// </summary>
internal sealed class WalletStackMaterialStyle
{
    private Color _tint;
    internal Color TintColor => _tint;

    private static readonly WalletStackMaterialStyle s_blackLight = CreateBlack(dark: false);
    private static readonly WalletStackMaterialStyle s_blackDark = CreateBlack(dark: true);
    private static readonly WalletStackMaterialStyle s_glassLight = CreateGlass(dark: false);
    private static readonly WalletStackMaterialStyle s_glassDark = CreateGlass(dark: true);
    private static readonly WalletStackMaterialStyle s_metalLight = CreateMetal(dark: false);
    private static readonly WalletStackMaterialStyle s_metalDark = CreateMetal(dark: true);
    private static readonly WalletStackMaterialStyle s_brickLight = ColorStyle(WalletStackSamples.BrickTint, dark: false);
    private static readonly WalletStackMaterialStyle s_brickDark = ColorStyle(WalletStackSamples.BrickTint, dark: true);

    public WalletStackMaterial Kind { get; private init; }
    public bool IsDark { get; private init; }
    public Color Ink { get; private init; }
    public double ProductAlpha { get; private init; }
    public Color NumberInk { get; private init; }
    public Color EmbossLight { get; private init; }
    public Color EmbossDark { get; private init; }
    public Color EdgeLine { get; private init; }
    public Color EdgeTop { get; private init; }
    public Color EdgeBottom { get; private init; }
    public bool GoldChip { get; private init; }
    public WalletStackNoise NoiseKind { get; private init; }
    public double NoiseFrequency { get; private init; }
    public double NoiseOpacity { get; private init; }
    public int NoiseSeed { get; private init; }
    public BlendMode NoiseBlend { get; private init; }
    public BlendMode LightBlend { get; private init; }
    public (double Center, double Mid) LightStops { get; private init; }
    public Color Fallback { get; private init; }

    /// <summary>Soft drop shadow color (light oklch(.22 .02 260 / .26), dark black / .7).</summary>
    public static Color SoftShadowColor(bool isDark)
        => isDark ? Oklch.ToColor(0, 0, 0, 0.70) : Oklch.ToColor(0.22, 0.02, 260, 0.26);

    /// <summary>Contact shadow color (light black / .16, dark black / .45).</summary>
    public static Color ContactShadowColor(bool isDark)
        => Oklch.ToColor(0, 0, 0, isDark ? 0.45 : 0.16);

    public static WalletStackMaterialStyle For(WalletStackCard card, bool dark) => card.Material switch
    {
        WalletStackMaterial.Black => dark ? s_blackDark : s_blackLight,
        WalletStackMaterial.Glass => dark ? s_glassDark : s_glassLight,
        WalletStackMaterial.Color => card.Tint is { } tint
            ? (tint.Equals(WalletStackSamples.BrickTint) ? (dark ? s_brickDark : s_brickLight) : ColorStyle(tint, dark))
            : (dark ? s_brickDark : s_brickLight),
        _ => dark ? s_metalDark : s_metalLight,
    };

    private static WalletStackMaterialStyle CreateBlack(bool dark) => new()
    {
        Kind = WalletStackMaterial.Black,
        IsDark = dark,
        Ink = Oklch.ToColor(0.9, 0.006, 260),
        ProductAlpha = 0.62,
        NumberInk = Oklch.ToColor(0.86, 0.008, 260),
        EmbossLight = Oklch.ToColor(1, 0, 0, 0.14),
        EmbossDark = Oklch.ToColor(0, 0, 0, 0.70),
        EdgeLine = Oklch.ToColor(1, 0, 0, 0.08),
        EdgeTop = Oklch.ToColor(1, 0, 0, 0.20),
        EdgeBottom = Oklch.ToColor(0, 0, 0, 0.50),
        GoldChip = false,
        NoiseKind = WalletStackNoise.Grain,
        NoiseFrequency = 0.9,
        NoiseOpacity = 0.22,
        NoiseSeed = 29,
        NoiseBlend = BlendMode.SrcOver,
        LightBlend = BlendMode.Screen,
        LightStops = (0.16, 0.04),
        Fallback = Oklch.ToColor(0.19, 0.024, 265),
    };

    private static WalletStackMaterialStyle CreateGlass(bool dark) => new()
    {
        Kind = WalletStackMaterial.Glass,
        IsDark = dark,
        Ink = dark ? Oklch.ToColor(0.96, 0.01, 230) : Oklch.ToColor(0.27, 0.03, 240),
        ProductAlpha = 0.70,
        NumberInk = dark ? Oklch.ToColor(0.96, 0.01, 230) : Oklch.ToColor(0.27, 0.03, 240),
        EmbossLight = Oklch.ToColor(1, 0, 0, 0.45),
        EmbossDark = Oklch.ToColor(0, 0, 0, 0.12),
        EdgeLine = Oklch.ToColor(1, 0, 0, dark ? 0.32 : 0.80),
        EdgeTop = Oklch.ToColor(1, 0, 0, dark ? 0.32 : 0.80),
        EdgeBottom = Oklch.ToColor(0, 0, 0, 0.08),
        GoldChip = false,
        NoiseKind = WalletStackNoise.Grain,
        NoiseFrequency = 0.8,
        NoiseOpacity = 0.14,
        NoiseSeed = 41,
        NoiseBlend = BlendMode.Overlay,
        LightBlend = BlendMode.SoftLight,
        LightStops = (0.42, 0.12),
        Fallback = dark ? Oklch.ToColor(0.6, 0.035, 230, 0.5) : Oklch.ToColor(0.93, 0.03, 220, 0.8),
    };

    private static WalletStackMaterialStyle CreateMetal(bool dark) => new()
    {
        Kind = WalletStackMaterial.Metal,
        IsDark = dark,
        Ink = Oklch.ToColor(0.3, 0.01, 260),
        ProductAlpha = 0.72,
        NumberInk = Oklch.ToColor(0.3, 0.01, 260),
        EmbossLight = Oklch.ToColor(1, 0, 0, 0.75),
        EmbossDark = Oklch.ToColor(0, 0, 0, 0.22),
        EdgeLine = Oklch.ToColor(0, 0, 0, 0.10),
        EdgeTop = Oklch.ToColor(1, 0, 0, 0.85),
        EdgeBottom = Oklch.ToColor(0, 0, 0, 0.18),
        GoldChip = true,
        NoiseKind = WalletStackNoise.Brushed,
        NoiseFrequency = 0.9,
        NoiseOpacity = 0.50,
        NoiseSeed = 7,
        NoiseBlend = BlendMode.Overlay,
        LightBlend = BlendMode.Overlay,
        LightStops = (0.42, 0.12),
        Fallback = Oklch.ToColor(0.88, 0.004, 260),
    };

    private static WalletStackMaterialStyle ColorStyle(Color tint, bool dark)
    {
        var (l, _, _) = Oklch.FromColor(tint);
        return new WalletStackMaterialStyle
        {
            Kind = WalletStackMaterial.Color,
            IsDark = dark,
            _tint = tint,
            Ink = Oklch.ToColor(0.98, 0.01, 260),
            ProductAlpha = 0.72,
            NumberInk = Oklch.ToColor(0.98, 0.01, 260),
            EmbossLight = Oklch.ToColor(1, 0, 0, 0.20),
            EmbossDark = Oklch.ToColor(0, 0, 0, 0.40),
            EdgeLine = Oklch.ToColor(1, 0, 0, 0.12),
            EdgeTop = Oklch.ToColor(1, 0, 0, 0.35),
            EdgeBottom = Oklch.ToColor(0, 0, 0, 0.35),
            GoldChip = true,
            NoiseKind = WalletStackNoise.Grain,
            NoiseFrequency = 0.85,
            NoiseOpacity = 0.16,
            NoiseSeed = 53,
            NoiseBlend = BlendMode.Overlay,
            LightBlend = BlendMode.SoftLight,
            LightStops = (0.42, 0.12),
            Fallback = Oklch.ToColor(Math.Clamp(l, 0, 1), 0.1, 28),
        };
    }

    /// <summary>Paints the material's base layers onto <paramref name="rect"/>.</summary>
    public void PaintBase(DrawingContext dc, Rect rect)
    {
        switch (Kind)
        {
            case WalletStackMaterial.Black:
                dc.FillRect(rect, new Paint(Radial(rect, 1.1, 1.3, 0.08, 0.0,
                    new GradientStop(0f, Oklch.ToColor(0.29, 0.03, 265)),
                    new GradientStop(0.55f, Oklch.ToColor(0.17, 0.022, 265)),
                    new GradientStop(1f, Oklch.ToColor(0.12, 0.016, 265)))));
                break;

            case WalletStackMaterial.Glass:
            {
                var (start, end) = CssLine(135.0, rect);
                GradientStop[] stops = IsDark
                    ? [
                        new GradientStop(0.0f, Oklch.ToColor(0.72, 0.03, 220, 0.42)),
                        new GradientStop(0.55f, Oklch.ToColor(0.52, 0.04, 235, 0.34)),
                        new GradientStop(1.0f, Oklch.ToColor(0.64, 0.04, 260, 0.40)),
                    ]
                    : [
                        new GradientStop(0.0f, Oklch.ToColor(0.97, 0.02, 215, 0.80)),
                        new GradientStop(0.55f, Oklch.ToColor(0.91, 0.035, 225, 0.64)),
                        new GradientStop(1.0f, Oklch.ToColor(0.94, 0.03, 250, 0.74)),
                    ];
                dc.FillRect(rect, new Paint(new LinearGradientBrush(start, end, stops)));
                break;
            }

            case WalletStackMaterial.Color:
            {
                var (l, c, h) = Oklch.FromColor(_tint);
                dc.FillRect(rect, new Paint(Radial(rect, 1.3, 1.2, 0.12, 0.0,
                    new GradientStop(0f, Oklch.ToColor(Math.Min(1.0, l + 0.12), c, h)),
                    new GradientStop(0.48f, Oklch.ToColor(l, c, h)),
                    new GradientStop(1f, Oklch.ToColor(Math.Max(0.0, l - 0.14), c * 0.85, h)))));
                break;
            }

            default:
            {
                // Turned metal: seven alternating light and dark spokes around (58%, 46%), CSS from 215deg.
                // CSS 0deg is 12 o'clock (-Y); AwAUI ConicGradientBrush StartAngle 0 is 3 o'clock (+X).
                ReadOnlySpan<double> lightness = [0.86, 0.96, 0.79, 0.93, 0.83, 0.97, 0.86];
                ReadOnlySpan<double> chroma = [0.004, 0.002, 0.006, 0.003, 0.005, 0.002, 0.004];
                var stops = new GradientStop[7];
                for (int i = 0; i < 7; i++)
                {
                    stops[i] = new GradientStop(i / 6f, Oklch.ToColor(lightness[i], chroma[i], 260));
                }
                var center = new Point(rect.Left + rect.Width * 0.58f, rect.Top + rect.Height * 0.46f);
                float startRad = (float)((215.0 - 90.0) * Math.PI / 180.0);
                dc.FillRect(rect, new Paint(new ConicGradientBrush(center, startRad, stops)));
                dc.FillRect(rect, new Paint(Radial(rect, 1.2, 0.9, 0.22, 0.12,
                    new GradientStop(0f, Oklch.ToColor(1, 0, 0, 0.80)),
                    new GradientStop(0.5f, Oklch.ToColor(1, 0, 0, 0.0)))));
                break;
            }
        }
    }

    /// <summary>Paints the static reflection sweep bands over the material texture.</summary>
    public void PaintSweep(DrawingContext dc, Rect rect)
    {
        Color white = Oklch.ToColor(1, 0, 0);
        switch (Kind)
        {
            case WalletStackMaterial.Black:
            {
                var (s, e) = CssLine(118.0, rect);
                dc.FillRect(rect, new Paint(new LinearGradientBrush(s, e,
                [
                    new GradientStop(0.30f, Oklch.WithAlpha(white, 0.0)),
                    new GradientStop(0.44f, Oklch.WithAlpha(white, 0.07)),
                    new GradientStop(0.58f, Oklch.WithAlpha(white, 0.0)),
                ])));
                break;
            }

            case WalletStackMaterial.Glass:
            {
                var (s, e) = CssLine(160.0, rect);
                dc.FillRect(rect, new Paint(new LinearGradientBrush(s, e,
                [
                    new GradientStop(0.0f, Oklch.WithAlpha(white, 0.35)),
                    new GradientStop(0.38f, Oklch.WithAlpha(white, 0.0)),
                ])));
                Color cyan = Oklch.ToColor(0.8, 0.08, 200, 0.28);
                dc.FillRect(rect, new Paint(Radial(rect, 0.9, 0.7, 1.0, 1.0,
                    new GradientStop(0f, cyan),
                    new GradientStop(0.7f, Oklch.WithAlpha(cyan, 0.0)))));
                break;
            }

            case WalletStackMaterial.Color:
            {
                var (s, e) = CssLine(112.0, rect);
                dc.FillRect(rect, new Paint(new LinearGradientBrush(s, e,
                [
                    new GradientStop(0.22f, Oklch.WithAlpha(white, 0.0)),
                    new GradientStop(0.38f, Oklch.WithAlpha(white, 0.16)),
                    new GradientStop(0.52f, Oklch.WithAlpha(white, 0.03)),
                    new GradientStop(0.64f, Oklch.WithAlpha(white, 0.0)),
                ])));
                var (l, c, h) = Oklch.FromColor(_tint);
                Color glow = Oklch.ToColor(Math.Min(1.0, l + 0.16), c, h + 24.0, 0.30);
                dc.FillRect(rect, new Paint(Radial(rect, 0.7, 0.6, 1.0, 1.1,
                    new GradientStop(0f, glow),
                    new GradientStop(0.7f, Oklch.WithAlpha(glow, 0.0)))));
                break;
            }

            default:
            {
                var (s, e) = CssLine(104.0, rect);
                dc.FillRect(rect, new Paint(new LinearGradientBrush(s, e,
                [
                    new GradientStop(0.38f, Oklch.WithAlpha(white, 0.0)),
                    new GradientStop(0.47f, Oklch.WithAlpha(white, 0.34)),
                    new GradientStop(0.58f, Oklch.WithAlpha(white, 0.0)),
                ])));
                break;
            }
        }
    }

    /// <summary>CSS <c>linear-gradient(degrees, ...)</c> start and end points over <paramref name="rect"/>.</summary>
    public static (Point Start, Point End) CssLine(double degrees, Rect rect)
    {
        double a = degrees * Math.PI / 180.0;
        double dx = Math.Sin(a);
        double dy = -Math.Cos(a);
        double half = (Math.Abs(rect.Width * dx) + Math.Abs(rect.Height * dy)) * 0.5;
        double cx = rect.Left + rect.Width * 0.5;
        double cy = rect.Top + rect.Height * 0.5;
        return (
            new Point((float)(cx - dx * half), (float)(cy - dy * half)),
            new Point((float)(cx + dx * half), (float)(cy + dy * half)));
    }

    /// <summary>CSS <c>radial-gradient(rx% ry% at x% y%, ...)</c> as an elliptically transformed radial brush.</summary>
    public static RadialGradientBrush Radial(Rect rect, double rxFrac, double ryFrac, double xFrac, double yFrac, params GradientStop[] stops)
    {
        float rx = MathF.Max(1f, (float)(rect.Width * rxFrac));
        float ry = MathF.Max(1f, (float)(rect.Height * ryFrac));
        float cx = rect.Left + (float)(rect.Width * xFrac);
        float cy = rect.Top + (float)(rect.Height * yFrac);
        var transform = Matrix3x2.CreateScale(rx, ry) * Matrix3x2.CreateTranslation(cx, cy);
        return new RadialGradientBrush(Point.Zero, 1f, stops, SpreadMode.Pad, transform);
    }
}

/// <summary>
/// Procedural textures for <see cref="WalletStack"/> card faces:
/// cached value-noise bitmaps (isotropic grain &amp; anisotropic brushed metal) and the Black card's 14-ring guilloche rosette.
/// </summary>
internal static class WalletStackTextures
{
    private readonly record struct NoiseKey(WalletStackNoise Kind, int Seed, int Width, int Height, int FreqMilli, int AlphaMilli, int ScaleMilli);

    private static readonly ConcurrentDictionary<NoiseKey, Bitmap> s_noiseCache = new();
    private static readonly VectorPath s_guilloche = BuildGuilloche();

    /// <summary>
    /// Returns a cached premultiplied RGBA8888 gray noise bitmap whose alpha encodes the layer opacity.
    /// </summary>
    public static Bitmap? GetNoise(int widthPx, int heightPx, double scaling, WalletStackNoise kind, double frequency, double alpha, int seed)
    {
        if (widthPx <= 0 || heightPx <= 0)
        {
            return null;
        }

        // Cap noise resolution cleanly at 2x card pixels to keep cache light and crisp.
        int pw = Math.Clamp(widthPx, 2, 640);
        int ph = Math.Clamp(heightPx, 2, 420);
        double effectiveScale = pw / Math.Max(1.0, widthPx / Math.Max(0.5, scaling));

        var key = new NoiseKey(
            kind,
            seed,
            pw,
            ph,
            (int)Math.Round(frequency * 1000.0),
            (int)Math.Round(alpha * 1000.0),
            (int)Math.Round(effectiveScale * 100.0));

        if (s_noiseCache.TryGetValue(key, out var existing) && !existing.IsDisposed)
        {
            return existing;
        }

        if (s_noiseCache.Count > 32)
        {
            foreach (var kv in s_noiseCache)
            {
                if (s_noiseCache.TryRemove(kv.Key, out _))
                {
                    // Let GC collect old textures safely without disposing mid-frame.
                    break;
                }
            }
        }

        var bitmap = GenerateNoise(pw, ph, effectiveScale, kind, frequency, alpha, seed);
        s_noiseCache[key] = bitmap;
        return bitmap;
    }

    private static Bitmap GenerateNoise(int pw, int ph, double scaling, WalletStackNoise kind, double frequency, double alpha, int seed)
    {
        var bitmap = new Bitmap(new PixelSize(pw, ph), PixelFormat.Rgba8888);
        double a = Math.Clamp(alpha, 0.0, 1.0);
        byte ai = (byte)Math.Clamp((int)Math.Round(a * 255.0), 0, 255);
        double fx, fy;
        if (kind == WalletStackNoise.Brushed)
        {
            fx = 0.003 / scaling;
            fy = frequency / scaling;
        }
        else
        {
            fx = fy = frequency / scaling;
        }

        for (int y = 0; y < ph; y++)
        {
            var row = bitmap.GetRow(y);
            double yy = y * fy;
            double yy2 = yy * 2.0;
            for (int x = 0; x < pw; x++)
            {
                double xx = x * fx;
                double n = 0.62 * ValueNoise(xx, yy, seed) + 0.38 * ValueNoise(xx * 2.0, yy2, seed + 17);
                double gray = Math.Clamp(0.5 + (n - 0.5) * 0.9, 0.0, 1.0);
                byte gi = Math.Min(ai, (byte)Math.Clamp((int)Math.Round(gray * a * 255.0), 0, 255));
                int o = x * 4;
                row[o] = gi;
                row[o + 1] = gi;
                row[o + 2] = gi;
                row[o + 3] = ai;
            }
        }

        bitmap.Invalidate();
        return bitmap;
    }

    /// <summary>Smooth quintic-faded value noise in [0, 1].</summary>
    public static double ValueNoise(double x, double y, int seed)
    {
        int x0 = (int)Math.Floor(x);
        int y0 = (int)Math.Floor(y);
        double tx = Fade(x - x0);
        double ty = Fade(y - y0);
        double a = Hash(x0, y0, seed);
        double b = Hash(x0 + 1, y0, seed);
        double c = Hash(x0, y0 + 1, seed);
        double d = Hash(x0 + 1, y0 + 1, seed);
        double top = a + (b - a) * tx;
        double bottom = c + (d - c) * tx;
        return top + (bottom - top) * ty;
    }

    private static double Fade(double t) => t * t * t * (t * (t * 6.0 - 15.0) + 10.0);

    private static double Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1103515245u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (double)0xFFFFFF;
        }
    }

    /// <summary>
    /// Guilloche rosette for the Black card in an 856×540 design box:
    /// 14 closed rings about (616, 216), radii 70 → 304, vertical aspect 0.78, 9-lobe spiral wave.
    /// </summary>
    public static VectorPath Guilloche => s_guilloche;

    private static VectorPath BuildGuilloche()
    {
        const int rings = 14;
        const int lobes = 9;
        const int segments = 216;
        const double cx = 616.0, cy = 216.0, inner = 70.0, outer = 304.0, aspect = 0.78, amplitude = 9.5;
        var pb = new PathBuilder();
        for (int ring = 0; ring < rings; ring++)
        {
            double radius = inner + (outer - inner) * ring / (rings - 1);
            double phase = ring * 0.21;
            for (int s = 0; s <= segments; s++)
            {
                double t = s * Math.PI * 2.0 / segments;
                double r = radius + amplitude * Math.Sin(lobes * t + phase) * (0.6 + 0.4 * Math.Cos(2.0 * t - phase));
                float px = (float)(cx + r * Math.Cos(t));
                float py = (float)(cy + r * aspect * Math.Sin(t));
                if (s == 0)
                {
                    pb.MoveTo(px, py);
                }
                else
                {
                    pb.LineTo(px, py);
                }
            }
            pb.Close();
        }
        return pb.ToPath();
    }
}
