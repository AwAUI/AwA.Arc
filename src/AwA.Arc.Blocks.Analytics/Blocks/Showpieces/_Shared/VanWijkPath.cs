using System;

namespace AwA.Arc.Blocks;

/// <summary>
/// van Wijk–Nuij smooth zoom-and-pan path (2003; same family as d3.interpolateZoom).
/// </summary>
internal readonly struct VanWijkPath
{
    public static readonly double DefaultRho = Math.Sqrt(2);
    public const double DurationBaseMs = 460;
    public const double DurationPerUnitMs = 380;
    private const double Epsilon2 = 1e-12;

    private readonly double _ux0, _uy0, _w0, _dx, _dy, _d1, _w1, _r0, _coshR0, _sinhR0, _rho, _rho2;
    private readonly bool _zoomOnly;

    private VanWijkPath(ShowpiecePoint from, double w0, ShowpiecePoint to, double w1, double rho)
    {
        From = from;
        To = to;
        FromWidth = w0;
        ToWidth = w1;
        _ux0 = from.X;
        _uy0 = from.Y;
        _w0 = w0;
        _w1 = w1;
        _rho = rho;
        _rho2 = rho * rho;
        _dx = to.X - from.X;
        _dy = to.Y - from.Y;
        var d2 = _dx * _dx + _dy * _dy;
        if (d2 < Epsilon2)
        {
            _zoomOnly = true;
            _d1 = 0;
            _r0 = 0;
            _coshR0 = 1;
            _sinhR0 = 0;
            S = Math.Log(w1 / w0) / rho;
        }
        else
        {
            _zoomOnly = false;
            var rho4 = _rho2 * _rho2;
            _d1 = Math.Sqrt(d2);
            var b0 = (w1 * w1 - w0 * w0 + rho4 * d2) / (2 * w0 * _rho2 * _d1);
            var b1 = (w1 * w1 - w0 * w0 - rho4 * d2) / (2 * w1 * _rho2 * _d1);
            _r0 = Math.Log(Math.Sqrt(b0 * b0 + 1) - b0);
            _coshR0 = Math.Cosh(_r0);
            _sinhR0 = Math.Sinh(_r0);
            var r1 = Math.Log(Math.Sqrt(b1 * b1 + 1) - b1);
            S = (r1 - _r0) / rho;
        }
    }

    public static VanWijkPath Create(ShowpiecePoint from, double fromWidth, ShowpiecePoint to, double toWidth, double? rho = null)
    {
        if (!(fromWidth > 0) || !(toWidth > 0))
            throw new ArgumentOutOfRangeException(nameof(fromWidth), "Widths must be positive.");
        return new VanWijkPath(from, fromWidth, to, toWidth, rho ?? DefaultRho);
    }

    public ShowpiecePoint From { get; }
    public ShowpiecePoint To { get; }
    public double FromWidth { get; }
    public double ToWidth { get; }
    public double S { get; }
    public double Length => Math.Abs(S);
    public TimeSpan Duration => DurationFor(Length);

    public static TimeSpan DurationFor(double length)
        => TimeSpan.FromMilliseconds(DurationBaseMs + DurationPerUnitMs * Math.Abs(length));

    public (ShowpiecePoint Center, double Width) At(double t)
    {
        if (t <= 0) return (From, FromWidth);
        if (t >= 1) return (To, ToWidth);
        if (_zoomOnly)
        {
            return (new ShowpiecePoint(_ux0 + t * _dx, _uy0 + t * _dy), _w0 * Math.Exp(_rho * t * S));
        }
        var s = t * S;
        double arg = _rho * s + _r0;
        var u = _w0 / (_rho2 * _d1) * (_coshR0 * Math.Tanh(arg) - _sinhR0);
        return (new ShowpiecePoint(_ux0 + u * _dx, _uy0 + u * _dy), _w0 * _coshR0 / Math.Cosh(arg));
    }
}
