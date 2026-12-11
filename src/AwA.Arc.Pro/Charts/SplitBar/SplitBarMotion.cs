using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Pro;

/// <summary>
/// Motion constants, spring specs, and cubic-bezier easings matching official <c>TKCode.Arc.SplitBar</c> 1:1.
/// </summary>
internal static class SplitBarMotionSpecs
{
    public const double MaxFrameDt = 0.05;
    public static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>The spring every edge, lane label X, and rolling digit rides (k = 250, c = 30).</summary>
    public static readonly SpringSpec EdgeSpring = SpringSpec.FromPhysical(250.0, 30.0);

    /// <summary>The spring an inside label's name opens and closes on (k = 300, c = 35).</summary>
    public static readonly SpringSpec NameSpring = SpringSpec.FromPhysical(300.0, 35.0);

    /// <summary>The spring the outside label lane opens and closes on (k = 250, c = 32).</summary>
    public static readonly SpringSpec LaneSpring = SpringSpec.FromPhysical(250.0, 32.0);

    public const double DimSeconds = 0.2;
    public const double FillSeconds = 0.15;
    public const double FadeSeconds = 0.2;
    public const double ShakeSeconds = 0.32;
    public static readonly double[] ShakeKeyframes = [0.0, -3.0, 3.0, -2.0, 0.0];

    public const double ReadoutExitSeconds = 0.15;
    public const double ReadoutFadeSeconds = 0.15;
    public const double ReadoutEnterSeconds = 0.32;
    public const double ReadoutTravel = 6.0;
    public const double ReadoutBlur = 2.0;

    public static double Ease(SplitBarEase kind, double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return kind switch
        {
            SplitBarEase.Linear => t,
            SplitBarEase.InOut => EvaluateCubicBezier(0.4, 0.0, 0.2, 1.0, t),
            _ => EvaluateCubicBezier(0.2, 0.0, 0.0, 1.0, t), // ArcEasings.Standard
        };
    }

    private static double EvaluateCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Newton-Raphson solve for parameter u where BezierX(u) == x (5 iterations gives < 1e-7 accuracy)
        double u = x;
        for (int i = 0; i < 5; i++)
        {
            double inv = 1.0 - u;
            double bx = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            if (Math.Abs(dx) < 1e-7) break;
            u = Math.Clamp(u - (bx - x) / dx, 0.0, 1.0);
        }

        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * y1 + 3.0 * invU * u * u * y2 + u * u * u;
    }
}

internal enum SplitBarEase : byte
{
    Standard = 0,
    InOut = 1,
    Linear = 2,
}

/// <summary>
/// Exact 1:1 port of <c>TKCode.Arc.SplitBarValue</c>: a zero-allocation analytical scalar on the bar's shared clock
/// supporting both cubic-bezier tweens and velocity-preserving damped-harmonic springs.
/// </summary>
internal struct SplitBarValue
{
    private double _from;
    private double _to;
    private double _velocity;
    private double _start;
    private double _duration;
    private SpringSpec _spring;
    private SplitBarEase _ease;
    private bool _isSpring;

    public readonly double Target => _to;

    public readonly double Value(double now)
    {
        double t = now - _start;
        if (_isSpring)
        {
            if (t <= 0.0) return _from;
            var (x, _) = SpringSolver.Evaluate(_spring, _from - _to, _velocity, t);
            return _to + x;
        }
        if (_duration <= 0.0 || t >= _duration) return _to;
        if (t <= 0.0) return _from;
        double p = t / _duration;
        return _from + (_to - _from) * SplitBarMotionSpecs.Ease(_ease, p);
    }

    public readonly double Velocity(double now)
    {
        if (!_isSpring) return 0.0;
        double t = Math.Max(0.0, now - _start);
        return SpringSolver.Evaluate(_spring, _from - _to, _velocity, t).Velocity;
    }

    public readonly bool IsMoving(double now)
    {
        if (_isSpring)
        {
            double t = now - _start;
            if (t < 0.0) return true;
            var (x, v) = SpringSolver.Evaluate(_spring, _from - _to, _velocity, t);
            return Math.Abs(x) > 0.0005 || Math.Abs(v) > 0.005;
        }
        return _duration > 0.0 && (now - _start) < _duration;
    }

    public void Jump(double value)
    {
        _from = _to = value;
        _velocity = 0.0;
        _duration = 0.0;
        _isSpring = false;
    }

    public void Tween(double to, double now, double duration, SplitBarEase ease = SplitBarEase.Standard)
    {
        _from = Value(now);
        _to = to;
        _start = now;
        _duration = duration;
        _ease = ease;
        _velocity = 0.0;
        _isSpring = false;
    }

    public void Spring(double to, double now, in SpringSpec spring)
    {
        double velocity = Velocity(now);
        _from = Value(now);
        _to = to;
        _start = now;
        _spring = spring;
        _velocity = velocity;
        _isSpring = true;
    }
}

/// <summary>
/// Zero-per-frame-allocation rolling digit odometer driven analytically on <see cref="SplitBarMotionSpecs.EdgeSpring"/>.
/// Used for inside-bar percentages, outside-lane percentages, and the header readout sum/share/value.
/// </summary>
internal sealed class SplitBarRollingNumber
{
    public struct Column
    {
        public bool IsDigit;
        public char Glyph;
        public SplitBarValue Wheel;
    }

    private Column[] _columns = [];
    private double[] _oldDigitScratch = [];
    private int _columnCount;
    private string _text = string.Empty;
    private double _lastValue;
    private bool _hasValue;

    public string Text => _text;
    public int ColumnCount => _columnCount;
    public ReadOnlySpan<Column> Columns => _columns.AsSpan(0, _columnCount);

    public bool IsMoving(double now)
    {
        for (int i = 0; i < _columnCount; i++)
        {
            if (_columns[i].IsDigit && _columns[i].Wheel.IsMoving(now))
            {
                return true;
            }
        }
        return false;
    }

    public void Settle()
    {
        for (int i = 0; i < _columnCount; i++)
        {
            if (_columns[i].IsDigit)
            {
                _columns[i].Wheel.Jump(_columns[i].Glyph - '0');
            }
        }
    }

    public void Set(string formattedText, double numericValue, double now, bool animate)
    {
        formattedText ??= string.Empty;
        if (string.Equals(_text, formattedText, StringComparison.Ordinal))
        {
            _lastValue = numericValue;
            _hasValue = true;
            return;
        }

        int direction = _hasValue ? (numericValue >= _lastValue ? 1 : -1) : 1;
        bool shouldRoll = animate && _hasValue && Math.Abs(numericValue - _lastValue) > 1e-12;
        _lastValue = numericValue;
        _hasValue = true;
        _text = formattedText;

        // Capture current wheel positions right-to-left into scratch buffer (zero allocations)
        int oldDigitCount = 0;
        if (shouldRoll)
        {
            if (_oldDigitScratch.Length < _columnCount)
            {
                _oldDigitScratch = new double[Math.Max(_columnCount, 16)];
            }
            for (int i = _columnCount - 1; i >= 0; i--)
            {
                if (_columns[i].IsDigit)
                {
                    _oldDigitScratch[oldDigitCount++] = _columns[i].Wheel.Value(now);
                }
            }
        }

        int len = formattedText.Length;
        if (_columns.Length < len)
        {
            _columns = new Column[Math.Max(len, 16)];
        }
        _columnCount = len;

        int newDigitCount = 0;
        for (int i = 0; i < len; i++)
        {
            if (char.IsAsciiDigit(formattedText[i])) newDigitCount++;
        }

        int digitFromRight = newDigitCount - 1;
        for (int i = 0; i < len; i++)
        {
            char ch = formattedText[i];
            if (char.IsAsciiDigit(ch))
            {
                int targetDigit = ch - '0';
                ref Column col = ref _columns[i];
                col.IsDigit = true;
                col.Glyph = ch;

                if (shouldRoll)
                {
                    if (digitFromRight < oldDigitCount)
                    {
                        double prev = _oldDigitScratch[digitFromRight];
                        double prevMod = ((prev % 10.0) + 10.0) % 10.0;
                        double delta = targetDigit - prevMod;
                        if (direction > 0 && delta < -0.01) delta += 10.0;
                        else if (direction < 0 && delta > 0.01) delta -= 10.0;
                        col.Wheel.Jump(prev);
                        if (Math.Abs(delta) > 1e-4)
                        {
                            col.Wheel.Spring(prev + delta, now, SplitBarMotionSpecs.EdgeSpring);
                        }
                    }
                    else
                    {
                        col.Wheel.Jump(0.0);
                        if (targetDigit != 0)
                        {
                            col.Wheel.Spring(targetDigit, now, SplitBarMotionSpecs.EdgeSpring);
                        }
                    }
                }
                else
                {
                    col.Wheel.Jump(targetDigit);
                }
                digitFromRight--;
            }
            else
            {
                ref Column col = ref _columns[i];
                col.IsDigit = false;
                col.Glyph = ch;
                col.Wheel.Jump(0.0);
            }
        }
    }
}

/// <summary>How a segment shows its label in <see cref="SplitBar"/>.</summary>
public enum SplitBarLabelMode
{
    /// <summary>No label (hidden or leaving).</summary>
    None,

    /// <summary>Name and share inside the segment.</summary>
    Full,

    /// <summary>Share only inside the segment.</summary>
    Share,

    /// <summary>Name and share in the outside lane below the bar with an S-curve leader line.</summary>
    Lane,
}

/// <summary>
/// Live animated slot for one segment in <see cref="SplitBar"/>: owns all spring/tween scalars,
/// rolling digit states, cached fills, cached text widths, and cached S-curve leader path.
/// </summary>
internal sealed class SplitBarSlot
{
    public SplitBarSlot(SplitBarSegment segment)
    {
        Segment = segment;
    }

    public SplitBarSegment Segment { get; set; }

    public SplitBarValue Share;
    public SplitBarValue Dim;
    public SplitBarValue Fill;
    public SplitBarValue NameOpen;
    public SplitBarValue Inside;
    public SplitBarValue Outside;
    public SplitBarValue OutsideX;

    public SplitBarRollingNumber InsideShare { get; } = new();
    public SplitBarRollingNumber LaneShare { get; } = new();

    public double BaseShare { get; set; }
    public double TargetShare { get; set; }
    public SplitBarLabelMode Mode { get; set; }
    public bool IsOutside { get; set; }
    public bool IsLeaving { get; set; }
    public bool IsHidden { get; set; }
    public int ColorIndex { get; set; }

    public bool IsShaking { get; set; }
    public double ShakeStart { get; set; }
    public double ShakeOffset { get; set; }

    // Cached text measurements
    public double NameWidth { get; set; } = double.NaN;
    public double LaneWidth { get; set; } = double.NaN;
    public string? MeasuredLabel { get; set; }

    // Cached OKLab mixed fills (invalidated only when color/surface changes)
    public Color CachedCapColor;
    public Color CachedSurfaceColor;
    public Color CachedFillColor;
    public Color CachedHighlightColor;
    public bool HasCachedFills;

    // Cached cubic Bezier S-curve leader path (rebuilt only when geometry actually moves)
    private VectorPath? _leaderPath;
    private float _leaderX0 = float.NaN;
    private float _leaderX1;
    private float _leaderTop;
    private float _leaderDepth;

    public VectorPath GetLeaderPath(float x0, float x1, float top, float depth)
    {
        if (_leaderPath is null
            || MathF.Abs(x0 - _leaderX0) > 0.05f
            || MathF.Abs(x1 - _leaderX1) > 0.05f
            || MathF.Abs(top - _leaderTop) > 0.05f
            || MathF.Abs(depth - _leaderDepth) > 0.05f)
        {
            _leaderX0 = x0;
            _leaderX1 = x1;
            _leaderTop = top;
            _leaderDepth = depth;
            float mid = top + depth * 0.5f;
            var pb = new PathBuilder();
            pb.MoveTo(x0, top);
            pb.CubicTo(new Point(x0, mid), new Point(x1, mid), new Point(x1, top + depth));
            _leaderPath = pb.ToPath();
        }
        return _leaderPath;
    }

    public void ResolveFills(Color capColor, Color surface, out Color fill, out Color highlight)
    {
        if (!HasCachedFills || CachedCapColor != capColor || CachedSurfaceColor != surface)
        {
            CachedCapColor = capColor;
            CachedSurfaceColor = surface;
            CachedFillColor = SplitBarColors.Mix(capColor, surface, SplitBarTokens.FillMix);
            CachedHighlightColor = SplitBarColors.Mix(capColor, surface, SplitBarTokens.HighlightFillMix);
            HasCachedFills = true;
        }
        fill = CachedFillColor;
        highlight = CachedHighlightColor;
    }

    public void ResetMeasures()
    {
        NameWidth = double.NaN;
        LaneWidth = double.NaN;
        MeasuredLabel = null;
    }
}
