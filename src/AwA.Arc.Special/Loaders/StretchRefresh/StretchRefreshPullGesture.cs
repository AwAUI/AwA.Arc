using System;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>What a pointer move did to a <see cref="StretchRefreshPullGesture"/>.</summary>
internal enum StretchRefreshPullStep
{
    /// <summary>Nothing to do: still under the slop, or the gesture is not a pull.</summary>
    None,

    /// <summary>The pull began with this move (capture the pointer).</summary>
    Started,

    /// <summary>The pull moved.</summary>
    Moved,

    /// <summary>The gesture turned out not to be a pull (leave it to the scroller).</summary>
    Rejected,
}

/// <summary>
/// The pointer and wheel side of a pull, without any UI (1:1 port of official TKCode.Arc StretchRefreshPullGesture):
/// - Raw distance is vertical difference from press origin (no slop subtracted, no axis lock), clamped at 0.
/// - Mouse/pen pull starts only if feed is at top when crossing slop (&gt; 4 px); touch pull only if at top on press,
///   and upward movement &lt; -4 px rejects touch pull.
/// - Wheel pulls only at top, only upwards; each event accumulates distance and ends after <see cref="StretchRefreshMath.WheelIdle"/>.
/// </summary>
internal sealed class StretchRefreshPullGesture
{
    private Point _origin;
    private double _base;
    private bool _touch;
    private bool _pressed;
    private bool _rejected;
    private bool _wheeling;
    private TimeSpan _lastWheel;

    /// <summary>True while a pointer pull is in progress (after the slop).</summary>
    public bool IsPointerPulling { get; private set; }

    /// <summary>True while a wheel pull is in progress.</summary>
    public bool IsWheelPulling => _wheeling;

    /// <summary>True while a pointer is down and tracked (pending or pulling).</summary>
    public bool IsPressed => _pressed;

    /// <summary>The raw pull distance (before resistance), 0 or more.</summary>
    public double Distance { get; private set; }

    public void Press(Point position, bool touch, bool atTop, double from = 0)
    {
        _origin = position;
        _touch = touch;
        _pressed = true;
        _rejected = touch && !atTop;
        _base = Math.Max(0, from);
        IsPointerPulling = false;
        Distance = 0;
    }

    public StretchRefreshPullStep Move(Point position, Func<bool> atTop)
    {
        if (!_pressed || _rejected)
        {
            return StretchRefreshPullStep.None;
        }
        double d = position.Y - _origin.Y;
        if (!IsPointerPulling)
        {
            if (_touch && d < -StretchRefreshMath.StartSlop)
            {
                _rejected = true;
                return StretchRefreshPullStep.Rejected;
            }
            if (d <= StretchRefreshMath.StartSlop)
            {
                return StretchRefreshPullStep.None;
            }
            if (!atTop())
            {
                _rejected = true;
                return StretchRefreshPullStep.Rejected;
            }
            IsPointerPulling = true;
            Distance = Math.Max(0, _base + d);
            return StretchRefreshPullStep.Started;
        }
        Distance = Math.Max(0, _base + d);
        return StretchRefreshPullStep.Moved;
    }

    public bool Release()
    {
        bool was = IsPointerPulling;
        _pressed = false;
        _rejected = false;
        IsPointerPulling = false;
        if (was && !_wheeling)
        {
            Distance = 0;
        }
        return was;
    }

    public bool Wheel(double pixels, bool atTop, TimeSpan now, double from = 0)
    {
        if (IsPointerPulling)
        {
            return false;
        }
        if (!_wheeling)
        {
            if (!atTop || pixels <= 0)
            {
                return false;
            }
            _wheeling = true;
            Distance = Math.Max(0, from);
        }
        Distance = Math.Max(0, Distance + pixels);
        _lastWheel = now;
        return true;
    }

    public bool IsWheelIdle(TimeSpan now) => _wheeling && now - _lastWheel >= StretchRefreshMath.WheelIdle;

    public bool EndWheel()
    {
        bool was = _wheeling;
        _wheeling = false;
        if (was)
        {
            Distance = 0;
        }
        return was;
    }

    public void Reset()
    {
        _pressed = false;
        _rejected = false;
        _wheeling = false;
        IsPointerPulling = false;
        Distance = 0;
    }
}
