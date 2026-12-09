using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Brush, color, and brushed-aluminium grain helpers for <see cref="ArmingSwitch"/>:
/// CSS-style linear gradients at any angle, elliptical radial gradients, conic sweeps, OKLCH shading,
/// and the deterministic 300x300 horizontal-streak noise bitmap.
/// </summary>
internal static class ArmingSwitchPaint
{
    private static Bitmap? s_noiseTile;
    private static readonly object s_noiseGate = new();

    /// <summary>CSS <c>linear-gradient(angle, ...)</c> (0° up, 90° right) mapped onto <paramref name="rect"/>.</summary>
    public static LinearGradientBrush Linear(double angleDeg, Rect rect, params (double Offset, Color Color)[] stops)
    {
        double a = angleDeg * Math.PI / 180.0;
        double dx = Math.Sin(a);
        double dy = -Math.Cos(a);
        double w = rect.Width;
        double h = rect.Height;
        double halfLen = (Math.Abs(w * dx) + Math.Abs(h * dy)) * 0.5;
        double cx = rect.X + (w * 0.5);
        double cy = rect.Y + (h * 0.5);
        var start = new Point((float)(cx - (dx * halfLen)), (float)(cy - (dy * halfLen)));
        var end = new Point((float)(cx + (dx * halfLen)), (float)(cy + (dy * halfLen)));
        return new LinearGradientBrush(start, end, ToStops(stops));
    }

    /// <summary>Elliptical radial gradient inside <paramref name="rect"/> with normalized centre and radii.</summary>
    public static RadialGradientBrush Radial(Rect rect, double cxFrac, double cyFrac, double rxFrac, double ryFrac,
        params (double Offset, Color Color)[] stops)
    {
        float cx = (float)(rect.X + (cxFrac * rect.Width));
        float cy = (float)(rect.Y + (cyFrac * rect.Height));
        float rx = (float)Math.Max(1e-4, rxFrac * rect.Width);
        float ry = (float)Math.Max(1e-4, ryFrac * rect.Height);
        var gradStops = ToStops(stops);
        if (MathF.Abs(rx - ry) < 0.01f)
        {
            return new RadialGradientBrush(new Point(cx, cy), rx, gradStops);
        }
        var xform = Matrix3x2.CreateScale(rx, ry) * Matrix3x2.CreateTranslation(cx, cy);
        return new RadialGradientBrush(Point.Zero, 1f, gradStops, SpreadMode.Pad, xform);
    }

    /// <summary>Circular radial gradient centred at <paramref name="center"/> with pixel <paramref name="radius"/>.</summary>
    public static RadialGradientBrush RadialCircle(Point center, float radius, params (double Offset, Color Color)[] stops)
        => new(center, MathF.Max(1e-4f, radius), ToStops(stops));

    /// <summary>Conic sweep from <paramref name="angleDeg"/> (0° up, clockwise) around <paramref name="center"/>.</summary>
    public static ConicGradientBrush Conic(Point center, double angleDeg, params (double Offset, Color Color)[] stops)
    {
        // AwAUI ConicGradientBrush uses 0 rad = +x (clockwise); CSS/Avalonia 0° = up (-90° from +x).
        float startRad = (float)((angleDeg - 90.0) * Math.PI / 180.0);
        return new ConicGradientBrush(center, startRad, ToStops(stops));
    }

    public static GradientStop[] ToStops((double Offset, Color Color)[] stops)
    {
        var list = new GradientStop[stops.Length];
        for (int i = 0; i < stops.Length; i++)
        {
            list[i] = new GradientStop((float)stops[i].Offset, stops[i].Color);
        }
        return list;
    }

    /// <summary>The color with its alpha scaled by <paramref name="alpha"/>.</summary>
    public static Color A(Color color, double alpha)
        => new(color.R, color.G, color.B, (float)Math.Clamp(color.A * alpha, 0.0, 1.0));

    /// <summary>The color with its OKLCH lightness multiplied by <paramref name="factor"/>.</summary>
    public static Color Shade(Color color, double factor)
    {
        var (l, c, h) = Oklch.FromColor(color);
        return Oklch.ToColor(Math.Clamp(l * factor, 0.0, 1.0), c, h, color.A);
    }

    /// <summary>Mixes towards white in OKLab.</summary>
    public static Color Lighten(Color color, double t) => Oklch.MixOklab(color, Color.White, t);

    /// <summary>Mixes towards black in OKLab.</summary>
    public static Color Darken(Color color, double t) => Oklch.MixOklab(color, Color.Black, t);

    /// <summary>
    /// Cached 300x300 brushed aluminium horizontal-streak grain bitmap (deterministic seed 7,
    /// matching TKCode.Arc's <c>MakeNoise()</c> fractal value noise along x).
    /// </summary>
    public static Bitmap GetBrushedNoiseTile()
    {
        if (s_noiseTile is not null)
        {
            return s_noiseTile;
        }
        lock (s_noiseGate)
        {
            if (s_noiseTile is not null)
            {
                return s_noiseTile;
            }
            const int side = 300;
            var bmp = new Bitmap(new PixelSize(side, side), PixelFormat.Bgra8888);
            var random = new Random(7);
            var rows = new double[side];
            for (int y = 0; y < side; y++)
            {
                rows[y] = random.NextDouble();
            }
            var knots = new double[side * 5];
            for (int i = 0; i < knots.Length; i++)
            {
                knots[i] = random.NextDouble();
            }
            for (int y = 0; y < side; y++)
            {
                int y2 = (y + 1) % side;
                var row = bmp.GetRow(y);
                for (int x = 0; x < side; x++)
                {
                    double fx = (x / (double)side) * 4.0;
                    int k = (int)fx;
                    double t = fx - k;
                    t = t * t * (3.0 - (2.0 * t));
                    double a = knots[(y * 5) + k];
                    double b = knots[(y * 5) + ((k + 1) % 4)];
                    double slow = a + ((b - a) * t);
                    double v = (0.55 * ((rows[y] * 0.7) + (rows[y2] * 0.3))) + (0.45 * slow);
                    double d = (v - 0.5) * 2.0;
                    byte alpha = (byte)Math.Clamp((int)(Math.Abs(d) * 85.0), 0, 255);
                    byte c = d > 0.0 ? alpha : (byte)0;
                    int p = x * 4;
                    // BGRA8888 premultiplied
                    row[p] = c;
                    row[p + 1] = c;
                    row[p + 2] = c;
                    row[p + 3] = alpha;
                }
            }
            bmp.Invalidate();
            s_noiseTile = bmp;
            return bmp;
        }
    }
}
