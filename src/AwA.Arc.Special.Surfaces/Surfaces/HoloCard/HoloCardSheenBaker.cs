using System;
using System.Runtime.CompilerServices;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Bakes and paints the three holographic optical layers over one face of a <see cref="HoloCard"/>
/// plus its 1 px inner edge light:
/// 1) 118° repeating OKLCH rainbow diffraction foil (ColorDodge, 260 % travel box, radial mask, hue-rotate LUT, Bayer dither),
/// 2) 20-dot jittered micro-sparkle glitter constellation (Overlay, front face at full motion, ±18 px parallax drift, 55 % disc mask),
/// 3) radial specular glare (Overlay, white 36 % → white 10 % at 32 % → black 14 % at 100 %, Bayer dither),
/// 4) crisp 1 px inner specular rim light.
/// Reuses <see cref="Bitmap"/> instances across frames for zero per-frame allocations.
/// </summary>
internal sealed class HoloCardSheenBaker : IDisposable
{
    private const int FoilDownsample = 4;
    private const int GlareDownsample = 4;
    private const int MaxGradientDimension = 128;
    private const double MaxGlitterDimension = 256.0;
    private const double LightEpsilon = 0.002;
    private const double ShineEpsilon = 0.002;
    private const double FlipEpsilon = 0.1;
    private const double IntensityEpsilon = 0.002;
    private const double GlitterTile = 120.0;
    private const double GlitterOverscan = 24.0;
    private const double FoilAngleDegrees = 118.0;
    private const double FoilPeriod = 0.35;
    private const double FoilBoxScale = 2.6;
    private const int LutSize = 256;

    private static readonly Stroke s_edgeStroke = new(1f);
    private static readonly byte[] s_bayer = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];
    private static readonly (double At, double R, double G, double B)[] s_foilStops = BuildFoilStops();

    /// <summary>The 120 px procedural glitter tile: 20 jittered dots in 3 sizes from a fixed xorshift seed.</summary>
    internal static readonly (double X, double Y, double Radius)[] GlitterDots = BuildGlitterDots();

    private readonly float[] _lut = new float[LutSize * 3];
    private Bitmap? _foil;
    private Bitmap? _glare;
    private Bitmap? _glitter;
    private int[] _written = new int[2048];
    private int _writtenCount;

    private float _bakedWidth = -1f;
    private float _bakedHeight = -1f;
    private double _glitterScale = 1.0;
    private double _bakedLightX = double.NaN;
    private double _bakedLightY = double.NaN;
    private double _bakedShine = double.NaN;
    private double _bakedFlip = double.NaN;
    private double _bakedIntensity = double.NaN;
    private bool _bakedGlitter;

    public bool NeedsBake(
        double lightX,
        double lightY,
        double shine,
        double flipAngle,
        double intensity,
        bool showsGlitter)
    {
        if (double.IsNaN(_bakedShine) || showsGlitter != _bakedGlitter)
        {
            return true;
        }
        bool activeNow = shine * intensity > 0.001;
        bool activeBaked = _bakedShine * _bakedIntensity > 0.001;
        if (activeNow != activeBaked)
        {
            return true;
        }
        if (!activeNow)
        {
            return false;
        }
        return Math.Abs(lightX - _bakedLightX) >= LightEpsilon
            || Math.Abs(lightY - _bakedLightY) >= LightEpsilon
            || Math.Abs(shine - _bakedShine) >= ShineEpsilon
            || Math.Abs(flipAngle - _bakedFlip) >= FlipEpsilon
            || Math.Abs(intensity - _bakedIntensity) >= IntensityEpsilon;
    }

    public void Paint(
        DrawingContext dc,
        Rect rect,
        float scale,
        double lightX,
        double lightY,
        double shine,
        double flipAngle,
        double intensity,
        bool showsGlitter,
        float cornerRadius)
    {
        _ = scale;
        if (rect.Width < 1f || rect.Height < 1f)
        {
            return;
        }

        double strength = Math.Clamp(shine * intensity, 0.0, 1.0);
        float radius = MathF.Max(0f, cornerRadius);

        dc.Save();
        if (radius > 0.5f)
        {
            dc.ClipRoundRect(new RoundRect(rect, radius));
        }

        if (strength > 0.001)
        {
            bool resized = EnsureBitmaps(rect.Width, rect.Height, showsGlitter);
            if (resized || NeedsBake(lightX, lightY, shine, flipAngle, intensity, showsGlitter))
            {
                BakeFoil(rect.Width, rect.Height, lightX, lightY, flipAngle, strength);
                BakeGlare(rect.Width, rect.Height, lightX, lightY, strength);
                if (showsGlitter && _glitter is not null)
                {
                    BakeGlitter(rect.Width, rect.Height, _glitterScale, lightX, lightY, strength);
                }

                _bakedLightX = lightX;
                _bakedLightY = lightY;
                _bakedShine = shine;
                _bakedFlip = flipAngle;
                _bakedIntensity = intensity;
                _bakedGlitter = showsGlitter;
            }

            if (_foil is not null)
            {
                dc.PushLayer(new LayerOptions(1f, BlendMode.ColorDodge, rect));
                dc.DrawImage(_foil, rect, ImageSampling.Linear, 1f);
                dc.PopLayer();
            }

            if (showsGlitter && _glitter is not null)
            {
                dc.PushLayer(new LayerOptions(1f, BlendMode.Overlay, rect));
                dc.DrawImage(_glitter, rect, ImageSampling.Nearest, 1f);
                dc.PopLayer();
            }

            if (_glare is not null)
            {
                dc.PushLayer(new LayerOptions(1f, BlendMode.Overlay, rect));
                dc.DrawImage(_glare, rect, ImageSampling.Linear, 1f);
                dc.PopLayer();
            }
        }

        dc.Restore();

        // 1 px inner edge light along the rounded face contour.
        float innerRadius = MathF.Max(0f, radius - 0.5f);
        dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), innerRadius), HoloCardMath.EdgeLightColor, s_edgeStroke);
    }

    private bool EnsureBitmaps(float width, float height, bool needsGlitter)
    {
        bool sizeChanged = MathF.Abs(_bakedWidth - width) >= 0.5f || MathF.Abs(_bakedHeight - height) >= 0.5f;
        if (!sizeChanged && _foil is not null && _glare is not null && (!needsGlitter || _glitter is not null))
        {
            return false;
        }

        if (sizeChanged || _foil is null || _glare is null)
        {
            DisposeBitmaps();
            int foilW = Math.Clamp((int)Math.Ceiling(width / FoilDownsample), 2, MaxGradientDimension);
            int foilH = Math.Clamp((int)Math.Ceiling(height / FoilDownsample), 2, MaxGradientDimension);
            int glareW = Math.Clamp((int)Math.Ceiling(width / GlareDownsample), 2, MaxGradientDimension);
            int glareH = Math.Clamp((int)Math.Ceiling(height / GlareDownsample), 2, MaxGradientDimension);

            _foil = new Bitmap(new PixelSize(foilW, foilH), PixelFormat.Rgba8888);
            _glare = new Bitmap(new PixelSize(glareW, glareH), PixelFormat.Rgba8888);
            _bakedWidth = width;
            _bakedHeight = height;
            _bakedLightX = double.NaN;
            _bakedShine = double.NaN;
        }

        if (needsGlitter && _glitter is null)
        {
            double maxDim = Math.Max(width, height);
            _glitterScale = maxDim > MaxGlitterDimension ? MaxGlitterDimension / maxDim : 1.0;
            int glitterW = Math.Max(1, (int)Math.Ceiling(width * _glitterScale));
            int glitterH = Math.Max(1, (int)Math.Ceiling(height * _glitterScale));
            _glitter = new Bitmap(new PixelSize(glitterW, glitterH), PixelFormat.Rgba8888);
            _writtenCount = 0;
            _bakedShine = double.NaN;
        }

        return true;
    }

    private void BakeFoil(double w, double h, double lightX, double lightY, double flipAngle, double strength)
    {
        var bitmap = _foil!;
        BuildLut(HoloCardMath.Hue(lightX, lightY, flipAngle));
        var (posX, posY) = HoloCardMath.FoilPosition(lightX, lightY, flipAngle);

        double boxW = w * FoilBoxScale;
        double boxH = h * FoilBoxScale;
        double offX = (w - boxW) * posX;
        double offY = (h - boxH) * posY;

        double angle = HoloCardMath.Radians(FoilAngleDegrees);
        double dirX = Math.Sin(angle);
        double dirY = -Math.Cos(angle);
        double length = Math.Abs(boxW * dirX) + Math.Abs(boxH * dirY);

        double lx = lightX * w;
        double ly = lightY * h;
        double radius = FarthestCorner(lx, ly, w, h);
        double alpha = HoloCardMath.FoilOpacity * strength;

        int pw = bitmap.Width;
        int ph = bitmap.Height;
        double sx = w / pw;
        double sy = h / ph;

        for (int py = 0; py < ph; py++)
        {
            double y = (py + 0.5) * sy;
            var row = bitmap.GetRow(py);
            for (int px = 0; px < pw; px++)
            {
                double x = (px + 0.5) * sx;
                double t = ((x - offX - boxW * 0.5) * dirX + (y - offY - boxH * 0.5) * dirY) / length + 0.5;
                double phase = t / FoilPeriod;
                phase -= Math.Floor(phase);
                int idx = Math.Min(LutSize - 1, (int)(phase * LutSize)) * 3;

                double dx = x - lx;
                double dy = y - ly;
                double dist = Math.Sqrt(dx * dx + dy * dy) / radius;
                double mask = dist <= 0.1 ? 1.0 : dist >= 0.7 ? 0.35 : 1.0 - (dist - 0.1) / 0.6 * 0.65;
                double a = alpha * mask;
                double dither = Dither(px, py);

                int o = px * 4;
                byte ai = Quantize(a, dither);
                row[o] = Math.Min(ai, Quantize(_lut[idx] * a, dither));
                row[o + 1] = Math.Min(ai, Quantize(_lut[idx + 1] * a, dither));
                row[o + 2] = Math.Min(ai, Quantize(_lut[idx + 2] * a, dither));
                row[o + 3] = ai;
            }
        }

        bitmap.Invalidate();
    }

    private void BakeGlare(double w, double h, double lightX, double lightY, double strength)
    {
        var bitmap = _glare!;
        double lx = lightX * w;
        double ly = lightY * h;
        double radius = FarthestCorner(lx, ly, w, h);

        int pw = bitmap.Width;
        int ph = bitmap.Height;
        double sx = w / pw;
        double sy = h / ph;

        for (int py = 0; py < ph; py++)
        {
            double y = (py + 0.5) * sy;
            var row = bitmap.GetRow(py);
            for (int px = 0; px < pw; px++)
            {
                double x = (px + 0.5) * sx;
                double dx = x - lx;
                double dy = y - ly;
                double r = Math.Sqrt(dx * dx + dy * dy) / radius;

                // Premultiplied stops: white 0.36 at 0%, white 0.10 at 32%, black 0.14 at 100%.
                double c;
                double a;
                if (r <= 0.32)
                {
                    double f = r / 0.32;
                    c = 0.36 + (0.10 - 0.36) * f;
                    a = c;
                }
                else
                {
                    double f = Math.Min(1.0, (r - 0.32) / 0.68);
                    c = 0.10 * (1.0 - f);
                    a = 0.10 + (0.14 - 0.10) * f;
                }

                double dither = Dither(px, py);
                byte ai = Quantize(a * strength, dither);
                byte ci = Math.Min(ai, Quantize(c * strength, dither));
                int o = px * 4;
                row[o] = ci;
                row[o + 1] = ci;
                row[o + 2] = ci;
                row[o + 3] = ai;
            }
        }

        bitmap.Invalidate();
    }

    private void BakeGlitter(double w, double h, double scale, double lightX, double lightY, double strength)
    {
        var bitmap = _glitter!;
        int pw = bitmap.Width;
        int ph = bitmap.Height;

        // Clear previously splatted pixels in O(dirty pixels).
        for (int i = 0; i < _writtenCount; i++)
        {
            int packed = _written[i];
            int py = packed >> 16;
            int px = packed & 0xFFFF;
            if ((uint)py < (uint)ph && (uint)px < (uint)pw)
            {
                var row = bitmap.GetRow(py);
                int o = px * 4;
                row[o] = 0;
                row[o + 1] = 0;
                row[o + 2] = 0;
                row[o + 3] = 0;
            }
        }
        _writtenCount = 0;

        double boxW = w + 2.0 * GlitterOverscan;
        double boxH = h + 2.0 * GlitterOverscan;
        var (driftX, driftY) = HoloCardMath.GlitterDrift(lightX, lightY);
        double originX = -GlitterOverscan + driftX;
        double originY = -GlitterOverscan + driftY;
        double cx = originX + lightX * boxW;
        double cy = originY + lightY * boxH;
        double reach = 0.55 * FarthestCorner(lightX * boxW, lightY * boxH, boxW, boxH);
        double invReach = 1.0 / reach;
        double alpha = HoloCardMath.GlitterOpacity * strength;

        int tilesX = (int)Math.Ceiling(boxW / GlitterTile);
        int tilesY = (int)Math.Ceiling(boxH / GlitterTile);

        for (int ty = 0; ty < tilesY; ty++)
        {
            for (int tx = 0; tx < tilesX; tx++)
            {
                for (int i = 0; i < GlitterDots.Length; i++)
                {
                    var dot = GlitterDots[i];
                    double x = originX + tx * GlitterTile + dot.X;
                    double y = originY + ty * GlitterTile + dot.Y;
                    if (x < -2.0 || y < -2.0 || x > w + 2.0 || y > h + 2.0)
                    {
                        continue;
                    }
                    double dx = x - cx;
                    double dy = y - cy;
                    double mask = 1.0 - Math.Sqrt(dx * dx + dy * dy) * invReach;
                    if (mask <= 0.0)
                    {
                        continue;
                    }
                    SplatDot(bitmap, pw, ph, x * scale, y * scale, dot.Radius * scale, alpha * mask);
                }
            }
        }

        bitmap.Invalidate();
    }

    private void SplatDot(Bitmap bitmap, int pw, int ph, double x, double y, double radius, double alpha)
    {
        bool tiny = radius < 0.7;
        double area = Math.PI * radius * radius;
        int reach = (int)Math.Ceiling(radius + 1.0);
        int fx = (int)Math.Floor(x);
        int fy = (int)Math.Floor(y);
        int x0 = Math.Max(0, fx - reach);
        int y0 = Math.Max(0, fy - reach);
        int x1 = Math.Min(pw - 1, fx + reach + 1);
        int y1 = Math.Min(ph - 1, fy + reach + 1);

        for (int py = y0; py <= y1; py++)
        {
            var row = bitmap.GetRow(py);
            double dy = py + 0.5 - y;
            double dy2 = dy * dy;
            double wy = tiny ? Math.Max(0.0, 1.0 - Math.Abs(dy)) : 0.0;
            for (int px = x0; px <= x1; px++)
            {
                double dx = px + 0.5 - x;
                double coverage;
                if (tiny)
                {
                    double wx = Math.Max(0.0, 1.0 - Math.Abs(dx));
                    coverage = Math.Min(1.0, area * wx * wy * 1.6);
                }
                else
                {
                    coverage = Math.Clamp(radius + 0.5 - Math.Sqrt(dx * dx + dy2), 0.0, 1.0);
                }

                if (coverage <= 0.002) continue;

                int o = px * 4;
                byte prevByte = row[o + 3];
                double prevAlpha = prevByte * (1.0 / 255.0);
                double a = Math.Min(1.0, prevAlpha + alpha * coverage * (1.0 - prevAlpha));
                byte q = Quantize(a, 0.0);
                row[o] = q;
                row[o + 1] = q;
                row[o + 2] = q;
                row[o + 3] = q;

                if (prevByte == 0 && q != 0)
                {
                    if (_writtenCount == _written.Length)
                    {
                        Array.Resize(ref _written, _written.Length * 2);
                    }
                    _written[_writtenCount++] = (py << 16) | (px & 0xFFFF);
                }
            }
        }
    }

    private void BuildLut(double hueDegrees)
    {
        double angle = HoloCardMath.Radians(hueDegrees);
        double cos = Math.Cos(angle);
        double sin = Math.Sin(angle);

        // Exact CSS hue-rotate() 3×3 matrix.
        double a00 = 0.213 + cos * 0.787 - sin * 0.213;
        double a01 = 0.715 - cos * 0.715 - sin * 0.715;
        double a02 = 0.072 - cos * 0.072 + sin * 0.928;
        double a10 = 0.213 - cos * 0.213 + sin * 0.143;
        double a11 = 0.715 + cos * 0.285 + sin * 0.140;
        double a12 = 0.072 - cos * 0.072 - sin * 0.283;
        double a20 = 0.213 - cos * 0.213 - sin * 0.787;
        double a21 = 0.715 - cos * 0.715 + sin * 0.715;
        double a22 = 0.072 + cos * 0.928 + sin * 0.072;

        int stop = 0;
        for (int i = 0; i < LutSize; i++)
        {
            double t = (i + 0.5) / LutSize;
            while (stop < s_foilStops.Length - 2 && t > s_foilStops[stop + 1].At)
            {
                stop++;
            }
            var (at0, r0, g0, b0) = s_foilStops[stop];
            var (at1, r1, g1, b1) = s_foilStops[stop + 1];
            double f = Math.Clamp((t - at0) / (at1 - at0), 0.0, 1.0);
            double r = r0 + (r1 - r0) * f;
            double g = g0 + (g1 - g0) * f;
            double b = b0 + (b1 - b0) * f;

            _lut[i * 3] = (float)Math.Clamp(a00 * r + a01 * g + a02 * b, 0.0, 1.0);
            _lut[i * 3 + 1] = (float)Math.Clamp(a10 * r + a11 * g + a12 * b, 0.0, 1.0);
            _lut[i * 3 + 2] = (float)Math.Clamp(a20 * r + a21 * g + a22 * b, 0.0, 1.0);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double FarthestCorner(double x, double y, double w, double h)
    {
        double dx = Math.Max(x, w - x);
        double dy = Math.Max(y, h - y);
        return Math.Max(1.0, Math.Sqrt(dx * dx + dy * dy));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Dither(int x, int y) => (s_bayer[((y & 3) << 2) | (x & 3)] + 0.5) / 16.0 - 0.5;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte Quantize(double value, double dither)
        => (byte)Math.Clamp((int)Math.Round(value * 255.0 + dither), 0, 255);

    private static (double, double, double, double)[] BuildFoilStops()
    {
        // OKLCH stops across one 35 % repeating period: pink, peach, mint, sky, lilac, pink.
        (double At, double L, double C, double H)[] stops =
        [
            (0.0, 0.80, 0.050, 340.0),
            (0.2, 0.86, 0.045,  70.0),
            (0.4, 0.88, 0.045, 150.0),
            (0.6, 0.84, 0.045, 220.0),
            (0.8, 0.80, 0.050, 290.0),
            (1.0, 0.80, 0.050, 340.0),
        ];
        var result = new (double, double, double, double)[stops.Length];
        for (int i = 0; i < stops.Length; i++)
        {
            var c = Oklch.ToColor(stops[i].L, stops[i].C, stops[i].H);
            result[i] = (stops[i].At, c.R, c.G, c.B);
        }
        return result;
    }

    private static (double X, double Y, double Radius)[] BuildGlitterDots()
    {
        // Jittered 5 × 4 grid over the 120 px tile: 4 large (1.5 px), 8 medium (1 px), 8 small (0.6 px).
        var dots = new (double, double, double)[20];
        uint state = 0x9E3779B9u;
        double Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0xFFFFFFu) / (double)0x1000000;
        }

        const double cellW = GlitterTile / 5.0;
        const double cellH = GlitterTile / 4.0;
        for (int i = 0; i < 20; i++)
        {
            int col = i % 5;
            int row = i / 5;
            double x = (col + 0.15 + 0.7 * Next()) * cellW;
            double y = (row + 0.15 + 0.7 * Next()) * cellH;
            double pick = Next();
            double radius = i % 5 == 2 ? 0.75 : pick < 0.5 ? 0.5 : 0.3;
            dots[i] = (x, y, radius);
        }
        return dots;
    }

    private void DisposeBitmaps()
    {
        _foil?.Dispose();
        _glare?.Dispose();
        _glitter?.Dispose();
        _foil = null;
        _glare = null;
        _glitter = null;
        _writtenCount = 0;
        _bakedWidth = -1f;
        _bakedHeight = -1f;
        _glitterScale = 1.0;
        _bakedLightX = double.NaN;
        _bakedShine = double.NaN;
    }

    public void Dispose() => DisposeBitmaps();
}
