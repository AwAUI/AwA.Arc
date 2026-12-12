using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Zero-allocation vector painters for <see cref="CelebrateButton"/>:
/// 1) Multi-shape 3D-tumbling confetti layer (<see cref="ConfettiShape.Ribbon"/>, <see cref="ConfettiShape.Square"/>,
///    <see cref="ConfettiShape.Circle"/>, <see cref="ConfettiShape.Triangle"/>) clipped to the official reach bounds.
/// 2) Exact 14 px, 1 px thickness three-quarter open ring <c>ArcSpinner</c>.
/// </summary>
internal static class CelebrateConfettiPainter
{
    private static readonly VectorPath s_triangle = BuildTriangle();
    private static readonly VectorPath s_spinnerRing = BuildSpinnerRing(
        (float)CelebrateConfettiMath.SpinnerSize,
        (float)CelebrateConfettiMath.SpinnerThickness);
    private static readonly Stroke s_spinnerStroke = new((float)CelebrateConfettiMath.SpinnerThickness);

    /// <summary>Draws every live confetti piece past the button's bounds, clipped to the official reach box.</summary>
    public static void DrawConfetti(
        DrawingContext dc,
        Rect buttonBox,
        ReadOnlySpan<ConfettiPiece> pieces,
        Color[] palette,
        float reachSide,
        float reachTop,
        float reachBottom)
    {
        if (pieces.Length == 0 || palette.Length == 0)
        {
            return;
        }

        var clipArea = new Rect(
            buttonBox.X - reachSide,
            buttonBox.Y - reachTop,
            buttonBox.Width + (2f * reachSide),
            buttonBox.Height + reachTop + reachBottom);

        dc.Save();
        dc.ClipRect(clipArea);

        for (int i = 0; i < pieces.Length; i++)
        {
            ref readonly var p = ref pieces[i];
            double alpha = CelebrateConfettiMath.Alpha(in p);
            double grow = CelebrateConfettiMath.Grow(in p);
            if (alpha <= 0.0 || grow <= 0.0)
            {
                continue;
            }

            Color baseCol = palette[Math.Min((int)p.Color, palette.Length - 1)];
            Color fill = ArcColor.WithOpacity(baseCol, alpha);
            float px = buttonBox.X + (float)p.X;
            float py = buttonBox.Y + (float)p.Y;

            if (p.Shape == ConfettiShape.Circle)
            {
                float radius = (float)(p.Width * 0.5 * grow);
                dc.FillCircle(new Point(px, py), radius, fill);
                continue;
            }

            double squash = Math.Cos(p.Flip);
            squash = squash < 0.0 ? Math.Min(squash, -0.06) : Math.Max(squash, 0.06);

            Matrix3x2 transform =
                Matrix3x2.CreateScale((float)grow, (float)(grow * squash)) *
                Matrix3x2.CreateRotation((float)p.Rotation) *
                Matrix3x2.CreateTranslation(px, py);

            dc.Save();
            dc.Transform(in transform);

            switch (p.Shape)
            {
                case ConfettiShape.Ribbon:
                {
                    float w = (float)p.Width;
                    float h = (float)p.Height;
                    dc.FillRoundRect(new RoundRect(new Rect(-w * 0.5f, -h * 0.5f, w, h), h * 0.5f), fill);
                    break;
                }
                case ConfettiShape.Square:
                {
                    float w = (float)p.Width;
                    float h = (float)p.Height;
                    dc.FillRoundRect(new RoundRect(new Rect(-w * 0.5f, -h * 0.5f, w, h), 1.5f), fill);
                    break;
                }
                default:
                {
                    float s = (float)p.Width;
                    Matrix3x2 scale = Matrix3x2.CreateScale(s, s);
                    dc.Transform(in scale);
                    dc.FillPath(s_triangle, fill);
                    break;
                }
            }

            dc.Restore();
        }

        dc.Restore();
    }

    /// <summary>Draws the 14 px, 1 px thickness three-quarter Arc spinner ring.</summary>
    public static void DrawSpinner(
        DrawingContext dc,
        Rect contentBox,
        Color foreground,
        double angleDegrees,
        double opacity)
    {
        if (contentBox.Width <= 0f || contentBox.Height <= 0f || opacity <= 0.001)
        {
            return;
        }

        Color ink = ArcColor.WithOpacity(foreground, opacity);
        float cx = contentBox.Center.X;
        float cy = contentBox.Center.Y;
        float rad = (float)(angleDegrees * Math.PI / 180.0);

        dc.Save();
        Matrix3x2 xform = Matrix3x2.CreateRotation(rad) * Matrix3x2.CreateTranslation(cx, cy);
        dc.Transform(in xform);
        dc.StrokePath(s_spinnerRing, ink, s_spinnerStroke);
        dc.Restore();
    }

    /// <summary>An equilateral triangle of side 1 centred on its centroid.</summary>
    private static VectorPath BuildTriangle()
    {
        float h = MathF.Sqrt(3f) * 0.5f;
        var pb = new PathBuilder();
        pb.MoveTo(0f, -h * 2f / 3f);
        pb.LineTo(0.5f, h / 3f);
        pb.LineTo(-0.5f, h / 3f);
        pb.Close();
        return pb.ToPath();
    }

    /// <summary>Three-quarter open ring centred at the origin (open right quarter from -45° to +45°).</summary>
    private static VectorPath BuildSpinnerRing(float size, float thickness)
    {
        float radius = (size - thickness) * 0.5f;
        return ArcSpecialParts.BuildArcPath(
            cx: 0f,
            cy: 0f,
            radius: radius,
            startAngleRad: Math.PI * 0.25,
            sweepAngleRad: Math.PI * 1.5,
            segments: 36);
    }
}
