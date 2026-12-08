using System;
using System.Numerics;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>What a pull-to-dismiss input asks the open article to do.</summary>
internal enum CardToArticlePullResult
{
    /// <summary>Nothing to do (the input was not a pull).</summary>
    None,

    /// <summary>The pull distance changed: follow it.</summary>
    Follow,

    /// <summary>Let go short of the threshold: spring back.</summary>
    SnapBack,

    /// <summary>Close the article.</summary>
    Dismiss,
}

/// <summary>
/// Allocation-free recency-weighted least-squares velocity tracker (100ms window, 60ms stale cutoff)
/// matching <c>TKCode.Arc.Gestures.VelocityTracker</c>.
/// </summary>
internal sealed class CardToArticleVelocityTracker
{
    private const int Capacity = 24;
    private readonly double[] _t = new double[Capacity];
    private readonly double[] _y = new double[Capacity];
    private int _head;
    private int _count;

    public TimeSpan Window { get; } = TimeSpan.FromMilliseconds(100);
    public TimeSpan StaleAfter { get; } = TimeSpan.FromMilliseconds(60);

    public void AddSample(double y, TimeSpan time)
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
                _y[last] = y;
                return;
            }
        }
        _t[_head] = t;
        _y[_head] = y;
        _head = (_head + 1) % Capacity;
        if (_count < Capacity)
        {
            _count++;
        }
    }

    public void Reset()
    {
        _head = 0;
        _count = 0;
    }

    /// <summary>Downward velocity in px/s at <paramref name="now"/>; 0 when stale or fewer than 2 samples.</summary>
    public double GetVelocityY(TimeSpan now)
    {
        if (_count < 2)
        {
            return 0.0;
        }
        int newest = (_head - 1 + Capacity) % Capacity;
        double tNewest = _t[newest];
        if (now.TotalSeconds - tNewest > StaleAfter.TotalSeconds)
        {
            return 0.0;
        }
        double window = Window.TotalSeconds;
        double sw = 0.0, st = 0.0, sy = 0.0, stt = 0.0, sty = 0.0;
        int used = 0;
        for (int i = 0; i < _count; i++)
        {
            int index = (newest - i + Capacity) % Capacity;
            double age = tNewest - _t[index];
            if (age > window)
            {
                break;
            }
            double w = 2.0 - age / window;
            double t = -age;
            sw += w;
            st += w * t;
            sy += w * _y[index];
            stt += w * t * t;
            sty += w * t * _y[index];
            used++;
        }
        if (used < 2)
        {
            return 0.0;
        }
        double denominator = sw * stt - st * st;
        if (denominator <= 1e-12)
        {
            return 0.0;
        }
        return (sw * sty - st * sy) / denominator;
    }
}

/// <summary>
/// Pull-to-dismiss state machine of the open article (Arc Card to article, design reference):
/// one distance d (px, down is positive, 0 to 480, no upward rubber band) fed by mouse, touch, or wheel,
/// mapped to lift (translateY = 0.3·d, scale = 1 − d/1500, origin 50% 30% of the viewport).
/// Pure state with explicit timestamps for deterministic headless unit testing.
/// </summary>
internal sealed class CardToArticlePullGesture
{
    public const double MaxDistance = 480.0;
    public const double DismissDistance = 120.0;
    public const double DismissVelocity = 600.0;
    public const double TranslateFactor = 0.3;
    public const double ScaleDivisor = 1500.0;
    public const double WheelFactor = 0.6;

    /// <summary>Touch movement before a pull starts at the top (Arc: 11px did not start, 16px did).</summary>
    public const double TouchSlop = 14.0;

    /// <summary>Lift transform origin as viewport fractions (50% across, 30% down).</summary>
    public const double OriginX = 0.5;
    public const double OriginY = 0.3;

    public static readonly TimeSpan WheelIdle = TimeSpan.FromMilliseconds(150);

    private enum Mode
    {
        Idle,
        MousePull,
        TouchPending,
        TouchScrolling,
        TouchPull,
        Wheel,
        Dismissed,
    }

    private readonly CardToArticleVelocityTracker _velocity = new();
    private Mode _mode;
    private double _origin;
    private double _lastY;
    private TimeSpan _lastWheel;

    /// <summary>Current pull distance (0 to <see cref="MaxDistance"/>).</summary>
    public double Distance { get; private set; }

    /// <summary>True while a pointer or wheel is actively pulling.</summary>
    public bool IsPulling => _mode is Mode.MousePull or Mode.TouchPull or Mode.Wheel;

    /// <summary>True between a pointer press and its release.</summary>
    public bool IsTracking => _mode is Mode.MousePull or Mode.TouchPending or Mode.TouchScrolling or Mode.TouchPull;

    /// <summary>Downward release velocity of the last pointer pull (px/s).</summary>
    public double ReleaseVelocity { get; private set; }

    /// <summary>Maps pull distance to (TranslateY, Scale).</summary>
    public static (double TranslateY, double Scale) Lift(double distance)
    {
        double d = Math.Clamp(distance, 0.0, MaxDistance);
        return (TranslateFactor * d, 1.0 - d / ScaleDivisor);
    }

    /// <summary>Lift transform matrix about <paramref name="origin"/> (viewport pixels).</summary>
    public static Matrix3x2 LiftMatrix(double distance, Point origin)
    {
        var (dy, s) = Lift(distance);
        return Matrix3x2.CreateTranslation(-origin.X, -origin.Y)
             * Matrix3x2.CreateScale((float)s, (float)s)
             * Matrix3x2.CreateTranslation(origin.X, origin.Y + (float)dy);
    }

    public void Reset()
    {
        _mode = Mode.Idle;
        Distance = 0.0;
        ReleaseVelocity = 0.0;
        _velocity.Reset();
    }

    public void Settle() => Distance = 0.0;

    public void PressMouse(double y, TimeSpan time, double current = 0.0)
    {
        if (_mode == Mode.Dismissed)
        {
            return;
        }
        _mode = Mode.MousePull;
        Distance = Math.Clamp(current, 0.0, MaxDistance);
        _origin = y - Distance;
        _lastY = y;
        _velocity.Reset();
        _velocity.AddSample(y, time);
    }

    public void PressTouch(double y, bool atTop, TimeSpan time)
    {
        if (_mode == Mode.Dismissed)
        {
            return;
        }
        _mode = atTop ? Mode.TouchPending : Mode.TouchScrolling;
        _origin = y;
        _lastY = y;
        _velocity.Reset();
        _velocity.AddSample(y, time);
    }

    public CardToArticlePullResult Move(double y, bool atTop, TimeSpan time)
    {
        double previous = _lastY;
        _lastY = y;
        switch (_mode)
        {
            case Mode.MousePull:
            case Mode.TouchPull:
                _velocity.AddSample(y, time);
                Distance = Math.Clamp(y - _origin, 0.0, MaxDistance);
                return CardToArticlePullResult.Follow;
            case Mode.TouchPending:
                if (!atTop)
                {
                    _mode = Mode.TouchScrolling;
                    return CardToArticlePullResult.None;
                }
                if (y - _origin >= TouchSlop)
                {
                    _mode = Mode.TouchPull;
                    _origin = y;
                    _velocity.Reset();
                    _velocity.AddSample(y, time);
                    Distance = 0.0;
                    return CardToArticlePullResult.Follow;
                }
                return CardToArticlePullResult.None;
            case Mode.TouchScrolling:
                if (atTop && y > previous)
                {
                    _mode = Mode.TouchPull;
                    _origin = previous;
                    _velocity.Reset();
                    _velocity.AddSample(previous, time);
                    _velocity.AddSample(y, time);
                    Distance = Math.Clamp(y - _origin, 0.0, MaxDistance);
                    return CardToArticlePullResult.Follow;
                }
                return CardToArticlePullResult.None;
            default:
                return CardToArticlePullResult.None;
        }
    }

    public CardToArticlePullResult Release(TimeSpan time)
    {
        bool pulling = _mode is Mode.MousePull or Mode.TouchPull;
        if (_mode != Mode.Dismissed && _mode != Mode.Wheel)
        {
            _mode = Mode.Idle;
        }
        if (!pulling)
        {
            return CardToArticlePullResult.None;
        }
        ReleaseVelocity = _velocity.GetVelocityY(time);
        _velocity.Reset();
        if (Distance > DismissDistance || ReleaseVelocity > DismissVelocity)
        {
            _mode = Mode.Dismissed;
            return CardToArticlePullResult.Dismiss;
        }
        return Distance > 0.0 ? CardToArticlePullResult.SnapBack : CardToArticlePullResult.None;
    }

    public CardToArticlePullResult Cancel()
    {
        bool pulling = _mode is Mode.MousePull or Mode.TouchPull;
        if (_mode != Mode.Dismissed)
        {
            _mode = Mode.Idle;
        }
        _velocity.Reset();
        return pulling && Distance > 0.0 ? CardToArticlePullResult.SnapBack : CardToArticlePullResult.None;
    }

    public CardToArticlePullResult Wheel(double upPixels, bool atTop, TimeSpan time)
    {
        if (_mode == Mode.Dismissed || IsTracking)
        {
            return _mode == Mode.Dismissed ? CardToArticlePullResult.Follow : CardToArticlePullResult.None;
        }
        bool pulled = _mode == Mode.Wheel && Distance > 0.0;
        if (!pulled && !(atTop && upPixels > 0.0))
        {
            return CardToArticlePullResult.None;
        }
        _mode = Mode.Wheel;
        _lastWheel = time;
        Distance = Math.Clamp(Distance + WheelFactor * upPixels, 0.0, MaxDistance);
        if (Distance > DismissDistance)
        {
            _mode = Mode.Dismissed;
            return CardToArticlePullResult.Dismiss;
        }
        if (Distance <= 0.0)
        {
            _mode = Mode.Idle;
        }
        return CardToArticlePullResult.Follow;
    }

    public bool WheelIdleElapsed(TimeSpan now)
    {
        if (_mode != Mode.Wheel || now - _lastWheel < WheelIdle)
        {
            return false;
        }
        _mode = Mode.Idle;
        return true;
    }
}
