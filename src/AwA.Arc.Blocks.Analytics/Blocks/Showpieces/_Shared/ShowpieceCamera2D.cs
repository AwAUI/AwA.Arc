using System;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;

namespace AwA.Arc.Blocks;

internal sealed class ShowpieceCamera2D : IShowpieceCamera
{
    private const double PanRestDelta = 0.25;
    private const double PanRestSpeed = 1.0;

    private ShowpieceSpringChannel _k = new(1, 5e-4, 5e-3);
    private ShowpieceSpringChannel _px = new(0, PanRestDelta, PanRestSpeed);
    private ShowpieceSpringChannel _py = new(0, PanRestDelta, PanRestSpeed);
    private ShowpieceInertia _inertiaX;
    private ShowpieceInertia _inertiaY;

    private ShowpieceSize _viewport;
    private ShowpieceInsets _insets;
    private ShowpieceRect _content;
    private double? _fitOverride;
    private double _fitScale = 1;
    private bool _initialized;

    private bool _flying;
    private VanWijkPath _path;
    private double _flightElapsed;
    private double _flightDuration;
    private double _flightExtent;
    private double _flightVk, _flightVx, _flightVy;

    private bool _dragging;
    private double _rawPx, _rawPy;

    private double _rawLogZoom = double.NaN;
    private ShowpiecePoint _lastAnchor;
    private double _sinceZoom = double.PositiveInfinity;
    private bool _boundsPending;

    public ShowpieceCamera2D()
    {
        _inertiaX = new ShowpieceInertia(ShowpieceInertia.TimeConstantFromFrameFactor(ShowpieceInertia.PanFrameFactor), 3);
        _inertiaY = _inertiaX;
    }

    public event Action? Changed;
    public int Version { get; private set; }

    public double MinZoom { get; set; } = 1;
    public double MaxZoom { get; set; } = 10;

    public ShowpieceInsets Insets
    {
        get => _insets;
        set
        {
            _insets = value;
            RecomputeFit();
        }
    }

    public ShowpieceBoundsMode BoundsMode { get; set; } = ShowpieceBoundsMode.Immediate;
    public TimeSpan BoundsSettleDelay { get; set; } = TimeSpan.FromSeconds(1.1);
    public ShowpieceZoomOverflow ZoomOverflow { get; set; } = ShowpieceZoomOverflow.Clamp;
    public double ZoomRubberBandDimension { get; set; } = 0.2;
    public TimeSpan ZoomSettleDelay { get; set; } = TimeSpan.FromMilliseconds(150);
    public double PanRubberBandFactor { get; set; } = RubberBand.DefaultFactor;
    public bool HasInertia { get; set; }

    public double InertiaTimeConstant
    {
        get => _inertiaX.TimeConstant;
        set
        {
            _inertiaX.TimeConstant = value;
            _inertiaY.TimeConstant = value;
        }
    }

    public double InertiaStopSpeed
    {
        get => _inertiaX.StopSpeed;
        set
        {
            _inertiaX.StopSpeed = value;
            _inertiaY.StopSpeed = value;
        }
    }

    public SpringSpec FollowSpring { get; set; } = ShowpieceSprings.CameraFollow;
    public SpringSpec FlySpring { get; set; } = ShowpieceSprings.FlyFollow;
    public SpringSpec SettleSpring { get; set; } = ShowpieceSprings.CameraFollow;
    public ShowpieceFlightMode FlightMode { get; set; } = ShowpieceFlightMode.Spring;
    public double Rho { get; set; } = VanWijkPath.DefaultRho;
    public Func<double, TimeSpan>? FlightDuration { get; set; }
    public ArcMotionLevel MotionLevel { get; set; } = ArcMotionLevel.Full;

    public ShowpieceSize Viewport => _viewport;
    public ShowpieceRect ContentBounds => _content;
    public double FitScale => _fitScale;
    public double Scale => Math.Max(1e-9, _k.Value);
    public ShowpiecePoint Center => new(_px.Value / Scale, _py.Value / Scale);
    public double Zoom => Scale / _fitScale;
    public double TargetScale => Math.Max(1e-9, _k.Target);
    public ShowpiecePoint TargetCenter => new(_px.Target / TargetScale, _py.Target / TargetScale);
    public double TargetZoom => TargetScale / _fitScale;
    public bool IsFlying => _flying;
    public bool IsPanning => _dragging;
    public bool IsGliding => _inertiaX.IsActive || _inertiaY.IsActive;

    public ShowpiecePoint FitCenter
    {
        get
        {
            var insets = Insets;
            var c = _content.Width > 0 || _content.Height > 0 ? _content.Center : default;
            return new ShowpiecePoint(
                c.X - (insets.Left - insets.Right) / (2 * _fitScale),
                c.Y - (insets.Top - insets.Bottom) / (2 * _fitScale));
        }
    }

    public bool IsAtFit
    {
        get
        {
            if (Math.Abs(TargetZoom - 1) > 1e-3) return false;
            var fit = FitCenter;
            var c = TargetCenter;
            return Math.Abs(fit.X - c.X) * TargetScale < 0.5 && Math.Abs(fit.Y - c.Y) * TargetScale < 0.5;
        }
    }

    public bool IsMoving => _flying || _k.IsMoving || _px.IsMoving || _py.IsMoving || IsGliding || _boundsPending || ZoomSettlePending;

    private bool ZoomSettlePending =>
        ZoomOverflow == ShowpieceZoomOverflow.RubberBand && !double.IsNaN(_rawLogZoom) &&
        (_rawLogZoom < LogMin - 1e-9 || _rawLogZoom > LogMax + 1e-9);

    private double LogMin => Math.Log(Math.Max(1e-9, MinZoom));
    private double LogMax => Math.Log(Math.Max(MinZoom, MaxZoom));
    private bool Animates => MotionLevel == ArcMotionLevel.Full;
    private ShowpiecePoint StageCenter => new(_viewport.Width / 2, _viewport.Height / 2);

    public ShowpiecePoint SafeCenter
    {
        get
        {
            var i = Insets;
            return new ShowpiecePoint(i.Left + (_viewport.Width - i.Left - i.Right) / 2, i.Top + (_viewport.Height - i.Top - i.Bottom) / 2);
        }
    }

    public ShowpiecePoint WorldToScreen(ShowpiecePoint world)
    {
        var k = Scale;
        return new ShowpiecePoint(world.X * k - _px.Value + _viewport.Width / 2, world.Y * k - _py.Value + _viewport.Height / 2);
    }

    public ShowpiecePoint ScreenToWorld(ShowpiecePoint screen)
    {
        var k = Scale;
        return new ShowpiecePoint((screen.X - _viewport.Width / 2 + _px.Value) / k, (screen.Y - _viewport.Height / 2 + _py.Value) / k);
    }

    public ShowpieceRect VisibleWorldRect
    {
        get
        {
            var a = ScreenToWorld(default);
            var b = ScreenToWorld(new ShowpiecePoint(_viewport.Width, _viewport.Height));
            return new ShowpieceRect(a, b);
        }
    }

    public void SetViewport(ShowpieceSize size)
    {
        if (size == _viewport) return;
        var zoom = TargetZoom;
        var center = TargetCenter;
        _viewport = size;
        RecomputeFit();
        if (!_initialized)
        {
            JumpState(_fitScale, FitCenter);
            return;
        }
        EndFlight(keepVelocity: false);
        JumpState(_fitScale * zoom, center);
    }

    public void SetContent(ShowpieceRect worldBounds, double? fitScale = null)
    {
        _content = worldBounds;
        _fitOverride = fitScale is > 0 ? fitScale : null;
        RecomputeFit();
        if (!_initialized)
        {
            JumpState(_fitScale, FitCenter);
            return;
        }
        Notify();
    }

    private void RecomputeFit()
    {
        if (_fitOverride is { } fit)
        {
            _fitScale = fit;
            return;
        }
        var i = Insets;
        var w = _viewport.Width - i.Left - i.Right;
        var h = _viewport.Height - i.Top - i.Bottom;
        if (w <= 0 || h <= 0 || (_content.Width <= 0 && _content.Height <= 0))
        {
            _fitScale = _fitScale > 0 ? _fitScale : 1;
            return;
        }
        var sx = _content.Width > 0 ? w / _content.Width : double.PositiveInfinity;
        var sy = _content.Height > 0 ? h / _content.Height : double.PositiveInfinity;
        _fitScale = Math.Max(1e-9, Math.Min(sx, sy));
    }

    public ShowpieceRect CenterRange(double scale)
    {
        if (_content.Width <= 0 && _content.Height <= 0)
        {
            return new ShowpieceRect(double.NegativeInfinity, double.NegativeInfinity, double.PositiveInfinity, double.PositiveInfinity);
        }
        var i = Insets;
        AxisRange(_content.Left, _content.Right, i.Left, i.Right, _viewport.Width, scale, out var minX, out var maxX);
        AxisRange(_content.Top, _content.Bottom, i.Top, i.Bottom, _viewport.Height, scale, out var minY, out var maxY);
        return new ShowpieceRect(minX, minY, maxX - minX, maxY - minY);
    }

    private static void AxisRange(double c0, double c1, double lo, double hi, double stage, double k, out double min, out double max)
    {
        k = Math.Max(1e-9, k);
        if ((c1 - c0) * k + lo + hi <= stage)
        {
            min = max = (c0 + c1) / 2 - (lo - hi) / (2 * k);
            return;
        }
        min = c0 + (stage / 2 - lo) / k;
        max = c1 - (stage / 2 - hi) / k;
    }

    public ShowpiecePoint ClampCenter(ShowpiecePoint center, double scale)
    {
        var range = CenterRange(scale);
        if (double.IsInfinity(range.Width)) return center;
        return new ShowpiecePoint(Math.Clamp(center.X, range.Left, range.Right), Math.Clamp(center.Y, range.Top, range.Bottom));
    }

    private void PanRange(double k, out double minX, out double maxX, out double minY, out double maxY)
    {
        var range = CenterRange(k);
        if (double.IsInfinity(range.Width))
        {
            minX = minY = double.NegativeInfinity;
            maxX = maxY = double.PositiveInfinity;
            return;
        }
        minX = range.Left * k;
        maxX = range.Right * k;
        minY = range.Top * k;
        maxY = range.Bottom * k;
    }

    public void ZoomBy(double factor, ShowpiecePoint? anchor = null)
    {
        if (!(factor > 0) || double.IsInfinity(factor)) return;
        _initialized = true;
        EndFlight(keepVelocity: true);
        StopGlide();
        var logZ = Math.Log(TargetScale / _fitScale);
        double newLog;
        if (ZoomOverflow == ShowpieceZoomOverflow.RubberBand)
        {
            if (double.IsNaN(_rawLogZoom)) _rawLogZoom = UnstretchLog(logZ);
            _rawLogZoom += Math.Log(factor);
            newLog = RubberBand.Clamp(_rawLogZoom, LogMin, LogMax, ZoomRubberBandDimension);
        }
        else
        {
            newLog = Math.Clamp(logZ + Math.Log(factor), LogMin, LogMax);
        }
        var a = anchor ?? SafeCenter;
        _lastAnchor = a;
        _sinceZoom = 0;
        ZoomTargetTo(_fitScale * Math.Exp(newLog), a, FollowSpring);
    }

    public void ZoomTo(double zoom, ShowpiecePoint? anchor = null)
    {
        if (!(zoom > 0)) return;
        ZoomBy(Math.Clamp(zoom, MinZoom, MaxZoom) / TargetZoom, anchor);
    }

    private double UnstretchLog(double logZ)
    {
        if (logZ < LogMin) return LogMin + RubberBand.Invert(logZ - LogMin, ZoomRubberBandDimension);
        if (logZ > LogMax) return LogMax + RubberBand.Invert(logZ - LogMax, ZoomRubberBandDimension);
        return logZ;
    }

    private void ZoomTargetTo(double k2, ShowpiecePoint anchor, in SpringSpec spec)
    {
        var kT = TargetScale;
        var half = StageCenter;
        var wx = (anchor.X - half.X + _px.Target) / kT;
        var wy = (anchor.Y - half.Y + _py.Target) / kT;
        var p2x = wx * k2 + half.X - anchor.X;
        var p2y = wy * k2 + half.Y - anchor.Y;
        if (BoundsMode == ShowpieceBoundsMode.Immediate)
        {
            PanRange(k2, out var minX, out var maxX, out var minY, out var maxY);
            p2x = Math.Clamp(p2x, minX, maxX);
            p2y = Math.Clamp(p2y, minY, maxY);
        }
        else
        {
            PanRange(k2, out var minX, out var maxX, out var minY, out var maxY);
            _boundsPending = p2x < minX - PanRestDelta || p2x > maxX + PanRestDelta || p2y < minY - PanRestDelta || p2y > maxY + PanRestDelta;
            if (_boundsPending && !Animates)
            {
                p2x = Math.Clamp(p2x, minX, maxX);
                p2y = Math.Clamp(p2y, minY, maxY);
                _boundsPending = false;
            }
        }
        Retarget(k2, p2x, p2y, spec);
    }

    public void BeginPan()
    {
        _initialized = true;
        EndFlight(keepVelocity: false);
        StopGlide();
        _k.Stop();
        _px.Stop();
        _py.Stop();
        _rawLogZoom = double.NaN;
        _boundsPending = false;
        _dragging = true;
        PanRange(Scale, out var minX, out var maxX, out var minY, out var maxY);
        _rawPx = Unstretch(_px.Value, minX, maxX, _viewport.Width);
        _rawPy = Unstretch(_py.Value, minY, maxY, _viewport.Height);
    }

    private double Unstretch(double value, double min, double max, double dimension)
    {
        if (value < min) return min + RubberBand.Invert(value - min, dimension, PanRubberBandFactor);
        if (value > max) return max + RubberBand.Invert(value - max, dimension, PanRubberBandFactor);
        return value;
    }

    public void PanBy(ShowpieceVector screenDelta)
    {
        if (!_dragging) BeginPan();
        _rawPx -= screenDelta.X;
        _rawPy -= screenDelta.Y;
        PanRange(Scale, out var minX, out var maxX, out var minY, out var maxY);
        _px.Jump(RubberBand.Clamp(_rawPx, minX, maxX, Math.Max(1, _viewport.Width), PanRubberBandFactor));
        _py.Jump(RubberBand.Clamp(_rawPy, minY, maxY, Math.Max(1, _viewport.Height), PanRubberBandFactor));
        Notify();
    }

    public void EndPan(ShowpieceVector screenVelocity = default)
    {
        if (!_dragging) return;
        _dragging = false;
        PanRange(Scale, out var minX, out var maxX, out var minY, out var maxY);
        ReleaseAxis(ref _px, ref _inertiaX, minX, maxX, -screenVelocity.X);
        ReleaseAxis(ref _py, ref _inertiaY, minY, maxY, -screenVelocity.Y);
        Notify();
    }

    private void ReleaseAxis(ref ShowpieceSpringChannel channel, ref ShowpieceInertia inertia, double min, double max, double velocity)
    {
        var clamped = Math.Clamp(channel.Value, min, max);
        if (Math.Abs(clamped - channel.Value) > PanRestDelta)
        {
            if (Animates) channel.SpringTo(clamped, SettleSpring);
            else channel.Jump(clamped);
            return;
        }
        if (HasInertia && Animates) inertia.Start(velocity);
    }

    public void FlyTo(ShowpiecePoint center, double zoom, ShowpieceFlightMode? mode = null)
    {
        _initialized = true;
        var k1 = _fitScale * Math.Clamp(zoom, MinZoom, MaxZoom);
        var c1 = ClampCenter(center, k1);
        EndFlight(keepVelocity: true);
        StopGlide();
        _dragging = false;
        _rawLogZoom = double.NaN;
        _boundsPending = false;
        if (!Animates)
        {
            JumpState(k1, c1);
            return;
        }
        if ((mode ?? FlightMode) == ShowpieceFlightMode.Spring)
        {
            Retarget(k1, c1.X * k1, c1.Y * k1, FlySpring);
            return;
        }
        var extent = Math.Max(1, Math.Max(_viewport.Width, _viewport.Height));
        var k0 = Scale;
        var path = VanWijkPath.Create(Center, extent / k0, c1, extent / k1, Rho);
        var duration = (FlightDuration ?? VanWijkPath.DurationFor)(path.Length).TotalSeconds;
        if (duration <= 0 || (path.Length < 1e-6 && (Center - c1).X == 0 && (Center - c1).Y == 0))
        {
            JumpState(k1, c1);
            return;
        }
        _path = path;
        _flightExtent = extent;
        _flightDuration = duration;
        _flightElapsed = 0;
        _flying = true;
        _k.Stop();
        _px.Stop();
        _py.Stop();
        Notify();
    }

    public void FlyToRect(ShowpieceRect worldRect, double fill = 1, ShowpieceFlightMode? mode = null)
    {
        var (center, zoom) = FrameRect(worldRect, fill);
        FlyTo(center, zoom, mode);
    }

    public (ShowpiecePoint Center, double Zoom) FrameRect(ShowpieceRect worldRect, double fill = 1)
    {
        var i = Insets;
        var w = Math.Max(1e-9, _viewport.Width - i.Left - i.Right);
        var h = Math.Max(1e-9, _viewport.Height - i.Top - i.Bottom);
        var sx = worldRect.Width > 0 ? w / worldRect.Width : double.PositiveInfinity;
        var sy = worldRect.Height > 0 ? h / worldRect.Height : double.PositiveInfinity;
        var k = Math.Min(sx, sy);
        if (double.IsInfinity(k)) k = TargetScale;
        k *= fill;
        k = _fitScale * Math.Clamp(k / _fitScale, MinZoom, MaxZoom);
        var c = worldRect.Center;
        return (new ShowpiecePoint(c.X - (i.Left - i.Right) / (2 * k), c.Y - (i.Top - i.Bottom) / (2 * k)), k / _fitScale);
    }

    public void Fit(bool animate = true)
    {
        if (!animate) JumpTo(FitCenter, 1);
        else FlyTo(FitCenter, 1);
    }

    public void JumpTo(ShowpiecePoint center, double zoom)
    {
        _initialized = true;
        EndFlight(keepVelocity: false);
        StopGlide();
        _dragging = false;
        _rawLogZoom = double.NaN;
        _boundsPending = false;
        var k = _fitScale * Math.Clamp(zoom, MinZoom, MaxZoom);
        JumpState(k, ClampCenter(center, k));
    }

    public void Stop()
    {
        EndFlight(keepVelocity: false);
        StopGlide();
        _k.Stop();
        _px.Stop();
        _py.Stop();
        _rawLogZoom = double.NaN;
        _boundsPending = false;
        Notify();
    }

    private void StopGlide()
    {
        _inertiaX.Stop();
        _inertiaY.Stop();
    }

    private void JumpState(double k, ShowpiecePoint center)
    {
        _k.Jump(k);
        _px.Jump(center.X * k);
        _py.Jump(center.Y * k);
        Notify();
    }

    private void Retarget(double k, double px, double py, in SpringSpec spec)
    {
        if (!Animates)
        {
            _k.Jump(k);
            _px.Jump(px);
            _py.Jump(py);
        }
        else
        {
            _k.RestDelta = Math.Max(1e-6, k * 1e-3);
            _k.RestSpeed = _k.RestDelta * 5;
            _k.SpringTo(k, spec);
            _px.SpringTo(px, spec);
            _py.SpringTo(py, spec);
        }
        Notify();
    }

    private void EndFlight(bool keepVelocity)
    {
        if (!_flying) return;
        _flying = false;
        if (keepVelocity)
        {
            _k.Velocity = _flightVk;
            _px.Velocity = _flightVx;
            _py.Velocity = _flightVy;
        }
    }

    public bool Advance(double dt)
    {
        if (!(dt > 0)) return IsMoving;
        double k0 = _k.Value, x0 = _px.Value, y0 = _py.Value;
        if (_flying) StepFlight(dt);
        StepGlide(ref _px, ref _inertiaX, dt, isX: true);
        StepGlide(ref _py, ref _inertiaY, dt, isX: false);
        _k.Step(dt);
        _px.Step(dt);
        _py.Step(dt);
        _sinceZoom += dt;
        if (ZoomSettlePending && _sinceZoom >= ZoomSettleDelay.TotalSeconds)
        {
            var clamped = Math.Clamp(_rawLogZoom, LogMin, LogMax);
            _rawLogZoom = double.NaN;
            ZoomTargetTo(_fitScale * Math.Exp(clamped), _lastAnchor, FollowSpring);
        }
        else if (!double.IsNaN(_rawLogZoom) && !ZoomSettlePending && _sinceZoom >= ZoomSettleDelay.TotalSeconds)
        {
            _rawLogZoom = double.NaN;
        }
        if (_boundsPending && !_dragging && _sinceZoom >= BoundsSettleDelay.TotalSeconds)
        {
            _boundsPending = false;
            PanRange(TargetScale, out var minX, out var maxX, out var minY, out var maxY);
            var tx = Math.Clamp(_px.Target, minX, maxX);
            var ty = Math.Clamp(_py.Target, minY, maxY);
            if (Math.Abs(tx - _px.Target) > PanRestDelta || Math.Abs(ty - _py.Target) > PanRestDelta)
            {
                if (Animates)
                {
                    _px.SpringTo(tx, SettleSpring);
                    _py.SpringTo(ty, SettleSpring);
                }
                else
                {
                    _px.Jump(tx);
                    _py.Jump(ty);
                }
            }
        }
        if (_k.Value != k0 || _px.Value != x0 || _py.Value != y0) Notify();
        return IsMoving;
    }

    private void StepFlight(double dt)
    {
        _flightElapsed += dt;
        var progress = Math.Min(1, _flightElapsed / _flightDuration);
        var (center, width) = _path.At(ShowpieceEasings.EaseInOut(progress));
        var k = _flightExtent / Math.Max(1e-12, width);
        var px = center.X * k;
        var py = center.Y * k;
        _flightVk = (k - _k.Value) / dt;
        _flightVx = (px - _px.Value) / dt;
        _flightVy = (py - _py.Value) / dt;
        _k.Jump(k);
        _px.Jump(px);
        _py.Jump(py);
        if (progress >= 1) _flying = false;
    }

    private void StepGlide(ref ShowpieceSpringChannel channel, ref ShowpieceInertia inertia, double dt, bool isX)
    {
        if (!inertia.IsActive) return;
        var position = channel.Value + inertia.Step(dt);
        PanRange(Scale, out var minX, out var maxX, out var minY, out var maxY);
        var min = isX ? minX : minY;
        var max = isX ? maxX : maxY;
        channel.Jump(position);
        if (position < min || position > max)
        {
            var velocity = inertia.Velocity;
            inertia.Stop();
            channel.SpringTo(Math.Clamp(position, min, max), SettleSpring, velocity);
        }
    }

    private void Notify()
    {
        Version++;
        Changed?.Invoke();
    }
}
