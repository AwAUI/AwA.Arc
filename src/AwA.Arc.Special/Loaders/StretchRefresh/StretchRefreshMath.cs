using System;
using AwA.Arc;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// The measured geometry and motion curves of <see cref="StretchRefresh"/> (1:1 port of official TKCode.Arc StretchRefreshMath):
/// resistance curve, sheet peel, indicator fade and centring, fill, row spread, running segment, springs, and OKLCH tones.
/// </summary>
public static class StretchRefreshMath
{
    /// <summary>The stretch the sheet approaches however far the pointer goes (280).</summary>
    public const double ResistanceLimit = 280;

    /// <summary>The resistance factor (0.7): with <see cref="ResistanceLimit"/> this is y = 280·d / (d + 400).</summary>
    public const double ResistanceFactor = 0.7;

    /// <summary>A pointer pull starts once the pointer has gone more than 4 px down (5 starts, 4 does not).</summary>
    public const double StartSlop = 4;

    /// <summary>Default pull threshold that arms a refresh (72).</summary>
    public const double DefaultThreshold = 72;

    /// <summary>Where the sheet rests while refreshing (60).</summary>
    public const double RestOffset = 60;

    /// <summary>The pull at which the sheet's top corners reach their full radius (40).</summary>
    public const double PeelDistance = 40;

    /// <summary>The sheet's top corner radius at full peel (26).</summary>
    public const double PeelRadius = 26;

    /// <summary>Each row moves this fraction of the tension per index (0.05).</summary>
    public const double SpreadPerRow = 0.05;

    /// <summary>The height of the indicator's slot (34): it is centred in the gap above the sheet.</summary>
    public const double AnchorHeight = 34;

    /// <summary>The meter's pill length (72) and thickness (3).</summary>
    public const double MeterWidth = 72;

    public const double MeterThickness = 3;

    /// <summary>The track over-stretch once armed (1.12) and its size when it gives way to the result (0.4).</summary>
    public const double ArmedStretch = 1.12;

    public const double ShrunkStretch = 0.4;

    /// <summary>The running segment: 40% of the track, travelling 0 → 150% of its own width, 700 ms each way.</summary>
    public const double RunWidth = 0.4;

    public const double RunTravel = 1.5;

    public const double RunLegSeconds = 0.7;

    /// <summary>The header glyph rotation speed: one full turn every 0.85 s while refreshing.</summary>
    public const double SpinPeriodSeconds = 0.85;

    /// <summary>Reduced-motion busy pulse: 1 → 0.45 → 1 every 1.8 s on a sine ease in and out.</summary>
    public const double BusyPulsePeriod = 1.8;

    public const double BusyPulseMinOpacity = 0.45;

    /// <summary>The viewport width at or under which the card drops its frame (475).</summary>
    public const double NarrowWidth = 475;

    /// <summary>New rows drop 16 px and grow from 0.97 on staggered springs (100 + 60·i ms).</summary>
    public const double RowEnterDrop = 16;

    public const double RowEnterScale = 0.97;

    public static readonly TimeSpan RowEnterDelay = TimeSpan.FromMilliseconds(100);

    public static readonly TimeSpan RowEnterStagger = TimeSpan.FromMilliseconds(60);

    /// <summary>The wheel pull ends this long after the last wheel event (150 ms).</summary>
    public static readonly TimeSpan WheelIdle = TimeSpan.FromMilliseconds(150);

    /// <summary>Pixels of pull per wheel unit (50 px per notch).</summary>
    public const double WheelPixelsPerUnit = 50;

    /// <summary>After the result shows, the sheet springs back at 1210 ms and the cycle ends at 1860 ms (reduced: both at 1200 ms).</summary>
    public static readonly TimeSpan SheetReturnDelay = TimeSpan.FromMilliseconds(1210);

    public static readonly TimeSpan SettleDelay = TimeSpan.FromMilliseconds(1860);

    public static readonly TimeSpan ReducedSettleDelay = TimeSpan.FromMilliseconds(1200);

    /// <summary>Sheet to 60 and tension to 0 when a refresh starts (ω ≈ 12.4, critically damped).</summary>
    public static readonly SpringSpec RestSpring = SpringSpec.FromVisual(0.42, 0);

    /// <summary>Sheet back to 0 (ω ≈ 13.0, Arc's smooth).</summary>
    public static readonly SpringSpec ReturnSpring = SpringSpec.FromVisual(0.4, 0);

    /// <summary>Track over-stretch, mark and glyph growth (ω ≈ 20, critically damped).</summary>
    public static readonly SpringSpec QuickSpring = SpringSpec.FromVisual(0.26, 0);

    /// <summary>Row FLIP slide spring (visual duration 0.4, bounce 0).</summary>
    public static readonly SpringSpec SlideSpring = SpringSpec.FromVisual(0.4, 0);

    /// <summary>New row drop-in Y spring (visual duration 0.43, bounce 0.02).</summary>
    public static readonly SpringSpec EnterYSpring = SpringSpec.FromVisual(0.43, 0.02);

    /// <summary>New row scale-in spring (visual duration 0.45, bounce 0.05).</summary>
    public static readonly SpringSpec EnterScaleSpring = SpringSpec.FromVisual(0.45, 0.05);

    /// <summary>The sheet's displayed pull for a raw pointer distance: 280·d/(d+400), 0 for d ≤ 0.</summary>
    public static double Resist(double distance)
        => distance <= 0 || double.IsNaN(distance) ? 0 : RubberBand.Apply(distance, ResistanceLimit, ResistanceFactor);

    /// <summary>The raw distance that gives a displayed pull (to catch a sheet mid-flight without a jump).</summary>
    public static double Unresist(double pull)
        => pull <= 0 || double.IsNaN(pull) ? 0 : RubberBand.Invert(pull, ResistanceLimit, ResistanceFactor);

    /// <summary>How far the sheet's top corners have peeled: min(1, y / 40).</summary>
    public static double Peel(double pull) => Math.Clamp(pull / PeelDistance, 0, 1);

    /// <summary>Quantized top corner radius of the sheet (0.5 px steps, reaching 26 px at pull ≥ 40).</summary>
    public static double PeelCornerRadius(double pull) => Math.Round(PeelRadius * Peel(pull) * 2.0) / 2.0;

    /// <summary>The indicator's opacity: clamp((y − 4) / 24, 0, 1).</summary>
    public static double AnchorOpacity(double pull) => Math.Clamp((pull - 4.0) / 24.0, 0, 1);

    /// <summary>The indicator's vertical shift: −17 + y / 2, which centres its 34 px slot in the gap.</summary>
    public static double AnchorOffset(double pull) => -AnchorHeight / 2.0 + pull / 2.0;

    /// <summary>The fill's horizontal scale (from the centre): it reaches the full track exactly at the threshold.</summary>
    public static double FillScale(double pull, double threshold)
        => threshold <= 0 ? 1 : Math.Clamp(pull / threshold, 0, 1);

    /// <summary>The extra shift of row <paramref name="index"/> for a tension: index · tension · 0.05.</summary>
    public static double RowShift(int index, double tension) => index * tension * SpreadPerRow;

    /// <summary>
    /// The running segment's position, in segment widths from the track's left end (0 … 1.5), after
    /// <paramref name="seconds"/> of running: there and back on (.65, 0, .35, 1), 700 ms each way.
    /// </summary>
    public static double RunPosition(double seconds)
    {
        if (seconds <= 0 || double.IsNaN(seconds))
        {
            return 0;
        }
        var cycle = seconds % (2.0 * RunLegSeconds);
        var forward = cycle < RunLegSeconds;
        var p = (forward ? cycle : cycle - RunLegSeconds) / RunLegSeconds;
        var eased = EaseInOut(p);
        return RunTravel * (forward ? eased : 1.0 - eased);
    }

    /// <summary>Advances the reduced-motion busy pulse phase within [0, 1.8).</summary>
    public static double AdvanceBusyPulse(double phase, double seconds)
    {
        var next = (phase + Math.Max(0, seconds)) % BusyPulsePeriod;
        return double.IsFinite(next) ? next : 0;
    }

    /// <summary>Reduced-motion busy pulse opacity at <paramref name="seconds"/>: 1 → 0.45 → 1 on sine ease.</summary>
    public static double BusyPulseOpacity(double seconds)
    {
        if (!(seconds > 0) || !double.IsFinite(seconds))
        {
            return 1;
        }
        var phase = seconds % BusyPulsePeriod / BusyPulsePeriod;
        var half = phase < 0.5 ? phase * 2.0 : (1.0 - phase) * 2.0;
        return 1.0 - (1.0 - BusyPulseMinOpacity) * (1.0 - Math.Cos(Math.PI * half)) / 2.0;
    }

    /// <summary>The result line when a refresh handler returns nothing (or only white space).</summary>
    public static string ResultText(string? result, StretchRefreshLabels labels)
        => string.IsNullOrWhiteSpace(result) ? labels.Done : result!;

    /// <summary>Measured accent-independent OKLCH success glyph color: oklch(0.5 0.12 162) light | oklch(0.79 0.14 162) dark.</summary>
    public static Color SuccessColor(bool isDark)
        => isDark ? Oklch.ToColor(0.79, 0.14, 162) : Oklch.ToColor(0.5, 0.12, 162);

    /// <summary>Measured accent-independent OKLCH danger glyph color: oklch(0.53 0.18 10) light | oklch(0.71 0.155 8) dark.</summary>
    public static Color DangerColor(bool isDark)
        => isDark ? Oklch.ToColor(0.71, 0.155, 8) : Oklch.ToColor(0.53, 0.18, 10);

    /// <summary>Arc InOut easing: cubic-bezier(0.65, 0, 0.35, 1).</summary>
    public static double EaseInOut(double t) => CubicBezier(0.65, 0.0, 0.35, 1.0, t);

    /// <summary>Arc Enter easing: cubic-bezier(0.16, 1, 0.3, 1).</summary>
    public static double EaseEnter(double t) => CubicBezier(0.16, 1.0, 0.3, 1.0, t);

    /// <summary>Arc Standard easing: cubic-bezier(0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double t) => CubicBezier(0.22, 1.0, 0.36, 1.0, t);

    /// <summary>CSS ease-out: cubic-bezier(0, 0, 0.58, 1).</summary>
    public static double EaseOut(double t) => CubicBezier(0.0, 0.0, 0.58, 1.0, t);

    /// <summary>Evaluates a 1D CSS cubic-bezier(x1, y1, x2, y2) easing curve at progress <paramref name="x"/> in [0, 1].</summary>
    public static double CubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0) return 0;
        if (x >= 1) return 1;

        double cx = 3.0 * x1;
        double bx = 3.0 * (x2 - x1) - cx;
        double ax = 1.0 - cx - bx;

        double cy = 3.0 * y1;
        double by = 3.0 * (y2 - y1) - cy;
        double ay = 1.0 - cy - by;

        // Newton-Raphson with bisection fallback
        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double xt = ((ax * t + bx) * t + cx) * t - x;
            if (Math.Abs(xt) < 1e-6) break;
            double dxt = (3.0 * ax * t + 2.0 * bx) * t + cx;
            if (Math.Abs(dxt) < 1e-6) break;
            t -= xt / dxt;
        }

        if (t < 0 || t > 1)
        {
            double lo = 0, hi = 1;
            t = x;
            for (int i = 0; i < 12; i++)
            {
                double xt = ((ax * t + bx) * t + cx) * t;
                if (Math.Abs(xt - x) < 1e-6) break;
                if (xt < x) lo = t; else hi = t;
                t = 0.5 * (lo + hi);
            }
        }

        return ((ay * t + by) * t + cy) * t;
    }
}
