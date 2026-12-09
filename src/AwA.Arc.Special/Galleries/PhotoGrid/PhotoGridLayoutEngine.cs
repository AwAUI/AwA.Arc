using System;
using System.Numerics;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Pure, allocation-free arithmetic of <see cref="PhotoGrid"/>'s two layouts (Justified rows and
/// Masonry columns), spatial neighbour lookup, FLIP rect interpolation, and reduced-motion easing.
/// Ported 1:1 from <c>TKCode.Arc.PhotoGridLayoutEngine</c> and <c>TKCode.Arc.PhotoGrid</c>.
/// </summary>
internal static class PhotoGridLayoutEngine
{
    /// <summary>Proportions assumed for a photo whose own are not known yet (3:2).</summary>
    public const double DefaultRatio = 1.5;

    /// <summary>Minimum width threshold for a nearly-full row before a selected photo.</summary>
    public const double NearlyFullThreshold = 0.7;

    /// <summary>
    /// Lays out <paramref name="ratios"/> (width / height of each photo) into <paramref name="rects"/>
    /// and returns the total height. The photo at <paramref name="selected"/> (or -1 for none) gets a
    /// row of its own, as large as fits the width up to <paramref name="selectedMaxHeight"/>, centred.
    /// </summary>
    public static double Arrange(
        ReadOnlySpan<double> ratios,
        Span<Rect> rects,
        double width,
        double spacing,
        PhotoGridLayout layout,
        double rowHeight,
        double columnWidth,
        int selected,
        double selectedMaxHeight,
        Span<double> columns)
    {
        if (ratios.Length == 0 || !(width > 0.0) || !double.IsFinite(width))
        {
            for (int i = 0; i < rects.Length; i++)
            {
                rects[i] = default;
            }
            return 0.0;
        }

        spacing = double.IsFinite(spacing) ? Math.Max(0.0, spacing) : 0.0;
        return layout == PhotoGridLayout.Masonry
            ? Masonry(ratios, rects, width, spacing, columnWidth, selected, selectedMaxHeight, columns)
            : Justified(ratios, rects, width, spacing, rowHeight, selected, selectedMaxHeight);
    }

    /// <summary>The number of masonry columns for <paramref name="width"/>.</summary>
    public static int ColumnCount(double width, double spacing, double columnWidth)
    {
        if (!(width > 0.0) || !double.IsFinite(width))
        {
            return 1;
        }
        double safeSpacing = double.IsFinite(spacing) ? Math.Max(0.0, spacing) : 0.0;
        double safeCol = double.IsFinite(columnWidth) ? Math.Max(1.0, columnWidth) : 220.0;
        return Math.Max(1, (int)Math.Floor((width + safeSpacing) / (safeCol + safeSpacing)));
    }

    /// <summary>Sanitizes a photo aspect ratio into [0.1, 10], falling back to 3:2.</summary>
    public static double SanitizeRatio(double ratio) =>
        ratio > 0.0 && double.IsFinite(ratio) ? Math.Clamp(ratio, 0.1, 10.0) : DefaultRatio;

    private static double Ratio(ReadOnlySpan<double> ratios, int index) => SanitizeRatio(ratios[index]);

    private static double Justified(
        ReadOnlySpan<double> ratios,
        Span<Rect> rects,
        double width,
        double spacing,
        double rowHeight,
        int selected,
        double selectedMaxHeight)
    {
        rowHeight = rowHeight > 0.0 && double.IsFinite(rowHeight) ? rowHeight : 200.0;
        double y = 0.0;
        int start = 0;
        double sum = 0.0;

        for (int i = 0; i < ratios.Length; i++)
        {
            if (i == selected)
            {
                // The row so far closes early (stretched only if it is nearly full), and the selected photo gets its own.
                if (i > start)
                {
                    y = PlaceRow(
                        ratios,
                        rects,
                        start,
                        i,
                        sum,
                        width,
                        spacing,
                        rowHeight,
                        y,
                        stretch: NearlyFull(sum, i - start, width, spacing, rowHeight));
                }
                y = PlaceAlone(rects, i, Ratio(ratios, i), width, selectedMaxHeight, y) + spacing;
                start = i + 1;
                sum = 0.0;
                continue;
            }

            sum += Ratio(ratios, i);
            int count = i - start + 1;
            if (sum * rowHeight + spacing * (count - 1) >= width)
            {
                y = PlaceRow(ratios, rects, start, i + 1, sum, width, spacing, rowHeight, y, stretch: true);
                start = i + 1;
                sum = 0.0;
            }
        }

        if (start < ratios.Length)
        {
            y = PlaceRow(ratios, rects, start, ratios.Length, sum, width, spacing, rowHeight, y, stretch: false);
        }

        return Math.Max(0.0, y - spacing);
    }

    private static bool NearlyFull(double sum, int count, double width, double spacing, double rowHeight) =>
        sum * rowHeight + spacing * (count - 1) >= width * NearlyFullThreshold;

    /// <summary>Places photos [start, end) in one row and returns the top of the next row.</summary>
    private static double PlaceRow(
        ReadOnlySpan<double> ratios,
        Span<Rect> rects,
        int start,
        int end,
        double sum,
        double width,
        double spacing,
        double rowHeight,
        double y,
        bool stretch)
    {
        int count = end - start;
        double height = rowHeight;
        if (stretch || sum * rowHeight + spacing * (count - 1) > width)
        {
            height = Math.Max(1.0, (width - spacing * (count - 1)) / sum);
        }

        double x = 0.0;
        for (int i = start; i < end; i++)
        {
            double w = Ratio(ratios, i) * height;
            if (stretch && i == end - 1)
            {
                // The last photo takes up the rounding, so the row ends exactly at the edge.
                w = Math.Max(1.0, width - x);
            }
            rects[i] = new Rect((float)x, (float)y, (float)w, (float)height);
            x += w + spacing;
        }

        return y + height + spacing;
    }

    /// <summary>Places one photo on a row of its own, centred; returns the bottom of the photo.</summary>
    private static double PlaceAlone(
        Span<Rect> rects,
        int index,
        double ratio,
        double width,
        double maxHeight,
        double y)
    {
        maxHeight = maxHeight > 0.0 && double.IsFinite(maxHeight) ? maxHeight : double.PositiveInfinity;
        double height = Math.Min(width / ratio, maxHeight);
        double w = height * ratio;
        rects[index] = new Rect((float)((width - w) * 0.5), (float)y, (float)w, (float)height);
        return y + height;
    }

    private static double Masonry(
        ReadOnlySpan<double> ratios,
        Span<Rect> rects,
        double width,
        double spacing,
        double columnWidth,
        int selected,
        double selectedMaxHeight,
        Span<double> columns)
    {
        int count = Math.Min(ColumnCount(width, spacing, columnWidth), columns.Length);
        if (count < 1)
        {
            return 0.0;
        }
        double column = Math.Max(1.0, (width - spacing * (count - 1)) / count);
        var heights = columns[..count];
        heights.Clear();

        for (int i = 0; i < ratios.Length; i++)
        {
            if (i == selected)
            {
                // The selected photo spans every column below the tallest one.
                double top = 0.0;
                for (int c = 0; c < count; c++)
                {
                    if (heights[c] > top) top = heights[c];
                }
                double bottom = PlaceAlone(rects, i, Ratio(ratios, i), width, selectedMaxHeight, top) + spacing;
                heights.Fill(bottom);
                continue;
            }

            int shortest = 0;
            for (int c = 1; c < count; c++)
            {
                if (heights[c] < heights[shortest] - 0.5)
                {
                    shortest = c;
                }
            }

            double height = column / Ratio(ratios, i);
            rects[i] = new Rect((float)(shortest * (column + spacing)), (float)heights[shortest], (float)column, (float)height);
            heights[shortest] += height + spacing;
        }

        double total = 0.0;
        for (int c = 0; c < count; c++)
        {
            if (heights[c] > total) total = heights[c];
        }
        return Math.Max(0.0, total - spacing);
    }

    /// <summary>
    /// The photo above or below <paramref name="index"/>: in the nearest row in that direction,
    /// the one most horizontally aligned with it (exact port of <c>PhotoGrid.Neighbour</c>).
    /// </summary>
    public static int Neighbour(ReadOnlySpan<Rect> targets, int index, bool up)
    {
        if (index < 0 || index >= targets.Length)
        {
            return -1;
        }

        Rect from = targets[index];
        double fromCenterX = from.X + from.Width * 0.5;
        int best = -1;
        double bestRow = double.PositiveInfinity;
        double bestX = double.PositiveInfinity;

        for (int i = 0; i < targets.Length; i++)
        {
            if (i == index)
            {
                continue;
            }

            Rect r = targets[i];
            double gap = up ? from.Top - r.Bottom : r.Top - from.Bottom;
            if (gap < -0.5)
            {
                continue;
            }

            double rCenterX = r.X + r.Width * 0.5;
            double dx = Math.Abs(rCenterX - fromCenterX);
            // The nearest row first (rows are found by the gap), then the photo most in line.
            if (gap < bestRow - 1.0 || (Math.Abs(gap - bestRow) <= 1.0 && dx < bestX))
            {
                best = i;
                bestRow = gap;
                bestX = dx;
            }
        }

        return best;
    }

    /// <summary>The 2D transform that draws a box laid out at <paramref name="target"/> over <paramref name="shown"/>.</summary>
    public static Matrix3x2 Place(Rect target, Rect shown)
    {
        if (target.Width <= 0f || target.Height <= 0f)
        {
            return Matrix3x2.Identity;
        }
        float sx = shown.Width / target.Width;
        float sy = shown.Height / target.Height;
        return Matrix3x2.CreateScale(sx, sy) * Matrix3x2.CreateTranslation(shown.X - target.X, shown.Y - target.Y);
    }

    /// <summary>Scales <paramref name="rect"/> symmetrically around its center.</summary>
    public static Rect Scale(Rect rect, double scale)
    {
        float w = (float)(rect.Width * scale);
        float h = (float)(rect.Height * scale);
        float cx = rect.X + rect.Width * 0.5f;
        float cy = rect.Y + rect.Height * 0.5f;
        return new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h);
    }

    /// <summary>Linearly interpolates two rectangles by <paramref name="t"/>.</summary>
    public static Rect Lerp(Rect a, Rect b, double t) =>
        new(
            (float)(a.X + (b.X - a.X) * t),
            (float)(a.Y + (b.Y - a.Y) * t),
            (float)Math.Max(0.0, a.Width + (b.Width - a.Width) * t),
            (float)Math.Max(0.0, a.Height + (b.Height - a.Height) * t));

    /// <summary>True when two rectangles match within half a pixel on all four components.</summary>
    public static bool Same(Rect a, Rect b) =>
        MathF.Abs(a.X - b.X) < 0.5f
        && MathF.Abs(a.Y - b.Y) < 0.5f
        && MathF.Abs(a.Width - b.Width) < 0.5f
        && MathF.Abs(a.Height - b.Height) < 0.5f;

    /// <summary>
    /// Evaluates official <c>ArcEasings.Standard</c> cubic-bezier(0.22, 1, 0.36, 1) used for
    /// reduced-motion reflow cross-fades over 240 ms.
    /// </summary>
    public static double EvaluateStandardEase(double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Solve Bx(t) = x for t in [0, 1] using Newton-Raphson with bisection fallback.
        const double x1 = 0.22;
        const double y1 = 1.0;
        const double x2 = 0.36;
        const double y2 = 1.0;

        double lo = 0.0;
        double hi = 1.0;
        double t = x;
        for (int iter = 0; iter < 8; iter++)
        {
            double bx = SampleBezier(x1, x2, t) - x;
            if (Math.Abs(bx) < 1e-6) break;
            double d = SampleBezierDerivative(x1, x2, t);
            if (Math.Abs(d) > 1e-6)
            {
                double next = t - bx / d;
                if (next >= lo && next <= hi)
                {
                    t = next;
                    continue;
                }
            }
            if (bx < 0.0) lo = t;
            else hi = t;
            t = 0.5 * (lo + hi);
        }

        return Math.Clamp(SampleBezier(y1, y2, t), 0.0, 1.0);
    }

    private static double SampleBezier(double p1, double p2, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * t * p1 + 3.0 * u * t * t * p2 + t * t * t;
    }

    private static double SampleBezierDerivative(double p1, double p2, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * p1 + 6.0 * u * t * (p2 - p1) + 3.0 * t * t * (1.0 - p2);
    }
}
