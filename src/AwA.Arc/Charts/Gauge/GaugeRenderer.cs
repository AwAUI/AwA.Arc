using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// High-performance zero-allocation retained vector &amp; typography renderer for <see cref="Gauge"/>
/// on AwAUI's <see cref="DrawingSurface"/>, reproducing official <c>TKCode.Arc/Charts/Gauge</c> 1:1
/// with cached static track/band/tick/target geometry, shared <see cref="PathBuilder"/> for live arcs,
/// cached per-glyph rolling-digit <see cref="TextLayout"/>s, and OKLab color interpolation.
/// </summary>
internal sealed class GaugeRenderer
{
    private static readonly string[] s_displayFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly string[] s_glyphStrings = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "-", ".", ","];

    private readonly record struct TextCacheKey(
        string Text,
        int SizeTenth,
        FontWeight Weight,
        bool Display,
        bool Tabular,
        int MaxWidth);

    private readonly record struct GeomCacheKey(
        float CenterX,
        float CenterY,
        float Radius,
        float Thickness,
        float StartRad,
        float SweepRad);

    private readonly PathBuilder _arcBuilder = new();
    private readonly PathBuilder _needleBuilder = new();
    private readonly List<(VectorPath Path, GaugeThreshold Band)> _bandPaths = new(8);
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new(32);

    // Single-glyph cache for '0'..'9', '-', '.', ',' at current display digit size (zero allocations while counting!)
    private readonly TextLayout?[] _glyphLayouts = new TextLayout?[13];
    private TextEngine? _lastTextEngine;
    private float _cachedGlyphFontSize = float.NaN;
    private float _cachedDigitHeight;
    private float _cachedDigitBaseline;

    // Static cached geometry (rebuilt only when dimensions / thresholds / ticks / target change)
    private GeomCacheKey _trackKey;
    private VectorPath? _trackPath;

    private (GeomCacheKey Geom, int BandsVersion, double Min, double SafeMax) _bandsKey;
    private VectorPath? _bandBoundaryTicksPath;

    private (GeomCacheKey Geom, int TickCount, int BandsVersion, double Min, double SafeMax) _ticksKey;
    private VectorPath? _minorTicksPath;
    private VectorPath? _majorTicksPath;

    private (GeomCacheKey Geom, double Target, double Min, double SafeMax) _targetKey;
    private VectorPath? _targetPath;
    private bool _hasTargetKey;

    private VectorPath? _unitCirclePath;

    // Last rendered visual metrics exposed for 1:1 fidelity tests
    public Point LastDialCenter { get; private set; }
    public Rect LastReadoutInk { get; private set; }

    public readonly struct PaintOptions
    {
        public required bool ShowThresholdBands { get; init; }
        public required bool ShowTicks { get; init; }
        public required int TickCount { get; init; }
        public required double? Target { get; init; }
        public required bool ShowNeedle { get; init; }
        public required Color? TrackColorOverride { get; init; }
        public required bool IsFocused { get; init; }
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect contentBox,
        in GaugeMath.DialGeometry baseGeom,
        GaugeEngine engine,
        ArcDesignTokens tokens,
        in PaintOptions options)
    {
        if (contentBox.Width <= 1f || contentBox.Height <= 1f)
        {
            return;
        }

        SyncTextEngine(textEngine);

        // Anchor the dial horizontally centered inside the contentBox (usually exact match)
        float ox = contentBox.X + (contentBox.Width - baseGeom.SurfaceWidth) * 0.5f;
        float oy = contentBox.Y;
        float cx = ox + baseGeom.CenterX;
        float cy = oy + baseGeom.CenterY;
        var center = new Point(cx, cy);
        LastDialCenter = center;

        var geomKey = new GeomCacheKey(cx, cy, baseGeom.Radius, baseGeom.Thickness, baseGeom.StartRad, baseGeom.SweepRad);
        EnsureTrackPath(in geomKey);

        Color ringColor = engine.CurrentRingColor;
        var roundStroke = new Stroke(baseGeom.Thickness, StrokeCap.Round, StrokeJoin.Round);

        // 1. Background track (TKCode.Arc: ring color at 13% opacity, or explicit TrackColorOverride)
        Color trackColor = options.TrackColorOverride ?? ArcColor.WithOpacity(ringColor, GaugeMath.TrackOpacity);
        if (_trackPath is not null && trackColor.A > 0.001f)
        {
            dc.StrokePath(_trackPath, trackColor, roundStroke);
        }

        // 2. Optional threshold color bands along the arc track
        if (options.ShowThresholdBands && engine.SortedBands.Count > 0)
        {
            EnsureBandPaths(in geomKey, engine);
            double bandOpacity = tokens.IsDark ? 0.28 : 0.22;
            var bandStroke = new Stroke(baseGeom.Thickness, StrokeCap.Butt, StrokeJoin.Round);
            for (int i = 0; i < _bandPaths.Count; i++)
            {
                var (path, band) = _bandPaths[i];
                Color bc = engine.ResolveBandColor(band, tokens);
                // Slightly boost opacity of the hovered threshold band during pointer inspection
                double alpha = bandOpacity;
                if (engine.HoverAlpha > 0.01 && ReferenceEquals(engine.HoveredInfo?.Threshold, band))
                {
                    alpha += 0.14 * engine.HoverAlpha;
                }
                dc.StrokePath(path, ArcColor.WithOpacity(bc, alpha), bandStroke);
            }

            if (_bandBoundaryTicksPath is not null)
            {
                dc.StrokePath(
                    _bandBoundaryTicksPath,
                    ArcColor.WithOpacity(tokens.Surface, 0.85),
                    new Stroke(MathF.Max(1.5f, baseGeom.Scale * 1.4f), StrokeCap.Butt, StrokeJoin.Round));
            }
        }

        // 3. Optional scale tick markers along the inner rim of the ring
        if (options.ShowTicks && options.TickCount > 0)
        {
            EnsureTickPaths(in geomKey, options.TickCount, engine);
            if (_minorTicksPath is not null)
            {
                dc.StrokePath(
                    _minorTicksPath,
                    ArcColor.WithOpacity(tokens.Foreground, tokens.IsDark ? 0.22 : 0.18),
                    new Stroke(MathF.Max(1f, baseGeom.Scale * 0.9f), StrokeCap.Round, StrokeJoin.Round));
            }
            if (_majorTicksPath is not null)
            {
                dc.StrokePath(
                    _majorTicksPath,
                    ArcColor.WithOpacity(tokens.TextSecondary, 0.55),
                    new Stroke(MathF.Max(1.35f, baseGeom.Scale * 1.25f), StrokeCap.Round, StrokeJoin.Round));
            }
        }

        // 4. Active progress arc with rounded caps and TKCode.Arc leading cap fade-in over [0..0.02]
        double sweep = Math.Clamp(engine.DrawnSweep, 0.0, 1.0);
        double capOpacity = Math.Clamp(sweep / GaugeMath.CapFadeSweep, 0.0, 1.0);
        if (capOpacity > 0.001)
        {
            float fillSweepRad = MathF.Max(0.0005f, (float)(baseGeom.SweepRad * sweep));
            _arcBuilder.Clear();
            _arcBuilder.AddArc(center, baseGeom.Radius, baseGeom.Radius, baseGeom.StartRad, fillSweepRad);
            Color fillColor = capOpacity >= 0.999
                ? ringColor
                : ArcColor.WithOpacity(ringColor, capOpacity);
            dc.StrokePath(_arcBuilder.ToPathShared(), fillColor, roundStroke);
        }

        // 5. Optional target benchmark notch straddling the ring
        if (options.Target.HasValue && double.IsFinite(options.Target.Value))
        {
            EnsureTargetPath(in geomKey, options.Target.Value, engine.Min, engine.SafeMax);
            if (_targetPath is not null)
            {
                float notchW = MathF.Max(2f, baseGeom.Scale * 2.0f);
                dc.StrokePath(
                    _targetPath,
                    ArcColor.WithOpacity(tokens.Surface, 0.92),
                    new Stroke(notchW + 2.5f, StrokeCap.Round, StrokeJoin.Round));
                dc.StrokePath(
                    _targetPath,
                    tokens.Foreground,
                    new Stroke(notchW, StrokeCap.Round, StrokeJoin.Round));
            }
        }

        // 6. Optional precision needle / pointer indicator riding the live sweep angle
        if (options.ShowNeedle)
        {
            DrawNeedle(dc, center, in baseGeom, sweep, ringColor, tokens);
        }

        // 7. Interactive hover inspection marker pip along the ring
        if (engine.HoverAlpha > 0.005)
        {
            DrawHoverMarker(dc, center, in baseGeom, engine, tokens);
        }

        // 8. Keyboard focus ring around the outer dial
        if (options.IsFocused)
        {
            float focusR = baseGeom.Radius + baseGeom.Thickness * 0.5f + 3f;
            _arcBuilder.Clear();
            _arcBuilder.AddArc(center, focusR, focusR, baseGeom.StartRad, baseGeom.SweepRad);
            dc.StrokePath(
                _arcBuilder.ToPathShared(),
                tokens.FocusRing,
                new Stroke(2f, StrokeCap.Round, StrokeJoin.Round));
        }

        // 9. Typography: centered rolling digits + unit + BlurSwap status + caption below dial
        if (textEngine is not null)
        {
            DrawReadout(dc, textEngine, center, ox, oy, in baseGeom, engine, tokens);
            DrawCaption(dc, textEngine, ox, oy, in baseGeom, engine, tokens);
            if (engine.HoverAlpha > 0.01 && !string.IsNullOrEmpty(engine.HoverPillText))
            {
                DrawHoverPill(dc, textEngine, center, oy, in baseGeom, engine, tokens);
            }
        }
    }

    // ---- Needle & Hover Marker ---------------------------------------------------------------

    private void DrawNeedle(
        DrawingContext dc,
        Point center,
        in GaugeMath.DialGeometry geom,
        double sweep,
        Color ringColor,
        ArcDesignTokens tokens)
    {
        double angleDeg = geom.StartAngleDeg + Math.Clamp(sweep, 0.0, 1.0) * geom.SweepAngleDeg;
        float innerR = MathF.Max(8f, geom.Radius - geom.Thickness * 0.72f);
        float outerR = geom.Radius + geom.Thickness * 0.48f;
        var pInner = GaugeMath.PointOnRing(center.X, center.Y, innerR, angleDeg);
        var pOuter = GaugeMath.PointOnRing(center.X, center.Y, outerR, angleDeg);
        var pMid = GaugeMath.PointOnRing(center.X, center.Y, geom.Radius, angleDeg);

        _needleBuilder.Clear();
        _needleBuilder.MoveTo(pInner);
        _needleBuilder.LineTo(pOuter);
        var needlePath = _needleBuilder.ToPathShared();

        float stemW = MathF.Max(2f, geom.Scale * 2.1f);
        dc.StrokePath(needlePath, ArcColor.WithOpacity(tokens.Surface, 0.92), new Stroke(stemW + 2.4f, StrokeCap.Round, StrokeJoin.Round));
        dc.StrokePath(needlePath, tokens.Foreground, new Stroke(stemW, StrokeCap.Round, StrokeJoin.Round));

        // Crisp hub dot sitting on the arc centerline
        float dotR = MathF.Max(2.6f, geom.Thickness * 0.28f);
        DrawCircle(dc, pMid, dotR + 1.4f, tokens.Surface);
        DrawCircle(dc, pMid, dotR, ringColor);
    }

    private void DrawHoverMarker(
        DrawingContext dc,
        Point center,
        in GaugeMath.DialGeometry geom,
        GaugeEngine engine,
        ArcDesignTokens tokens)
    {
        double alpha = Math.Clamp(engine.HoverAlpha, 0.0, 1.0);
        double frac = Math.Clamp(engine.AnimatedHoverFraction, 0.0, 1.0);
        double angleDeg = geom.StartAngleDeg + frac * geom.SweepAngleDeg;
        var pt = GaugeMath.PointOnRing(center.X, center.Y, geom.Radius, angleDeg);

        Color hoverColor = engine.HoveredInfo?.Threshold is { } band
            ? engine.ResolveBandColor(band, tokens)
            : engine.CurrentRingColor;

        float haloR = geom.Thickness * 0.56f + 2.5f;
        float coreR = MathF.Max(3f, geom.Thickness * 0.34f);
        DrawCircle(dc, pt, haloR, ArcColor.WithOpacity(hoverColor, 0.22 * alpha));
        DrawCircle(dc, pt, coreR + 1.6f, ArcColor.WithOpacity(tokens.Surface, 0.96 * alpha));
        DrawCircle(dc, pt, coreR, ArcColor.WithOpacity(hoverColor, alpha));
    }

    private void DrawHoverPill(
        DrawingContext dc,
        TextEngine textEngine,
        Point center,
        float oy,
        in GaugeMath.DialGeometry geom,
        GaugeEngine engine,
        ArcDesignTokens tokens)
    {
        double alpha = Math.Clamp(engine.HoverAlpha, 0.0, 1.0);
        float pillFont = MathF.Max(10f, geom.StatusFontSize * 0.92f);
        var layout = GetCachedLayout(textEngine, engine.HoverPillText, pillFont, FontWeight.Medium, display: false, tabular: true, maxWidth: geom.DialWidth * 0.92f);

        float padX = 8f;
        float padY = 3.5f;
        float pillW = layout.Width + padX * 2f;
        float pillH = layout.Height + padY * 2f;
        float pillX = center.X - pillW * 0.5f;
        float pillY = oy + geom.DialHeight - pillH - 2f;
        var rect = new Rect(pillX, pillY, pillW, pillH);
        var rr = new RoundRect(rect, pillH * 0.5f);

        dc.FillRoundRect(rr, ArcColor.WithOpacity(tokens.SurfaceRaised, 0.95 * alpha));
        dc.StrokeRoundRect(rr, ArcColor.WithOpacity(tokens.Border, 0.90 * alpha), new Stroke(1f, StrokeCap.Butt, StrokeJoin.Round));
        layout.Paint(dc, new Point(pillX + padX, pillY + padY), new Paint(ArcColor.WithOpacity(tokens.Foreground, alpha)));
    }

    // ---- Centered Readout (Rolling Digits + Unit + Status) -----------------------------------

    private void DrawReadout(
        DrawingContext dc,
        TextEngine textEngine,
        Point center,
        float ox,
        float oy,
        in GaugeMath.DialGeometry geom,
        GaugeEngine engine,
        ArcDesignTokens tokens)
    {
        var drum = engine.DigitDrum;
        string unitText = engine.EffectiveUnit;
        bool hasUnit = !string.IsNullOrEmpty(unitText);

        // Compute inner available width inside the ring (TKCode.Arc: 2 * (Radius - Thickness/2) * 0.80)
        float innerDiameter = MathF.Max(24f, (geom.Radius - geom.Thickness * 0.5f) * 2f);
        float maxReadoutWidth = innerDiameter * 0.80f;

        // First measure at nominal digitFontSize; if wider than maxReadoutWidth, scale down cleanly
        float digitSize = geom.DigitFontSize;
        float unitSize = geom.UnitFontSize;

        float rawDigitsW = MeasureDrumWidth(textEngine, drum, digitSize);
        TextLayout? unitLayout = hasUnit
            ? GetCachedLayout(textEngine, unitText, unitSize, FontWeight.Normal, display: false, tabular: false, maxWidth: float.PositiveInfinity)
            : null;
        float unitGap = hasUnit ? MathF.Max(1f, digitSize * 0.045f) : 0f;
        float totalW = rawDigitsW + (unitLayout is not null ? unitGap + unitLayout.Width : 0f);

        if (totalW > maxReadoutWidth && totalW > 1f)
        {
            float shrink = MathF.Max(0.45f, maxReadoutWidth / totalW);
            digitSize = MathF.Max(10f, digitSize * shrink);
            unitSize = MathF.Max(7.5f, unitSize * shrink);
            rawDigitsW = MeasureDrumWidth(textEngine, drum, digitSize);
            unitLayout = hasUnit
                ? GetCachedLayout(textEngine, unitText, unitSize, FontWeight.Normal, display: false, tabular: false, maxWidth: float.PositiveInfinity)
                : null;
            unitGap = hasUnit ? MathF.Max(1f, digitSize * 0.045f) : 0f;
            totalW = rawDigitsW + (unitLayout is not null ? unitGap + unitLayout.Width : 0f);
        }

        EnsureGlyphCache(textEngine, digitSize);
        float digitH = _cachedDigitHeight > 0.5f ? _cachedDigitHeight : digitSize * 1.15f;
        float digitBaseline = _cachedDigitBaseline > 0.5f ? _cachedDigitBaseline : digitSize * 0.82f;

        // Approximate digit cap-height ink bounds (digits have no descender; mirrors TKCode.Arc ReadoutInk centering)
        float digitInkBottom = digitBaseline;
        float digitInkTop = MathF.Max(0f, digitBaseline - digitSize * 0.72f);

        bool hasStatus = engine.SortedBands.Count > 0
            && (!string.IsNullOrEmpty(engine.StatusSwap.CurrentText) || !string.IsNullOrEmpty(engine.StatusSwap.PreviousText));
        float statusGap = MathF.Max(2f, 4f * MathF.Min(1f, geom.DialWidth / (float)GaugeMath.DefaultDialMaxWidth));
        float statusH = hasStatus ? MathF.Ceiling(geom.StatusFontSize * 1.4f) : 0f;

        // For compact semi-circle sweeps (<= 190°), sit the readout slightly above the chord bottom so it nests cleanly
        float anchorY = geom.SweepAngleDeg <= 190.0
            ? oy + geom.DialHeight - (hasStatus ? (digitInkBottom + statusGap + statusH) * 0.5f + 6f : (digitInkBottom - digitInkTop) * 0.5f + 10f)
            : center.Y;

        float blockBottom = hasStatus ? digitH + statusGap + statusH : digitInkBottom;
        float top = anchorY - (digitInkTop + blockBottom) * 0.5f;
        float left = center.X - totalW * 0.5f;

        LastReadoutInk = new Rect(
            left,
            top + digitInkTop,
            totalW,
            MathF.Max(1f, digitInkBottom - digitInkTop));

        // Draw rolling digit columns (zero allocations for all numeric characters!)
        float cursorX = left;
        for (int i = 0; i < drum.Length; i++)
        {
            char cur = drum.CurrentChar(i);
            var curLayout = GetGlyphOrCharLayout(textEngine, cur, digitSize);
            float colW = curLayout.Width;
            double p = drum.Progress(i);
            char prev = drum.PreviousChar(i);

            if (p < 0.999 && prev != '\0')
            {
                var prevLayout = GetGlyphOrCharLayout(textEngine, prev, digitSize);
                double eased = GaugeMath.EaseStandard(p);
                float slideDist = digitH * 0.52f;
                int dir = drum.Direction(i);

                dc.Save();
                dc.ClipRect(new Rect(cursorX - 1f, top, MathF.Max(colW, prevLayout.Width) + 2f, digitH));

                double outAlpha = Math.Clamp(1.0 - eased, 0.0, 1.0);
                if (outAlpha > 0.01)
                {
                    float outY = top - (float)(dir * slideDist * eased);
                    prevLayout.Paint(dc, new Point(cursorX, outY), new Paint(ArcColor.WithOpacity(tokens.Foreground, outAlpha)));
                }

                double inAlpha = Math.Clamp(eased, 0.0, 1.0);
                if (inAlpha > 0.01)
                {
                    float inY = top + (float)(dir * slideDist * (1.0 - eased));
                    curLayout.Paint(dc, new Point(cursorX, inY), new Paint(ArcColor.WithOpacity(tokens.Foreground, inAlpha)));
                }

                dc.Restore();
            }
            else
            {
                curLayout.Paint(dc, new Point(cursorX, top), new Paint(tokens.Foreground));
            }

            cursorX += colW;
        }

        // Draw baseline-aligned unit suffix (TKCode.Arc: TextSecondary, size * 0.5)
        if (unitLayout is not null)
        {
            float unitBaseline = unitLayout.FirstBaseline > 0.5f ? unitLayout.FirstBaseline : unitSize * 0.82f;
            float unitX = cursorX + unitGap;
            float unitY = top + digitBaseline - unitBaseline;
            unitLayout.Paint(dc, new Point(unitX, unitY), new Paint(tokens.TextSecondary));
        }

        // Draw BlurSwap threshold status line directly under the digits in OKLab animated text color
        if (hasStatus)
        {
            float statusTop = top + digitH + statusGap;
            float maxStatusW = MathF.Max(60f, innerDiameter * 0.92f);
            DrawBlurSwapLine(
                dc,
                textEngine,
                in engine.StatusSwap,
                center.X,
                statusTop,
                maxStatusW,
                statusH,
                geom.StatusFontSize,
                FontWeight.Medium,
                engine.CurrentTextColor);
        }
    }

    // ---- Caption Below Dial (Label + Detail) -------------------------------------------------

    private void DrawCaption(
        DrawingContext dc,
        TextEngine textEngine,
        float ox,
        float oy,
        in GaugeMath.DialGeometry geom,
        GaugeEngine engine,
        ArcDesignTokens tokens)
    {
        if (!geom.HasLabel && !geom.HasDetail)
        {
            return;
        }

        float centerX = ox + geom.SurfaceWidth * 0.5f;
        float maxCaptionW = MathF.Max(geom.DialWidth, 120f);
        float y = oy + geom.CaptionTop;

        if (geom.HasLabel)
        {
            DrawBlurSwapLine(
                dc,
                textEngine,
                in engine.LabelSwap,
                centerX,
                y,
                maxCaptionW,
                geom.LabelHeight,
                geom.LabelFontSize,
                FontWeight.Medium,
                tokens.Foreground);
            y += geom.LabelHeight + 3f;
        }

        if (geom.HasDetail)
        {
            DrawBlurSwapLine(
                dc,
                textEngine,
                in engine.DetailSwap,
                centerX,
                y,
                maxCaptionW,
                geom.DetailHeight,
                geom.DetailFontSize,
                FontWeight.Normal,
                tokens.TextMuted);
        }
    }

    private void DrawBlurSwapLine(
        DrawingContext dc,
        TextEngine textEngine,
        in GaugeMath.BlurSwapLine line,
        float centerX,
        float top,
        float maxWidth,
        float slotHeight,
        float fontSize,
        FontWeight weight,
        Color color)
    {
        double p = Math.Clamp(line.Progress.Value, 0.0, 1.0);
        bool transitioning = p < 0.999 && (!string.IsNullOrEmpty(line.PreviousText) || !string.IsNullOrEmpty(line.CurrentText));

        if (!transitioning)
        {
            if (string.IsNullOrEmpty(line.CurrentText))
            {
                return;
            }
            var layout = GetCachedLayout(textEngine, line.CurrentText, fontSize, weight, display: false, tabular: false, maxWidth);
            float x = centerX - MathF.Min(layout.Width, maxWidth) * 0.5f;
            float y = top + (slotHeight - layout.Height) * 0.5f;
            layout.Paint(dc, new Point(x, y), new Paint(color));
            return;
        }

        float drift = 4f;
        double outAlpha = Math.Clamp(1.0 - p, 0.0, 1.0);
        if (outAlpha > 0.01 && !string.IsNullOrEmpty(line.PreviousText))
        {
            var prevLayout = GetCachedLayout(textEngine, line.PreviousText, fontSize, weight, display: false, tabular: false, maxWidth);
            float px = centerX - MathF.Min(prevLayout.Width, maxWidth) * 0.5f;
            float py = top + (slotHeight - prevLayout.Height) * 0.5f - (float)(line.Direction * drift * p);
            prevLayout.Paint(dc, new Point(px, py), new Paint(ArcColor.WithOpacity(color, outAlpha)));
        }

        double inAlpha = Math.Clamp(p, 0.0, 1.0);
        if (inAlpha > 0.01 && !string.IsNullOrEmpty(line.CurrentText))
        {
            var curLayout = GetCachedLayout(textEngine, line.CurrentText, fontSize, weight, display: false, tabular: false, maxWidth);
            float cx = centerX - MathF.Min(curLayout.Width, maxWidth) * 0.5f;
            float cy = top + (slotHeight - curLayout.Height) * 0.5f + (float)(line.Direction * drift * (1.0 - p));
            curLayout.Paint(dc, new Point(cx, cy), new Paint(ArcColor.WithOpacity(color, inAlpha)));
        }
    }

    // ---- Static Cached Vector Geometry Builders ----------------------------------------------

    private void EnsureTrackPath(in GeomCacheKey key)
    {
        if (_trackPath is not null && _trackKey == key)
        {
            return;
        }
        _trackKey = key;
        var pb = new PathBuilder();
        pb.AddArc(new Point(key.CenterX, key.CenterY), key.Radius, key.Radius, key.StartRad, key.SweepRad);
        _trackPath = pb.ToPath();
    }

    private void EnsureBandPaths(in GeomCacheKey key, GaugeEngine engine)
    {
        var cacheKey = (key, engine.BandsVersion, engine.Min, engine.SafeMax);
        if (_bandsKey == cacheKey)
        {
            return;
        }
        _bandsKey = cacheKey;
        _bandPaths.Clear();
        _bandBoundaryTicksPath = null;

        var bands = engine.SortedBands;
        if (bands.Count == 0)
        {
            return;
        }

        double span = engine.SafeMax - engine.Min;
        if (span <= 1e-9)
        {
            return;
        }

        var center = new Point(key.CenterX, key.CenterY);
        var boundaryPb = new PathBuilder();
        bool hasBoundaries = false;

        for (int i = 0; i < bands.Count; i++)
        {
            double fromFrac = Math.Clamp((bands[i].From - engine.Min) / span, 0.0, 1.0);
            double toFrac = i + 1 < bands.Count
                ? Math.Clamp((bands[i + 1].From - engine.Min) / span, 0.0, 1.0)
                : 1.0;

            if (toFrac <= fromFrac + 1e-4)
            {
                continue;
            }

            float segStart = key.StartRad + (float)(key.SweepRad * fromFrac);
            float segSweep = (float)(key.SweepRad * (toFrac - fromFrac));
            var pb = new PathBuilder();
            pb.AddArc(center, key.Radius, key.Radius, segStart, segSweep);
            _bandPaths.Add((pb.ToPath(), bands[i]));

            // Crisp interior separator notch at threshold boundary
            if (fromFrac > 0.005 && fromFrac < 0.995)
            {
                double deg = (key.StartRad * (180.0 / Math.PI) + 90.0) + (key.SweepRad * (180.0 / Math.PI)) * fromFrac;
                float rIn = MathF.Max(4f, key.Radius - key.Thickness * 0.52f);
                float rOut = key.Radius + key.Thickness * 0.52f;
                boundaryPb.MoveTo(GaugeMath.PointOnRing(key.CenterX, key.CenterY, rIn, deg));
                boundaryPb.LineTo(GaugeMath.PointOnRing(key.CenterX, key.CenterY, rOut, deg));
                hasBoundaries = true;
            }
        }

        if (hasBoundaries)
        {
            _bandBoundaryTicksPath = boundaryPb.ToPath();
        }
    }

    private void EnsureTickPaths(in GeomCacheKey key, int tickCount, GaugeEngine engine)
    {
        int clampedCount = Math.Clamp(tickCount, 2, 60);
        var cacheKey = (key, clampedCount, engine.BandsVersion, engine.Min, engine.SafeMax);
        if (_ticksKey == cacheKey)
        {
            return;
        }
        _ticksKey = cacheKey;

        double startDeg = key.StartRad * (180.0 / Math.PI) + 90.0;
        double sweepDeg = key.SweepRad * (180.0 / Math.PI);
        float innerEdge = MathF.Max(6f, key.Radius - key.Thickness * 0.5f - MathF.Max(2.5f, key.Thickness * 0.22f));
        float minorLen = MathF.Max(3f, key.Thickness * 0.28f);
        float majorLen = MathF.Max(5f, key.Thickness * 0.46f);

        var minorPb = new PathBuilder();
        var majorPb = new PathBuilder();
        bool hasMinor = false;
        bool hasMajor = false;

        for (int i = 0; i <= clampedCount; i++)
        {
            double frac = (double)i / clampedCount;
            double deg = startDeg + sweepDeg * frac;
            bool isMajor = i == 0 || i == clampedCount || (clampedCount % 2 == 0 && i == clampedCount / 2) || (clampedCount >= 8 && i % (clampedCount / 4) == 0);
            float len = isMajor ? majorLen : minorLen;
            var pOuter = GaugeMath.PointOnRing(key.CenterX, key.CenterY, innerEdge, deg);
            var pInner = GaugeMath.PointOnRing(key.CenterX, key.CenterY, MathF.Max(3f, innerEdge - len), deg);
            if (isMajor)
            {
                majorPb.MoveTo(pOuter);
                majorPb.LineTo(pInner);
                hasMajor = true;
            }
            else
            {
                minorPb.MoveTo(pOuter);
                minorPb.LineTo(pInner);
                hasMinor = true;
            }
        }

        // Also add major ticks at explicit threshold boundaries
        var bands = engine.SortedBands;
        double span = engine.SafeMax - engine.Min;
        if (span > 1e-9)
        {
            for (int i = 0; i < bands.Count; i++)
            {
                double frac = (bands[i].From - engine.Min) / span;
                if (frac > 0.005 && frac < 0.995)
                {
                    double deg = startDeg + sweepDeg * frac;
                    var pOuter = GaugeMath.PointOnRing(key.CenterX, key.CenterY, innerEdge, deg);
                    var pInner = GaugeMath.PointOnRing(key.CenterX, key.CenterY, MathF.Max(3f, innerEdge - majorLen), deg);
                    majorPb.MoveTo(pOuter);
                    majorPb.LineTo(pInner);
                    hasMajor = true;
                }
            }
        }

        _minorTicksPath = hasMinor ? minorPb.ToPath() : null;
        _majorTicksPath = hasMajor ? majorPb.ToPath() : null;
    }

    private void EnsureTargetPath(in GeomCacheKey key, double targetValue, double min, double safeMax)
    {
        var cacheKey = (key, targetValue, min, safeMax);
        if (_hasTargetKey && _targetKey == cacheKey)
        {
            return;
        }
        _hasTargetKey = true;
        _targetKey = cacheKey;

        double frac = Math.Clamp((targetValue - min) / Math.Max(1e-9, safeMax - min), 0.0, 1.0);
        double startDeg = key.StartRad * (180.0 / Math.PI) + 90.0;
        double sweepDeg = key.SweepRad * (180.0 / Math.PI);
        double deg = startDeg + sweepDeg * frac;

        float rIn = MathF.Max(4f, key.Radius - key.Thickness * 0.65f);
        float rOut = key.Radius + key.Thickness * 0.65f;
        var pb = new PathBuilder();
        pb.MoveTo(GaugeMath.PointOnRing(key.CenterX, key.CenterY, rIn, deg));
        pb.LineTo(GaugeMath.PointOnRing(key.CenterX, key.CenterY, rOut, deg));
        _targetPath = pb.ToPath();
    }

    private void DrawCircle(DrawingContext dc, Point center, float radius, Color color)
    {
        if (radius <= 0.1f || color.A <= 0.001f)
        {
            return;
        }
        _unitCirclePath ??= new PathBuilder().AddCircle(default, 1f).ToPath();
        dc.Save();
        dc.Transform(Matrix3x2.CreateScale(radius) * Matrix3x2.CreateTranslation(center.X, center.Y));
        dc.FillPath(_unitCirclePath, color);
        dc.Restore();
    }

    // ---- Cached TextLayout Helpers (Zero Steady-State Allocations!) --------------------------

    private void SyncTextEngine(TextEngine? engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
            Array.Clear(_glyphLayouts);
            _cachedGlyphFontSize = float.NaN;
        }
    }

    private void EnsureGlyphCache(TextEngine engine, float fontSize)
    {
        if (MathF.Abs(_cachedGlyphFontSize - fontSize) < 0.05f && _glyphLayouts[0] is not null)
        {
            return;
        }

        _cachedGlyphFontSize = fontSize;
        var style = new TextStyle
        {
            FontFamilies = s_displayFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
        };

        for (int i = 0; i < s_glyphStrings.Length; i++)
        {
            _glyphLayouts[i] = engine.CreateLayout(s_glyphStrings[i], para, float.PositiveInfinity);
        }

        var zero = _glyphLayouts[0]!;
        _cachedDigitHeight = zero.Height;
        _cachedDigitBaseline = zero.FirstBaseline;
    }

    private float MeasureDrumWidth(TextEngine engine, GaugeMath.DigitDrumState drum, float fontSize)
    {
        EnsureGlyphCache(engine, fontSize);
        float w = 0f;
        for (int i = 0; i < drum.Length; i++)
        {
            w += GetGlyphOrCharLayout(engine, drum.CurrentChar(i), fontSize).Width;
        }
        return w;
    }

    private TextLayout GetGlyphOrCharLayout(TextEngine engine, char ch, float fontSize)
    {
        int idx = ch switch
        {
            >= '0' and <= '9' => ch - '0',
            '-' => 10,
            '.' => 11,
            ',' => 12,
            _ => -1,
        };
        if (idx >= 0)
        {
            EnsureGlyphCache(engine, fontSize);
            return _glyphLayouts[idx]!;
        }
        return GetCachedLayout(engine, ch.ToString(), fontSize, FontWeight.Medium, display: true, tabular: true, maxWidth: float.PositiveInfinity);
    }

    private TextLayout GetCachedLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool display,
        bool tabular,
        float maxWidth)
    {
        int maxWKey = float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Floor(maxWidth)) : 0;
        int sizeTenth = Math.Max(1, (int)MathF.Round(fontSize * 10f));
        var key = new TextCacheKey(text, sizeTenth, weight, display, tabular, maxWKey);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_textCache.Count > 128)
        {
            _textCache.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = display ? s_displayFonts : s_bodyFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : Array.Empty<FontFeature>(),
        };
        float limit = maxWKey > 0 ? maxWKey : float.PositiveInfinity;
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = maxWKey > 0 ? ParagraphStyle.HorizontalEllipsis : null,
        };
        var layout = engine.CreateLayout(text, para, limit);
        _textCache[key] = layout;
        return layout;
    }
}
