using System;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Allocation-free pointer drag recognizer and vertical velocity estimator for <see cref="PadlockToggle"/>,
/// matching <c>TKCode.Arc.Gestures.DragTracker</c> (4 px slop threshold, both-axis non-rejecting, 100 ms recency-weighted
/// regression velocity estimation) and <c>PadlockToggle.Input.cs</c> latch/pull thresholds.
/// </summary>
internal sealed class PadlockToggleDragTracker
{
    public const double SlopThreshold = 4.0;
    public const double LatchCatchTravel = 0.28;
    public const double PullReleaseThreshold = 0.62;

    private const int Capacity = 24;
    private const double VelocityWindowSeconds = 0.100;
    private const double StaleAfterSeconds = 0.060;

    private readonly double[] _t = new double[Capacity];
    private readonly double[] _y = new double[Capacity];
    private int _head;
    private int _count;

    public bool IsTracking { get; private set; }
    public bool IsDragging { get; private set; }
    public long ActivePointerId { get; private set; } = -1;
    public Point Origin { get; private set; }
    public Point Current { get; private set; }
    public double OffsetY => Current.Y - Origin.Y;

    public void Begin(long pointerId, Point position, TimeSpan time)
    {
        IsTracking = true;
        IsDragging = false;
        ActivePointerId = pointerId;
        Origin = position;
        Current = position;
        _head = 0;
        _count = 0;
        AddSample(position.Y, time);
    }

    /// <summary>Updates pointer position. Returns <c>true</c> on the transition from pending to active drag.</summary>
    public bool Move(Point position, TimeSpan time, out bool isDraggingNow)
    {
        if (!IsTracking)
        {
            isDraggingNow = false;
            return false;
        }

        Current = position;
        AddSample(position.Y, time);

        if (!IsDragging)
        {
            double dx = position.X - Origin.X;
            double dy = position.Y - Origin.Y;
            if (Math.Sqrt((dx * dx) + (dy * dy)) >= SlopThreshold)
            {
                IsDragging = true;
                isDraggingNow = true;
                return true;
            }
            isDraggingNow = false;
            return false;
        }

        isDraggingNow = true;
        return false;
    }

    public double CurrentVelocityY(TimeSpan time) => EstimateVelocityY(time);

    public bool End(Point position, TimeSpan time, out double velocityY)
    {
        bool wasDragging = IsDragging;
        if (IsTracking)
        {
            if (position.X != Current.X || position.Y != Current.Y)
            {
                Current = position;
                AddSample(position.Y, time);
            }
            velocityY = wasDragging ? EstimateVelocityY(time) : 0.0;
        }
        else
        {
            velocityY = 0.0;
        }
        Reset();
        return wasDragging;
    }

    public void Cancel()
    {
        Reset();
    }

    private void Reset()
    {
        IsTracking = false;
        IsDragging = false;
        ActivePointerId = -1;
        _head = 0;
        _count = 0;
    }

    private void AddSample(double y, TimeSpan time)
    {
        double sec = time.TotalSeconds;
        _t[_head] = sec;
        _y[_head] = y;
        _head = (_head + 1) % Capacity;
        if (_count < Capacity)
        {
            _count++;
        }
    }

    private double EstimateVelocityY(TimeSpan now)
    {
        if (_count < 2)
        {
            return 0.0;
        }

        int newestIdx = (_head - 1 + Capacity) % Capacity;
        double newestT = _t[newestIdx];
        double nowSec = Math.Max(now.TotalSeconds, newestT);
        if (nowSec - newestT > StaleAfterSeconds)
        {
            return 0.0;
        }

        double minT = newestT - VelocityWindowSeconds;
        double sumW = 0, sumT = 0, sumY = 0, sumTT = 0, sumTY = 0;
        int used = 0;

        for (int i = 0; i < _count; i++)
        {
            int idx = (_head - 1 - i + Capacity) % Capacity;
            double ti = _t[idx];
            if (ti < minT && used >= 2)
            {
                break;
            }
            double dt = ti - newestT;
            double w = Math.Max(0.1, 1.0 + (dt / VelocityWindowSeconds));
            double yi = _y[idx];
            sumW += w;
            sumT += w * dt;
            sumY += w * yi;
            sumTT += w * dt * dt;
            sumTY += w * dt * yi;
            used++;
        }

        if (used < 2)
        {
            return 0.0;
        }

        double denom = (sumW * sumTT) - (sumT * sumT);
        if (Math.Abs(denom) < 1e-9)
        {
            return 0.0;
        }

        double vel = ((sumW * sumTY) - (sumT * sumY)) / denom;
        return double.IsFinite(vel) ? vel : 0.0;
    }
}
