using System;
using System.Globalization;

namespace AwA.Arc.Blocks;

/// <summary>
/// Pure math, angle formatting, exponential coasting physics (~340 ms), intro spin easing (2.4 s),
/// and fractional 48-frame blending helpers for <see cref="TurntableViewer"/>.
/// </summary>
internal static class TurntableViewerMath
{
    /// <summary>Characteristic exponential coasting time constant (~340 ms total settle).</summary>
    internal const double CoastDurationSeconds = 0.340;
    internal const double CoastTauSeconds = 0.115;

    /// <summary>Calm single-revolution intro spin duration (2.4 s).</summary>
    internal const double IntroDurationSeconds = 2.4;

    /// <summary>Material swap ghost crossfade duration (~220 ms).</summary>
    internal const double CrossfadeDurationSeconds = 0.220;

    /// <summary>Minimum velocity (views/sec) to launch exponential coasting on release.</summary>
    internal const double MinCoastVelocityViewsPerSec = 0.35;

    /// <summary>Maximum clamped release velocity (views/sec) for calm, controllable spin.</summary>
    internal const double MaxCoastVelocityViewsPerSec = 64.0;

    /// <summary>Horizontal touch gesture lock slop in logical pixels.</summary>
    internal const double TouchSlopPx = 6.0;

    /// <summary>Wraps a continuous view value into <c>[0, frameCount)</c>.</summary>
    internal static double WrapView(double view, int frameCount)
    {
        int n = Math.Max(1, frameCount);
        double wrapped = view % n;
        if (wrapped < 0.0) wrapped += n;
        // Guard floating-point -epsilon wrapping to n
        if (wrapped >= n - 1e-9) wrapped = 0.0;
        return wrapped;
    }

    /// <summary>Converts a continuous view index into degrees in <c>[0, 360)</c>.</summary>
    internal static double ViewToDegrees(double view, int frameCount)
    {
        int n = Math.Max(1, frameCount);
        double wrapped = WrapView(view, n);
        double deg = (wrapped / n) * 360.0;
        if (deg >= 360.0 - 1e-6 || deg < 1e-6) return 0.0;
        return deg;
    }

    /// <summary>Returns the nearest discrete integer view in <c>[0, frameCount - 1]</c>.</summary>
    internal static int NearestView(double view, int frameCount)
    {
        int n = Math.Max(1, frameCount);
        int rounded = (int)Math.Round(view, MidpointRounding.AwayFromZero);
        int mod = rounded % n;
        return mod < 0 ? mod + n : mod;
    }

    /// <summary>
    /// Decomposes a continuous view into its surrounding integer frames and fractional blend weight.
    /// At integer rest positions, <c>HighWeight</c> is <c>0</c>.
    /// </summary>
    internal static (int LowIndex, int HighIndex, float HighWeight) DecomposeBlendedView(double view, int frameCount)
    {
        int n = Math.Max(1, frameCount);
        double wrapped = WrapView(view, n);
        int low = (int)Math.Floor(wrapped);
        double frac = wrapped - low;
        if (low >= n) low = 0;

        if (frac < 0.002)
        {
            return (low, low, 0f);
        }
        if (frac > 0.998)
        {
            int next = (low + 1) % n;
            return (next, next, 0f);
        }

        int high = (low + 1) % n;
        return (low, high, (float)frac);
    }

    /// <summary>
    /// Converts a horizontal drag delta (px) into continuous view delta:
    /// dragging across one full stage width rotates half a turn (180° = frameCount / 2).
    /// </summary>
    internal static double DragDeltaToViews(double deltaPx, double stageWidthPx, int frameCount)
    {
        double w = Math.Max(120.0, stageWidthPx);
        double halfTurnViews = Math.Max(1, frameCount) * 0.5;
        return (deltaPx / w) * halfTurnViews;
    }

    /// <summary>
    /// Computes the integer target view after exponential coasting from <paramref name="currentView"/>
    /// with initial angular velocity <paramref name="velocityViewsPerSec"/>.
    /// </summary>
    internal static double ComputeCoastTargetView(double currentView, double velocityViewsPerSec)
    {
        double clampedV = Math.Clamp(velocityViewsPerSec, -MaxCoastVelocityViewsPerSec, MaxCoastVelocityViewsPerSec);
        double projected = currentView + clampedV * CoastTauSeconds;
        return Math.Round(projected, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Evaluates exponential decay progress in <c>[0, 1]</c> over <paramref name="durationSeconds"/>
    /// with time constant <see cref="CoastTauSeconds"/>, normalized to hit 1.0 cleanly at <paramref name="durationSeconds"/>.
    /// </summary>
    internal static double EvaluateExponentialEaseOut(double elapsedSeconds, double durationSeconds)
    {
        if (elapsedSeconds <= 0.0 || durationSeconds <= 0.0) return elapsedSeconds >= durationSeconds ? 1.0 : 0.0;
        if (elapsedSeconds >= durationSeconds) return 1.0;

        double tau = Math.Max(0.02, durationSeconds / 3.0);
        double maxDecay = 1.0 - Math.Exp(-durationSeconds / tau);
        double current = 1.0 - Math.Exp(-elapsedSeconds / tau);
        return Math.Clamp(current / maxDecay, 0.0, 1.0);
    }

    /// <summary>Calm smooth cubic ease-in-out for the 2.4 s intro spin.</summary>
    internal static double EvaluateIntroProgress(double elapsedSeconds)
    {
        double t = Math.Clamp(elapsedSeconds / IntroDurationSeconds, 0.0, 1.0);
        return t < 0.5
            ? 4.0 * t * t * t
            : 1.0 - Math.Pow(-2.0 * t + 2.0, 3.0) * 0.5;
    }

    /// <summary>Standard ease-out curve for the ~220 ms material ghost crossfade.</summary>
    internal static double EvaluateCrossfadeProgress(double elapsedSeconds)
    {
        double t = Math.Clamp(elapsedSeconds / CrossfadeDurationSeconds, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Maps an angle in degrees (<c>0..360</c>) to its human-readable side/quadrant label.</summary>
    internal static string SideLabel(double degrees)
    {
        double d = degrees % 360.0;
        if (d < 0.0) d += 360.0;

        if (d < 22.5 || d >= 337.5) return "Front";
        if (d < 67.5) return "Front right";
        if (d < 112.5) return "Right side";
        if (d < 157.5) return "Back right";
        if (d < 202.5) return "Back";
        if (d < 247.5) return "Back left";
        if (d < 292.5) return "Left side";
        return "Front left";
    }

    /// <summary>Formats a degree value cleanly (<c>0</c>, <c>7.5</c>, <c>90</c>, <c>352.5</c>).</summary>
    internal static string FormatDegrees(double degrees)
    {
        double roundedHalf = Math.Round(degrees * 2.0, MidpointRounding.AwayFromZero) * 0.5;
        if (roundedHalf >= 360.0 || roundedHalf < 0.01) roundedHalf = 0.0;
        if (Math.Abs(roundedHalf - Math.Round(roundedHalf)) < 0.05)
        {
            return ((int)Math.Round(roundedHalf)).ToString(CultureInfo.InvariantCulture);
        }
        return roundedHalf.ToString("0.0", CultureInfo.InvariantCulture);
    }

    /// <summary>Formats the on-screen live readout, e.g. <c>"90° · Right side"</c>.</summary>
    internal static string FormatReadout(double view, int frameCount)
    {
        double deg = ViewToDegrees(view, frameCount);
        return FormatDegrees(deg) + "° · " + SideLabel(deg);
    }

    /// <summary>Formats the accessible slider <c>aria-valuetext</c>, e.g. <c>"90 degrees, right side"</c>.</summary>
    internal static string FormatAriaValueText(double view, int frameCount)
    {
        double deg = ViewToDegrees(view, frameCount);
        return FormatDegrees(deg) + " degrees, " + SideLabel(deg).ToLowerInvariant();
    }

    /// <summary>Computes the maximum discrete angle for <c>aria-valuemax</c> (352.5 for 48 frames).</summary>
    internal static string FormatAriaValueMax(int frameCount)
    {
        int n = Math.Max(1, frameCount);
        double maxDeg = ((n - 1.0) / n) * 360.0;
        return FormatDegrees(maxDeg);
    }
}
