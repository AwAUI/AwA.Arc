using System;

namespace AwA.Arc.Special;

/// <summary>
/// Arc-length table for one cubic Bézier that continues as a straight run along its end tangent.
/// Pure, immutable after construction, and allocation-free when sampling.
/// </summary>
internal sealed class ChargeSessionPath
{
    private readonly double _p0x, _p0y;
    private readonly double _c1x, _c1y;
    private readonly double _c2x, _c2y;
    private readonly double _p3x, _p3y;
    private readonly double[] _lengths;
    private readonly double _dirX, _dirY;

    public ChargeSessionPath(
        double p0x, double p0y,
        double c1x, double c1y,
        double c2x, double c2y,
        double p3x, double p3y,
        int segments = 256)
    {
        _p0x = p0x; _p0y = p0y;
        _c1x = c1x; _c1y = c1y;
        _c2x = c2x; _c2y = c2y;
        _p3x = p3x; _p3y = p3y;

        _lengths = new double[Math.Max(8, segments) + 1];
        double prevX = p0x;
        double prevY = p0y;
        double total = 0.0;
        for (int i = 1; i < _lengths.Length; i++)
        {
            (double px, double py) = Bezier((double)i / (_lengths.Length - 1));
            double dx = px - prevX;
            double dy = py - prevY;
            total += Math.Sqrt((dx * dx) + (dy * dy));
            _lengths[i] = total;
            prevX = px;
            prevY = py;
        }
        Length = total;

        double tx = p3x - c2x;
        double ty = p3y - c2y;
        double tLen = Math.Sqrt((tx * tx) + (ty * ty));
        if (tLen < 1e-9)
        {
            tx = p3x - c1x;
            ty = p3y - c1y;
            tLen = Math.Sqrt((tx * tx) + (ty * ty));
        }
        if (tLen < 1e-9)
        {
            tx = p3x - p0x;
            ty = p3y - p0y;
            tLen = Math.Sqrt((tx * tx) + (ty * ty));
        }
        if (tLen < 1e-9)
        {
            _dirX = 1.0;
            _dirY = 0.0;
        }
        else
        {
            _dirX = tx / tLen;
            _dirY = ty / tLen;
        }
    }

    public double Length { get; }

    public (double X, double Y) PointAt(double distance)
    {
        if (distance <= 0.0)
        {
            return (_p0x, _p0y);
        }
        if (distance >= Length)
        {
            double extra = distance - Length;
            return (_p3x + (_dirX * extra), _p3y + (_dirY * extra));
        }
        int lo = 0;
        int hi = _lengths.Length - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) >> 1;
            if (_lengths[mid] < distance)
            {
                lo = mid;
            }
            else
            {
                hi = mid;
            }
        }
        double span = _lengths[hi] - _lengths[lo];
        double f = span > 0.0 ? (distance - _lengths[lo]) / span : 0.0;
        double t = (lo + f) / (_lengths.Length - 1);
        return Bezier(t);
    }

    public (double X, double Y) Bezier(double t)
    {
        double u = 1.0 - t;
        double a = u * u * u;
        double b = 3.0 * u * u * t;
        double c = 3.0 * u * t * t;
        double d = t * t * t;
        return (
            (a * _p0x) + (b * _c1x) + (c * _c2x) + (d * _p3x),
            (a * _p0y) + (b * _c1y) + (c * _c2y) + (d * _p3y));
    }
}
