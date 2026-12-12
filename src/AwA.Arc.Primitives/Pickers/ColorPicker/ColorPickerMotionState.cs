using System;
using AwA.Arc.Motion;

namespace AwA.Arc;

/// <summary>
/// Per-instance spring simulation for <see cref="ColorPicker"/> thumbs (Area 2D, Hue, Alpha),
/// thumb hold scales, keyboard edge kicks (P13), rubber-band stretch, and the WCAG contrast ratio counter.
/// <para>
/// Steps deterministically in O(1) with zero heap allocations and reports <see cref="IsSettled"/> so the
/// owning <see cref="ColorPicker"/> stops its <c>UIClock</c> timer the instant every spring rests.
/// </para>
/// </summary>
internal sealed class ColorPickerMotionState
{
    private const double PosEpsilon = 0.0005;
    private const double VelEpsilon = 0.005;
    private const double RatioPosEpsilon = 0.005;
    private const double RatioVelEpsilon = 0.02;

    private Spring1D _areaX;
    private Spring1D _areaY;
    private Spring1D _areaScale;
    private Spring1D _areaKickX;
    private Spring1D _areaKickY;

    private Spring1D _hueX;
    private Spring1D _hueScale;
    private Spring1D _hueKickX;

    private Spring1D _alphaX;
    private Spring1D _alphaScale;
    private Spring1D _alphaKickX;

    private Spring1D _ratio;

    public double AreaOverflowX;
    public double AreaOverflowY;
    public double HueOverflowX;
    public double AlphaOverflowX;

    public bool AreaActive;
    public bool HueActive;
    public bool AlphaActive;

    public double AreaX => _areaX.Value;
    public double AreaY => _areaY.Value;
    public double AreaScale => _areaScale.Value;
    public double AreaKickX => _areaKickX.Value;
    public double AreaKickY => _areaKickY.Value;

    public double HueX => _hueX.Value;
    public double HueScale => _hueScale.Value;
    public double HueKickX => _hueKickX.Value;

    public double AlphaX => _alphaX.Value;
    public double AlphaScale => _alphaScale.Value;
    public double AlphaKickX => _alphaKickX.Value;

    public double ShownRatio => _ratio.Value;

    public bool IsAnyDragging => AreaActive || HueActive || AlphaActive;

    public bool IsSettled =>
        _areaX.IsSettled(PosEpsilon, VelEpsilon) &&
        _areaY.IsSettled(PosEpsilon, VelEpsilon) &&
        _areaScale.IsSettled(PosEpsilon, VelEpsilon) &&
        _areaKickX.IsSettled(0.05, 0.2) &&
        _areaKickY.IsSettled(0.05, 0.2) &&
        _hueX.IsSettled(PosEpsilon, VelEpsilon) &&
        _hueScale.IsSettled(PosEpsilon, VelEpsilon) &&
        _hueKickX.IsSettled(0.05, 0.2) &&
        _alphaX.IsSettled(PosEpsilon, VelEpsilon) &&
        _alphaScale.IsSettled(PosEpsilon, VelEpsilon) &&
        _alphaKickX.IsSettled(0.05, 0.2) &&
        _ratio.IsSettled(RatioPosEpsilon, RatioVelEpsilon);

    public void SnapAll(ColorPickerHsva hsva, double contrastRatio)
    {
        _areaX.Snap(hsva.S);
        _areaY.Snap(1.0 - hsva.V);
        _areaScale.Snap(1.0);
        _areaKickX.Snap(0.0);
        _areaKickY.Snap(0.0);

        _hueX.Snap(Math.Clamp(hsva.H / 360.0, 0.0, 1.0));
        _hueScale.Snap(1.0);
        _hueKickX.Snap(0.0);

        _alphaX.Snap(Math.Clamp(hsva.A, 0.0, 1.0));
        _alphaScale.Snap(1.0);
        _alphaKickX.Snap(0.0);

        _ratio.Snap(contrastRatio);

        AreaOverflowX = 0.0;
        AreaOverflowY = 0.0;
        HueOverflowX = 0.0;
        AlphaOverflowX = 0.0;
    }

    public void SetTargets(ColorPickerHsva hsva, double contrastRatio, bool animate)
    {
        double areaTargetX = hsva.S;
        double areaTargetY = 1.0 - hsva.V;
        double hueTargetX = Math.Clamp(hsva.H / 360.0, 0.0, 1.0);
        double alphaTargetX = Math.Clamp(hsva.A, 0.0, 1.0);

        if (!animate)
        {
            _areaX.Snap(areaTargetX);
            _areaY.Snap(areaTargetY);
            _hueX.Snap(hueTargetX);
            _alphaX.Snap(alphaTargetX);
            _ratio.Snap(contrastRatio);
            _areaScale.Snap(AreaActive ? 1.2 : 1.0);
            _hueScale.Snap(HueActive ? 1.2 : 1.0);
            _alphaScale.Snap(AlphaActive ? 1.2 : 1.0);
            return;
        }

        _areaX.Target = areaTargetX;
        _areaY.Target = areaTargetY;
        _hueX.Target = hueTargetX;
        _alphaX.Target = alphaTargetX;
        _ratio.Target = contrastRatio;
        _areaScale.Target = AreaActive ? 1.2 : 1.0;
        _hueScale.Target = HueActive ? 1.2 : 1.0;
        _alphaScale.Target = AlphaActive ? 1.2 : 1.0;
    }

    public void KickArea(int dirX, int dirY, bool animate)
    {
        if (!animate) return;
        if (dirX != 0) _areaKickX.Kick(dirX * 140.0);
        if (dirY != 0) _areaKickY.Kick(dirY * 140.0);
    }

    public void KickHue(int dir, bool animate)
    {
        if (!animate || dir == 0) return;
        _hueKickX.Kick(dir * 140.0);
    }

    public void KickAlpha(int dir, bool animate)
    {
        if (!animate || dir == 0) return;
        _alphaKickX.Kick(dir * 140.0);
    }

    /// <summary>Advances all springs by <paramref name="dtSeconds"/>. Returns true if any spring is still moving.</summary>
    public bool Step(double dtSeconds)
    {
        double dt = Math.Clamp(dtSeconds, 0.001, 0.05);
        var areaSpec = AreaActive ? ColorPickerTokens.DragSpring : ColorPickerTokens.ThumbSpring;
        var hueSpec = HueActive ? ColorPickerTokens.DragSpring : ColorPickerTokens.ThumbSpring;
        var alphaSpec = AlphaActive ? ColorPickerTokens.DragSpring : ColorPickerTokens.ThumbSpring;

        bool active = false;
        active |= _areaX.Step(dt, areaSpec, PosEpsilon, VelEpsilon);
        active |= _areaY.Step(dt, areaSpec, PosEpsilon, VelEpsilon);
        active |= _areaScale.Step(dt, ColorPickerTokens.ScaleSpring, PosEpsilon, VelEpsilon);
        active |= _areaKickX.Step(dt, ColorPickerTokens.KickSpring, 0.05, 0.2);
        active |= _areaKickY.Step(dt, ColorPickerTokens.KickSpring, 0.05, 0.2);

        active |= _hueX.Step(dt, hueSpec, PosEpsilon, VelEpsilon);
        active |= _hueScale.Step(dt, ColorPickerTokens.ScaleSpring, PosEpsilon, VelEpsilon);
        active |= _hueKickX.Step(dt, ColorPickerTokens.KickSpring, 0.05, 0.2);

        active |= _alphaX.Step(dt, alphaSpec, PosEpsilon, VelEpsilon);
        active |= _alphaScale.Step(dt, ColorPickerTokens.ScaleSpring, PosEpsilon, VelEpsilon);
        active |= _alphaKickX.Step(dt, ColorPickerTokens.KickSpring, 0.05, 0.2);

        active |= _ratio.Step(dt, ColorPickerTokens.ThumbSpring, RatioPosEpsilon, RatioVelEpsilon);
        return active;
    }

    private struct Spring1D
    {
        public double Value;
        public double Velocity;
        public double Target;

        public void Snap(double v)
        {
            Value = v;
            Target = v;
            Velocity = 0.0;
        }

        public void Kick(double impulseVelocity)
        {
            Value = 0.0;
            Target = 0.0;
            Velocity = impulseVelocity;
        }

        public readonly bool IsSettled(double posEps, double velEps) =>
            Math.Abs(Target - Value) <= posEps && Math.Abs(Velocity) <= velEps;

        public bool Step(double dt, in SpringSpec spec, double posEps, double velEps)
        {
            if (IsSettled(posEps, velEps))
            {
                Value = Target;
                Velocity = 0.0;
                return false;
            }
            double x0 = Value - Target;
            var (dx, v) = SpringSolver.Evaluate(in spec, x0, Velocity, dt);
            Value = Target + dx;
            Velocity = v;
            if (IsSettled(posEps, velEps))
            {
                Value = Target;
                Velocity = 0.0;
                return false;
            }
            return true;
        }
    }
}
