using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Geometry, physics, timing, and targeting math for <see cref="OrbitMenu"/>, matching official
/// <c>TKCode.Arc</c> (<c>OrbitMenuGeometry</c>, <c>OrbitMenuToken</c>, <c>OrbitMenuActionToken</c>) 1:1.
/// </summary>
internal static class OrbitMenuGeometry
{
    // --- Trigger, action, track, and pill geometry tokens ---

    /// <summary>Diameter of the round center trigger button (px).</summary>
    public const double TriggerSize = 56.0;

    /// <summary>Size of the trigger's 24 × 24 morphing glyph (px).</summary>
    public const double TriggerGlyphSize = 24.0;

    /// <summary>Outward offset of the trigger's keyboard focus ring (px).</summary>
    public const double TriggerFocusRingOffset = 4.0;

    /// <summary>Stroke thickness of the trigger's keyboard focus ring (px).</summary>
    public const double TriggerFocusRingThickness = 2.0;

    /// <summary>Scale of the open trigger at rest.</summary>
    public const double TriggerOpenScale = 0.94;

    /// <summary>Scale of the closed trigger while holding.</summary>
    public const double TriggerHoldingScale = 0.92;

    /// <summary>Scale of the open trigger while holding (0.94 × 0.92 ≈ 0.865).</summary>
    public const double TriggerOpenHoldingScale = 0.865;

    /// <summary>Diameter of each satellite action circle and the gliding lens under it (px).</summary>
    public const double ActionSize = 46.0;

    /// <summary>Size of an action's 24 × 24 stroked glyph (px).</summary>
    public const double ActionGlyphSize = 20.0;

    /// <summary>Stroke thickness of an action's glyph (px).</summary>
    public const double ActionGlyphThickness = 1.75;

    /// <summary>Stroke thickness of the thin arc track drawn behind actions (px).</summary>
    public const double TrackThickness = 1.5;

    /// <summary>Height of the glass label pill (px).</summary>
    public const double PillHeight = 32.0;

    /// <summary>Horizontal padding inside the glass label pill (px).</summary>
    public const double PillPaddingX = 14.0;

    /// <summary>Gap between the confirmation check glyph and label text inside the pill (px).</summary>
    public const double PillSpacing = 6.0;

    /// <summary>Size of the confirmation check glyph inside the pill (px).</summary>
    public const double PillGlyphSize = 15.0;

    /// <summary>Stroke thickness of the confirmation check glyph inside the pill (px).</summary>
    public const double PillCheckThickness = 2.25;

    /// <summary>Clearance the pill keeps from the trigger edge and from the actions' inner/outer edges (px).</summary>
    public const double PillGap = 8.0;

    /// <summary>Nominal pill width used when deciding inner vs. outer placement so longer labels never jump sides.</summary>
    public const double PillNominalWidth = 120.0;

    // --- Targeting & gesture thresholds ---

    /// <summary>Radius around the trigger's center where the pointer targets nothing (px).</summary>
    public const double DeadZone = 34.0;

    /// <summary>How far past the arc radius the pointer may go and still target an action (px).</summary>
    public const double Reach = 76.0;

    /// <summary>Degrees past the first and last action that still target them.</summary>
    public const double EndTolerance = 30.0;

    /// <summary>How far past the arc radius the circular hover field reaches while open (px).</summary>
    public const double FieldPadding = 60.0;

    /// <summary>Distance a press must travel before it counts as a drag (px; 8 does not count, > 8 does).</summary>
    public const double DragThreshold = 8.0;

    /// <summary>Longest press that still counts as a tap (ms).</summary>
    public const double TapDurationMs = 350.0;

    /// <summary>How long the confirmation stays in the pill and check mark on the trigger after an action fires (ms).</summary>
    public const double DoneDurationMs = 1400.0;

    // --- Swirl, magnet, and lens physics ---

    /// <summary>How far behind its rest angle (radians, counterclockwise) an action starts as it swirls out.</summary>
    public const double Swirl = 0.75;

    /// <summary>The scale an action leaves the trigger at.</summary>
    public const double LaunchScale = 0.4;

    /// <summary>The blur (px) an action leaves the trigger with; it clears by 60% of the way out.</summary>
    public const double LaunchBlur = 4.0;

    /// <summary>The magnet reaches this far (px) from an action's resting center.</summary>
    public const double MagnetRadius = 88.0;

    /// <summary>The share of the way to the pointer a nearby action leans.</summary>
    public const double MagnetPull = 0.2;

    /// <summary>How much an action directly under the pointer grows.</summary>
    public const double MagnetGrowth = 0.29;

    /// <summary>Additional scale boost for the targeted action (1.29 × 1.1 ≈ 1.42 under pointer).</summary>
    public const double TargetGain = 0.1;

    /// <summary>The lens's base scale away from the pointer (while gliding or under keyboard targeting).</summary>
    public const double LensScale = 1.1;

    /// <summary>The lens is fully opaque from this scale up and fades linearly below it.</summary>
    public const double LensOpaqueScale = 0.3;

    /// <summary>Gaussian sigma (px along arc) for the lens joining its target's magnetic pull as it arrives.</summary>
    public const double LensPullSigma = 50.0;

    /// <summary>Vertical travel (px) of the label pill when appearing/leaving.</summary>
    public const double PillEnterOffsetY = 12.0;

    /// <summary>Starting scale of the label pill when appearing.</summary>
    public const double PillEnterScale = 0.82;

    /// <summary>Vertical shift (px) for pill text BlurSwap transition.</summary>
    public const double PillTextSwapShiftY = 5.6;

    /// <summary>Blur radius (px) for pill text BlurSwap transition.</summary>
    public const double PillTextSwapBlur = 2.0;

    // --- Timing & spring presets ---

    /// <summary>Delay between actions swirling out, in reading order (35 ms).</summary>
    public const double OpenStaggerSeconds = 0.035;

    /// <summary>Delay between actions folding back, in reverse order (18 ms).</summary>
    public const double CloseStaggerSeconds = 0.018;

    /// <summary>How long a folding action stays opaque before fading out (60 ms).</summary>
    public const double CloseFadeDelaySeconds = 0.060;

    public const double InstantTweenSeconds = 0.120;
    public const double FastTweenSeconds = 0.160;
    public const double StandardTweenSeconds = 0.240;

    public static readonly SpringSpec OpenSpring = SpringSpec.FromVisual(0.5, 0.0);
    public static readonly SpringSpec CloseSpring = ArcMotionPresets.Settle; // FromVisual(0.33, 0)
    public static readonly SpringSpec MorphSpring = SpringSpec.FromVisual(0.42, 0.0);
    public static readonly SpringSpec PillSpring = SpringSpec.FromVisual(0.28, 0.0);
    public static readonly SpringSpec PillWidthSpring = ArcMotionPresets.Smooth; // FromVisual(0.4, 0)
    public static readonly SpringSpec LensHideSpring = SpringSpec.FromVisual(0.2, 0.0);
    public static readonly SpringSpec QuickSpring = ArcMotionPresets.Quick; // FromVisual(0.25, 0)

    /// <summary>The angle in degrees of the action at <paramref name="index"/> of <paramref name="count"/>.</summary>
    public static double AngleOf(int index, int count, double direction, double spread)
    {
        if (count <= 1)
        {
            return direction;
        }
        if (Math.Abs(spread) >= 360.0)
        {
            return direction + Math.Sign(spread) * 360.0 * index / count;
        }
        return direction - spread / 2.0 + spread * index / (count - 1);
    }

    /// <summary>Where the action at <paramref name="index"/> rests, relative to the trigger's center.</summary>
    public static Point PlaceOnArc(int index, int count, double radius, double direction, double spread)
    {
        double radians = AngleOf(index, count, direction, spread) * (Math.PI / 180.0);
        return new Point((float)(Math.Cos(radians) * radius), (float)(Math.Sin(radians) * radius));
    }

    /// <summary>Half-sweep of the track arc in degrees (signed).</summary>
    public static double TrackHalfSweep(int count, double spread)
    {
        if (count < 2)
        {
            return 0.0;
        }
        return Math.Abs(spread) >= 360.0 ? 180.0 * Math.Sign(spread) : spread * 0.5;
    }

    /// <summary>The magnet's quartic bell weight at <paramref name="distance"/> px: 1 at 0, 0 from <see cref="MagnetRadius"/> on.</summary>
    public static double Weight(double distance)
    {
        if (distance >= MagnetRadius)
        {
            return 0.0;
        }
        double t = distance / MagnetRadius;
        double w = 1.0 - t * t;
        return w * w;
    }

    /// <summary>Folds an angle in degrees into (-180, 180].</summary>
    public static double Wrap(double degrees)
    {
        double folded = ((degrees % 360.0) + 360.0) % 360.0;
        return folded > 180.0 ? folded - 360.0 : folded;
    }

    /// <summary>
    /// Picks the action the pointer is aimed at by angle around the trigger: nothing inside the dead zone or beyond
    /// <paramref name="radius"/> + <paramref name="reach"/>, and nothing more than <paramref name="tolerance"/> degrees
    /// past either end of the arc; otherwise the targetable action with the nearest angle. Returns -1 when none.
    /// </summary>
    public static int TargetAt(
        Point offset,
        int count,
        double radius,
        double direction,
        double spread,
        Func<int, bool> targetable,
        double deadZone = DeadZone,
        double reach = Reach,
        double tolerance = EndTolerance)
    {
        double distance = Math.Sqrt((double)offset.X * offset.X + (double)offset.Y * offset.Y);
        if (count <= 0 || distance < deadZone || distance > radius + reach)
        {
            return -1;
        }
        double angle = Math.Atan2(offset.Y, offset.X) * (180.0 / Math.PI);
        if (Math.Abs(spread) < 360.0 && Math.Abs(Wrap(angle - direction)) > Math.Abs(spread) * 0.5 + tolerance + 1e-4)
        {
            return -1;
        }
        int best = -1;
        double bestGap = double.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (!targetable(i))
            {
                continue;
            }
            double gap = Math.Abs(Wrap(angle - AngleOf(i, count, direction, spread)));
            if (gap < bestGap - 1e-9)
            {
                bestGap = gap;
                best = i;
            }
        }
        return best;
    }

    /// <summary>
    /// Computes the label pill's center relative to the trigger's center along <paramref name="headingRadians"/>:
    /// sits between the trigger and the arc's inner edge when it fits (vertical arcs), otherwise just beyond the arc.
    /// </summary>
    public static Point ComputePillAnchor(
        double headingRadians,
        double pillWidth,
        double pillHeight,
        double near,
        double arcInner,
        double arcOuter)
    {
        double cos = Math.Cos(headingRadians);
        double sin = Math.Sin(headingRadians);
        double h = pillHeight > 0.0 ? pillHeight : PillHeight;
        double w = pillWidth > 0.0 ? pillWidth : PillNominalWidth;
        bool fits = near + 2.0 * (PillNominalWidth * 0.5 * Math.Abs(cos) + h * 0.5 * Math.Abs(sin)) <= arcInner;
        double extent = w * 0.5 * Math.Abs(cos) + h * 0.5 * Math.Abs(sin);
        double distance = (fits ? near : arcOuter) + extent;
        return new Point((float)(cos * distance), (float)(sin * distance));
    }

    /// <summary>
    /// Evaluates the standard Material/Arc cubic-bezier(0.2, 0, 0, 1) ease curve for 0..1 linear progress.
    /// </summary>
    public static double EaseStandard(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        // Solve x(u) = t for cubic bezier P0=(0,0), P1=(0.2,0), P2=(0,1), P3=(1,1) via Newton-Raphson.
        double u = t;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - u;
            double x = 3.0 * inv * inv * u * 0.2 + u * u * u;
            double dx = 3.0 * inv * inv * 0.2 - 6.0 * inv * u * 0.2 + 3.0 * u * u;
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - (x - t) / dx, 0.0, 1.0);
        }
        double invU = 1.0 - u;
        return 3.0 * invU * u * u + u * u * u;
    }
}
