using System;
using System.Collections.Generic;
using System.Linq;

namespace AwA.Arc.Special;

/// <summary>
/// The short sketch a <see cref="CursorTrailDraw"/> board plays the first time it is in view
/// (1:1 port of <c>TKCode.Arc.CursorTrailDrawIntro</c>): a rough box and a rough circle that snap clean,
/// an accent line that joins them, then a laser sweep under the circle. A timeline of pen moves in board units;
/// the board feeds it through the same smoothing, width and snapping as a real pointer.
/// </summary>
internal sealed class CursorTrailDrawIntro
{
    internal sealed record Part(
        double Start,
        double Duration,
        BoardPoint[] Path,
        bool Down,
        CursorTrailDrawTool Tool,
        int Ink,
        bool EaseEachLeg);

    private readonly List<Part> _parts = new();

    private CursorTrailDrawIntro(double boardHeight, bool tall)
    {
        Build(boardHeight, tall);
    }

    public IReadOnlyList<Part> Parts => _parts;

    /// <summary>When the cursor appears.</summary>
    public double CursorIn { get; private set; }

    /// <summary>When the last part ends.</summary>
    public double End => _parts.Count == 0 ? 0.0 : _parts[^1].Start + _parts[^1].Duration;

    /// <summary>The sketch for a board of this height (board units; 1000 wide). Above 900 tall the layout stacks.</summary>
    public static CursorTrailDrawIntro For(double boardHeight) => new(boardHeight, boardHeight > 900.0);

    /// <summary>Where the pen is at <paramref name="time"/> seconds, and which part it is in (−1 before and after).</summary>
    public (BoardPoint Position, int Part) Sample(double time)
    {
        if (_parts.Count == 0)
        {
            return (default, -1);
        }
        if (time < _parts[0].Start)
        {
            return (_parts[0].Path[0], -1);
        }
        for (int i = 0; i < _parts.Count; i++)
        {
            Part part = _parts[i];
            if (time <= part.Start + part.Duration)
            {
                double t = Math.Clamp((time - part.Start) / part.Duration, 0.0, 1.0);
                return (PointAt(part, t), i);
            }
            if (i + 1 < _parts.Count && time < _parts[i + 1].Start)
            {
                return (part.Path[^1], -1);
            }
        }
        return (_parts[^1].Path[^1], -1);
    }

    /// <summary>The pen strokes the sketch ends with, for boards that skip the animation.</summary>
    public IEnumerable<Part> Strokes => _parts.Where(static p => p.Down && p.Tool == CursorTrailDrawTool.Pen);

    private static BoardPoint PointAt(Part part, double t)
    {
        BoardPoint[] path = part.Path;
        if (part.EaseEachLeg && path.Length > 2)
        {
            int legs = path.Length - 1;
            Span<double> lengths = legs <= 64 ? stackalloc double[legs] : new double[legs];
            double total = 0.0;
            for (int i = 0; i < legs; i++)
            {
                lengths[i] = CursorTrailDrawInkGeometry.Distance(path[i], path[i + 1]);
                total += lengths[i];
            }
            double at = t * total;
            for (int i = 0; i < legs; i++)
            {
                if (at <= lengths[i] || i == legs - 1)
                {
                    double local = lengths[i] <= 0.0 ? 1.0 : Math.Clamp(at / lengths[i], 0.0, 1.0);
                    return Along(path[i], path[i + 1], EaseInOut(local));
                }
                at -= lengths[i];
            }
        }
        return AlongPath(path, EaseInOut(t));
    }

    private static BoardPoint AlongPath(BoardPoint[] path, double fraction)
    {
        double total = CursorTrailDrawInkGeometry.TotalLength(path, path.Length);
        double target = total * fraction;
        for (int i = 1; i < path.Length; i++)
        {
            double length = CursorTrailDrawInkGeometry.Distance(path[i - 1], path[i]);
            if (target <= length || i == path.Length - 1)
            {
                return Along(path[i - 1], path[i], length <= 0.0 ? 1.0 : Math.Clamp(target / length, 0.0, 1.0));
            }
            target -= length;
        }
        return path[^1];
    }

    private static BoardPoint Along(BoardPoint a, BoardPoint b, double t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

    // Gentle S curve: quick in the middle, slower at both ends.
    private static double EaseInOut(double t) => t < 0.5 ? 4.0 * t * t * t : 1.0 - Math.Pow(-2.0 * t + 2.0, 3.0) / 2.0;

    private void Build(double height, bool tall)
    {
        double time = 0.45;
        CursorIn = time;
        BoardPoint[] box;
        BoardPoint[] circle;
        BoardPoint[] join;
        BoardPoint[] laser;
        if (tall)
        {
            double dy = (height - 1250.0) / 2.0;
            box = RoughBox(290.0, 170.0 + dy, 420.0, 240.0, 3);
            circle = RoughCircle(new BoardPoint(500.0, 770.0 + dy), 140.0, 1.06, -Math.PI / 2.0, 5);
            join = Wobble([new BoardPoint(503.0, 432.0 + dy), new BoardPoint(498.0, 608.0 + dy)], 7.0);
            laser = Curve(new BoardPoint(360.0, 960.0 + dy), new BoardPoint(500.0, 992.0 + dy), new BoardPoint(645.0, 950.0 + dy));
        }
        else
        {
            double dy = (height - 625.0) / 2.0;
            box = RoughBox(128.0, 196.0 + dy, 232.0, 192.0, 3);
            circle = RoughCircle(new BoardPoint(735.0, 300.0 + dy), 124.0, 1.06, -Math.PI / 2.0, 5);
            join = Wobble([new BoardPoint(381.0, 294.0 + dy), new BoardPoint(590.0, 290.0 + dy)], 7.0);
            laser = Curve(new BoardPoint(620.0, 470.0 + dy), new BoardPoint(735.0, 492.0 + dy), new BoardPoint(858.0, 458.0 + dy));
        }
        time = Add(time, 1.25, box, down: true, CursorTrailDrawTool.Pen, 0, legs: true);
        time = Glide(time + 0.12, 0.5, box[^1], circle[0]);
        time = Add(time, 1.05, circle, down: true, CursorTrailDrawTool.Pen, 0, legs: false);
        time = Glide(time + 0.12, 0.45, circle[^1], join[0]);
        time = Add(time, 0.5, join, down: true, CursorTrailDrawTool.Pen, 1, legs: false);
        time = Glide(time + 0.12, 0.45, join[^1], laser[0]);
        Add(time + 0.1, 0.8, laser, down: true, CursorTrailDrawTool.Laser, 0, legs: false);
    }

    private double Add(double start, double duration, BoardPoint[] path, bool down, CursorTrailDrawTool tool, int ink, bool legs)
    {
        _parts.Add(new Part(start, duration, path, down, tool, ink, legs));
        return start + duration;
    }

    private double Glide(double start, double duration, BoardPoint from, BoardPoint to) =>
        Add(start, duration, [from, Along(from, to, 0.5) + new BoardVector(0.0, -12.0), to], down: false, CursorTrailDrawTool.Pen, 0, legs: false);

    private static BoardPoint[] RoughBox(double left, double top, double width, double height, int seed)
    {
        double right = left + width;
        double bottom = top + height;
        static double J(int s, int i) => Math.Sin(s * 12.9898 + i * 78.233) * 4.0;
        return
        [
            new BoardPoint(left + J(seed, 0), top + J(seed, 1)),
            new BoardPoint(right + J(seed, 2), top - 4.0 + J(seed, 3)),
            new BoardPoint(right + 3.0 + J(seed, 4), bottom + J(seed, 5)),
            new BoardPoint(left - 2.0 + J(seed, 6), bottom + 3.0 + J(seed, 7)),
            new BoardPoint(left + 3.0 + J(seed, 8), top + 14.0 + J(seed, 9)),
        ];
    }

    private static BoardPoint[] RoughCircle(BoardPoint center, double radius, double turns, double start, int seed)
    {
        const int steps = 72;
        var points = new BoardPoint[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            double t = (double)i / steps;
            double a = start + t * turns * Math.PI * 2.0;
            double r = radius * (1.0 + 0.045 * Math.Sin(a * 2.0 + seed) + 0.03 * t);
            points[i] = new BoardPoint(center.X + Math.Cos(a) * r * 1.03, center.Y + Math.Sin(a) * r);
        }
        return points;
    }

    private static BoardPoint[] Wobble(BoardPoint[] ends, double amount)
    {
        const int steps = 24;
        var points = new BoardPoint[steps + 1];
        double dx = ends[1].X - ends[0].X;
        double dy = ends[1].Y - ends[0].Y;
        double length = Math.Sqrt(dx * dx + dy * dy);
        double nx = -dy / length;
        double ny = dx / length;
        for (int i = 0; i <= steps; i++)
        {
            double t = (double)i / steps;
            double off = Math.Sin(t * Math.PI) * amount * 0.4;
            points[i] = new BoardPoint(ends[0].X + dx * t + nx * off, ends[0].Y + dy * t + ny * off);
        }
        return points;
    }

    private static BoardPoint[] Curve(BoardPoint a, BoardPoint control, BoardPoint b)
    {
        const int steps = 32;
        var points = new BoardPoint[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            double t = (double)i / steps;
            double u = 1.0 - t;
            points[i] = new BoardPoint(
                u * u * a.X + 2.0 * u * t * control.X + t * t * b.X,
                u * u * a.Y + 2.0 * u * t * control.Y + t * t * b.Y);
        }
        return points;
    }
}
