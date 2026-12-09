using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>What kind of value a <see cref="TimeDial"/> picks.</summary>
public enum TimeDialMode
{
    /// <summary>A time of day. One turn is twelve hours; going past 12 o'clock switches between AM and PM.</summary>
    Time,

    /// <summary>A length of time from <see cref="TimeDial.Minimum"/> to <see cref="TimeDial.Maximum"/>; one turn is <see cref="TimeDial.TurnLength"/>.</summary>
    Duration,
}

/// <summary>
/// Geometry tokens of <see cref="TimeDial"/> matching official <c>TKCode.Arc</c>'s <c>TimeDialToken</c> 1:1.
/// At the default 240 px diameter every value is exact; for compact custom diameters (such as 160 px or 200 px)
/// tick inset and readout sizing scale smoothly so the center numerals never collide with the quarter labels.
/// </summary>
internal readonly struct TimeDialMetrics
{
    public const double DefaultDialSize = 240.0;
    public const double DefaultTrackThickness = 10.0;
    public const double DefaultTrackInset = 16.0;
    public const double DefaultHandleRadius = 13.0;
    public const double DefaultHandlePressScale = 1.12;
    public const double DefaultMinorTickLength = 4.0;
    public const double DefaultMajorTickLength = 9.0;
    public const double DefaultTickGap = 12.0;
    public const double DefaultFocusRingGap = 3.0;
    public const double DefaultGrabSlack = 18.0;
    public const double DefaultNumeralGap = 10.0;

    public double DialSize { get; init; }
    public double TrackThickness { get; init; }
    public double TrackInset { get; init; }
    public double HandleRadius { get; init; }
    public double HandlePressScale { get; init; }
    public double MinorTickLength { get; init; }
    public double MajorTickLength { get; init; }
    public double TickGap { get; init; }
    public double FocusRingGap { get; init; }
    public double GrabSlack { get; init; }
    public double NumeralGap { get; init; }
    public double MainFontSize { get; init; }
    public double UnitFontSize { get; init; }
    public double NumeralFontSize { get; init; }

    /// <summary>Resolves exact <c>TimeDialToken</c> metrics for a given rendered diameter and active density.</summary>
    public static TimeDialMetrics Resolve(double side, ArcDensity density)
    {
        bool compact = density == ArcDensity.Compact;
        double baseMainFont = compact ? 30.0 : 36.0; // Arc Type3XL
        double baseUnitFont = compact ? 13.0 : 14.0; // Arc TypeSM
        const double baseNumeralFont = 12.0;         // Arc TypeXS

        if (side >= DefaultDialSize - 0.5)
        {
            return new TimeDialMetrics
            {
                DialSize = side,
                TrackThickness = DefaultTrackThickness,
                TrackInset = DefaultTrackInset,
                HandleRadius = DefaultHandleRadius,
                HandlePressScale = DefaultHandlePressScale,
                MinorTickLength = DefaultMinorTickLength,
                MajorTickLength = DefaultMajorTickLength,
                TickGap = DefaultTickGap,
                FocusRingGap = DefaultFocusRingGap,
                GrabSlack = DefaultGrabSlack,
                NumeralGap = DefaultNumeralGap,
                MainFontSize = baseMainFont,
                UnitFontSize = baseUnitFont,
                NumeralFontSize = baseNumeralFont,
            };
        }

        // Smooth proportional scaling for smaller dials (e.g. 200 px and 160 px in Clock24 demo)
        // so track, handle, ticks, quarter numerals, and central readout retain balanced breathing room.
        double s = Math.Clamp(side / DefaultDialSize, 0.5, 1.0);
        double trackInset = Math.Round(DefaultTrackInset * (0.72 + 0.28 * s), 2);
        double trackThickness = Math.Round(DefaultTrackThickness * (0.76 + 0.24 * s), 2);
        double handleRadius = Math.Round(DefaultHandleRadius * (0.75 + 0.25 * s), 2);
        double tickGap = Math.Round(DefaultTickGap * (0.55 + 0.45 * s), 2);
        double majorTick = Math.Round(DefaultMajorTickLength * (0.68 + 0.32 * s), 2);
        double minorTick = Math.Round(DefaultMinorTickLength * (0.72 + 0.28 * s), 2);
        double numeralGap = Math.Round(DefaultNumeralGap * (0.68 + 0.32 * s), 2);
        double mainFont = Math.Round(baseMainFont * s, 1);
        double unitFont = Math.Max(10.0, Math.Round(baseUnitFont * (0.75 + 0.25 * s), 1));
        double numeralFont = Math.Max(10.0, Math.Round(baseNumeralFont * (0.80 + 0.20 * s), 1));

        return new TimeDialMetrics
        {
            DialSize = side,
            TrackThickness = trackThickness,
            TrackInset = trackInset,
            HandleRadius = handleRadius,
            HandlePressScale = DefaultHandlePressScale,
            MinorTickLength = minorTick,
            MajorTickLength = majorTick,
            TickGap = tickGap,
            FocusRingGap = DefaultFocusRingGap,
            GrabSlack = Math.Round(DefaultGrabSlack * (0.75 + 0.25 * s), 2),
            NumeralGap = numeralGap,
            MainFontSize = mainFont,
            UnitFontSize = unitFont,
            NumeralFontSize = numeralFont,
        };
    }
}

/// <summary>
/// Pure polar angle, snapping, multi-lap nearest resolution, readout formatting, and spring math for
/// <see cref="TimeDial"/>, ported 1:1 from official <c>TKCode.Arc</c>'s <c>TimeDialMath.cs</c>.
/// </summary>
internal static class TimeDialMath
{
    public const double MinutesPerDay = 24.0 * 60.0;

    public const double MinutesPerHalfDay = 12.0 * 60.0;

    /// <summary>Degrees clockwise from 12 o'clock of <paramref name="point"/> around <paramref name="center"/>, in [0, 360).</summary>
    public static double AngleOf(Point point, Point center)
    {
        double degrees = Math.Atan2(point.X - center.X, center.Y - point.Y) * 180.0 / Math.PI;
        return degrees < 0.0 ? degrees + 360.0 : degrees;
    }

    /// <summary>The signed shortest turn from <paramref name="from"/> to <paramref name="to"/> degrees, in (-180, 180].</summary>
    public static double Turn(double from, double to)
    {
        double delta = (to - from) % 360.0;
        if (delta > 180.0)
        {
            delta -= 360.0;
        }
        else if (delta <= -180.0)
        {
            delta += 360.0;
        }
        return delta;
    }

    /// <summary>Rounds <paramref name="minutes"/> to the nearest multiple of <paramref name="step"/> (no rounding for a step of zero).</summary>
    public static double Snap(double minutes, double step)
        => step > 0.0 ? Math.Round(minutes / step) * step : minutes;

    /// <summary>Wraps a time of day into [0, 24 h).</summary>
    public static double WrapDay(double minutes)
    {
        double wrapped = minutes % MinutesPerDay;
        return wrapped < 0.0 ? wrapped + MinutesPerDay : wrapped;
    }

    /// <summary>
    /// The value an angle stands for that is closest to <paramref name="current"/>: an angle names a place within one turn,
    /// and the turn it is on is the one nearest the current value. A time of day wraps over midnight; a duration stays
    /// within <paramref name="min"/> and <paramref name="max"/>.
    /// </summary>
    public static double Nearest(double angle, double current, double turn, double min, double max, bool wrapsDay)
    {
        double within = angle / 360.0 * turn;
        double laps = Math.Round((current - within) / turn);
        double candidate = within + laps * turn;
        if (wrapsDay)
        {
            return WrapDay(candidate);
        }

        // Take the closest place on the turns that lie inside the range.
        double best = double.NaN;
        for (double k = laps - 1.0; k <= laps + 1.0; k += 1.0)
        {
            double value = within + k * turn;
            if (value < min - 1e-9 || value > max + 1e-9)
            {
                continue;
            }
            if (double.IsNaN(best) || Math.Abs(value - current) < Math.Abs(best - current))
            {
                best = value;
            }
        }
        return double.IsNaN(best) ? Math.Clamp(candidate, min, max) : best;
    }

    /// <summary>Degrees clockwise from 12 o'clock at which a value is drawn.</summary>
    public static double AngleFor(double minutes, double turn)
        => turn > 0.0 ? minutes / turn * 360.0 : 0.0;

    /// <summary>
    /// Computes the spring target for the handle from <paramref name="shownMinutes"/> toward <paramref name="targetMinutes"/>:
    /// in <see cref="TimeDialMode.Time"/> it takes the short way round the 12-hour face so crossing midnight never spins
    /// a whole turn back and switching AM/PM leaves the handle stationary.
    /// </summary>
    public static double FollowTarget(double shownMinutes, double targetMinutes, TimeDialMode mode)
    {
        if (mode != TimeDialMode.Time)
        {
            return targetMinutes;
        }
        const double turn = MinutesPerHalfDay;
        double delta = (targetMinutes - shownMinutes) % turn;
        if (delta > turn * 0.5)
        {
            delta -= turn;
        }
        else if (delta < -turn * 0.5)
        {
            delta += turn;
        }
        return shownMinutes + delta;
    }

    /// <summary>The number of radial ticks drawn around the face (60 for a clock; step-aligned multiple of 12 in [12, 120] for duration).</summary>
    public static int TickCount(TimeDialMode mode, double turnMinutes, double stepMinutes)
    {
        if (mode == TimeDialMode.Time)
        {
            return 60;
        }
        double steps = stepMinutes > 0.0 ? turnMinutes / stepMinutes : 60.0;
        return (int)Math.Clamp(Math.Round(steps / 12.0) * 12.0, 12.0, 120.0);
    }

    /// <summary>The large readout and the small one after it: "7:05" and "PM", "1:25" and "hr", or "25" and "min".</summary>
    public static (string Main, string Unit) Readout(
        double minutes,
        TimeDialMode mode,
        bool is24Hour,
        string am,
        string pm,
        string hours,
        string mins)
    {
        long total = (long)Math.Round(minutes);
        if (mode == TimeDialMode.Time)
        {
            total = (long)WrapDay(total);
            long hour = total / 60;
            long minute = total % 60;
            if (is24Hour)
            {
                return (string.Create(CultureInfo.InvariantCulture, $"{hour:00}:{minute:00}"), string.Empty);
            }
            long shown = hour % 12 == 0 ? 12 : hour % 12;
            return (string.Create(CultureInfo.InvariantCulture, $"{shown}:{minute:00}"), hour < 12 ? am : pm);
        }
        if (total < 60)
        {
            return (total.ToString(CultureInfo.InvariantCulture), mins);
        }
        return (string.Create(CultureInfo.InvariantCulture, $"{total / 60}:{total % 60:00}"), hours);
    }

    /// <summary>The value as words for assistive technology: "7:05 PM", "19:05", "1 hr 25 min" or "25 min".</summary>
    public static string Spoken(
        double minutes,
        TimeDialMode mode,
        bool is24Hour,
        string am,
        string pm,
        string hours,
        string mins)
    {
        long total = (long)Math.Round(minutes);
        if (mode == TimeDialMode.Time)
        {
            var (main, unit) = Readout(minutes, mode, is24Hour, am, pm, hours, mins);
            return unit.Length > 0 ? main + " " + unit : main;
        }
        if (total < 60)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{total} {mins}");
        }
        return total % 60 == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{total / 60} {hours}")
            : string.Create(CultureInfo.InvariantCulture, $"{total / 60} {hours} {total % 60} {mins}");
    }

    /// <summary>The numeral at a quarter turn: 12, 3, 6, 9 for a clock, the minutes or hours of the turn for a duration.</summary>
    public static string QuarterLabel(int quarter, TimeDialMode mode, double turn)
    {
        if (mode == TimeDialMode.Time)
        {
            return quarter switch { 0 => "12", 1 => "3", 2 => "6", _ => "9" };
        }
        double minutes = turn / 4.0 * quarter;
        if (turn >= 240.0)
        {
            double h = minutes / 60.0;
            return h.ToString("0.#", CultureInfo.InvariantCulture) + "h";
        }
        return minutes.ToString("0.#", CultureInfo.InvariantCulture);
    }

    /// <summary>Zero-allocation closed-form damped harmonic spring channel preserving velocity across interrupts.</summary>
    internal struct SpringChannel
    {
        private readonly double _restDelta;
        private readonly double _restSpeed;
        private SpringSpec _spec;

        public double Value;
        public double Velocity;
        public double Target;
        public bool Active;

        public SpringChannel(double initial, double restDelta = 0.002, double restSpeed = 0.01)
        {
            Value = initial;
            Target = initial;
            Velocity = 0.0;
            Active = false;
            _restDelta = restDelta;
            _restSpeed = restSpeed;
            _spec = ArcMotionPresets.Smooth;
        }

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            Velocity = 0.0;
            Active = false;
        }

        public void AnimateTo(double target, in SpringSpec spec)
        {
            Target = target;
            _spec = spec;
            if (Math.Abs(Value - target) <= _restDelta && Math.Abs(Velocity) <= _restSpeed)
            {
                Value = target;
                Velocity = 0.0;
                Active = false;
                return;
            }
            Active = true;
        }

        public bool Step(double dt)
        {
            if (!Active)
            {
                return false;
            }
            double clampedDt = Math.Clamp(dt, 1.0 / 240.0, 0.05);
            double dx = Value - Target;
            var (nextDx, nextV) = SpringSolver.Evaluate(_spec, dx, Velocity, clampedDt);
            Value = Target + nextDx;
            Velocity = nextV;
            if (Math.Abs(nextDx) <= _restDelta && Math.Abs(nextV) <= _restSpeed)
            {
                Value = Target;
                Velocity = 0.0;
                Active = false;
                return false;
            }
            return true;
        }
    }
}
