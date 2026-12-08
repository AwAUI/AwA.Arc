using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Primitives;

/// <summary>
/// P16 PathMorph: parses stroked 24x24 SVG path data (M, L, H, V, C, Q, Z) into resampled point contours
/// and interpolates vertex-by-vertex between two icon shapes for smooth geometric morphing.
/// </summary>
public static class ArcPathMorph
{
    public const int DefaultSamplesPerContour = 32;

    /// <summary>A single resampled open or closed contour.</summary>
    public sealed class Contour
    {
        public Contour(Point[] points, bool closed)
        {
            Points = points;
            Closed = closed;
        }

        public Point[] Points { get; }
        public bool Closed { get; }
    }

    /// <summary>Extracts contours from SVG path <c>d</c> text and resamples each contour to <paramref name="samples"/> points.</summary>
    public static List<Contour> ParseAndResample(string pathData, int samples = DefaultSamplesPerContour)
    {
        var raw = ParseRawContours(pathData);
        var result = new List<Contour>(raw.Count);
        foreach (var (pts, closed) in raw)
        {
            if (pts.Count == 0) continue;
            result.Add(new Contour(Resample(pts, closed, samples), closed));
        }
        return result;
    }

    /// <summary>Aligns two contour lists to the same contour count by duplicating collapsed midpoints where needed.</summary>
    public static (List<Contour> From, List<Contour> To) Align(IReadOnlyList<Contour> a, IReadOnlyList<Contour> b, int samples = DefaultSamplesPerContour)
    {
        int count = Math.Max(a.Count, b.Count);
        var from = new List<Contour>(count);
        var to = new List<Contour>(count);

        for (int i = 0; i < count; i++)
        {
            var ca = i < a.Count ? a[i] : CollapseToCenter(b[i], samples);
            var cb = i < b.Count ? b[i] : CollapseToCenter(a[i], samples);
            from.Add(ca);
            to.Add(cb);
        }
        return (from, to);
    }

    /// <summary>Builds a <see cref="VectorPath"/> interpolated at <paramref name="t"/> (0..1, overshoot allowed for springs).</summary>
    public static VectorPath InterpolateToPath(IReadOnlyList<Contour> from, IReadOnlyList<Contour> to, double t, float scale = 1f, float offsetX = 0f, float offsetY = 0f)
    {
        var builder = new PathBuilder();
        float ft = (float)t;
        int count = Math.Min(from.Count, to.Count);
        for (int c = 0; c < count; c++)
        {
            var a = from[c].Points;
            var b = to[c].Points;
            int n = Math.Min(a.Length, b.Length);
            if (n == 0) continue;

            float x0 = offsetX + (a[0].X + (b[0].X - a[0].X) * ft) * scale;
            float y0 = offsetY + (a[0].Y + (b[0].Y - a[0].Y) * ft) * scale;
            builder.MoveTo(x0, y0);
            for (int i = 1; i < n; i++)
            {
                float x = offsetX + (a[i].X + (b[i].X - a[i].X) * ft) * scale;
                float y = offsetY + (a[i].Y + (b[i].Y - a[i].Y) * ft) * scale;
                builder.LineTo(x, y);
            }
            if (from[c].Closed && to[c].Closed)
            {
                builder.Close();
            }
        }
        return builder.ToPath();
    }

    /// <summary>Computes the total polyline length of a contour list (used for P15 StrokeDraw dash length).</summary>
    public static float TotalLength(IReadOnlyList<Contour> contours, float scale = 1f)
    {
        float total = 0f;
        foreach (var c in contours)
        {
            var pts = c.Points;
            for (int i = 1; i < pts.Length; i++)
            {
                total += Dist(pts[i - 1], pts[i]) * scale;
            }
            if (c.Closed && pts.Length > 1)
            {
                total += Dist(pts[^1], pts[0]) * scale;
            }
        }
        return total;
    }

    private static Contour CollapseToCenter(Contour template, int samples)
    {
        float cx = 12f, cy = 12f;
        if (template.Points.Length > 0)
        {
            float sx = 0, sy = 0;
            foreach (var p in template.Points) { sx += p.X; sy += p.Y; }
            cx = sx / template.Points.Length;
            cy = sy / template.Points.Length;
        }
        var pts = new Point[samples];
        Array.Fill(pts, new Point(cx, cy));
        return new Contour(pts, template.Closed);
    }

    private static Point[] Resample(List<Point> pts, bool closed, int samples)
    {
        if (pts.Count == 1)
        {
            var single = new Point[samples];
            Array.Fill(single, pts[0]);
            return single;
        }

        var working = closed ? new List<Point>(pts) { pts[0] } : pts;
        var cum = new float[working.Count];
        float total = 0f;
        for (int i = 1; i < working.Count; i++)
        {
            total += Dist(working[i - 1], working[i]);
            cum[i] = total;
        }

        var output = new Point[samples];
        if (total < 1e-5f)
        {
            Array.Fill(output, working[0]);
            return output;
        }

        int seg = 0;
        for (int i = 0; i < samples; i++)
        {
            float target = total * i / (samples - 1);
            while (seg < cum.Length - 2 && cum[seg + 1] < target) seg++;
            float segLen = cum[seg + 1] - cum[seg];
            float frac = segLen > 1e-5f ? (target - cum[seg]) / segLen : 0f;
            var p0 = working[seg];
            var p1 = working[seg + 1];
            output[i] = new Point(p0.X + (p1.X - p0.X) * frac, p0.Y + (p1.Y - p0.Y) * frac);
        }
        return output;
    }

    private static float Dist(Point a, Point b)
    {
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static List<(List<Point> Points, bool Closed)> ParseRawContours(string d)
    {
        var contours = new List<(List<Point>, bool)>();
        List<Point>? current = null;
        float cx = 0, cy = 0, sx = 0, sy = 0;
        int pos = 0;
        char cmd = '\0';

        while (pos < d.Length)
        {
            SkipWsAndCommas(d, ref pos);
            if (pos >= d.Length) break;

            if (char.IsLetter(d[pos]))
            {
                cmd = d[pos++];
            }

            switch (cmd)
            {
                case 'M':
                case 'm':
                {
                    float x = ReadFloat(d, ref pos);
                    float y = ReadFloat(d, ref pos);
                    if (cmd == 'm') { x += cx; y += cy; }
                    cx = sx = x; cy = sy = y;
                    current = [new Point(cx, cy)];
                    contours.Add((current, false));
                    cmd = cmd == 'M' ? 'L' : 'l';
                    break;
                }
                case 'L':
                case 'l':
                {
                    float x = ReadFloat(d, ref pos);
                    float y = ReadFloat(d, ref pos);
                    if (cmd == 'l') { x += cx; y += cy; }
                    cx = x; cy = y;
                    current?.Add(new Point(cx, cy));
                    break;
                }
                case 'H':
                case 'h':
                {
                    float x = ReadFloat(d, ref pos);
                    cx = cmd == 'h' ? cx + x : x;
                    current?.Add(new Point(cx, cy));
                    break;
                }
                case 'V':
                case 'v':
                {
                    float y = ReadFloat(d, ref pos);
                    cy = cmd == 'v' ? cy + y : y;
                    current?.Add(new Point(cx, cy));
                    break;
                }
                case 'C':
                case 'c':
                {
                    float x1 = ReadFloat(d, ref pos), y1 = ReadFloat(d, ref pos);
                    float x2 = ReadFloat(d, ref pos), y2 = ReadFloat(d, ref pos);
                    float x3 = ReadFloat(d, ref pos), y3 = ReadFloat(d, ref pos);
                    if (cmd == 'c') { x1 += cx; y1 += cy; x2 += cx; y2 += cy; x3 += cx; y3 += cy; }
                    SampleCubic(current, cx, cy, x1, y1, x2, y2, x3, y3);
                    cx = x3; cy = y3;
                    break;
                }
                case 'Q':
                case 'q':
                {
                    float x1 = ReadFloat(d, ref pos), y1 = ReadFloat(d, ref pos);
                    float x2 = ReadFloat(d, ref pos), y2 = ReadFloat(d, ref pos);
                    if (cmd == 'q') { x1 += cx; y1 += cy; x2 += cx; y2 += cy; }
                    SampleQuad(current, cx, cy, x1, y1, x2, y2);
                    cx = x2; cy = y2;
                    break;
                }
                case 'A':
                case 'a':
                {
                    // Approximate arc endpoint cleanly
                    _ = ReadFloat(d, ref pos); _ = ReadFloat(d, ref pos); _ = ReadFloat(d, ref pos);
                    _ = ReadFloat(d, ref pos); _ = ReadFloat(d, ref pos);
                    float x = ReadFloat(d, ref pos), y = ReadFloat(d, ref pos);
                    if (cmd == 'a') { x += cx; y += cy; }
                    cx = x; cy = y;
                    current?.Add(new Point(cx, cy));
                    break;
                }
                case 'Z':
                case 'z':
                {
                    if (contours.Count > 0)
                    {
                        var last = contours[^1];
                        contours[^1] = (last.Item1, true);
                    }
                    cx = sx; cy = sy;
                    break;
                }
                default:
                    pos++;
                    break;
            }
        }
        return contours;
    }

    private static void SampleCubic(List<Point>? pts, float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3)
    {
        if (pts is null) return;
        const int steps = 8;
        for (int i = 1; i <= steps; i++)
        {
            float t = (float)i / steps;
            float u = 1f - t;
            float x = u * u * u * x0 + 3 * u * u * t * x1 + 3 * u * t * t * x2 + t * t * t * x3;
            float y = u * u * u * y0 + 3 * u * u * t * y1 + 3 * u * t * t * y2 + t * t * t * y3;
            pts.Add(new Point(x, y));
        }
    }

    private static void SampleQuad(List<Point>? pts, float x0, float y0, float x1, float y1, float x2, float y2)
    {
        if (pts is null) return;
        const int steps = 6;
        for (int i = 1; i <= steps; i++)
        {
            float t = (float)i / steps;
            float u = 1f - t;
            float x = u * u * x0 + 2 * u * t * x1 + t * t * x2;
            float y = u * u * y0 + 2 * u * t * y1 + t * t * y2;
            pts.Add(new Point(x, y));
        }
    }

    private static void SkipWsAndCommas(string s, ref int pos)
    {
        while (pos < s.Length && (char.IsWhiteSpace(s[pos]) || s[pos] == ',')) pos++;
    }

    private static float ReadFloat(string s, ref int pos)
    {
        SkipWsAndCommas(s, ref pos);
        int start = pos;
        if (pos < s.Length && (s[pos] == '+' || s[pos] == '-')) pos++;
        bool dot = false;
        while (pos < s.Length)
        {
            char c = s[pos];
            if (char.IsDigit(c)) { pos++; }
            else if (c == '.' && !dot) { dot = true; pos++; }
            else break;
        }
        return pos > start && float.TryParse(s.AsSpan(start, pos - start), NumberStyles.Float, CultureInfo.InvariantCulture, out float v)
            ? v
            : 0f;
    }
}
