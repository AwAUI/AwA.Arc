using System;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;

namespace AwA.Arc.Special;

/// <summary>
/// Geometry, motion, and gesture constants of <see cref="LiquidTabBar"/>, plus pure model functions for fractional
/// lens-edge interpolation, pointer-to-index mapping, rubber-band edge resistance, and label opacity curves.
/// </summary>
internal static class LiquidTabBarMetrics
{
    /// <summary>Height of the pill track (px).</summary>
    public const double TrackHeight = 48.0;

    /// <summary>Space between the track's outer edge and the tabs (px).</summary>
    public const double TrackPadding = 4.0;

    /// <summary>Height of each tab and of the resting lens (px).</summary>
    public const double ItemHeight = 40.0;

    /// <summary>Gap between neighbouring tabs (px).</summary>
    public const double ItemSpacing = 2.0;

    /// <summary>Width of a closed glyph-only tab (px).</summary>
    public const double SlotWidth = 44.0;

    /// <summary>Rendered size of a tab's 24x24 Lucide glyph (px).</summary>
    public const double GlyphSize = 20.0;

    /// <summary>Distance from a tab's left edge to its glyph (px).</summary>
    public const double GlyphInset = 12.0;

    /// <summary>Distance from a tab's left edge to its label (GlyphInset + GlyphSize + 8).</summary>
    public const double LabelOffset = 40.0;

    /// <summary>Trailing padding after an open label (px).</summary>
    public const double LabelTrailing = 14.0;

    /// <summary>Horizontal padding on both sides of a text-only tab (no glyph).</summary>
    public const double TextPadding = 14.0;

    /// <summary>Additional right shift for labels on tabs that carry a badge (px).</summary>
    public const double BadgeLabelShift = 6.0;

    /// <summary>Horizontal slide-in offset of a closed tab's label (px).</summary>
    public const double LabelSlide = 4.0;

    /// <summary>Openness threshold at which an arriving label begins to fade in (0.9 -> 1.0).</summary>
    public const double LabelRevealFrom = 0.9;

    /// <summary>Badge pill height (px).</summary>
    public const double BadgeHeight = 16.0;

    /// <summary>Minimum badge pill width (px).</summary>
    public const double BadgeMinWidth = 16.0;

    /// <summary>Horizontal padding inside the badge pill on each side (px).</summary>
    public const double BadgePadding = 5.0;

    /// <summary>Badge X offset relative to the glyph's left edge (px).</summary>
    public const double BadgeOffsetX = 13.0;

    /// <summary>Badge Y offset relative to the glyph's top edge (px).</summary>
    public const double BadgeOffsetY = -5.0;

    /// <summary>Cutout ring thickness around a badge in the surface color behind it (px).</summary>
    public const double BadgeRing = 2.0;

    /// <summary>Font size of the badge digits (px).</summary>
    public const float BadgeFontSize = 11f;

    /// <summary>Font size of the tab labels (TypeSM, px).</summary>
    public const float LabelFontSize = 14f;

    /// <summary>Letter spacing of the tab labels (-0.01em).</summary>
    public const float LabelLetterSpacing = -0.01f * LabelFontSize;

    /// <summary>How far the lens insets on every side while held down (px).</summary>
    public const double PressInset = 2.0;

    /// <summary>How far, in fractional tabs, the lens edge leans toward a hovered tab's side.</summary>
    public const double Lean = 0.14;

    /// <summary>Horizontal travel distance required before a press on the selected tab begins dragging (px).</summary>
    public const double DragThreshold = 9.0;

    /// <summary>How long a release coasts at its velocity when projecting the landing tab (seconds).</summary>
    public const double FlickHorizonSeconds = 0.16;

    /// <summary>A release at least this fast (px/s) never lands back on the drag-origin tab if another tab exists in that direction.</summary>
    public const double FlickVelocity = 200.0;

    /// <summary>Rubber-band resistance dimension past either end, as a fraction of the end tab's pitch.</summary>
    public const double Resistance = 0.45;

    /// <summary>Duration of a departing label's linear fade-out (seconds).</summary>
    public const double LabelFadeOutSeconds = 0.050;

    /// <summary>Duration of mouse-hover foreground color transition (seconds).</summary>
    public const double HoverColorSeconds = 0.160;

    /// <summary>Lens slide, tab open/close, press release, and post-drag landing spring.</summary>
    public static readonly SpringSpec Slide = SpringSpec.FromVisual(0.42, 0.0);

    /// <summary>Lens leaning toward a hovered tab and returning.</summary>
    public static readonly SpringSpec LeanMotion = SpringSpec.FromVisual(0.27, 0.0);

    /// <summary>Lens drawing inward when pressed.</summary>
    public static readonly SpringSpec Press = SpringSpec.FromVisual(0.20, 0.0);

    /// <summary>During drag: the lens edge on the side the pointer moves toward.</summary>
    public static readonly SpringSpec DragLead = SpringSpec.FromVisual(0.08, 0.0);

    /// <summary>During drag: the lens edge trailing behind the pointer.</summary>
    public static readonly SpringSpec DragTrail = SpringSpec.FromVisual(0.21, 0.0);

    /// <summary>Badge digit roll spring (ArcSpring.Smooth).</summary>
    public static readonly SpringSpec BadgeRoll = ArcMotionPresets.Smooth;

    /// <summary>Badge appear/disappear spring (ArcSpring.Snappy).</summary>
    public static readonly SpringSpec BadgePop = ArcMotionPresets.Snappy;

    /// <summary>
    /// Computes the X coordinate of an edge at a fractional tab <paramref name="index"/>:
    /// piecewise-linear between neighbouring tabs, extrapolated linearly past both ends.
    /// </summary>
    public static double EdgeAt(ReadOnlySpan<double> edges, double index)
    {
        int n = edges.Length;
        if (n == 0)
        {
            return 0.0;
        }
        if (n == 1)
        {
            return edges[0] + index * (SlotWidth + ItemSpacing);
        }
        if (index <= 0.0)
        {
            return edges[0] + index * (edges[1] - edges[0]);
        }
        if (index >= n - 1)
        {
            return edges[n - 1] + (index - (n - 1)) * (edges[n - 1] - edges[n - 2]);
        }
        int i = (int)Math.Floor(index);
        return edges[i] + (edges[i + 1] - edges[i]) * (index - i);
    }

    /// <summary>
    /// Maps a pointer X coordinate to a fractional tab index: piecewise-linear between tab centers,
    /// extrapolated past both ends. Exact inverse of <see cref="EdgeAt"/> over the tab centers.
    /// </summary>
    public static double IndexAt(ReadOnlySpan<double> centers, double x)
    {
        int n = centers.Length;
        if (n == 0)
        {
            return 0.0;
        }
        if (n == 1)
        {
            return (x - centers[0]) / (SlotWidth + ItemSpacing);
        }
        if (x <= centers[0])
        {
            return (x - centers[0]) / Pitch(centers, 0);
        }
        for (int i = 0; i < n - 1; i++)
        {
            if (x <= centers[i + 1])
            {
                return i + (x - centers[i]) / Pitch(centers, i);
            }
        }
        return (n - 1) + (x - centers[n - 1]) / Pitch(centers, n - 2);
    }

    /// <summary>Distance between adjacent tab centers around a fractional <paramref name="index"/> (px per tab).</summary>
    public static double PitchAt(ReadOnlySpan<double> centers, double index)
    {
        int n = centers.Length;
        if (n < 2)
        {
            return SlotWidth + ItemSpacing;
        }
        int i = (int)Math.Clamp(Math.Floor(index), 0, n - 2);
        return Pitch(centers, i);
    }

    /// <summary>
    /// Applies iOS/Arc rubber-band resistance past either end of <paramref name="count"/> tabs,
    /// scaled in pixels of the end tab's pitch.
    /// </summary>
    public static double Resist(double index, int count, ReadOnlySpan<double> centers)
    {
        if (count <= 0)
        {
            return 0.0;
        }
        int last = count - 1;
        if (index >= 0.0 && index <= last)
        {
            return index;
        }
        double pitch = index < 0.0 ? PitchAt(centers, 0.0) : PitchAt(centers, last);
        double bound = index < 0.0 ? 0.0 : last;
        double overflow = (index - bound) * pitch;
        return bound + RubberBand.Apply(overflow, Resistance * pitch) / pitch;
    }

    /// <summary>
    /// Label visibility: hidden until openness exceeds 0.90 (linearly revealed 0.90 -> 1.00),
    /// and capped by the 50ms departing fade value.
    /// </summary>
    public static double LabelOpacity(double openness, double fade)
        => Math.Min(fade, Math.Clamp((openness - LabelRevealFrom) / (1.0 - LabelRevealFrom), 0.0, 1.0));

    /// <summary>Evaluates Arc's standard cubic-bezier(0.22, 1, 0.36, 1) ease-out curve.</summary>
    public static double EvaluateStandardEase(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        // Solve x(u) = t for cubic-bezier(0.22, 1.0, 0.36, 1.0) via 5 Newton-Raphson iterations.
        const double x1 = 0.22;
        const double x2 = 0.36;
        double u = t;
        for (int i = 0; i < 5; i++)
        {
            double inv = 1.0 - u;
            double x = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - (x - t) / dx, 0.0, 1.0);
        }
        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * 1.0 + 3.0 * invU * u * u * 1.0 + u * u * u;
    }

    private static double Pitch(ReadOnlySpan<double> centers, int i)
        => Math.Max(1.0, centers[i + 1] - centers[i]);
}

/// <summary>
/// Allocation-free velocity-preserving scalar spring driven by <see cref="SpringSolver"/>.
/// </summary>
internal struct LiquidTabBarSpring
{
    private const double RestDelta = 0.0008;
    private const double RestSpeed = 0.004;

    public double Value;
    public double Velocity;
    public double Target;
    public SpringSpec Spec;
    public bool Active;

    public LiquidTabBarSpring(double initial, SpringSpec spec)
    {
        Value = initial;
        Velocity = 0.0;
        Target = initial;
        Spec = spec;
        Active = false;
    }

    public void Jump(double value)
    {
        Value = value;
        Target = value;
        Velocity = 0.0;
        Active = false;
    }

    public void AnimateTo(double target, in SpringSpec spec, bool animate)
    {
        if (!animate)
        {
            Jump(target);
            return;
        }
        Spec = spec;
        Target = target;
        if (Math.Abs(Value - target) <= RestDelta && Math.Abs(Velocity) <= RestSpeed)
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
        double dx = Value - Target;
        if (Math.Abs(dx) <= RestDelta && Math.Abs(Velocity) <= RestSpeed)
        {
            Value = Target;
            Velocity = 0.0;
            Active = false;
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(Spec, dx, Velocity, dt);
        Value = Target + nextDx;
        Velocity = nextV;
        if (Math.Abs(nextDx) <= RestDelta && Math.Abs(nextV) <= RestSpeed)
        {
            Value = Target;
            Velocity = 0.0;
            Active = false;
            return false;
        }
        return true;
    }
}

/// <summary>
/// Allocation-free 1D horizontal pointer velocity estimator matching TKCode.Arc's VelocityTracker:
/// 24-sample ring buffer, 100ms recency-weighted least-squares slope, 60ms stale cutoff.
/// </summary>
internal sealed class LiquidTabBarVelocityTracker
{
    private const int Capacity = 24;
    private const double WindowSeconds = 0.100;
    private const double StaleAfterSeconds = 0.060;

    private readonly double[] _t = new double[Capacity];
    private readonly double[] _x = new double[Capacity];
    private int _head;
    private int _count;

    public void Reset()
    {
        _head = 0;
        _count = 0;
    }

    public void AddSample(double x, double timeSeconds)
    {
        if (_count > 0)
        {
            int last = (_head - 1 + Capacity) % Capacity;
            if (timeSeconds < _t[last])
            {
                Reset();
            }
            else if (Math.Abs(timeSeconds - _t[last]) <= 1e-9)
            {
                _x[last] = x;
                return;
            }
        }
        _t[_head] = timeSeconds;
        _x[_head] = x;
        _head = (_head + 1) % Capacity;
        if (_count < Capacity)
        {
            _count++;
        }
    }

    public double GetVelocityX(double nowSeconds)
    {
        if (_count < 2)
        {
            return 0.0;
        }
        int newest = (_head - 1 + Capacity) % Capacity;
        double tNewest = _t[newest];
        if (nowSeconds - tNewest > StaleAfterSeconds)
        {
            return 0.0;
        }
        double sw = 0.0, st = 0.0, sx = 0.0, stt = 0.0, stx = 0.0;
        int used = 0;
        for (int i = 0; i < _count; i++)
        {
            int idx = (newest - i + Capacity) % Capacity;
            double age = tNewest - _t[idx];
            if (age > WindowSeconds)
            {
                break;
            }
            double w = 2.0 - age / WindowSeconds;
            double t = -age;
            sw += w;
            st += w * t;
            sx += w * _x[idx];
            stt += w * t * t;
            stx += w * t * _x[idx];
            used++;
        }
        if (used < 2)
        {
            return 0.0;
        }
        double denom = sw * stt - st * st;
        if (denom <= 1e-12)
        {
            return 0.0;
        }
        return (sw * stx - st * sx) / denom;
    }
}
