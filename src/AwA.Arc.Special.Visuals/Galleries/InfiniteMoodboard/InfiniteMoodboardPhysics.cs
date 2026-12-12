using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Frame-rate-independent momentum, glide, depth-trail, velocity-tilt, spring expansion morph, and pull-down-to-dismiss
/// physics for <see cref="InfiniteMoodboard"/> (1:1 port of <c>TKCode.Arc.InfiniteMoodboard.Motion.cs</c>).
/// </summary>
internal static class InfiniteMoodboardPhysics
{
    public const double StopSpeedThreshold = 8.0;
    public const double MaxFlingSpeed = 4200.0;
    public const double MaxTrailPx = 42.0;
    public const double MaxTiltRadians = 2.4 * Math.PI / 180.0;
    public const double DismissDragThreshold = 88.0;
    public const double DismissFlickVelocity = 480.0;
    public const double ReducedFadeSeconds = 0.16;

    /// <summary>Spring that grows a photo out of its canvas tile to fill the frame.</summary>
    public static readonly SpringSpec OpenSpring = SpringSpec.FromVisual(0.44, 0.04);

    /// <summary>Critically damped spring that returns the expanded photo cleanly into its live tile slot.</summary>
    public static readonly SpringSpec CloseSpring = SpringSpec.FromVisual(0.38, 0.0);

    /// <summary>Spring that snaps an un-dismissed pull-down drag back to rest.</summary>
    public static readonly SpringSpec PullBackSpring = SpringSpec.FromVisual(0.28, 0.06);

    /// <summary>Euclidean length of a 2D vector.</summary>
    public static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);

    /// <summary>Smooth saturating trail vector driven by camera velocity (max 42 px).</summary>
    public static Point ComputeTrailTarget(Point velocity)
    {
        double speed = Hypot(velocity.X, velocity.Y);
        if (speed <= 1e-3)
        {
            return Point.Zero;
        }
        double magnitude = MaxTrailPx * (1.0 - Math.Exp(-speed / 1200.0));
        double scale = magnitude / speed;
        return new Point((float)(velocity.X * scale), (float)(velocity.Y * scale));
    }

    /// <summary>Rubber-band resistance curve for pulling upward past zero on the expanded photo.</summary>
    public static double RubberBand(double offset, double limit)
    {
        if (limit <= 0.0)
        {
            return 0.0;
        }
        double abs = Math.Abs(offset);
        double damped = (abs * limit) / (abs + limit);
        return offset < 0.0 ? -damped : damped;
    }

    /// <summary>Scales <paramref name="rect"/> uniformly around its center point.</summary>
    public static Rect ScaleAroundCenter(Rect rect, double scale)
    {
        float w = (float)Math.Max(1.0, rect.Width * scale);
        float h = (float)Math.Max(1.0, rect.Height * scale);
        float cx = rect.X + rect.Width * 0.5f;
        float cy = rect.Y + rect.Height * 0.5f;
        return new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h);
    }

    /// <summary>Linearly interpolates two rectangles (supporting spring overshoot when <paramref name="t"/> &gt; 1).</summary>
    public static Rect LerpRect(Rect from, Rect to, double t)
    {
        double w = Math.Max(1.0, from.Width + (to.Width - from.Width) * t);
        double h = Math.Max(1.0, from.Height + (to.Height - from.Height) * t);
        double x = from.X + (to.X - from.X) * t;
        double y = from.Y + (to.Y - from.Y) * t;
        return new Rect((float)x, (float)y, (float)w, (float)h);
    }

    /// <summary>Cubic ease-out curve for reduced-motion crossfade.</summary>
    public static double EaseStandard(double t)
    {
        double u = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - u;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>
    /// Sliding-window pointer velocity estimator matching <c>TKCode.Arc.Gestures.VelocityTracker(90ms, 60ms)</c>.
    /// </summary>
    internal sealed class VelocityWindow
    {
        private const int Capacity = 16;
        private const double WindowMs = 90.0;
        private const double StaleAfterMs = 60.0;

        private readonly (Point Pos, double TimeMs)[] _samples = new (Point, double)[Capacity];
        private int _count;
        private int _head;

        public void Reset()
        {
            _count = 0;
            _head = 0;
        }

        public void AddSample(Point pos, double timeMs)
        {
            _samples[_head] = (pos, timeMs);
            _head = (_head + 1) % Capacity;
            if (_count < Capacity)
            {
                _count++;
            }
        }

        public Point GetVelocity(double nowMs)
        {
            if (_count < 2)
            {
                return Point.Zero;
            }

            int newestIdx = (_head - 1 + Capacity) % Capacity;
            var newest = _samples[newestIdx];
            if (nowMs - newest.TimeMs > StaleAfterMs)
            {
                return Point.Zero;
            }

            var oldest = newest;
            for (int i = 1; i < _count; i++)
            {
                int idx = (newestIdx - i + Capacity) % Capacity;
                var candidate = _samples[idx];
                if (newest.TimeMs - candidate.TimeMs > WindowMs)
                {
                    break;
                }
                oldest = candidate;
            }

            double dtMs = newest.TimeMs - oldest.TimeMs;
            if (dtMs < 1.0)
            {
                return Point.Zero;
            }

            double dtSec = dtMs / 1000.0;
            return new Point(
                (float)((newest.Pos.X - oldest.Pos.X) / dtSec),
                (float)((newest.Pos.Y - oldest.Pos.Y) / dtSec));
        }
    }
}
