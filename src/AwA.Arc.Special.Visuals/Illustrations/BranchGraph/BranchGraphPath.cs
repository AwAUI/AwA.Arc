using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Flattened arc-length-parameterized polyline path for <see cref="BranchGraph"/> edges,
/// enabling cached full-stroke <see cref="VectorPath"/> and exact fractional draw-in / retraction slicing.
/// </summary>
internal sealed class BranchGraphPath
{
    private readonly List<Point> _points = new(24);
    private readonly List<double> _lengths = new(24);
    private VectorPath? _fullPath;

    public double Length => _lengths.Count == 0 ? 0.0 : _lengths[^1];

    public Point End => _points.Count == 0 ? default : _points[^1];

    public BranchGraphPath Clear()
    {
        _points.Clear();
        _lengths.Clear();
        _fullPath = null;
        return this;
    }

    public BranchGraphPath MoveTo(Point point)
    {
        Add(point);
        return this;
    }

    public BranchGraphPath LineTo(Point point)
    {
        Add(point);
        return this;
    }

    public BranchGraphPath CubicTo(Point control1, Point control2, Point end, int samples = 16)
    {
        var start = End;
        for (int i = 1; i <= samples; i++)
        {
            double t = i / (double)samples;
            double u = 1.0 - t;
            double x = u * u * u * start.X + 3.0 * u * u * t * control1.X + 3.0 * u * t * t * control2.X + t * t * t * end.X;
            double y = u * u * u * start.Y + 3.0 * u * u * t * control1.Y + 3.0 * u * t * t * control2.Y + t * t * t * end.Y;
            Add(new Point((float)x, (float)y));
        }
        return this;
    }

    public VectorPath FullPath
    {
        get
        {
            if (_fullPath is { } cached)
            {
                return cached;
            }
            var pb = new PathBuilder();
            if (_points.Count > 0)
            {
                pb.MoveTo(_points[0].X, _points[0].Y);
                for (int i = 1; i < _points.Count; i++)
                {
                    pb.LineTo(_points[i].X, _points[i].Y);
                }
            }
            _fullPath = pb.ToPath();
            return _fullPath;
        }
    }

    /// <summary>Builds a partial path from <c>0</c> to <paramref name="toDistance"/> pixels along the polyline.</summary>
    public VectorPath? SliceFromStart(double toDistance)
    {
        if (_points.Count < 2) return null;
        double clamped = Math.Clamp(toDistance, 0.0, Length);
        if (clamped <= 0.05) return null;
        if (clamped >= Length - 0.05) return FullPath;

        var pb = new PathBuilder();
        pb.MoveTo(_points[0].X, _points[0].Y);
        for (int i = 1; i < _points.Count; i++)
        {
            double segEnd = _lengths[i];
            if (segEnd < clamped)
            {
                pb.LineTo(_points[i].X, _points[i].Y);
            }
            else
            {
                double segStart = _lengths[i - 1];
                double span = segEnd - segStart;
                double f = span > 1e-6 ? (clamped - segStart) / span : 0.0;
                var a = _points[i - 1];
                var b = _points[i];
                pb.LineTo((float)(a.X + (b.X - a.X) * f), (float)(a.Y + (b.Y - a.Y) * f));
                break;
            }
        }
        return pb.ToPath();
    }

    private void Add(Point point)
    {
        if (_points.Count == 0)
        {
            _points.Add(point);
            _lengths.Add(0.0);
        }
        else
        {
            var last = _points[^1];
            double dx = point.X - last.X;
            double dy = point.Y - last.Y;
            _points.Add(point);
            _lengths.Add(_lengths[^1] + Math.Sqrt(dx * dx + dy * dy));
        }
        _fullPath = null;
    }
}
