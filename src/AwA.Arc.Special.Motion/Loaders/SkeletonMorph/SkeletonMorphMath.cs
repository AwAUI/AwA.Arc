using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Pure measured rules of <see cref="SkeletonMorph"/> and <see cref="MorphBlock"/>
/// (1:1 port of official <c>TKCode.Arc</c> <c>SkeletonMorphMath</c>, <c>SkeletonMorphToken</c>, and <c>MorphBlockToken</c>):
/// synchronized breathing pulse, skeleton box sizing, text bar layout, shape radii, stagger timing, blur steps,
/// and cubic-bezier curves.
/// </summary>
public static class SkeletonMorphMath
{
    /// <summary>One half of the breathing pulse (1 -> 0.55), 1.4 s; alternating so a full breath is 2.8 s.</summary>
    public const double PulseHalfPeriod = 1.4;

    /// <summary>Default low point of the skeleton pulse (official <c>SkeletonMorphToken.PulseMinOpacity</c>).</summary>
    public const double DefaultPulseMinOpacity = 0.55;

    /// <summary>Default padding inside a <c>card</c> region in pixels (official <c>SkeletonMorphToken.CardPadding</c>).</summary>
    public const double CardPadding = 20.0;

    /// <summary>Tallest text bar in pixels (official <c>MorphBlockToken.LineBarMaxHeight</c>: 12 in 18 and 20 px lines).</summary>
    public const double DefaultBarMaxHeight = 12.0;

    /// <summary>How much shorter than its line box a text bar is (official <c>MorphBlockToken.LineBarInset</c>: 6).</summary>
    public const double DefaultBarInset = 6.0;

    /// <summary>Width fraction of the last bar of a multi-line text skeleton (official <c>MorphBlockToken.LastLineRatio</c>: 0.62).</summary>
    public const double DefaultLastLineRatio = 0.62;

    /// <summary>Default blur radius in pixels that content sharpens out of (official <c>MorphBlockToken.RevealBlur</c>: 4).</summary>
    public const double DefaultRevealBlur = 4.0;

    /// <summary>Blur radii below this threshold are dropped (invisible, and each blur allocates an offscreen layer).</summary>
    public const double BlurCutoff = 0.3;

    /// <summary>Default stagger between blocks resolving in reading order (40 ms).</summary>
    public static readonly TimeSpan DefaultStagger = TimeSpan.FromMilliseconds(40);

    /// <summary>Content fades in and sharpens out of a 4 px blur over 330 ms on the Standard curve.</summary>
    public static readonly TimeSpan RevealDuration = TimeSpan.FromMilliseconds(330);

    /// <summary>Placeholder fades out over 380 ms on the Standard curve.</summary>
    public static readonly TimeSpan FadeDuration = TimeSpan.FromMilliseconds(380);

    /// <summary>Placeholder holds full opacity for 50 ms after its content mounts before starting to fade.</summary>
    public static readonly TimeSpan FadeDelay = TimeSpan.FromMilliseconds(50);

    /// <summary>Reduced motion: placeholder and content crossfade together in 120 ms.</summary>
    public static readonly TimeSpan ReducedCrossfade = TimeSpan.FromMilliseconds(120);

    /// <summary>Evaluates Arc's Standard cubic-bezier (0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double t) => EvalCubicBezier(0.22, 1.0, 0.36, 1.0, t);

    /// <summary>Evaluates Arc's InOut cubic-bezier (0.65, 0, 0.35, 1).</summary>
    public static double EaseInOut(double t) => EvalCubicBezier(0.65, 0.0, 0.35, 1.0, t);

    /// <summary>Evaluates the reduced-motion placeholder fade curve: CSS ease-out (0, 0, 0.58, 1).</summary>
    public static double EaseReducedFade(double t) => EvalCubicBezier(0.0, 0.0, 0.58, 1.0, t);

    /// <summary>
    /// Synchronized skeleton opacity <paramref name="seconds"/> after loading started:
    /// 1 -> <paramref name="minimum"/> over one half period on InOut (0.65, 0, 0.35, 1), then back, alternating forever.
    /// </summary>
    public static double Pulse(double seconds, double minimum = DefaultPulseMinOpacity, double halfPeriod = PulseHalfPeriod)
    {
        if (seconds <= 0.0 || halfPeriod <= 0.0)
        {
            return 1.0;
        }

        double phase = seconds / halfPeriod;
        double iteration = Math.Floor(phase);
        double local = phase - iteration;
        double progress = ((long)iteration & 1L) == 0 ? local : 1.0 - local;
        return 1.0 + (minimum - 1.0) * EaseInOut(progress);
    }

    /// <summary>
    /// Computes the skeleton box of a block:
    /// <paramref name="width"/> (NaN fills <paramref name="availableWidth"/> times <paramref name="widthRatio"/>;
    /// an unbounded width fills nothing) by <paramref name="height"/> (NaN: <paramref name="lines"/> x
    /// <paramref name="lineHeight"/> for a text skeleton, the width for a circle with a set width, otherwise 12).
    /// </summary>
    public static Size SkeletonSize(
        double width,
        double widthRatio,
        double height,
        int lines,
        double lineHeight,
        bool isCircle,
        double availableWidth)
    {
        double w;
        if (double.IsNaN(width))
        {
            w = double.IsInfinity(availableWidth) || double.IsNaN(availableWidth)
                ? 0.0
                : Math.Max(0.0, availableWidth) * Math.Clamp(widthRatio, 0.0, 1.0);
        }
        else
        {
            w = Math.Max(0.0, width);
        }

        double h;
        if (!double.IsNaN(height))
        {
            h = Math.Max(0.0, height);
        }
        else if (lines > 0)
        {
            h = lines * Math.Max(0.0, lineHeight);
        }
        else if (isCircle && !double.IsNaN(width))
        {
            h = w;
        }
        else
        {
            h = 12.0;
        }

        return new Size((float)w, (float)h);
    }

    /// <summary>
    /// Height of the bar drawn inside a text line box: <paramref name="lineHeight"/> - <paramref name="inset"/>,
    /// capped at <paramref name="maxHeight"/> (12 in 18/20 px lines, 10 in 16 px lines).
    /// </summary>
    public static double BarHeight(double lineHeight, double maxHeight = DefaultBarMaxHeight, double inset = DefaultBarInset)
        => Math.Max(0.0, Math.Min(maxHeight, lineHeight - inset));

    /// <summary>
    /// Geometry of bar <paramref name="index"/> in a multi-line text skeleton: centered vertically in its line box;
    /// the last of several lines uses <paramref name="lastLineRatio"/> of <paramref name="boxWidth"/>.
    /// </summary>
    public static Rect Bar(
        int index,
        int lines,
        double boxWidth,
        double lineHeight,
        double barHeight,
        double lastLineRatio = DefaultLastLineRatio)
    {
        double width = lines > 1 && index == lines - 1 ? boxWidth * lastLineRatio : boxWidth;
        double top = index * lineHeight + (lineHeight - barHeight) / 2.0;
        return new Rect(0f, (float)top, (float)Math.Max(0.0, width), (float)Math.Max(0.0, barHeight));
    }

    /// <summary>Corner radius of a shape skeleton: half the short side for a circle, clamped to it otherwise.</summary>
    public static double ShapeRadius(Size box, double radius, bool isCircle)
    {
        double half = Math.Min(box.Width, box.Height) * 0.5;
        return isCircle ? half : Math.Clamp(radius, 0.0, half);
    }

    /// <summary>
    /// Delay before block <paramref name="index"/> (reading order) mounts its content:
    /// <c>index * stagger</c> at Full motion, zero otherwise.
    /// </summary>
    public static TimeSpan StaggerDelay(int index, TimeSpan stagger, ArcMotionLevel level)
        => level == ArcMotionLevel.Full && stagger > TimeSpan.Zero
            ? TimeSpan.FromTicks(stagger.Ticks * Math.Max(0, index))
            : TimeSpan.Zero;

    /// <summary>Blur radius on resolving content: <c>maxBlur * (1 - clamp(reveal, 0, 1))</c>.</summary>
    public static double RevealBlur(double reveal, double maxBlur = DefaultRevealBlur)
        => maxBlur * (1.0 - Math.Clamp(reveal, 0.0, 1.0));

    /// <summary>Quantized blur actually drawn: 0.5 px steps, 0 below <see cref="BlurCutoff"/> (0.3 px).</summary>
    public static double BlurStep(double radius)
    {
        if (!(radius >= BlurCutoff))
        {
            return 0.0;
        }
        return Math.Max(0.5, Math.Round(radius * 2.0, MidpointRounding.AwayFromZero) / 2.0);
    }

    /// <summary>Evaluates a 1D CSS cubic-bezier(x1, y1, x2, y2) curve at input <paramref name="x"/> in [0, 1].</summary>
    internal static double EvalCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double cx = 3.0 * x1;
        double bx = 3.0 * (x2 - x1) - cx;
        double ax = 1.0 - cx - bx;

        double cy = 3.0 * y1;
        double by = 3.0 * (y2 - y1) - cy;
        double ay = 1.0 - cy - by;

        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double xt = ((ax * t + bx) * t + cx) * t - x;
            if (Math.Abs(xt) < 1e-7)
            {
                break;
            }
            double dxt = (3.0 * ax * t + 2.0 * bx) * t + cx;
            if (Math.Abs(dxt) < 1e-6)
            {
                break;
            }
            t -= xt / dxt;
        }

        if (t < 0.0 || t > 1.0 || Math.Abs((((ax * t + bx) * t + cx) * t) - x) > 1e-6)
        {
            double lo = 0.0;
            double hi = 1.0;
            t = x;
            for (int i = 0; i < 20; i++)
            {
                double xt = ((ax * t + bx) * t + cx) * t;
                if (Math.Abs(xt - x) < 1e-7)
                {
                    break;
                }
                if (xt < x) lo = t;
                else hi = t;
                t = 0.5 * (lo + hi);
            }
        }

        return ((ay * t + by) * t + cy) * t;
    }
}
