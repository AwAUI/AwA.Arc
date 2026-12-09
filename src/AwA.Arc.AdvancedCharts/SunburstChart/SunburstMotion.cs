using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Motion specifications matching TKCode.Arc's <c>SunburstStage</c>, <c>ChartsBMath.Physical</c>,
/// <c>ChartsBTooltip</c>, and <c>RollingDigits</c>.
/// </summary>
internal static class SunburstMotionSpecs
{
    public const double MaxFrameDt = 0.05;
    public static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>First-view ring opening spring: <c>ChartsBMath.Physical(0.9, 0)</c>.</summary>
    public static readonly SpringSpec RevealSpring = Physical(0.9, 0.0);

    /// <summary>Zoom and data-morph shared spring: <c>ChartsBMath.Physical(0.62, 0)</c>.</summary>
    public static readonly SpringSpec ZoomSpring = Physical(0.62, 0.0);

    /// <summary>Floating tooltip glide spring: <see cref="ArcMotionPresets.Snappy"/>.</summary>
    public static readonly SpringSpec TooltipFollowSpring = ArcMotionPresets.Snappy;

    /// <summary>Fast tween duration for dimming, label fade-in, and tooltip presence (160 ms).</summary>
    public const double FastTweenSeconds = 0.160;

    /// <summary>Instant exit tween duration for fading arc labels out as a zoom begins (80 ms).</summary>
    public const double InstantTweenSeconds = 0.080;

    /// <summary>Odometer digit roll duration (240 ms Standard easing).</summary>
    public const double DigitRollSeconds = 0.240;

    /// <summary>Morph spring for entering/leaving odometer digit columns.</summary>
    public static readonly SpringSpec DigitPresenceSpring = Physical(0.32, 0.0);

    /// <summary>Exact TKCode.Arc <c>ChartsBMath.Physical(visualDuration, bounce)</c> formula.</summary>
    public static SpringSpec Physical(double visualDuration, double bounce)
    {
        double root = 2.0 * Math.PI / (visualDuration * 1.2);
        return new SpringSpec(root * root, 2.0 * (1.0 - bounce) * root);
    }

    /// <summary>Standard Arc cubic-bezier ease-out approximation (<c>cubic-bezier(0.2, 0, 0, 1)</c>).</summary>
    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Fast exit easing curve (<c>ArcEasings.Exit</c>).</summary>
    public static double EaseExit(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return t * t;
    }
}

/// <summary>
/// 1:1 port of TKCode.Arc's <c>ChartSpringArray</c>: runs all <c>5 * N</c> radial partition coordinates on one
/// closed-form damped harmonic spring, evaluating the two linear basis solutions ONCE per frame so every frame
/// allocates nothing and mid-flight zoom interruptions preserve every arc's velocity.
/// </summary>
internal sealed class SunburstSpringArray
{
    private double[] _position = [];
    private double[] _velocity = [];
    private double[] _target = [];
    private double[] _start = [];
    private double[] _startVelocity = [];
    private SpringSpec _spec = SunburstMotionSpecs.ZoomSpring;
    private double _elapsed;
    private double _restDelta = 0.0005;
    private bool _animating;

    public event Action? Settled;

    public int Length { get; private set; }
    public bool IsAnimating => _animating;
    public ReadOnlySpan<double> Values => _position.AsSpan(0, Length);
    public ReadOnlyMemory<double> ValuesMemory => _position.AsMemory(0, Length);
    public ReadOnlySpan<double> Velocities => _velocity.AsSpan(0, Length);

    public delegate void RemapAction(
        ReadOnlySpan<double> oldValues,
        ReadOnlySpan<double> oldVelocities,
        Span<double> values,
        Span<double> velocities);

    public void Reshape(int length, RemapAction remap)
    {
        var position = length == 0 ? [] : new double[length];
        var velocity = length == 0 ? [] : new double[length];
        remap(_position.AsSpan(0, Length), _velocity.AsSpan(0, Length), position, velocity);
        _position = position;
        _velocity = velocity;
        _target = length == 0 ? [] : new double[length];
        _start = length == 0 ? [] : new double[length];
        _startVelocity = length == 0 ? [] : new double[length];
        if (length > 0)
        {
            Array.Copy(position, _target, length);
        }
        Length = length;
        _animating = false;
    }

    public void Jump(ReadOnlySpan<double> values)
    {
        EnsureLength(values.Length);
        values.CopyTo(_position);
        values.CopyTo(_target);
        Array.Clear(_velocity);
        _animating = false;
    }

    public void AnimateTo(ReadOnlySpan<double> target, SpringSpec spec)
    {
        EnsureLength(target.Length);
        target.CopyTo(_target);
        _position.AsSpan(0, Length).CopyTo(_start);
        _velocity.AsSpan(0, Length).CopyTo(_startVelocity);

        double largest = 0.0;
        for (int i = 0; i < Length; i++)
        {
            double delta = Math.Abs(_start[i] - _target[i]);
            if (delta > largest) largest = delta;
        }

        if (largest < 1e-12 && !HasVelocity())
        {
            Jump(target);
            Settled?.Invoke();
            return;
        }

        _restDelta = Math.Max(largest, 1e-9) * 0.0005;
        _spec = spec;
        _elapsed = 0.0;
        _animating = true;
    }

    public bool Step(double dt)
    {
        if (!_animating)
        {
            return false;
        }
        _elapsed += dt;
        // Closed-form linearity in (x0, v0): evaluate basis solutions once, combine across all 5*N slots.
        var (a1, c1) = SpringSolver.Evaluate(_spec, 1.0, 0.0, _elapsed);
        var (a2, c2) = SpringSolver.Evaluate(_spec, 0.0, 1.0, _elapsed);

        bool atRest = true;
        double speedLimit = _restDelta * 2.0 / 0.016;
        for (int i = 0; i < Length; i++)
        {
            double x0 = _start[i] - _target[i];
            double v0 = _startVelocity[i];
            double x = a1 * x0 + a2 * v0;
            double v = c1 * x0 + c2 * v0;
            _position[i] = _target[i] + x;
            _velocity[i] = v;
            if (Math.Abs(x) > _restDelta || Math.Abs(v) > speedLimit)
            {
                atRest = false;
            }
        }

        if (atRest)
        {
            _target.AsSpan(0, Length).CopyTo(_position);
            Array.Clear(_velocity);
            _animating = false;
            Settled?.Invoke();
            return false;
        }

        return true;
    }

    private bool HasVelocity()
    {
        for (int i = 0; i < Length; i++)
        {
            if (Math.Abs(_velocity[i]) > 1e-9)
            {
                return true;
            }
        }
        return false;
    }

    private void EnsureLength(int length)
    {
        if (length == Length)
        {
            return;
        }
        Reshape(length, static (_, _, values, _) => values.Clear());
    }
}

/// <summary>Smooth scalar tween for dimming, label fade, reveal fade, and tooltip presence.</summary>
internal struct SunburstEaseTween
{
    public double Value;
    public double From;
    public double Target;
    public double Elapsed;
    public double Duration;
    public bool UseExitCurve;
    public bool IsAnimating;

    public SunburstEaseTween(double initial)
    {
        Value = initial;
        From = initial;
        Target = initial;
        Elapsed = 0.0;
        Duration = SunburstMotionSpecs.FastTweenSeconds;
        UseExitCurve = false;
        IsAnimating = false;
    }

    public void Jump(double value)
    {
        Value = value;
        From = value;
        Target = value;
        Elapsed = Duration;
        IsAnimating = false;
    }

    public void AnimateTo(double target, double durationSeconds = SunburstMotionSpecs.FastTweenSeconds, bool exitCurve = false)
    {
        if (Math.Abs(Target - target) <= 1e-6 && (IsAnimating || Math.Abs(Value - target) <= 1e-6))
        {
            return;
        }
        From = Value;
        Target = target;
        Elapsed = 0.0;
        Duration = Math.Max(0.001, durationSeconds);
        UseExitCurve = exitCurve;
        IsAnimating = Math.Abs(Value - Target) > 1e-5;
        if (!IsAnimating)
        {
            Value = Target;
        }
    }

    public bool Step(double dt)
    {
        if (!IsAnimating)
        {
            return false;
        }
        Elapsed += dt;
        if (Elapsed >= Duration)
        {
            Value = Target;
            IsAnimating = false;
            return false;
        }
        double t = Math.Clamp(Elapsed / Duration, 0.0, 1.0);
        double eased = UseExitCurve ? SunburstMotionSpecs.EaseExit(t) : SunburstMotionSpecs.EaseStandard(t);
        Value = From + (Target - From) * eased;
        return true;
    }
}

/// <summary>2D analytical spring for the gliding floating tooltip.</summary>
internal struct SunburstPointSpring
{
    public double X;
    public double Y;
    public double Vx;
    public double Vy;
    public double TargetX;
    public double TargetY;
    public bool IsAnimating;

    public Point Value => new((float)X, (float)Y);
    public Point Target => new((float)TargetX, (float)TargetY);

    public void Jump(Point pt)
    {
        X = TargetX = pt.X;
        Y = TargetY = pt.Y;
        Vx = Vy = 0.0;
        IsAnimating = false;
    }

    public void AnimateTo(Point pt)
    {
        TargetX = pt.X;
        TargetY = pt.Y;
        IsAnimating = Math.Abs(X - TargetX) > 0.15 || Math.Abs(Y - TargetY) > 0.15
            || Math.Abs(Vx) > 0.5 || Math.Abs(Vy) > 0.5;
    }

    public bool Step(in SpringSpec spec, double dt)
    {
        if (!IsAnimating)
        {
            return false;
        }

        var (dx, nvx) = SpringSolver.Evaluate(spec, X - TargetX, Vx, dt);
        var (dy, nvy) = SpringSolver.Evaluate(spec, Y - TargetY, Vy, dt);
        X = TargetX + dx;
        Y = TargetY + dy;
        Vx = nvx;
        Vy = nvy;

        if (Math.Abs(dx) <= 0.15 && Math.Abs(dy) <= 0.15 && Math.Abs(nvx) <= 0.5 && Math.Abs(nvy) <= 0.5)
        {
            X = TargetX;
            Y = TargetY;
            Vx = Vy = 0.0;
            IsAnimating = false;
            return false;
        }

        return true;
    }
}

/// <summary>
/// Zero-DOM-rebuild rolling digit odometer matching TKCode.Arc's <c>RollingDigits</c>:
/// splits the centre total via <see cref="SunburstLayout.TryParseNumber"/> so prefix and suffix stay still
/// while every numeric digit rolls smoothly vertically inside a clipped line box.
/// </summary>
internal sealed class SunburstRollingDigits
{
    public sealed class Column
    {
        public bool IsDigit;
        public char Glyph;
        public double Pos;
        public double FromPos;
        public double TargetPos;
        public double RollElapsed;
        public bool Rolling;
    }

    private readonly List<Column> _columns = new();
    private string _prefix = string.Empty;
    private string _suffix = string.Empty;
    private string _formattedNumber = string.Empty;
    private string _rawText = string.Empty;
    private bool _hasNumber;
    private double _lastValue;
    private bool _hasLastValue;

    public bool HasNumber => _hasNumber;
    public string Prefix => _prefix;
    public string Suffix => _suffix;
    public string RawText => _rawText;
    public IReadOnlyList<Column> Columns => _columns;

    public bool IsAnimating
    {
        get
        {
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].Rolling)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public void SetText(string formatted, bool animate)
    {
        if (string.Equals(_rawText, formatted, StringComparison.Ordinal))
        {
            return;
        }
        _rawText = formatted;

        if (!SunburstLayout.TryParseNumber(formatted, out string prefix, out double value, out int decimals, out bool grouped, out string suffix))
        {
            _hasNumber = false;
            _prefix = string.Empty;
            _suffix = string.Empty;
            _formattedNumber = string.Empty;
            _columns.Clear();
            _hasLastValue = false;
            return;
        }

        _hasNumber = true;
        _prefix = prefix;
        _suffix = suffix;

        string format = (grouped ? "#,0" : "0") + (decimals > 0 ? "." + new string('0', decimals) : string.Empty);
        string numText = value.ToString(format, CultureInfo.InvariantCulture);
        _formattedNumber = numText;

        int direction = _hasLastValue ? (value >= _lastValue ? 1 : -1) : 1;
        bool shouldRoll = animate && _hasLastValue && Math.Abs(value - _lastValue) > 1e-12;
        _lastValue = value;
        _hasLastValue = true;

        // Match right-to-left (least significant digit stays aligned across digit count changes)
        var oldDigits = new List<double>();
        for (int i = _columns.Count - 1; i >= 0; i--)
        {
            if (_columns[i].IsDigit)
            {
                oldDigits.Add(_columns[i].Pos);
            }
        }

        _columns.Clear();
        int newDigitCount = 0;
        for (int i = 0; i < numText.Length; i++)
        {
            if (char.IsAsciiDigit(numText[i])) newDigitCount++;
        }

        int digitFromRight = newDigitCount - 1;
        for (int i = 0; i < numText.Length; i++)
        {
            char ch = numText[i];
            if (char.IsAsciiDigit(ch))
            {
                int targetDigit = ch - '0';
                double fromPos = targetDigit;
                if (shouldRoll)
                {
                    if (digitFromRight < oldDigits.Count)
                    {
                        double prev = oldDigits[digitFromRight];
                        double prevMod = ((prev % 10.0) + 10.0) % 10.0;
                        double delta = targetDigit - prevMod;
                        if (direction > 0 && delta < -0.01) delta += 10.0;
                        else if (direction < 0 && delta > 0.01) delta -= 10.0;
                        fromPos = prev;
                        _columns.Add(new Column
                        {
                            IsDigit = true,
                            Glyph = ch,
                            Pos = fromPos,
                            FromPos = fromPos,
                            TargetPos = fromPos + delta,
                            RollElapsed = 0.0,
                            Rolling = Math.Abs(delta) > 1e-4,
                        });
                        digitFromRight--;
                        continue;
                    }
                    else
                    {
                        // New leading digit rolls up from 0
                        fromPos = 0.0;
                        _columns.Add(new Column
                        {
                            IsDigit = true,
                            Glyph = ch,
                            Pos = fromPos,
                            FromPos = fromPos,
                            TargetPos = targetDigit,
                            RollElapsed = 0.0,
                            Rolling = targetDigit != 0,
                        });
                        digitFromRight--;
                        continue;
                    }
                }

                _columns.Add(new Column
                {
                    IsDigit = true,
                    Glyph = ch,
                    Pos = targetDigit,
                    FromPos = targetDigit,
                    TargetPos = targetDigit,
                    RollElapsed = 0.0,
                    Rolling = false,
                });
                digitFromRight--;
            }
            else
            {
                _columns.Add(new Column
                {
                    IsDigit = false,
                    Glyph = ch,
                });
            }
        }
    }

    public void ArmInitialRoll()
    {
        if (!_hasNumber)
        {
            return;
        }
        for (int i = 0; i < _columns.Count; i++)
        {
            var col = _columns[i];
            if (!col.IsDigit) continue;
            int targetDigit = col.Glyph - '0';
            if (targetDigit > 0)
            {
                col.FromPos = 0.0;
                col.Pos = 0.0;
                col.TargetPos = targetDigit;
                col.RollElapsed = 0.0;
                col.Rolling = true;
            }
        }
    }

    public void JumpToRest()
    {
        for (int i = 0; i < _columns.Count; i++)
        {
            var col = _columns[i];
            if (!col.IsDigit) continue;
            int targetDigit = col.Glyph - '0';
            col.Pos = col.FromPos = col.TargetPos = targetDigit;
            col.Rolling = false;
        }
    }

    public bool Step(double dt)
    {
        bool moving = false;
        for (int i = 0; i < _columns.Count; i++)
        {
            var col = _columns[i];
            if (!col.Rolling) continue;
            col.RollElapsed += dt;
            if (col.RollElapsed >= SunburstMotionSpecs.DigitRollSeconds)
            {
                int finalDigit = col.Glyph - '0';
                col.Pos = col.FromPos = col.TargetPos = finalDigit;
                col.Rolling = false;
            }
            else
            {
                double t = SunburstMotionSpecs.EaseStandard(col.RollElapsed / SunburstMotionSpecs.DigitRollSeconds);
                col.Pos = col.FromPos + (col.TargetPos - col.FromPos) * t;
                moving = true;
            }
        }
        return moving;
    }
}
