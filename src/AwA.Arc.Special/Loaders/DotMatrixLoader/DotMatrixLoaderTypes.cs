using System;

namespace AwA.Arc.Special;

/// <summary>
/// The animated pattern a <see cref="DotMatrixLoader"/> plays while indeterminate, and the order its dots fill in once
/// determinate <see cref="DotMatrixLoader.Progress"/> arrives.
/// </summary>
public enum DotMatrixLoaderVariant
{
    /// <summary>Sends a diagonal swell across the grid and fills left to right.</summary>
    Wave,

    /// <summary>Turns two arms around the center and fills like a clock hand sweeping from twelve.</summary>
    Spiral,

    /// <summary>Drops a column of light down each column at its own pace and fills from the bottom like a tank.</summary>
    Rain,

    /// <summary>Sends concentric rings out from the center and fills as a growing disc.</summary>
    Ripple,

    /// <summary>Runs nested snakes around the concentric rings in alternating directions and fills ring by ring from the outside in.</summary>
    Snake,

    /// <summary>Sweeps a horizontal line up and down with a phosphor afterglow and fills like a printer, row by row.</summary>
    Scan,
}

/// <summary>What a <see cref="DotMatrixLoader"/> currently displays: loading, resolved check, resolved cross or idle.</summary>
public enum DotMatrixLoaderStatus
{
    /// <summary>Work is running: plays the <see cref="DotMatrixLoader.Variant"/> pattern or fills along its order as progress arrives.</summary>
    Loading,

    /// <summary>Work succeeded: fades non-glyph dots out from the center and draws a check in dots along its stroke.</summary>
    Success,

    /// <summary>Work failed: draws a cross in dots and gives the grid a short damped horizontal shake.</summary>
    Error,

    /// <summary>Resting idle state: shows a calm, uniform dot matrix without running the animation loop.</summary>
    Idle,
}

/// <summary>Named pixel size presets for a <see cref="DotMatrixLoader"/> (32 to 96 px read best for a 7 by 7 grid).</summary>
public enum DotMatrixLoaderSize
{
    /// <summary>Compact 32 px square dot grid.</summary>
    Small,

    /// <summary>Default 48 px square dot grid.</summary>
    Medium,

    /// <summary>Large 64 px square dot grid.</summary>
    Large,

    /// <summary>Extra-large 96 px square dot grid.</summary>
    ExtraLarge,
}

/// <summary>Where the optional visible status label is placed relative to the dot grid when <see cref="DotMatrixLoader.ShowLabel"/> is true.</summary>
public enum DotMatrixLabelPlacement
{
    /// <summary>Centers the label below the dot grid.</summary>
    Bottom,

    /// <summary>Places the label vertically centered to the right of the dot grid.</summary>
    Right,
}

/// <summary>Dot geometry rendered in each cell of <see cref="DotMatrixLoader"/>.</summary>
public enum DotMatrixDotShape
{
    /// <summary>Crisp circular LED dots (official Arc default).</summary>
    Circle,

    /// <summary>Subtly rounded square LED pixels.</summary>
    RoundedSquare,

    /// <summary>Sharp square LED pixels.</summary>
    Square,
}

/// <summary>
/// Custom per-dot intensity evaluator for <see cref="DotMatrixLoader.CustomPattern"/>.
/// Returns a normalized intensity in [0, 1] for (<paramref name="row"/>, <paramref name="col"/>) at loop <paramref name="time"/> (seconds).
/// </summary>
public delegate double DotMatrixPatternEvaluator(int row, int col, int gridSize, double time);

/// <summary>Event data for <see cref="DotMatrixLoader.Settled"/>.</summary>
public sealed class DotMatrixLoaderSettledEventArgs : EventArgs
{
    /// <summary>Creates event data for a loader that came to rest in <paramref name="status"/>.</summary>
    /// <param name="status">The resolved status now at rest (<see cref="DotMatrixLoaderStatus.Success"/> or <see cref="DotMatrixLoaderStatus.Error"/>).</param>
    public DotMatrixLoaderSettledEventArgs(DotMatrixLoaderStatus status)
    {
        Status = status;
    }

    /// <summary>The resolved status the loader now shows at rest.</summary>
    public DotMatrixLoaderStatus Status { get; }
}

/// <summary>Event data for <see cref="DotMatrixLoader.StatusChanged"/>.</summary>
public sealed class DotMatrixLoaderStatusChangedEventArgs : EventArgs
{
    /// <summary>Creates event data describing a status transition.</summary>
    /// <param name="oldStatus">The status before the change.</param>
    /// <param name="newStatus">The status after the change.</param>
    public DotMatrixLoaderStatusChangedEventArgs(DotMatrixLoaderStatus oldStatus, DotMatrixLoaderStatus newStatus)
    {
        OldStatus = oldStatus;
        NewStatus = newStatus;
    }

    /// <summary>The status before the change.</summary>
    public DotMatrixLoaderStatus OldStatus { get; }

    /// <summary>The status after the change.</summary>
    public DotMatrixLoaderStatus NewStatus { get; }
}

/// <summary>
/// Geometry and track-opacity tokens of <see cref="DotMatrixLoader"/> (official Arc design reference):
/// a 48 px square by default (with 32 / 64 / 96 px presets), drawn on a 70 unit viewBox whose dots scale proportionally
/// to the cell pitch.
/// </summary>
internal static class DotMatrixLoaderTokens
{
    public const float SmallSize = 32f;
    public const float DefaultSize = 48f;
    public const float LargeSize = 64f;
    public const float ExtraLargeSize = 96f;

    public const double MinDotRadiusRatio = 0.15;
    public const double MaxDotRadiusRatio = 0.34;
    public const double GlyphDotRadiusRatio = 0.36;

    public const double LightTrackOpacity = 0.13;
    public const double DarkTrackOpacity = 0.16;

    public const float LabelGap = 8f;
    public const float LabelFontSize = 13f;

    public static float SizeForPreset(DotMatrixLoaderSize preset) => preset switch
    {
        DotMatrixLoaderSize.Small => SmallSize,
        DotMatrixLoaderSize.Large => LargeSize,
        DotMatrixLoaderSize.ExtraLarge => ExtraLargeSize,
        _ => DefaultSize,
    };

    public static double TrackOpacityFor(bool isDarkMode) => isDarkMode ? DarkTrackOpacity : LightTrackOpacity;
}

/// <summary>
/// Reduced-motion busy pulse ported 1:1 from <c>TKCode.Arc.Motion.ArcBusyPulse</c>:
/// breathes opacity 1 → <see cref="MinOpacity"/> → 1 every <see cref="Period"/> seconds on a sine ease in/out.
/// </summary>
internal static class DotMatrixBusyPulse
{
    /// <summary>One breath in seconds.</summary>
    public const double Period = 1.8;

    /// <summary>The opacity at the bottom of a breath.</summary>
    public const double MinOpacity = 0.45;

    /// <summary>The phase <paramref name="seconds"/> after <paramref name="phase"/>, kept within one period.</summary>
    public static double Advance(double phase, double seconds)
    {
        double next = (phase + Math.Max(0.0, seconds)) % Period;
        return double.IsFinite(next) ? next : 0.0;
    }

    /// <summary>The opacity <paramref name="seconds"/> into the pulse: 1 at 0, <see cref="MinOpacity"/> half a period in.</summary>
    public static double Opacity(double seconds)
    {
        if (!(seconds > 0.0) || !double.IsFinite(seconds))
        {
            return 1.0;
        }
        double phase = (seconds % Period) / Period;
        double half = phase < 0.5 ? phase * 2.0 : (1.0 - phase) * 2.0;
        return 1.0 - (1.0 - MinOpacity) * (1.0 - Math.Cos(Math.PI * half)) * 0.5;
    }
}

/// <summary>
/// Exact cubic-bezier solver for Arc's Standard easing <c>cubic-bezier(0.22, 1, 0.36, 1)</c>
/// used for the 240 ms OKLab tone crossfade between loading, success and error inks.
/// </summary>
internal static class DotMatrixStandardEasing
{
    private const double X1 = 0.22;
    private const double Y1 = 1.0;
    private const double X2 = 0.36;
    private const double Y2 = 1.0;

    public static double Ease(double progress)
    {
        if (progress <= 0.0) return 0.0;
        if (progress >= 1.0) return 1.0;

        double t = progress;
        for (int i = 0; i < 6; i++)
        {
            double x = SampleX(t) - progress;
            if (Math.Abs(x) < 1e-6)
            {
                return SampleY(t);
            }
            double dx = SampleDerivativeX(t);
            if (Math.Abs(dx) < 1e-6)
            {
                break;
            }
            t = Math.Clamp(t - x / dx, 0.0, 1.0);
        }

        double lo = 0.0;
        double hi = 1.0;
        t = progress;
        for (int i = 0; i < 16; i++)
        {
            double x = SampleX(t);
            if (Math.Abs(x - progress) < 1e-6)
            {
                break;
            }
            if (progress > x) lo = t;
            else hi = t;
            t = 0.5 * (lo + hi);
        }
        return SampleY(t);
    }

    private static double SampleX(double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * t * X1 + 3.0 * u * t * t * X2 + t * t * t;
    }

    private static double SampleDerivativeX(double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * X1 + 6.0 * u * t * (X2 - X1) + 3.0 * t * t * (1.0 - X2);
    }

    private static double SampleY(double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * t * Y1 + 3.0 * u * t * t * Y2 + t * t * t;
    }
}
