using System;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;

namespace AwA.Arc.Special;

/// <summary>Column ordering of a <see cref="DateReel"/>.</summary>
public enum DateReelOrder
{
    /// <summary>Month, day, year (March 14 2026).</summary>
    MonthDayYear,

    /// <summary>Day, month, year (14 March 2026).</summary>
    DayMonthYear,

    /// <summary>Year, month, day (2026 March 14).</summary>
    YearMonthDay,
}

/// <summary>Which part of a date a <see cref="DateReel"/> column turns.</summary>
internal enum DateReelPart
{
    Day,
    Month,
    Year,
}

/// <summary>
/// Pure cylindrical drum arithmetic and release physics of <see cref="DateReel"/>, ported 1:1 from
/// official <c>TKCode.Arc</c>'s <c>DateReelMath</c>. Positions are expressed in rows (fractional while
/// turning; unwrapped on looping Day/Month wheels so spins take the shortest arc).
/// </summary>
public static class DateReelMath
{
    /// <summary>Default row height and center selection band height in logical pixels (<c>DateReelToken.ItemHeight</c>).</summary>
    public const double DefaultItemHeight = 36.0;

    /// <summary>Default horizontal padding inside each column (<c>DateReelToken.ColumnPadding</c>).</summary>
    public const double DefaultColumnPadding = 10.0;

    /// <summary>Default horizontal spacing between columns (<c>DateReelToken.ColumnSpacing</c>).</summary>
    public const double DefaultColumnSpacing = 4.0;

    /// <summary>Default edge opacity fade intensity (<c>DateReelToken.EdgeFade</c>, 0 = none, 1 = full).</summary>
    public const double DefaultEdgeFade = 0.85;

    /// <summary>Default per-millisecond exponential flick decay (<c>DateReelToken.FlickDecay</c>).</summary>
    public const double DefaultFlickDecay = 0.995;

    /// <summary>Default rows stepped by PageUp / PageDown (<c>DateReelToken.PageRows</c>).</summary>
    public const int DefaultPageRows = 5;

    /// <summary>Default selection band corner radius (<c>ArcDesignToken.RadiusStep12</c>).</summary>
    public const double DefaultBandCornerRadius = 12.0;

    /// <summary>Wraps a row index into <c>[0, count)</c>.</summary>
    public static int Wrap(long index, int count)
    {
        if (count <= 0)
        {
            return 0;
        }
        long wrapped = index % count;
        return (int)(wrapped < 0 ? wrapped + count : wrapped);
    }

    /// <summary>The row a position rests on: the nearest integer row, wrapped on a looping wheel and clamped on a plain one.</summary>
    public static int IndexAt(double position, int count, bool loops)
    {
        long nearest = (long)Math.Round(position);
        return loops ? Wrap(nearest, count) : (int)Math.Clamp(nearest, 0, Math.Max(0, count - 1));
    }

    /// <summary>
    /// The position that shows <paramref name="index"/> closest to <paramref name="position"/>: on a looping wheel
    /// the short way round (<c>11 → 0</c> turns one row forward), on a plain wheel the index itself.
    /// </summary>
    public static double PositionFor(double position, int index, int count, bool loops)
    {
        if (!loops || count <= 0)
        {
            return index;
        }
        int current = Wrap((long)Math.Round(position), count);
        int delta = index - current;
        if (delta > count / 2.0)
        {
            delta -= count;
        }
        else if (delta < -count / 2.0)
        {
            delta += count;
        }
        return Math.Round(position) + delta;
    }

    /// <summary>
    /// Where a flick released at <paramref name="position"/> with <paramref name="velocity"/> (rows per second)
    /// comes to rest: exponential momentum projection via <see cref="MomentumProjector"/>, rounded to the nearest
    /// row and clamped on non-looping wheels.
    /// </summary>
    public static double Settle(double position, double velocity, int count, bool loops, double decay = DefaultFlickDecay)
    {
        double clampedDecay = Math.Clamp(decay, 0.5, 0.999);
        double projected = MomentumProjector.ProjectedPosition(position, velocity, SnapProjection.Decay(clampedDecay));
        double row = Math.Round(projected);
        return loops ? row : Math.Clamp(row, 0, Math.Max(0, count - 1));
    }

    /// <summary>Angular step (radians) between adjacent rows on a drum showing <paramref name="visibleRows"/> rows.</summary>
    public static double Step(int visibleRows) => 2.0 / Math.Max(1, visibleRows);

    /// <summary>
    /// Projects a row <paramref name="delta"/> rows from center onto a cylinder of <paramref name="radius"/>:
    /// vertical offset (<c>radius * sin(angle)</c>), vertical foreshortening scale (<c>cos(angle)</c>), angle in radians,
    /// and visibility on the front half of the drum (<c>|angle| &lt; π/2</c>).
    /// </summary>
    public static (double Offset, double Scale, double Angle, bool Visible) Project(double delta, double step, double radius)
    {
        double angle = delta * step;
        if (Math.Abs(angle) >= Math.PI / 2.0)
        {
            return (0.0, 0.0, angle, false);
        }
        return (radius * Math.Sin(angle), Math.Cos(angle), angle, true);
    }

    /// <summary>Inverse cylindrical projection: row offset from center corresponding to a vertical pixel offset.</summary>
    public static double DeltaAt(double offset, double step, double radius)
    {
        double ratio = Math.Clamp(offset / Math.Max(1.0, radius), -0.999, 0.999);
        return Math.Asin(ratio) / step;
    }

    /// <summary>
    /// Exact cylindrical edge fade opacity curve: <c>1 − edgeFade · (|angle| / (π/2))^1.5</c>, multiplied by
    /// <c>0.35</c> when the row would lead outside <see cref="DateReel.MinDate"/>..<see cref="DateReel.MaxDate"/>.
    /// </summary>
    public static double OpacityAt(double angle, double edgeFade, bool allowed)
    {
        double opacity = 1.0 - edgeFade * Math.Pow(Math.Abs(angle) / (Math.PI / 2.0), 1.5);
        if (!allowed)
        {
            opacity *= 0.35;
        }
        return Math.Clamp(opacity, 0.0, 1.0);
    }

    /// <summary>Coerces <see cref="DateReel.VisibleItemCount"/> to an odd integer in <c>[3, 9]</c>.</summary>
    public static int CoerceVisibleItemCount(int count)
        => Math.Clamp(count % 2 == 0 ? count + 1 : count, 3, 9);

    /// <summary>
    /// Velocity-preserving closed-form damped spring channel using <see cref="SpringSolver"/>,
    /// matching <c>TKCode.Arc.Core.Motion.MotionValue&lt;double&gt;</c> + <c>MomentumProjector.SettleTo</c>.
    /// </summary>
    internal struct SpringChannel
    {
        private readonly double _restDelta;
        private readonly double _restSpeed;
        private SpringSpec _spec;
        private double _value;
        private double _velocity;
        private double _target;
        private bool _active;

        public SpringChannel(double initial, double restDelta = 0.001, double restSpeed = 0.005)
        {
            _value = initial;
            _target = initial;
            _velocity = 0.0;
            _spec = ArcMotionPresets.Smooth;
            _restDelta = restDelta;
            _restSpeed = restSpeed;
            _active = false;
        }

        public readonly double Value => _value;
        public readonly double Velocity => _velocity;
        public readonly double Target => _target;
        public readonly bool Active => _active;

        public void Jump(double value)
        {
            _value = value;
            _target = value;
            _velocity = 0.0;
            _active = false;
        }

        public void Stop()
        {
            _target = _value;
            _velocity = 0.0;
            _active = false;
        }

        public void AnimateTo(double target, in SpringSpec spec, double? initialVelocity = null)
        {
            _spec = spec;
            _target = target;
            if (initialVelocity.HasValue)
            {
                _velocity = initialVelocity.Value;
            }
            if (Math.Abs(_value - _target) < _restDelta && Math.Abs(_velocity) < _restSpeed)
            {
                _value = _target;
                _velocity = 0.0;
                _active = false;
                return;
            }
            _active = true;
        }

        public bool Step(double dtSeconds)
        {
            if (!_active)
            {
                return false;
            }

            double dt = Math.Clamp(dtSeconds, 0.0005, 0.05);
            double x0 = _value - _target;
            var (x, v) = SpringSolver.Evaluate(_spec, x0, _velocity, dt);
            _value = _target + x;
            _velocity = v;

            if (Math.Abs(x) < _restDelta && Math.Abs(v) < _restSpeed)
            {
                _value = _target;
                _velocity = 0.0;
                _active = false;
            }
            return _active;
        }
    }

    /// <summary>
    /// Allocation-free recency-weighted least-squares vertical velocity estimator (24-sample ring, 100ms window,
    /// 60ms stale cutoff), ported 1:1 from <c>TKCode.Arc.Core.Gestures.VelocityTracker</c>.
    /// </summary>
    internal sealed class VelocityTracker1D
    {
        private const int Capacity = 24;

        private readonly double[] _t = new double[Capacity];
        private readonly double[] _y = new double[Capacity];
        private readonly double _windowSeconds;
        private readonly double _staleAfterSeconds;
        private int _head;
        private int _count;

        public VelocityTracker1D(double windowMs = 100.0, double staleAfterMs = 60.0)
        {
            _windowSeconds = windowMs / 1000.0;
            _staleAfterSeconds = staleAfterMs / 1000.0;
        }

        public void Reset()
        {
            _head = 0;
            _count = 0;
        }

        public void AddSample(double y, TimeSpan time)
        {
            double t = time.TotalSeconds;
            if (_count > 0)
            {
                int last = (_head - 1 + Capacity) % Capacity;
                if (t < _t[last])
                {
                    Reset();
                }
                else if (t == _t[last])
                {
                    _y[last] = y;
                    return;
                }
            }
            _t[_head] = t;
            _y[_head] = y;
            _head = (_head + 1) % Capacity;
            if (_count < Capacity)
            {
                _count++;
            }
        }

        public double GetVelocity(TimeSpan now)
        {
            if (_count < 2)
            {
                return 0.0;
            }
            int newest = (_head - 1 + Capacity) % Capacity;
            double tNewest = _t[newest];
            if (now.TotalSeconds - tNewest > _staleAfterSeconds)
            {
                return 0.0;
            }
            double sw = 0.0, st = 0.0, sy = 0.0, stt = 0.0, sty = 0.0;
            int used = 0;
            for (int i = 0; i < _count; i++)
            {
                int index = (newest - i + Capacity) % Capacity;
                double age = tNewest - _t[index];
                if (age > _windowSeconds)
                {
                    break;
                }
                double w = 2.0 - age / _windowSeconds;
                double t = -age;
                sw += w;
                st += w * t;
                sy += w * _y[index];
                stt += w * t * t;
                sty += w * t * _y[index];
                used++;
            }
            if (used < 2)
            {
                return 0.0;
            }
            double denominator = sw * stt - st * st;
            if (denominator <= 1e-12)
            {
                return 0.0;
            }
            return (sw * sty - st * sy) / denominator;
        }
    }
}
