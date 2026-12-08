using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Pure projective 3D geometry, rubber-band resistance, and flick-momentum snap projection for
/// <see cref="CoverFlow"/>. Ported 1:1 from official <c>TKCode.Arc.CoverFlowProjection</c>,
/// <c>TKCode.Arc.Gestures.RubberBand</c>, and <c>TKCode.Arc.Gestures.MomentumProjector</c>.
/// </summary>
internal static class CoverFlowProjection
{
    /// <summary>Default iOS/Arc rubber-band resistance constant.</summary>
    public const double RubberBandFactor = 0.55;

    /// <summary>Default per-millisecond flick decay rate (0.995 coasts ~0.2s).</summary>
    public const double MomentumDecayRate = 0.995;

    /// <summary>Flick velocity threshold (covers/s) that guarantees stepping at least one cover.</summary>
    public const double FlickVelocityThreshold = 3.0;

    /// <summary>
    /// Where a cover sits at <paramref name="d"/> covers from the centre (negative is left):
    /// its sideways offset in px, its yaw in degrees, and its scale.
    /// Between the centre and the first neighbour everything blends smoothly.
    /// </summary>
    public static (double OffsetX, double Yaw, double Scale) Pose(
        double d,
        double coverWidth,
        double centerGap,
        double sideSpacing,
        double tilt,
        double sideScale)
    {
        double a = Math.Abs(d);
        double near = Math.Min(1.0, a);
        double x = a <= 1.0
            ? a * centerGap * coverWidth
            : centerGap * coverWidth + (a - 1.0) * sideSpacing;
        return (Math.Sign(d) * x, Math.Sign(d) * near * tilt, 1.0 - (1.0 - sideScale) * near);
    }

    /// <summary>
    /// Builds the exact 4×4 projective matrix (row-vector convention for
    /// <see cref="DrawingContext.PushPerspectiveLayer"/>) that maps a cover's local plane
    /// <c>(0..width × 0..height)</c> — plus any reflection extending below <c>height</c> —
    /// scaled by <paramref name="scale"/> about its face centre, rotated around its vertical
    /// centre line by <paramref name="yawDegrees"/>, projected through a pinhole camera at
    /// <paramref name="perspective"/> px away, and positioned at <c>(destCenterX, destCenterY)</c>.
    /// </summary>
    /// <remarks>
    /// Axes: x right, y down, z toward the viewer. A positive yaw sends the cover's right edge
    /// away from the viewer, so covers to the right of centre use positive yaw and face the middle.
    /// </remarks>
    public static Matrix4x4 CoverMatrix4x4(
        double width,
        double height,
        double destCenterX,
        double destCenterY,
        double scale,
        double yawDegrees,
        double perspective)
    {
        double phi = yawDegrees * Math.PI / 180.0;
        double cos = Math.Cos(phi);
        double sin = Math.Sin(phi);
        double cx = width * 0.5;
        double cy = height * 0.5;
        double d = perspective > 1.0 && double.IsFinite(perspective) ? perspective : 1e6;

        // Relative to cover centre (x = u - cx, y = v - cy):
        //   X' = s * cos * x, Y' = s * y, Z' = -s * sin * x
        // Through pinhole perspective at distance d:
        //   W = d - Z' = (s * sin) * u + (d - s * sin * cx)
        //   screenX = destCenterX + d * X' / W
        //   screenY = destCenterY + d * Y' / W
        double wu = scale * sin;
        double w1 = d - scale * sin * cx;
        double xu = destCenterX * wu + d * scale * cos;
        double x1 = destCenterX * w1 - d * scale * cos * cx;
        double yu = destCenterY * wu;
        double yv = d * scale;
        double y1 = destCenterY * w1 - d * scale * cy;
        double k = 1.0 / w1;

        return new Matrix4x4(
            (float)(xu * k), (float)(yu * k), 0f, (float)(wu * k),
            0f,              (float)(yv * k), 0f, 0f,
            0f,              0f,              1f, 0f,
            (float)(x1 * k), (float)(y1 * k), 0f, 1f);
    }

    /// <summary>Applies a 4×4 projective cover matrix to a 2D local point (divides by w).</summary>
    public static Point Apply(in Matrix4x4 m, Point p)
    {
        double x = p.X * (double)m.M11 + p.Y * (double)m.M21 + m.M41;
        double y = p.X * (double)m.M12 + p.Y * (double)m.M22 + m.M42;
        double w = p.X * (double)m.M14 + p.Y * (double)m.M24 + m.M44;
        if (Math.Abs(w) < 1e-12)
        {
            w = 1e-12;
        }
        return new Point((float)(x / w), (float)(y / w));
    }

    /// <summary>
    /// Unprojects a stage-space <paramref name="screen"/> point back into the cover's local 2D box
    /// by inverting the 3×3 planar homography embedded in <paramref name="m"/>.
    /// </summary>
    public static bool TryUnproject(in Matrix4x4 m, Point screen, out Point local)
    {
        double a = m.M11, b = m.M12, c = m.M14;
        double d = m.M21, e = m.M22, f = m.M24;
        double g = m.M41, h = m.M42, i = m.M44;

        double det = a * (e * i - f * h) - b * (d * i - f * g) + c * (d * h - e * g);
        if (Math.Abs(det) < 1e-12 || !double.IsFinite(det))
        {
            local = default;
            return false;
        }

        double invDet = 1.0 / det;
        double i11 = (e * i - f * h) * invDet;
        double i12 = (c * h - b * i) * invDet;
        double i13 = (b * f - c * e) * invDet;
        double i21 = (f * g - d * i) * invDet;
        double i22 = (a * i - c * g) * invDet;
        double i23 = (c * d - a * f) * invDet;
        double i31 = (d * h - e * g) * invDet;
        double i32 = (b * g - a * h) * invDet;
        double i33 = (a * e - b * d) * invDet;

        double x = screen.X * i11 + screen.Y * i21 + i31;
        double y = screen.X * i12 + screen.Y * i22 + i32;
        double w = screen.X * i13 + screen.Y * i23 + i33;
        if (Math.Abs(w) < 1e-12 || !double.IsFinite(w))
        {
            local = default;
            return false;
        }

        local = new Point((float)(x / w), (float)(y / w));
        return true;
    }

    /// <summary>Arc/iOS rubber-band resistance: <c>(1 - 1 / (|overflow| * factor / d + 1)) * d</c>.</summary>
    public static double RubberBandApply(double overflow, double dimension, double factor = RubberBandFactor)
    {
        if (dimension <= 0 || factor <= 0 || overflow == 0 || double.IsNaN(overflow))
        {
            return 0;
        }
        double x = Math.Abs(overflow);
        double stretch = (1.0 - 1.0 / (x * factor / dimension + 1.0)) * dimension;
        return Math.CopySign(stretch, overflow);
    }

    /// <summary>Clamps <paramref name="value"/> to [<paramref name="min"/>, <paramref name="max"/>] with rubber-band stretch past bounds.</summary>
    public static double RubberBandClamp(double value, double min, double max, double dimension, double factor = RubberBandFactor)
    {
        if (value < min)
        {
            return min + RubberBandApply(value - min, dimension, factor);
        }
        if (value > max)
        {
            return max + RubberBandApply(value - max, dimension, factor);
        }
        return value;
    }

    /// <summary>
    /// Exponential-decay distance projected from <paramref name="velocity"/> (covers/s):
    /// <c>v / 1000 * rate / (1 - rate)</c>.
    /// </summary>
    public static double ProjectDecay(double velocity, double rate = MomentumDecayRate)
        => velocity / 1000.0 * rate / (1.0 - rate);

    /// <summary>
    /// Selects the target cover index after a drag/flick release, matching
    /// <c>MomentumProjector.SelectSnapPoint</c> with <c>Decay(0.995, fromIndex, flickVelocity: 3)</c>.
    /// </summary>
    public static int SelectSnapIndex(
        int count,
        double position,
        double velocity,
        int fromIndex,
        double decayRate = MomentumDecayRate,
        double flickVelocity = FlickVelocityThreshold)
    {
        if (count <= 0)
        {
            return -1;
        }

        double projected = position + ProjectDecay(velocity, decayRate);
        int target = Math.Clamp((int)Math.Round(projected, MidpointRounding.AwayFromZero), 0, count - 1);

        if (target == fromIndex
            && fromIndex >= 0
            && fromIndex < count
            && flickVelocity > 0
            && Math.Abs(velocity) > flickVelocity)
        {
            target = Math.Clamp(fromIndex + Math.Sign(velocity), 0, count - 1);
        }

        return target;
    }
}
