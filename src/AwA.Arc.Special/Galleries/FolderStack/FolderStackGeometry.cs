using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>Target or animated pose of one card relative to the folder anchor.</summary>
internal readonly record struct FolderCardPose(double X, double Y, double RotateDegrees, double Scale);

/// <summary>
/// Pure, zero-allocation geometry and projection math for <see cref="FolderStack"/>.
/// Every formula matches official <c>TKCode.Arc.FolderStackGeometry</c> (<c>uiarc.dev/components/folder-stack</c>):
/// responsive fan scale, arc fan poses, hover lift &amp; neighbor nudge, tucked peek poses, preview fit scaling,
/// 2D card affine matrices &amp; hit-test unprojection, continuous folder back-plate + tab silhouette, and exact
/// 4×4 projective matrix for the bottom-hinged 3D frosted glass front flap.
/// </summary>
internal static class FolderStackGeometry
{
    public const double DefaultStageWidth = 440;
    public const double DefaultStageHeight = 400;
    public const double LabelZoneHeight = 52;
    public const double FrontWidth = 196;
    public const double FrontHeight = 108;
    public const double BackWidth = 188;
    public const double BackLipHeight = 26;
    public const double BackTabWidth = 74;
    public const double BackTabHeight = 12;
    public const double BackHeight = BackLipHeight + FrontHeight; // 134
    public const double BackTotalHeight = BackHeight + BackTabHeight; // 146
    public const double CardWidth = 200;
    public const double CardHeight = 250;
    public const float CardCornerRadius = 22f;
    public const double FlapOpenAngleDegrees = -34;
    public const double BackOpenScaleY = 1.04;
    public const double FlapPerspective = 520;
    public const double FlapBlurRadius = 14;
    public const double ScrimBlurRadius = 8;
    public const double TriggerWidth = 200;
    public const double TriggerTopOffset = -18;
    public const double TriggerHeight = 126;

    /// <summary>Cached unit-inset back plate silhouette (<c>188×146</c>) with top-left tab (<c>74×20</c>).</summary>
    public static readonly VectorPath DefaultBackSilhouette =
        BuildFolderBackPath((float)BackWidth, (float)BackTotalHeight, inset: 0f);

    /// <summary>Cached 0.5px-inset back plate hairline rim geometry (<c>188×146</c>).</summary>
    public static readonly VectorPath DefaultBackEdgePath =
        BuildFolderBackPath((float)BackWidth, (float)BackTotalHeight, inset: 0.5f);

    /// <summary>Responsive fan scale factor: 1.0 at &gt;=460px wide, down to 0.55 on narrow stages.</summary>
    public static double FanScale(double stageWidth)
    {
        double w = stageWidth > 0 && double.IsFinite(stageWidth) ? stageWidth : DefaultStageWidth;
        return Math.Clamp(w / 460.0, 0.55, 1.0);
    }

    /// <summary>Vertical anchor coordinate (top edge of the front flap) in stage space.</summary>
    public static double AnchorY(double stageHeight)
    {
        double h = stageHeight > 0 && double.IsFinite(stageHeight) ? stageHeight : DefaultStageHeight;
        return h - LabelZoneHeight - FrontHeight;
    }

    /// <summary>Uniform scale that fits the 200×250 preview card inside the stage with room for caption and margins.</summary>
    public static double PreviewScale(double stageWidth, double stageHeight)
    {
        double w = stageWidth > 0 && double.IsFinite(stageWidth) ? stageWidth : DefaultStageWidth;
        double h = stageHeight > 0 && double.IsFinite(stageHeight) ? stageHeight : DefaultStageHeight;
        double scale = Math.Min(1.0, Math.Min((h - 96.0) / CardHeight, (w - 40.0) / CardWidth));
        return Math.Max(0.2, scale);
    }

    /// <summary>Top Y coordinate of the preview caption directly below the previewed card.</summary>
    public static double PreviewTitleTop(double stageHeight, double previewScale)
    {
        double h = stageHeight > 0 && double.IsFinite(stageHeight) ? stageHeight : DefaultStageHeight;
        return h / 2.0 - 14.0 + CardHeight * previewScale / 2.0 + 14.0;
    }

    /// <summary>Computes the target pose for card <paramref name="index"/> out of <paramref name="count"/> visible cards.</summary>
    public static FolderCardPose ComputeCardPose(
        int index,
        int count,
        bool isOpen,
        int activeIndex,
        int previewIndex,
        double stageWidth,
        double stageHeight)
    {
        if (previewIndex == index)
        {
            double scale = PreviewScale(stageWidth, stageHeight);
            double anchorY = AnchorY(stageHeight);
            double h = stageHeight > 0 && double.IsFinite(stageHeight) ? stageHeight : DefaultStageHeight;
            return new FolderCardPose(0, h / 2.0 - 14.0 - anchorY, 0, scale);
        }

        double centerOffset = index - (count - 1) / 2.0;

        if (isOpen && previewIndex < 0)
        {
            double fanScale = FanScale(stageWidth);
            double stepDeg = Math.Min(13.0, 56.0 / Math.Max(1, count - 1));
            double nudgeDeg = activeIndex < 0 || activeIndex == index ? 0.0 : 3.5 * Math.Sign(index - activeIndex);
            double angleDeg = centerOffset * stepDeg + nudgeDeg;
            double angleRad = angleDeg * (Math.PI / 180.0);
            double radius = 320.0 * fanScale;
            var (sin, cos) = Math.SinCos(angleRad);
            bool isHovered = activeIndex == index;
            double x = sin * radius;
            double y = -(146.0 * fanScale) + radius * (1.0 - cos) - (isHovered ? 16.0 : 0.0);
            double scale = 0.5 * fanScale * (isHovered ? 1.06 : 1.0);
            return new FolderCardPose(x, y, angleDeg, scale);
        }

        // Closed / tucked behind the glass flap (or settled back while another card is in preview).
        double lift = 20.0 - 4.0 * Math.Abs(centerOffset);
        return new FolderCardPose(
            12.0 * centerOffset,
            55.0 - lift,
            4.0 * centerOffset,
            0.44);
    }

    /// <summary>
    /// Computes the stagger delay in seconds for card <paramref name="index"/> when opening into the fan (35ms per step
    /// from center outward) or closing back into the folder (20ms per step from edges inward).
    /// </summary>
    public static double StaggerDelaySeconds(int index, int count, bool fanningOpen)
    {
        double dist = Math.Abs(index - (count - 1) / 2.0);
        return fanningOpen ? 0.035 * dist : Math.Max(0, count / 2.0 - dist) * 0.02;
    }

    /// <summary>
    /// 2D affine matrix placing a <see cref="CardWidth"/>×<see cref="CardHeight"/> card (arranged at local 0,0) with its
    /// center at <c>(anchorX + x, anchorY + y)</c>, scaled by <paramref name="scale"/> and rotated by
    /// <paramref name="rotateDegrees"/>.
    /// </summary>
    public static Matrix3x2 CardMatrix(double anchorX, double anchorY, double x, double y, double rotateDegrees, double scale)
    {
        double rad = rotateDegrees * (Math.PI / 180.0);
        var (sin, cos) = Math.SinCos(rad);
        double m11 = scale * cos;
        double m12 = scale * sin;
        double m21 = -scale * sin;
        double m22 = scale * cos;
        const double cx = CardWidth * 0.5;
        const double cy = CardHeight * 0.5;
        double tx = anchorX + x - (cx * m11 + cy * m21);
        double ty = anchorY + y - (cx * m12 + cy * m22);
        return new Matrix3x2((float)m11, (float)m12, (float)m21, (float)m22, (float)tx, (float)ty);
    }

    /// <summary>Transforms a local card point by <paramref name="m"/> into stage coordinates.</summary>
    public static Point ApplyAffine(in Matrix3x2 m, Point p)
        => new(p.X * m.M11 + p.Y * m.M21 + m.M31, p.X * m.M12 + p.Y * m.M22 + m.M32);

    /// <summary>
    /// Inverts a card's 2D affine matrix to map a stage-space pointer coordinate back into local
    /// <c>0..CardWidth × 0..CardHeight</c> space for exact rotated-card hit-testing.
    /// </summary>
    public static bool TryUnprojectCard(in Matrix3x2 m, Point stagePoint, out Point local)
    {
        if (!Matrix3x2.Invert(m, out var inv))
        {
            local = default;
            return false;
        }
        local = new Point(
            stagePoint.X * inv.M11 + stagePoint.Y * inv.M21 + inv.M31,
            stagePoint.X * inv.M12 + stagePoint.Y * inv.M22 + inv.M32);
        return float.IsFinite(local.X) && float.IsFinite(local.Y);
    }

    /// <summary>
    /// 2D affine matrix placing the folder back plate (local <c>width×totalHeight</c> including tab overhang)
    /// anchored at its bottom center and scaled vertically by <paramref name="scaleY"/>.
    /// </summary>
    public static Matrix3x2 BackMatrix(double anchorX, double anchorY, double width, double totalHeight, double scaleY)
    {
        double left = anchorX - width * 0.5;
        double bottom = anchorY + FrontHeight;
        double ty = bottom - totalHeight * scaleY;
        return new Matrix3x2(1f, 0f, 0f, (float)scaleY, (float)left, (float)ty);
    }

    /// <summary>
    /// Exact 4×4 projective matrix (row-vector convention for <see cref="DrawingContext.PushPerspectiveLayer"/>)
    /// matching CSS <c>perspective(d) rotateX(angleDegrees)</c> with <c>transform-origin: 50% 100%</c> (bottom hinge),
    /// then translated to <c>(anchorX - width/2, anchorY)</c>.
    /// A negative angle tilts the top rim forward toward the viewer so it flares outward as the flap falls open.
    /// </summary>
    public static Matrix4x4 FlapPerspectiveMatrix4x4(
        double anchorX,
        double anchorY,
        double width,
        double height,
        double angleDegrees,
        double perspective)
    {
        double left = anchorX - width * 0.5;
        double top = anchorY;
        if (Math.Abs(angleDegrees) < 1e-4)
        {
            return new Matrix4x4(
                1f, 0f, 0f, 0f,
                0f, 1f, 0f, 0f,
                0f, 0f, 1f, 0f,
                (float)left, (float)top, 0f, 1f);
        }

        double d = perspective > 1 && double.IsFinite(perspective) ? perspective : FlapPerspective;
        double rad = angleDegrees * (Math.PI / 180.0);
        var (sin, cos) = Math.SinCos(rad);
        double cx = width * 0.5;
        double cy = height;

        // Local hinge transform before translation by (left, top):
        //   W = (d + cy*sin) - v*sin = w0 + wv * v
        //   X_local = (d*u - cx*sin*v + cx*cy*sin) / W
        //   Y_local = ((d*cos - cy*sin)*v + cy*(d + cy*sin - d*cos)) / W
        // Translating projected (X_local, Y_local) by (left, top) adds left*W to X_h and top*W to Y_h.
        double w0 = d + cy * sin;
        if (Math.Abs(w0) < 1e-6)
        {
            w0 = 1e-6;
        }
        double invW0 = 1.0 / w0;
        double wv = -sin;

        double m11 = d * invW0;
        double m21 = (-cx * sin + left * wv) * invW0;
        double m41 = (cx * cy * sin + left * w0) * invW0;

        double m22 = (d * cos - cy * sin + top * wv) * invW0;
        double m42 = (cy * (w0 - d * cos) + top * w0) * invW0;

        double m24 = wv * invW0;

        return new Matrix4x4(
            (float)m11, 0f,          0f, 0f,
            (float)m21, (float)m22,  0f, (float)m24,
            0f,         0f,          1f, 0f,
            (float)m41, (float)m42,  0f, 1f);
    }

    /// <summary>Projects a local 2D point through a 4×4 projective matrix (dividing by w).</summary>
    public static Point ApplyPerspective(in Matrix4x4 m, Point p)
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
    /// Projects the front flap's asymmetric rounded rectangle (<c>14, 14, 18, 18</c> radii) through
    /// <paramref name="flapMatrix"/> into stage coordinates so <see cref="DrawingContext.DrawBackdrop"/>
    /// blurs the exact 3D-tilted trapezoid silhouette behind the glass flap.
    /// </summary>
    public static VectorPath BuildProjectedFlapPath(
        in Matrix4x4 flapMatrix,
        float width,
        float height,
        float topLeftRadius = 14f,
        float topRightRadius = 14f,
        float bottomRightRadius = 18f,
        float bottomLeftRadius = 18f)
    {
        const int arcSteps = 7;
        var pb = new PathBuilder();

        static void AddCornerArc(PathBuilder builder, in Matrix4x4 m, float cx, float cy, float r, float startAngle, float endAngle, bool first)
        {
            for (int i = 0; i <= arcSteps; i++)
            {
                float t = i / (float)arcSteps;
                float a = startAngle + (endAngle - startAngle) * t;
                var local = new Point(cx + r * MathF.Cos(a), cy + r * MathF.Sin(a));
                var projected = ApplyPerspective(in m, local);
                if (first && i == 0)
                {
                    builder.MoveTo(projected);
                }
                else
                {
                    builder.LineTo(projected);
                }
            }
        }

        // Top-left (180° -> 270°)
        AddCornerArc(pb, in flapMatrix, topLeftRadius, topLeftRadius, topLeftRadius, MathF.PI, MathF.PI * 1.5f, first: true);
        // Top-right (270° -> 360°)
        AddCornerArc(pb, in flapMatrix, width - topRightRadius, topRightRadius, topRightRadius, MathF.PI * 1.5f, MathF.PI * 2f, first: false);
        // Bottom-right (0° -> 90°)
        AddCornerArc(pb, in flapMatrix, width - bottomRightRadius, height - bottomRightRadius, bottomRightRadius, 0f, MathF.PI * 0.5f, first: false);
        // Bottom-left (90° -> 180°)
        AddCornerArc(pb, in flapMatrix, bottomLeftRadius, height - bottomLeftRadius, bottomLeftRadius, MathF.PI * 0.5f, MathF.PI, first: false);

        pb.Close();
        return pb.ToPath();
    }

    /// <summary>
    /// Builds one continuous folder back silhouette matching the official Arc back plate (<c>6 18 18 18</c> radii)
    /// seamlessly joined with the top-left tab (<c>74×20</c>, top radii <c>10 12 0 0</c> rising 12px above the body top).
    /// </summary>
    public static VectorPath BuildFolderBackPath(float width, float height, float inset)
    {
        float left = inset;
        float right = MathF.Max(left + 1f, width - inset);
        float top = inset;
        float bodyTop = (float)BackTabHeight + inset;
        float bottom = MathF.Max(bodyTop + 1f, height - inset);
        float tabRight = MathF.Min(right - 18f, (float)BackTabWidth - inset);

        const float rTabTl = 10f;
        const float rTabTr = 12f;
        const float rBodyTr = 18f;
        const float rBodyBr = 18f;
        const float rBodyBl = 18f;

        var pb = new PathBuilder();
        pb.MoveTo(left, top + rTabTl);
        // Top-left corner of tab: center (left + rTabTl, top + rTabTl), 180° -> 270°
        pb.AddArc(new Point(left + rTabTl, top + rTabTl), rTabTl, rTabTl, MathF.PI, MathF.PI * 0.5f, connect: true);
        pb.LineTo(tabRight - rTabTr, top);
        // Top-right corner of tab: center (tabRight - rTabTr, top + rTabTr), 270° -> 360°
        pb.AddArc(new Point(tabRight - rTabTr, top + rTabTr), rTabTr, rTabTr, MathF.PI * 1.5f, MathF.PI * 0.5f, connect: true);
        if (top + rTabTr < bodyTop)
        {
            pb.LineTo(tabRight, bodyTop);
        }
        pb.LineTo(right - rBodyTr, bodyTop);
        // Top-right corner of body: center (right - rBodyTr, bodyTop + rBodyTr), 270° -> 360°
        pb.AddArc(new Point(right - rBodyTr, bodyTop + rBodyTr), rBodyTr, rBodyTr, MathF.PI * 1.5f, MathF.PI * 0.5f, connect: true);
        pb.LineTo(right, bottom - rBodyBr);
        // Bottom-right corner of body: center (right - rBodyBr, bottom - rBodyBr), 0° -> 90°
        pb.AddArc(new Point(right - rBodyBr, bottom - rBodyBr), rBodyBr, rBodyBr, 0f, MathF.PI * 0.5f, connect: true);
        pb.LineTo(left + rBodyBl, bottom);
        // Bottom-left corner of body: center (left + rBodyBl, bottom - rBodyBl), 90° -> 180°
        pb.AddArc(new Point(left + rBodyBl, bottom - rBodyBl), rBodyBl, rBodyBl, MathF.PI * 0.5f, MathF.PI * 0.5f, connect: true);
        pb.Close();
        return pb.ToPath();
    }

    /// <summary>Horizontal inset from a corner radius at vertical offset <paramref name="y"/> for crisp top-edge highlight chords.</summary>
    public static float TopEdgeCornerInset(float radius, float y)
    {
        if (radius <= y)
        {
            return 0f;
        }
        float dy = radius - y;
        return radius - MathF.Sqrt(MathF.Max(0f, radius * radius - dy * dy));
    }
}
