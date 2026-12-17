using System;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;

namespace AwA.Arc.Blocks;

internal readonly record struct ShowpieceOrbitPose
{
    public double? Yaw { get; init; }
    public double? Pitch { get; init; }
    public double? Zoom { get; init; }
    public double? Distance { get; init; }
    public ShowpieceVec3? Target { get; init; }
}

internal interface IShowpieceOrbitPath
{
    ShowpieceOrbitPose Evaluate(double progress);
}

internal sealed class ShowpieceOrbitCamera : IShowpieceCamera
{
    private const double AngleRestDelta = 5e-4;
    private const double AngleRestSpeed = 5e-3;

    private ShowpieceSpringChannel _yaw = new(0, AngleRestDelta, AngleRestSpeed);
    private ShowpieceSpringChannel _pitch = new(0, AngleRestDelta, AngleRestSpeed);
    private ShowpieceSpringChannel _zoom = new(1, 1e-5, 1e-4);
    private ShowpieceSpringChannel _distance = new(1, 1e-4, 1e-3);
    private ShowpieceSpringChannel _tx = new(0, 1e-5, 1e-4);
    private ShowpieceSpringChannel _ty = new(0, 1e-5, 1e-4);
    private ShowpieceSpringChannel _tz = new(0, 1e-5, 1e-4);
    private ShowpieceInertia _yawGlide;
    private ShowpieceInertia _pitchGlide;

    private ShowpieceSize _viewport;
    private bool _dragging;
    private double _rawPitch;
    private bool _drifting;
    private double _driftVelocity;
    private int _driftDirection = 1;
    private IShowpieceOrbitPath? _path;
    private ShowpieceSpringChannel _progress = new(0, 1e-4, 1e-3);
    private double? _pitchRest;

    public ShowpieceOrbitCamera()
    {
        var tau = ShowpieceInertia.TimeConstantFromFrameFactor(ShowpieceInertia.OrbitFrameFactor);
        _yawGlide = new ShowpieceInertia(tau, 0.002);
        _pitchGlide = _yawGlide;
    }

    public event Action? Changed;
    public int Version { get; private set; }

    public double PitchMin { get; set; } = -Math.PI / 2;
    public double PitchMax { get; set; } = Math.PI / 2;
    public double PitchRubberBandDimension { get; set; } = ShowpieceProjection.Radians(23);
    public double PitchRubberBandFactor { get; set; } = RubberBand.DefaultFactor;
    public SpringSpec PitchReturnSpring { get; set; } = ShowpieceSprings.PitchReturn;

    public double? PitchRest
    {
        get => _pitchRest;
        set
        {
            _pitchRest = value;
            if (value is { } rest && !_dragging && _path is null)
            {
                SpringPitch(rest, PitchReturnSpring);
                Notify();
            }
        }
    }

    public double ZoomMin { get; set; } = 0.5;
    public double ZoomMax { get; set; } = 4;
    public SpringSpec ZoomSpring { get; set; } = ShowpieceSprings.OrbitZoom;
    public SpringSpec StepSpring { get; set; } = ShowpieceSprings.OrbitStep;
    public SpringSpec ResetSpring { get; set; } = ShowpieceSprings.OrbitReset;
    public double YawPerPixel { get; set; } = 1.0 / 180;
    public double PitchPerPixel { get; set; } = 1.0 / 180;
    public bool HasYawInertia { get; set; } = true;
    public bool HasPitchInertia { get; set; }

    public double InertiaTimeConstant
    {
        get => _yawGlide.TimeConstant;
        set
        {
            _yawGlide.TimeConstant = value;
            _pitchGlide.TimeConstant = value;
        }
    }

    public double InertiaStopSpeed
    {
        get => _yawGlide.StopSpeed;
        set
        {
            _yawGlide.StopSpeed = value;
            _pitchGlide.StopSpeed = value;
        }
    }

    public ShowpieceOrbitPose RestPose { get; set; } = new()
    {
        Yaw = 0,
        Pitch = 0,
        Zoom = 1,
        Distance = 1,
        Target = ShowpieceVec3.Zero
    };

    public bool IsDriftEnabled { get; set; }
    public double DriftCenter { get; set; }
    public double DriftHalfRange { get; set; } = ShowpieceProjection.Radians(43);
    public double DriftSpeed { get; set; } = ShowpieceProjection.Radians(4);
    public double DriftTimeConstant { get; set; } = 1.4;
    public double DriftHandoffSpeed { get; set; } = ShowpieceProjection.Radians(10);
    public ArcMotionLevel MotionLevel { get; set; } = ArcMotionLevel.Full;

    public ShowpieceSize Viewport => _viewport;
    public double Yaw => _yaw.Value;
    public double Pitch => _pitch.Value;
    public double Zoom => _zoom.Value;
    public double Distance => _distance.Value;
    public ShowpieceVec3 Target => new(_tx.Value, _ty.Value, _tz.Value);

    public double TargetYaw => _yaw.Target;
    public double TargetPitch => _pitch.Target;
    public double TargetZoom => _zoom.Target;
    public double TargetDistance => _distance.Target;
    public ShowpieceVec3 TargetPoint => new(_tx.Target, _ty.Target, _tz.Target);

    public double YawVelocity => _yawGlide.IsActive ? _yawGlide.Velocity : _drifting ? _driftVelocity : _yaw.Velocity;

    public bool IsDragging => _dragging;
    public bool IsGliding => _yawGlide.IsActive || _pitchGlide.IsActive;
    public bool IsDrifting => _drifting;
    public bool IsFlying => _path is not null;

    public bool IsMoving =>
        _path is not null || _yaw.IsMoving || _pitch.IsMoving || _zoom.IsMoving || _distance.IsMoving || _tx.IsMoving ||
        _ty.IsMoving || _tz.IsMoving || IsGliding || DriftWanted;

    private bool DriftWanted => IsDriftEnabled && Animates && !_dragging && _path is null;
    private bool Animates => MotionLevel == ArcMotionLevel.Full;

    public bool IsAtRest
    {
        get
        {
            var rest = RestPose;
            const double eps = 1e-3;
            if (rest.Yaw is { } yaw && Math.Abs(ShowpieceProjection.WrapAngle(_yaw.Target - yaw)) > eps) return false;
            if (rest.Pitch is { } pitch && Math.Abs(_pitch.Target - pitch) > eps) return false;
            if (rest.Zoom is { } zoom && Math.Abs(_zoom.Target - zoom) > eps) return false;
            if (rest.Distance is { } distance && Math.Abs(_distance.Target - distance) > eps * Math.Max(1, Math.Abs(distance))) return false;
            if (rest.Target is { } target && (TargetPoint - target).Length > eps) return false;
            return true;
        }
    }

    public ShowpieceOrbitView GetView(ShowpiecePoint center, double baseFocal) =>
        new(Yaw, Pitch, Distance, Target, baseFocal * Zoom, center);

    public ShowpieceSphereView GetSphereView(ShowpiecePoint center, double baseRadius) =>
        new(Yaw, Pitch, baseRadius * Zoom, center);

    public void SetViewport(ShowpieceSize size)
    {
        if (size == _viewport) return;
        _viewport = size;
        Notify();
    }

    public void JumpTo(in ShowpieceOrbitPose pose)
    {
        _path = null;
        StopGlides();
        if (pose.Yaw is { } yaw) _yaw.Jump(yaw);
        if (pose.Pitch is { } pitch) _pitch.Jump(pitch);
        if (pose.Zoom is { } zoom) _zoom.Jump(zoom);
        if (pose.Distance is { } distance) _distance.Jump(distance);
        if (pose.Target is { } target)
        {
            _tx.Jump(target.X);
            _ty.Jump(target.Y);
            _tz.Jump(target.Z);
        }
        Notify();
    }

    public void AnimateTo(in ShowpieceOrbitPose pose, in SpringSpec spring, bool shortestYaw = true)
    {
        _path = null;
        if (pose.Yaw is not null) StopYawMotion();
        if (pose.Pitch is not null) _pitchGlide.Stop();
        if (pose.Yaw is { } yaw)
        {
            var target = shortestYaw ? _yaw.Value + ShowpieceProjection.WrapAngle(yaw - _yaw.Value) : yaw;
            Spring(ref _yaw, target, spring);
        }
        if (pose.Pitch is { } pitch) Spring(ref _pitch, pitch, spring);
        if (pose.Zoom is { } zoom) Spring(ref _zoom, zoom, spring);
        if (pose.Distance is { } distance) Spring(ref _distance, distance, spring);
        if (pose.Target is { } target3)
        {
            Spring(ref _tx, target3.X, spring);
            Spring(ref _ty, target3.Y, spring);
            Spring(ref _tz, target3.Z, spring);
        }
        Notify();
    }

    public void Reset(SpringSpec? spring = null)
    {
        _dragging = false;
        AnimateTo(RestPose, spring ?? ResetSpring);
    }

    public void BeginDrag()
    {
        _path = null;
        StopGlides();
        StopYawMotion();
        _yaw.Stop();
        _pitch.Stop();
        _dragging = true;
        _rawPitch = UnstretchPitch(_pitch.Value);
    }

    public void DragBy(ShowpieceVector deltaPx)
    {
        if (!_dragging) BeginDrag();
        _yaw.Jump(_yaw.Value + deltaPx.X * YawPerPixel);
        _rawPitch += deltaPx.Y * PitchPerPixel;
        _pitch.Jump(RubberBand.Clamp(_rawPitch, PitchMin, PitchMax, PitchRubberBandDimension, PitchRubberBandFactor));
        Notify();
    }

    public void EndDrag(ShowpieceVector velocityPx = default)
    {
        if (!_dragging) return;
        _dragging = false;
        if (Animates && HasYawInertia) _yawGlide.Start(velocityPx.X * YawPerPixel);
        var pitch = _pitch.Value;
        var inside = pitch >= PitchMin - AngleRestDelta && pitch <= PitchMax + AngleRestDelta;
        if (!inside || _pitchRest is not null)
        {
            SpringPitch(_pitchRest ?? Math.Clamp(pitch, PitchMin, PitchMax), PitchReturnSpring);
        }
        else if (Animates && HasPitchInertia)
        {
            _pitchGlide.Start(velocityPx.Y * PitchPerPixel);
        }
        Notify();
    }

    public void ZoomBy(double factor)
    {
        if (!(factor > 0) || double.IsInfinity(factor)) return;
        Spring(ref _zoom, Math.Clamp(_zoom.Target * factor, ZoomMin, ZoomMax), ZoomSpring);
        Notify();
    }

    public void StepYaw(double radians, SpringSpec? spring = null)
    {
        _path = null;
        StopYawMotion();
        Spring(ref _yaw, _yaw.Target + radians, spring ?? StepSpring);
        Notify();
    }

    public void StepPitch(double radians, SpringSpec? spring = null)
    {
        _path = null;
        _pitchGlide.Stop();
        Spring(ref _pitch, Math.Clamp(_pitch.Target + radians, PitchMin, PitchMax), spring ?? StepSpring);
        Notify();
    }

    public void Impulse(double yawVelocity, double pitchVelocity = 0)
    {
        if (!Animates)
        {
            if (yawVelocity != 0) _yaw.Jump(_yaw.Value + yawVelocity * 0.25);
            Notify();
            return;
        }
        _path = null;
        if (yawVelocity != 0)
        {
            var current = YawVelocity;
            StopYawMotion();
            _yaw.Stop();
            _yawGlide.Start(current + yawVelocity);
        }
        if (pitchVelocity != 0)
        {
            _pitchGlide.Stop();
            var target = _pitchRest ?? Math.Clamp(_pitch.Target, PitchMin, PitchMax);
            _pitch.SpringTo(target, PitchReturnSpring, _pitch.Velocity + pitchVelocity);
        }
        Notify();
    }

    public void FlyAlong(IShowpieceOrbitPath path, in SpringSpec progressSpring)
    {
        StopGlides();
        StopYawMotion();
        _dragging = false;
        if (!Animates)
        {
            _path = null;
            ApplyPose(path.Evaluate(1));
            Notify();
            return;
        }
        _path = path;
        _progress.Jump(0);
        _progress.SpringTo(1, progressSpring);
        Notify();
    }

    public void Stop()
    {
        _path = null;
        StopGlides();
        StopYawMotion();
        _yaw.Stop();
        _pitch.Stop();
        _zoom.Stop();
        _distance.Stop();
        _tx.Stop();
        _ty.Stop();
        _tz.Stop();
        Notify();
    }

    private void StopGlides()
    {
        _yawGlide.Stop();
        _pitchGlide.Stop();
    }

    private void StopYawMotion()
    {
        _yawGlide.Stop();
        _drifting = false;
    }

    private double UnstretchPitch(double pitch)
    {
        if (pitch < PitchMin) return PitchMin + RubberBand.Invert(pitch - PitchMin, PitchRubberBandDimension, PitchRubberBandFactor);
        if (pitch > PitchMax) return PitchMax + RubberBand.Invert(pitch - PitchMax, PitchRubberBandDimension, PitchRubberBandFactor);
        return pitch;
    }

    private void SpringPitch(double target, in SpringSpec spring)
    {
        if (Animates) _pitch.SpringTo(target, spring);
        else _pitch.Jump(target);
    }

    private void Spring(ref ShowpieceSpringChannel channel, double target, in SpringSpec spring)
    {
        if (Animates) channel.SpringTo(target, spring);
        else channel.Jump(target);
    }

    private void ApplyPose(in ShowpieceOrbitPose pose)
    {
        if (pose.Yaw is { } yaw) _yaw.Jump(yaw);
        if (pose.Pitch is { } pitch) _pitch.Jump(pitch);
        if (pose.Zoom is { } zoom) _zoom.Jump(zoom);
        if (pose.Distance is { } distance) _distance.Jump(distance);
        if (pose.Target is { } target)
        {
            _tx.Jump(target.X);
            _ty.Jump(target.Y);
            _tz.Jump(target.Z);
        }
    }

    public bool Advance(double dt)
    {
        if (!(dt > 0)) return IsMoving;
        double y0 = _yaw.Value, p0 = _pitch.Value, z0 = _zoom.Value, d0 = _distance.Value, x0 = _tx.Value, ty0 = _ty.Value, tz0 = _tz.Value;
        if (_path is { } path)
        {
            var moving = _progress.Step(dt);
            ApplyPose(path.Evaluate(moving ? _progress.Value : 1));
            if (!moving)
            {
                _path = null;
                if (_pitchRest is { } rest) SpringPitch(rest, PitchReturnSpring);
            }
        }
        if (!DriftWanted) _drifting = false;
        if (_yawGlide.IsActive)
        {
            _yaw.Jump(_yaw.Value + _yawGlide.Step(dt));
            if (IsDriftEnabled && Animates && _yawGlide.IsActive && Math.Abs(_yawGlide.Velocity) < DriftHandoffSpeed)
            {
                _driftVelocity = _yawGlide.Velocity;
                _yawGlide.Stop();
                _drifting = true;
            }
        }
        else if (DriftWanted && !_yaw.IsMoving)
        {
            StepDrift(dt);
        }
        if (_pitchGlide.IsActive)
        {
            var pitch = _pitch.Value + _pitchGlide.Step(dt);
            _pitch.Jump(pitch);
            if (pitch < PitchMin || pitch > PitchMax)
            {
                var velocity = _pitchGlide.Velocity;
                _pitchGlide.Stop();
                _pitch.SpringTo(Math.Clamp(pitch, PitchMin, PitchMax), PitchReturnSpring, velocity);
            }
        }
        _yaw.Step(dt);
        _pitch.Step(dt);
        _zoom.Step(dt);
        _distance.Step(dt);
        _tx.Step(dt);
        _ty.Step(dt);
        _tz.Step(dt);
        if (_yaw.Value != y0 || _pitch.Value != p0 || _zoom.Value != z0 || _distance.Value != d0 || _tx.Value != x0 ||
            _ty.Value != ty0 || _tz.Value != tz0)
        {
            Notify();
        }
        return IsMoving;
    }

    private void StepDrift(double dt)
    {
        if (!_drifting)
        {
            _drifting = true;
            _driftVelocity = 0;
        }
        var offset = ShowpieceProjection.WrapAngle(_yaw.Value - DriftCenter);
        if (offset > DriftHalfRange) _driftDirection = -1;
        else if (offset < -DriftHalfRange) _driftDirection = 1;
        else if (Math.Abs(_driftVelocity) > 1e-6) _driftDirection = Math.Sign(_driftVelocity);
        var target = _driftDirection * DriftSpeed;
        var tau = Math.Max(1e-3, DriftTimeConstant);
        var decay = Math.Exp(-dt / tau);
        _yaw.Jump(_yaw.Value + target * dt + (_driftVelocity - target) * tau * (1 - decay));
        _driftVelocity = target + (_driftVelocity - target) * decay;
    }

    private void Notify()
    {
        Version++;
        Changed?.Invoke();
    }
}
