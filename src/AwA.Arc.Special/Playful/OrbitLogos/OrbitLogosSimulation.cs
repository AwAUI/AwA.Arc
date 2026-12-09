using System;
using System.Collections.Generic;

namespace AwA.Arc.Special;

/// <summary>
/// Geometry constants and responsive layout math for <see cref="OrbitLogos"/>, matching
/// <c>TKCode.Arc</c> (<c>OrbitLogosLayout</c>, <c>OrbitLogosStage</c>, <c>OrbitLogosToken</c>).
/// </summary>
public readonly record struct OrbitLogosMetrics(
    double StageSide,
    double ChipSize,
    double DiscSize,
    double InnerRadius,
    double OuterRadius,
    bool IsSideBySide)
{
    public const double SideBySideWidth = 760.0;
    public const double ColumnGap = 32.0;
    public const double RowGap = 16.0;
    public const double MaxStageSize = 460.0;
    public const double PhoneWidth = 420.0;
    public const double DetailMinHeight = 232.0;
    public const double CategoryHeight = 34.0;
    public const double DotSize = 10.0;
    public const double FocusRingMargin = 4.0;

    /// <summary>Computes stage side, chip diameter, center disc diameter, and ring radii for an orbit box.</summary>
    public static OrbitLogosMetrics Compute(double containerWidth, double maxStageSize = MaxStageSize, bool? sideBySideOverride = null)
    {
        double width = double.IsFinite(containerWidth) && containerWidth > 0 ? containerWidth : maxStageSize;
        double cap = maxStageSize > 0 ? maxStageSize : MaxStageSize;
        bool sideBySide = sideBySideOverride ?? (width >= SideBySideWidth);
        double side = sideBySide
            ? Math.Min(cap, width * 0.58)
            : Math.Min(width, cap);
        side = Math.Max(180.0, side);
        return FromStageSide(side, width, sideBySide);
    }

    /// <summary>Computes exact chip, disc, and ring geometry from a known square stage side.</summary>
    public static OrbitLogosMetrics FromStageSide(double stageSide, double layoutWidth, bool isSideBySide)
    {
        double side = Math.Max(0.0, stageSide);
        double chipSize = layoutWidth < PhoneWidth ? 44.0 : Math.Clamp(side * 0.12, 48.0, 56.0);
        double discSize = Math.Max(64.0, side * 0.26);
        double outerRadius = Math.Max(0.0, side * 0.5 - chipSize * 0.5 - 6.0);
        double discRadius = discSize * 0.5;
        double innerRadius = discRadius + (outerRadius - discRadius) * 0.48;
        return new OrbitLogosMetrics(side, chipSize, discSize, innerRadius, outerRadius, isSideBySide);
    }
}

/// <summary>
/// Pure-math dual-ring orbital simulation for <see cref="OrbitLogos"/>, ported 1:1 from
/// <c>TKCode.Arc.Special/Playful/OrbitLogos/OrbitLogosSimulation.cs</c>.
/// Angles are in radians, measured clockwise from the right (+X, with +Y pointing down);
/// the detail side is at <see cref="DetailAngle"/> (0 beside the orbit, π/2 under it).
/// </summary>
/// <remarks>
/// A ring is either turning freely or following a spring target. While free, the inner ring turns once every 64 s
/// clockwise and the outer ring once every 88 s counter-clockwise, scaled by <see cref="Speed"/> and by a spin factor
/// that eases to 0 on a critically damped spring (ω = 6.5 rad/s) whenever held (pointer/focus inside, category chosen,
/// or card open) and back to 1 when released. Any target is always reached the short way round via <see cref="Wrap"/>.
/// </remarks>
public sealed class OrbitLogosSimulation
{
    public const double InnerPeriod = 64.0;
    public const double OuterPeriod = 88.0;

    private const double Tau = Math.PI * 2.0;
    private const double SpinFrequency = 6.5;

    /// <summary>A chosen logo: slight overshoot (ζ = 0.72) so it settles crisply into its spot.</summary>
    private const double SelectFrequency = 7.5;
    private const double SelectDamping = 0.72;

    /// <summary>A category cluster, or the inner ring stepping aside: critically damped, no overshoot.</summary>
    private const double TurnFrequency = 5.5;

    private readonly Ring[] _rings = [new(), new()];
    private int[] _ringOf = [];
    private double[] _slot = [];
    private double _spin = 1.0;
    private double _spinVelocity;

    public OrbitLogosSimulation()
    {
        _rings[0].Direction = 1.0;
        _rings[0].Period = InnerPeriod;
        _rings[1].Direction = -1.0;
        _rings[1].Period = OuterPeriod;
    }

    /// <summary>Where the parked logo goes: 0 for the right (side-by-side), π/2 for the bottom (stacked).</summary>
    public double DetailAngle { get; set; }

    /// <summary>Multiplies the free turn speed. 0 holds the orbit still.</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Holds the orbit still without a target.</summary>
    public bool Paused { get; set; }

    /// <summary>The pointer or focus is inside, a category is chosen, or a card is open.</summary>
    public bool Held { get; set; }

    /// <summary>False under reduced/off motion: targets snap immediately and free orbit does not turn.</summary>
    public bool CanMove { get; set; } = true;

    public int Count => _ringOf.Length;

    /// <summary>The share of the free turn currently active: 1 turning at full speed, 0 at rest.</summary>
    public double Spin => _spin;

    public int RingCount(int ring) => _rings[ring].Count;

    public bool HasTarget(int ring) => _rings[ring].HasTarget;

    public double RingAngle(int ring) => _rings[ring].Angle;

    public double TargetAngle(int ring) => _rings[ring].Target;

    public int RingOf(int index) => _ringOf[index];

    /// <summary>The rest angle of a logo's slot on its ring when the ring angle is 0.</summary>
    public double Slot(int index) => _slot[index];

    /// <summary>The current angle of a logo in radians.</summary>
    public double Angle(int index) => _rings[_ringOf[index]].Angle + _slot[index];

    /// <summary>The offset of a logo from the orbit center on its ring radius.</summary>
    public (double X, double Y) Offset(int index, double innerRadius, double outerRadius)
    {
        double radius = _ringOf[index] == 0 ? innerRadius : outerRadius;
        double angle = Angle(index);
        return (radius * Math.Cos(angle), radius * Math.Sin(angle));
    }

    /// <summary>
    /// Places <paramref name="count"/> logos across the two rings: ~40% on the inner ring, interleaved through list order
    /// so category neighbors span both rings.
    /// </summary>
    public void Build(int count)
    {
        int nCount = Math.Max(0, count);
        int inner = nCount < 3 ? 0 : (int)Math.Round(nCount * 0.4);
        int outer = nCount - inner;
        _ringOf = new int[nCount];
        _slot = new double[nCount];
        _rings[0].Count = inner;
        _rings[1].Count = outer;
        Span<int> seen = stackalloc int[2];
        for (int i = 0; i < nCount; i++)
        {
            bool onInner = inner > 0 && (i + 1) * inner / nCount > i * inner / nCount;
            int ring = onInner ? 0 : 1;
            _ringOf[i] = ring;
            int n = _rings[ring].Count;
            double phase = ring == 0 ? -Math.PI / 2.0 : -Math.PI / 2.0 + Math.PI / Math.Max(1, n);
            _slot[i] = phase + Tau * seen[ring]++ / n;
        }
        for (int r = 0; r < _rings.Length; r++)
        {
            _rings[r].Angle = 0.0;
            _rings[r].Velocity = 0.0;
            _rings[r].HasTarget = false;
        }
        _spin = 1.0;
        _spinVelocity = 0.0;
    }

    /// <summary>
    /// Directs the rings toward the chosen logo (parking at <see cref="DetailAngle"/> with subtle overshoot, and stepping
    /// the inner ring aside into a gap if the chosen logo is on the outer ring) or toward a category's circular centroid.
    /// Without either, rings resume free counter-rotation.
    /// </summary>
    public void Retarget(int selected, IReadOnlyList<bool>? matches, bool snap = false)
    {
        Span<double> desired = stackalloc double[2];
        Span<bool> has = stackalloc bool[2];
        Span<double> frequency = stackalloc double[2];
        Span<double> damping = stackalloc double[2];
        frequency[0] = frequency[1] = TurnFrequency;
        damping[0] = damping[1] = 1.0;

        if (matches is not null)
        {
            for (int ring = 0; ring < 2; ring++)
            {
                double sx = 0.0;
                double sy = 0.0;
                int count = 0;
                for (int i = 0; i < _ringOf.Length; i++)
                {
                    if (_ringOf[i] == ring && i < matches.Count && matches[i])
                    {
                        sx += Math.Cos(_slot[i]);
                        sy += Math.Sin(_slot[i]);
                        count++;
                    }
                }
                if (count > 0 && Math.Sqrt(sx * sx + sy * sy) > 0.05 * count)
                {
                    desired[ring] = DetailAngle - Math.Atan2(sy, sx);
                    has[ring] = true;
                }
            }
        }

        if (selected >= 0 && selected < _ringOf.Length)
        {
            int ring = _ringOf[selected];
            desired[ring] = DetailAngle - _slot[selected];
            has[ring] = true;
            frequency[ring] = SelectFrequency;
            damping[ring] = SelectDamping;
            if (ring == 1 && _rings[0].Count > 0)
            {
                desired[0] = StepAsideAngle();
                has[0] = true;
            }
        }

        for (int ring = 0; ring < 2; ring++)
        {
            var state = _rings[ring];
            if (!has[ring] || state.Count == 0)
            {
                state.HasTarget = false;
                state.Velocity = 0.0;
                continue;
            }
            state.Target = state.Angle + Wrap(desired[ring] - state.Angle);
            state.HasTarget = true;
            state.Frequency = frequency[ring];
            state.Damping = damping[ring];
            if (snap || !CanMove)
            {
                state.Angle = state.Target;
                state.Velocity = 0.0;
            }
        }
    }

    /// <summary>
    /// Advances the simulation by <paramref name="dt"/> seconds. Returns <c>true</c> while any ring is turning freely,
    /// approaching a target, or easing its spin factor.
    /// </summary>
    public bool Step(double dt)
    {
        if (!CanMove)
        {
            _spin = 0.0;
            _spinVelocity = 0.0;
            return false;
        }
        dt = Math.Min(dt, 1.0 / 20.0);
        bool anyTarget = _rings[0].HasTarget || _rings[1].HasTarget;
        double spinTarget = Held || Paused || Speed <= 0.0 || anyTarget ? 0.0 : 1.0;
        const int substeps = 2;
        double h = dt / substeps;
        for (int s = 0; s < substeps; s++)
        {
            double acceleration = SpinFrequency * SpinFrequency * (spinTarget - _spin) - 2.0 * SpinFrequency * _spinVelocity;
            _spinVelocity += acceleration * h;
            _spin += _spinVelocity * h;

            for (int r = 0; r < _rings.Length; r++)
            {
                var ring = _rings[r];
                if (ring.Count == 0)
                {
                    continue;
                }
                if (ring.HasTarget)
                {
                    double offset = ring.Target - ring.Angle;
                    double a = ring.Frequency * ring.Frequency * offset - 2.0 * ring.Damping * ring.Frequency * ring.Velocity;
                    ring.Velocity += a * h;
                    ring.Angle += ring.Velocity * h;
                }
                else
                {
                    ring.Angle += ring.Direction * Tau / ring.Period * Speed * Math.Max(0.0, _spin) * h;
                }
            }
        }

        bool moving = false;
        if (Math.Abs(spinTarget - _spin) < 0.002 && Math.Abs(_spinVelocity) < 0.01)
        {
            _spin = spinTarget;
            _spinVelocity = 0.0;
        }
        else
        {
            moving = true;
        }

        for (int r = 0; r < _rings.Length; r++)
        {
            var ring = _rings[r];
            if (ring.Count == 0)
            {
                continue;
            }
            if (ring.HasTarget)
            {
                if (Math.Abs(ring.Target - ring.Angle) < 0.0002 && Math.Abs(ring.Velocity) < 0.002)
                {
                    ring.Angle = ring.Target;
                    ring.Velocity = 0.0;
                }
                else
                {
                    moving = true;
                }
            }
            else if (_spin > 0.0 && Speed > 0.0)
            {
                moving = true;
            }
        }
        return moving;
    }

    /// <summary>Wraps an angle delta into <c>[-π, π]</c> so rings always rotate the shortest direction.</summary>
    public static double Wrap(double angle)
    {
        angle %= Tau;
        if (angle > Math.PI)
        {
            angle -= Tau;
        }
        else if (angle < -Math.PI)
        {
            angle += Tau;
        }
        return angle;
    }

    /// <summary>Computes the nearest inner-ring angle placing a gap between two inner logos at <see cref="DetailAngle"/>.</summary>
    private double StepAsideAngle()
    {
        var ring = _rings[0];
        int n = ring.Count;
        double? best = null;
        double bestTurn = double.MaxValue;
        for (int i = 0; i < _ringOf.Length; i++)
        {
            if (_ringOf[i] != 0)
            {
                continue;
            }
            double middle = _slot[i] + Math.PI / n;
            double candidate = DetailAngle - middle;
            double turn = Math.Abs(Wrap(candidate - ring.Angle));
            if (turn < bestTurn)
            {
                bestTurn = turn;
                best = candidate;
            }
        }
        return best ?? ring.Angle;
    }

    private sealed class Ring
    {
        public int Count;
        public double Angle;
        public double Velocity;
        public double Target;
        public bool HasTarget;
        public double Frequency = TurnFrequency;
        public double Damping = 1.0;
        public double Direction = 1.0;
        public double Period = InnerPeriod;
    }
}
