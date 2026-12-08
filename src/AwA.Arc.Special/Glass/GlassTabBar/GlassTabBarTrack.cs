using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Pure physics and selection-track state machine for <see cref="GlassTabBar"/>, ported 1:1 from
/// <c>TKCode.Arc.GlassLens</c> and <c>TKCode.Arc.GlassLensTrack</c>:
/// independent leading and trailing edge springs so the lens stretches organically toward its target and
/// draws itself together as it lands, tight drag spring for pointer scrubbing, snappy press-lift swell,
/// reduced-motion cross-fade, motion-off instant jump, and spring-smoothed pointer sheen.
/// </summary>
internal sealed class GlassTabBarTrack
{
    /// <summary>A press that moves farther than this (px) along the bar begins dragging the lens.</summary>
    public const double DragSlop = 4.0;

    /// <summary>The leading edge: quick, with a little give (<c>GlassLens.LeadSpring</c>).</summary>
    internal static readonly SpringSpec LeadSpring = SpringSpec.FromVisual(0.28, 0.16);

    /// <summary>The trailing edge: slower and calmer, so the lens stretches on the way (<c>GlassLens.TrailSpring</c>).</summary>
    internal static readonly SpringSpec TrailSpring = SpringSpec.FromVisual(0.46, 0.08);

    /// <summary>Following a dragging pointer: both edges, tight (<c>GlassLens.DragSpring</c>).</summary>
    internal static readonly SpringSpec DragSpring = SpringSpec.FromVisual(0.18, 0.0);

    /// <summary>Press swell spring (<c>ArcSpring.Snappy</c>).</summary>
    internal static readonly SpringSpec LiftSpring = ArcMotionPresets.Snappy;

    /// <summary>Pointer sheen follow spring (<c>GlassPaneGloss.s_follow</c>).</summary>
    internal static readonly SpringSpec SheenFollowSpring = SpringSpec.FromVisual(0.35, 0.0);

    private const double ReducedFadeOutDuration = 0.060; // Instant / 2 (60ms)
    private const double ReducedFadeInDuration = 0.120;  // Instant (120ms)
    private const double SheenFadeInDuration = 0.240;    // Standard (240ms)
    private const double SheenFadeOutDuration = 0.480;   // Considered (480ms)
    private const double OpacityFastDuration = 0.160;    // Fast (160ms)

    private enum FadePhase
    {
        None,
        FadingOut,
        FadingIn,
        RecoveringToOne,
    }

    // Independent left & right lens edges (in bar-local pixels)
    private double _left;
    private double _leftVel;
    private double _leftTarget;
    private SpringSpec _leftSpring = LeadSpring;
    private bool _leftAnimating;

    private double _right;
    private double _rightVel;
    private double _rightTarget;
    private SpringSpec _rightSpring = TrailSpring;
    private bool _rightAnimating;

    private double _top;
    private double _height;
    private bool _hasTarget;

    // Opacity & reduced-motion fade state
    private double _opacity = 1.0;
    private FadePhase _fadePhase = FadePhase.None;
    private double _fadeElapsed;
    private double _fadeStartOpacity = 1.0;
    private Rect _pendingFadeTarget;

    // Press / drag lift swell (0..1)
    private double _lift;
    private double _liftVel;
    private double _liftTarget;
    private bool _liftAnimating;

    // Pointer sheen (in bar-local pixels)
    private double _sheenX;
    private double _sheenY;
    private double _sheenVx;
    private double _sheenVy;
    private double _sheenTargetX;
    private double _sheenTargetY;
    private bool _sheenPosAnimating;
    private double _sheenAlpha;
    private double _sheenAlphaTarget;
    private bool _sheenAlphaAnimating;

    // Pointer drag / press state
    private long? _activePointerId;
    private int _pressIndex = -1;
    private double _pressX;
    private bool _dragging;
    private int _underLensIndex = -1;

    /// <summary>Whether the lens has been placed at least once.</summary>
    public bool HasTarget => _hasTarget;

    /// <summary>Current lens rectangle in bar-local pixels, without press swell.</summary>
    public Rect CurrentRect => new(
        (float)_left,
        (float)_top,
        (float)Math.Max(0.0, _right - _left),
        (float)_height);

    /// <summary>Target lens rectangle in bar-local pixels.</summary>
    public Rect TargetRect => new(
        (float)_leftTarget,
        (float)_top,
        (float)Math.Max(0.0, _rightTarget - _leftTarget),
        (float)_height);

    /// <summary>Current lens opacity (0..1).</summary>
    public double CurrentOpacity => _opacity;

    /// <summary>Current press swell factor (0..1).</summary>
    public double CurrentLift => _lift;

    /// <summary>True while either lens edge is still springing.</summary>
    public bool IsLensMoving => _leftAnimating || _rightAnimating || _fadePhase != FadePhase.None;

    /// <summary>True while any animation (lens, lift, fade, or sheen) is active.</summary>
    public bool IsAnimating => IsLensMoving || _liftAnimating || _sheenPosAnimating || _sheenAlphaAnimating;

    /// <summary>Current pointer sheen center in bar-local pixels.</summary>
    public Point SheenLocalPosition => new((float)_sheenX, (float)_sheenY);

    /// <summary>Current pointer sheen opacity (0..1).</summary>
    public double SheenAlpha => _sheenAlpha;

    /// <summary>True while the pointer is actively dragging the lens.</summary>
    public bool IsDragging => _dragging;

    /// <summary>The tab index currently under the lens (selected tab or dragged-over tab).</summary>
    public int UnderLensIndex => _underLensIndex;

    /// <summary>Active captured pointer id, if any.</summary>
    public long? ActivePointerId => _activePointerId;

    /// <summary>Tab index initially pressed by the active pointer, or -1.</summary>
    public int PressIndex => _pressIndex;

    public void SetUnderLens(int index) => _underLensIndex = index;

    /// <summary>
    /// Moves the lens onto <paramref name="target"/> (bar-local pixels). Without <paramref name="animate"/>
    /// (first placement or resize) it snaps immediately. At <see cref="ArcMotionLevel.Full"/> the edge on the
    /// side of travel leads and the other trails so the lens stretches; at <see cref="ArcMotionLevel.Reduced"/>
    /// it fades out and back in at the new target; at <see cref="ArcMotionLevel.Off"/> it jumps at once.
    /// </summary>
    public void MoveTo(Rect target, bool animate, ArcMotionLevel motionLevel)
    {
        _top = target.Top;
        _height = target.Height;

        if (!_hasTarget || !animate || motionLevel == ArcMotionLevel.Off)
        {
            _hasTarget = true;
            _fadePhase = FadePhase.None;
            _left = _leftTarget = target.Left;
            _right = _rightTarget = target.Right;
            _leftVel = 0.0;
            _rightVel = 0.0;
            _leftAnimating = false;
            _rightAnimating = false;
            _opacity = 1.0;
            return;
        }

        if (motionLevel == ArcMotionLevel.Reduced)
        {
            _pendingFadeTarget = target;
            _leftTarget = target.Left;
            _rightTarget = target.Right;
            _leftAnimating = false;
            _rightAnimating = false;
            _leftVel = 0.0;
            _rightVel = 0.0;
            _fadePhase = FadePhase.FadingOut;
            _fadeElapsed = 0.0;
            _fadeStartOpacity = _opacity;
            return;
        }

        double currentCenter = (_left + _right) * 0.5;
        bool forward = target.Center.X >= currentCenter;

        _leftTarget = target.Left;
        _rightTarget = target.Right;
        _leftSpring = forward ? TrailSpring : LeadSpring;
        _rightSpring = forward ? LeadSpring : TrailSpring;
        _leftAnimating = Math.Abs(_left - _leftTarget) >= 0.05 || Math.Abs(_leftVel) >= 0.25;
        _rightAnimating = Math.Abs(_right - _rightTarget) >= 0.05 || Math.Abs(_rightVel) >= 0.25;

        if (_opacity < 0.999)
        {
            _fadePhase = FadePhase.RecoveringToOne;
            _fadeElapsed = 0.0;
            _fadeStartOpacity = _opacity;
        }
        else
        {
            _fadePhase = FadePhase.None;
        }
    }

    /// <summary>Follows a dragging pointer to <paramref name="target"/> on a tight spring (jumps below full motion).</summary>
    public void DragTo(Rect target, ArcMotionLevel motionLevel)
    {
        _hasTarget = true;
        _top = target.Top;
        _height = target.Height;
        _fadePhase = FadePhase.None;
        _opacity = 1.0;

        if (motionLevel != ArcMotionLevel.Full)
        {
            _left = _leftTarget = target.Left;
            _right = _rightTarget = target.Right;
            _leftVel = 0.0;
            _rightVel = 0.0;
            _leftAnimating = false;
            _rightAnimating = false;
            return;
        }

        _leftTarget = target.Left;
        _rightTarget = target.Right;
        _leftSpring = DragSpring;
        _rightSpring = DragSpring;
        _leftAnimating = true;
        _rightAnimating = true;
    }

    /// <summary>Swells the lens while pressed/dragged (full motion only) and settles it when released.</summary>
    public void SetLifted(bool lifted, ArcMotionLevel motionLevel)
    {
        double target = lifted && motionLevel == ArcMotionLevel.Full ? 1.0 : 0.0;
        if (Math.Abs(_liftTarget - target) < 0.001)
        {
            if (motionLevel != ArcMotionLevel.Full)
            {
                _lift = target;
                _liftVel = 0.0;
                _liftAnimating = false;
            }
            return;
        }

        _liftTarget = target;
        if (motionLevel == ArcMotionLevel.Full)
        {
            _liftAnimating = true;
        }
        else
        {
            _lift = target;
            _liftVel = 0.0;
            _liftAnimating = false;
        }
    }

    /// <summary>Moves the glass pane sheen toward <paramref name="barLocalPos"/> or fades it out when null.</summary>
    public void PointAt(Point? barLocalPos, bool allowSheen, ArcMotionLevel motionLevel)
    {
        if (barLocalPos is { } pos && allowSheen && motionLevel == ArcMotionLevel.Full)
        {
            if (_sheenAlpha <= 0.001)
            {
                _sheenX = _sheenTargetX = pos.X;
                _sheenY = _sheenTargetY = pos.Y;
                _sheenVx = 0.0;
                _sheenVy = 0.0;
                _sheenPosAnimating = false;
            }
            else
            {
                _sheenTargetX = pos.X;
                _sheenTargetY = pos.Y;
                _sheenPosAnimating = true;
            }

            if (_sheenAlphaTarget < 1.0)
            {
                _sheenAlphaTarget = 1.0;
                _sheenAlphaAnimating = true;
            }
            return;
        }

        if (barLocalPos is null && motionLevel == ArcMotionLevel.Full)
        {
            if (_sheenAlphaTarget > 0.0 || _sheenAlpha > 0.001)
            {
                _sheenAlphaTarget = 0.0;
                _sheenAlphaAnimating = true;
            }
        }
        else
        {
            _sheenAlpha = 0.0;
            _sheenAlphaTarget = 0.0;
            _sheenAlphaAnimating = false;
            _sheenPosAnimating = false;
        }
    }

    public void BeginPress(long pointerId, int index, double localX, bool isSelected, ArcMotionLevel motionLevel)
    {
        _activePointerId = pointerId;
        _pressIndex = index;
        _pressX = localX;
        _dragging = false;
        if (isSelected)
        {
            SetLifted(true, motionLevel);
        }
    }

    /// <summary>
    /// Processes a pointer move while captured. Returns true if the move transitioned into or continued dragging.
    /// Matches <c>GlassLensTrack.OnPointerMoved</c>: only pressing on the selected tab initiates lens scrubbing.
    /// </summary>
    public bool TryDragMove(
        long pointerId,
        double localX,
        int selectedIndex,
        ReadOnlySpan<Rect> tabRects,
        ReadOnlySpan<bool> usable,
        ArcMotionLevel motionLevel,
        out int newUnderLens)
    {
        newUnderLens = _underLensIndex;
        if (_activePointerId != pointerId)
        {
            return false;
        }

        if (!_dragging)
        {
            if (_pressIndex != selectedIndex || Math.Abs(localX - _pressX) < DragSlop)
            {
                return false;
            }
            _dragging = true;
            SetLifted(true, motionLevel);
        }

        if (ComputeDragRect(localX, tabRects, usable) is { } dragRect)
        {
            DragTo(dragRect, motionLevel);
            int nearest = NearestIndex(dragRect.Center.X, tabRects, usable);
            if (nearest >= 0)
            {
                _underLensIndex = nearest;
                newUnderLens = nearest;
            }
        }

        return true;
    }

    /// <summary>
    /// Finishes an active pointer interaction on release and returns the resolved target tab index (-1 if none).
    /// </summary>
    public int FinishRelease(
        long pointerId,
        double localX,
        ReadOnlySpan<Rect> tabRects,
        ReadOnlySpan<bool> usable,
        ArcMotionLevel motionLevel,
        out bool wasDragging)
    {
        wasDragging = false;
        if (_activePointerId != pointerId)
        {
            return -1;
        }

        wasDragging = _dragging;
        int target = _dragging
            ? NearestIndex(CurrentRect.Center.X, tabRects, usable)
            : (HitIndex(localX, tabRects, usable) == _pressIndex ? _pressIndex : -1);

        CancelPointer(motionLevel);
        return target;
    }

    public void CancelPointer(ArcMotionLevel motionLevel)
    {
        _activePointerId = null;
        _pressIndex = -1;
        _dragging = false;
        SetLifted(false, motionLevel);
    }

    /// <summary>Advances all springs and fades by <paramref name="dt"/> seconds. Returns true if another frame is needed.</summary>
    public bool StepFrame(double dt)
    {
        double clampedDt = Math.Clamp(dt, 1.0 / 240.0, 1.0 / 20.0);

        if (_leftAnimating)
        {
            _leftAnimating = StepPixelSpring(ref _left, ref _leftVel, _leftTarget, clampedDt, in _leftSpring);
        }
        if (_rightAnimating)
        {
            _rightAnimating = StepPixelSpring(ref _right, ref _rightVel, _rightTarget, clampedDt, in _rightSpring);
        }
        if (_liftAnimating)
        {
            _liftAnimating = ArcSpecialParts.StepSpring(ref _lift, ref _liftVel, _liftTarget, clampedDt, in LiftSpring);
        }

        if (_fadePhase != FadePhase.None)
        {
            _fadeElapsed += clampedDt;
            switch (_fadePhase)
            {
                case FadePhase.FadingOut:
                {
                    double t = Math.Clamp(_fadeElapsed / ReducedFadeOutDuration, 0.0, 1.0);
                    double eased = t * t; // ease-in exit
                    _opacity = _fadeStartOpacity * (1.0 - eased);
                    if (t >= 1.0)
                    {
                        _opacity = 0.0;
                        _left = _leftTarget = _pendingFadeTarget.Left;
                        _right = _rightTarget = _pendingFadeTarget.Right;
                        _top = _pendingFadeTarget.Top;
                        _height = _pendingFadeTarget.Height;
                        _fadePhase = FadePhase.FadingIn;
                        _fadeElapsed = 0.0;
                    }
                    break;
                }
                case FadePhase.FadingIn:
                {
                    double t = Math.Clamp(_fadeElapsed / ReducedFadeInDuration, 0.0, 1.0);
                    double inv = 1.0 - t;
                    double eased = 1.0 - inv * inv; // ease-out enter
                    _opacity = eased;
                    if (t >= 1.0)
                    {
                        _opacity = 1.0;
                        _fadePhase = FadePhase.None;
                    }
                    break;
                }
                case FadePhase.RecoveringToOne:
                {
                    double t = Math.Clamp(_fadeElapsed / OpacityFastDuration, 0.0, 1.0);
                    _opacity = _fadeStartOpacity + (1.0 - _fadeStartOpacity) * t;
                    if (t >= 1.0)
                    {
                        _opacity = 1.0;
                        _fadePhase = FadePhase.None;
                    }
                    break;
                }
            }
        }

        if (_sheenPosAnimating)
        {
            bool mx = StepPixelSpring(ref _sheenX, ref _sheenVx, _sheenTargetX, clampedDt, in SheenFollowSpring);
            bool my = StepPixelSpring(ref _sheenY, ref _sheenVy, _sheenTargetY, clampedDt, in SheenFollowSpring);
            _sheenPosAnimating = mx || my;
        }

        if (_sheenAlphaAnimating)
        {
            double dur = _sheenAlphaTarget > _sheenAlpha ? SheenFadeInDuration : SheenFadeOutDuration;
            double step = clampedDt / Math.Max(0.001, dur);
            if (_sheenAlpha < _sheenAlphaTarget)
            {
                _sheenAlpha = Math.Min(_sheenAlphaTarget, _sheenAlpha + step);
            }
            else
            {
                _sheenAlpha = Math.Max(_sheenAlphaTarget, _sheenAlpha - step);
            }
            if (Math.Abs(_sheenAlpha - _sheenAlphaTarget) < 0.002)
            {
                _sheenAlpha = _sheenAlphaTarget;
                _sheenAlphaAnimating = false;
            }
        }

        return IsAnimating;
    }

    /// <summary>The usable tab whose box holds <paramref name="x"/> (bar-local pixels), or -1.</summary>
    public static int HitIndex(double x, ReadOnlySpan<Rect> tabRects, ReadOnlySpan<bool> usable)
    {
        int count = Math.Min(tabRects.Length, usable.Length);
        for (int i = 0; i < count; i++)
        {
            var r = tabRects[i];
            if (x >= r.Left && x < r.Right)
            {
                return usable[i] ? i : -1;
            }
        }
        return -1;
    }

    /// <summary>The usable tab whose center is nearest to <paramref name="x"/>, or -1.</summary>
    public static int NearestIndex(double x, ReadOnlySpan<Rect> tabRects, ReadOnlySpan<bool> usable)
    {
        int count = Math.Min(tabRects.Length, usable.Length);
        int best = -1;
        double bestDist = double.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (!usable[i]) continue;
            double d = Math.Abs(tabRects[i].Center.X - x);
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        return best;
    }

    /// <summary>
    /// Exact port of <c>GlassLensTrack.DragRect</c>: centered on the pointer between the first and last
    /// usable tabs, width smoothly blended between adjacent tabs, height matching the nearest tab.
    /// </summary>
    public static Rect? ComputeDragRect(double x, ReadOnlySpan<Rect> tabRects, ReadOnlySpan<bool> usable)
    {
        int count = Math.Min(tabRects.Length, usable.Length);
        Rect? first = null;
        Rect? last = null;
        Rect? before = null;
        Rect? after = null;

        for (int i = 0; i < count; i++)
        {
            if (!usable[i]) continue;
            var rect = tabRects[i];
            if (rect.Width <= 0f) continue;

            first ??= rect;
            last = rect;
            if (rect.Center.X <= x)
            {
                before = rect;
            }
            else
            {
                after ??= rect;
            }
        }

        if (first is not { } start || last is not { } end)
        {
            return null;
        }

        double center = Math.Clamp(x, start.Center.X, end.Center.X);
        var from = before ?? start;
        var to = after ?? end;
        double span = to.Center.X - from.Center.X;
        double t = span > 0.5 ? Math.Clamp((center - from.Center.X) / span, 0.0, 1.0) : 0.0;
        double width = from.Width + (to.Width - from.Width) * t;
        var near = t < 0.5 ? from : to;
        return new Rect((float)(center - width * 0.5), near.Top, (float)width, near.Height);
    }

    /// <summary>
    /// Exact port of <c>GlassLensTrack.Step</c>: next usable index from <paramref name="from"/> in
    /// <paramref name="direction"/>, wrapping when <paramref name="from"/> is in-range; -1 if none.
    /// </summary>
    public static int StepNavigation(int from, int direction, int count, Func<int, bool> isUsable)
    {
        if (count <= 0)
        {
            return -1;
        }
        bool wraps = from >= 0 && from < count;
        int index = from;
        for (int n = 0; n < count; n++)
        {
            index += direction;
            if (index < 0 || index >= count)
            {
                if (!wraps)
                {
                    return -1;
                }
                index = index < 0 ? count - 1 : 0;
            }
            if (isUsable(index))
            {
                return index;
            }
        }
        return -1;
    }

    private static bool StepPixelSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec)
    {
        double dx = value - target;
        if (Math.Abs(dx) < 0.08 && Math.Abs(velocity) < 0.5)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        return Math.Abs(nextDx) >= 0.08 || Math.Abs(nextV) >= 0.5;
    }
}
