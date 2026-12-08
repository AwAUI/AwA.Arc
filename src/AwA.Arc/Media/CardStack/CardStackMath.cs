using System;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;

namespace AwA.Arc;

/// <summary>
/// Pure math constants, release rules, exit geometry, easings, and velocity tracking for <see cref="CardStack"/>.
/// 1:1 port of <c>TKCode.Arc/Media/CardStack/CardStackMath.cs</c> and <c>VelocityTracker.cs</c>.
/// </summary>
public static class CardStackMath
{
    /// <summary>Cards realized in the stack. The last one waits invisibly one step behind and fades in as it rises.</summary>
    public const int Visible = 4;

    /// <summary>How far each card behind peeks out below the one in front (px).</summary>
    public const double Peek = 12.0;

    /// <summary>Scale reduction per depth step (0.05 = 5% smaller per layer behind).</summary>
    public const double Shrink = 0.05;

    /// <summary>How far the cards behind rise while the top card is dragged away, in stack steps.</summary>
    public const double Lift = 0.4;

    /// <summary>Drag distance (px) at which the cards behind have fully risen.</summary>
    public const double LiftDistance = 160.0;

    /// <summary>Degrees of rotation per pixel of horizontal travel.</summary>
    public const double Rotate = 0.065;

    /// <summary>A release faster than this (px/s) throws the card even when it has only moved a little.</summary>
    public const double Flick = 500.0;

    /// <summary>Vertical travel is not a decision: past this free zone (px) it resists like a rubber band.</summary>
    public const double FreeY = 48.0;

    /// <summary>Asymptotic vertical rubber-band stretch limit (px) beyond <see cref="FreeY"/>.</summary>
    public const double StretchY = 140.0;

    /// <summary>Default horizontal flick velocity (px/s) for button or key decisions.</summary>
    public const double DefaultFlingX = 900.0;

    /// <summary>Default vertical flick velocity (px/s) for button or key decisions.</summary>
    public const double DefaultFlingY = -120.0;

    /// <summary>Minimum pointer movement (px) before a press locks into a drag gesture.</summary>
    public const double DragThreshold = 3.0;

    /// <summary>Deadband in depth slots below which intermediate drag lift retargets are skipped.</summary>
    public const double LiftRetargetEpsilon = 0.005;

    /// <summary>Stagger delay (seconds) between cards dealing back on Reset (deepest first).</summary>
    public const double ResetStaggerSeconds = 0.06;

    // Layout tokens (from CardStackToken.cs)
    public const double CardHeight = 304.0;
    public const double CompactCardHeight = 280.0;
    public const double StageHeight = 328.0;
    public const double CompactStageHeight = 304.0;
    public const double StageMaxWidth = 320.0;
    public const double CompactBreakpoint = 416.0; // 26rem
    public const double NarrowBreakpoint = 360.0;  // 22.5rem

    /// <summary>Spring driving thrown card flight: visualDuration 0.5, bounce 0.</summary>
    public static readonly SpringSpec ThrowSpring = SpringSpec.FromVisual(0.5, 0.0);

    /// <summary>Applies vertical rubber-band resistance past <see cref="FreeY"/>.</summary>
    public static double ResistY(double raw)
    {
        double distance = Math.Abs(raw);
        return distance <= FreeY ? raw : Math.CopySign(FreeY + RubberBand.Apply(distance - FreeY, StretchY), raw);
    }

    /// <summary>Inverts <see cref="ResistY"/> so catching a vertically displaced card mid-flight never jumps.</summary>
    public static double UnresistY(double shown)
    {
        double distance = Math.Abs(shown);
        if (distance <= FreeY)
        {
            return shown;
        }
        double stretch = Math.Min(distance - FreeY, StretchY - 1.0);
        return Math.CopySign(FreeY + RubberBand.Invert(stretch, StretchY), shown);
    }

    /// <summary>How far the stack behind has risen [0..1] for a top card at (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public static double LiftFor(double x, double y)
        => Math.Clamp(Math.Sqrt(x * x + (y * 0.5) * (y * 0.5)) / LiftDistance, 0.0, 1.0);

    /// <summary>Opacity of a card at <paramref name="depth"/>: 1 up to depth 2, 0 at depth 3.</summary>
    public static double Presence(double depth) => Math.Clamp(Visible - 1 - depth, 0.0, 1.0);

    /// <summary>Darkening factor of a card at <paramref name="depth"/>: 0 at top, 1 at depth 2+.</summary>
    public static double Shade(double depth) => Math.Clamp(depth / 2.0, 0.0, 1.0);

    /// <summary>Opacity of the right ("Keep") stamp: fades in between 16 and 96px of rightward travel.</summary>
    public static double KeepStamp(double x) => Math.Clamp((x - 16.0) / 80.0, 0.0, 1.0);

    /// <summary>Opacity of the left ("Pass") stamp: fades in between -16 and -96px of leftward travel.</summary>
    public static double PassStamp(double x) => Math.Clamp((-16.0 - x) / 80.0, 0.0, 1.0);

    /// <summary>Rotation angle in degrees for a card at horizontal offset <paramref name="x"/> and grab-point <paramref name="tilt"/> (+1 top half, -1 bottom half).</summary>
    public static double RotationDegrees(double x, double tilt) => x * Rotate * tilt;

    /// <summary>
    /// Whether a release decides the card: a flick in the direction of travel, or a drag far enough (35% of card width,
    /// capped at 140px) that is not being flung back. Returns -1 (left), +1 (right), or 0 (snap back).
    /// </summary>
    public static int ReleaseDirection(double offsetX, double offsetY, double velocityX, double velocityY, double width)
    {
        _ = offsetY;
        _ = velocityY;
        int direction = Math.Sign(offsetX);
        if (direction == 0)
        {
            return 0;
        }
        bool flick = Math.Abs(velocityX) > Flick && Math.Sign(velocityX) == direction && Math.Abs(offsetX) > 12.0;
        bool far = Math.Abs(offsetX) > Math.Min(width * 0.35, 140.0) &&
                   !(Math.Sign(velocityX) == -direction && Math.Abs(velocityX) > 300.0);
        return flick || far ? direction : 0;
    }

    /// <summary>
    /// Computes the off-screen exit point for a thrown card: follows the flick when heading in the chosen direction,
    /// otherwise the drag vector, otherwise straight out with a gentle upward arc; never steeper than ~63 deg;
    /// 1.6 card widths from current position.
    /// </summary>
    public static (double X, double Y) ExitFor(
        double currentX,
        double currentY,
        double velocityX,
        double velocityY,
        int direction,
        double width)
    {
        double speed = Math.Sqrt(velocityX * velocityX + velocityY * velocityY);
        double ux = velocityX;
        double uy = velocityY;
        if (speed < 200.0 || Math.Sign(ux) != direction)
        {
            bool dragged = Math.Abs(currentX) > 8.0;
            ux = dragged ? currentX : direction;
            uy = dragged ? currentY * 0.5 : -0.12;
        }
        double length = Math.Sqrt(ux * ux + uy * uy);
        if (length <= 1e-12)
        {
            length = 1.0;
        }
        ux /= length;
        uy /= length;
        if (Math.Abs(ux) < 0.45)
        {
            ux = direction * 0.45;
            uy = (uy == 0.0 ? -1.0 : Math.Sign(uy)) * Math.Sqrt(1.0 - 0.45 * 0.45);
        }
        double reach = width * 1.6;
        return (currentX + ux * reach, currentY + uy * reach);
    }

    /// <summary>Evaluates Arc's Enter cubic-bezier (0.16, 1, 0.3, 1).</summary>
    public static double EaseEnter(double t) => EvalCubicBezier(0.16, 1.0, 0.3, 1.0, t);

    /// <summary>Evaluates Arc's Standard cubic-bezier (0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double t) => EvalCubicBezier(0.22, 1.0, 0.36, 1.0, t);

    private static double EvalCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Newton-Raphson with bisection fallback to solve B_x(u) = x
        double u = x;
        double lo = 0.0;
        double hi = 1.0;
        for (int i = 0; i < 8; i++)
        {
            double bx = SampleBezier(x1, x2, u);
            double err = bx - x;
            if (Math.Abs(err) < 1e-6) break;
            if (err < 0.0) lo = u; else hi = u;
            double d = SampleBezierDerivative(x1, x2, u);
            if (Math.Abs(d) > 1e-6)
            {
                double next = u - err / d;
                u = next > lo && next < hi ? next : 0.5 * (lo + hi);
            }
            else
            {
                u = 0.5 * (lo + hi);
            }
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
}

/// <summary>
/// Allocation-free ring-buffer velocity estimator (1:1 port of <c>TKCode.Arc.Gestures.VelocityTracker</c>).
/// Computes recency-weighted least-squares velocity over an 80ms window with a 60ms staleness cutoff.
/// </summary>
internal sealed class CardStackVelocityTracker
{
    private const int Capacity = 24;

    private readonly double[] _t = new double[Capacity];
    private readonly double[] _x = new double[Capacity];
    private readonly double[] _y = new double[Capacity];
    private readonly double _windowSec;
    private readonly double _staleSec;
    private int _head;
    private int _count;

    public CardStackVelocityTracker(double windowMs = 80.0, double staleAfterMs = 60.0)
    {
        _windowSec = windowMs / 1000.0;
        _staleSec = staleAfterMs / 1000.0;
    }

    public void Reset()
    {
        _head = 0;
        _count = 0;
    }

    public void AddSample(double x, double y, double timeSec)
    {
        if (_count > 0)
        {
            int last = (_head - 1 + Capacity) % Capacity;
            if (timeSec < _t[last])
            {
                Reset();
            }
            else if (Math.Abs(timeSec - _t[last]) < 1e-9)
            {
                _x[last] = x;
                _y[last] = y;
                return;
            }
        }

        _t[_head] = timeSec;
        _x[_head] = x;
        _y[_head] = y;
        _head = (_head + 1) % Capacity;
        if (_count < Capacity)
        {
            _count++;
        }
    }

    public (double Vx, double Vy) GetVelocity(double nowSec)
    {
        if (_count < 2)
        {
            return (0.0, 0.0);
        }

        int newest = (_head - 1 + Capacity) % Capacity;
        double tNewest = _t[newest];
        if (nowSec - tNewest > _staleSec)
        {
            return (0.0, 0.0);
        }

        double sw = 0, st = 0, sx = 0, sy = 0, stt = 0, stx = 0, sty = 0;
        int used = 0;
        for (int i = 0; i < _count; i++)
        {
            int index = (newest - i + Capacity) % Capacity;
            double age = tNewest - _t[index];
            if (age > _windowSec)
            {
                break;
            }
            double w = 2.0 - age / _windowSec;
            double t = -age;
            sw += w;
            st += w * t;
            sx += w * _x[index];
            sy += w * _y[index];
            stt += w * t * t;
            stx += w * t * _x[index];
            sty += w * t * _y[index];
            used++;
        }

        if (used < 2)
        {
            return (0.0, 0.0);
        }

        double denom = sw * stt - st * st;
        if (denom <= 1e-12)
        {
            return (0.0, 0.0);
        }

        return ((sw * stx - st * sx) / denom, (sw * sty - st * sy) / denom);
    }
}
