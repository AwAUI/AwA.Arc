using System;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>Arc cubic-bezier easing presets used by <see cref="BuildingBlocksTween"/>.</summary>
internal enum BuildingBlocksEaseKind : byte
{
    /// <summary><c>cubic-bezier(0.22, 1, 0.36, 1)</c> — official <c>ArcEasings.Standard</c>.</summary>
    Standard = 0,

    /// <summary><c>cubic-bezier(0.16, 1, 0.3, 1)</c> — official <c>ArcEasings.Enter</c>.</summary>
    Enter = 1,
}

/// <summary>
/// One CSS-style transition of a value on the stage's clock: it starts from whatever is on screen, so a new target in the
/// middle of a move never cuts. Zero allocations; easing is evaluated directly from cubic-bezier control points.
/// </summary>
internal struct BuildingBlocksTween
{
    private double _from;
    private double _to;
    private double _start;
    private double _duration;
    private BuildingBlocksEaseKind _easing;

    /// <summary>The value it is heading to.</summary>
    public readonly double Target => _to;

    /// <summary>The value at <paramref name="now"/>.</summary>
    public readonly double Value(double now)
    {
        var t = now - _start;
        if (_duration <= 0 || t >= _duration)
        {
            return t < 0 ? _from : _to;
        }
        if (t <= 0)
        {
            return _from;
        }
        var p = Ease(_easing, t / _duration);
        return _from + (_to - _from) * p;
    }

    /// <summary>Still moving (or waiting for its delay) at <paramref name="now"/>.</summary>
    public readonly bool IsMoving(double now) =>
        now - _start < _duration || (now < _start && Math.Abs(_from - _to) > 1e-9);

    /// <summary>Heads to <paramref name="target"/> from the value at <paramref name="now"/>, after <paramref name="delay"/> seconds.</summary>
    public void To(double target, double now, double duration, double delay = 0, BuildingBlocksEaseKind easing = BuildingBlocksEaseKind.Standard)
    {
        if (Math.Abs(target - _to) < 1e-9)
        {
            return;
        }
        _from = Value(now);
        _to = target;
        _start = now + Math.Max(0, delay);
        _duration = Math.Max(0, duration);
        _easing = easing;
    }

    /// <summary>Lands on <paramref name="value"/> at once.</summary>
    public void Jump(double value)
    {
        _from = _to = value;
        _duration = 0;
        _start = double.NegativeInfinity;
    }

    internal static double Ease(BuildingBlocksEaseKind kind, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        return kind == BuildingBlocksEaseKind.Enter
            ? EvalCubicBezier(0.16, 1.0, 0.30, 1.0, x)
            : EvalCubicBezier(0.22, 1.0, 0.36, 1.0, x);
    }

    private static double EvalCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        // Solve B_x(u) = x via Newton-Raphson with bisection fallback (zero allocations, < 1e-7 error).
        double ax = 3.0 * x1 - 3.0 * x2 + 1.0;
        double bx = 3.0 * x2 - 6.0 * x1;
        double cx = 3.0 * x1;

        double lo = 0.0;
        double hi = 1.0;
        double u = x;
        for (int i = 0; i < 8; i++)
        {
            double xu = ((ax * u + bx) * u + cx) * u;
            double err = xu - x;
            if (Math.Abs(err) < 1e-7)
            {
                break;
            }
            if (err < 0.0) lo = u;
            else hi = u;

            double dx = (3.0 * ax * u + 2.0 * bx) * u + cx;
            if (Math.Abs(dx) > 1e-6)
            {
                double next = u - err / dx;
                u = (next > lo && next < hi) ? next : 0.5 * (lo + hi);
            }
            else
            {
                u = 0.5 * (lo + hi);
            }
        }

        double ay = 3.0 * y1 - 3.0 * y2 + 1.0;
        double by = 3.0 * y2 - 6.0 * y1;
        double cy = 3.0 * y1;
        return ((ay * u + by) * u + cy) * u;
    }
}

/// <summary>The tint the stage and the status mark share: an explicit color, else the accent or the foreground.</summary>
internal static class BuildingBlocksPalette
{
    public static Color Tint(Color? tint, BuildingBlocksTone tone, Color accent, Color foreground) =>
        tint ?? (tone == BuildingBlocksTone.Neutral ? foreground : accent);

    /// <summary>The ink drawn on the tint (the button's label): the theme's pair when it has one, else black or white by WCAG contrast.</summary>
    public static Color OnTint(Color? tint, BuildingBlocksTone tone, Color accentForeground, Color background)
    {
        if (tint is { } custom)
        {
            return Oklch.Contrast(custom, Color.White) >= Oklch.Contrast(custom, Color.Black) ? Color.White : Color.Black;
        }
        return tone == BuildingBlocksTone.Neutral ? background : accentForeground;
    }
}
