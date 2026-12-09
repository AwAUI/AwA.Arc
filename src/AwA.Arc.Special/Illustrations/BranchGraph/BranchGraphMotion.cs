using System;

namespace AwA.Arc.Special;

/// <summary>Exact CSS / Avalonia <c>cubic-bezier(x1, y1, x2, y2)</c> spline easing solver.</summary>
internal readonly struct BranchGraphSpline
{
    private readonly double _x1;
    private readonly double _y1;
    private readonly double _x2;
    private readonly double _y2;

    public BranchGraphSpline(double x1, double y1, double x2, double y2)
    {
        _x1 = x1;
        _y1 = y1;
        _x2 = x2;
        _y2 = y2;
    }

    public double Ease(double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Newton-Raphson for t where SampleX(t) = x, falling back to bisection.
        double t = x;
        for (int i = 0; i < 8; i++)
        {
            double dx = SampleX(t) - x;
            if (Math.Abs(dx) < 1e-6)
            {
                return SampleY(t);
            }
            double slope = SampleDerivativeX(t);
            if (Math.Abs(slope) < 1e-6)
            {
                break;
            }
            t -= dx / slope;
        }

        double lo = 0.0;
        double hi = 1.0;
        t = Math.Clamp(t, 0.0, 1.0);
        for (int i = 0; i < 16; i++)
        {
            double sx = SampleX(t);
            if (Math.Abs(sx - x) < 1e-6)
            {
                break;
            }
            if (sx < x) lo = t;
            else hi = t;
            t = 0.5 * (lo + hi);
        }
        return SampleY(t);
    }

    private double SampleX(double t)
    {
        double ax = 3.0 * _x1 - 3.0 * _x2 + 1.0;
        double bx = 3.0 * _x2 - 6.0 * _x1;
        double cx = 3.0 * _x1;
        return ((ax * t + bx) * t + cx) * t;
    }

    private double SampleY(double t)
    {
        double ay = 3.0 * _y1 - 3.0 * _y2 + 1.0;
        double by = 3.0 * _y2 - 6.0 * _y1;
        double cy = 3.0 * _y1;
        return ((ay * t + by) * t + cy) * t;
    }

    private double SampleDerivativeX(double t)
    {
        double ax = 3.0 * _x1 - 3.0 * _x2 + 1.0;
        double bx = 3.0 * _x2 - 6.0 * _x1;
        double cx = 3.0 * _x1;
        return (3.0 * ax * t + 2.0 * bx) * t + cx;
    }
}

/// <summary>Where an item is drawn: its lane x, its row's top (0 = first row), the dot's scale and opacity, the row's opacity, and lift.</summary>
internal struct BranchGraphPose
{
    public double X;
    public double RowY;
    public double Scale;
    public double Opacity;
    public double RowOpacity;
    public double Lift;

    public static BranchGraphPose Hidden(double x, double rowY) => new()
    {
        X = x,
        RowY = rowY,
        Scale = 0.35,
        Opacity = 0.0,
        RowOpacity = 0.0,
        Lift = 0.0,
    };

    public static BranchGraphPose Shown(double x, double rowY) => new()
    {
        X = x,
        RowY = rowY,
        Scale = 1.0,
        Opacity = 1.0,
        RowOpacity = 1.0,
        Lift = 0.0,
    };

    public readonly bool IsShown => Opacity > 0.01 || RowOpacity > 0.01;
}

/// <summary>How an item moves in a transition.</summary>
internal enum BranchGraphTrackKind
{
    Static,
    Reflow,
    Fly,
    SquashIn,
    SquashOut,
    Appear,
    Disappear,
}

/// <summary>One item's movement in a transition (times in seconds from the transition's start).</summary>
internal struct BranchGraphTrack
{
    public BranchGraphTrackKind Kind;
    public BranchGraphPose From;
    public BranchGraphPose To;
    public double Start;
    public double Duration;
    public double Land;
    public double Ring;
    public double PointX;
    public double PointRowY;
}

/// <summary>One edge in a transition: its drawn fraction from the parent end, where it starts and where it goes.</summary>
internal struct BranchGraphEdgeTrack
{
    public BranchGraphEdgeSpec Spec;
    public double From;
    public bool Show;
    public double Start;
    public bool Sweep;
}

/// <summary>
/// Choreography of <see cref="BranchGraph"/> — 1:1 port of official Arc <c>BranchGraphMotion</c>.
/// </summary>
internal static class BranchGraphMotion
{
    public const double LiftSeconds = 0.13;
    public const double FlightDelay = 0.115;
    public const double FlightSeconds = 0.83;
    public const double SetDownSeconds = 0.13;
    public const double Stagger = 0.15;
    public const double FirstLift = 0.03;
    public const double LiftScale = 1.38;
    public const double LiftRowScale = 0.008;
    public const double RingSeconds = 0.6;
    public const double RingFrom = 5.0;
    public const double RingTo = 15.0;
    public const double RingOpacity = 0.5;
    public const double LandScale = 0.35;
    public const double LandTau = 0.075;
    public const double LandFade = 0.3;
    public const double LandSettle = 0.33;
    public const double DisappearSeconds = 0.25;
    public const double DisappearScale = 0.6;
    public const double RetractSeconds = 0.2;
    public const double RetractDelay = 0.03;
    public const double DrawSeconds = 0.3;
    public const double SquashFade = 0.25;
    public const double SquashScale = 0.55;
    public const double SquashAppear = 0.2;
    public const double HashFlashSeconds = 0.9;
    public const double HashAt = 0.9;
    public const double TagDelay = 0.35;
    public const double TagSeconds = 0.36;
    public const double StageSeconds = 0.5;
    public const double MergeAppear = 0.175;
    public const double AppearRingDelay = 0.22;
    public const double AppearEdgeDelay = 0.29;
    public const double AfterLand = 0.03;
    public const double ReflowStart = 0.04;
    public const double ReflowStartWithFlights = 0.12;

    public const double SweepSpeed = 520.0;
    public const double SweepStart = 0.1;
    public const double SweepLead = 0.025;

    public static readonly BranchGraphSpline Reflow = new(0.4, 0.0, 0.2, 1.0);
    public static readonly BranchGraphSpline FlightY = new(0.45, 0.0, 0.55, 1.0);
    public static readonly BranchGraphSpline Draw = new(0.45, 0.0, 0.55, 1.0);
    public static readonly BranchGraphSpline StageHeight = new(0.6, 0.0, 0.4, 1.0);
    public static readonly BranchGraphSpline Standard = new(0.22, 1.0, 0.36, 1.0);
    public static readonly BranchGraphSpline Exit = new(0.7, 0.0, 0.84, 0.0);

    public static double Clamp01(double v) => v < 0.0 ? 0.0 : v > 1.0 ? 1.0 : double.IsNaN(v) ? 1.0 : v;

    public static double Lerp(double a, double b, double t) => a + (b - a) * t;

    public static double InOutCubic(double t) => t < 0.5 ? 4.0 * t * t * t : 1.0 - Math.Pow(-2.0 * t + 2.0, 3.0) / 2.0;

    public static double InOutSine(double t) => -(Math.Cos(Math.PI * t) - 1.0) / 2.0;

    public static double OutExpo(double t) => t >= 1.0 ? 1.0 : 1.0 - Math.Pow(2.0, -10.0 * t);

    public static double LandScaleAt(double seconds) =>
        seconds <= 0.0 ? LandScale : LandScale + (1.0 - LandScale) * (1.0 - Math.Exp(-seconds / LandTau));

    public static BranchGraphPose Evaluate(in BranchGraphTrack track, double t)
    {
        var src = track.From;
        var dst = track.To;
        switch (track.Kind)
        {
            case BranchGraphTrackKind.Static:
                return dst;
            case BranchGraphTrackKind.Reflow:
            {
                double p = Reflow.Ease(Clamp01((t - track.Start) / track.Duration));
                double settle = Clamp01(t / LiftSeconds);
                return new BranchGraphPose
                {
                    X = Lerp(src.X, dst.X, p),
                    RowY = Lerp(src.RowY, dst.RowY, p),
                    Scale = Lerp(src.Scale, dst.Scale, Clamp01(t / LandSettle)),
                    Opacity = Lerp(src.Opacity, dst.Opacity, Clamp01(t / LandFade)),
                    RowOpacity = Lerp(src.RowOpacity, dst.RowOpacity, Clamp01(t / LandFade)),
                    Lift = src.Lift * (1.0 - InOutSine(settle)),
                };
            }
            case BranchGraphTrackKind.Appear:
            {
                double s = t - track.Start;
                if (s <= 0.0)
                {
                    var waiting = src;
                    waiting.X = dst.X;
                    waiting.RowY = dst.RowY;
                    waiting.Lift = 0.0;
                    return waiting;
                }
                double fade = Clamp01(s / LandFade);
                return new BranchGraphPose
                {
                    X = dst.X,
                    RowY = dst.RowY,
                    Scale = Math.Max(src.Opacity > 0.01 ? src.Scale : 0.0, LandScaleAt(s)),
                    Opacity = Math.Max(src.Opacity, fade),
                    RowOpacity = Math.Max(src.RowOpacity, fade),
                    Lift = 0.0,
                };
            }
            case BranchGraphTrackKind.Disappear:
            {
                double p = Clamp01((t - track.Start) / DisappearSeconds);
                return new BranchGraphPose
                {
                    X = src.X,
                    RowY = src.RowY,
                    Scale = src.Scale * (1.0 - (1.0 - DisappearScale) * p),
                    Opacity = src.Opacity * (1.0 - p),
                    RowOpacity = src.RowOpacity * (1.0 - p),
                    Lift = src.Lift * (1.0 - p),
                };
            }
            default:
                return EvaluateFlight(track, t);
        }
    }

    private static BranchGraphPose EvaluateFlight(in BranchGraphTrack track, double t)
    {
        var src = track.From;
        var dst = track.To;
        double lift0 = track.Start;
        bool squashOut = track.Kind == BranchGraphTrackKind.SquashOut;
        bool squashIn = track.Kind == BranchGraphTrackKind.SquashIn;
        double flight0 = track.Land - FlightSeconds;
        double startX = squashOut ? track.PointX : src.X;
        double startY = squashOut ? track.PointRowY : src.RowY;
        double endX = squashIn ? track.PointX : dst.X;
        double endY = squashIn ? track.PointRowY : dst.RowY;
        double lift;
        double scale;
        double opacity;
        double rowOpacity;
        if (squashOut)
        {
            double a = Clamp01((t - lift0) / SquashAppear);
            lift = t < lift0 ? 0.0 : 1.0;
            scale = SquashScale + (LiftScale - SquashScale) * a;
            opacity = a;
            rowOpacity = a;
        }
        else
        {
            double l = InOutSine(Clamp01((t - lift0) / LiftSeconds));
            lift = src.Lift + (1.0 - src.Lift) * l;
            scale = Lerp(src.Scale, LiftScale, l);
            opacity = Lerp(src.Opacity, 1.0, l);
            rowOpacity = Lerp(src.RowOpacity, 1.0, l);
        }

        double p = Clamp01((t - flight0) / FlightSeconds);
        double x = Lerp(startX, endX, InOutCubic(p));
        double y = Lerp(startY, endY, FlightY.Ease(p));

        if (squashIn)
        {
            double f = Clamp01((t - (track.Land - SquashFade)) / SquashFade);
            if (f > 0.0)
            {
                scale = LiftScale - (LiftScale - SquashScale) * f;
                opacity *= 1.0 - f;
                rowOpacity *= 1.0 - f;
            }
        }
        else if (t >= track.Land)
        {
            double d = InOutSine(Clamp01((t - track.Land) / SetDownSeconds));
            lift = 1.0 - d;
            scale = LiftScale - (LiftScale - 1.0) * d;
            opacity = 1.0;
            rowOpacity = 1.0;
        }

        return new BranchGraphPose
        {
            X = x,
            RowY = y,
            Scale = scale,
            Opacity = opacity,
            RowOpacity = rowOpacity,
            Lift = lift,
        };
    }

    public static double EndOf(in BranchGraphTrack track) => track.Kind switch
    {
        BranchGraphTrackKind.Static => 0.0,
        BranchGraphTrackKind.Reflow => Math.Max(track.Start + track.Duration, LandSettle),
        BranchGraphTrackKind.Appear => track.Start + LandSettle,
        BranchGraphTrackKind.Disappear => track.Start + DisappearSeconds,
        BranchGraphTrackKind.SquashIn => track.Land,
        _ => track.Land + SetDownSeconds,
    };

    public static double EvaluateEdge(in BranchGraphEdgeTrack edge, double t)
    {
        if (edge.Show)
        {
            if (edge.From >= 1.0)
            {
                return 1.0;
            }
            return edge.From + (1.0 - edge.From) * Draw.Ease(Clamp01((t - edge.Start) / DrawSeconds));
        }
        return edge.From * (1.0 - InOutSine(Clamp01((t - edge.Start) / RetractSeconds)));
    }

    public static double EdgeEnd(in BranchGraphEdgeTrack edge) => edge.Show
        ? (edge.From >= 1.0 ? 0.0 : edge.Start + DrawSeconds)
        : edge.Start + RetractSeconds;

    public static (double Radius, double Opacity) RingAt(double seconds)
    {
        if (seconds < 0.0 || seconds >= RingSeconds || double.IsNaN(seconds))
        {
            return (RingFrom, 0.0);
        }
        double p = seconds / RingSeconds;
        return (RingFrom + (RingTo - RingFrom) * OutExpo(p), RingOpacity * (1.0 - p));
    }
}
