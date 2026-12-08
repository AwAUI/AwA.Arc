using System;
using AwAUI;

namespace AwA.Arc;

/// <summary>Phase of horizontal swipe drag recognition.</summary>
public enum SwipeDragPhase
{
    Idle,
    Pending,
    Dragging,
    Rejected,
}

/// <summary>Transition returned by <see cref="SwipeActionsDragTracker.Move"/>.</summary>
public enum SwipeDragTransition
{
    None,
    Started,
    Moved,
    Rejected,
}

/// <summary>
/// Allocation-free directional drag recognizer &amp; recency-weighted least-squares velocity tracker for
/// <see cref="SwipeActionsRow"/>, ported 1:1 from <c>TKCode.Arc.Core.Gestures.DragRecognizer</c> and
/// <c>VelocityTracker</c>:
/// <list type="bullet">
///   <item>8 px slop threshold before locking the horizontal axis;</item>
///   <item>Cross-axis rejection when initial movement is mostly vertical (<c>|dx| &lt; |dy|</c>), allowing page scroll pass-through;</item>
///   <item>24-sample ring buffer with 100 ms recency-weighted linear regression and 60 ms pause staleness cutoff.</item>
/// </list>
/// </summary>
public sealed class SwipeActionsDragTracker
{
    private const int Capacity = 24;
    private const double VelocityWindowSeconds = 0.100;
    private const double StaleAfterSeconds = 0.060;

    private readonly double[] _t = new double[Capacity];
    private readonly double[] _x = new double[Capacity];
    private int _head;
    private int _count;

    public SwipeActionsDragTracker(double threshold = SwipeActionsMath.Slop)
    {
        Threshold = threshold;
    }

    public double Threshold { get; }

    public SwipeDragPhase Phase { get; private set; }

    public Point Origin { get; private set; }

    public Point Position { get; private set; }

    public double OffsetX => Position.X - Origin.X;

    public double ReleaseVelocityX { get; private set; }

    public void Begin(Point position, TimeSpan time)
    {
        ResetSamples();
        Origin = position;
        Position = position;
        ReleaseVelocityX = 0.0;
        Phase = SwipeDragPhase.Pending;
        AddSample(position.X, time);
    }

    public SwipeDragTransition Move(Point position, TimeSpan time)
    {
        if (Phase is SwipeDragPhase.Idle or SwipeDragPhase.Rejected)
        {
            return SwipeDragTransition.None;
        }

        Position = position;
        AddSample(position.X, time);

        if (Phase == SwipeDragPhase.Pending)
        {
            double dx = position.X - Origin.X;
            double dy = position.Y - Origin.Y;
            if (Math.Sqrt(dx * dx + dy * dy) < Threshold)
            {
                return SwipeDragTransition.None;
            }
            // Reject mostly-vertical gestures so parent ScrollContainers scroll unobstructed.
            if (Math.Abs(dx) < Math.Abs(dy))
            {
                Phase = SwipeDragPhase.Rejected;
                return SwipeDragTransition.Rejected;
            }
            Phase = SwipeDragPhase.Dragging;
            return SwipeDragTransition.Started;
        }

        return SwipeDragTransition.Moved;
    }

    public bool End(Point position, TimeSpan time)
    {
        bool wasDragging = Phase == SwipeDragPhase.Dragging;
        if (wasDragging && (position.X != Position.X || position.Y != Position.Y))
        {
            Position = position;
            AddSample(position.X, time);
        }
        ReleaseVelocityX = wasDragging ? EstimateVelocityX(time) : 0.0;
        Phase = SwipeDragPhase.Idle;
        return wasDragging;
    }

    public void Cancel()
    {
        Phase = SwipeDragPhase.Idle;
        ReleaseVelocityX = 0.0;
    }

    public double EstimateVelocityX(TimeSpan now)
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
            if (age > VelocityWindowSeconds)
            {
                break;
            }
            // Newer samples weigh more (1 at the window edge, 2 at the newest sample).
            double w = 2.0 - age / VelocityWindowSeconds;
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

    private void AddSample(double x, TimeSpan time)
    {
        double t = time.TotalSeconds;
        if (_count > 0)
        {
            int last = (_head - 1 + Capacity) % Capacity;
            if (t < _t[last])
            {
                ResetSamples();
            }
            else if (t == _t[last])
            {
                _x[last] = x;
                return;
            }
        }
        _t[_head] = t;
        _x[_head] = x;
        _head = (_head + 1) % Capacity;
        if (_count < Capacity)
        {
            _count++;
        }
    }

    private void ResetSamples()
    {
        _head = 0;
        _count = 0;
    }
}
