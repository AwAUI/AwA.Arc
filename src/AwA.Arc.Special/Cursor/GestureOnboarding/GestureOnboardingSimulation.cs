using System;
using System.Collections.Generic;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Full physics and state-machine engine for <see cref="GestureOnboarding"/>'s 10:9 interactive stage,
/// matching official Arc <c>GestureOnboarding.Stages.cs</c> and <c>GestureOnboarding.Stages.Input.cs</c> 1:1.
/// </summary>
internal sealed class GestureOnboardingSimulation
{
    public const double SwipeThreshold = 96.0;
    public const double SwipeFlickVelocity = -420.0;
    public const double HoldDurationSeconds = 0.60;
    public const double DoubleTapWindowSeconds = 0.45;
    public const double DoubleTapKeyboardWindowSeconds = 0.65;
    public const double DoubleTapMaxDistance = 44.0;
    public const double PullRubberDimension = 128.0;
    public const double PullThreshold = 52.0;
    public const double PullRefreshDuration = 0.68;
    public const double DragThresholdPx = 5.0;

    private static readonly SpringSpec s_carouselSpring = ArcMotionPresets.Smooth;
    private static readonly SpringSpec s_snappySpring = ArcMotionPresets.Snappy;
    private static readonly SpringSpec s_peekSpring = SpringSpec.FromVisual(0.38, 0.14);
    private static readonly SpringSpec s_heartSpring = SpringSpec.FromVisual(0.36, 0.28);
    private static readonly SpringSpec s_coachVisSpring = SpringSpec.FromVisual(0.22, 0.0);
    private static readonly SpringSpec s_returnSpring = SpringSpec.FromPhysical(420.0, 32.0);

    internal sealed class SlideState
    {
        public GestureKind Gesture;

        // Swipe stage
        public double SwipeX;
        public double SwipeVel;
        public bool SwipeArchived;
        public double SwipeGap;
        public double SwipeGapVel;
        public double SwipeIconPop;
        public double SwipeIconPopVel;
        public bool SwipeWasArmed;

        // Press and hold stage
        public double HoldProgress;
        public double HoldPress;
        public double HoldPressVel;
        public double HoldPeek;
        public double HoldPeekVel;
        public double HoldCheckPop;
        public double HoldCheckPopVel;
        public bool HoldIsPeekOpen;
        public bool HoldCompletedOnce;

        // Double tap stage
        public bool TapLiked;
        public Point TapPoint = new(200f, 172f);
        public double TapHeartScale;
        public double TapHeartScaleVel;
        public double TapHeartOpacity;
        public double TapHeartFloat;
        public double TapHeartClock = -1;
        public double TapPulse;
        public double TapPulseVel;
        public double TapRipple;
        public double TapRippleClock = -1;

        // Pull to refresh stage
        public double PullY;
        public double PullVel;
        public bool PullRefreshing;
        public double PullRefreshClock;
        public double PullSpinAngle;
        public bool PullRefreshed;
        public double PullNewRow;
        public double PullNewRowVel;
        public double PullArmedPop;
        public double PullArmedPopVel;
        public bool PullWasArmed;

        public void Reset()
        {
            SwipeX = 0;
            SwipeVel = 0;
            SwipeArchived = false;
            SwipeGap = 0;
            SwipeGapVel = 0;
            SwipeIconPop = 0;
            SwipeIconPopVel = 0;
            SwipeWasArmed = false;

            HoldProgress = 0;
            HoldPress = 0;
            HoldPressVel = 0;
            HoldPeek = 0;
            HoldPeekVel = 0;
            HoldCheckPop = 0;
            HoldCheckPopVel = 0;
            HoldIsPeekOpen = false;
            HoldCompletedOnce = false;

            TapLiked = false;
            TapPoint = new Point(200f, 172f);
            TapHeartScale = 0;
            TapHeartScaleVel = 0;
            TapHeartOpacity = 0;
            TapHeartFloat = 0;
            TapHeartClock = -1;
            TapPulse = 0;
            TapPulseVel = 0;
            TapRipple = 0;
            TapRippleClock = -1;

            PullY = 0;
            PullVel = 0;
            PullRefreshing = false;
            PullRefreshClock = 0;
            PullSpinAngle = 0;
            PullRefreshed = false;
            PullNewRow = 0;
            PullNewRowVel = 0;
            PullArmedPop = 0;
            PullArmedPopVel = 0;
            PullWasArmed = false;
        }
    }

    private readonly List<SlideState> _slides = new();

    // Carousel & coach state
    private double _carouselPos;
    private double _carouselVel;
    private int _targetSlideIndex;
    private bool _isCompleted;
    private bool _currentStepCompleted;
    private double _clock;
    private double _coachClock;
    private double _coachVis = 1.0;
    private double _coachVisVel;
    private double _coachIdleSeconds;
    private bool _coachSuppressed;
    private GestureOnboardingCoachPose _activeCoachPose = GestureOnboardingCoachPose.Hidden;

    // Summary celebration & progress ring chase
    private double _summaryReveal;
    private double _summaryRevealVel;
    private double _summaryCheck;
    private double _summaryGlyphProgress = 1.0;
    private double _progressRingValue;
    private double _progressRingTarget;

    // Pointer / drag / hold / double-tap tracking
    private long _activePointerId = -1;
    private Point _dragDownLocal;
    private Point _dragLastLocal;
    private double _dragLastClock;
    private double _dragVelX;
    private double _dragVelY;
    private bool _dragRejected;
    private bool _swipePending;
    private bool _swipeDragging;
    private double _swipeStartOffset;
    private bool _pullPending;
    private bool _pullDragging;
    private double _pullStartRaw;
    private bool _holdPointerActive;
    private string? _holdKey;
    private bool _holdActive;

    private bool _hasLastTap;
    private Point _lastTapPoint;
    private double _lastTapClock;
    private bool _hasLastKeyTap;
    private double _lastKeyTapClock;

    public IReadOnlyList<SlideState> Slides => _slides;
    public double CarouselPosition => _carouselPos;
    public int TargetSlideIndex => _targetSlideIndex;
    public bool IsCompleted => _isCompleted;
    public double CoachVisibility => _coachVis;
    public bool IsCoachSuppressed => _coachSuppressed;
    public GestureOnboardingCoachPose ActiveCoachPose => _activeCoachPose;
    public double SummaryReveal => _summaryReveal;
    public double SummaryCheck => _summaryCheck;
    public double SummaryGlyphProgress => _summaryGlyphProgress;
    public double ProgressRingValue => _progressRingValue;

    public bool IsPeekOpen => CurrentSlide() is { Gesture: GestureKind.PressAndHold, HoldIsPeekOpen: true };
    public double CurrentHoldProgress => CurrentSlide()?.HoldProgress ?? 0;
    public double CurrentSwipeOffset => CurrentSlide()?.SwipeX ?? 0;
    public double CurrentPullOffset => CurrentSlide()?.PullY ?? 0;
    public bool CurrentTapLiked => CurrentSlide()?.TapLiked ?? false;
    public bool CurrentPullRefreshed => CurrentSlide()?.PullRefreshed ?? false;
    public bool CurrentSwipeArchived => CurrentSlide()?.SwipeArchived ?? false;

    public SlideState? CurrentSlide()
    {
        if (_isCompleted)
        {
            return null;
        }
        int idx = _targetSlideIndex;
        return idx >= 0 && idx < _slides.Count ? _slides[idx] : null;
    }

    public static (float Scale, float OffsetX, float OffsetY) ViewportTransform(Rect bounds)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 0f || h <= 0f)
        {
            return (1f, 0f, 0f);
        }
        float s = MathF.Min(w / (float)GestureOnboardingTokens.DesignWidth, h / (float)GestureOnboardingTokens.DesignHeight);
        float ox = bounds.Left + (w - ((float)GestureOnboardingTokens.DesignWidth * s)) * 0.5f;
        float oy = bounds.Top + (h - ((float)GestureOnboardingTokens.DesignHeight * s)) * 0.5f;
        return (s, ox, oy);
    }

    public static Point ToStage(Point local, Rect bounds)
    {
        var (s, ox, oy) = ViewportTransform(bounds);
        return s > 0f ? new Point((local.X - (ox - bounds.Left)) / s, (local.Y - (oy - bounds.Top)) / s) : local;
    }

    public void SyncSlides(
        IReadOnlyList<GestureOnboardingStep> visibleSteps,
        IReadOnlySet<string> completedIds,
        int activeVisibleIndex,
        bool isCompleted,
        bool snap,
        bool fullMotion,
        bool coachAnimates)
    {
        while (_slides.Count < visibleSteps.Count)
        {
            _slides.Add(new SlideState());
        }
        if (_slides.Count > visibleSteps.Count)
        {
            _slides.RemoveRange(visibleSteps.Count, _slides.Count - visibleSteps.Count);
        }

        int doneCount = 0;
        for (int i = 0; i < visibleSteps.Count; i++)
        {
            var slide = _slides[i];
            if (slide.Gesture != visibleSteps[i].Gesture)
            {
                slide.Reset();
                slide.Gesture = visibleSteps[i].Gesture;
            }
            bool done = completedIds.Contains(visibleSteps[i].Id);
            if (done)
            {
                doneCount++;
                bool alreadyHandled = slide.Gesture switch
                {
                    GestureKind.Swipe => slide.SwipeArchived,
                    GestureKind.PressAndHold => slide.HoldCompletedOnce,
                    GestureKind.DoubleTap => slide.TapLiked,
                    GestureKind.PullToRefresh => slide.PullRefreshing || slide.PullRefreshed,
                    _ => true,
                };
                if (!alreadyHandled)
                {
                    EnsureCompletedVisual(slide, snap: snap || !fullMotion);
                }
            }
        }

        _progressRingTarget = visibleSteps.Count > 0 ? doneCount / (double)visibleSteps.Count : 0.0;
        if (snap || !fullMotion)
        {
            _progressRingValue = _progressRingTarget;
        }

        int nextTarget = isCompleted
            ? visibleSteps.Count
            : Math.Clamp(activeVisibleIndex, 0, Math.Max(0, visibleSteps.Count - 1));
        bool changed = nextTarget != _targetSlideIndex || isCompleted != _isCompleted;
        _targetSlideIndex = nextTarget;
        _isCompleted = isCompleted;
        _currentStepCompleted = !isCompleted
            && nextTarget >= 0
            && nextTarget < visibleSteps.Count
            && completedIds.Contains(visibleSteps[nextTarget].Id);

        if (snap || !fullMotion)
        {
            _carouselPos = _targetSlideIndex;
            _carouselVel = 0;
        }

        if (changed)
        {
            CancelActiveInteraction();
            _coachClock = 0;
            _coachSuppressed = false;
            _coachIdleSeconds = 0;
            if (!isCompleted && !_currentStepCompleted)
            {
                _coachVis = fullMotion ? 0.0 : 1.0;
                _coachVisVel = 0;
            }
            else
            {
                _coachVis = 0;
                _coachVisVel = 0;
            }
        }

        if (isCompleted)
        {
            if (snap || !fullMotion)
            {
                _summaryReveal = 1;
                _summaryRevealVel = 0;
                _summaryCheck = 1;
                _summaryGlyphProgress = 1;
            }
            else if (changed)
            {
                _summaryReveal = 0;
                _summaryRevealVel = 0;
                _summaryCheck = 0;
                _summaryGlyphProgress = 0;
            }
        }
        else
        {
            _summaryReveal = 0;
            _summaryRevealVel = 0;
            _summaryCheck = 0;
            _summaryGlyphProgress = 1;
        }

        UpdateActiveCoachPose(coachAnimates);
    }

    public void ResetAll(bool coachAnimates)
    {
        CancelActiveInteraction();
        for (int i = 0; i < _slides.Count; i++)
        {
            _slides[i].Reset();
        }
        _coachClock = 0;
        _coachSuppressed = false;
        _coachIdleSeconds = 0;
        _coachVis = 1.0;
        _coachVisVel = 0;
        _summaryReveal = 0;
        _summaryRevealVel = 0;
        _summaryCheck = 0;
        _summaryGlyphProgress = 1;
        _progressRingTarget = 0;
        _progressRingValue = 0;
        _currentStepCompleted = false;
        _isCompleted = false;
        _targetSlideIndex = 0;
        UpdateActiveCoachPose(coachAnimates);
    }

    public void TriggerCurrentStepSuccess(bool fullMotion)
    {
        if (CurrentSlide() is not { } slide)
        {
            return;
        }
        CancelActiveInteraction();
        SuppressCoach(fullMotion);
        EnsureCompletedVisual(slide, snap: !fullMotion);
        _currentStepCompleted = true;
    }

    public bool ClosePeekIfOpen(bool fullMotion)
    {
        if (CurrentSlide() is { Gesture: GestureKind.PressAndHold, HoldIsPeekOpen: true } slide)
        {
            slide.HoldIsPeekOpen = false;
            if (!fullMotion)
            {
                slide.HoldPeek = 0;
                slide.HoldPeekVel = 0;
            }
            return true;
        }
        return false;
    }

    public void CancelActiveInteraction()
    {
        _activePointerId = -1;
        _swipePending = false;
        _swipeDragging = false;
        _pullPending = false;
        _pullDragging = false;
        _dragRejected = false;
        _holdPointerActive = false;
        _holdKey = null;
        _holdActive = false;
    }

    public void SuppressCoach(bool fullMotion)
    {
        _coachSuppressed = true;
        _coachIdleSeconds = 0;
        if (!fullMotion)
        {
            _coachVis = 0;
            _coachVisVel = 0;
        }
    }

    public void BeginCoachCooldown()
    {
        _coachSuppressed = true;
        _coachIdleSeconds = 0;
    }

    public bool NeedsLoop(bool fullMotion, bool coachAnimates)
    {
        if (_holdActive || _swipeDragging || _pullDragging)
        {
            return true;
        }
        if (CurrentSlide() is { PullRefreshing: true })
        {
            return true;
        }
        if (!fullMotion)
        {
            return false;
        }
        if (Math.Abs(_progressRingValue - _progressRingTarget) > 0.002)
        {
            return true;
        }
        if (Math.Abs(_carouselPos - _targetSlideIndex) > 0.001 || Math.Abs(_carouselVel) > 0.01)
        {
            return true;
        }
        if (_isCompleted && (_summaryCheck < 0.999 || _summaryGlyphProgress < 0.999 || Math.Abs(_summaryReveal - 1) > 0.001))
        {
            return true;
        }
        if (!_isCompleted && CurrentSlide() is { } slide)
        {
            if (!_currentStepCompleted && (coachAnimates || _coachSuppressed || _coachVis > 0.005))
            {
                return true;
            }
            if (_currentStepCompleted && _coachVis > 0.005)
            {
                return true;
            }
            if (IsSlideAnimating(slide))
            {
                return true;
            }
        }
        return false;
    }

    public bool Step(
        double seconds,
        bool fullMotion,
        bool coachAnimates,
        double speed,
        TimeSpan coachDelay,
        Action<int>? onGestureCompleted)
    {
        if (seconds <= 0 || double.IsNaN(seconds))
        {
            return NeedsLoop(fullMotion, coachAnimates);
        }
        double remaining = seconds;
        bool keepRunning = false;
        while (remaining > 0)
        {
            double chunk = Math.Min(remaining, 0.05);
            keepRunning = StepFrame(chunk, fullMotion, coachAnimates, speed, coachDelay, onGestureCompleted);
            remaining -= chunk;
        }
        return keepRunning;
    }

    private bool StepFrame(
        double dt,
        bool full,
        bool coachAnimates,
        double speed,
        TimeSpan coachDelay,
        Action<int>? onGestureCompleted)
    {
        _clock += dt;

        // 0. Progress ring smooth chase (matches ArcRing ChaseRate = 0.18 at 60fps).
        if (!full)
        {
            _progressRingValue = _progressRingTarget;
        }
        else if (Math.Abs(_progressRingValue - _progressRingTarget) > 0.001)
        {
            double alpha = 1.0 - Math.Pow(1.0 - 0.18, dt * 60.0);
            _progressRingValue += (_progressRingTarget - _progressRingValue) * alpha;
            if (Math.Abs(_progressRingValue - _progressRingTarget) <= 0.001)
            {
                _progressRingValue = _progressRingTarget;
            }
        }

        // 1. Carousel slide spring.
        StepSpring(in s_carouselSpring, ref _carouselPos, ref _carouselVel, _targetSlideIndex, dt, full);

        // 2. Summary celebration reveal & 420ms stroke draw.
        if (_isCompleted)
        {
            StepSpring(in s_peekSpring, ref _summaryReveal, ref _summaryRevealVel, 1.0, dt, full);
            _summaryCheck = full ? Math.Min(1.0, _summaryCheck + (dt * 2.4)) : 1.0;
            _summaryGlyphProgress = full ? Math.Min(1.0, _summaryGlyphProgress + (dt / 0.42)) : 1.0;
        }

        // 3. Coach loop clock & visibility spring.
        var currentSlide = CurrentSlide();
        bool userInteracting = _swipeDragging || _pullDragging || _holdActive || (currentSlide?.PullRefreshing ?? false);

        if (_coachSuppressed && !userInteracting && !_currentStepCompleted && !_isCompleted)
        {
            _coachIdleSeconds += dt;
            double delay = Math.Max(0, coachDelay.TotalSeconds);
            if (_coachIdleSeconds >= delay)
            {
                _coachSuppressed = false;
                _coachClock = 0;
            }
        }

        double coachTargetVis = (!_currentStepCompleted && !_coachSuppressed && !_isCompleted) ? 1.0 : 0.0;
        StepSpring(in s_coachVisSpring, ref _coachVis, ref _coachVisVel, coachTargetVis, dt, full);

        if (currentSlide is not null && !_currentStepCompleted && !_coachSuppressed)
        {
            if (coachAnimates)
            {
                double clampedSpeed = Math.Max(0, speed);
                _coachClock += dt * clampedSpeed;
                double dur = GestureOnboardingCoach.LoopDuration(currentSlide.Gesture);
                if (_coachClock >= dur)
                {
                    _coachClock %= dur;
                }
            }
            else
            {
                _coachClock = GestureOnboardingCoach.KeyPoseTime(currentSlide.Gesture);
            }
        }

        UpdateActiveCoachPose(coachAnimates);

        // 4. Step physics for every slide.
        for (int i = 0; i < _slides.Count; i++)
        {
            StepSlide(_slides[i], i, dt, full, onGestureCompleted);
        }

        return NeedsLoop(full, coachAnimates);
    }

    public void UpdateActiveCoachPose(bool coachAnimates)
    {
        if (!_isCompleted && CurrentSlide() is { } slide && _coachVis > 0.005)
        {
            double sampleTime = coachAnimates ? _coachClock : GestureOnboardingCoach.KeyPoseTime(slide.Gesture);
            _activeCoachPose = GestureOnboardingCoach.SampleCoach(slide.Gesture, sampleTime);
        }
        else
        {
            _activeCoachPose = GestureOnboardingCoachPose.Hidden;
        }
    }

    // --- Pointer & Keyboard Input (1:1 port of GestureOnboarding.Stages.Input.cs) ----------------------------------

    public bool HandlePointerDown(
        long pointerId,
        Point localPt,
        Rect bounds,
        bool fullMotion,
        Action<int>? onGestureCompleted)
    {
        if (_isCompleted || CurrentSlide() is not { } slide)
        {
            return false;
        }

        switch (slide.Gesture)
        {
            case GestureKind.Swipe:
                if (slide.SwipeArchived) return false;
                _activePointerId = pointerId;
                _dragDownLocal = localPt;
                _dragLastLocal = localPt;
                _dragLastClock = _clock;
                _dragVelX = 0;
                _dragVelY = 0;
                _dragRejected = false;
                _swipePending = true;
                _swipeDragging = false;
                _swipeStartOffset = slide.SwipeX;
                SuppressCoach(fullMotion);
                return true;

            case GestureKind.PullToRefresh:
                if (slide.PullRefreshing) return false;
                _activePointerId = pointerId;
                _dragDownLocal = localPt;
                _dragLastLocal = localPt;
                _dragLastClock = _clock;
                _dragVelX = 0;
                _dragVelY = 0;
                _dragRejected = false;
                _pullPending = true;
                _pullDragging = false;
                _pullStartRaw = RubberBand.Invert(Math.Max(0, slide.PullY), PullRubberDimension, RubberBand.DefaultFactor);
                SuppressCoach(fullMotion);
                return true;

            case GestureKind.PressAndHold:
                SuppressCoach(fullMotion);
                if (slide.HoldIsPeekOpen)
                {
                    ClosePeekIfOpen(fullMotion);
                    return true;
                }
                _activePointerId = pointerId;
                _holdPointerActive = true;
                _holdActive = true;
                return true;

            case GestureKind.DoubleTap:
            {
                SuppressCoach(fullMotion);
                Point pt = ClampToPostMedia(ToStage(localPt, bounds));
                double elapsed = _hasLastTap ? (_clock - _lastTapClock) : double.PositiveInfinity;
                double dist = _hasLastTap
                    ? Math.Sqrt(((pt.X - _lastTapPoint.X) * (pt.X - _lastTapPoint.X)) + ((pt.Y - _lastTapPoint.Y) * (pt.Y - _lastTapPoint.Y)))
                    : double.PositiveInfinity;

                if (_hasLastTap && elapsed <= DoubleTapWindowSeconds && dist <= DoubleTapMaxDistance)
                {
                    _hasLastTap = false;
                    TriggerDoubleTap(slide, _targetSlideIndex, pt, fullMotion, onGestureCompleted);
                }
                else
                {
                    _hasLastTap = true;
                    _lastTapPoint = pt;
                    _lastTapClock = _clock;
                    slide.TapPoint = pt;
                    slide.TapRippleClock = 0;
                    slide.TapRipple = 0;
                    BeginCoachCooldown();
                }
                return true;
            }
        }
        return false;
    }

    public bool HandlePointerMove(long pointerId, Point localPt, Rect bounds)
    {
        if (pointerId != _activePointerId || _dragRejected || _isCompleted || CurrentSlide() is not { } slide)
        {
            return false;
        }

        double dt = Math.Max(0.008, _clock - _dragLastClock);
        double vx = (localPt.X - _dragLastLocal.X) / dt;
        double vy = (localPt.Y - _dragLastLocal.Y) / dt;
        _dragVelX = (_dragVelX * 0.45) + (vx * 0.55);
        _dragVelY = (_dragVelY * 0.45) + (vy * 0.55);
        _dragLastLocal = localPt;
        _dragLastClock = _clock;

        double dx = localPt.X - _dragDownLocal.X;
        double dy = localPt.Y - _dragDownLocal.Y;
        var (scale, _, _) = ViewportTransform(bounds);
        double invScale = 1.0 / Math.Max(0.1, scale);

        if (_swipePending || _swipeDragging)
        {
            if (slide.Gesture != GestureKind.Swipe || slide.SwipeArchived) return false;
            if (!_swipeDragging)
            {
                if (Math.Abs(dx) < DragThresholdPx && Math.Abs(dy) < DragThresholdPx)
                {
                    return false;
                }
                if (Math.Abs(dy) > Math.Abs(dx) * 1.15)
                {
                    _dragRejected = true;
                    _swipePending = false;
                    BeginCoachCooldown();
                    return false;
                }
                _swipePending = false;
                _swipeDragging = true;
            }

            double raw = _swipeStartOffset + (dx * invScale);
            if (raw > 0)
            {
                slide.SwipeX = RubberBand.Apply(raw, 26, RubberBand.DefaultFactor);
            }
            else if (raw < -150)
            {
                slide.SwipeX = -150 + RubberBand.Apply(raw + 150, 62, RubberBand.DefaultFactor);
            }
            else
            {
                slide.SwipeX = raw;
            }
            slide.SwipeVel = 0;
            return true;
        }

        if (_pullPending || _pullDragging)
        {
            if (slide.Gesture != GestureKind.PullToRefresh || slide.PullRefreshing) return false;
            if (!_pullDragging)
            {
                if (Math.Abs(dx) < DragThresholdPx && Math.Abs(dy) < DragThresholdPx)
                {
                    return false;
                }
                if (Math.Abs(dx) > Math.Abs(dy) * 1.15)
                {
                    _dragRejected = true;
                    _pullPending = false;
                    BeginCoachCooldown();
                    return false;
                }
                _pullPending = false;
                _pullDragging = true;
            }

            double raw = _pullStartRaw + (dy * invScale);
            slide.PullY = raw > 0 ? RubberBand.Apply(raw, PullRubberDimension, RubberBand.DefaultFactor) : 0;
            slide.PullVel = 0;
            return true;
        }

        return false;
    }

    public bool HandlePointerUp(
        long pointerId,
        Rect bounds,
        bool cancelled,
        bool fullMotion,
        Action<int>? onGestureCompleted)
    {
        if (pointerId != _activePointerId)
        {
            return false;
        }
        _activePointerId = -1;

        var slide = CurrentSlide();
        var (scale, _, _) = ViewportTransform(bounds);
        double invScale = 1.0 / Math.Max(0.1, scale);

        if (_holdPointerActive)
        {
            _holdPointerActive = false;
            _holdActive = false;
            if (slide is { Gesture: GestureKind.PressAndHold, HoldIsPeekOpen: false })
            {
                if (!fullMotion)
                {
                    slide.HoldProgress = 0;
                    slide.HoldPress = 0;
                    slide.HoldPressVel = 0;
                }
                BeginCoachCooldown();
            }
            return true;
        }

        if (_swipeDragging || _swipePending)
        {
            bool wasDragging = _swipeDragging;
            _swipeDragging = false;
            _swipePending = false;
            if (slide is { Gesture: GestureKind.Swipe, SwipeArchived: false })
            {
                if (!cancelled && wasDragging)
                {
                    double velX = _dragVelX * invScale;
                    slide.SwipeVel = velX;
                    bool flick = velX <= SwipeFlickVelocity && slide.SwipeX <= -36;
                    if (slide.SwipeX <= -SwipeThreshold || flick)
                    {
                        ArchiveSwipeSlide(slide, _targetSlideIndex, fullMotion, onGestureCompleted);
                        return true;
                    }
                }
                if (!fullMotion)
                {
                    slide.SwipeX = 0;
                    slide.SwipeVel = 0;
                }
                BeginCoachCooldown();
            }
            return true;
        }

        if (_pullDragging || _pullPending)
        {
            bool wasDragging = _pullDragging;
            _pullDragging = false;
            _pullPending = false;
            if (slide is { Gesture: GestureKind.PullToRefresh, PullRefreshing: false })
            {
                if (!cancelled && wasDragging)
                {
                    slide.PullVel = _dragVelY * invScale;
                    if (slide.PullY >= PullThreshold)
                    {
                        TriggerPullRefresh(slide, _targetSlideIndex, fullMotion, onGestureCompleted);
                        return true;
                    }
                }
                if (!fullMotion)
                {
                    slide.PullY = 0;
                    slide.PullVel = 0;
                }
                BeginCoachCooldown();
            }
            return true;
        }

        return false;
    }

    public bool HandleStageKeyDown(string key, bool fullMotion, Action<int>? onGestureCompleted)
    {
        if (_isCompleted || CurrentSlide() is not { } slide)
        {
            return false;
        }

        switch (slide.Gesture)
        {
            case GestureKind.Swipe:
                if (key is "ArrowLeft" or "Delete" or "Backspace")
                {
                    if (!slide.SwipeArchived)
                    {
                        ArchiveSwipeSlide(slide, _targetSlideIndex, fullMotion, onGestureCompleted);
                    }
                    return true;
                }
                break;

            case GestureKind.PressAndHold:
                if (key == "Escape" && slide.HoldIsPeekOpen)
                {
                    ClosePeekIfOpen(fullMotion);
                    return true;
                }
                if (key is " " or "Enter")
                {
                    if (slide.HoldIsPeekOpen)
                    {
                        ClosePeekIfOpen(fullMotion);
                    }
                    else if (_holdKey is null)
                    {
                        SuppressCoach(fullMotion);
                        if (!fullMotion)
                        {
                            slide.HoldProgress = 1;
                            slide.HoldIsPeekOpen = true;
                            slide.HoldCompletedOnce = true;
                            slide.HoldPeek = 1;
                            slide.HoldCheckPop = 1;
                            _currentStepCompleted = true;
                            onGestureCompleted?.Invoke(_targetSlideIndex);
                        }
                        else
                        {
                            _holdKey = key;
                            _holdActive = true;
                        }
                    }
                    return true;
                }
                break;

            case GestureKind.DoubleTap:
                if (key is "Enter" or " ")
                {
                    double elapsed = _hasLastKeyTap ? (_clock - _lastKeyTapClock) : double.PositiveInfinity;
                    if (elapsed <= DoubleTapKeyboardWindowSeconds)
                    {
                        _hasLastKeyTap = false;
                        TriggerDoubleTap(slide, _targetSlideIndex, new Point(200f, 172f), fullMotion, onGestureCompleted);
                    }
                    else
                    {
                        _hasLastKeyTap = true;
                        _lastKeyTapClock = _clock;
                        SuppressCoach(fullMotion);
                        slide.TapPoint = new Point(200f, 172f);
                        slide.TapRippleClock = 0;
                        slide.TapRipple = 0;
                        BeginCoachCooldown();
                    }
                    return true;
                }
                break;

            case GestureKind.PullToRefresh:
                if (key is "ArrowDown" or "Enter" or " ")
                {
                    if (!slide.PullRefreshing)
                    {
                        TriggerPullRefresh(slide, _targetSlideIndex, fullMotion, onGestureCompleted);
                    }
                    return true;
                }
                break;
        }
        return false;
    }

    public bool HandleStageKeyUp(string key)
    {
        if (_holdKey is { } held && string.Equals(held, key, StringComparison.Ordinal))
        {
            _holdKey = null;
            _holdActive = false;
            if (CurrentSlide() is { Gesture: GestureKind.PressAndHold, HoldIsPeekOpen: false })
            {
                BeginCoachCooldown();
            }
            return true;
        }
        return false;
    }

    public void HandleStageFocusLost()
    {
        if (_holdKey is not null)
        {
            _holdKey = null;
            _holdActive = false;
            BeginCoachCooldown();
        }
    }

    // --- Slide completion triggers & per-slide physics -------------------------------------------------------------

    private void ArchiveSwipeSlide(SlideState slide, int slideIndex, bool fullMotion, Action<int>? onGestureCompleted)
    {
        slide.SwipeArchived = true;
        if (!fullMotion)
        {
            slide.SwipeX = -440;
            slide.SwipeVel = 0;
            slide.SwipeGap = 1;
            slide.SwipeGapVel = 0;
        }
        else
        {
            slide.SwipeVel = Math.Min(slide.SwipeVel, -740);
        }
        SuppressCoach(fullMotion);
        _currentStepCompleted = true;
        onGestureCompleted?.Invoke(slideIndex);
    }

    private void TriggerPullRefresh(SlideState slide, int slideIndex, bool fullMotion, Action<int>? onGestureCompleted)
    {
        SuppressCoach(fullMotion);
        if (!fullMotion)
        {
            slide.PullRefreshing = false;
            slide.PullRefreshed = true;
            slide.PullY = 0;
            slide.PullVel = 0;
            slide.PullNewRow = 1;
            slide.PullNewRowVel = 0;
            _currentStepCompleted = true;
            onGestureCompleted?.Invoke(slideIndex);
            return;
        }
        slide.PullRefreshing = true;
        slide.PullRefreshClock = 0;
        slide.PullY = Math.Max(slide.PullY, 52);
    }

    private void TriggerDoubleTap(SlideState slide, int slideIndex, Point tapPoint, bool fullMotion, Action<int>? onGestureCompleted)
    {
        slide.TapLiked = true;
        slide.TapPoint = tapPoint;
        SuppressCoach(fullMotion);
        if (fullMotion)
        {
            StartHeartBurst(slide, tapPoint);
        }
        _currentStepCompleted = true;
        onGestureCompleted?.Invoke(slideIndex);
    }

    private static void StartHeartBurst(SlideState slide, Point point)
    {
        slide.TapPoint = point;
        slide.TapHeartScale = 0.25;
        slide.TapHeartScaleVel = 5.2;
        slide.TapHeartOpacity = 1;
        slide.TapHeartFloat = 0;
        slide.TapHeartClock = 0;
        slide.TapRippleClock = 0;
        slide.TapRipple = 0;
        slide.TapPulse = 0;
        slide.TapPulseVel = 6.2;
    }

    private static Point ClampToPostMedia(Point p) => new(
        Math.Clamp(p.X, 74f, 326f),
        Math.Clamp(p.Y, 108f, 240f));

    private static void EnsureCompletedVisual(SlideState slide, bool snap)
    {
        switch (slide.Gesture)
        {
            case GestureKind.Swipe:
                slide.SwipeArchived = true;
                if (snap)
                {
                    slide.SwipeX = -440;
                    slide.SwipeVel = 0;
                    slide.SwipeGap = 1;
                    slide.SwipeGapVel = 0;
                }
                else if (slide.SwipeX > -300)
                {
                    slide.SwipeVel = Math.Min(slide.SwipeVel, -760);
                }
                break;

            case GestureKind.PressAndHold:
                slide.HoldCompletedOnce = true;
                slide.HoldProgress = 1;
                slide.HoldIsPeekOpen = true;
                if (snap)
                {
                    slide.HoldPress = 0;
                    slide.HoldPressVel = 0;
                    slide.HoldPeek = 1;
                    slide.HoldPeekVel = 0;
                    slide.HoldCheckPop = 1;
                    slide.HoldCheckPopVel = 0;
                }
                else
                {
                    slide.HoldCheckPopVel = 3.2;
                }
                break;

            case GestureKind.DoubleTap:
                slide.TapLiked = true;
                slide.TapPoint = new Point(200f, 172f);
                if (snap)
                {
                    slide.TapHeartScale = 0;
                    slide.TapHeartOpacity = 0;
                    slide.TapHeartClock = -1;
                    slide.TapPulse = 0;
                }
                else
                {
                    StartHeartBurst(slide, slide.TapPoint);
                }
                break;

            case GestureKind.PullToRefresh:
                if (snap)
                {
                    slide.PullRefreshing = false;
                    slide.PullRefreshed = true;
                    slide.PullY = 0;
                    slide.PullVel = 0;
                    slide.PullNewRow = 1;
                    slide.PullNewRowVel = 0;
                }
                else if (!slide.PullRefreshing && !slide.PullRefreshed)
                {
                    slide.PullRefreshing = true;
                    slide.PullRefreshClock = 0;
                    slide.PullY = Math.Max(slide.PullY, 54);
                }
                break;
        }
    }

    private static bool IsSlideAnimating(SlideState slide)
    {
        if (Math.Abs(slide.SwipeVel) > 0.05 || Math.Abs(slide.SwipeGapVel) > 0.01 || Math.Abs(slide.SwipeIconPopVel) > 0.01)
            return true;
        if (slide.SwipeArchived && (slide.SwipeX > -438 || slide.SwipeGap < 0.995))
            return true;
        if (!slide.SwipeArchived && Math.Abs(slide.SwipeX) > 0.2)
            return true;
        if (Math.Abs(slide.HoldPressVel) > 0.01 || Math.Abs(slide.HoldPeekVel) > 0.01 || Math.Abs(slide.HoldCheckPopVel) > 0.01)
            return true;
        if (slide.HoldProgress > 0.001 && !slide.HoldCompletedOnce)
            return true;
        if (slide.TapHeartClock >= 0 || slide.TapRippleClock >= 0 || Math.Abs(slide.TapPulse) > 0.002 || Math.Abs(slide.TapPulseVel) > 0.01)
            return true;
        if (slide.PullRefreshing || Math.Abs(slide.PullY) > 0.2 || Math.Abs(slide.PullVel) > 0.05 ||
            Math.Abs(slide.PullNewRowVel) > 0.01 || Math.Abs(slide.PullArmedPopVel) > 0.01)
            return true;
        if (slide.PullRefreshed && slide.PullNewRow < 0.995)
            return true;
        return false;
    }

    private void StepSlide(SlideState slide, int slideIndex, double dt, bool full, Action<int>? onGestureCompleted)
    {
        bool isCurrent = !_isCompleted && slideIndex == _targetSlideIndex;
        switch (slide.Gesture)
        {
            case GestureKind.Swipe:
                StepSwipeSlide(slide, isCurrent, dt, full);
                break;
            case GestureKind.PressAndHold:
                StepHoldSlide(slide, slideIndex, isCurrent, dt, full, onGestureCompleted);
                break;
            case GestureKind.DoubleTap:
                StepDoubleTapSlide(slide, dt, full);
                break;
            case GestureKind.PullToRefresh:
                StepPullSlide(slide, slideIndex, isCurrent, dt, full, onGestureCompleted);
                break;
        }
    }

    private void StepSwipeSlide(SlideState slide, bool isCurrent, double dt, bool full)
    {
        if (slide.SwipeArchived)
        {
            StepSpring(in s_carouselSpring, ref slide.SwipeX, ref slide.SwipeVel, -440, dt, full);
            StepSpring(in s_carouselSpring, ref slide.SwipeGap, ref slide.SwipeGapVel, 1, dt, full);
        }
        else if (!isCurrent || !_swipeDragging)
        {
            double coachX = isCurrent && _coachVis > 0.01 ? _activeCoachPose.SwipeOffset * _coachVis : 0;
            if (isCurrent && _coachVis > 0.01 && Math.Abs(_activeCoachPose.SwipeOffset) > 0.1)
            {
                slide.SwipeX = coachX;
                slide.SwipeVel = 0;
            }
            else
            {
                StepSpring(in s_returnSpring, ref slide.SwipeX, ref slide.SwipeVel, 0, dt, full);
            }
            StepSpring(in s_carouselSpring, ref slide.SwipeGap, ref slide.SwipeGapVel, 0, dt, full);
        }

        bool armed = !slide.SwipeArchived && slide.SwipeX <= -SwipeThreshold;
        if (armed && !slide.SwipeWasArmed && full)
        {
            slide.SwipeIconPopVel = 4.2;
        }
        slide.SwipeWasArmed = armed;
        StepSpring(in s_snappySpring, ref slide.SwipeIconPop, ref slide.SwipeIconPopVel, armed ? 1 : 0, dt, full);
    }

    private void StepHoldSlide(SlideState slide, int slideIndex, bool isCurrent, double dt, bool full, Action<int>? onGestureCompleted)
    {
        if (isCurrent && _holdActive && !slide.HoldIsPeekOpen)
        {
            slide.HoldProgress = Math.Min(1.0, slide.HoldProgress + (dt / HoldDurationSeconds));
            StepSpring(in s_snappySpring, ref slide.HoldPress, ref slide.HoldPressVel, 1.0, dt, full);
            if (slide.HoldProgress >= 1.0)
            {
                _holdActive = false;
                _holdPointerActive = false;
                _holdKey = null;
                slide.HoldIsPeekOpen = true;
                slide.HoldCompletedOnce = true;
                slide.HoldCheckPopVel = full ? 3.5 : 0;
                SuppressCoach(full);
                _currentStepCompleted = true;
                onGestureCompleted?.Invoke(slideIndex);
            }
        }
        else
        {
            double coachHold = isCurrent && !slide.HoldCompletedOnce && _coachVis > 0.01 ? _activeCoachPose.HoldProgress * _coachVis : 0;
            double coachPress = isCurrent && !slide.HoldCompletedOnce && _coachVis > 0.01 ? _activeCoachPose.Press * _coachVis : 0;
            if (coachHold > 0.001)
            {
                slide.HoldProgress = coachHold;
            }
            else if (!slide.HoldIsPeekOpen)
            {
                slide.HoldProgress = full ? Math.Max(0, slide.HoldProgress - (dt * 3.6)) : 0;
            }
            StepSpring(in s_snappySpring, ref slide.HoldPress, ref slide.HoldPressVel, coachPress, dt, full);
        }

        double peekTarget = slide.HoldIsPeekOpen ? 1.0 : 0.0;
        StepSpring(in s_peekSpring, ref slide.HoldPeek, ref slide.HoldPeekVel, peekTarget, dt, full);
        double checkTarget = slide.HoldIsPeekOpen ? 1.0 : 0.0;
        StepSpring(in s_snappySpring, ref slide.HoldCheckPop, ref slide.HoldCheckPopVel, checkTarget, dt, full);
    }

    private static void StepDoubleTapSlide(SlideState slide, double dt, bool full)
    {
        if (slide.TapHeartClock >= 0)
        {
            slide.TapHeartClock += dt;
            if (full)
            {
                StepSpring(in s_heartSpring, ref slide.TapHeartScale, ref slide.TapHeartScaleVel, 1.0, dt, true);
                if (slide.TapHeartClock > 0.28)
                {
                    double u = Math.Clamp((slide.TapHeartClock - 0.28) / 0.56, 0, 1);
                    slide.TapHeartFloat = 34 * u * u;
                    slide.TapHeartOpacity = 1 - u;
                    if (u >= 1)
                    {
                        slide.TapHeartClock = -1;
                        slide.TapHeartOpacity = 0;
                    }
                }
                else
                {
                    slide.TapHeartOpacity = 1;
                    slide.TapHeartFloat = 0;
                }
            }
            else
            {
                slide.TapHeartClock = -1;
                slide.TapHeartOpacity = 0;
                slide.TapHeartScale = 0;
            }
        }

        if (slide.TapRippleClock >= 0)
        {
            slide.TapRippleClock += dt;
            slide.TapRipple = Math.Clamp(slide.TapRippleClock / 0.48, 0, 1);
            if (!full || slide.TapRipple >= 1)
            {
                slide.TapRippleClock = -1;
                slide.TapRipple = 0;
            }
        }

        StepSpring(in s_snappySpring, ref slide.TapPulse, ref slide.TapPulseVel, 0, dt, full);
    }

    private void StepPullSlide(SlideState slide, int slideIndex, bool isCurrent, double dt, bool full, Action<int>? onGestureCompleted)
    {
        if (slide.PullRefreshing)
        {
            slide.PullRefreshClock += dt;
            slide.PullSpinAngle = (slide.PullSpinAngle + (360 * 1.45 * dt)) % 360;
            StepSpring(in s_carouselSpring, ref slide.PullY, ref slide.PullVel, 48, dt, full);
            if (!full || slide.PullRefreshClock >= PullRefreshDuration)
            {
                slide.PullRefreshing = false;
                slide.PullRefreshed = true;
                _currentStepCompleted = true;
                onGestureCompleted?.Invoke(slideIndex);
            }
        }
        else if (!isCurrent || !_pullDragging)
        {
            double coachRaw = isCurrent && !slide.PullRefreshed && _coachVis > 0.01 ? _activeCoachPose.PullRaw * _coachVis : 0;
            if (coachRaw > 0.5)
            {
                slide.PullY = RubberBand.Apply(coachRaw, PullRubberDimension, RubberBand.DefaultFactor);
                slide.PullVel = 0;
            }
            else
            {
                StepSpring(in s_returnSpring, ref slide.PullY, ref slide.PullVel, 0, dt, full);
            }
        }

        bool armed = !slide.PullRefreshing && slide.PullY >= PullThreshold;
        if (armed && !slide.PullWasArmed && full)
        {
            slide.PullArmedPopVel = 3.8;
        }
        slide.PullWasArmed = armed;
        StepSpring(in s_snappySpring, ref slide.PullArmedPop, ref slide.PullArmedPopVel, armed ? 1 : 0, dt, full);

        double rowTarget = slide.PullRefreshed ? 1.0 : 0.0;
        StepSpring(in s_carouselSpring, ref slide.PullNewRow, ref slide.PullNewRowVel, rowTarget, dt, full);
    }

    private static void StepSpring(in SpringSpec spec, ref double pos, ref double vel, double target, double dt, bool full)
    {
        if (!full)
        {
            pos = target;
            vel = 0;
            return;
        }
        var (dx, nv) = SpringSolver.Evaluate(in spec, pos - target, vel, dt);
        pos = target + dx;
        vel = nv;
        if (Math.Abs(pos - target) < 0.001 && Math.Abs(vel) < 0.01)
        {
            pos = target;
            vel = 0;
        }
    }
}
