using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>Measured vertical geometry &amp; heading depth of a single row in the TOC list.</summary>
public readonly record struct TocProgressRowGeometry(double Top, double Height, int Level);

/// <summary>
/// Continuous stepped S-bend rail geometry and painter for <see cref="TocProgress"/>.
/// Ports <c>TKCode.Arc.Special/Navigation/TocProgress/TocProgressList.cs</c> 1:1:
/// builds a flattened polyline from the first heading down each level's lane with 16-segment
/// cubic Bezier S-bends (vertical tangents) centered on row boundaries, records exact arc-length
/// knots per heading, caches trimmed track/fill paths around a 7px marker with 2px clear gap,
/// and paints cleanly on a <see cref="DrawingSurface"/> with zero DOM rebuilds.
/// </summary>
public sealed class TocProgressRailEngine
{
    private static readonly Stroke s_trackStroke = new(TocProgressTokens.RailThickness, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_fillStroke = new(TocProgressTokens.FillThickness, StrokeCap.Round, StrokeJoin.Round);

    private readonly List<Point> _points = new(128);
    private readonly List<double> _lengths = new(128);
    private double[] _knots = [];
    private TocProgressRowGeometry[] _lastRows = [];
    private VectorPath? _trackPath;
    private VectorPath? _fillPath;
    private double _drawnAt = double.NaN;

    /// <summary>Horizontal centre of the lane for heading <paramref name="level"/> (1..3): 5, 17, or 29px.</summary>
    public static double LaneOf(int level)
        => TocProgressTokens.LaneStart + (Math.Clamp(level, 1, 3) - 1) * TocProgressTokens.LevelIndent;

    /// <summary>Left edge of a row's text for heading <paramref name="level"/> (1..3): 22, 34, or 46px.</summary>
    public static double TextLeftOf(int level)
        => TocProgressTokens.RailGutter + (Math.Clamp(level, 1, 3) - 1) * TocProgressTokens.LevelIndent;

    /// <summary>Total arc-length of the flattened stepped rail.</summary>
    public double LineLength => _lengths.Count > 0 ? _lengths[^1] : 0.0;

    /// <summary>Number of rows currently encoded in the rail.</summary>
    public int RowCount => Math.Max(0, _knots.Length - 1);

    /// <summary>Flattened polyline points (for verification tests).</summary>
    internal IReadOnlyList<Point> Points => _points;

    /// <summary>Arc-length knots per heading plus the bottom end knot.</summary>
    internal ReadOnlySpan<double> Knots => _knots;

    /// <summary>Rebuilds the flattened polyline if row geometry changed. Returns true when rebuilt.</summary>
    public bool UpdateGeometry(ReadOnlySpan<TocProgressRowGeometry> rows)
    {
        if (GeometryMatches(rows))
        {
            return false;
        }

        _lastRows = rows.ToArray();
        BuildPath(rows);
        return true;
    }

    private bool GeometryMatches(ReadOnlySpan<TocProgressRowGeometry> rows)
    {
        if (_lastRows.Length != rows.Length)
        {
            return false;
        }
        for (int i = 0; i < rows.Length; i++)
        {
            ref readonly var a = ref _lastRows[i];
            ref readonly var b = ref rows[i];
            if (a.Level != b.Level
                || Math.Abs(a.Top - b.Top) > 0.25
                || Math.Abs(a.Height - b.Height) > 0.25)
            {
                return false;
            }
        }
        return _points.Count > 0 || rows.Length == 0;
    }

    /// <summary>
    /// Flattens the line: from the first row's centre down each lane, an S-bend centred on the boundary
    /// between rows of different levels, and on to the last row's bottom edge (inside its bottom padding).
    /// </summary>
    public void BuildPath(ReadOnlySpan<TocProgressRowGeometry> rows)
    {
        _points.Clear();
        _lengths.Clear();
        _drawnAt = double.NaN;
        _trackPath = null;
        _fillPath = null;

        int n = rows.Length;
        if (_knots.Length != n + 1)
        {
            _knots = new double[n + 1];
        }
        if (n == 0)
        {
            _knots[0] = 0.0;
            return;
        }

        Add(new Point((float)LaneOf(rows[0].Level), (float)Centre(rows[0])));
        _knots[0] = 0.0;

        double half = TocProgressTokens.BendHeight * 0.5;
        for (int i = 0; i + 1 < n; i++)
        {
            var from = rows[i];
            var to = rows[i + 1];
            double x0 = LaneOf(from.Level);
            double x1 = LaneOf(to.Level);
            double c0 = Centre(from);
            double c1 = Centre(to);

            if (Math.Abs(x1 - x0) > 0.01)
            {
                double boundary = to.Top;
                double h = Math.Max(0.0, Math.Min(half, Math.Min(boundary - c0, c1 - boundary) - 0.5));
                Add(new Point((float)x0, (float)(boundary - h)));
                for (int k = 1; k <= TocProgressTokens.BendSteps; k++)
                {
                    double t = (double)k / TocProgressTokens.BendSteps;
                    double u = 1.0 - t;
                    // Cubic Bezier with vertical tangents: (x0, b-h) -> (x0, b) -> (x1, b) -> (x1, b+h).
                    double bx = u * u * u * x0
                        + 3.0 * u * u * t * x0
                        + 3.0 * u * t * t * x1
                        + t * t * t * x1;
                    double by = u * u * u * (boundary - h)
                        + 3.0 * u * u * t * boundary
                        + 3.0 * u * t * t * boundary
                        + t * t * t * (boundary + h);
                    Add(new Point((float)bx, (float)by));
                }
            }

            Add(new Point((float)x1, (float)c1));
            _knots[i + 1] = _lengths[^1];
        }

        var last = rows[^1];
        double end = Math.Max(Centre(last), last.Top + last.Height - TocProgressTokens.RowPaddingBottom);
        Add(new Point((float)LaneOf(last.Level), (float)end));
        _knots[n] = _lengths[^1];
    }

    private static double Centre(in TocProgressRowGeometry row) => row.Top + row.Height * 0.5;

    private void Add(Point point)
    {
        if (_points.Count == 0)
        {
            _points.Add(point);
            _lengths.Add(0.0);
            return;
        }
        Point prev = _points[^1];
        double dx = point.X - prev.X;
        double dy = point.Y - prev.Y;
        double d = Math.Sqrt(dx * dx + dy * dy);
        if (d < 0.001)
        {
            return;
        }
        _points.Add(point);
        _lengths.Add(_lengths[^1] + d);
    }

    /// <summary>Arc-length distance along the line for reading position <paramref name="reading"/> (0..RowCount).</summary>
    public double DistanceAt(double reading)
    {
        int n = _knots.Length - 1;
        if (n <= 0 || _lengths.Count == 0)
        {
            return 0.0;
        }
        double r = Math.Clamp(reading, 0.0, n);
        int i = (int)Math.Floor(r);
        if (i >= n)
        {
            return _knots[n];
        }
        return _knots[i] + (r - i) * (_knots[i + 1] - _knots[i]);
    }

    /// <summary>The point of row <paramref name="index"/> on the line: its lane at its vertical centre.</summary>
    public Point HeadingPoint(int index)
        => index >= 0 && index < _knots.Length - 1 ? PointAt(_knots[index]) : default;

    /// <summary>Where the marker sits in list coordinates for <paramref name="reading"/>.</summary>
    public Point MarkerPoint(double reading) => PointAt(DistanceAt(reading));

    private int SegmentAt(double distance)
    {
        int lo = 0, hi = _lengths.Count - 1;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (_lengths[mid] <= distance)
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return lo;
    }

    /// <summary>Interpolated 2D point at arc-length <paramref name="distance"/> along the rail.</summary>
    public Point PointAt(double distance)
    {
        if (_points.Count == 0)
        {
            return default;
        }
        if (distance <= 0.0)
        {
            return _points[0];
        }
        if (distance >= _lengths[^1])
        {
            return _points[^1];
        }
        int i = SegmentAt(distance);
        Point a = _points[i];
        int next = Math.Min(i + 1, _points.Count - 1);
        Point b = _points[next];
        double span = _lengths[next] - _lengths[i];
        double t = span <= 0.0 ? 0.0 : (distance - _lengths[i]) / span;
        return new Point((float)(a.X + (b.X - a.X) * t), (float)(a.Y + (b.Y - a.Y) * t));
    }

    /// <summary>Builds a sub-path between arc-length distances [<paramref name="from"/>, <paramref name="to"/>], or null when empty.</summary>
    private VectorPath? BuildRangePath(double from, double to)
    {
        double total = _lengths.Count > 0 ? _lengths[^1] : 0.0;
        from = Math.Max(0.0, from);
        to = Math.Min(total, to);
        if (to - from < 0.01)
        {
            return null;
        }
        var pb = new PathBuilder();
        Point start = PointAt(from);
        pb.MoveTo(start.X, start.Y);
        int i = SegmentAt(from) + 1;
        while (i < _points.Count && _lengths[i] < to)
        {
            Point pt = _points[i];
            pb.LineTo(pt.X, pt.Y);
            i++;
        }
        Point end = PointAt(to);
        pb.LineTo(end.X, end.Y);
        return pb.ToPath();
    }

    /// <summary>Paints the unread track, read accent fill, and 7px marker with 2px clear gap.</summary>
    public void Paint(DrawingContext dc, double reading, ArcDesignTokens tokens)
    {
        if (_points.Count < 2)
        {
            return;
        }

        double d = DistanceAt(reading);
        double r = TocProgressTokens.DotSize * 0.5;
        if (!(Math.Abs(d - _drawnAt) < 0.001))
        {
            // The marker cuts a clear gap of DotGap around itself; a round cap reaches half the stroke past the end.
            _drawnAt = d;
            _trackPath = BuildRangePath(d + r + TocProgressTokens.DotGap + TocProgressTokens.RailThickness * 0.5, double.PositiveInfinity);
            _fillPath = BuildRangePath(0.0, d - r - TocProgressTokens.DotGap - TocProgressTokens.FillThickness * 0.5);
        }

        if (_trackPath is not null)
        {
            dc.StrokePath(_trackPath, TocProgressTokens.TrackColor(tokens), s_trackStroke);
        }
        if (_fillPath is not null)
        {
            dc.StrokePath(_fillPath, tokens.Accent, s_fillStroke);
        }

        Point marker = PointAt(d);
        float rf = (float)r;
        dc.FillEllipse(new Rect(marker.X - rf, marker.Y - rf, rf * 2f, rf * 2f), tokens.Accent);
    }
}
