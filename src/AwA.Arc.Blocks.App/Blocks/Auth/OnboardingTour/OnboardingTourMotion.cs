using System;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Blocks;

/// <summary>Visual mode of the single morphing shell inside <see cref="OnboardingTour"/>.</summary>
internal enum TourShellMode
{
    Card,
    Minimized,
    Tour,
}

/// <summary>Computed tooltip anchor placement relative to the active <c>data-tour</c> target.</summary>
internal readonly record struct TourPlacementResult(
    float X,
    float Y,
    float Width,
    float Height,
    bool PlacedAbove);

/// <summary>
/// Closed-form single-axis damped spring channel for zero-allocation 60 Hz UI morphs.
/// Uses <see cref="ArcMotionPresets.Morph"/> / <see cref="ArcMotionPresets.Smooth"/> physics.
/// </summary>
internal struct TourSpringChannel
{
    public float Value;
    public float Target;
    public float Velocity;

    public bool IsMoving(float posEps = 0.25f, float velEps = 1.5f)
        => MathF.Abs(Target - Value) > posEps || MathF.Abs(Velocity) > velEps;

    public void Jump(float value)
    {
        Value = value;
        Target = value;
        Velocity = 0f;
    }

    public void SetTarget(float target, bool animate)
    {
        Target = target;
        if (!animate)
        {
            Value = target;
            Velocity = 0f;
        }
    }

    public bool Step(float dt, in SpringSpec spec, float posEps = 0.25f, float velEps = 1.5f)
    {
        float dx = Value - Target;
        if (MathF.Abs(dx) <= posEps && MathF.Abs(Velocity) <= velEps)
        {
            Value = Target;
            Velocity = 0f;
            return false;
        }

        // Exact closed-form step preserves momentum across arbitrary dt without instability.
        var (nextDx, nextVel) = SpringSolver.Evaluate(spec, dx, Velocity, dt);
        Value = Target + (float)nextDx;
        Velocity = (float)nextVel;

        if (MathF.Abs(Value - Target) <= posEps && MathF.Abs(Velocity) <= velEps)
        {
            Value = Target;
            Velocity = 0f;
            return false;
        }
        return true;
    }
}

/// <summary>
/// Single unified motion &amp; layout geometry engine for <see cref="OnboardingTour"/>:
/// carries the single shell's (X, Y, Width, Height, Radius), the iris spotlight's
/// (X, Y, Width, Height, Radius, ScrimOpacity), and the progress ring sweep + completion tick.
/// Zero heap allocations per frame and zero idle ticks once settled.
/// </summary>
internal sealed class OnboardingTourMotionEngine
{
    public const float EdgePadding = 16f;
    public const float CompactEdgePadding = 12f;
    public const float TargetGap = 12f;
    public const float SpotlightPad = 6f;

    public const float CardRadius = 16f;
    public const float PillRadius = 22f;
    public const float TooltipRadius = 14f;
    public const float SpotlightTargetRadius = 10f;

    public const float PillHeight = 44f;

    private TourSpringChannel _shellX;
    private TourSpringChannel _shellY;
    private TourSpringChannel _shellW;
    private TourSpringChannel _shellH;
    private TourSpringChannel _shellR;
    private float _shellFadeOpacity = 1f;
    private float _shellFadeTarget = 1f;

    private TourSpringChannel _irisX;
    private TourSpringChannel _irisY;
    private TourSpringChannel _irisW;
    private TourSpringChannel _irisH;
    private TourSpringChannel _irisR;
    private float _scrimOpacity;
    private float _scrimTarget;

    private TourSpringChannel _ringRatio;
    private float _ringTickProgress;
    private float _ringTickDelay;
    private bool _ringAllDone;

    private bool _shellInitialized;
    private bool _irisInitialized;

    public bool ShellInitialized => _shellInitialized;
    public bool IrisInitialized => _irisInitialized;

    public Rect ShellRect => new(_shellX.Value, _shellY.Value, MathF.Max(1f, _shellW.Value), MathF.Max(1f, _shellH.Value));
    public float ShellRadius => MathF.Max(0f, _shellR.Value);
    public float ShellFadeOpacity => Math.Clamp(_shellFadeOpacity, 0f, 1f);

    public Rect IrisRect => new(_irisX.Value, _irisY.Value, MathF.Max(0f, _irisW.Value), MathF.Max(0f, _irisH.Value));
    public float IrisRadius => MathF.Max(0f, _irisR.Value);
    public float ScrimOpacity => Math.Clamp(_scrimOpacity, 0f, 1f);

    public float RingRatio => Math.Clamp(_ringRatio.Value, 0f, 1f);
    public float RingTickProgress => Math.Clamp(_ringTickProgress, 0f, 1f);
    public bool RingAllDone => _ringAllDone;

    public bool IsShellMoving =>
        _shellX.IsMoving() || _shellY.IsMoving() || _shellW.IsMoving() || _shellH.IsMoving() || _shellR.IsMoving(0.1f, 0.5f);

    public bool IsIrisMoving =>
        _irisX.IsMoving() || _irisY.IsMoving() || _irisW.IsMoving() || _irisH.IsMoving() || _irisR.IsMoving(0.1f, 0.5f)
        || MathF.Abs(_scrimTarget - _scrimOpacity) > 0.005f;

    public bool IsRingMoving =>
        _ringRatio.IsMoving(0.001f, 0.005f)
        || (_ringAllDone && (_ringTickDelay > 0f || _ringTickProgress < 0.999f))
        || (!_ringAllDone && _ringTickProgress > 0.001f);

    public bool IsFadeMoving => MathF.Abs(_shellFadeTarget - _shellFadeOpacity) > 0.005f;

    public bool IsAnimating => IsShellMoving || IsIrisMoving || IsRingMoving || IsFadeMoving;

    public void CaptureShellGeometry(Rect currentRect, float currentRadius)
    {
        if (currentRect.Width <= 1f || currentRect.Height <= 1f) return;
        _shellX.Value = currentRect.Left;
        _shellY.Value = currentRect.Top;
        _shellW.Value = currentRect.Width;
        _shellH.Value = currentRect.Height;
        _shellR.Value = currentRadius;
        _shellInitialized = true;
    }

    public void SetShellTarget(Rect target, float radius, ArcMotionLevel motionLevel, bool triggerReducedFade = false)
    {
        bool spring = motionLevel == ArcMotionLevel.Full && _shellInitialized;
        if (!_shellInitialized)
        {
            _shellX.Jump(target.Left);
            _shellY.Jump(target.Top);
            _shellW.Jump(target.Width);
            _shellH.Jump(target.Height);
            _shellR.Jump(radius);
            _shellFadeOpacity = 1f;
            _shellFadeTarget = 1f;
            _shellInitialized = true;
            return;
        }

        _shellX.SetTarget(target.Left, spring);
        _shellY.SetTarget(target.Top, spring);
        _shellW.SetTarget(target.Width, spring);
        _shellH.SetTarget(target.Height, spring);
        _shellR.SetTarget(radius, spring);

        if (motionLevel == ArcMotionLevel.Reduced && triggerReducedFade)
        {
            _shellFadeOpacity = 0.35f;
            _shellFadeTarget = 1f;
        }
        else
        {
            _shellFadeOpacity = 1f;
            _shellFadeTarget = 1f;
        }
    }

    public void SetIrisOpen(Size frameSize, ArcMotionLevel motionLevel)
    {
        float w = MathF.Max(1f, frameSize.Width);
        float h = MathF.Max(1f, frameSize.Height);
        var fullRect = new Rect(-4f, -4f, w + 8f, h + 8f);
        bool spring = motionLevel == ArcMotionLevel.Full && _irisInitialized;

        if (!_irisInitialized)
        {
            _irisX.Jump(fullRect.Left);
            _irisY.Jump(fullRect.Top);
            _irisW.Jump(fullRect.Width);
            _irisH.Jump(fullRect.Height);
            _irisR.Jump(14f);
            _scrimOpacity = 0f;
            _scrimTarget = 0f;
            _irisInitialized = true;
            return;
        }

        _irisX.SetTarget(fullRect.Left, spring);
        _irisY.SetTarget(fullRect.Top, spring);
        _irisW.SetTarget(fullRect.Width, spring);
        _irisH.SetTarget(fullRect.Height, spring);
        _irisR.SetTarget(14f, spring);
        _scrimTarget = 0f;
        if (motionLevel == ArcMotionLevel.Off)
        {
            _scrimOpacity = 0f;
        }
    }

    public void SetIrisTarget(Rect targetRect, Size frameSize, ArcMotionLevel motionLevel)
    {
        float pad = SpotlightPad;
        float w = MathF.Max(1f, frameSize.Width);
        float h = MathF.Max(1f, frameSize.Height);
        float x = Math.Clamp(targetRect.Left - pad, 2f, MathF.Max(2f, w - 4f));
        float y = Math.Clamp(targetRect.Top - pad, 2f, MathF.Max(2f, h - 4f));
        float rw = MathF.Min(w - x - 2f, MathF.Max(20f, targetRect.Width + pad * 2f));
        float rh = MathF.Min(h - y - 2f, MathF.Max(20f, targetRect.Height + pad * 2f));

        if (!_irisInitialized)
        {
            // Seed open at full frame so the iris closes smoothly onto the first target!
            if (motionLevel == ArcMotionLevel.Full)
            {
                _irisX.Jump(-4f);
                _irisY.Jump(-4f);
                _irisW.Jump(w + 8f);
                _irisH.Jump(h + 8f);
                _irisR.Jump(14f);
                _scrimOpacity = 0f;
            }
            else
            {
                _irisX.Jump(x);
                _irisY.Jump(y);
                _irisW.Jump(rw);
                _irisH.Jump(rh);
                _irisR.Jump(SpotlightTargetRadius);
                _scrimOpacity = motionLevel == ArcMotionLevel.Off ? 1f : 0f;
            }
            _irisInitialized = true;
        }

        bool spring = motionLevel == ArcMotionLevel.Full;
        _irisX.SetTarget(x, spring);
        _irisY.SetTarget(y, spring);
        _irisW.SetTarget(rw, spring);
        _irisH.SetTarget(rh, spring);
        _irisR.SetTarget(SpotlightTargetRadius, spring);
        _scrimTarget = 1f;

        if (motionLevel == ArcMotionLevel.Off)
        {
            _scrimOpacity = 1f;
        }
    }

    public void SetRingTarget(float ratio, bool allDone, ArcMotionLevel motionLevel, bool animate)
    {
        float clamped = Math.Clamp(ratio, 0f, 1f);
        bool becameAllDone = allDone && !_ringAllDone;
        _ringAllDone = allDone;
        bool useSpring = animate && motionLevel == ArcMotionLevel.Full;
        _ringRatio.SetTarget(clamped, useSpring);

        if (!useSpring)
        {
            _ringTickDelay = 0f;
            _ringTickProgress = allDone ? 1f : 0f;
        }
        else if (becameAllDone)
        {
            _ringTickDelay = 0.12f;
            _ringTickProgress = 0f;
        }
    }

    public bool Step(float dt)
    {
        dt = Math.Clamp(dt, 0.001f, 0.05f);
        bool active = false;

        // 1. Single shell morph spring (ArcMotionPresets.Morph for position/size, Smooth for radius)
        var morph = ArcMotionPresets.Morph;
        var smooth = ArcMotionPresets.Smooth;
        if (_shellX.Step(dt, morph)) active = true;
        if (_shellY.Step(dt, morph)) active = true;
        if (_shellW.Step(dt, morph)) active = true;
        if (_shellH.Step(dt, morph)) active = true;
        if (_shellR.Step(dt, smooth, 0.1f, 0.5f)) active = true;

        // Short fade for Reduced motion shell transitions (~120ms)
        if (MathF.Abs(_shellFadeTarget - _shellFadeOpacity) > 0.005f)
        {
            float step = dt / 0.12f;
            _shellFadeOpacity = _shellFadeOpacity < _shellFadeTarget
                ? MathF.Min(_shellFadeTarget, _shellFadeOpacity + step)
                : MathF.Max(_shellFadeTarget, _shellFadeOpacity - step);
            if (MathF.Abs(_shellFadeTarget - _shellFadeOpacity) > 0.005f) active = true;
        }

        // 2. Iris spotlight closing/following/opening spring
        if (_irisX.Step(dt, smooth)) active = true;
        if (_irisY.Step(dt, smooth)) active = true;
        if (_irisW.Step(dt, smooth)) active = true;
        if (_irisH.Step(dt, smooth)) active = true;
        if (_irisR.Step(dt, smooth, 0.1f, 0.5f)) active = true;

        if (MathF.Abs(_scrimTarget - _scrimOpacity) > 0.005f)
        {
            float fadeDuration = _scrimTarget > _scrimOpacity ? 0.18f : 0.16f;
            float step = dt / fadeDuration;
            _scrimOpacity = _scrimOpacity < _scrimTarget
                ? MathF.Min(_scrimTarget, _scrimOpacity + step)
                : MathF.Max(_scrimTarget, _scrimOpacity - step);
            if (MathF.Abs(_scrimTarget - _scrimOpacity) > 0.005f) active = true;
        }

        // 3. Spring progress ring sweep + stroke-drawn completion tick
        if (_ringRatio.Step(dt, smooth, 0.001f, 0.005f)) active = true;
        if (_ringAllDone)
        {
            if (_ringTickDelay > 0f)
            {
                _ringTickDelay = MathF.Max(0f, _ringTickDelay - dt);
                active = true;
            }
            else if (_ringTickProgress < 1f)
            {
                _ringTickProgress = MathF.Min(1f, _ringTickProgress + dt / 0.28f);
                if (_ringTickProgress < 1f) active = true;
            }
        }
        else if (_ringTickProgress > 0f)
        {
            _ringTickProgress = MathF.Max(0f, _ringTickProgress - dt / 0.14f);
            if (_ringTickProgress > 0f) active = true;
        }

        return active;
    }

    public static Rect ComputeCardRect(Size frameSize, float contentHeight)
    {
        float pad = frameSize.Width < 520f ? CompactEdgePadding : EdgePadding;
        float w = MathF.Min(324f, MathF.Max(220f, frameSize.Width - pad * 2f));
        float h = MathF.Min(MathF.Max(180f, contentHeight), MathF.Max(180f, frameSize.Height - pad * 2f));
        float x = MathF.Max(pad, frameSize.Width - w - pad);
        float y = MathF.Max(pad, frameSize.Height - h - pad);
        return new Rect(x, y, w, h);
    }

    public static Rect ComputePillRect(Size frameSize)
    {
        float pad = frameSize.Width < 520f ? CompactEdgePadding : EdgePadding;
        float w = MathF.Min(176f, MathF.Max(136f, frameSize.Width - pad * 2f));
        float h = PillHeight;
        float x = MathF.Max(pad, frameSize.Width - w - pad);
        float y = MathF.Max(pad, frameSize.Height - h - pad);
        return new Rect(x, y, w, h);
    }

    /// <summary>
    /// Computes target-anchored tooltip coordinates: places below the target by default, flips above
    /// if there is insufficient room below, and clamps cleanly within the frame edges.
    /// </summary>
    public static TourPlacementResult ComputeTooltipPlacement(Rect targetRect, Size frameSize, float tooltipHeight)
    {
        float pad = frameSize.Width < 520f ? CompactEdgePadding : EdgePadding;
        float w = MathF.Min(312f, MathF.Max(224f, frameSize.Width - pad * 2f));
        float h = MathF.Min(MathF.Max(148f, tooltipHeight), MathF.Max(148f, frameSize.Height - pad * 2f));

        float belowY = targetRect.Bottom + TargetGap;
        float aboveY = targetRect.Top - TargetGap - h;
        float spaceBelow = frameSize.Height - pad - targetRect.Bottom - TargetGap;
        float spaceAbove = targetRect.Top - pad - TargetGap;

        bool placeAbove = false;
        float y;
        if (spaceBelow >= h)
        {
            y = belowY;
            placeAbove = false;
        }
        else if (spaceAbove >= h || spaceAbove > spaceBelow)
        {
            y = aboveY;
            placeAbove = true;
        }
        else
        {
            y = belowY;
            placeAbove = false;
        }

        // Horizontally align centered on target, then clamp cleanly to frame bounds
        float preferredX = targetRect.Left + (targetRect.Width - w) * 0.5f;
        float maxX = MathF.Max(pad, frameSize.Width - w - pad);
        float maxY = MathF.Max(pad, frameSize.Height - h - pad);
        float clampedX = Math.Clamp(preferredX, pad, maxX);
        float clampedY = Math.Clamp(y, pad, maxY);

        return new TourPlacementResult(clampedX, clampedY, w, h, placeAbove);
    }
}
