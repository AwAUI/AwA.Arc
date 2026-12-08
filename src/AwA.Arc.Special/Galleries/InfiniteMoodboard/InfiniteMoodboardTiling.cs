using System;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>Integer cell coordinates on the infinite moodboard plane.</summary>
internal readonly record struct MoodboardCellKey(int X, int Y);

/// <summary>Resolved deterministic placement of one infinite cell in world coordinates.</summary>
internal readonly record struct MoodboardCellGeometry(
    MoodboardCellKey Cell,
    int VisibleIndex,
    Rect WorldRect,
    double Depth,
    double AspectRatio);

/// <summary>
/// Pure deterministic toroidal grid tiling math for <see cref="InfiniteMoodboard"/> (1:1 port of
/// <c>TKCode.Arc.InfiniteMoodboardTiling</c>): guaranteed zero overlap across the entire infinite plane,
/// non-repeating neighbor spacing, organic column stagger + jitter scatter, and exact aspect-ratio fitting.
/// </summary>
internal static class InfiniteMoodboardTiling
{
    private static readonly double[] s_editorialRatios = [0.78, 1.32, 1.0, 0.72, 1.44, 0.85, 1.22, 0.68];

    /// <summary>Deterministic editorial aspect ratio when an item specifies neither explicit nor loaded dimensions.</summary>
    public static double DefaultAspectRatio(int seed) => s_editorialRatios[Mod(seed, s_editorialRatios.Length)];

    /// <summary>Non-negative modulo in <c>[0, modulus)</c>, safe for arbitrarily large positive or negative coordinates.</summary>
    public static int Mod(long value, int modulus)
    {
        if (modulus <= 0)
        {
            return 0;
        }
        long r = value % modulus;
        return (int)(r < 0 ? r + modulus : r);
    }

    /// <summary>
    /// Selects a row stride <c>s</c> for <c>index(cx, cy) = Mod(cx + s * cy, count)</c> that maximizes minimum Euclidean
    /// separation between identical copies so adjacent and diagonal neighbors never repeat when <paramref name="count"/> &gt;= 4.
    /// </summary>
    public static int ChooseRowStride(int count)
    {
        if (count <= 1)
        {
            return 0;
        }
        if (count == 2)
        {
            return 1;
        }
        if (count == 3)
        {
            return 1;
        }
        if (count == 4)
        {
            return 2;
        }
        if (count > 200)
        {
            return Math.Clamp((int)Math.Round(count * 0.38196601125), 2, count - 2);
        }

        int bestStride = 2;
        int bestMinDistSq = -1;
        int maxRowSpan = Math.Min(count, 10);
        for (int s = 2; s <= count - 2; s++)
        {
            int minDistSq = count * count;
            for (int dy = 1; dy <= maxRowSpan; dy++)
            {
                int raw = Mod(-(long)s * dy, count);
                int dx = raw <= count / 2 ? raw : raw - count;
                int distSq = dx * dx + dy * dy;
                if (distSq < minDistSq)
                {
                    minDistSq = distSq;
                }
            }
            if (minDistSq > bestMinDistSq)
            {
                bestMinDistSq = minDistSq;
                bestStride = s;
            }
        }
        return bestStride;
    }

    /// <summary>Period of the toroidal tiling in cells along X and Y.</summary>
    public static (int PeriodX, int PeriodY) PeriodCells(int count)
    {
        if (count <= 0)
        {
            return (1, 1);
        }
        if (count >= 6)
        {
            return (count, count);
        }
        int mult = (6 + count - 1) / count;
        int period = count * mult;
        return (period, period);
    }

    /// <summary>Maps any integer grid cell <c>(cx, cy)</c> to a visible item index in <c>[0, count)</c>.</summary>
    public static int ItemIndexForCell(int cx, int cy, int count, int stride)
    {
        if (count <= 0)
        {
            return 0;
        }
        return Mod((long)cx + (long)stride * cy, count);
    }

    /// <summary>Deterministic periodic vertical column stagger in pixels.</summary>
    public static double ColumnStagger(int cx, int periodX, double pitchY)
    {
        int col = Mod(cx, Math.Max(1, periodX));
        uint h = HashCell(col, 97);
        double jitter = (h & 0xFF) / 255.0;
        double fraction;
        if ((periodX & 1) == 1 && col == periodX - 1)
        {
            fraction = 0.16 + jitter * 0.06;
        }
        else if ((col & 1) == 1)
        {
            fraction = 0.24 + jitter * 0.14;
        }
        else
        {
            fraction = jitter * 0.11;
        }
        return fraction * pitchY;
    }

    /// <summary>Computes the exact non-overlapping world rectangle and parallax depth of cell <c>(cx, cy)</c>.</summary>
    public static MoodboardCellGeometry ComputeCell(
        int cx,
        int cy,
        int visibleCount,
        int stride,
        double cellWidth,
        double cellHeight,
        double gap,
        double aspectRatio)
    {
        double pitchX = cellWidth + gap;
        double pitchY = cellHeight + gap;
        var (periodX, periodY) = PeriodCells(visibleCount);
        int tileX = Mod(cx, periodX);
        int tileY = Mod(cy, periodY);
        int visibleIndex = ItemIndexForCell(cx, cy, visibleCount, stride);
        uint hash = HashCell(tileX, tileY);

        double scaleFactor = 0.85 + (hash & 0xFF) / 255.0 * 0.13;
        double clampedRatio = Math.Clamp(aspectRatio > 0 && double.IsFinite(aspectRatio) ? aspectRatio : 1.0, 0.45, 2.25);

        double maxW = cellWidth * scaleFactor;
        double maxH = cellHeight * scaleFactor;
        double photoW;
        double photoH;
        if (maxW / maxH > clampedRatio)
        {
            photoH = maxH;
            photoW = maxH * clampedRatio;
        }
        else
        {
            photoW = maxW;
            photoH = maxW / clampedRatio;
        }

        double jx = 0.18 + ((hash >> 8) & 0xFF) / 255.0 * 0.64;
        double jy = 0.18 + ((hash >> 16) & 0xFF) / 255.0 * 0.64;
        double cellLeft = cx * pitchX;
        double cellTop = cy * pitchY + ColumnStagger(cx, periodX, pitchY);
        var worldRect = new Rect(
            (float)(cellLeft + jx * (cellWidth - photoW)),
            (float)(cellTop + jy * (cellHeight - photoH)),
            (float)photoW,
            (float)photoH);
        double depth = 0.72 + ((hash >> 24) & 0xFF) / 255.0 * 0.56;
        return new MoodboardCellGeometry(new MoodboardCellKey(cx, cy), visibleIndex, worldRect, depth, clampedRatio);
    }

    /// <summary>Finds the infinite-grid cell showing <paramref name="visibleIndex"/> closest to the current viewport center.</summary>
    public static MoodboardCellKey FindNearestCell(
        int visibleIndex,
        int count,
        int stride,
        Point panOffset,
        double zoom,
        Size viewport,
        double cellWidth,
        double cellHeight,
        double gap)
    {
        if (count <= 0)
        {
            return new MoodboardCellKey(0, 0);
        }
        double safeZoom = Math.Max(0.1, zoom);
        double pitchX = Math.Max(1.0, cellWidth + gap);
        double pitchY = Math.Max(1.0, cellHeight + gap);
        double worldCenterX = (viewport.Width * 0.5 - panOffset.X) / safeZoom;
        double worldCenterY = (viewport.Height * 0.5 - panOffset.Y) / safeZoom;
        int centerCx = (int)Math.Round(worldCenterX / pitchX);
        int centerCy = (int)Math.Round(worldCenterY / pitchY);
        var (periodX, _) = PeriodCells(count);

        var best = new MoodboardCellKey(centerCx, centerCy);
        double bestDistSq = double.PositiveInfinity;
        int searchRows = Math.Min(count, 12);
        for (int dy = -searchRows; dy <= searchRows; dy++)
        {
            int cy = centerCy + dy;
            int needX = Mod(visibleIndex - (long)stride * cy, count);
            int diff = Mod(needX - Mod(centerCx, count), count);
            int cxRight = centerCx + diff;
            int cxLeft = cxRight - count;

            Evaluate(cxRight, cy);
            Evaluate(cxLeft, cy);
        }
        return best;

        void Evaluate(int cx, int cy)
        {
            double midX = cx * pitchX + cellWidth * 0.5;
            double midY = cy * pitchY + ColumnStagger(cx, periodX, pitchY) + cellHeight * 0.5;
            double dx = midX - worldCenterX;
            double dy = midY - worldCenterY;
            double distSq = dx * dx + dy * dy;
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = new MoodboardCellKey(cx, cy);
            }
        }
    }

    /// <summary>Centers the largest rectangle of proportions <paramref name="aspectRatio"/> inside <paramref name="bounds"/>.</summary>
    public static Rect FitInside(Rect bounds, double aspectRatio)
    {
        if (bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return bounds;
        }
        double ratio = Math.Clamp(aspectRatio > 0 && double.IsFinite(aspectRatio) ? aspectRatio : 1.0, 0.45, 2.25);
        double w;
        double h;
        if (bounds.Width / bounds.Height > ratio)
        {
            h = bounds.Height;
            w = h * ratio;
        }
        else
        {
            w = bounds.Width;
            h = w / ratio;
        }
        return new Rect(
            (float)(bounds.X + (bounds.Width - w) * 0.5),
            (float)(bounds.Y + (bounds.Height - h) * 0.5),
            (float)w,
            (float)h);
    }

    /// <summary>Deterministic avalanche hash of two periodic cell coordinates.</summary>
    private static uint HashCell(int x, int y)
    {
        unchecked
        {
            uint h = (uint)x * 374761393u + (uint)y * 668265263u + 0x9E3779B9u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }
    }
}
