using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc;

/// <summary>Semantic tone of a node, edge, badge, group or travelling packet in an illustration.</summary>
internal enum IllustrationTone
{
    Neutral,
    Accent,
    Success,
    Warning,
    Danger,
}

/// <summary>Named colors of an illustration resolved from <see cref="ArcDesignTokens"/>.</summary>
internal enum IllustrationInk
{
    Foreground,
    Secondary,
    Muted,
    Line,
    SubtleLine,
    StrongLine,
    Surface,
    SurfaceMuted,
    Raised,
    Accent,
    AccentSubtle,
    AccentForeground,
    Success,
    Warning,
    Danger,
}

/// <summary>Arc cubic-bezier easing curves matching <c>TKCode.Arc.Motion.ArcEasings</c>.</summary>
internal enum IllustrationEasing
{
    Linear,
    Standard,
    Enter,
    Exit,
    InOut,
}

internal static class IllustrationEasings
{
    /// <summary>Evaluates the exact Arc cubic-bezier easing curve at progress <paramref name="t"/> in [0, 1].</summary>
    public static double Evaluate(IllustrationEasing easing, double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return easing switch
        {
            IllustrationEasing.Standard => CubicBezier(0.22, 1.0, 0.36, 1.0, t),
            IllustrationEasing.Enter => CubicBezier(0.16, 1.0, 0.3, 1.0, t),
            IllustrationEasing.Exit => CubicBezier(0.7, 0.0, 0.84, 0.0, t),
            IllustrationEasing.InOut => CubicBezier(0.65, 0.0, 0.35, 1.0, t),
            _ => t,
        };
    }

    private static double CubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        // Newton-Raphson with bisection fallback for exact monotone cubic-bezier evaluation.
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double bx = SampleBezier(x1, x2, u) - x;
            if (Math.Abs(bx) < 1e-6)
            {
                break;
            }
            double dx = SampleBezierDerivative(x1, x2, u);
            if (Math.Abs(dx) < 1e-6)
            {
                break;
            }
            u = Math.Clamp(u - bx / dx, 0.0, 1.0);
        }

        double err = SampleBezier(x1, x2, u) - x;
        if (Math.Abs(err) > 1e-4)
        {
            double lo = 0.0;
            double hi = 1.0;
            u = x;
            for (int i = 0; i < 12; i++)
            {
                double mid = (lo + hi) * 0.5;
                if (SampleBezier(x1, x2, mid) < x)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
                u = mid;
            }
        }

        return SampleBezier(y1, y2, u);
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

/// <summary>
/// A scalar animated on the scene clock: a cubic-bezier tween or velocity-preserving physical spring.
/// Value type evaluated on demand so animating allocates nothing and requires no per-value callbacks.
/// </summary>
internal struct IllustrationValue
{
    private double _from;
    private double _to;
    private double _velocity;
    private double _start;
    private double _duration;
    private SpringSpec _spring;
    private IllustrationEasing _easing;
    private bool _isSpring;

    public IllustrationValue(double value)
    {
        _from = _to = value;
        _velocity = 0.0;
        _start = 0.0;
        _duration = 0.0;
        _spring = default;
        _easing = IllustrationEasing.Standard;
        _isSpring = false;
    }

    public readonly double Target => _to;

    public readonly double Value(double now)
    {
        double t = now - _start;
        if (_isSpring)
        {
            if (t <= 0.0)
            {
                return _from;
            }
            var (x, _) = SpringSolver.Evaluate(_spring, _from - _to, _velocity, t);
            return _to + x;
        }
        if (_duration <= 0.0 || t >= _duration)
        {
            return _to;
        }
        if (t <= 0.0)
        {
            return _from;
        }
        double p = t / _duration;
        return _from + (_to - _from) * IllustrationEasings.Evaluate(_easing, p);
    }

    private readonly double Velocity(double now)
    {
        if (_isSpring)
        {
            double t = Math.Max(0.0, now - _start);
            return SpringSolver.Evaluate(_spring, _from - _to, _velocity, t).Velocity;
        }
        return 0.0;
    }

    /// <summary>True while this scalar is still moving at <paramref name="now"/>.</summary>
    public readonly bool IsMoving(double now)
    {
        if (_isSpring)
        {
            double t = now - _start;
            if (t < 0.0)
            {
                return true;
            }
            var (x, v) = SpringSolver.Evaluate(_spring, _from - _to, _velocity, t);
            return Math.Abs(x) > 0.0005 || Math.Abs(v) > 0.005;
        }
        return now - _start < _duration;
    }

    public void Jump(double value)
    {
        _from = _to = value;
        _velocity = 0.0;
        _start = 0.0;
        _duration = 0.0;
        _isSpring = false;
    }

    /// <summary>Tweens from the current value to <paramref name="to"/>, starting after <paramref name="delay"/>.</summary>
    public void Tween(double to, double now, double duration, IllustrationEasing easing = IllustrationEasing.Standard, double delay = 0.0)
    {
        _from = Value(now);
        _to = to;
        _start = now + delay;
        _duration = duration;
        _easing = easing;
        _velocity = 0.0;
        _isSpring = false;
    }

    /// <summary>Springs to <paramref name="to"/> preserving current velocity.</summary>
    public void Spring(double to, double now, in SpringSpec spring, double delay = 0.0)
    {
        double velocity = Velocity(now);
        _from = Value(now);
        _to = to;
        _start = now + delay;
        _spring = spring;
        _velocity = velocity;
        _isSpring = true;
    }
}

/// <summary>A system component card inside an illustration: icon tile, title, optional subtitle, meter and badge.</summary>
internal sealed class IllustrationNode
{
    public IllustrationNode(string id, Rect bounds, SvgDocument? icon, string title, string? subtitle = null)
    {
        Id = id;
        Bounds = bounds;
        Icon = icon;
        Title = title;
        Subtitle = subtitle;
    }

    public string Id { get; }

    public Rect Bounds { get; set; }

    public SvgDocument? Icon { get; set; }

    public string Title { get; set; }

    public string? Subtitle { get; set; }

    internal string? DrawnTitle;

    internal string? DrawnSubtitle;

    public IllustrationTone Tone { get; private set; }

    public IllustrationTone PreviousTone { get; private set; }

    public IllustrationValue ToneMix = new(1.0);

    public IllustrationValue Emphasis = new(0.0);

    public IllustrationValue Muted = new(0.0);

    public IllustrationValue Meter = new(-1.0);

    public bool IsBusy { get; set; }

    public bool IsHidden { get; init; }

    public IllustrationBadge? Badge { get; set; }

    public Point Center => Bounds.Center;

    public Point Left => new(Bounds.Left, Bounds.Center.Y);

    public Point Right => new(Bounds.Right, Bounds.Center.Y);

    public Point Top => new(Bounds.Center.X, Bounds.Top);

    public Point Bottom => new(Bounds.Center.X, Bounds.Bottom);

    public void SetTone(IllustrationTone tone, double now, bool animate = true)
    {
        if (tone == Tone)
        {
            return;
        }
        PreviousTone = animate ? Tone : tone;
        Tone = tone;
        if (animate)
        {
            ToneMix.Jump(0.0);
            ToneMix.Tween(1.0, now, 0.24);
        }
        else
        {
            ToneMix.Jump(1.0);
        }
    }

    public void Reset()
    {
        PreviousTone = Tone = IllustrationTone.Neutral;
        ToneMix.Jump(1.0);
        Emphasis.Jump(0.0);
        Muted.Jump(0.0);
        IsBusy = false;
        Badge?.Visible.Jump(0.0);
    }
}

/// <summary>A pill badge anchored above or below a node ("Approved", "Promoted", "Tokenized").</summary>
internal sealed class IllustrationBadge
{
    public string Text { get; set; } = string.Empty;

    public SvgDocument? Icon { get; set; }

    public IllustrationTone Tone { get; set; }

    public bool Below { get; set; }

    public IllustrationValue Visible = new(0.0);

    internal string? DrawnText;

    internal IllustrationTone DrawnTone;
}

/// <summary>A dashed group frame around related nodes (e.g. a cloud region) with a title, status and health dot.</summary>
internal sealed class IllustrationGroup
{
    public IllustrationGroup(Rect bounds, string title)
    {
        Bounds = bounds;
        Title = title;
    }

    public Rect Bounds { get; set; }

    public string Title { get; set; }

    public string? Status { get; set; }

    internal string? DrawnStatus;

    public IllustrationTone Tone { get; private set; } = IllustrationTone.Success;

    public IllustrationTone PreviousTone { get; private set; } = IllustrationTone.Success;

    public IllustrationValue ToneMix = new(1.0);

    public IllustrationValue Alarm = new(0.0);

    public void SetTone(IllustrationTone tone, double now, bool animate = true)
    {
        if (tone == Tone)
        {
            return;
        }
        PreviousTone = animate ? Tone : tone;
        Tone = tone;
        if (animate)
        {
            ToneMix.Jump(0.0);
            ToneMix.Tween(1.0, now, 0.24);
        }
        else
        {
            ToneMix.Jump(1.0);
        }
    }
}

/// <summary>
/// A connection between two nodes: a cached cubic Bézier curve or polyline, flattened by arc length for O(log N)
/// uniform-speed packet sampling.
/// </summary>
internal sealed class IllustrationEdge
{
    private const int CurveSteps = 24;

    public IllustrationEdge(IllustrationNode from, IllustrationNode to, Point[] route, bool curved, bool dashed = false)
    {
        From = from;
        To = to;
        Route = route;
        IsCurved = curved;
        IsDashed = dashed;
        Flatten();
    }

    public IllustrationNode From { get; }

    public IllustrationNode To { get; }

    public Point[] Route { get; private set; }

    public bool IsCurved { get; }

    public bool IsDashed { get; set; }

    public IllustrationValue Active = new(0.0);

    public IllustrationTone ActiveTone { get; set; } = IllustrationTone.Accent;

    public IllustrationValue Dim = new(0.0);

    public IllustrationValue Hover = new(0.0);

    public IllustrationValue Shown = new(1.0);

    public VectorPath Path { get; private set; } = null!;

    public double Length { get; private set; }

    private Point[] _points = Array.Empty<Point>();
    private double[] _lengths = Array.Empty<double>();

    /// <summary>Horizontal S-curve from <paramref name="a"/> to <paramref name="b"/> (or vertical when <paramref name="vertical"/>).</summary>
    public static Point[] Curve(Point a, Point b, bool vertical = false)
    {
        if (vertical)
        {
            float dy = (b.Y - a.Y) * 0.5f;
            return [a, new Point(a.X, a.Y + dy), new Point(b.X, b.Y - dy), b];
        }
        float dx = (b.X - a.X) * 0.5f;
        return [a, new Point(a.X + dx, a.Y), new Point(b.X - dx, b.Y), b];
    }

    public void SetRoute(Point[] route)
    {
        Route = route;
        Flatten();
    }

    private void Flatten()
    {
        var pb = new PathBuilder();
        pb.MoveTo(Route[0]);

        if (IsCurved && Route.Length == 4)
        {
            pb.CubicTo(Route[1], Route[2], Route[3]);
            if (_points.Length != CurveSteps + 1)
            {
                _points = new Point[CurveSteps + 1];
                _lengths = new double[CurveSteps + 1];
            }
            for (int i = 0; i <= CurveSteps; i++)
            {
                _points[i] = Bezier(Route[0], Route[1], Route[2], Route[3], i / (double)CurveSteps);
            }
        }
        else
        {
            if (_points.Length != Route.Length)
            {
                _points = new Point[Route.Length];
                _lengths = new double[Route.Length];
            }
            _points[0] = Route[0];
            for (int i = 1; i < Route.Length; i++)
            {
                pb.LineTo(Route[i]);
                _points[i] = Route[i];
            }
        }

        Path = pb.ToPath();
        _lengths[0] = 0.0;
        for (int i = 1; i < _points.Length; i++)
        {
            double dx = _points[i].X - _points[i - 1].X;
            double dy = _points[i].Y - _points[i - 1].Y;
            _lengths[i] = _lengths[i - 1] + Math.Sqrt(dx * dx + dy * dy);
        }
        Length = _lengths.Length > 0 ? _lengths[^1] : 0.0;
    }

    private static Point Bezier(Point p0, Point p1, Point p2, Point p3, double t)
    {
        double u = 1.0 - t;
        double b0 = u * u * u;
        double b1 = 3.0 * u * u * t;
        double b2 = 3.0 * u * t * t;
        double b3 = t * t * t;
        return new Point(
            (float)(p0.X * b0 + p1.X * b1 + p2.X * b2 + p3.X * b3),
            (float)(p0.Y * b0 + p1.Y * b1 + p2.Y * b2 + p3.Y * b3));
    }

    /// <summary>Returns the position at arc-length fraction <paramref name="t"/> and unit tangent direction.</summary>
    public (Point Point, Vector2 Direction) Sample(double t)
    {
        if (_points.Length < 2)
        {
            return (_points.Length == 1 ? _points[0] : default, new Vector2(1f, 0f));
        }

        double target = Math.Clamp(t, 0.0, 1.0) * Length;
        int index = Array.BinarySearch(_lengths, target);
        if (index < 0)
        {
            index = ~index;
        }
        index = Math.Clamp(index, 1, _points.Length - 1);

        var a = _points[index - 1];
        var b = _points[index];
        double span = _lengths[index] - _lengths[index - 1];
        float f = span <= 1e-9 ? 0f : (float)((target - _lengths[index - 1]) / span);
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        float len = MathF.Sqrt(dx * dx + dy * dy);
        var dir = len <= 1e-6f ? new Vector2(1f, 0f) : new Vector2(dx / len, dy / len);
        return (new Point(a.X + dx * f, a.Y + dy * f), dir);
    }
}

/// <summary>A pooled glowing packet travelling along an edge (stored in a fixed-size value array).</summary>
internal struct IllustrationPacket
{
    public bool Alive;
    public int Edge;
    public double Start;
    public double Duration;
    public bool Reverse;
    public IllustrationTone Tone;
    public double Lane;
    public int Tag;
    public double DroppedAt;
    public double DropAt;
    public bool Eased;
}

/// <summary>Monospace or regular readout label anchored inside the scene.</summary>
internal sealed class IllustrationLabel
{
    public IllustrationLabel(Point anchor, string text, IllustrationInk ink = IllustrationInk.Muted, bool medium = false)
    {
        Anchor = anchor;
        Text = text;
        Ink = ink;
        IsMedium = medium;
    }

    public Point Anchor { get; set; }

    public string Text { get; set; }

    public IllustrationInk Ink { get; set; }

    public bool IsMedium { get; set; }

    public bool IsMono { get; set; }

    /// <summary>Horizontal alignment relative to <see cref="Anchor"/>: -1 left, 0 center, 1 right.</summary>
    public int Align { get; set; } = -1;

    public bool IsSmall { get; set; } = true;

    public IllustrationValue Opacity = new(1.0);

    internal string? DrawnText;
}

/// <summary>Timed beats of one looping story, evaluated monotonically on the scene clock.</summary>
internal sealed class IllustrationScript
{
    private readonly List<(double At, Action Act)> _beats = new();
    private int _next;

    public double Length { get; set; }

    public Action? Looped { get; set; }

    public void Clear()
    {
        _beats.Clear();
        _next = 0;
        Length = 0.0;
        Looped = null;
    }

    public void At(double seconds, Action act)
    {
        int index = _beats.FindLastIndex(b => b.At <= seconds) + 1;
        _beats.Insert(index, (seconds, act));
        Length = Math.Max(Length, seconds);
    }

    public void Rewind() => _next = 0;

    public void Advance(ref double time, double seconds)
    {
        double end = time + seconds;
        while (true)
        {
            while (_next < _beats.Count && _beats[_next].At <= end)
            {
                _beats[_next++].Act();
            }
            if (Length <= 0.0 || end < Length)
            {
                break;
            }
            end -= Length;
            _next = 0;
            Looped?.Invoke();
            if (end <= 0.0)
            {
                end = 0.0;
                while (_next < _beats.Count && _beats[_next].At <= 0.0)
                {
                    _beats[_next++].Act();
                }
                break;
            }
        }
        time = end;
    }
}

/// <summary>Deterministic xorshift32 PRNG so each illustration plays identically across runs.</summary>
internal struct IllustrationRandom(uint seed)
{
    private uint _state = seed == 0 ? 0x9E3779B9u : seed;

    public double NextDouble()
    {
        uint x = _state;
        x ^= x << 13;
        x ^= x >> 17;
        x ^= x << 5;
        _state = x;
        return x / (double)uint.MaxValue;
    }
}
