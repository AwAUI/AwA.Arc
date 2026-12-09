using System;
using AwA.Arc.Motion;

namespace AwA.Arc.Special;

/// <summary>The part of a <see cref="WindowRange"/> a pointer or key acts on.</summary>
internal enum WindowRangePart
{
    None,
    Start,
    Window,
    End,
}

/// <summary>What the window is currently doing (matches Arc's <c>data-mode</c>).</summary>
internal enum WindowRangeMode
{
    Idle,
    Pan,
    Glide,
    Start,
    End,
    Coast,
}

/// <summary>
/// Geometry, physics, and motion constants for <see cref="WindowRange"/>.
/// Mirrors <c>TKCode.Arc.Special/Sliders/WindowRange/WindowRangeToken.cs</c> and <c>WindowRange.cs</c> 1:1.
/// </summary>
internal static class WindowRangeTokens
{
    /// <summary>Internal domain coordinates are kept in thousandths so springs settle sub-pixel.</summary>
    public const double Units = 1000.0;

    // Official TKCode.Arc springs fitted from Arc per-frame samples
    public static readonly SpringSpec GlideSpring = SpringSpec.FromPhysical(273, 30.5);
    public static readonly SpringSpec SnapSpring = SpringSpec.FromPhysical(565, 43.5);
    public static readonly SpringSpec PressSpring = SpringSpec.FromPhysical(765, 43.5);
    public static readonly SpringSpec MorphSpring = SpringSpec.FromPhysical(190, 25);
    public static readonly SpringSpec RollSpring = SpringSpec.FromPhysical(708, 53.7);

    // Motion & gesture constants
    public const double FlickHorizon = 0.2;
    public const double EdgeStretch = 10.0;
    public const double PanStretch = 18.0;
    public const double NudgeSpeed = 237.0;
    public const double PanGripScale = 1.12;
    public const double EdgeGripScale = 1.4;
    public const double PulsePeriod = 2.4;
    public const double PulseGrow = 0.7;
    public const double PulseScale = 3.2;
    public const double PulseStartOpacity = 0.4;
    public const double RollDistance = 0.72;

    // Geometry constants (WindowRangeToken.cs + WindowRangePlot.cs)
    public const float EdgeWidth = 12f;
    public const float EdgeRadius = 9f;
    public const float BandThickness = 2f;
    public const float GripWidth = 2.5f;
    public const float GripHeight = 16f;
    public const float GripOpacity = 0.85f;
    public const float ChartTopInset = 10f;
    public const float ChartBottomInset = 2f;
    public const float LineThickness = 1.75f;
    public const float MutedOpacity = 0.32f;
    public const float AreaOpacity = 0.14f;
    public const float MutedAreaOpacity = 0.10f;
    public const float TintOpacity = 0.06f;
    public const float DotDiameter = 8f;
    public const float PlotCornerRadius = 12f;
    public const float ReadoutFontSize = 13f;
    public const float ReadoutLineHeight = 18.2f;
    public const float ReadoutGap = 12f;
    public const float TickFontSize = 12f;
    public const float TickLineHeight = 16f;
    public const float RowGap = 8f;
    public const float DisabledOpacity = 0.5f;
    public const double EdgeReachOutside = 14.0;
    public const double EdgeReachInside = 2.0;
    public const float RingOffset = 3f;
    public const float RingThickness = 2f;
    public const float MinChartHeight = 64f;
    public const float MaxChartHeight = 240f;
    public const float DefaultChartHeight = 112f;
}

/// <summary>
/// Zero-allocation, velocity-preserving closed-form damped harmonic oscillator driven by a component frame clock.
/// Never triggers DOM rebuilds.
/// </summary>
internal struct WindowRangeSpring
{
    private double _value;
    private double _velocity;
    private double _target;
    private double _x0;
    private double _v0;
    private double _elapsed;
    private SpringSpec _spec;
    private bool _running;

    public WindowRangeSpring(double initial)
    {
        _value = initial;
        _target = initial;
        _velocity = 0.0;
        _x0 = 0.0;
        _v0 = 0.0;
        _elapsed = 0.0;
        _spec = WindowRangeTokens.GlideSpring;
        _running = false;
    }

    public readonly double Value => _value;
    public readonly double Target => _target;
    public readonly double Velocity => _velocity;
    public readonly bool IsRunning => _running;

    public void Jump(double value)
    {
        _value = value;
        _target = value;
        _velocity = 0.0;
        _x0 = 0.0;
        _v0 = 0.0;
        _elapsed = 0.0;
        _running = false;
    }

    public void AnimateTo(double target, in SpringSpec spec, bool canAnimate, double? initialVelocity = null)
    {
        if (!canAnimate)
        {
            Jump(target);
            return;
        }

        double vel = initialVelocity ?? _velocity;
        double dx = _value - target;
        if (Math.Abs(dx) < 1e-4 && Math.Abs(vel) < 1e-3)
        {
            Jump(target);
            return;
        }

        _target = target;
        _spec = spec;
        _x0 = dx;
        _v0 = vel;
        _elapsed = 0.0;
        _velocity = vel;
        _running = true;
    }

    /// <summary>Advances the spring by <paramref name="dtSeconds"/>. Returns true if still running.</summary>
    public bool Step(double dtSeconds, double restDelta = 0.002, double restSpeed = 0.01)
    {
        if (!_running)
        {
            return false;
        }

        _elapsed += dtSeconds;
        var (dx, v) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
        if ((Math.Abs(dx) < restDelta && Math.Abs(v) < restSpeed) || _elapsed > 8.0)
        {
            _value = _target;
            _velocity = 0.0;
            _running = false;
            return false;
        }

        _value = _target + dx;
        _velocity = v;
        return true;
    }
}

/// <summary>
/// Zero-allocation 1D pointer velocity estimator using recency-weighted least squares over a sliding window.
/// Mirrors <c>TKCode.Arc.Core/Gestures/VelocityTracker.cs</c> 1:1.
/// </summary>
internal sealed class WindowRangeVelocityTracker
{
    private const int Capacity = 24;
    private const double WindowSeconds = 0.100;
    private const double StaleAfterSeconds = 0.060;

    private readonly double[] _t = new double[Capacity];
    private readonly double[] _x = new double[Capacity];
    private int _head;
    private int _count;

    public void Reset()
    {
        _head = 0;
        _count = 0;
    }

    public void AddSample(double value, TimeSpan time)
    {
        double t = time.TotalSeconds;
        if (_count > 0)
        {
            int last = (_head - 1 + Capacity) % Capacity;
            if (t < _t[last])
            {
                Reset();
            }
            else if (t == _t[last])
            {
                _x[last] = value;
                return;
            }
        }

        _t[_head] = t;
        _x[_head] = value;
        _head = (_head + 1) % Capacity;
        if (_count < Capacity)
        {
            _count++;
        }
    }

    /// <summary>Velocity in px/s at <paramref name="now"/>; 0 when stale or fewer than 2 samples.</summary>
    public double GetVelocity(TimeSpan now)
    {
        if (_count < 2)
        {
            return 0.0;
        }

        int newest = (_head - 1 + Capacity) % Capacity;
        double tNewest = _t[newest];
        if (now.TotalSeconds - tNewest > StaleAfterSeconds)
        {
            return 0.0;
        }

        double sw = 0.0, st = 0.0, sx = 0.0, stt = 0.0, stx = 0.0;
        int used = 0;
        for (int i = 0; i < _count; i++)
        {
            int index = (newest - i + Capacity) % Capacity;
            double age = tNewest - _t[index];
            if (age > WindowSeconds)
            {
                break;
            }

            double w = 2.0 - age / WindowSeconds;
            double t = -age;
            sw += w;
            st += w * t;
            sx += w * _x[index];
            stt += w * t * t;
            stx += w * t * _x[index];
            used++;
        }

        if (used < 2)
        {
            return 0.0;
        }

        double denom = sw * stt - st * st;
        if (denom <= 1e-12)
        {
            return 0.0;
        }

        return (sw * stx - st * sx) / denom;
    }
}
