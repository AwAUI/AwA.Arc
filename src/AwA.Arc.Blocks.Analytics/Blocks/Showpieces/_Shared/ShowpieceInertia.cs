using System;

namespace AwA.Arc.Blocks;

/// <summary>
/// Exponential glide after a pointer release and frame-rate-independent first-order approach.
/// </summary>
internal struct ShowpieceInertia
{
    public const double PanFrameFactor = 0.941;
    public const double OrbitFrameFactor = 0.948;
    public const double GlobeFrameFactor = 0.987;
    public const double HoverFrameFactor = 0.83;
    public const double DimFrameFactor = 0.885;
    public const double FrameSeconds = 1.0 / 60.0;
    public static readonly double DimTimeConstant = TimeConstantFromFrameFactor(DimFrameFactor);

    public static double TimeConstantFromFrameFactor(double factor)
    {
        if (!(factor > 0 && factor < 1))
        {
            throw new ArgumentOutOfRangeException(nameof(factor), "The factor must be in (0, 1).");
        }
        return -FrameSeconds / Math.Log(factor);
    }

    public static double FrameFactorFromTimeConstant(double timeConstant)
    {
        if (!(timeConstant > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(timeConstant));
        }
        return Math.Exp(-FrameSeconds / timeConstant);
    }

    public static double GlideDistance(double velocity, double timeConstant) => velocity * timeConstant;

    public static double Approach(double current, double target, double timeConstant, double dt, double snap = 1e-3)
    {
        if (timeConstant <= 0 || dt <= 0)
        {
            return dt > 0 ? target : current;
        }
        var next = target + (current - target) * Math.Exp(-dt / timeConstant);
        return Math.Abs(next - target) <= snap ? target : next;
    }

    /// <summary>Zero-Exp first-order approach using a pre-hoisted decay factor <c>Math.Exp(-dt / tau)</c>.</summary>
    public static double ApproachWithDecay(double current, double target, double decay, double snap = 1e-3)
    {
        var next = target + (current - target) * decay;
        return Math.Abs(next - target) <= snap ? target : next;
    }

    public ShowpieceInertia(double timeConstant, double stopSpeed)
    {
        TimeConstant = timeConstant;
        StopSpeed = stopSpeed;
        Velocity = 0;
    }

    public double Velocity;
    public double TimeConstant;
    public double StopSpeed;

    public readonly bool IsActive => Velocity != 0;

    public void Start(double velocity) => Velocity = Math.Abs(velocity) > StopSpeed && TimeConstant > 0 ? velocity : 0;

    public void Stop() => Velocity = 0;

    public double Step(double dt)
    {
        if (Velocity == 0 || dt <= 0) return 0;
        var decay = Math.Exp(-dt / TimeConstant);
        var distance = Velocity * TimeConstant * (1 - decay);
        Velocity *= decay;
        if (Math.Abs(Velocity) <= StopSpeed)
        {
            Velocity = 0;
        }
        return distance;
    }
}
