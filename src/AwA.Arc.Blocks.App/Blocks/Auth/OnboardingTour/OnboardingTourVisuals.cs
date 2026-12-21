using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Blocks;

/// <summary>
/// Retained zero-allocation <see cref="DrawingSurface"/> painters for <see cref="OnboardingTour"/>:
/// iris spotlight scrim with <see cref="FillRule.EvenOdd"/> rounded-rect cutout, spring progress ring,
/// and stroke-drawn step checkmarks.
/// </summary>
internal sealed class OnboardingTourVisuals
{
    private static readonly Stroke s_haloOuterStroke = new(5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_haloInnerStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stepOutlineStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_ringTrackSm = new(2.4f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_ringTrackMd = new(3.0f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_ringArcSm = new(2.4f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_ringArcMd = new(3.0f, StrokeCap.Round, StrokeJoin.Round);

    private readonly PathBuilder _irisPath = new() { FillRule = FillRule.EvenOdd };
    private readonly PathBuilder _ringArc = new();
    private readonly PathBuilder _ringTick = new();
    private readonly PathBuilder _stepCheck = new();

    /// <summary>
    /// Paints the single-element iris spotlight scrim closing from the full frame onto the active target rect.
    /// </summary>
    public void PaintSpotlight(DrawingSurfacePaintContext ctx, OnboardingTourMotionEngine motion)
    {
        float opacity = motion.ScrimOpacity;
        if (opacity <= 0.004f) return;

        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f) return;

        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = tokens.IsDark;
        var dc = ctx.DrawingContext;

        var cutout = motion.IrisRect;
        float radius = MathF.Min(motion.IrisRadius, MathF.Min(cutout.Width, cutout.Height) * 0.5f);

        // Even-odd path: full frame outer rect minus rounded-rect iris cutout
        _irisPath.Clear();
        _irisPath.FillRule = FillRule.EvenOdd;
        _irisPath.AddRect(new Rect(box.Left, box.Top, box.Width, box.Height));
        if (cutout.Width > 1f && cutout.Height > 1f)
        {
            var localCutout = new Rect(
                box.Left + cutout.Left,
                box.Top + cutout.Top,
                cutout.Width,
                cutout.Height);
            _irisPath.AddRoundRect(new RoundRect(localCutout, MathF.Max(0f, radius)));
        }

        float scrimAlpha = (isDark ? 0.62f : 0.44f) * opacity;
        var scrimColor = new Color(
            isDark ? 0.02f : 0.05f,
            isDark ? 0.03f : 0.06f,
            isDark ? 0.06f : 0.10f,
            scrimAlpha);
        dc.FillPath(_irisPath.ToPathShared(), scrimColor);

        // Crisp accent halo stroke around the active cutout so the target pops cleanly in both themes
        if (cutout.Width > 2f && cutout.Height > 2f && cutout.Width < box.Width - 2f)
        {
            var localCutout = new Rect(
                box.Left + cutout.Left,
                box.Top + cutout.Top,
                cutout.Width,
                cutout.Height);
            var halo = new Color(tokens.Accent.R, tokens.Accent.G, tokens.Accent.B, 0.85f * opacity);
            var outerGlow = new Color(tokens.Accent.R, tokens.Accent.G, tokens.Accent.B, 0.24f * opacity);
            var cutoutRound = new RoundRect(localCutout, MathF.Max(0f, radius));
            dc.StrokeRoundRect(cutoutRound, outerGlow, s_haloOuterStroke);
            dc.StrokeRoundRect(cutoutRound, halo, s_haloInnerStroke);
        }
    }

    /// <summary>
    /// Paints the spring-filled circular progress ring with clockwise sweep and drawn completion checkmark.
    /// </summary>
    public void PaintProgressRing(DrawingSurfacePaintContext ctx, OnboardingTourMotionEngine motion)
    {
        var box = ctx.ContentBox;
        float size = MathF.Min(box.Width, box.Height);
        if (size <= 4f) return;

        var dc = ctx.DrawingContext;
        var center = box.Center;
        bool isSmall = size <= 28f;
        float strokeWidth = isSmall ? 2.4f : 3.0f;
        float radius = MathF.Max(3f, (size - strokeWidth) * 0.5f - 0.5f);

        var tokens = ArcThemeManager.PeekTokens();
        Color trackColor = tokens.ControlTrack;
        Color activeColor = motion.RingAllDone ? tokens.Success : tokens.Accent;

        // GPU analytic SDF ring track (avoids CPU StrokePath capsule tessellation)
        var ringRound = new RoundRect(new Rect(center.X - radius, center.Y - radius, radius * 2f, radius * 2f), radius);
        dc.StrokeRoundRect(ringRound, trackColor, isSmall ? s_ringTrackSm : s_ringTrackMd);

        float ratio = motion.RingRatio;
        if (ratio > 0.002f)
        {
            var roundStroke = isSmall ? s_ringArcSm : s_ringArcMd;
            if (ratio >= 0.998f)
            {
                dc.StrokeRoundRect(ringRound, activeColor, roundStroke);
            }
            else
            {
                _ringArc.Clear();
                _ringArc.AddArc(center, radius, radius, -MathF.PI * 0.5f, ratio * MathF.Tau);
                dc.StrokePath(_ringArc.ToPathShared(), activeColor, roundStroke);
            }
        }

        float tick = motion.RingTickProgress;
        if (tick > 0.005f)
        {
            PaintCheckStroke(dc, _ringTick, box, tick, activeColor, MathF.Max(1.5f, strokeWidth * 0.65f));
        }
    }

    /// <summary>
    /// Paints an individual step checkmark circle with smooth stroke-drawn check progress (0..1).
    /// </summary>
    public void PaintStepCheck(DrawingSurfacePaintContext ctx, float progress)
    {
        var box = ctx.ContentBox;
        float size = MathF.Min(box.Width, box.Height);
        if (size <= 4f) return;

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        var center = box.Center;
        float radius = (size - 2f) * 0.5f;
        float p = Math.Clamp(progress, 0f, 1f);

        var circleRound = new RoundRect(new Rect(center.X - radius, center.Y - radius, radius * 2f, radius * 2f), radius);

        if (p <= 0.005f)
        {
            dc.StrokeRoundRect(circleRound, tokens.BorderStrong, s_stepOutlineStroke);
            return;
        }

        // Fill circle with success tone via GPU analytic SDF fast path
        var fillColor = new Color(tokens.Success.R, tokens.Success.G, tokens.Success.B, Math.Clamp(p * 1.4f, 0f, 1f));
        dc.FillRoundRect(circleRound, fillColor);

        // Stroke-drawn checkmark inside
        PaintCheckStroke(dc, _stepCheck, box, p, tokens.AccentForeground, 1.75f);
    }

    private static void PaintCheckStroke(DrawingContext dc, PathBuilder builder, Rect box, float progress, Color color, float strokeWidth)
    {
        float size = MathF.Min(box.Width, box.Height);
        float t = 1f - MathF.Pow(1f - Math.Clamp(progress, 0f, 1f), 3f);
        float scale = size / 24f;
        float ox = box.Center.X - size * 0.5f;
        float oy = box.Center.Y - size * 0.5f;

        var p0 = new Point(ox + 7.2f * scale, oy + 12.4f * scale);
        var p1 = new Point(ox + 10.6f * scale, oy + 15.7f * scale);
        var p2 = new Point(ox + 17.0f * scale, oy + 8.8f * scale);

        float dx1 = p1.X - p0.X, dy1 = p1.Y - p0.Y;
        float dx2 = p2.X - p1.X, dy2 = p2.Y - p1.Y;
        float len1 = MathF.Sqrt(dx1 * dx1 + dy1 * dy1);
        float len2 = MathF.Sqrt(dx2 * dx2 + dy2 * dy2);
        float drawLen = (len1 + len2) * t;

        builder.Clear();
        builder.MoveTo(p0);
        if (drawLen <= len1)
        {
            float u = len1 > 0.001f ? drawLen / len1 : 1f;
            builder.LineTo(new Point(p0.X + dx1 * u, p0.Y + dy1 * u));
        }
        else
        {
            builder.LineTo(p1);
            float u = len2 > 0.001f ? (drawLen - len1) / len2 : 1f;
            builder.LineTo(new Point(p1.X + dx2 * u, p1.Y + dy2 * u));
        }

        dc.StrokePath(builder.ToPathShared(), color, new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round));
    }
}
