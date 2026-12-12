using System;

namespace AwA.Arc.Special;

/// <summary>
/// Estimates pointer velocity (px/s) from recent samples matching official Arc <c>VelocityTracker</c> 1:1.
/// Keeps a fixed 24-sample ring with recency-weighted least-squares slope over a 100 ms window and drops
/// momentum after a 60 ms pause before release.
/// </summary>
internal sealed class PageCurlVelocityTracker
{
    private const int Capacity = 24;

    private readonly double[] _t = new double[Capacity];
    private readonly double[] _x = new double[Capacity];
    private readonly double[] _y = new double[Capacity];
    private int _head;
    private int _count;

    public PageCurlVelocityTracker(TimeSpan? window = null, TimeSpan? staleAfter = null)
    {
        Window = window ?? TimeSpan.FromMilliseconds(100);
        StaleAfter = staleAfter ?? TimeSpan.FromMilliseconds(60);
    }

    public TimeSpan Window { get; }
    public TimeSpan StaleAfter { get; }
    public TimeSpan? LastSampleTime => _count == 0 ? null : TimeSpan.FromSeconds(_t[(_head - 1 + Capacity) % Capacity]);

    public void AddSample(CurlPoint position, TimeSpan time)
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
                _x[last] = position.X;
                _y[last] = position.Y;
                return;
            }
        }
        _t[_head] = t;
        _x[_head] = position.X;
        _y[_head] = position.Y;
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

    public CurlVector GetVelocity(TimeSpan now)
    {
        if (_count < 2)
        {
            return default;
        }
        int newest = (_head - 1 + Capacity) % Capacity;
        double tNewest = _t[newest];
        if (now.TotalSeconds - tNewest > StaleAfter.TotalSeconds)
        {
            return default;
        }
        double window = Window.TotalSeconds;
        double sw = 0, st = 0, sx = 0, sy = 0, stt = 0, stx = 0, sty = 0;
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
            sx += w * _x[index];
            sy += w * _y[index];
            stt += w * t * t;
            stx += w * t * _x[index];
            sty += w * t * _y[index];
            used++;
        }
        if (used < 2)
        {
            return default;
        }
        double denominator = sw * stt - st * st;
        if (denominator <= 1e-12)
        {
            return default;
        }
        return new CurlVector((sw * stx - st * sx) / denominator, (sw * sty - st * sy) / denominator);
    }
}
