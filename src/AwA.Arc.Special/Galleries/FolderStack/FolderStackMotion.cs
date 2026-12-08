using System;
using AwA.Arc.Motion;

namespace AwA.Arc.Special;

/// <summary>
/// Pre-baked closed-form physical springs and tween slots matching official <c>TKCode.Arc.FolderStack.Motion.cs</c>
/// (<c>uiarc.dev/components/folder-stack</c>): 7 velocity-preserving springs, synchronized 4-axis card spring slots,
/// and Standard/Exit cubic-bezier opacity tweens for scrim and preview chrome.
/// </summary>
internal static class FolderStackMotion
{
    internal readonly struct BakedSpring
    {
        public readonly double W0;
        public readonly double Decay;       // zeta * w0
        public readonly double Wd;          // w0 * sqrt(1 - zeta^2) for underdamped; 0 for critical
        public readonly double InvWd;       // 1 / Wd
        public readonly bool IsCritical;

        private BakedSpring(double visualDuration, double bounce)
        {
            var spec = SpringSpec.FromVisual(visualDuration, bounce);
            W0 = spec.NaturalFrequency;
            double zeta = spec.DampingRatio;
            Decay = zeta * W0;
            if (Math.Abs(zeta - 1.0) < 1e-6)
            {
                IsCritical = true;
                Wd = 0;
                InvWd = 0;
            }
            else
            {
                IsCritical = false;
                Wd = W0 * Math.Sqrt(Math.Max(1e-12, 1.0 - zeta * zeta));
                InvWd = 1.0 / Wd;
            }
        }

        public static BakedSpring FromVisual(double visualDuration, double bounce) => new(visualDuration, bounce);
    }

    // Exact springs matching uiarc.dev/components/folder-stack, pre-baked once:
    // - Back scaleY: snappy (0.20s, bounce 0) -> critical
    // - Flap open: slightly bouncy spring (0.30s, bounce 0.14) -> underdamped
    // - Flap close: critically damped smooth (0.30s, bounce 0) -> critical
    // - Cards fanning open: considered visualDuration (0.36s, bounce 0.06) -> underdamped
    // - Cards tucking closed: critically damped smooth (0.30s, bounce 0) -> critical
    // - Hover lift & neighbor nudge: responsive smooth (0.28s, bounce 0) -> critical
    // - Preview fly-out & return: morph (0.30s, bounce 0) -> critical
    public static readonly BakedSpring BackSpring = BakedSpring.FromVisual(0.20, 0);
    public static readonly BakedSpring FlapOpenSpring = BakedSpring.FromVisual(0.30, 0.14);
    public static readonly BakedSpring FlapCloseSpring = BakedSpring.FromVisual(0.30, 0);
    public static readonly BakedSpring FanOpenSpring = BakedSpring.FromVisual(0.36, 0.06);
    public static readonly BakedSpring FanCloseSpring = BakedSpring.FromVisual(0.30, 0);
    public static readonly BakedSpring HoverSpring = BakedSpring.FromVisual(0.28, 0);
    public static readonly BakedSpring MorphSpring = BakedSpring.FromVisual(0.30, 0);

    public const double ScrimDurationFullSeconds = 0.20;
    public const double ScrimDurationReducedSeconds = 0.10;
    public const double ChromeEnterDelaySeconds = 0.10;
    public const double ChromeEnterDurationSeconds = 0.20;
    public const double ChromeExitDurationSeconds = 0.10;

    internal enum TweenCurve
    {
        Standard,
        Exit,
    }

    internal static double EvaluateCurve(TweenCurve curve, double t)
    {
        double clamped = Math.Clamp(t, 0.0, 1.0);
        return curve switch
        {
            // ArcEasings.Standard: cubic-bezier(0.2, 0, 0, 1)
            TweenCurve.Standard => CubicBezierY(0.2, 0.0, 0.0, 1.0, clamped),
            // ArcEasings.Exit: cubic-bezier(0.3, 0, 1, 1)
            TweenCurve.Exit => CubicBezierY(0.3, 0.0, 1.0, 1.0, clamped),
            _ => clamped,
        };
    }

    private static double CubicBezierY(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Solve Bx(u) = x via Newton-Raphson with bisection fallback.
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double bx = SampleBezier(x1, x2, u) - x;
            if (Math.Abs(bx) < 1e-6) break;
            double dx = SampleBezierDerivative(x1, x2, u);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - bx / dx, 0.0, 1.0);
        }

        double lo = 0.0, hi = 1.0;
        for (int i = 0; i < 6; i++)
        {
            double bx = SampleBezier(x1, x2, u);
            if (Math.Abs(bx - x) < 1e-6) break;
            if (bx < x) lo = u; else hi = u;
            u = (lo + hi) * 0.5;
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

    internal struct ScalarSpring
    {
        public double Value;
        public double Velocity;
        public double Target;
        public double X0;
        public double BCoef;
        public double Elapsed;
        public double Delay;
        public BakedSpring Spring;
        public double RestDelta;
        public double RestSpeed;
        public bool Active;

        public bool Jump(double value)
        {
            bool changed = Math.Abs(Value - value) > 1e-9 || Active;
            Value = value;
            Target = value;
            Velocity = 0;
            X0 = 0;
            BCoef = 0;
            Elapsed = 0;
            Delay = 0;
            Active = false;
            return changed;
        }

        public bool Retarget(double target, in BakedSpring spring, double delaySeconds, double restDelta, double restSpeed)
        {
            Target = target;
            RestDelta = restDelta;
            RestSpeed = restSpeed;
            double x0 = Value - target;
            if (Math.Abs(x0) <= restDelta && Math.Abs(Velocity) <= restSpeed)
            {
                return Jump(target);
            }
            X0 = x0;
            Spring = spring;
            BCoef = spring.IsCritical
                ? Velocity + spring.W0 * x0
                : (Velocity + spring.Decay * x0) * spring.InvWd;
            Elapsed = 0;
            Delay = delaySeconds > 0 ? delaySeconds : 0;
            Active = true;
            return false;
        }

        public bool Step(double dtSeconds, out bool changed)
        {
            if (!Active)
            {
                changed = false;
                return false;
            }
            Elapsed += dtSeconds;
            if (Elapsed < Delay)
            {
                changed = false;
                return true;
            }
            double t = Elapsed - Delay;
            double dx;
            double v;
            if (Spring.IsCritical)
            {
                double e = Math.Exp(-Spring.W0 * t);
                double poly = X0 + BCoef * t;
                dx = e * poly;
                v = e * (BCoef - Spring.W0 * poly);
            }
            else
            {
                double e = Math.Exp(-Spring.Decay * t);
                var (sin, cos) = Math.SinCos(Spring.Wd * t);
                dx = e * (X0 * cos + BCoef * sin);
                v = e * ((BCoef * Spring.Wd - Spring.Decay * X0) * cos - (X0 * Spring.Wd + Spring.Decay * BCoef) * sin);
            }
            Value = Target + dx;
            Velocity = v;
            changed = true;
            if (Math.Abs(dx) <= RestDelta && Math.Abs(v) <= RestSpeed)
            {
                Jump(Target);
                return false;
            }
            return true;
        }
    }

    internal struct ScalarTween
    {
        public double Value;
        public double From;
        public double Target;
        public double Elapsed;
        public double Delay;
        public double InvDuration;
        public TweenCurve Curve;
        public bool Active;

        public bool Jump(double value)
        {
            bool changed = Math.Abs(Value - value) > 1e-9 || Active;
            Value = value;
            From = value;
            Target = value;
            Elapsed = 0;
            Delay = 0;
            InvDuration = 0;
            Active = false;
            return changed;
        }

        public bool Start(double target, double durationSeconds, double delaySeconds, TweenCurve curve)
        {
            Target = target;
            if (durationSeconds <= 0 || Math.Abs(Value - target) < 0.0005)
            {
                return Jump(target);
            }
            From = Value;
            Elapsed = 0;
            Delay = delaySeconds > 0 ? delaySeconds : 0;
            InvDuration = 1.0 / durationSeconds;
            Curve = curve;
            Active = true;
            return false;
        }

        public bool Step(double dtSeconds, out bool changed)
        {
            if (!Active)
            {
                changed = false;
                return false;
            }
            Elapsed += dtSeconds;
            if (Elapsed < Delay)
            {
                changed = false;
                return true;
            }
            double t = (Elapsed - Delay) * InvDuration;
            if (t >= 1.0)
            {
                Jump(Target);
                changed = true;
                return false;
            }
            double eased = EvaluateCurve(Curve, t);
            Value = From + (Target - From) * eased;
            changed = true;
            return true;
        }
    }

    /// <summary>
    /// Synchronized 4-axis spring slot for one card (<c>X, Y, Rotate, Scale</c>). All four axes share a single
    /// <see cref="BakedSpring"/>, <c>Elapsed</c>, and <c>Delay</c>, evaluating <c>Math.Exp</c> and
    /// <c>Math.SinCos</c> only once per card per frame.
    /// </summary>
    internal struct CardMotionSlot
    {
        private const double PosRestDelta = 0.08;
        private const double PosRestSpeed = 0.25;
        private const double RotRestDelta = 0.04;
        private const double RotRestSpeed = 0.15;
        private const double ScaleRestDelta = 0.0008;
        private const double ScaleRestSpeed = 0.003;

        public double X, Vx, TargetX, X0, Bx;
        public double Y, Vy, TargetY, Y0, By;
        public double Rot, Vrot, TargetRot, Rot0, Brot;
        public double Scale, Vscale, TargetScale, Scale0, Bscale;

        public double Elapsed;
        public double Delay;
        public BakedSpring Spring;
        public bool Initialized;
        public bool Active;

        public bool Jump(in FolderCardPose pose)
        {
            bool changed = !Initialized
                || Math.Abs(X - pose.X) > 1e-6
                || Math.Abs(Y - pose.Y) > 1e-6
                || Math.Abs(Rot - pose.RotateDegrees) > 1e-6
                || Math.Abs(Scale - pose.Scale) > 1e-6
                || Active;
            X = TargetX = pose.X;
            Y = TargetY = pose.Y;
            Rot = TargetRot = pose.RotateDegrees;
            Scale = TargetScale = pose.Scale;
            Vx = Vy = Vrot = Vscale = 0;
            X0 = Y0 = Rot0 = Scale0 = 0;
            Bx = By = Brot = Bscale = 0;
            Elapsed = 0;
            Delay = 0;
            Active = false;
            Initialized = true;
            return changed;
        }

        public bool Retarget(in FolderCardPose pose, in BakedSpring spring, double delaySeconds)
        {
            if (!Initialized)
            {
                return Jump(in pose);
            }

            double x0 = X - pose.X;
            double y0 = Y - pose.Y;
            double r0 = Rot - pose.RotateDegrees;
            double s0 = Scale - pose.Scale;

            if (Math.Abs(x0) <= PosRestDelta && Math.Abs(Vx) <= PosRestSpeed &&
                Math.Abs(y0) <= PosRestDelta && Math.Abs(Vy) <= PosRestSpeed &&
                Math.Abs(r0) <= RotRestDelta && Math.Abs(Vrot) <= RotRestSpeed &&
                Math.Abs(s0) <= ScaleRestDelta && Math.Abs(Vscale) <= ScaleRestSpeed)
            {
                return Jump(in pose);
            }

            TargetX = pose.X;
            TargetY = pose.Y;
            TargetRot = pose.RotateDegrees;
            TargetScale = pose.Scale;
            X0 = x0;
            Y0 = y0;
            Rot0 = r0;
            Scale0 = s0;
            Spring = spring;

            if (spring.IsCritical)
            {
                double w0 = spring.W0;
                Bx = Vx + w0 * x0;
                By = Vy + w0 * y0;
                Brot = Vrot + w0 * r0;
                Bscale = Vscale + w0 * s0;
            }
            else
            {
                double dec = spring.Decay;
                double invWd = spring.InvWd;
                Bx = (Vx + dec * x0) * invWd;
                By = (Vy + dec * y0) * invWd;
                Brot = (Vrot + dec * r0) * invWd;
                Bscale = (Vscale + dec * s0) * invWd;
            }

            Elapsed = 0;
            Delay = delaySeconds > 0 ? delaySeconds : 0;
            Active = true;
            return false;
        }

        public bool Step(double dtSeconds, out bool changed)
        {
            if (!Active)
            {
                changed = false;
                return false;
            }
            Elapsed += dtSeconds;
            if (Elapsed < Delay)
            {
                changed = false;
                return true;
            }
            double t = Elapsed - Delay;
            double dx, vx, dy, vy, dr, vr, ds, vs;

            if (Spring.IsCritical)
            {
                double w0 = Spring.W0;
                double e = Math.Exp(-w0 * t);

                double px = X0 + Bx * t;
                dx = e * px;
                vx = e * (Bx - w0 * px);

                double py = Y0 + By * t;
                dy = e * py;
                vy = e * (By - w0 * py);

                double pr = Rot0 + Brot * t;
                dr = e * pr;
                vr = e * (Brot - w0 * pr);

                double ps = Scale0 + Bscale * t;
                ds = e * ps;
                vs = e * (Bscale - w0 * ps);
            }
            else
            {
                double dec = Spring.Decay;
                double wd = Spring.Wd;
                double e = Math.Exp(-dec * t);
                var (sin, cos) = Math.SinCos(wd * t);

                dx = e * (X0 * cos + Bx * sin);
                vx = e * ((Bx * wd - dec * X0) * cos - (X0 * wd + dec * Bx) * sin);

                dy = e * (Y0 * cos + By * sin);
                vy = e * ((By * wd - dec * Y0) * cos - (Y0 * wd + dec * By) * sin);

                dr = e * (Rot0 * cos + Brot * sin);
                vr = e * ((Brot * wd - dec * Rot0) * cos - (Rot0 * wd + dec * Brot) * sin);

                ds = e * (Scale0 * cos + Bscale * sin);
                vs = e * ((Bscale * wd - dec * Scale0) * cos - (Scale0 * wd + dec * Bscale) * sin);
            }

            X = TargetX + dx;
            Vx = vx;
            Y = TargetY + dy;
            Vy = vy;
            Rot = TargetRot + dr;
            Vrot = vr;
            Scale = TargetScale + ds;
            Vscale = vs;
            changed = true;

            if (Math.Abs(dx) <= PosRestDelta && Math.Abs(vx) <= PosRestSpeed &&
                Math.Abs(dy) <= PosRestDelta && Math.Abs(vy) <= PosRestSpeed &&
                Math.Abs(dr) <= RotRestDelta && Math.Abs(vr) <= RotRestSpeed &&
                Math.Abs(ds) <= ScaleRestDelta && Math.Abs(vs) <= ScaleRestSpeed)
            {
                X = TargetX;
                Y = TargetY;
                Rot = TargetRot;
                Scale = TargetScale;
                Vx = Vy = Vrot = Vscale = 0;
                Active = false;
                return false;
            }
            return true;
        }
    }
}
