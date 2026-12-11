using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Pro;

/// <summary>
/// Zero-allocation physics and tween engine driving <see cref="MegaMenuMorph"/>'s 60 fps highlight pill glide,
/// floating surface <c>(X, Width, Height)</c> and caret spring morphing, presence open/close fade &amp; lift,
/// directional 36 px page crossfade, and trigger chevron springs without triggering component rebuilds.
/// </summary>
internal sealed class MegaMenuMorphAnimator
{
    private const double PositionRestDelta = 0.25;
    private const double PositionRestSpeed = 2.5;
    private const double AngleRestDelta = 0.5;
    private const double AngleRestSpeed = 8.0;

    // 1. Highlight pill spring + opacity tween
    private double _pillX, _pillW, _pillVx, _pillVw;
    private double _pillTx, _pillTw;
    private bool _pillInitialized;
    private bool _pillVisible;
    private double _pillOpacity;
    private double _pillOpStart, _pillOpTarget;
    private double _pillOpElapsed, _pillOpDuration;
    private bool _pillOpAnimating;

    // 2. Floating panel morph spring (X, W, H, CaretX)
    private double _panelX, _panelW, _panelH, _caretX;
    private double _panelVx, _panelVw, _panelVh, _caretVx;
    private double _panelTx, _panelTw, _panelTh, _caretTx;
    private bool _panelInitialized;

    // 3. Presence enter/exit tween (0..1)
    private double _presence;
    private double _presStart, _presTarget;
    private double _presElapsed, _presDuration;
    private bool _presEntering;
    private bool _presAnimating;

    // 4. Directional page swap tween (0..1)
    private int _direction;
    private double _swapProgress = 1.0;
    private double _swapElapsed;
    private double _swapDuration;
    private bool _swapActive;
    private bool _swapUsesSlide;

    // 5. Per-trigger chevron rotation springs (0..180 deg)
    private readonly List<ChevronSpringState> _chevrons = new();

    private struct ChevronSpringState
    {
        public double Angle;
        public double Velocity;
        public double Target;
    }

    // Read-only snapshots
    public bool PillInitialized => _pillInitialized;
    public bool PillVisible => _pillVisible;
    public double PillX => _pillX;
    public double PillW => _pillW;
    public double PillOpacity => _pillOpacity;

    public bool PanelInitialized => _panelInitialized;
    public double PanelX => _panelX;
    public double PanelW => _panelW;
    public double PanelH => _panelH;
    public double TargetX => _panelTx;
    public double TargetW => _panelTw;
    public double TargetH => _panelTh;
    public double CaretX => _caretX;
    public double TargetCaretX => _caretTx;

    public Rect CurrentPanelRect => _panelInitialized
        ? new Rect((float)_panelX, 0f, (float)_panelW, (float)_panelH)
        : Rect.Empty;

    public Rect TargetPanelRect => _panelInitialized
        ? new Rect((float)_panelTx, 0f, (float)_panelTw, (float)_panelTh)
        : Rect.Empty;

    public Rect CurrentHighlightRect => _pillInitialized
        ? new Rect((float)_pillX, 0f, (float)_pillW, (float)MegaMenuMorphTokens.TriggerHeight)
        : Rect.Empty;

    public double Presence => _presence;
    public double PresenceTarget => _presTarget;
    public bool IsSwapping => _swapActive;
    public int Direction => _direction;
    public double SwapProgress => _swapProgress;

    public (double Offset, double Opacity) IncomingState => _swapActive
        ? MegaMenuMorphMath.Incoming(_swapProgress, _direction, _swapUsesSlide ? MegaMenuMorphTokens.SlideDistance : 0.0)
        : (0.0, 1.0);

    public (double Offset, double Opacity) OutgoingState => _swapActive
        ? MegaMenuMorphMath.Outgoing(_swapProgress, _direction, _swapUsesSlide ? MegaMenuMorphTokens.SlideDistance : 0.0)
        : (0.0, 0.0);

    /// <summary>True on the frame when an exit fade finishes reaching 0.</summary>
    public bool JustFinishedHiding { get; private set; }

    /// <summary>True on the frame when a page swap finishes reaching 1.</summary>
    public bool JustFinishedSwap { get; private set; }

    public void EnsureTriggerCount(int count)
    {
        if (count < 0) count = 0;
        while (_chevrons.Count < count)
        {
            _chevrons.Add(default);
        }
        if (_chevrons.Count > count)
        {
            _chevrons.RemoveRange(count, _chevrons.Count - count);
        }
    }

    public double GetChevronAngle(int index)
        => index >= 0 && index < _chevrons.Count ? _chevrons[index].Angle : 0.0;

    public void SetOpenTrigger(int openIndex, ArcMotionLevel motion, bool animate = true)
    {
        bool spring = animate && motion == ArcMotionLevel.Full;
        for (int i = 0; i < _chevrons.Count; i++)
        {
            var s = _chevrons[i];
            double target = i == openIndex ? 180.0 : 0.0;
            s.Target = target;
            if (!spring)
            {
                s.Angle = target;
                s.Velocity = 0.0;
            }
            _chevrons[i] = s;
        }
    }

    /// <summary>Glides (or lands and fades in) the trigger highlight pill matching <c>GlidingIndicator.Move</c>.</summary>
    public void MovePill(double x, double width, ArcMotionLevel motion, bool animate = true)
    {
        bool full = animate && motion == ArcMotionLevel.Full;
        bool appearing = !_pillInitialized || (!_pillVisible && _pillOpacity <= 0.01);

        _pillTx = x;
        _pillTw = width;
        _pillVisible = true;
        _pillInitialized = true;

        if (appearing || !full)
        {
            _pillX = x;
            _pillW = width;
            _pillVx = 0.0;
            _pillVw = 0.0;
        }

        if (full)
        {
            if (appearing || _pillOpTarget < 1.0)
            {
                _pillOpStart = appearing ? 0.0 : _pillOpacity;
                if (appearing) _pillOpacity = 0.0;
                _pillOpTarget = 1.0;
                _pillOpElapsed = 0.0;
                _pillOpDuration = MegaMenuMorphTokens.HighlightFadeDuration.TotalSeconds;
                _pillOpAnimating = true;
            }
        }
        else
        {
            _pillOpacity = 1.0;
            _pillOpTarget = 1.0;
            _pillOpAnimating = false;
        }
    }

    /// <summary>Fades the highlight pill out matching <c>GlidingIndicator.Hide</c>.</summary>
    public void HidePill(ArcMotionLevel motion, bool animate = true)
    {
        _pillVisible = false;
        if (!_pillInitialized)
        {
            _pillOpacity = 0.0;
            _pillOpTarget = 0.0;
            _pillOpAnimating = false;
            return;
        }

        if (animate && motion == ArcMotionLevel.Full)
        {
            _pillOpStart = _pillOpacity;
            _pillOpTarget = 0.0;
            _pillOpElapsed = 0.0;
            _pillOpDuration = MegaMenuMorphTokens.HighlightFadeDuration.TotalSeconds;
            _pillOpAnimating = _pillOpacity > 0.001;
            if (!_pillOpAnimating)
            {
                _pillOpacity = 0.0;
                _pillInitialized = false;
            }
        }
        else
        {
            _pillOpacity = 0.0;
            _pillOpTarget = 0.0;
            _pillOpAnimating = false;
            _pillInitialized = false;
        }
    }

    /// <summary>Moves/morphs the floating panel rectangle and caret target.</summary>
    public void MovePanel(
        double x, double width, double height, double caretX, ArcMotionLevel motion, bool animate)
    {
        bool spring = animate && _panelInitialized && motion == ArcMotionLevel.Full;
        _panelTx = x;
        _panelTw = width;
        _panelTh = height;
        _caretTx = caretX;

        if (!spring)
        {
            _panelX = x;
            _panelW = width;
            _panelH = height;
            _caretX = caretX;
            _panelVx = 0.0;
            _panelVw = 0.0;
            _panelVh = 0.0;
            _caretVx = 0.0;
            _panelInitialized = true;
        }
    }

    /// <summary>Updates panel height target after real post-layout measurement.</summary>
    public bool RetargetHeight(double height, ArcMotionLevel motion, bool animate)
    {
        if (!_panelInitialized || Math.Abs(_panelTh - height) <= 1.0)
        {
            return false;
        }

        _panelTh = height;
        if (!animate || motion != ArcMotionLevel.Full)
        {
            _panelH = height;
            _panelVh = 0.0;
            return false;
        }
        return true;
    }

    /// <summary>Updates horizontal placement target after post-layout trigger measurement.</summary>
    public bool RetargetPlacement(double x, double width, double caretX, ArcMotionLevel motion, bool animate)
    {
        if (!_panelInitialized)
        {
            return false;
        }
        if (Math.Abs(_panelTx - x) <= 0.5 && Math.Abs(_panelTw - width) <= 0.5 && Math.Abs(_caretTx - caretX) <= 0.5)
        {
            return false;
        }

        _panelTx = x;
        _panelTw = width;
        _caretTx = caretX;
        if (!animate || motion != ArcMotionLevel.Full)
        {
            _panelX = x;
            _panelW = width;
            _caretX = caretX;
            _panelVx = 0.0;
            _panelVw = 0.0;
            _caretVx = 0.0;
            return false;
        }
        return true;
    }

    /// <summary>Starts or snaps the panel presence open animation (200 ms <c>ArcEasings.Enter</c>).</summary>
    public void EnterPresence(ArcMotionLevel motion, bool animate)
    {
        JustFinishedHiding = false;
        if (!animate || motion == ArcMotionLevel.Off)
        {
            _presence = 1.0;
            _presStart = 1.0;
            _presTarget = 1.0;
            _presAnimating = false;
            return;
        }

        if (_presTarget >= 1.0 && (_presAnimating || _presence >= 0.999))
        {
            return;
        }

        _presStart = _presence;
        _presTarget = 1.0;
        _presElapsed = 0.0;
        _presDuration = MegaMenuMorphTokens.EnterDuration.TotalSeconds;
        _presEntering = true;
        _presAnimating = _presence < 0.999;
        if (!_presAnimating) _presence = 1.0;
    }

    /// <summary>Starts or snaps the panel presence close animation (150 ms <c>ArcEasings.Standard</c>).</summary>
    public void ExitPresence(ArcMotionLevel motion, bool animate)
    {
        if (!animate || motion == ArcMotionLevel.Off || !_panelInitialized)
        {
            _presence = 0.0;
            _presStart = 0.0;
            _presTarget = 0.0;
            _presAnimating = false;
            _panelInitialized = false;
            StopSwap();
            JustFinishedHiding = true;
            return;
        }

        _presStart = _presence;
        _presTarget = 0.0;
        _presElapsed = 0.0;
        _presDuration = MegaMenuMorphTokens.ExitDuration.TotalSeconds;
        _presEntering = false;
        _presAnimating = _presence > 0.001;
        if (!_presAnimating)
        {
            _presence = 0.0;
            _panelInitialized = false;
            StopSwap();
            JustFinishedHiding = true;
        }
    }

    /// <summary>Starts a directional crossfade swap between leaving and entering pages.</summary>
    public void StartSwap(int direction, ArcMotionLevel motion, bool animate)
    {
        JustFinishedSwap = false;
        if (!animate || motion == ArcMotionLevel.Off)
        {
            StopSwap();
            return;
        }

        _direction = direction;
        _swapProgress = 0.0;
        _swapElapsed = 0.0;
        _swapUsesSlide = motion == ArcMotionLevel.Full;
        _swapDuration = motion == ArcMotionLevel.Full
            ? MegaMenuMorphTokens.SwapDuration.TotalSeconds
            : MegaMenuMorphTokens.ReducedSwapDuration.TotalSeconds;
        _swapActive = true;
    }

    public void StopSwap()
    {
        _swapActive = false;
        _swapProgress = 1.0;
        _swapElapsed = 0.0;
        _direction = 0;
    }

    public void ResetPanel()
    {
        _panelInitialized = false;
        _panelVx = _panelVw = _panelVh = _caretVx = 0.0;
        _presence = 0.0;
        _presStart = 0.0;
        _presTarget = 0.0;
        _presAnimating = false;
        StopSwap();
    }

    public bool HasActiveMotion =>
        _pillOpAnimating
        || _presAnimating
        || _swapActive
        || (_pillInitialized && (NeedsSpring(_pillX, _pillVx, _pillTx) || NeedsSpring(_pillW, _pillVw, _pillTw)))
        || (_panelInitialized && (NeedsSpring(_panelX, _panelVx, _panelTx)
            || NeedsSpring(_panelW, _panelVw, _panelTw)
            || NeedsSpring(_panelH, _panelVh, _panelTh)
            || NeedsSpring(_caretX, _caretVx, _caretTx)))
        || HasMovingChevron();

    /// <summary>Advances all springs and tweens by <paramref name="dt"/> seconds. Returns true if still animating.</summary>
    public bool Step(double dt, ArcMotionLevel motion)
    {
        JustFinishedHiding = false;
        JustFinishedSwap = false;

        bool full = motion == ArcMotionLevel.Full;
        bool moving = false;

        // 1. Highlight pill position/width spring + opacity fade
        if (_pillInitialized)
        {
            if (full)
            {
                moving |= StepSpring(ref _pillX, ref _pillVx, _pillTx, dt, MegaMenuMorphTokens.PillSpring, PositionRestDelta, PositionRestSpeed);
                moving |= StepSpring(ref _pillW, ref _pillVw, _pillTw, dt, MegaMenuMorphTokens.PillSpring, PositionRestDelta, PositionRestSpeed);
            }
            else
            {
                _pillX = _pillTx;
                _pillW = _pillTw;
                _pillVx = 0.0;
                _pillVw = 0.0;
            }

            if (_pillOpAnimating)
            {
                if (motion == ArcMotionLevel.Off || _pillOpDuration <= 0.0)
                {
                    _pillOpacity = _pillOpTarget;
                    _pillOpAnimating = false;
                }
                else
                {
                    _pillOpElapsed += dt;
                    double raw = Math.Clamp(_pillOpElapsed / _pillOpDuration, 0.0, 1.0);
                    double eased = MegaMenuMorphMath.EaseStandard(raw);
                    _pillOpacity = _pillOpStart + (_pillOpTarget - _pillOpStart) * eased;
                    if (raw >= 1.0)
                    {
                        _pillOpacity = _pillOpTarget;
                        _pillOpAnimating = false;
                    }
                    else
                    {
                        moving = true;
                    }
                }
            }

            if (!_pillVisible && !_pillOpAnimating && _pillOpacity <= 0.002)
            {
                _pillOpacity = 0.0;
                _pillInitialized = false;
            }
        }

        // 2. Floating panel morph spring (X, W, H, CaretX)
        if (_panelInitialized)
        {
            if (full)
            {
                moving |= StepSpring(ref _panelX, ref _panelVx, _panelTx, dt, MegaMenuMorphTokens.MorphSpring, PositionRestDelta, PositionRestSpeed);
                moving |= StepSpring(ref _panelW, ref _panelVw, _panelTw, dt, MegaMenuMorphTokens.MorphSpring, PositionRestDelta, PositionRestSpeed);
                moving |= StepSpring(ref _panelH, ref _panelVh, _panelTh, dt, MegaMenuMorphTokens.MorphSpring, PositionRestDelta, PositionRestSpeed);
                moving |= StepSpring(ref _caretX, ref _caretVx, _caretTx, dt, MegaMenuMorphTokens.MorphSpring, PositionRestDelta, PositionRestSpeed);
            }
            else
            {
                _panelX = _panelTx;
                _panelW = _panelTw;
                _panelH = _panelTh;
                _caretX = _caretTx;
                _panelVx = _panelVw = _panelVh = _caretVx = 0.0;
            }
        }

        // 3. Presence enter/exit tween
        if (_presAnimating)
        {
            if (motion == ArcMotionLevel.Off || _presDuration <= 0.0)
            {
                _presence = _presTarget;
                _presAnimating = false;
            }
            else
            {
                _presElapsed += dt;
                double raw = Math.Clamp(_presElapsed / _presDuration, 0.0, 1.0);
                double eased = _presEntering
                    ? MegaMenuMorphMath.EaseEnter(raw)
                    : MegaMenuMorphMath.EaseStandard(raw);
                _presence = _presStart + (_presTarget - _presStart) * eased;
                if (raw >= 1.0)
                {
                    _presence = _presTarget;
                    _presAnimating = false;
                }
                else
                {
                    moving = true;
                }
            }

            if (!_presAnimating && _presTarget <= 0.0 && _presence <= 0.002)
            {
                _presence = 0.0;
                _panelInitialized = false;
                StopSwap();
                JustFinishedHiding = true;
            }
        }

        // 4. Directional page swap tween
        if (_swapActive)
        {
            if (motion == ArcMotionLevel.Off || _swapDuration <= 0.0)
            {
                StopSwap();
                JustFinishedSwap = true;
            }
            else
            {
                _swapElapsed += dt;
                double raw = Math.Clamp(_swapElapsed / _swapDuration, 0.0, 1.0);
                _swapProgress = MegaMenuMorphMath.EaseStandard(raw);
                if (raw >= 1.0)
                {
                    StopSwap();
                    JustFinishedSwap = true;
                }
                else
                {
                    moving = true;
                }
            }
        }

        // 5. Trigger chevron rotation springs
        for (int i = 0; i < _chevrons.Count; i++)
        {
            var c = _chevrons[i];
            if (full)
            {
                moving |= StepSpring(ref c.Angle, ref c.Velocity, c.Target, dt, MegaMenuMorphTokens.ChevronSpring, AngleRestDelta, AngleRestSpeed);
            }
            else
            {
                c.Angle = c.Target;
                c.Velocity = 0.0;
            }
            _chevrons[i] = c;
        }

        return moving;
    }

    private bool HasMovingChevron()
    {
        for (int i = 0; i < _chevrons.Count; i++)
        {
            var c = _chevrons[i];
            if (Math.Abs(c.Angle - c.Target) >= AngleRestDelta || Math.Abs(c.Velocity) >= AngleRestSpeed)
            {
                return true;
            }
        }
        return false;
    }

    private static bool NeedsSpring(double pos, double vel, double target)
        => Math.Abs(pos - target) >= PositionRestDelta || Math.Abs(vel) >= PositionRestSpeed;

    private static bool StepSpring(
        ref double pos,
        ref double vel,
        double target,
        double dt,
        in SpringSpec spec,
        double restDelta,
        double restSpeed)
    {
        double dx = pos - target;
        if (Math.Abs(dx) < restDelta && Math.Abs(vel) < restSpeed)
        {
            pos = target;
            vel = 0.0;
            return false;
        }
        var (disp, nextVel) = SpringSolver.Evaluate(spec, dx, vel, dt);
        pos = target + disp;
        vel = nextVel;
        if (Math.Abs(disp) < restDelta && Math.Abs(nextVel) < restSpeed)
        {
            pos = target;
            vel = 0.0;
            return false;
        }
        return true;
    }
}
