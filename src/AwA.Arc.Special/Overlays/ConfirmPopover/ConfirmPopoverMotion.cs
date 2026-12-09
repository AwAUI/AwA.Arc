using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>Computed placement geometry for a <see cref="ConfirmPopover"/> relative to its anchor and viewport.</summary>
internal readonly record struct ConfirmPopoverPlacementResult(
    float X,
    float Y,
    ConfirmPopoverPlacement ActualSide,
    ConfirmPopoverAlignment Alignment,
    float ArrowCenterOffset,
    float OriginX,
    float OriginY);

/// <summary>
/// Pure placement, viewport flip/shift, directional caret alignment, and transform-origin geometry
/// for <see cref="ConfirmPopover"/> (mirroring <c>TKCode.Arc.OverlayAnchoredPresence</c> + Popper collision flipping).
/// </summary>
internal static class ConfirmPopoverLayout
{
    public static ConfirmPopoverPlacementResult Compute(
        Rect anchorRect,
        Size panelSize,
        Rect viewport,
        ConfirmPopoverPlacement preferredSide,
        ConfirmPopoverAlignment alignment,
        float sideOffset,
        bool showArrow,
        float cornerRadius,
        float viewportPadding = ConfirmPopoverTokens.ViewportPadding)
    {
        float pw = MathF.Max(panelSize.Width, ConfirmPopoverTokens.PanelMinWidth);
        float ph = MathF.Max(panelSize.Height, 48f);
        float gap = MathF.Max(0f, sideOffset) + (showArrow ? ConfirmPopoverTokens.ArrowHeight : 0f);

        ConfirmPopoverPlacement side = ResolveSide(anchorRect, pw, ph, viewport, preferredSide, gap, viewportPadding);

        float x;
        float y;
        if (side is ConfirmPopoverPlacement.Top or ConfirmPopoverPlacement.Bottom)
        {
            y = side == ConfirmPopoverPlacement.Bottom
                ? anchorRect.Bottom + gap
                : anchorRect.Top - gap - ph;

            x = alignment switch
            {
                ConfirmPopoverAlignment.Start => anchorRect.Left,
                ConfirmPopoverAlignment.End => anchorRect.Right - pw,
                _ => anchorRect.Center.X - pw * 0.5f,
            };

            if (viewport.Width > 0f)
            {
                float minX = viewport.Left + viewportPadding;
                float maxX = MathF.Max(minX, viewport.Right - viewportPadding - pw);
                x = Math.Clamp(x, minX, maxX);
            }
            if (viewport.Height > 0f)
            {
                float minY = viewport.Top + viewportPadding;
                float maxY = MathF.Max(minY, viewport.Bottom - viewportPadding - ph);
                y = Math.Clamp(y, minY, maxY);
            }
        }
        else
        {
            x = side == ConfirmPopoverPlacement.Right
                ? anchorRect.Right + gap
                : anchorRect.Left - gap - pw;

            y = alignment switch
            {
                ConfirmPopoverAlignment.Start => anchorRect.Top,
                ConfirmPopoverAlignment.End => anchorRect.Bottom - ph,
                _ => anchorRect.Center.Y - ph * 0.5f,
            };

            if (viewport.Height > 0f)
            {
                float minY = viewport.Top + viewportPadding;
                float maxY = MathF.Max(minY, viewport.Bottom - viewportPadding - ph);
                y = Math.Clamp(y, minY, maxY);
            }
            if (viewport.Width > 0f)
            {
                float minX = viewport.Left + viewportPadding;
                float maxX = MathF.Max(minX, viewport.Right - viewportPadding - pw);
                x = Math.Clamp(x, minX, maxX);
            }
        }

        // Compute directional caret center clamped safely inside the rounded corners.
        float clampedR = MathF.Min(cornerRadius, MathF.Min(pw, ph) * 0.5f);
        float minEdgePad = clampedR + ConfirmPopoverTokens.ArrowWidth * 0.5f + ConfirmPopoverTokens.ArrowFillet + 2f;
        float arrowCenter;
        float originX;
        float originY;

        if (side is ConfirmPopoverPlacement.Top or ConfirmPopoverPlacement.Bottom)
        {
            float idealArrowX = anchorRect.Center.X - x;
            float maxArrowX = MathF.Max(minEdgePad, pw - minEdgePad);
            arrowCenter = pw > minEdgePad * 2f ? Math.Clamp(idealArrowX, minEdgePad, maxArrowX) : pw * 0.5f;

            // Transform origin: follows the caret / alignment edge closest to the trigger.
            float along = showArrow
                ? arrowCenter
                : alignment switch
                {
                    ConfirmPopoverAlignment.Start => 0f,
                    ConfirmPopoverAlignment.End => pw,
                    _ => pw * 0.5f,
                };
            originX = along;
            originY = side == ConfirmPopoverPlacement.Top ? ph : 0f;
        }
        else
        {
            float idealArrowY = anchorRect.Center.Y - y;
            float maxArrowY = MathF.Max(minEdgePad, ph - minEdgePad);
            arrowCenter = ph > minEdgePad * 2f ? Math.Clamp(idealArrowY, minEdgePad, maxArrowY) : ph * 0.5f;

            float along = showArrow
                ? arrowCenter
                : alignment switch
                {
                    ConfirmPopoverAlignment.Start => 0f,
                    ConfirmPopoverAlignment.End => ph,
                    _ => ph * 0.5f,
                };
            originX = side == ConfirmPopoverPlacement.Left ? pw : 0f;
            originY = along;
        }

        return new ConfirmPopoverPlacementResult(
            MathF.Round(x),
            MathF.Round(y),
            side,
            alignment,
            arrowCenter,
            originX,
            originY);
    }

    private static ConfirmPopoverPlacement ResolveSide(
        Rect anchor,
        float pw,
        float ph,
        Rect viewport,
        ConfirmPopoverPlacement preferred,
        float gap,
        float pad)
    {
        if (viewport.Width <= 0f || viewport.Height <= 0f)
        {
            return preferred;
        }

        float spaceTop = anchor.Top - (viewport.Top + pad);
        float spaceBottom = (viewport.Bottom - pad) - anchor.Bottom;
        float spaceLeft = anchor.Left - (viewport.Left + pad);
        float spaceRight = (viewport.Right - pad) - anchor.Right;

        return preferred switch
        {
            ConfirmPopoverPlacement.Bottom => spaceBottom < ph + gap && spaceTop > spaceBottom
                ? ConfirmPopoverPlacement.Top
                : ConfirmPopoverPlacement.Bottom,
            ConfirmPopoverPlacement.Top => spaceTop < ph + gap && spaceBottom > spaceTop
                ? ConfirmPopoverPlacement.Bottom
                : ConfirmPopoverPlacement.Top,
            ConfirmPopoverPlacement.Right => spaceRight < pw + gap && spaceLeft > spaceRight
                ? ConfirmPopoverPlacement.Left
                : ConfirmPopoverPlacement.Right,
            ConfirmPopoverPlacement.Left => spaceLeft < pw + gap && spaceRight > spaceLeft
                ? ConfirmPopoverPlacement.Right
                : ConfirmPopoverPlacement.Left,
            _ => preferred,
        };
    }

    /// <summary>Computes the directional travel offset matching <c>OverlayAnchoredPresence.Apply</c>.</summary>
    public static (float OffsetX, float OffsetY) TravelOffset(ConfirmPopoverPlacement actualSide, double travelPx)
    {
        float t = (float)travelPx;
        return actualSide switch
        {
            ConfirmPopoverPlacement.Top => (0f, t),
            ConfirmPopoverPlacement.Left => (t, 0f),
            ConfirmPopoverPlacement.Right => (-t, 0f),
            _ => (0f, -t),
        };
    }
}

/// <summary>
/// Faithful math port of <c>TKCode.Arc.Motion.ArcEasings</c> (<c>CssSpring</c>, <c>Enter</c>, <c>Standard</c>)
/// plus imperative animation state for <see cref="ConfirmPopover"/> (entrance/exit reversal mid-flight,
/// async busy spinner cross-fade, error retry damped shake, and confirmed mark morph).
/// </summary>
internal sealed class ConfirmPopoverMotionEngine
{
    /// <summary>Official Arc <c>--ease-spring</c> 37-stop linear() curve paired with 580ms.</summary>
    private static readonly double[] s_cssSpringPoints =
    [
        0, 0.0258, 0.09, 0.1763, 0.2732, 0.3724, 0.4683, 0.5573, 0.6376, 0.7082, 0.7689, 0.8202, 0.8628, 0.8976,
        0.9256, 0.9476, 0.9648, 0.9778, 0.9875, 0.9945, 0.9994, 1.0026, 1.0047, 1.0058, 1.0062, 1.0062, 1.0059,
        1.0055, 1.0049, 1.0043, 1.0036, 1.0031, 1.0025, 1.002, 1.0016, 1.0013, 1,
    ];

    private static readonly SpringSpec s_shakeSpring = SpringSpec.FromPhysical(920.0, 26.0);

    private bool _isOpen;
    private bool _isClosing;
    private bool _still;

    // Opacity tween
    private double _opacity;
    private double _opacityFrom;
    private double _opacityTarget;
    private double _opacityElapsedMs;
    private double _opacityDurationMs;
    private bool _opacityUseEnterEase;
    private bool _opacityRunning;

    // Pose (travel & scale) tween
    private double _travel;
    private double _travelFrom;
    private double _travelTarget;
    private double _scale = 1.0;
    private double _scaleFrom = 1.0;
    private double _scaleTarget = 1.0;
    private double _poseElapsedMs;
    private double _poseDurationMs;
    private bool _poseUseCssSpring;
    private bool _poseRunning;

    // Busy spinner crossfade & rotation
    private bool _busy;
    private double _busyFade;
    private double _spinnerAngleRad;

    // Error horizontal spring shake & border flash
    private double _shakeX;
    private double _shakeV;
    private double _errorPulse;

    // Confirmed morph flash (mark transitions to success check on confirm)
    private double _confirmFlash;

    public double Opacity => Math.Clamp(_opacity, 0.0, 1.0);
    public double Travel => _travel;
    public double Scale => _scale;
    public double ShakeX => _shakeX;
    public double ErrorPulse => Math.Clamp(_errorPulse, 0.0, 1.0);
    public double BusyFade => Math.Clamp(_busyFade, 0.0, 1.0);
    public double SpinnerAngleRad => _spinnerAngleRad;
    public double ConfirmFlash => Math.Clamp(_confirmFlash, 0.0, 1.0);
    public bool IsClosing => _isClosing;
    public bool IsOpen => _isOpen;

    public bool IsAnimating =>
        _opacityRunning
        || _poseRunning
        || _busy
        || _busyFade > 0.002
        || Math.Abs(_shakeX) > 0.02
        || Math.Abs(_shakeV) > 0.1
        || _errorPulse > 0.002
        || (_confirmFlash > 0.002 && _confirmFlash < 0.998);

    /// <summary>Snaps immediately to settled open state (used when <c>IsOpen = true</c> on first mount or Motion Off).</summary>
    public void SnapOpen()
    {
        _isOpen = true;
        _isClosing = false;
        _still = false;
        _opacity = 1.0;
        _opacityRunning = false;
        _travel = 0.0;
        _scale = 1.0;
        _poseRunning = false;
        _shakeX = 0.0;
        _shakeV = 0.0;
        _errorPulse = 0.0;
        _confirmFlash = 0.0;
    }

    /// <summary>Snaps immediately to hidden closed state.</summary>
    public void SnapClosed()
    {
        _isOpen = false;
        _isClosing = false;
        _opacity = 0.0;
        _opacityRunning = false;
        _travel = ConfirmPopoverTokens.EnterTravelPx;
        _scale = ConfirmPopoverTokens.EnterScale;
        _poseRunning = false;
        _busy = false;
        _busyFade = 0.0;
        _shakeX = 0.0;
        _shakeV = 0.0;
        _errorPulse = 0.0;
        _confirmFlash = 0.0;
    }

    /// <summary>Starts the official <c>OverlayAnchoredPresence</c> Popover entrance (reversing mid-flight if closing).</summary>
    public void StartOpen(ArcMotionLevel level)
    {
        bool reopening = _isClosing;
        _isOpen = true;
        _isClosing = false;
        _confirmFlash = 0.0;
        _errorPulse = 0.0;
        _shakeX = 0.0;
        _shakeV = 0.0;

        if (level == ArcMotionLevel.Off)
        {
            SnapOpen();
            return;
        }

        if (!reopening)
        {
            _still = level != ArcMotionLevel.Full;
            _opacity = 0.0;
            _travel = _still ? 0.0 : ConfirmPopoverTokens.EnterTravelPx;
            _scale = _still ? 1.0 : ConfirmPopoverTokens.EnterScale;
        }

        _opacityFrom = _opacity;
        _opacityTarget = 1.0;
        _opacityElapsedMs = 0.0;
        _opacityDurationMs = level == ArcMotionLevel.Reduced
            ? ConfirmPopoverTokens.ReducedFadeDurationMs
            : ConfirmPopoverTokens.EnterFadeDurationMs;
        _opacityUseEnterEase = level == ArcMotionLevel.Full;
        _opacityRunning = true;

        if (_still)
        {
            _travel = 0.0;
            _scale = 1.0;
            _poseRunning = false;
        }
        else
        {
            _travelFrom = _travel;
            _travelTarget = 0.0;
            _scaleFrom = _scale;
            _scaleTarget = 1.0;
            _poseElapsedMs = 0.0;
            _poseDurationMs = ConfirmPopoverTokens.EnterPoseDurationMs;
            _poseUseCssSpring = true;
            _poseRunning = true;
        }
    }

    /// <summary>Starts the official <c>OverlayAnchoredPresence</c> Popover exit. Returns true if exit completes immediately.</summary>
    public bool StartClose(ArcMotionLevel level, bool confirmed)
    {
        _isOpen = false;
        _busy = false;
        if (confirmed)
        {
            _confirmFlash = 1.0;
        }

        if (level == ArcMotionLevel.Off)
        {
            SnapClosed();
            return true;
        }

        _isClosing = true;
        double duration = level == ArcMotionLevel.Reduced
            ? ConfirmPopoverTokens.ReducedFadeDurationMs
            : ConfirmPopoverTokens.ExitDurationMs;

        _opacityFrom = _opacity;
        _opacityTarget = 0.0;
        _opacityElapsedMs = 0.0;
        _opacityDurationMs = duration;
        _opacityUseEnterEase = false;
        _opacityRunning = true;

        if (!_still && level == ArcMotionLevel.Full)
        {
            _travelFrom = _travel;
            _travelTarget = ConfirmPopoverTokens.ExitTravelPx;
            _scaleFrom = _scale;
            _scaleTarget = ConfirmPopoverTokens.ExitScale;
            _poseElapsedMs = 0.0;
            _poseDurationMs = duration;
            _poseUseCssSpring = false;
            _poseRunning = true;
        }
        else
        {
            _poseRunning = false;
        }

        return false;
    }

    public void SetBusy(bool busy, ArcMotionLevel level)
    {
        _busy = busy;
        if (level == ArcMotionLevel.Off)
        {
            _busyFade = busy ? 1.0 : 0.0;
        }
    }

    /// <summary>Triggers a subtle damped horizontal retry shake + danger rim flash on failed confirm handler.</summary>
    public void TriggerErrorShake(ArcMotionLevel level)
    {
        _errorPulse = 1.0;
        if (level == ArcMotionLevel.Full)
        {
            _shakeX = 0.0;
            _shakeV = 210.0; // ~5.5px damped peak amplitude at k=920, c=26
        }
        else
        {
            _shakeX = 0.0;
            _shakeV = 0.0;
        }
    }

    /// <summary>Advances all motion channels by <paramref name="dtMs"/>. Returns true when an exit animation just completed.</summary>
    public bool Step(double dtMs, ArcMotionLevel level)
    {
        double clampedMs = Math.Clamp(dtMs, 0.5, 50.0);
        double dtSec = clampedMs * 0.001;
        bool exitCompleted = false;

        if (_opacityRunning)
        {
            _opacityElapsedMs += clampedMs;
            double p = _opacityDurationMs <= 0.0 ? 1.0 : Math.Clamp(_opacityElapsedMs / _opacityDurationMs, 0.0, 1.0);
            double eased = _opacityUseEnterEase ? EaseEnter(p) : EaseStandard(p);
            _opacity = _opacityFrom + (_opacityTarget - _opacityFrom) * eased;
            if (p >= 1.0)
            {
                _opacity = _opacityTarget;
                _opacityRunning = false;
                if (_isClosing)
                {
                    _isClosing = false;
                    _poseRunning = false;
                    exitCompleted = true;
                }
            }
        }

        if (_poseRunning)
        {
            _poseElapsedMs += clampedMs;
            double p = _poseDurationMs <= 0.0 ? 1.0 : Math.Clamp(_poseElapsedMs / _poseDurationMs, 0.0, 1.0);
            double eased = _poseUseCssSpring ? EaseCssSpring(p) : EaseStandard(p);
            _travel = _travelFrom + (_travelTarget - _travelFrom) * eased;
            _scale = _scaleFrom + (_scaleTarget - _scaleFrom) * eased;
            if (p >= 1.0)
            {
                _travel = _travelTarget;
                _scale = _scaleTarget;
                _poseRunning = false;
            }
        }

        // Busy spinner crossfade & continuous rotation
        double busyTarget = _busy ? 1.0 : 0.0;
        if (level == ArcMotionLevel.Off)
        {
            _busyFade = busyTarget;
        }
        else if (Math.Abs(_busyFade - busyTarget) > 0.001)
        {
            double step = clampedMs / ConfirmPopoverTokens.BusyFadeDurationMs;
            _busyFade = _busy
                ? Math.Min(1.0, _busyFade + step)
                : Math.Max(0.0, _busyFade - step);
        }

        if (_busy || _busyFade > 0.002)
        {
            double angularSpeed = level == ArcMotionLevel.Off
                ? 0.0
                : (Math.PI * 2.0) / ConfirmPopoverTokens.SpinnerPeriodSec;
            _spinnerAngleRad = (_spinnerAngleRad + angularSpeed * dtSec) % (Math.PI * 2.0);
        }

        // Error damped spring shake & pulse decay
        if (Math.Abs(_shakeX) > 0.02 || Math.Abs(_shakeV) > 0.1)
        {
            var (nextX, nextV) = SpringSolver.Evaluate(s_shakeSpring, _shakeX, _shakeV, dtSec);
            _shakeX = nextX;
            _shakeV = nextV;
            if (Math.Abs(_shakeX) <= 0.02 && Math.Abs(_shakeV) <= 0.1)
            {
                _shakeX = 0.0;
                _shakeV = 0.0;
            }
        }

        if (_errorPulse > 0.002)
        {
            _errorPulse = Math.Max(0.0, _errorPulse - dtSec * 2.2);
        }

        return exitCompleted;
    }

    /// <summary>Evaluates Arc's official 37-stop <c>CssSpring</c> easing curve.</summary>
    public static double EaseCssSpring(double progress)
    {
        if (progress <= 0.0) return s_cssSpringPoints[0];
        if (progress >= 1.0) return s_cssSpringPoints[^1];
        double scaled = progress * (s_cssSpringPoints.Length - 1);
        int idx = (int)scaled;
        double frac = scaled - idx;
        return s_cssSpringPoints[idx] + (s_cssSpringPoints[idx + 1] - s_cssSpringPoints[idx]) * frac;
    }

    /// <summary>Evaluates Arc's <c>Enter</c> cubic-bezier(0.16, 1, 0.3, 1).</summary>
    public static double EaseEnter(double progress) => EvalCubicBezier(0.16, 1.0, 0.3, 1.0, progress);

    /// <summary>Evaluates Arc's <c>Standard</c> cubic-bezier(0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double progress) => EvalCubicBezier(0.22, 1.0, 0.36, 1.0, progress);

    private static double EvalCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Newton-Raphson solver for t given x(t) = x
        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double cx = SampleBezier(x1, x2, t) - x;
            double dx = SampleBezierDerivative(x1, x2, t);
            if (Math.Abs(cx) < 1e-6 || Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - cx / dx, 0.0, 1.0);
        }

        return SampleBezier(y1, y2, t);
    }

    private static double SampleBezier(double p1, double p2, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * t * p1 + 3.0 * u * t * t * p2 + t * t * t;
    }

    private static double SampleBezierDerivative(double p1, double p2, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * p1 + 6.0 * u * t * (p2 - p1) + 3.0 * t * t * (1.0 - p2);
    }
}
