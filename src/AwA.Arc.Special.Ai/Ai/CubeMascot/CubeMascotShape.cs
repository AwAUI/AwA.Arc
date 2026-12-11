using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A closed polygon of a fixed number of slots for <see cref="CubeMascot"/>'s silhouette: with a corner rounding each
/// slot is a line into the corner and a quadratic curve around it; without it the curves collapse onto the corners.
/// Unused slots repeat the last point, so a 4-sided hull fits in an 8-slot path. Uses a pre-allocated triple-buffered
/// <see cref="PathBuilder"/> ring with <see cref="PathBuilder.ToPathShared"/> so steady-state frames avoid array allocations
/// and still frames reuse the exact cached <see cref="VectorPath"/>.
/// </summary>
internal sealed class CubeMascotShape
{
    /// <summary>A four-point sparkle in a unit box, shared by every cube (never mutated).</summary>
    public static readonly VectorPath SparklePath = BuildSparkle();

    /// <summary>A unit circle centered at the origin with radius 1 (used via transform for shadow and sparkle dot).</summary>
    public static readonly VectorPath UnitCirclePath = new PathBuilder().AddEllipse(new Rect(-1f, -1f, 2f, 2f)).ToPath();

    // Three points per slot: where the line ends, the curve's control point and where the curve ends.
    private readonly Point[] _points;
    private readonly PathBuilder[] _builders;
    private readonly int _slots;
    private int _builderIndex;
    private Point _start;
    private VectorPath? _geometry;
    private bool _set;

    public CubeMascotShape(int slots)
    {
        _slots = slots;
        _points = new Point[slots * 3];
        _builders =
        [
            new PathBuilder { FillRule = FillRule.EvenOdd },
            new PathBuilder { FillRule = FillRule.EvenOdd },
            new PathBuilder { FillRule = FillRule.EvenOdd },
        ];
    }

    /// <summary>The vector path for the current hull points (cached until a point moves).</summary>
    public VectorPath Path
    {
        get
        {
            if (_geometry is { } geometry)
            {
                return geometry;
            }
            var pb = _builders[_builderIndex];
            _builderIndex = (_builderIndex + 1) % _builders.Length;
            pb.Clear();
            pb.FillRule = FillRule.EvenOdd;
            pb.MoveTo(_start);
            for (var i = 0; i < _points.Length; i += 3)
            {
                pb.LineTo(_points[i]);
                pb.QuadTo(_points[i + 1], _points[i + 2]);
            }
            pb.Close();
            geometry = pb.ToPathShared();
            _geometry = geometry;
            return geometry;
        }
    }

    /// <summary>Moves the path onto <paramref name="count"/> points of <paramref name="points"/>, each corner rounded by up to <paramref name="rounding"/> px.</summary>
    public void Set(ReadOnlySpan<Point> points, int count, double rounding)
    {
        var slots = _slots;
        count = Math.Min(count, slots);
        if (count < 3)
        {
            return;
        }
        var moved = !_set;
        Point first = default;
        Point last = default;
        for (var i = 0; i < slots; i++)
        {
            if (i >= count)
            {
                // Unused slots stay where the path already is: zero-length segments.
                moved |= Move(i * 3, last) | Move(i * 3 + 1, last) | Move(i * 3 + 2, last);
                continue;
            }
            var corner = points[i];
            Point into;
            Point outOf;
            if (rounding <= 0)
            {
                into = corner;
                outOf = corner;
            }
            else
            {
                into = Toward(corner, points[(i + count - 1) % count], rounding);
                outOf = Toward(corner, points[(i + 1) % count], rounding);
            }
            if (i == 0)
            {
                first = into;
            }
            moved |= Move(i * 3, into) | Move(i * 3 + 1, corner) | Move(i * 3 + 2, outOf);
            last = outOf;
        }
        if (_start != first)
        {
            _start = first;
            moved = true;
        }
        _set = true;
        if (moved)
        {
            _geometry = null;
        }
    }

    // The point on the edge from corner toward other, at most rounding px away and never past the edge's middle.
    private static Point Toward(Point corner, Point other, double rounding)
    {
        var dx = (double)other.X - corner.X;
        var dy = (double)other.Y - corner.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 1e-6)
        {
            return corner;
        }
        var d = Math.Min(rounding, length * 0.5) / length;
        return new Point((float)(corner.X + dx * d), (float)(corner.Y + dy * d));
    }

    private bool Move(int index, Point point)
    {
        if (_points[index] == point)
        {
            return false;
        }
        _points[index] = point;
        return true;
    }

    private static VectorPath BuildSparkle()
    {
        const float pinch = 0.16f;
        var pb = new PathBuilder();
        pb.MoveTo(0f, -1f);
        pb.QuadTo(new Point(pinch, -pinch), new Point(1f, 0f));
        pb.QuadTo(new Point(pinch, pinch), new Point(0f, 1f));
        pb.QuadTo(new Point(-pinch, pinch), new Point(-1f, 0f));
        pb.QuadTo(new Point(-pinch, -pinch), new Point(0f, -1f));
        pb.Close();
        return pb.ToPath();
    }
}

/// <summary>
/// One stroked quadratic curve (the mouth) whose points move with a pose. The path is kept until a point changes,
/// so a curve that holds still costs nothing and moving curves reuse a pre-allocated <see cref="PathBuilder"/> ring.
/// </summary>
internal sealed class CubeMascotCurve
{
    private readonly PathBuilder[] _builders =
    [
        new PathBuilder(),
        new PathBuilder(),
        new PathBuilder(),
    ];

    private int _builderIndex;
    private Point _start;
    private Point _control;
    private Point _end;
    private VectorPath? _path;

    /// <summary>The curve from <paramref name="start"/> to <paramref name="end"/> bent toward <paramref name="control"/>.</summary>
    public VectorPath Get(Point start, Point control, Point end)
    {
        if (_path is not null && start == _start && control == _control && end == _end)
        {
            return _path;
        }
        _start = start;
        _control = control;
        _end = end;
        var pb = _builders[_builderIndex];
        _builderIndex = (_builderIndex + 1) % _builders.Length;
        pb.Clear();
        pb.MoveTo(start);
        pb.QuadTo(control, end);
        _path = pb.ToPathShared();
        return _path;
    }
}

/// <summary>
/// Cached pair of squint chevron strokes built into a single shared <see cref="VectorPath"/> (avoiding double-alpha
/// overlap at chevron apexes and reusing a pre-allocated <see cref="PathBuilder"/> ring).
/// </summary>
internal sealed class CubeMascotChevrons
{
    private readonly PathBuilder[] _builders =
    [
        new PathBuilder(),
        new PathBuilder(),
        new PathBuilder(),
    ];

    private int _builderIndex;
    private float _ex;
    private float _ey;
    private float _gazeX;
    private float _hw;
    private float _halfRise;
    private VectorPath? _path;

    public VectorPath Get(float ex, float ey, float gazeX, float hw, float halfRise)
    {
        if (_path is not null && _ex == ex && _ey == ey && _gazeX == gazeX && _hw == hw && _halfRise == halfRise)
        {
            return _path;
        }
        _ex = ex;
        _ey = ey;
        _gazeX = gazeX;
        _hw = hw;
        _halfRise = halfRise;

        var pb = _builders[_builderIndex];
        _builderIndex = (_builderIndex + 1) % _builders.Length;
        pb.Clear();

        float lx = -ex + gazeX;
        pb.MoveTo(lx - hw, ey + halfRise);
        pb.LineTo(lx, ey - halfRise);
        pb.LineTo(lx + hw, ey + halfRise);

        float rx = ex + gazeX;
        pb.MoveTo(rx - hw, ey + halfRise);
        pb.LineTo(rx, ey - halfRise);
        pb.LineTo(rx + hw, ey + halfRise);

        _path = pb.ToPathShared();
        return _path;
    }
}
