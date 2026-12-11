using System;
using AwA.Arc.Motion;
using AwAUI.UI;

namespace AwA.Arc.Pro;

/// <summary>
/// Zero-DOM-rebuild analytic spring driver backed by AwAUI's <see cref="UIClock"/>.
/// Calls <c>onFrame(value)</c> directly so consumers can update element styles via <c>SetStyleOverride</c>
/// or scroll offsets via <see cref="ScrollController.JumpTo(double, double)"/> with zero component rebuilds.
/// </summary>
internal sealed class EmojiSpringDriver : IDisposable
{
    private static readonly TimeSpan FrameStep = TimeSpan.FromMilliseconds(16);

    private readonly Action<double> _onFrame;
    private readonly Action _stepAction;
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
    private bool _running;

    public EmojiSpringDriver(Action<double> onFrame, double initial = 0)
    {
        _onFrame = onFrame;
        _stepAction = Step;
        _current = initial;
        _target = initial;
    }

    public double Current => _current;
    public double Target => _target;
    public bool IsAnimating => _running;

    public void Jump(double value, bool notify = true)
    {
        Stop();
        _current = value;
        _target = value;
        _velocity = 0;
        if (notify)
        {
            _onFrame(value);
        }
    }

    public void AnimateTo(UIClock? clock, double target, ArcSpring spring, Action? onSettled = null)
    {
        var motion = ArcThemeManager.Peek().MotionLevel;
        if (clock is null || motion != ArcMotionLevel.Full)
        {
            Jump(target, notify: true);
            onSettled?.Invoke();
            return;
        }

        if (Math.Abs(_current - target) < 0.05 && Math.Abs(_velocity) < 0.1)
        {
            Jump(target, notify: true);
            onSettled?.Invoke();
            return;
        }

        double vel = _velocity;
        Stop();
        var spec = ArcMotionPresets.Get(spring);
        _clock = clock;
        _target = target;
        _x0 = _current - target;
        double w0 = spec.NaturalFrequency;
        double zeta = spec.DampingRatio;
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
        _scheduled = clock.Schedule(FrameStep, _stepAction);
    }

    public void Stop()
    {
        _running = false;
        _onSettled = null;
        _clock = null;
        _scheduled?.Dispose();
        _scheduled = null;
    }

    public void Dispose() => Stop();

    private void Step()
    {
        _scheduled = null;
        if (!_running || _clock is null)
        {
            return;
        }

        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            var settled = _onSettled;
            Jump(_target, notify: true);
            settled?.Invoke();
            return;
        }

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

        if ((Math.Abs(dx) < 0.08 && Math.Abs(v) < 0.5) || elapsed > 6.0)
        {
            var settled = _onSettled;
            _running = false;
            _onSettled = null;
            _clock = null;
            _velocity = 0;
            _current = _target;
            _onFrame(_target);
            settled?.Invoke();
            return;
        }

        _current = next;
        _onFrame(next);
        if (_running && _clock is not null)
        {
            _scheduled = _clock.Schedule(FrameStep, _stepAction);
        }
    }
}
