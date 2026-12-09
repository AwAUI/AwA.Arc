using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Vector painters for <see cref="ConfirmPopover"/> rendered on <see cref="DrawingSurface"/> elements with zero per-frame
/// DOM rebuilds:
/// <list type="bullet">
///   <item>Unified floating popover bubble + directional pointer caret with <c>ShadowFloating</c>, seamless <c>SurfaceRaised</c> fill, 1 px hairline border, and error rim pulse.</item>
///   <item>32 px circular semantic mark with tone tint, confirmed checkmark morph, and subtle accent sheen.</item>
///   <item>14 px smooth spinning async loader inside the confirm button.</item>
/// </list>
/// </summary>
internal static class ConfirmPopoverPainter
{
    private const float Kappa = 0.55228475f;

    /// <summary>
    /// Paints the unified popover surface and directional pointer caret.
    /// Drawn on a <see cref="DrawingSurface"/> with <c>ClipToBounds = false</c> so the floating shadow
    /// and directional caret extend crisply outside the panel bounds.
    /// </summary>
    public static void PaintSurface(
        DrawingContext dc,
        Rect bounds,
        float radius,
        ConfirmPopoverPlacement actualSide,
        bool showArrow,
        float arrowCenter,
        float errorPulse,
        ArcDesignTokens tokens)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        float clampedRadius = MathF.Min(MathF.Max(0f, radius), MathF.Min(bounds.Width, bounds.Height) * 0.5f);
        var cardShape = new RoundRect(bounds, clampedRadius);

        // 1. Arc ShadowFloating (matching ArcDesignTokens.ShadowFloating exactly)
        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(cardShape, new BoxShadow(0f, 22f, 55f, 0f, new Color(0f, 0f, 0f, 0.34f)));
        }
        else
        {
            dc.DrawBoxShadow(cardShape, new BoxShadow(0f, 20f, 48f, 0f, new Color(0f, 0f, 0f, 0.11f)));
            dc.DrawBoxShadow(cardShape, new BoxShadow(0f, 3f, 10f, 0f, new Color(0f, 0f, 0f, 0.04f)));
        }

        // 2. Unified card + directional caret fill (zero seam between caret and card body)
        var fillPath = BuildBubblePath(
            bounds,
            clampedRadius,
            actualSide,
            showArrow,
            arrowCenter,
            ConfirmPopoverTokens.ArrowWidth,
            ConfirmPopoverTokens.ArrowHeight,
            ConfirmPopoverTokens.ArrowFillet,
            ConfirmPopoverTokens.ArrowTipInset);

        dc.FillPath(fillPath, tokens.SurfaceRaised);

        // 3. Subtle dark-mode top rim highlight for elevated surface clarity
        if (tokens.IsDark)
        {
            var topHighlight = new RoundRect(bounds.Inflate(-0.5f), MathF.Max(0f, clampedRadius - 0.5f));
            dc.StrokeRoundRect(topHighlight, new Color(1f, 1f, 1f, 0.045f), new Stroke(1f));
        }

        // 4. Unified 1 px hairline perimeter border (follows around the caret with zero double-line seam)
        Color borderColor = errorPulse > 0.002f
            ? ArcSpecialParts.LerpColor(tokens.Border, tokens.Danger, Math.Clamp(errorPulse, 0f, 1f) * 0.85f)
            : tokens.Border;

        var strokeBounds = bounds.Inflate(-0.5f);
        if (strokeBounds.Width > 1f && strokeBounds.Height > 1f)
        {
            float strokeRadius = MathF.Max(0f, clampedRadius - 0.5f);
            var strokePath = BuildBubblePath(
                strokeBounds,
                strokeRadius,
                actualSide,
                showArrow,
                arrowCenter,
                MathF.Max(4f, ConfirmPopoverTokens.ArrowWidth - 0.6f),
                MathF.Max(2f, ConfirmPopoverTokens.ArrowHeight - 0.35f),
                ConfirmPopoverTokens.ArrowFillet,
                ConfirmPopoverTokens.ArrowTipInset);

            dc.StrokePath(strokePath, borderColor, new Stroke(1f, StrokeCap.Round, StrokeJoin.Round));
        }
    }

    /// <summary>
    /// Builds a single closed clockwise <see cref="VectorPath"/> combining the rounded popover card
    /// and an organically filleted directional pointer caret on the edge facing the trigger.
    /// </summary>
    public static VectorPath BuildBubblePath(
        Rect rect,
        float radius,
        ConfirmPopoverPlacement actualSide,
        bool showArrow,
        float arrowCenter,
        float arrowWidth,
        float arrowHeight,
        float fillet,
        float tipInset)
    {
        float x0 = rect.X;
        float y0 = rect.Y;
        float x1 = rect.Right;
        float y1 = rect.Bottom;
        float r = MathF.Min(MathF.Max(0f, radius), MathF.Min(rect.Width, rect.Height) * 0.5f);
        float k = r * Kappa;

        float halfW = arrowWidth * 0.5f;
        float slopeLen = MathF.Sqrt(halfW * halfW + arrowHeight * arrowHeight);
        float ux = slopeLen > 0.001f ? halfW / slopeLen : 0.707f;
        float uy = slopeLen > 0.001f ? arrowHeight / slopeLen : 0.707f;
        float baseDx = fillet * ux;
        float baseDy = fillet * uy;
        float tipDx = tipInset * ux;
        float tipDy = tipInset * uy;

        bool topCaret = showArrow && actualSide == ConfirmPopoverPlacement.Bottom;
        bool rightCaret = showArrow && actualSide == ConfirmPopoverPlacement.Left;
        bool bottomCaret = showArrow && actualSide == ConfirmPopoverPlacement.Top;
        bool leftCaret = showArrow && actualSide == ConfirmPopoverPlacement.Right;

        // Ensure caret fits comfortably between the two rounded corners of its edge
        float horizRoom = rect.Width - 2f * (r + halfW + fillet);
        float vertRoom = rect.Height - 2f * (r + halfW + fillet);
        if (horizRoom < 2f)
        {
            topCaret = false;
            bottomCaret = false;
        }
        if (vertRoom < 2f)
        {
            leftCaret = false;
            rightCaret = false;
        }

        var pb = new PathBuilder();
        pb.MoveTo(x0 + r, y0);

        // Top edge (left -> right)
        if (topCaret)
        {
            float cx = Math.Clamp(arrowCenter, x0 + r + halfW + fillet, x1 - r - halfW - fillet);
            pb.LineTo(cx - halfW - fillet, y0);
            pb.QuadTo(new Point(cx - halfW, y0), new Point(cx - halfW + baseDx, y0 - baseDy));
            pb.LineTo(cx - tipDx, y0 - arrowHeight + tipDy);
            pb.QuadTo(new Point(cx, y0 - arrowHeight), new Point(cx + tipDx, y0 - arrowHeight + tipDy));
            pb.LineTo(cx + halfW - baseDx, y0 - baseDy);
            pb.QuadTo(new Point(cx + halfW, y0), new Point(cx + halfW + fillet, y0));
        }
        pb.LineTo(x1 - r, y0);

        // Top-right corner
        if (r > 0.01f)
        {
            pb.CubicTo(new Point(x1 - r + k, y0), new Point(x1, y0 + r - k), new Point(x1, y0 + r));
        }

        // Right edge (top -> bottom)
        if (rightCaret)
        {
            float cy = Math.Clamp(arrowCenter, y0 + r + halfW + fillet, y1 - r - halfW - fillet);
            pb.LineTo(x1, cy - halfW - fillet);
            pb.QuadTo(new Point(x1, cy - halfW), new Point(x1 + baseDy, cy - halfW + baseDx));
            pb.LineTo(x1 + arrowHeight - tipDy, cy - tipDx);
            pb.QuadTo(new Point(x1 + arrowHeight, cy), new Point(x1 + arrowHeight - tipDy, cy + tipDx));
            pb.LineTo(x1 + baseDy, cy + halfW - baseDx);
            pb.QuadTo(new Point(x1, cy + halfW), new Point(x1, cy + halfW + fillet));
        }
        pb.LineTo(x1, y1 - r);

        // Bottom-right corner
        if (r > 0.01f)
        {
            pb.CubicTo(new Point(x1, y1 - r + k), new Point(x1 - r + k, y1), new Point(x1 - r, y1));
        }

        // Bottom edge (right -> left)
        if (bottomCaret)
        {
            float cx = Math.Clamp(arrowCenter, x0 + r + halfW + fillet, x1 - r - halfW - fillet);
            pb.LineTo(cx + halfW + fillet, y1);
            pb.QuadTo(new Point(cx + halfW, y1), new Point(cx + halfW - baseDx, y1 + baseDy));
            pb.LineTo(cx + tipDx, y1 + arrowHeight - tipDy);
            pb.QuadTo(new Point(cx, y1 + arrowHeight), new Point(cx - tipDx, y1 + arrowHeight - tipDy));
            pb.LineTo(cx - halfW + baseDx, y1 + baseDy);
            pb.QuadTo(new Point(cx - halfW, y1), new Point(cx - halfW - fillet, y1));
        }
        pb.LineTo(x0 + r, y1);

        // Bottom-left corner
        if (r > 0.01f)
        {
            pb.CubicTo(new Point(x0 + r - k, y1), new Point(x0, y1 - r + k), new Point(x0, y1 - r));
        }

        // Left edge (bottom -> top)
        if (leftCaret)
        {
            float cy = Math.Clamp(arrowCenter, y0 + r + halfW + fillet, y1 - r - halfW - fillet);
            pb.LineTo(x0, cy + halfW + fillet);
            pb.QuadTo(new Point(x0, cy + halfW), new Point(x0 - baseDy, cy + halfW - baseDx));
            pb.LineTo(x0 - arrowHeight + tipDy, cy + tipDx);
            pb.QuadTo(new Point(x0 - arrowHeight, cy), new Point(x0 - arrowHeight + tipDy, cy - tipDx));
            pb.LineTo(x0 - baseDy, cy - halfW + baseDx);
            pb.QuadTo(new Point(x0, cy - halfW), new Point(x0, cy - halfW - fillet));
        }
        pb.LineTo(x0, y0 + r);

        // Top-left corner
        if (r > 0.01f)
        {
            pb.CubicTo(new Point(x0, y0 + r - k), new Point(x0 + r - k, y0), new Point(x0 + r, y0));
        }

        pb.Close();
        return pb.ToPath();
    }

    /// <summary>
    /// Paints the 32 px circular semantic mark background, optional error rim pulse, and confirmed checkmark morph.
    /// </summary>
    public static void PaintMark(
        DrawingContext dc,
        Rect box,
        ConfirmPopoverTone tone,
        float errorPulse,
        float confirmFlash,
        ArcDesignTokens tokens)
    {
        float size = MathF.Min(box.Width, box.Height);
        if (size <= 2f) return;

        float cx = box.X + box.Width * 0.5f;
        float cy = box.Y + box.Height * 0.5f;
        float radius = size * 0.5f;

        (Color baseBg, Color baseRing) = tone switch
        {
            ConfirmPopoverTone.Destructive => (tokens.DangerSubtle, tokens.Danger),
            ConfirmPopoverTone.Warning => (tokens.WarningSubtle, tokens.Warning),
            ConfirmPopoverTone.Neutral => (tokens.SurfaceMuted, tokens.BorderStrong),
            _ => (tokens.AccentSubtle, tokens.Accent),
        };

        Color bg = confirmFlash > 0.002f
            ? ArcSpecialParts.LerpColor(baseBg, tokens.SuccessSubtle, confirmFlash)
            : baseBg;

        ArcSpecialParts.DrawCircle(dc, cx, cy, radius, bg);

        if (errorPulse > 0.002f)
        {
            float ringAlpha = Math.Clamp(errorPulse, 0f, 1f) * 0.55f;
            ArcSpecialParts.StrokeCircle(dc, cx, cy, radius - 0.75f, ArcSpecialParts.WithAlpha(tokens.Danger, ringAlpha), new Stroke(1.5f));
        }
        else if (confirmFlash > 0.002f)
        {
            // Draw crisp checkmark morph inside the 32px mark on confirmation
            float unit = ConfirmPopoverTokens.MarkGlyphSize / 24f;
            var checkStroke = new Stroke(2.1f, StrokeCap.Round, StrokeJoin.Round);
            var pb = new PathBuilder();
            pb.MoveTo(cx + (5f - 12f) * unit, cy + (12.5f - 12f) * unit);
            pb.LineTo(cx + (10f - 12f) * unit, cy + (17.5f - 12f) * unit);
            pb.LineTo(cx + (19.5f - 12f) * unit, cy + (7.5f - 12f) * unit);
            dc.StrokePath(pb.ToPath(), ArcSpecialParts.WithAlpha(tokens.Success, confirmFlash), checkStroke);
        }
        else if (tone == ConfirmPopoverTone.Neutral)
        {
            ArcSpecialParts.StrokeCircle(dc, cx, cy, radius - 0.5f, ArcSpecialParts.WithAlpha(baseRing, 0.35f), new Stroke(1f));
        }
    }

    /// <summary>Paints the smooth 14 × 14 spinning loader inside the confirm button while <c>ConfirmHandler</c> runs.</summary>
    public static void PaintSpinner(
        DrawingContext dc,
        Rect box,
        double angleRad,
        float opacity,
        Color color)
    {
        if (opacity <= 0.002f) return;
        float size = MathF.Min(box.Width, box.Height);
        if (size <= 2f) return;

        float cx = box.X + box.Width * 0.5f;
        float cy = box.Y + box.Height * 0.5f;
        float radius = size * 0.5f - 1.4f;
        var stroke = new Stroke(1.75f, StrokeCap.Round, StrokeJoin.Round);

        ArcSpecialParts.StrokeCircle(dc, cx, cy, radius, ArcSpecialParts.WithAlpha(color, color.A * 0.24f * opacity), stroke);

        var arc = ArcSpecialParts.BuildArcPath(cx, cy, radius, angleRad, Math.PI * 1.42, segments: 32);
        dc.StrokePath(arc, ArcSpecialParts.WithAlpha(color, color.A * opacity), stroke);
    }
}
