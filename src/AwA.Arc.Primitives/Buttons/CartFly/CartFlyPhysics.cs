using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Visual style variant for <see cref="CartFlyButton"/>.</summary>
public enum CartFlyButtonVariant
{
    /// <summary>High-contrast filled primary button.</summary>
    Primary,

    /// <summary>Quiet bordered button suited for dense product grids.</summary>
    Secondary,
}

/// <summary>Payload passed to <see cref="CartFly.OnAdd"/> whenever an item is added.</summary>
public sealed record CartFlyAddOptions(
    string? Name,
    string? Image,
    Element? Source,
    int Quantity = 1);

/// <summary>Evaluated per-frame visual pose of an airborne <see cref="CartFlyFlight"/>.</summary>
internal readonly record struct CartFlySample(
    float CenterX,
    float CenterY,
    float Width,
    float Height,
    float CornerRadius,
    float TiltDeg,
    float Opacity,
    float ShadowAlpha,
    float ShadowOffsetY,
    float ShadowBlur,
    Rect NormalizedSourceCrop);

/// <summary>
/// Pure parabolic trajectory, crop-to-chip morphing, tilt envelope, and contact-shadow physics
/// for <see cref="CartFly"/>.
/// </summary>
internal static class CartFlyTrajectory
{
    internal const double CatchProgress = 0.93;
    internal const float TargetChipSize = 22f;

    /// <summary>
    /// Travel duration grows gently with distance from 580ms to 860ms, matching the official Arc Cart fly spec.
    /// </summary>
    internal static double ComputeDurationMs(Point start, Point end)
    {
        double dx = end.X - start.X;
        double dy = end.Y - start.Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        return Math.Clamp(580.0 + (dist - 160.0) * 0.34, 580.0, 860.0);
    }

    /// <summary>
    /// Computes cubic Bézier control points: P1 rises cleanly off the card, and P2 hangs above the cart
    /// so the chip drops into the bag opening from above regardless of relative layout.
    /// </summary>
    internal static (Point P1, Point P2) ComputeControlPoints(Point p0, Point p3)
    {
        double dx = p3.X - p0.X;
        double dy = p3.Y - p0.Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        double lift = Math.Clamp(92.0 + dist * 0.22, 92.0, 230.0);

        double p1X = p0.X + dx * 0.22;
        double p1Y = p0.Y - lift * 0.72;

        double approachOffset = Math.Sign(dx) * Math.Min(46.0, Math.Abs(dx) * 0.16);
        double p2X = p3.X - approachOffset;
        double aboveCart = p3.Y - Math.Clamp(88.0 + dist * 0.15, 88.0, 175.0);
        double aboveStart = p0.Y - lift * 0.55;
        double p2Y = Math.Min(aboveCart, aboveStart);

        return (new Point((float)p1X, (float)p1Y), new Point((float)p2X, (float)p2Y));
    }

    /// <summary>Evaluates the full flying-copy pose at normalized linear time <paramref name="t"/> in [0, 1].</summary>
    internal static CartFlySample Sample(
        Rect sourceRect,
        float sourceRadius,
        Point p0,
        Point p1,
        Point p2,
        Point p3,
        double t)
    {
        double clamped = Math.Clamp(t, 0.0, 1.0);
        double u = EaseFlightArc(clamped);

        // Cubic Bézier position & derivative
        double inv = 1.0 - u;
        double inv2 = inv * inv;
        double inv3 = inv2 * inv;
        double u2 = u * u;
        double u3 = u2 * u;

        double cx = inv3 * p0.X + 3.0 * inv2 * u * p1.X + 3.0 * inv * u2 * p2.X + u3 * p3.X;
        double cy = inv3 * p0.Y + 3.0 * inv2 * u * p1.Y + 3.0 * inv * u2 * p2.Y + u3 * p3.Y;

        double derivX = 3.0 * inv2 * (p1.X - p0.X)
            + 6.0 * inv * u * (p2.X - p1.X)
            + 3.0 * u2 * (p3.X - p2.X);

        // Initial lift off card (+4.5% peak around t=0.09, settles smoothly back to 1.0 by t=0.28)
        double liftBump = 1.0 + 0.045 * Math.Sin(Math.Clamp(clamped / 0.28, 0.0, 1.0) * Math.PI);

        // Crop to centered square early in flight so large/wide photos never sweep across the grid full-size
        double srcW = Math.Max(1.0, sourceRect.Width);
        double srcH = Math.Max(1.0, sourceRect.Height);
        double minSide = Math.Min(srcW, srcH);

        double cropT = SmoothStep(0.04, 0.44, clamped);
        double croppedW = Lerp(srcW, minSide, cropT);
        double croppedH = Lerp(srcH, minSide, cropT);

        // Normalized source sub-rect centered around (0.5, 0.5)
        float normW = (float)Math.Clamp(croppedW / srcW, 0.01, 1.0);
        float normH = (float)Math.Clamp(croppedH / srcH, 0.01, 1.0);
        var normCrop = new Rect((1f - normW) * 0.5f, (1f - normH) * 0.5f, normW, normH);

        // Shrink faster early than late (power curve) down to compact chip entering the bag
        double shrinkRaw = SmoothStep(0.05, 0.96, clamped);
        double shrinkT = 1.0 - Math.Pow(1.0 - shrinkRaw, 2.2);
        double targetSize = Math.Min(TargetChipSize, minSide);

        double curW = Lerp(croppedW, targetSize, shrinkT) * liftBump;
        double curH = Lerp(croppedH, targetSize, shrinkT) * liftBump;

        // Round from exact source corner radius into a chip (42% of minor axis)
        double roundT = SmoothStep(0.06, 0.52, clamped);
        double startR = Math.Clamp(sourceRadius, 0.0, Math.Min(curW, curH) * 0.5);
        double chipR = Math.Min(curW, curH) * 0.42;
        double cornerR = Lerp(startR, chipR, roundT);

        // Subtle travel-tangent tilt (a few degrees toward travel direction) that straightens before dropping in
        double tiltEnv = Math.Sin(Math.Clamp(clamped / 0.86, 0.0, 1.0) * Math.PI);
        double rawTilt = Math.Clamp(derivX * 0.014, -10.5, 10.5);
        double tiltDeg = rawTilt * tiltEnv;

        // Contact shadow grows on lift, peaks mid-arc, and tightens into the bag
        double shadowEnv = Math.Sin(Math.Clamp(clamped, 0.0, 1.0) * Math.PI);
        float shadowAlpha = (float)(0.22 * shadowEnv);
        float shadowOffsetY = (float)(3.0 + 13.0 * shadowEnv);
        float shadowBlur = (float)(6.0 + 18.0 * shadowEnv);

        // Clean tuck-in fade at the mouth of the bag (0.86 -> 1.0)
        float opacity = clamped <= 0.86
            ? 1f
            : (float)Math.Clamp(1.0 - SmoothStep(0.86, 1.0, clamped), 0.0, 1.0);

        return new CartFlySample(
            (float)cx,
            (float)cy,
            (float)Math.Max(1.0, curW),
            (float)Math.Max(1.0, curH),
            (float)Math.Clamp(cornerR, 0.0, Math.Min(curW, curH) * 0.5),
            (float)tiltDeg,
            opacity,
            shadowAlpha,
            shadowOffsetY,
            shadowBlur,
            normCrop);
    }

    private static double EaseFlightArc(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;

        // cubic-bezier(0.32, 0.04, 0.24, 1.0): decisive launch, smooth apex glide, crisp drop into the bag
        const double x1 = 0.32;
        const double y1 = 0.04;
        const double x2 = 0.24;
        const double y2 = 1.0;

        double u = t;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - u;
            double bx = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - (bx - t) / dx, 0.0, 1.0);
        }

        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * y1 + 3.0 * invU * u * u * y2 + u * u * u;
    }

    private static double SmoothStep(double edge0, double edge1, double x)
    {
        double t = Math.Clamp((x - edge0) / Math.Max(1e-6, edge1 - edge0), 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;
}

/// <summary>One active airborne item copy managed by <see cref="CartFly"/>.</summary>
internal sealed class CartFlyFlight : IDisposable
{
    public int Id { get; init; }
    public string? Name { get; init; }
    public string? Image { get; init; }
    public int Quantity { get; init; } = 1;
    public Rect SourceRect { get; init; }
    public float SourceRadius { get; init; }
    public Point P0 { get; init; }
    public Point P1 { get; init; }
    public Point P2 { get; init; }
    public Point P3 { get; init; }
    public TimeSpan StartTime { get; init; }
    public double DurationMs { get; init; }
    public Bitmap? Snapshot { get; set; }
    public double Progress { get; set; }
    public bool Caught { get; set; }

    public CartFlySample Evaluate()
        => CartFlyTrajectory.Sample(SourceRect, SourceRadius, P0, P1, P2, P3, Progress);

    public void Dispose()
    {
        Snapshot?.Dispose();
        Snapshot = null;
    }
}

/// <summary>Tactile scale recoil spring applied briefly to the underlying source photo on launch.</summary>
internal sealed class CartFlySourceRecoil
{
    private static readonly SpringSpec s_recoilSpring = SpringSpec.FromPhysical(520.0, 26.0);

    public Element Target { get; }
    private double _delta;     // offset from 1.0 (e.g. -0.032)
    private double _velocity;

    public CartFlySourceRecoil(Element target)
    {
        Target = target;
        _delta = 0.0;
        _velocity = -0.85; // quick gentle dip to ~0.97 then spring back to 1.0
    }

    public void AddImpulse()
    {
        _velocity = Math.Clamp(_velocity - 0.65, -1.6, 1.6);
    }

    public bool Step(double dt)
    {
        if (!Target.IsAttached)
        {
            return false;
        }

        var (x, v) = SpringSolver.Evaluate(s_recoilSpring, _delta, _velocity, dt);
        _delta = x;
        _velocity = v;

        if (Math.Abs(x) < 0.0008 && Math.Abs(v) < 0.005)
        {
            Clear();
            return false;
        }

        double scale = Math.Clamp(1.0 + x, 0.94, 1.02);
        Target.SetVisualOverride(new VisualProps { ScaleX = (float)scale, ScaleY = (float)scale });
        return true;
    }

    public void Clear()
    {
        if (Target.IsAttached)
        {
            Target.ClearVisualOverride();
        }
    }
}

/// <summary>
/// Additive-impulse catch physics for <see cref="CartFlyCart"/>: vertical dip, base-anchored squash/stretch,
/// alternating side rock, and badge pop. Impulses accumulate directly into current velocities so rapid
/// consecutive catches stack naturally instead of restarting.
/// </summary>
internal sealed class CartFlyBagCatchState
{
    private static readonly SpringSpec s_dipSpring = SpringSpec.FromPhysical(360.0, 19.0);
    private static readonly SpringSpec s_squashSpring = SpringSpec.FromPhysical(420.0, 18.5);
    private static readonly SpringSpec s_rockSpring = SpringSpec.FromPhysical(300.0, 15.0);
    private static readonly SpringSpec s_badgePopSpring = SpringSpec.FromPhysical(440.0, 20.0);

    private int _rockSign = 1;

    public double DipY { get; private set; }
    public double DipVelocity { get; private set; }

    public double Squash { get; private set; }
    public double SquashVelocity { get; private set; }

    public double RockDeg { get; private set; }
    public double RockVelocity { get; private set; }

    public double BadgePop { get; private set; }
    public double BadgePopVelocity { get; private set; }

    public int CatchCount { get; private set; }

    public bool IsActive =>
        Math.Abs(DipY) > 0.04 || Math.Abs(DipVelocity) > 0.4
        || Math.Abs(Squash) > 0.002 || Math.Abs(SquashVelocity) > 0.02
        || Math.Abs(RockDeg) > 0.05 || Math.Abs(RockVelocity) > 0.4
        || Math.Abs(BadgePop) > 0.002 || Math.Abs(BadgePopVelocity) > 0.02;

    /// <summary>Adds velocity impulses into the live bag & badge oscillators without resetting current motion.</summary>
    public void AddCatchImpulse()
    {
        CatchCount++;
        _rockSign = -_rockSign;

        DipVelocity = Math.Clamp(DipVelocity + 92.0, -240.0, 260.0);
        SquashVelocity = Math.Clamp(SquashVelocity + 3.1, -6.5, 7.5);
        RockVelocity = Math.Clamp(RockVelocity + _rockSign * 130.0, -280.0, 280.0);
        BadgePopVelocity = Math.Clamp(BadgePopVelocity + 3.4, -6.5, 8.0);
    }

    /// <summary>Advances all four catch oscillators by <paramref name="dt"/> seconds. Returns true while still moving.</summary>
    public bool Step(double dt)
    {
        (DipY, DipVelocity) = SpringSolver.Evaluate(s_dipSpring, DipY, DipVelocity, dt);
        (Squash, SquashVelocity) = SpringSolver.Evaluate(s_squashSpring, Squash, SquashVelocity, dt);
        (RockDeg, RockVelocity) = SpringSolver.Evaluate(s_rockSpring, RockDeg, RockVelocity, dt);
        (BadgePop, BadgePopVelocity) = SpringSolver.Evaluate(s_badgePopSpring, BadgePop, BadgePopVelocity, dt);

        if (!IsActive)
        {
            Reset();
            return false;
        }
        return true;
    }

    public void Reset()
    {
        DipY = 0;
        DipVelocity = 0;
        Squash = 0;
        SquashVelocity = 0;
        RockDeg = 0;
        RockVelocity = 0;
        BadgePop = 0;
        BadgePopVelocity = 0;
    }

    /// <summary>Base-anchored (50% 88%) dip, rock and squash of the bag; identity while at rest.</summary>
    public void ApplyBag(ref VisualProps props)
    {
        if (!IsActive) return;
        props.TranslateY = (float)Math.Clamp(DipY, -8.0, 12.0);
        props.ScaleX = (float)Math.Clamp(1.0 + Squash * 0.16, 0.82, 1.28);
        props.ScaleY = (float)Math.Clamp(1.0 - Squash * 0.18, 0.72, 1.22);
        props.RotationRad = (float)(Math.Clamp(RockDeg, -14.0, 14.0) * Math.PI / 180.0);
        props.OriginY = 0.88f;
    }

    /// <summary>Pop scale of the count badge; identity while at rest.</summary>
    public void ApplyBadge(ref VisualProps props)
    {
        if (!IsActive) return;
        props.ScaleX = props.ScaleY = (float)Math.Clamp(1.0 + BadgePop * 0.15, 0.75, 1.45);
    }
}
