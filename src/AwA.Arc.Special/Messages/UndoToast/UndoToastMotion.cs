using System;
using System.Globalization;
using AwA.Arc.Motion;

namespace AwA.Arc.Special;

/// <summary>
/// Official <c>UndoToast</c> geometry tokens, spring/tween curves, cubic-bezier evaluators, pausable countdown math,
/// and swipe-to-dismiss rubber-band physics. Pure math with zero UI dependency for deterministic testing.
/// </summary>
public static class UndoToastMotion
{
    // Official UndoToastToken geometry constants (TKCode.Arc.UndoToastToken)
    public const double MaxToastWidth = 416.0;
    public const double MinToastWidth = 280.0;
    public const double SurfacePaddingLeft = 10.0;
    public const double SurfacePaddingTop = 8.0;
    public const double SurfacePaddingRight = 8.0;
    public const double SurfacePaddingBottom = 8.0;
    public const double RingSize = 28.0;
    public const double RingThickness = 2.5;
    public const double SecondsFontSize = 11.0;
    public const double MessageMarginHorizontal = 12.0;
    public const double MessageLineHeight = 20.0;
    public const double ActionsSpacing = 4.0;
    public const double UndoGlyphSize = 14.0;
    public const double CloseSize = 28.0;
    public const double CloseGlyphSize = 16.0;

    // Official UndoToast enter/exit motion constants (TKCode.Arc.UndoToast)
    public const double EnterOffset = 16.0;
    public const double EnterScale = 0.96;
    public const double EnterBlur = 4.0;
    public const double ExitOffset = 8.0;
    public const double ExitScale = 0.97;
    public const double ExitBlur = 3.0;

    // Official Arc ring pause fade (UndoToastTheme.axaml: Opacity 1 -> 0.5, Fast 160ms)
    public const double ActiveRingOpacity = 1.0;
    public const double PausedRingOpacity = 0.5;

    // Confirmation morph hold before sliding out when Undo is triggered
    public const double ConfirmDurationFullSec = 0.38;
    public const double ConfirmDurationReducedSec = 0.22;

    // Swipe-to-dismiss rubber-band thresholds
    public const double DragSlop = 6.0;
    public const double SwipeDismissDistance = 96.0;
    public const double SwipeDismissVelocity = 420.0;
    public const double SwipeVerticalDismissDistance = 52.0;
    public const double SwipeVerticalDismissVelocity = 360.0;
    public const double SwipeExitTravel = 180.0;

    // Precomputed seconds strings "0".."99" matching official TKCode.Arc.UndoToast.s_seconds
    private static readonly string[] s_seconds = CreateSecondsTable();

    private static string[] CreateSecondsTable()
    {
        var table = new string[100];
        for (int i = 0; i < table.Length; i++)
        {
            table[i] = i.ToString(CultureInfo.InvariantCulture);
        }
        return table;
    }

    /// <summary>Computes the displayed countdown seconds (0..99), matching official <c>UndoToast.UpdateCountdown</c>.</summary>
    public static int DisplaySeconds(TimeSpan remaining)
    {
        if (remaining <= TimeSpan.Zero) return 0;
        return Math.Clamp((int)Math.Ceiling(remaining.TotalSeconds - 1e-6), 0, s_seconds.Length - 1);
    }

    /// <summary>Returns cached numeric string for seconds 0..99 with zero allocation.</summary>
    public static string FormatSeconds(int seconds)
        => s_seconds[Math.Clamp(seconds, 0, s_seconds.Length - 1)];

    /// <summary>Computes countdown ring value (1 full at start -> 0 empty at timeout) from linear progress (0..1).</summary>
    public static double RingValueFromProgress(double progress)
        => Math.Clamp(1.0 - progress, 0.0, 1.0);

    /// <summary>
    /// iOS-style rubber-band resistance curve: <c>d * c / (d + c)</c>, linear near 0 and asymptotically approaching <paramref name="limit"/>.
    /// </summary>
    public static double RubberBand(double distance, double limit)
    {
        if (distance <= 0.0 || limit <= 0.0) return 0.0;
        return (distance * limit) / (distance + limit);
    }

    /// <summary>
    /// Computes visual horizontal swipe displacement with 1:1 tracking up to <see cref="SwipeDismissDistance"/>
    /// and tactile rubber-band resistance beyond it.
    /// </summary>
    public static double ComputeSwipeX(double rawDx)
    {
        double abs = Math.Abs(rawDx);
        if (abs <= SwipeDismissDistance) return rawDx;
        double over = abs - SwipeDismissDistance;
        return Math.CopySign(SwipeDismissDistance + RubberBand(over, 120.0), rawDx);
    }

    /// <summary>
    /// Computes visual vertical swipe displacement: strong upward resistance (anchored), softer downward pull.
    /// </summary>
    public static double ComputeSwipeY(double rawDy)
    {
        if (rawDy < 0.0)
        {
            return -RubberBand(-rawDy, 36.0);
        }
        return RubberBand(rawDy, 88.0);
    }

    /// <summary>Computes subtle opacity attenuation during horizontal/downward swipe drag.</summary>
    public static double ComputeSwipeOpacity(double visualDx, double visualDy)
    {
        double horizontalFade = Math.Clamp(Math.Abs(visualDx) / 260.0, 0.0, 0.62);
        double verticalFade = visualDy > 0.0 ? Math.Clamp(visualDy / 140.0, 0.0, 0.45) : 0.0;
        return Math.Clamp(1.0 - Math.Max(horizontalFade, verticalFade), 0.32, 1.0);
    }

    /// <summary>Determines whether releasing a swipe gesture should dismiss the toast.</summary>
    public static bool ShouldSwipeDismiss(double rawDx, double rawDy, double velocityX, double velocityY)
    {
        if (Math.Abs(rawDx) >= SwipeDismissDistance) return true;
        if (Math.Abs(velocityX) >= SwipeDismissVelocity && Math.Sign(velocityX) == Math.Sign(rawDx) && Math.Abs(rawDx) > 20.0)
        {
            return true;
        }
        if (rawDy >= SwipeVerticalDismissDistance) return true;
        if (velocityY >= SwipeVerticalDismissVelocity && rawDy > 14.0) return true;
        return false;
    }

    /// <summary>Evaluates Arc's Enter cubic-bezier easing (0.16, 1, 0.3, 1).</summary>
    public static double EaseEnter(double t) => EvaluateCubicBezier(0.16, 1.0, 0.3, 1.0, t);

    /// <summary>Evaluates Arc's Exit cubic-bezier easing (0.7, 0, 0.84, 0).</summary>
    public static double EaseExit(double t) => EvaluateCubicBezier(0.7, 0.0, 0.84, 0.0, t);

    /// <summary>Evaluates Arc's Standard cubic-bezier easing (0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double t) => EvaluateCubicBezier(0.22, 1.0, 0.36, 1.0, t);

    /// <summary>Solves cubic-bezier(x1, y1, x2, y2) via Newton-Raphson with bisection fallback.</summary>
    public static double EvaluateCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double cx = SampleBezier(x1, x2, u) - x;
            if (Math.Abs(cx) < 1e-6) break;
            double dx = SampleBezierDerivative(x1, x2, u);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - cx / dx, 0.0, 1.0);
        }

        double lo = 0.0;
        double hi = 1.0;
        double err = SampleBezier(x1, x2, u) - x;
        if (Math.Abs(err) > 1e-5)
        {
            u = x;
            for (int i = 0; i < 12; i++)
            {
                double val = SampleBezier(x1, x2, u);
                if (Math.Abs(val - x) < 1e-6) break;
                if (val < x) lo = u;
                else hi = u;
                u = 0.5 * (lo + hi);
            }
        }

        return SampleBezier(y1, y2, u);
    }

    private static double SampleBezier(double p1, double p2, double t)
    {
        double mt = 1.0 - t;
        return 3.0 * mt * mt * t * p1 + 3.0 * mt * t * t * p2 + t * t * t;
    }

    private static double SampleBezierDerivative(double p1, double p2, double t)
    {
        double mt = 1.0 - t;
        return 3.0 * mt * mt * p1 + 6.0 * mt * t * (p2 - p1) + 3.0 * t * t * (1.0 - p2);
    }

    /// <summary>Advances a single closed-form damped harmonic oscillator step preserving velocity.</summary>
    public static bool StepSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec, double restDelta = 0.002, double restSpeed = 0.01)
    {
        double dx = value - target;
        if (Math.Abs(dx) < restDelta && Math.Abs(velocity) < restSpeed)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        if (Math.Abs(nextDx) < restDelta && Math.Abs(nextV) < restSpeed)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }
}

/// <summary>
/// Pausable linear countdown timeline mirroring <c>TKCode.Arc.Motion.MotionTimeline</c> + <c>PausableTimer</c>.
/// Tracks elapsed time accurately across pause/resume boundaries and runs at every motion level.
/// </summary>
public sealed class UndoToastTimeline
{
    private double _durationSec = 5.0;
    private double _elapsedSec;
    private bool _active;
    private bool _paused;

    public bool IsActive => _active;
    public bool IsPaused => _active && _paused;
    public bool IsRunning => _active && !_paused;

    public double DurationSeconds => _durationSec;
    public double Progress => _durationSec <= 0.0 ? 1.0 : Math.Clamp(_elapsedSec / _durationSec, 0.0, 1.0);
    public double RingValue => UndoToastMotion.RingValueFromProgress(Progress);

    public TimeSpan Remaining => !_active
        ? TimeSpan.Zero
        : TimeSpan.FromSeconds(Math.Max(0.0, _durationSec - _elapsedSec));

    public int DisplaySeconds => UndoToastMotion.DisplaySeconds(Remaining);

    public void Start(TimeSpan duration)
    {
        _durationSec = duration > TimeSpan.Zero ? duration.TotalSeconds : 5.0;
        _elapsedSec = 0.0;
        _active = true;
        _paused = false;
    }

    public void Pause()
    {
        if (_active)
        {
            _paused = true;
        }
    }

    public void Resume()
    {
        if (_active)
        {
            _paused = false;
        }
    }

    public void Stop()
    {
        _active = false;
        _paused = false;
    }

    /// <summary>Advances the timeline by <paramref name="dtSeconds"/>. Returns true on the exact step it completes.</summary>
    public bool Advance(double dtSeconds)
    {
        if (!_active || _paused || dtSeconds <= 0.0)
        {
            return false;
        }

        _elapsedSec += dtSeconds;
        if (_elapsedSec >= _durationSec)
        {
            _elapsedSec = _durationSec;
            _active = false;
            _paused = false;
            return true;
        }

        return false;
    }
}
