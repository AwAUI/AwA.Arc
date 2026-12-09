using System;
using System.Collections.Generic;
using AwA.Arc.Motion;

namespace AwA.Arc.Special;

/// <summary>
/// Per-layer enter/exit motion channel mirroring <c>TKCode.Arc.MorphNavLayerMotion</c>:
/// opacity on a short cubic-bezier tween (with optional enter delay), offset or scale on a spring
/// (<see cref="MorphNavTokens.SlideSpring"/>), and blur proportional to <c>(1 - opacity)</c> in Full motion.
/// Reduced motion preserves the fade only (no travel, scale, or blur); Off jumps immediately.
/// </summary>
internal sealed class MorphNavLayerAnim
{
    private double _opacityStart = 1.0;
    private double _opacityTarget = 1.0;
    private double _opacityDelay;
    private double _opacityDuration;
    private double _opacityElapsed;
    private bool _opacityAnimating;

    private double _xVel;
    private double _yVel;
    private double _scaleVel;
    private double _targetX;
    private double _targetY;
    private double _targetScale = 1.0;

    public MorphNavLayerAnim(bool scales, bool initiallyShown)
    {
        Scales = scales;
        IsShown = initiallyShown;
        Opacity = initiallyShown ? 1.0 : 0.0;
        _opacityStart = Opacity;
        _opacityTarget = Opacity;
        Scale = 1.0;
        _targetScale = 1.0;
    }

    public bool Scales { get; }
    public bool IsShown { get; private set; }
    public double Opacity { get; private set; }
    public double OffsetX { get; private set; }
    public double OffsetY { get; private set; }
    public double Scale { get; private set; }
    public double Blur { get; private set; }

    public bool IsVisible => IsShown || Opacity > 0.002;
    public bool IsHitTestVisible => IsShown;

    public void JumpRest(bool shown)
    {
        IsShown = shown;
        Opacity = shown ? 1.0 : 0.0;
        _opacityStart = Opacity;
        _opacityTarget = Opacity;
        _opacityAnimating = false;
        _opacityDelay = 0.0;
        _opacityDuration = 0.0;
        _opacityElapsed = 0.0;
        OffsetX = 0.0;
        OffsetY = 0.0;
        _targetX = 0.0;
        _targetY = 0.0;
        _xVel = 0.0;
        _yVel = 0.0;
        Scale = 1.0;
        _targetScale = 1.0;
        _scaleVel = 0.0;
        Blur = 0.0;
    }

    public void Show(double fromX, double fromY, double fromScale, double delaySec, ArcMotionLevel motion)
    {
        bool wasShownAndSettled = IsShown && !_opacityAnimating && Opacity >= 0.999
                                  && Math.Abs(OffsetX) < 0.01 && Math.Abs(OffsetY) < 0.01
                                  && Math.Abs(Scale - 1.0) < 0.001;
        IsShown = true;
        if (wasShownAndSettled)
        {
            return;
        }

        if (motion == ArcMotionLevel.Off)
        {
            JumpRest(shown: true);
            return;
        }

        bool full = motion == ArcMotionLevel.Full;
        if (Opacity <= 0.001 && !_opacityAnimating)
        {
            OffsetX = full ? fromX : 0.0;
            OffsetY = full ? fromY : 0.0;
            Scale = full && Scales ? fromScale : 1.0;
            _xVel = 0.0;
            _yVel = 0.0;
            _scaleVel = 0.0;
        }
        else if (!full)
        {
            OffsetX = 0.0;
            OffsetY = 0.0;
            Scale = 1.0;
            _xVel = 0.0;
            _yVel = 0.0;
            _scaleVel = 0.0;
        }

        _targetX = 0.0;
        _targetY = 0.0;
        _targetScale = 1.0;
        StartOpacityTween(1.0, MorphNavTokens.EnterFadeSec, full ? delaySec : 0.0);
        UpdateBlur(motion);
    }

    public void Hide(double toX, double toY, double toScale, double fadeSec, ArcMotionLevel motion)
    {
        IsShown = false;
        if (motion == ArcMotionLevel.Off)
        {
            JumpRest(shown: false);
            return;
        }

        bool full = motion == ArcMotionLevel.Full;
        _targetX = full ? toX : 0.0;
        _targetY = full ? toY : 0.0;
        _targetScale = full && Scales ? toScale : 1.0;
        if (!full)
        {
            OffsetX = 0.0;
            OffsetY = 0.0;
            Scale = 1.0;
            _xVel = 0.0;
            _yVel = 0.0;
            _scaleVel = 0.0;
        }
        StartOpacityTween(0.0, fadeSec, delaySec: 0.0);
        UpdateBlur(motion);
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        bool moving = false;

        if (_opacityAnimating)
        {
            _opacityElapsed += dt;
            if (_opacityElapsed <= _opacityDelay)
            {
                moving = true;
            }
            else
            {
                double t = _opacityDuration > 1e-6
                    ? Math.Clamp((_opacityElapsed - _opacityDelay) / _opacityDuration, 0.0, 1.0)
                    : 1.0;
                double eased = MorphNavTokens.EaseStandard(t);
                Opacity = _opacityStart + (_opacityTarget - _opacityStart) * eased;
                if (t >= 1.0)
                {
                    Opacity = _opacityTarget;
                    _opacityAnimating = false;
                }
                else
                {
                    moving = true;
                }
            }
        }

        if (motion == ArcMotionLevel.Full)
        {
            if (Scales)
            {
                double scale = Scale;
                if (ArcSpecialParts.StepSpring(ref scale, ref _scaleVel, _targetScale, dt, MorphNavTokens.SlideSpring))
                {
                    moving = true;
                }
                Scale = scale;
            }
            else
            {
                double ox = OffsetX;
                double oy = OffsetY;
                if (ArcSpecialParts.StepSpring(ref ox, ref _xVel, _targetX, dt, MorphNavTokens.SlideSpring))
                {
                    moving = true;
                }
                if (ArcSpecialParts.StepSpring(ref oy, ref _yVel, _targetY, dt, MorphNavTokens.SlideSpring))
                {
                    moving = true;
                }
                OffsetX = ox;
                OffsetY = oy;
            }
        }
        else
        {
            OffsetX = 0.0;
            OffsetY = 0.0;
            Scale = 1.0;
            _xVel = 0.0;
            _yVel = 0.0;
            _scaleVel = 0.0;
        }

        UpdateBlur(motion);
        return moving;
    }

    private void StartOpacityTween(double target, double durationSec, double delaySec)
    {
        _opacityStart = Opacity;
        _opacityTarget = target;
        _opacityDelay = Math.Max(0.0, delaySec);
        _opacityDuration = Math.Max(0.001, durationSec);
        _opacityElapsed = 0.0;
        _opacityAnimating = Math.Abs(Opacity - target) > 0.0005 || _opacityDelay > 0.0;
    }

    private void UpdateBlur(ArcMotionLevel motion)
    {
        double op = Math.Clamp(Opacity, 0.0, 1.0);
        Blur = motion == ArcMotionLevel.Full && op < 0.999
            ? MorphNavTokens.BlurPx * (1.0 - op)
            : 0.0;
    }
}

/// <summary>
/// Pure-math animation engine for <see cref="MorphNav"/> driving surface morphing (size + corner radius on
/// grow/shrink springs), shadow elevation, gliding item highlight, compact bar transition, brand name reveal,
/// bar ↔ search bar crossfade, overlapping directional panel slides, chevron flips, and press scales.
/// Zero DOM dependencies — deterministically stepped by <c>dt</c>.
/// </summary>
internal sealed class MorphNavAnimator
{
    // Surface size & corner radius
    private double _wVel;
    private double _hVel;
    private double _rVel;
    private double _targetW;
    private double _targetH = MorphNavTokens.BarHeight;
    private double _targetR = MorphNavTokens.BarHeight * 0.5;
    private SpringSpec _surfaceSpring = MorphNavTokens.GrowSpring;
    private bool _surfaceInitialized;
    private bool _surfaceMorphing;

    // Shadow elevation (0 = Raised, 1 = Floating)
    private double _shadowStart;
    private double _shadowTarget;
    private double _shadowElapsed;
    private double _shadowDuration;
    private bool _shadowAnimating;

    // Gliding item highlight
    private double _hlXVel;
    private double _hlYVel;
    private double _hlWVel;
    private double _hlHVel;
    private double _hlTargetX;
    private double _hlTargetY;
    private double _hlTargetW;
    private double _hlTargetH;
    private double _hlOpStart;
    private double _hlOpTarget;
    private double _hlOpElapsed;
    private double _hlOpDuration;
    private bool _hlOpAnimating;
    private bool _hlGeometryMoving;

    // Compact bar morph (0 = Full, 1 = Compact)
    private double _compactVel;
    private double _compactTarget;
    private bool _compactMoving;

    // Brand name reveal (1 = shown, 0 = folded away in compact or collapsed)
    private double _brandVel;
    private double _brandTarget = 1.0;
    private bool _brandMoving;
    private double _brandOpStart = 1.0;
    private double _brandOpTarget = 1.0;
    private double _brandOpDelay;
    private double _brandOpDuration;
    private double _brandOpElapsed;
    private bool _brandOpAnimating;

    // Press scales (search tool, close search tool, primary action)
    private double _searchPressVel;
    private double _searchPressTarget = 1.0;
    private double _closePressVel;
    private double _closePressTarget = 1.0;
    private double _actionPressVel;
    private double _actionPressTarget = 1.0;

    // Per-trigger chevron rotation angles (degrees: 0 closed -> 180 open)
    private readonly List<double> _chevronAngles = new();
    private readonly List<double> _chevronVels = new();
    private readonly List<double> _chevronTargets = new();
    private double _menuChevronAngle;
    private double _menuChevronVel;
    private double _menuChevronTarget;

    // Layers
    public MorphNavLayerAnim BarLayer { get; } = new(scales: true, initiallyShown: true);
    public MorphNavLayerAnim SearchBarLayer { get; } = new(scales: true, initiallyShown: false);
    public MorphNavLayerAnim SearchFaceLayer { get; } = new(scales: false, initiallyShown: false);
    public MorphNavLayerAnim MenuFaceLayer { get; } = new(scales: false, initiallyShown: false);

    private readonly Dictionary<string, MorphNavLayerAnim> _panelFaces = new(StringComparer.Ordinal);

    // Public read-only state
    public double SurfaceWidth { get; private set; }
    public double SurfaceHeight { get; private set; } = MorphNavTokens.BarHeight;
    public double SurfaceRadius { get; private set; } = MorphNavTokens.BarHeight * 0.5;
    public double TargetSurfaceWidth => _targetW;
    public double TargetSurfaceHeight => _targetH;
    public double TargetSurfaceRadius => _targetR;
    public bool IsSurfaceMorphing => _surfaceMorphing;
    public SpringSpec LastSurfaceSpring => _surfaceSpring;

    public double ShadowElevation { get; private set; }

    public bool HasHighlight { get; private set; }
    public double HighlightX { get; private set; }
    public double HighlightY { get; private set; }
    public double HighlightW { get; private set; }
    public double HighlightH { get; private set; }
    public double HighlightOpacity { get; private set; }

    public double CompactProgress { get; private set; }
    public double BrandRevealAmount { get; private set; } = 1.0;
    public double BrandRevealOpacity { get; private set; } = 1.0;

    public double SearchPressScale { get; private set; } = 1.0;
    public double ClosePressScale { get; private set; } = 1.0;
    public double ActionPressScale { get; private set; } = 1.0;
    public double MenuChevronAngle => _menuChevronAngle;

    /// <summary>Gets or creates the persistent face motion channel for a panel key.</summary>
    public MorphNavLayerAnim GetOrCreatePanelFace(string key)
    {
        if (!_panelFaces.TryGetValue(key, out var anim))
        {
            anim = new MorphNavLayerAnim(scales: false, initiallyShown: false);
            _panelFaces[key] = anim;
        }
        return anim;
    }

    public bool TryGetPanelFace(string key, out MorphNavLayerAnim? anim) =>
        _panelFaces.TryGetValue(key, out anim);

    public void EnsureTriggerCount(int count)
    {
        while (_chevronAngles.Count < count)
        {
            _chevronAngles.Add(0.0);
            _chevronVels.Add(0.0);
            _chevronTargets.Add(0.0);
        }
        while (_chevronAngles.Count > count)
        {
            int last = _chevronAngles.Count - 1;
            _chevronAngles.RemoveAt(last);
            _chevronVels.RemoveAt(last);
            _chevronTargets.RemoveAt(last);
        }
    }

    public double GetTriggerChevronAngle(int index) =>
        index >= 0 && index < _chevronAngles.Count ? _chevronAngles[index] : 0.0;

    public void SetTriggerOpen(int index, bool open, ArcMotionLevel motion)
    {
        if (index < 0 || index >= _chevronTargets.Count)
        {
            return;
        }
        double target = open ? 180.0 : 0.0;
        _chevronTargets[index] = target;
        if (motion != ArcMotionLevel.Full)
        {
            _chevronAngles[index] = target;
            _chevronVels[index] = 0.0;
        }
    }

    public void SetMenuOpen(bool open, ArcMotionLevel motion)
    {
        double target = open ? 180.0 : 0.0;
        _menuChevronTarget = target;
        if (motion != ArcMotionLevel.Full)
        {
            _menuChevronAngle = target;
            _menuChevronVel = 0.0;
        }
    }

    /// <summary>
    /// Points the single surface at <paramref name="width"/> × <paramref name="height"/> with
    /// <paramref name="radius"/>. Picks <see cref="MorphNavTokens.GrowSpring"/> when area increases and
    /// <see cref="MorphNavTokens.ShrinkSpring"/> when shrinking, preserving velocity across mid-flight retargets.
    /// </summary>
    public void MoveSurface(double width, double height, double radius, ArcMotionLevel motion, bool animate)
    {
        double w = Math.Round(Math.Max(1.0, width));
        double h = Math.Round(Math.Max(1.0, height));
        double r = Math.Max(0.0, radius);

        if (!_surfaceInitialized || !animate || motion != ArcMotionLevel.Full)
        {
            _surfaceInitialized = true;
            _targetW = w;
            _targetH = h;
            _targetR = r;
            SurfaceWidth = w;
            SurfaceHeight = h;
            SurfaceRadius = r;
            _wVel = 0.0;
            _hVel = 0.0;
            _rVel = 0.0;
            _surfaceMorphing = false;
            return;
        }

        if (Math.Abs(w - _targetW) < 0.05 && Math.Abs(h - _targetH) < 0.05 && Math.Abs(r - _targetR) < 0.05)
        {
            return;
        }

        bool grow = (w * h) > (_targetW * _targetH);
        _surfaceSpring = grow ? MorphNavTokens.GrowSpring : MorphNavTokens.ShrinkSpring;
        _targetW = w;
        _targetH = h;
        _targetR = r;
        _surfaceMorphing = true;
    }

    /// <summary>Animates shadow elevation between 0 (ShadowRaised) and 1 (ShadowFloating).</summary>
    public void SetShadowOpen(bool open, ArcMotionLevel motion, bool animate)
    {
        double target = open ? 1.0 : 0.0;
        if (!animate || motion == ArcMotionLevel.Off)
        {
            ShadowElevation = target;
            _shadowStart = target;
            _shadowTarget = target;
            _shadowAnimating = false;
            return;
        }
        if (Math.Abs(_shadowTarget - target) < 0.001 && (_shadowAnimating || Math.Abs(ShadowElevation - target) < 0.001))
        {
            return;
        }
        _shadowStart = ShadowElevation;
        _shadowTarget = target;
        _shadowElapsed = 0.0;
        _shadowDuration = motion == ArcMotionLevel.Full
            ? MorphNavTokens.ShadowTransitionSec
            : MorphNavTokens.ShadowReducedSec;
        _shadowAnimating = true;
    }

    /// <summary>Moves the gliding item highlight to the target rect, gliding on <see cref="MorphNavTokens.GlideSpring"/>.</summary>
    public void MoveHighlight(double x, double y, double w, double h, ArcMotionLevel motion, bool animate)
    {
        bool firstPlacement = !HasHighlight && HighlightOpacity <= 0.005;
        HasHighlight = true;

        if (!animate || firstPlacement || motion != ArcMotionLevel.Full)
        {
            HighlightX = x;
            HighlightY = y;
            HighlightW = w;
            HighlightH = h;
            _hlTargetX = x;
            _hlTargetY = y;
            _hlTargetW = w;
            _hlTargetH = h;
            _hlXVel = 0.0;
            _hlYVel = 0.0;
            _hlWVel = 0.0;
            _hlHVel = 0.0;
            _hlGeometryMoving = false;
        }
        else
        {
            _hlTargetX = x;
            _hlTargetY = y;
            _hlTargetW = w;
            _hlTargetH = h;
            _hlGeometryMoving = true;
        }

        if (motion == ArcMotionLevel.Off || !animate)
        {
            HighlightOpacity = 1.0;
            _hlOpStart = 1.0;
            _hlOpTarget = 1.0;
            _hlOpAnimating = false;
        }
        else if (Math.Abs(_hlOpTarget - 1.0) > 0.001 || HighlightOpacity < 0.999)
        {
            _hlOpStart = HighlightOpacity;
            _hlOpTarget = 1.0;
            _hlOpElapsed = 0.0;
            _hlOpDuration = MorphNavTokens.HighlightFadeSec;
            _hlOpAnimating = true;
        }
    }

    /// <summary>Fades out the gliding item highlight.</summary>
    public void HideHighlight(ArcMotionLevel motion)
    {
        if (!HasHighlight && HighlightOpacity <= 0.001)
        {
            return;
        }
        HasHighlight = false;
        if (motion == ArcMotionLevel.Off)
        {
            HighlightOpacity = 0.0;
            _hlOpStart = 0.0;
            _hlOpTarget = 0.0;
            _hlOpAnimating = false;
            return;
        }
        _hlOpStart = HighlightOpacity;
        _hlOpTarget = 0.0;
        _hlOpElapsed = 0.0;
        _hlOpDuration = MorphNavTokens.HighlightFadeSec;
        _hlOpAnimating = true;
    }

    /// <summary>Updates compact bar state and bare brand name state.</summary>
    public void SetCompactAndBare(bool compact, bool bare, ArcMotionLevel motion, bool animate)
    {
        double compactTarget = compact ? 1.0 : 0.0;
        if (!animate || motion != ArcMotionLevel.Full)
        {
            CompactProgress = compactTarget;
            _compactTarget = compactTarget;
            _compactVel = 0.0;
            _compactMoving = false;
        }
        else if (Math.Abs(_compactTarget - compactTarget) > 0.001)
        {
            _compactTarget = compactTarget;
            _compactMoving = true;
        }

        double brandTarget = bare ? 0.0 : 1.0;
        if (!animate || motion == ArcMotionLevel.Off)
        {
            BrandRevealAmount = brandTarget;
            _brandTarget = brandTarget;
            _brandVel = 0.0;
            _brandMoving = false;
            BrandRevealOpacity = brandTarget;
            _brandOpStart = brandTarget;
            _brandOpTarget = brandTarget;
            _brandOpAnimating = false;
        }
        else if (motion == ArcMotionLevel.Reduced)
        {
            BrandRevealAmount = brandTarget;
            _brandTarget = brandTarget;
            _brandVel = 0.0;
            _brandMoving = false;
            if (Math.Abs(_brandOpTarget - brandTarget) > 0.001)
            {
                _brandOpStart = BrandRevealOpacity;
                _brandOpTarget = brandTarget;
                _brandOpDelay = 0.0;
                _brandOpDuration = 0.140;
                _brandOpElapsed = 0.0;
                _brandOpAnimating = true;
            }
        }
        else
        {
            if (Math.Abs(_brandTarget - brandTarget) > 0.001)
            {
                _brandTarget = brandTarget;
                _brandMoving = true;
                _brandOpStart = BrandRevealOpacity;
                _brandOpTarget = brandTarget;
                _brandOpDelay = brandTarget > 0.5 ? MorphNavTokens.BrandNameFadeDelaySec : 0.0;
                _brandOpDuration = MorphNavTokens.BrandNameFadeSec;
                _brandOpElapsed = 0.0;
                _brandOpAnimating = true;
            }
        }
    }

    public void SetSearchPressed(bool pressed, ArcMotionLevel motion)
    {
        double target = pressed ? MorphNavTokens.ToolPressScale : 1.0;
        _searchPressTarget = target;
        if (motion != ArcMotionLevel.Full)
        {
            SearchPressScale = target;
            _searchPressVel = 0.0;
        }
    }

    public void SetClosePressed(bool pressed, ArcMotionLevel motion)
    {
        double target = pressed ? MorphNavTokens.ToolPressScale : 1.0;
        _closePressTarget = target;
        if (motion != ArcMotionLevel.Full)
        {
            ClosePressScale = target;
            _closePressVel = 0.0;
        }
    }

    public void SetActionPressed(bool pressed, ArcMotionLevel motion)
    {
        double target = pressed ? MorphNavTokens.ActionPressScale : 1.0;
        _actionPressTarget = target;
        if (motion != ArcMotionLevel.Full)
        {
            ActionPressScale = target;
            _actionPressVel = 0.0;
        }
    }

    /// <summary>Advances all springs and tweens by <paramref name="dt"/> seconds. Returns true if any motion continues.</summary>
    public bool Step(double dt, ArcMotionLevel motion)
    {
        double stepDt = Math.Clamp(dt, 0.001, 0.050);
        bool moving = false;

        // 1. Surface size & corner radius
        if (_surfaceMorphing)
        {
            double w = SurfaceWidth;
            double h = SurfaceHeight;
            double r = SurfaceRadius;
            bool wm = ArcSpecialParts.StepSpring(ref w, ref _wVel, _targetW, stepDt, _surfaceSpring);
            bool hm = ArcSpecialParts.StepSpring(ref h, ref _hVel, _targetH, stepDt, _surfaceSpring);
            bool rm = ArcSpecialParts.StepSpring(ref r, ref _rVel, _targetR, stepDt, _surfaceSpring);
            SurfaceWidth = Math.Max(1.0, w);
            SurfaceHeight = Math.Max(1.0, h);
            SurfaceRadius = Math.Max(0.0, r);
            _surfaceMorphing = wm || hm || rm;
            if (_surfaceMorphing) moving = true;
        }

        // 2. Shadow elevation
        if (_shadowAnimating)
        {
            _shadowElapsed += stepDt;
            double t = _shadowDuration > 1e-6 ? Math.Clamp(_shadowElapsed / _shadowDuration, 0.0, 1.0) : 1.0;
            ShadowElevation = _shadowStart + (_shadowTarget - _shadowStart) * MorphNavTokens.EaseStandard(t);
            if (t >= 1.0)
            {
                ShadowElevation = _shadowTarget;
                _shadowAnimating = false;
            }
            else
            {
                moving = true;
            }
        }

        // 3. Gliding highlight
        if (_hlGeometryMoving)
        {
            double hx = HighlightX;
            double hy = HighlightY;
            double hw = HighlightW;
            double hh = HighlightH;
            bool mx = ArcSpecialParts.StepSpring(ref hx, ref _hlXVel, _hlTargetX, stepDt, MorphNavTokens.GlideSpring);
            bool my = ArcSpecialParts.StepSpring(ref hy, ref _hlYVel, _hlTargetY, stepDt, MorphNavTokens.GlideSpring);
            bool mw = ArcSpecialParts.StepSpring(ref hw, ref _hlWVel, _hlTargetW, stepDt, MorphNavTokens.GlideSpring);
            bool mh = ArcSpecialParts.StepSpring(ref hh, ref _hlHVel, _hlTargetH, stepDt, MorphNavTokens.GlideSpring);
            HighlightX = hx;
            HighlightY = hy;
            HighlightW = Math.Max(0.0, hw);
            HighlightH = Math.Max(0.0, hh);
            _hlGeometryMoving = mx || my || mw || mh;
            if (_hlGeometryMoving) moving = true;
        }
        if (_hlOpAnimating)
        {
            _hlOpElapsed += stepDt;
            double t = _hlOpDuration > 1e-6 ? Math.Clamp(_hlOpElapsed / _hlOpDuration, 0.0, 1.0) : 1.0;
            HighlightOpacity = _hlOpStart + (_hlOpTarget - _hlOpStart) * MorphNavTokens.EaseStandard(t);
            if (t >= 1.0)
            {
                HighlightOpacity = _hlOpTarget;
                _hlOpAnimating = false;
            }
            else
            {
                moving = true;
            }
        }

        // 4. Compact & brand reveal
        if (_compactMoving)
        {
            double c = CompactProgress;
            _compactMoving = ArcSpecialParts.StepSpring(ref c, ref _compactVel, _compactTarget, stepDt, MorphNavTokens.CompactSpring);
            CompactProgress = Math.Clamp(c, 0.0, 1.0);
            if (_compactMoving) moving = true;
        }
        if (_brandMoving)
        {
            double b = BrandRevealAmount;
            _brandMoving = ArcSpecialParts.StepSpring(ref b, ref _brandVel, _brandTarget, stepDt, MorphNavTokens.CompactSpring);
            BrandRevealAmount = Math.Clamp(b, 0.0, 1.0);
            if (_brandMoving) moving = true;
        }
        if (_brandOpAnimating)
        {
            _brandOpElapsed += stepDt;
            if (_brandOpElapsed <= _brandOpDelay)
            {
                moving = true;
            }
            else
            {
                double t = _brandOpDuration > 1e-6
                    ? Math.Clamp((_brandOpElapsed - _brandOpDelay) / _brandOpDuration, 0.0, 1.0)
                    : 1.0;
                BrandRevealOpacity = _brandOpStart + (_brandOpTarget - _brandOpStart) * MorphNavTokens.EaseStandard(t);
                if (t >= 1.0)
                {
                    BrandRevealOpacity = _brandOpTarget;
                    _brandOpAnimating = false;
                }
                else
                {
                    moving = true;
                }
            }
        }

        // 5. Layers (Bar, SearchBar, SearchFace, MenuFace, all PanelFaces)
        if (BarLayer.Step(stepDt, motion)) moving = true;
        if (SearchBarLayer.Step(stepDt, motion)) moving = true;
        if (SearchFaceLayer.Step(stepDt, motion)) moving = true;
        if (MenuFaceLayer.Step(stepDt, motion)) moving = true;
        foreach (var kv in _panelFaces)
        {
            if (kv.Value.Step(stepDt, motion)) moving = true;
        }

        // 6. Chevron rotations
        if (motion == ArcMotionLevel.Full)
        {
            for (int i = 0; i < _chevronAngles.Count; i++)
            {
                double a = _chevronAngles[i];
                double v = _chevronVels[i];
                if (ArcSpecialParts.StepSpring(ref a, ref v, _chevronTargets[i], stepDt, MorphNavTokens.ChevronSpring))
                {
                    moving = true;
                }
                _chevronAngles[i] = a;
                _chevronVels[i] = v;
            }
            if (ArcSpecialParts.StepSpring(ref _menuChevronAngle, ref _menuChevronVel, _menuChevronTarget, stepDt, MorphNavTokens.ChevronSpring))
            {
                moving = true;
            }

            // 7. Press scales
            double sp = SearchPressScale;
            if (ArcSpecialParts.StepSpring(ref sp, ref _searchPressVel, _searchPressTarget, stepDt, MorphNavTokens.PressSpring))
            {
                moving = true;
            }
            SearchPressScale = sp;

            double cp = ClosePressScale;
            if (ArcSpecialParts.StepSpring(ref cp, ref _closePressVel, _closePressTarget, stepDt, MorphNavTokens.PressSpring))
            {
                moving = true;
            }
            ClosePressScale = cp;

            double ap = ActionPressScale;
            if (ArcSpecialParts.StepSpring(ref ap, ref _actionPressVel, _actionPressTarget, stepDt, MorphNavTokens.PressSpring))
            {
                moving = true;
            }
            ActionPressScale = ap;
        }

        return moving;
    }

    // Derived interpolated metrics for zero-DOM-rebuild compact animation
    public double CurrentBarHeight =>
        MorphNavTokens.BarHeight + (MorphNavTokens.CompactBarHeight - MorphNavTokens.BarHeight) * CompactProgress;

    public double CurrentItemHeight =>
        MorphNavTokens.ItemHeight + (MorphNavTokens.CompactItemHeight - MorphNavTokens.ItemHeight) * CompactProgress;

    public double CurrentItemPaddingX =>
        MorphNavTokens.ItemPaddingX + (MorphNavTokens.CompactItemPaddingX - MorphNavTokens.ItemPaddingX) * CompactProgress;

    public double CurrentActionPaddingX =>
        MorphNavTokens.ActionPaddingX + (MorphNavTokens.CompactActionPaddingX - MorphNavTokens.ActionPaddingX) * CompactProgress;

    public double CurrentBrandMarkScale =>
        1.0 + (MorphNavTokens.BrandMarkCompactScale - 1.0) * CompactProgress;
}
