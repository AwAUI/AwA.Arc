using System;
using AwAUI.UI;

namespace AwA.Arc.Motion;

/// <summary>
/// Velocity-preserving spring-animated scalar value driven by AwAUI's <see cref="UIClock"/>.
/// Reading <see cref="Value"/> inside a component's <c>Build()</c> subscribes to updates.
/// </summary>
public sealed class MotionValue : IDisposable
{
    private static readonly TimeSpan FrameStep = TimeSpan.FromMilliseconds(16);
    private State<double>? _value;
    private Action? _stepAction;
    private double _current;
    private double _velocity;
    private double _target;
    private double _x0;
    private double _w0;
    private double _zetaW0;
    private double _omega;
    private double _bCoef;
    private byte _regime; // 0 = critical, 1 = underdamped, 2 = overdamped
    private TimeSpan _startTime;
    private UIClock? _clock;
    private IDisposable? _scheduled;
    private Action? _onSettled;
    private Action<double>? _onUpdate;
    private bool _running;

    public MotionValue(double initial = 0)
    {
        _current = initial;
        _target = initial;
    }

    /// <summary>
    /// Optional zero-allocation imperative callback invoked on <see cref="Jump"/> and every animation frame.
    /// When consumers use <see cref="Peek"/> and <see cref="OnUpdate"/> without reading <see cref="Value"/>,
    /// the spring runs with zero VDOM rebuilds.
    /// </summary>
    public Action<double>? OnUpdate
    {
        get => _onUpdate;
        set => _onUpdate = value;
    }

    private State<double> EnsureState() => _value ??= new State<double>(_current);

    /// <summary>Current animated value (reactive).</summary>
    public double Value => EnsureState().Value;

    /// <summary>Current value without subscribing.</summary>
    public double Peek() => _value is not null ? _value.Peek() : _current;

    /// <summary>Current velocity (units/sec).</summary>
    public double Velocity => _velocity;

    /// <summary>Target value the spring is moving toward.</summary>
    public double Target => _target;

    /// <summary>True while a spring animation is active.</summary>
    public bool IsAnimating => _running;

    /// <summary>Immediately snaps to <paramref name="value"/> and cancels any running spring.</summary>
    public void Jump(double value)
    {
        Stop();
        _target = value;
        _current = value;
        _velocity = 0;
        if (_value is not null)
        {
            _value.Value = value;
        }
        _onUpdate?.Invoke(value);
    }

    /// <summary>Animates toward <paramref name="target"/> using <paramref name="spring"/>, preserving current velocity.</summary>
    public void AnimateTo(UIClock? clock, double target, ArcSpring spring = ArcSpring.Smooth, double? initialVelocity = null, Action? onSettled = null)
        => AnimateTo(clock, target, ArcMotionPresets.Get(spring), initialVelocity, onSettled);

    /// <summary>Animates toward <paramref name="target"/> using <paramref name="spring"/>.</summary>
    public void AnimateTo(UIClock? clock, double target, SpringSpec spring, double? initialVelocity = null, Action? onSettled = null)
    {
        var motion = ArcThemeManager.Peek().MotionLevel;
        if (clock is null || motion != ArcMotionLevel.Full)
        {
            Jump(target);
            onSettled?.Invoke();
            return;
        }

        double current = Peek();
        double vel = initialVelocity ?? _velocity;
        if (Math.Abs(current - target) < 1e-4 && Math.Abs(vel) < 1e-3)
        {
            Jump(target);
            onSettled?.Invoke();
            return;
        }

        Stop();
        _clock = clock;
        _target = target;
        _x0 = current - target;
        double w0 = spring.NaturalFrequency;
        double zeta = spring.DampingRatio;
        _w0 = w0;
        _zetaW0 = zeta * w0;
        if (Math.Abs(zeta - 1) < 1e-6)
        {
            _regime = 0;
            _omega = 0;
            _bCoef = vel + w0 * _x0;
        }
        else if (zeta < 1)
        {
            _regime = 1;
            _omega = w0 * Math.Sqrt(1 - zeta * zeta);
            _bCoef = (vel + _zetaW0 * _x0) / _omega;
        }
        else
        {
            _regime = 2;
            _omega = w0 * Math.Sqrt(zeta * zeta - 1);
            _bCoef = (vel + _zetaW0 * _x0) / _omega;
        }
        _startTime = clock.Now;
        _onSettled = onSettled;
        _running = true;
        ScheduleNext();
    }

    public void Stop()
    {
        _running = false;
        _onSettled = null;
        _clock = null;
        _scheduled?.Dispose();
        _scheduled = null;
    }

    public void Dispose()
    {
        Stop();
        _onUpdate = null;
    }

    private void ScheduleNext()
    {
        if (!_running || _clock is null) return;
        _stepAction ??= Step;
        _scheduled = _clock.Schedule(FrameStep, _stepAction);
    }

    private void Step()
    {
        _scheduled = null;
        if (!_running || _clock is null) return;

        double elapsed = (_clock.Now - _startTime).TotalSeconds;
        double dx, v;
        if (_regime == 0)
        {
            double e = Math.Exp(-_w0 * elapsed);
            double inner = _x0 + _bCoef * elapsed;
            dx = e * inner;
            v = e * (_bCoef - _w0 * inner);
        }
        else if (_regime == 1)
        {
            double e = Math.Exp(-_zetaW0 * elapsed);
            var (sin, cos) = Math.SinCos(_omega * elapsed);
            dx = e * (_x0 * cos + _bCoef * sin);
            v = e * ((_bCoef * _omega - _zetaW0 * _x0) * cos - (_x0 * _omega + _zetaW0 * _bCoef) * sin);
        }
        else
        {
            double e = Math.Exp(-_zetaW0 * elapsed);
            double cosh = Math.Cosh(_omega * elapsed);
            double sinh = Math.Sinh(_omega * elapsed);
            dx = e * (_x0 * cosh + _bCoef * sinh);
            v = e * ((_bCoef * _omega - _zetaW0 * _x0) * cosh + (_x0 * _omega - _zetaW0 * _bCoef) * sinh);
        }

        double next = _target + dx;
        _velocity = v;

        double span = Math.Abs(_x0);
        double posEps = Math.Max(0.002, span * 0.0005);
        double velEps = Math.Max(0.01, span * 0.005);
        if ((Math.Abs(dx) < posEps && Math.Abs(v) < velEps) || elapsed > 8.0)
        {
            var settled = _onSettled;
            _running = false;
            _onSettled = null;
            _clock = null;
            _velocity = 0;
            _current = _target;
            if (_value is not null) _value.Value = _target;
            _onUpdate?.Invoke(_target);
            settled?.Invoke();
            return;
        }

        _current = next;
        if (_value is not null) _value.Value = next;
        _onUpdate?.Invoke(next);
        ScheduleNext();
    }
}
