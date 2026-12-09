using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// High-craft luminous vector renderer for <see cref="ActivityRings"/> on AwAUI's <see cref="DrawingSurface"/>.
/// Draws concentric multi-ring arcs with seam-free OKLCH sweep gradients, over-100% multi-lap wrap-around with
/// curved leading-cap drop shadow constrained strictly to the ring track, start-cap directional arrow glyphs,
/// subtle tinted tracks, hover bloom + sibling dimming, and centered live metric readout — with zero DOM rebuilds.
/// </summary>
internal sealed class ActivityRingsPainter
{
    private const float TwelveOClockRad = -MathF.PI * 0.5f;
    private const float TwoPi = MathF.PI * 2f;

    private static readonly string[] s_fontFamilies = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly PathBuilder _arcBuilder = new();
    private readonly PathBuilder _arrowBuilder = new();
    private readonly List<VectorPath?> _circleCache = [];

    private Size _cachedSize;
    private float _cachedThickness = float.NaN;
    private float _cachedGap = float.NaN;
    private int _cachedCount = -1;

    // Cached center hover readout text layouts (rebuilt only when hovered ring text/color/size changes)
    private TextEngine? _lastTextEngine;
    private string? _lastPctText;
    private string? _lastLabelText;
    private float _lastPctSize = float.NaN;
    private float _lastLabelSize = float.NaN;
    private Color _lastPctColor;
    private Color _lastLabelColor;
    private TextLayout? _pctLayout;
    private TextLayout? _labelLayout;

    /// <summary>Paints all concentric rings onto the primary <see cref="DrawingSurface"/>.</summary>
    public void PaintRings(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect bounds,
        ActivityRingsModel model,
        float requestedThickness,
        float requestedGap,
        bool showStartArrows,
        ArcDesignTokens tokens)
    {
        var tracks = model.Tracks;
        int count = tracks.Count;
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= 4f || count == 0)
        {
            return;
        }

        ActivityRingsModel.ResolveGeometry(
            side,
            requestedThickness,
            requestedGap,
            count,
            out float outerRadius,
            out float thickness,
            out float gap);

        EnsureCircleCache(bounds, outerRadius, thickness, gap, count);

        var center = bounds.Center;
        float baseTrackOpacity = ActivityRingsModel.TrackOpacityFor(tokens.IsDark);
        Color overlapShadow = ActivityRingsModel.OverlapShadowColorFor(tokens.IsDark);
        var buttStroke = new Stroke(thickness, StrokeCap.Butt, StrokeJoin.Round);
        var roundStroke = new Stroke(thickness, StrokeCap.Round, StrokeJoin.Round);

        float innermostHoleRadius = outerRadius - (count - 1) * (thickness + gap) - thickness * 0.5f;

        for (int i = 0; i < count; i++)
        {
            float radius = ActivityRingsModel.RingRadius(outerRadius, thickness, gap, i);
            if (radius <= thickness * 0.5f)
            {
                break;
            }

            var track = tracks[i];
            Color baseColor = ArcSpecialParts.SeriesColor(tokens, i, track.ExplicitColor);
            var palette = ActivityRingsModel.DeriveRingPalette(baseColor, track.ExplicitEndColor, tokens.IsDark);

            float dimAlpha = (float)Math.Clamp(track.DimFactor, 0.15, 1.0);
            float emphasis = (float)Math.Clamp(track.Emphasis, 0.0, 1.0);
            bool useDimLayer = dimAlpha < 0.99f;
            float paintAlpha = useDimLayer ? 1.0f : dimAlpha;

            if (useDimLayer)
            {
                dc.PushLayer(new LayerOptions(dimAlpha, BlendMode.SrcOver, bounds));
            }

            // Lift ring luminosity subtly while hovered/focused
            Color startCol = ApplyEmphasis(palette.StartColor, emphasis, paintAlpha, tokens.IsDark);
            Color midCol = ApplyEmphasis(palette.MidColor, emphasis, paintAlpha, tokens.IsDark);
            Color endCol = ApplyEmphasis(palette.EndColor, emphasis, paintAlpha, tokens.IsDark);

            var circlePath = _circleCache[i];
            if (circlePath is null)
            {
                if (useDimLayer) dc.PopLayer();
                continue;
            }

            // 1. Subtle tinted background track
            Color trackColor = Oklch.WithAlpha(baseColor, baseTrackOpacity * paintAlpha);
            dc.StrokePath(circlePath, trackColor, buttStroke);

            // Delicate machined groove highlight on larger rings
            if (thickness >= 8f)
            {
                float grooveAlpha = (tokens.IsDark ? 0.055f : 0.04f) * paintAlpha;
                Color grooveColor = tokens.IsDark
                    ? new Color(1f, 1f, 1f, grooveAlpha)
                    : new Color(0f, 0f, 0f, grooveAlpha);
                dc.StrokePath(circlePath, grooveColor, new Stroke(MathF.Max(1f, thickness - 1.5f), StrokeCap.Butt, StrokeJoin.Round));
            }

            double progress = Math.Max(0.0, track.Shown);

            // 2. Soft luminous hover/focus bloom behind the active ring
            if (emphasis > 0.02f && progress > ActivityRingsModel.MinVisible)
            {
                float bloomAlpha = (tokens.IsDark ? 0.24f : 0.16f) * emphasis;
                Color bloomColor = Oklch.WithAlpha(palette.GlowColor, bloomAlpha);
                var bloomStroke = new Stroke(thickness + 5f * emphasis, StrokeCap.Round, StrokeJoin.Round);
                if (progress >= 1.0 - ActivityRingsModel.MinVisible)
                {
                    dc.StrokePath(circlePath, bloomColor, bloomStroke);
                }
                else
                {
                    double fracBloom = ActivityRingsModel.Fraction(progress);
                    if (fracBloom > ActivityRingsModel.MinVisible)
                    {
                        _arcBuilder.Clear();
                        _arcBuilder.AddArc(center, radius, radius, TwelveOClockRad, (float)(fracBloom * TwoPi));
                        dc.StrokePath(_arcBuilder.ToPath(), bloomColor, bloomStroke);
                    }
                }
            }

            // 3. Progress arc (partial first lap OR full + multi-lap wrap-around)
            if (progress > ActivityRingsModel.MinVisible)
            {
                double fraction = ActivityRingsModel.Fraction(progress);
                if (progress < 1.0 - ActivityRingsModel.MinVisible)
                {
                    PaintFirstLapArc(
                        dc,
                        center,
                        radius,
                        thickness,
                        fraction,
                        startCol,
                        midCol,
                        endCol,
                        buttStroke,
                        tokens.IsDark,
                        paintAlpha);
                }
                else
                {
                    PaintWrappedLaps(
                        dc,
                        circlePath,
                        center,
                        radius,
                        thickness,
                        progress,
                        fraction,
                        startCol,
                        midCol,
                        endCol,
                        overlapShadow,
                        buttStroke,
                        roundStroke,
                        tokens.IsDark,
                        paintAlpha);
                }
            }

            // 4. Start-cap directional arrow glyph at 12 o'clock (omitted on compact rings < 10 px)
            if (showStartArrows && thickness >= 10f)
            {
                float arrowVisibility = ComputeStartArrowVisibility(progress);
                if (arrowVisibility > 0.02f)
                {
                    Color arrowCol = progress > 0.02
                        ? Oklch.WithAlpha(palette.ArrowColor, palette.ArrowColor.A * arrowVisibility * paintAlpha)
                        : Oklch.WithAlpha(palette.ArrowEmptyColor, palette.ArrowEmptyColor.A * arrowVisibility * paintAlpha);
                    PaintStartArrow(dc, center.X, center.Y - radius, thickness, i, arrowCol);
                }
            }

            if (useDimLayer)
            {
                dc.PopLayer();
            }
        }

        // 5. Centered live metric readout on hover/focus (only when hollow center has comfortable room)
        if (textEngine is not null
            && model.ReadoutAlpha > 0.02
            && model.ReadoutRingIndex >= 0
            && model.ReadoutRingIndex < count
            && innermostHoleRadius >= 24f)
        {
            PaintCenterReadout(
                dc,
                textEngine,
                center,
                innermostHoleRadius,
                tracks[model.ReadoutRingIndex],
                model.ReadoutRingIndex,
                (float)model.ReadoutAlpha,
                tokens);
        }
    }

    /// <summary>Paints a crisp 16×16 miniature progress ring for one legend row (matching official <c>ArcRing</c>).</summary>
    public static void PaintLegendMiniRing(
        DrawingContext dc,
        Rect bounds,
        Color baseColor,
        Color? explicitEndColor,
        double shownProgress,
        float thickness,
        bool isDark,
        bool isHighlighted)
    {
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= thickness + 1f)
        {
            return;
        }

        var center = bounds.Center;
        float radius = (side - thickness) * 0.5f - 0.5f;
        if (radius <= 0.5f)
        {
            return;
        }

        var palette = ActivityRingsModel.DeriveRingPalette(baseColor, explicitEndColor, isDark);
        Color trackColor = Oklch.WithAlpha(baseColor, ActivityRingsModel.LegendTrackOpacity);

        var circlePb = new PathBuilder();
        circlePb.AddCircle(center, radius);
        var circlePath = circlePb.ToPath();
        dc.StrokePath(circlePath, trackColor, new Stroke(thickness, StrokeCap.Butt, StrokeJoin.Round));

        double clamped = Math.Clamp(shownProgress, 0.0, 1.0);
        if (clamped <= ActivityRingsModel.MinVisible)
        {
            return;
        }

        Color activeColor = isHighlighted ? palette.EndColor : baseColor;
        var roundStroke = new Stroke(thickness, StrokeCap.Round, StrokeJoin.Round);
        if (clamped >= 0.999)
        {
            dc.StrokePath(circlePath, activeColor, roundStroke);
            return;
        }

        var arcPb = new PathBuilder();
        arcPb.AddArc(center, radius, radius, TwelveOClockRad, (float)(clamped * TwoPi));
        dc.StrokePath(arcPb.ToPath(), activeColor, roundStroke);
    }

    /// <summary>
    /// Paints a partial first-lap arc (<c>0 &lt; fraction &lt; 1</c>) with a mathematically seam-free
    /// <see cref="ConicGradientBrush"/> sweep gradient and perfectly color-matched rounded start/end caps.
    /// </summary>
    private void PaintFirstLapArc(
        DrawingContext dc,
        Point center,
        float radius,
        float thickness,
        double fraction,
        Color startCol,
        Color midCol,
        Color endCol,
        Stroke buttStroke,
        bool isDark,
        float dimAlpha)
    {
        float capR = thickness * 0.5f;
        float startX = center.X;
        float startY = center.Y - radius;

        // Sliver too small for a clean arc body: draw a crisp start dot at 12 o'clock
        if (fraction <= 0.008)
        {
            dc.FillCircle(new Point(startX, startY), capR, startCol);
            return;
        }

        float sweepRad = (float)(fraction * TwoPi);
        float headAngle = TwelveOClockRad + sweepRad;
        float headX = center.X + MathF.Cos(headAngle) * radius;
        float headY = center.Y + MathF.Sin(headAngle) * radius;

        // 1. Start cap at 12 o'clock in exact startColor
        dc.FillCircle(new Point(startX, startY), capR, startCol);

        // 2. Butt-capped arc body inset by tiny epsilon at 12 o'clock so no AA pixel crosses the atan2 branch cut!
        float epsRad = MathF.Min(0.014f, sweepRad * 0.25f);
        float bodyStart = TwelveOClockRad + epsRad;
        float bodySweep = sweepRad - epsRad;
        if (fraction > 0.96)
        {
            // Also guard end edge from crossing back across 12 o'clock
            bodySweep = MathF.Max(0.01f, bodySweep - epsRad);
        }

        float sweepStartTurn = epsRad / TwoPi;
        float sweepEndTurn = MathF.Max(sweepStartTurn + 0.005f, (float)fraction);

        GradientStop[] stops =
        [
            new GradientStop(0f, startCol),
            new GradientStop(0.5f, midCol),
            new GradientStop(1f, endCol),
        ];
        var conic = new ConicGradientBrush(center, TwelveOClockRad, stops, SpreadMode.Pad, sweepStartTurn, sweepEndTurn);

        _arcBuilder.Clear();
        _arcBuilder.AddArc(center, radius, radius, bodyStart, bodySweep);
        dc.StrokePath(_arcBuilder.ToPath(), new Paint(conic), buttStroke);

        // 3. Leading rounded end cap in exact endColor
        dc.FillCircle(new Point(headX, headY), capR, endCol);

        // 4. Subtle specular sheen inside the leading cap (gives luminous Apple-Watch polish)
        PaintLeadingCapSheen(dc, headX, headY, capR, isDark, dimAlpha);
    }

    /// <summary>
    /// Paints a closed or over-100% multi-lap ring (<c>progress &gt;= 1</c>):
    /// continuous rotated sweep gradient around the lower lap anchored at <c>headAngle</c>,
    /// crisp curved drop shadow cast onto the lower lap immediately ahead of the leading cap
    /// (constrained strictly within the ring band), and luminous overlapping leading cap on top.
    /// </summary>
    private void PaintWrappedLaps(
        DrawingContext dc,
        VectorPath circlePath,
        Point center,
        float radius,
        float thickness,
        double progress,
        double fraction,
        Color startCol,
        Color midCol,
        Color endCol,
        Color overlapShadow,
        Stroke buttStroke,
        Stroke roundStroke,
        bool isDark,
        float dimAlpha)
    {
        bool hasOverlap = progress > 1.0 + ActivityRingsModel.MinVisible;
        float headAngle = hasOverlap && fraction < 1.0
            ? TwelveOClockRad + (float)(fraction * TwoPi)
            : TwelveOClockRad;

        // 1. Lower full lap: continuous sweep gradient starting just ahead of headAngle (startCol)
        //    and sweeping 360 deg clockwise up to endCol right at headAngle (ZERO seam at 12 o'clock!).
        GradientStop[] fullStops =
        [
            new GradientStop(0.00f, startCol),
            new GradientStop(0.45f, midCol),
            new GradientStop(0.85f, endCol),
            new GradientStop(1.00f, endCol),
        ];
        var fullBrush = new ConicGradientBrush(center, headAngle, fullStops, SpreadMode.Pad, 0f, 1f);
        dc.StrokePath(circlePath, new Paint(fullBrush), buttStroke);

        float capR = thickness * 0.5f;
        float headX = center.X + MathF.Cos(headAngle) * radius;
        float headY = center.Y + MathF.Sin(headAngle) * radius;

        if (!hasOverlap)
        {
            // Exactly closed (100%): subtle cap closure highlight at 12 o'clock
            dc.FillCircle(new Point(headX, headY), capR, endCol);
            PaintLeadingCapSheen(dc, headX, headY, capR, isDark, dimAlpha * 0.7f);
            return;
        }

        // 2. Curved leading-cap drop shadow cast ahead of headAngle onto the lower lap.
        //    Each shadow disk stays strictly inside the ring width (radius <= thickness * 0.495f)
        //    so it NEVER bleeds into the 3 px gap between concentric rings!
        float shadowBaseAlpha = overlapShadow.A * dimAlpha;
        float invRadius = 1f / MathF.Max(1f, radius);
        ReadOnlySpan<float> leadMultipliers = [0.10f, 0.21f, 0.34f, 0.48f];
        ReadOnlySpan<float> alphaWeights = [0.78f, 0.52f, 0.28f, 0.12f];
        ReadOnlySpan<float> radiusScales = [0.495f, 0.485f, 0.470f, 0.445f];

        for (int s = 0; s < leadMultipliers.Length; s++)
        {
            float dAngle = (thickness * leadMultipliers[s]) * invRadius;
            float sa = headAngle + dAngle;
            float sx = center.X + MathF.Cos(sa) * radius;
            float sy = center.Y + MathF.Sin(sa) * radius;
            Color sc = new(0f, 0f, 0f, Math.Clamp(shadowBaseAlpha * alphaWeights[s], 0f, 0.80f));
            dc.FillCircle(new Point(sx, sy), thickness * radiusScales[s], sc);
        }

        // 3. Crisp overlapping leading lap segment trailing ~26° behind headAngle + luminous rounded head cap
        float trailRad = MathF.Min(0.46f, MathF.Max(0.18f, (thickness * 1.45f) * invRadius));
        _arcBuilder.Clear();
        _arcBuilder.AddArc(center, radius, radius, headAngle - trailRad, trailRad);
        dc.StrokePath(_arcBuilder.ToPath(), endCol, roundStroke);

        // Crisp luminous head cap + subtle specular rim (extra brightness for 2+ full laps)
        Color lapHighlight = progress >= 2.0
            ? Oklch.MixOklab(endCol, Color.White, isDark ? 0.16 : 0.12)
            : endCol;
        dc.FillCircle(new Point(headX, headY), capR, lapHighlight);
        PaintLeadingCapSheen(dc, headX, headY, capR, isDark, dimAlpha);
    }

    private static void PaintLeadingCapSheen(DrawingContext dc, float hx, float hy, float capR, bool isDark, float dimAlpha)
    {
        if (capR < 4f)
        {
            return;
        }
        float sheenAlpha = (isDark ? 0.11f : 0.085f) * dimAlpha;
        var sheen = new RadialGradientBrush(
            new Point(hx - capR * 0.20f, hy - capR * 0.20f),
            capR * 0.85f,
            [
                new GradientStop(0f, new Color(1f, 1f, 1f, sheenAlpha)),
                new GradientStop(0.55f, new Color(1f, 1f, 1f, sheenAlpha * 0.20f)),
                new GradientStop(1f, new Color(1f, 1f, 1f, 0f)),
            ]);
        dc.FillCircle(new Point(hx, hy), capR * 0.85f, new Paint(sheen));
    }

    private static float ComputeStartArrowVisibility(double progress)
    {
        if (progress <= 1.0 + ActivityRingsModel.MinVisible)
        {
            return 1f;
        }
        // Fade start arrow smoothly out if the overlapping leading head is close to 12 o'clock
        double frac = ActivityRingsModel.Fraction(progress);
        double distToTop = Math.Min(frac, 1.0 - frac);
        if (distToTop < 0.08)
        {
            return 0f;
        }
        if (distToTop < 0.14)
        {
            return (float)((distToTop - 0.08) / 0.06) * 0.55f;
        }
        return 0.55f;
    }

    /// <summary>Draws Apple-Watch-inspired directional start-cap arrow glyphs centered at 12 o'clock.</summary>
    private void PaintStartArrow(DrawingContext dc, float x, float y, float thickness, int ringIndex, Color color)
    {
        float a = thickness * 0.24f;
        float sw = MathF.Max(1.25f, thickness * 0.115f);
        var stroke = new Stroke(sw, StrokeCap.Round, StrokeJoin.Round);

        _arrowBuilder.Clear();
        switch (ringIndex % 4)
        {
            case 0:
                // Move: crisp right arrow (→)
                _arrowBuilder.MoveTo(x - a, y);
                _arrowBuilder.LineTo(x + a, y);
                _arrowBuilder.MoveTo(x + a * 0.18f, y - a * 0.72f);
                _arrowBuilder.LineTo(x + a, y);
                _arrowBuilder.LineTo(x + a * 0.18f, y + a * 0.72f);
                break;

            case 1:
                // Exercise: crisp double forward chevron (») with distinct separation
                float gapX = a * 0.74f;
                float leftTail = x - a * 0.96f;
                float leftTip = x - a * 0.24f;
                _arrowBuilder.MoveTo(leftTail, y - a * 0.68f);
                _arrowBuilder.LineTo(leftTip, y);
                _arrowBuilder.LineTo(leftTail, y + a * 0.68f);
                _arrowBuilder.MoveTo(leftTail + gapX, y - a * 0.68f);
                _arrowBuilder.LineTo(leftTip + gapX, y);
                _arrowBuilder.LineTo(leftTail + gapX, y + a * 0.68f);
                break;

            case 2:
                // Stand: crisp upward arrow (↑)
                _arrowBuilder.MoveTo(x, y + a * 0.92f);
                _arrowBuilder.LineTo(x, y - a * 0.92f);
                _arrowBuilder.MoveTo(x - a * 0.68f, y - a * 0.16f);
                _arrowBuilder.LineTo(x, y - a * 0.92f);
                _arrowBuilder.LineTo(x + a * 0.68f, y - a * 0.16f);
                break;

            default:
                // Custom 4th+ ring: single right chevron (›)
                _arrowBuilder.MoveTo(x - a * 0.35f, y - a * 0.70f);
                _arrowBuilder.LineTo(x + a * 0.45f, y);
                _arrowBuilder.LineTo(x - a * 0.35f, y + a * 0.70f);
                break;
        }

        dc.StrokePath(_arrowBuilder.ToPath(), color, stroke);
    }

    /// <summary>Draws the live hovered/focused ring's percentage and short label inside the hollow center core.</summary>
    private void PaintCenterReadout(
        DrawingContext dc,
        TextEngine textEngine,
        Point center,
        float innerHoleRadius,
        ActivityRingsTrackState track,
        int ringIndex,
        float alpha,
        ArcDesignTokens tokens)
    {
        Color ringColor = ArcSpecialParts.SeriesColor(tokens, ringIndex, track.ExplicitColor);
        int pct = (int)Math.Round(ActivityRingsModel.ProgressOf(track.Value, track.Goal) * 100.0);
        string pctText = pct.ToString(CultureInfo.InvariantCulture) + "%";
        string labelText = track.Label.Length > 9
            ? track.Label.Substring(0, 8) + "…"
            : track.Label;

        float pctSize = Math.Clamp(innerHoleRadius * 0.44f, 11f, 20f);
        float labelSize = Math.Clamp(innerHoleRadius * 0.25f, 8.5f, 11.5f);
        Color pctColor = tokens.Foreground;
        Color labelColor = ringColor;

        EnsureReadoutLayouts(textEngine, pctText, labelText, pctSize, labelSize, pctColor, labelColor);
        if (_pctLayout is null || _labelLayout is null)
        {
            return;
        }

        float totalH = _pctLayout.Height + _labelLayout.Height + 1f;
        float topY = center.Y - totalH * 0.5f;

        Color effectivePct = Oklch.WithAlpha(pctColor, pctColor.A * alpha);
        Color effectiveLabel = Oklch.WithAlpha(labelColor, labelColor.A * alpha);

        _pctLayout.Paint(dc, new Point(center.X - _pctLayout.Width * 0.5f, topY), new Paint(effectivePct));
        _labelLayout.Paint(dc, new Point(center.X - _labelLayout.Width * 0.5f, topY + _pctLayout.Height + 1f), new Paint(effectiveLabel));
    }

    private void EnsureReadoutLayouts(
        TextEngine engine,
        string pctText,
        string labelText,
        float pctSize,
        float labelSize,
        Color pctColor,
        Color labelColor)
    {
        if (ReferenceEquals(_lastTextEngine, engine)
            && string.Equals(_lastPctText, pctText, StringComparison.Ordinal)
            && string.Equals(_lastLabelText, labelText, StringComparison.Ordinal)
            && _lastPctSize.Equals(pctSize)
            && _lastLabelSize.Equals(labelSize)
            && _lastPctColor == pctColor
            && _lastLabelColor == labelColor
            && _pctLayout is not null
            && _labelLayout is not null)
        {
            return;
        }

        _lastTextEngine = engine;
        _lastPctText = pctText;
        _lastLabelText = labelText;
        _lastPctSize = pctSize;
        _lastLabelSize = labelSize;
        _lastPctColor = pctColor;
        _lastLabelColor = labelColor;

        var pctStyle = new TextStyle
        {
            FontFamilies = s_fontFamilies,
            FontSize = pctSize,
            FontWeight = FontWeight.SemiBold,
            Color = pctColor,
            Features = s_tabularFeatures,
        };
        var labelStyle = new TextStyle
        {
            FontFamilies = s_fontFamilies,
            FontSize = labelSize,
            FontWeight = FontWeight.Medium,
            Color = labelColor,
        };

        _pctLayout = engine.CreateLayout(pctText, new ParagraphStyle { TextStyle = pctStyle, MaxLines = 1 }, float.PositiveInfinity);
        _labelLayout = engine.CreateLayout(labelText, new ParagraphStyle { TextStyle = labelStyle, MaxLines = 1 }, float.PositiveInfinity);
    }

    private void EnsureCircleCache(Rect bounds, float outerRadius, float thickness, float gap, int count)
    {
        if (_cachedSize == bounds.Size
            && _cachedThickness.Equals(thickness)
            && _cachedGap.Equals(gap)
            && _cachedCount == count)
        {
            return;
        }

        _cachedSize = bounds.Size;
        _cachedThickness = thickness;
        _cachedGap = gap;
        _cachedCount = count;

        _circleCache.Clear();
        var center = bounds.Center;
        for (int i = 0; i < count; i++)
        {
            float r = ActivityRingsModel.RingRadius(outerRadius, thickness, gap, i);
            if (r <= thickness * 0.5f)
            {
                _circleCache.Add(null);
                continue;
            }
            var pb = new PathBuilder();
            pb.AddCircle(center, r);
            _circleCache.Add(pb.ToPath());
        }
    }

    private static Color ApplyEmphasis(Color color, float emphasis, float alphaScale, bool isDark)
    {
        Color adjusted = emphasis > 0.01f
            ? Oklch.MixOklab(color, Color.White, emphasis * (isDark ? 0.14 : 0.10))
            : color;
        return Oklch.WithAlpha(adjusted, adjusted.A * alphaScale);
    }
}
