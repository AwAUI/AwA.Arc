using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Analytical tangent-continuous cubic-Bezier liquid neck connecting two circles, emitted clockwise for union with
/// clockwise circles under <see cref="FillRule.NonZero"/>.
/// </summary>
internal readonly record struct MetaballBridge(
    Point P1B,
    Point H1B,
    Point H2B,
    Point P2B,
    Point P2A,
    Point H2A,
    Point H1A,
    Point P1A,
    double WaistHalfWidth,
    double SeparationRatio);

/// <summary>
/// Analytical metaball bridge geometry based on Hiroyuki Sato's tangent-circle cubic-Bezier formulation, extended with
/// smooth continuous waist pinching so liquid necks thin smoothly down to surface-tension snap-off with zero abrupt
/// pop and guaranteed non-crossing curves for arbitrary unequal radii.
/// </summary>
internal static class GooeyMenuMetaball
{
    private const double BaseSpread = 0.52;
    private const double HandleLenRate = 2.4;

    /// <summary>
    /// Maximum edge-to-edge gap over which a liquid neck bridges two circles of radii <paramref name="r1"/> and
    /// <paramref name="r2"/> for a menu with resting bubble gap <paramref name="gap"/>. At default sizing (56 px
    /// trigger, 44.8 px bubble, 14 px gap) this snaps cleanly before the 14 px rest gap while allowing a hovered bubble
    /// (+12% swell, 11.3 px edge gap) to bulge organically toward its neighbours.
    /// </summary>
    public static double BridgeReach(double r1, double r2, double gap)
    {
        double minR = Math.Min(r1, r2);
        double maxByRadius = 0.65 * minR;
        if (maxByRadius <= 0.0)
        {
            return 0.0;
        }
        double target = gap > 0.0 ? gap * 0.92 : 6.0;
        return Math.Clamp(target, Math.Min(6.0, maxByRadius), maxByRadius);
    }

    /// <summary>
    /// Computes the exact tangent-continuous liquid neck between circle (<paramref name="c1"/>, <paramref name="r1"/>)
    /// and circle (<paramref name="c2"/>, <paramref name="r2"/>) when their edge gap is within <paramref name="maxGap"/>.
    /// Returns <c>false</c> when either circle is degenerate, one contains the other, or the circles have snapped apart.
    /// </summary>
    public static bool TryComputeBridge(
        Point c1,
        double r1,
        Point c2,
        double r2,
        double maxGap,
        out MetaballBridge bridge)
    {
        bridge = default;
        if (r1 <= 0.5 || r2 <= 0.5 || maxGap <= 0.0)
        {
            return false;
        }

        double dx = c2.X - c1.X;
        double dy = c2.Y - c1.Y;
        double d = Math.Sqrt(dx * dx + dy * dy);
        if (!double.IsFinite(d) || d <= Math.Abs(r1 - r2) + 1e-3)
        {
            return false;
        }

        double sumR = r1 + r2;
        double maxDist = sumR + maxGap;
        // Tolerance accounts for single-precision Point coordinates at the exact snap-off boundary.
        if (d >= maxDist - 1e-4)
        {
            return false;
        }

        double baseAngle = Math.Atan2(dy, dx);
        double u1 = 0.0;
        double u2 = 0.0;
        if (d < sumR)
        {
            u1 = Math.Acos(Math.Clamp((r1 * r1 + d * d - r2 * r2) / (2.0 * r1 * d), -1.0, 1.0));
            u2 = Math.Acos(Math.Clamp((r2 * r2 + d * d - r1 * r1) / (2.0 * r2 * d), -1.0, 1.0));
        }

        // External common tangent angle relative to the c1 -> c2 axis.
        double extAngle = Math.Acos(Math.Clamp((r1 - r2) / d, -1.0, 1.0));

        // Separation ratio: 0 while overlapping or touching, rising to 1 at snap-off.
        double s = d <= sumR ? 0.0 : Math.Clamp((d - sumR) / maxGap, 0.0, 1.0);
        double spread = s <= 0.0 ? BaseSpread : BaseSpread * (1.0 - 0.80 * Math.Pow(s, 1.4));

        double alpha1 = u1 + (extAngle - u1) * spread;
        double beta2 = u2 + (Math.PI - extAngle - u2) * spread;

        double angle1A = baseAngle + alpha1;
        double angle1B = baseAngle - alpha1;
        double angle2A = baseAngle + Math.PI - beta2;
        double angle2B = baseAngle - Math.PI + beta2;

        double p1Ax = c1.X + Math.Cos(angle1A) * r1;
        double p1Ay = c1.Y + Math.Sin(angle1A) * r1;
        double p1Bx = c1.X + Math.Cos(angle1B) * r1;
        double p1By = c1.Y + Math.Sin(angle1B) * r1;
        double p2Ax = c2.X + Math.Cos(angle2A) * r2;
        double p2Ay = c2.Y + Math.Sin(angle2A) * r2;
        double p2Bx = c2.X + Math.Cos(angle2B) * r2;
        double p2By = c2.Y + Math.Sin(angle2B) * r2;

        double cdx = p2Ax - p1Ax;
        double cdy = p2Ay - p1Ay;
        double chord = Math.Sqrt(cdx * cdx + cdy * cdy);
        if (chord <= 1e-4)
        {
            return false;
        }

        double d2Base = Math.Min(spread * HandleLenRate, chord / sumR) * Math.Min(1.0, (2.0 * d) / sumR);
        double h1 = r1 * d2Base;
        double h2 = r2 * d2Base;

        // Perpendicular heights of the attachment anchors from the center axis.
        double y1 = r1 * Math.Sin(alpha1);
        double y2 = r2 * Math.Sin(beta2);
        double cosA1 = Math.Cos(alpha1);
        double cosB2 = Math.Cos(beta2);

        // Concavity ceiling proven to keep both cubic Bezier flanks strictly non-crossing for arbitrary radii.
        double cMax = (y1 + y2) > 1e-6 ? (8.0 * Math.Sqrt(Math.Max(0.0, y1 * y2))) / (3.0 * (y1 + y2)) * 0.97 : 0.0;
        double pinchH1 = cosA1 > 0.02 ? (cMax * y1) / cosA1 : double.PositiveInfinity;
        double pinchH2 = cosB2 > 0.02 ? (cMax * y2) / cosB2 : double.PositiveInfinity;

        if (s > 0.0)
        {
            double pinchBlend = Math.Pow(s, 1.25);
            if (double.IsFinite(pinchH1) && pinchH1 > h1)
            {
                h1 += (pinchH1 - h1) * pinchBlend;
            }
            if (double.IsFinite(pinchH2) && pinchH2 > h2)
            {
                h2 += (pinchH2 - h2) * pinchBlend;
            }
        }

        // Enforce axis non-crossing cap.
        if (double.IsFinite(pinchH1))
        {
            h1 = Math.Min(h1, pinchH1);
        }
        if (double.IsFinite(pinchH2))
        {
            h2 = Math.Min(h2, pinchH2);
        }

        // Enforce axial monotonicity cap so handles never loop past each other.
        double axialSpan = d - r1 * cosA1 - r2 * cosB2;
        double projSum = h1 * Math.Sin(alpha1) + h2 * Math.Sin(beta2);
        if (axialSpan > 0.5 && projSum > 0.95 * axialSpan)
        {
            double scale = (0.95 * axialSpan) / projSum;
            h1 *= scale;
            h2 *= scale;
        }

        h1 = Math.Clamp(h1, 0.0, 0.55 * chord);
        h2 = Math.Clamp(h2, 0.0, 0.55 * chord);

        double t1A = angle1A - Math.PI * 0.5;
        double t2A = angle2A + Math.PI * 0.5;
        double t1B = angle1B + Math.PI * 0.5;
        double t2B = angle2B - Math.PI * 0.5;

        var p1A = new Point((float)p1Ax, (float)p1Ay);
        var p1B = new Point((float)p1Bx, (float)p1By);
        var p2A = new Point((float)p2Ax, (float)p2Ay);
        var p2B = new Point((float)p2Bx, (float)p2By);

        var h1A = new Point((float)(p1Ax + Math.Cos(t1A) * h1), (float)(p1Ay + Math.Sin(t1A) * h1));
        var h2A = new Point((float)(p2Ax + Math.Cos(t2A) * h2), (float)(p2Ay + Math.Sin(t2A) * h2));
        var h1B = new Point((float)(p1Bx + Math.Cos(t1B) * h1), (float)(p1By + Math.Sin(t1B) * h1));
        var h2B = new Point((float)(p2Bx + Math.Cos(t2B) * h2), (float)(p2By + Math.Sin(t2B) * h2));

        // Exact half-width of the liquid waist at t = 0.5 along the cubic flank.
        double waist = 0.5 * (y1 + y2) - 0.375 * (h1 * cosA1 + h2 * cosB2);
        if (waist <= 1e-4)
        {
            return false;
        }

        bridge = new MetaballBridge(p1B, h1B, h2B, p2B, p2A, h2A, h1A, p1A, waist, s);
        return true;
    }

    /// <summary>Appends <paramref name="bridge"/> to <paramref name="pb"/> as a closed clockwise subpath.</summary>
    public static void AddTo(PathBuilder pb, in MetaballBridge bridge)
    {
        pb.MoveTo(bridge.P1B);
        pb.CubicTo(bridge.H1B, bridge.H2B, bridge.P2B);
        pb.LineTo(bridge.P2A);
        pb.CubicTo(bridge.H2A, bridge.H1A, bridge.P1A);
        pb.Close();
    }
}
