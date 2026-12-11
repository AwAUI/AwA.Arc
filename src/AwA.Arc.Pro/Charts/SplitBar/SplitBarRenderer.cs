using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Pro;

/// <summary>
/// Zero-per-frame-allocation retained vector &amp; typography renderer for <see cref="SplitBar"/>
/// on AwAUI's <see cref="DrawingSurface"/>, reproducing official <c>TKCode.Arc</c>
/// <c>SplitBarTrack</c>, <c>SplitBarLabels</c>, and <c>SplitBarReadout</c> 1:1.
/// </summary>
internal sealed class SplitBarRenderer : ISplitBarTextMeasurer
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly string[] s_digitStrings = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"];
    private static readonly Stroke s_leaderStroke = new(1.0f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_focusStroke = new(2.0f, StrokeCap.Round, StrokeJoin.Round);

    // Pre-allocated quantized blur filters (0.25..2.0px in 0.25px steps) so readout crossfade blur allocates zero objects!
    private static readonly Filter[] s_blurFilters = BuildBlurFilters();

    private TextEngine? _textEngine;
    private readonly Dictionary<(string Text, float Size, FontWeight Weight, bool Tabular), TextLayout> _textCache = new(128);
    private readonly Dictionary<(float Size, FontWeight Weight), TextLayout[]> _digitCache = new(8);
    private readonly Dictionary<(char Glyph, float Size, FontWeight Weight), TextLayout> _charCache = new(32);

    private static Filter[] BuildBlurFilters()
    {
        var filters = new Filter[8];
        for (int i = 0; i < filters.Length; i++)
        {
            float sigma = (i + 1) * 0.25f;
            filters[i] = new Filter([FilterOperation.Blur(sigma)]);
        }
        return filters;
    }

    public bool BindTextEngine(TextEngine? engine)
    {
        if (engine is null || ReferenceEquals(_textEngine, engine))
        {
            return false;
        }
        _textEngine = engine;
        _textCache.Clear();
        _digitCache.Clear();
        _charCache.Clear();
        return true;
    }

    // ---- ISplitBarTextMeasurer ----------------------------------------------------------------

    public double MeasureLabelName(string text)
    {
        if (string.IsNullOrEmpty(text)) return 0.0;
        if (_textEngine is { } te)
        {
            return GetLayout(te, text, SplitBarTokens.LabelFontSize, FontWeight.Normal, tabular: false).Width;
        }
        return text.Length * SplitBarTokens.LabelFontSize * 0.56;
    }

    public double MeasureLabelShare(string text)
    {
        if (string.IsNullOrEmpty(text)) return 0.0;
        if (_textEngine is { } te)
        {
            return GetLayout(te, text, SplitBarTokens.LabelFontSize, FontWeight.Medium, tabular: true).Width;
        }
        return text.Length * SplitBarTokens.LabelFontSize * 0.60;
    }

    // ---- Track + Outside Label Lane Paint -----------------------------------------------------

    public void PaintTrack(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect contentBox,
        SplitBarEngine engine,
        ArcDesignTokens tokens,
        bool showFocusRing)
    {
        if (textEngine is not null)
        {
            BindTextEngine(textEngine);
        }

        double width = contentBox.Width;
        if (width <= 0.5) return;

        var barRect = SplitBarEngine.GetBarRect(width);
        float barRadius = (float)Math.Min(SplitBarTokens.BarRadius, barRect.Height * 0.5);
        var trackRr = new RoundRect(barRect, barRadius);

        // 1. Rounded muted track background (visible through 2px gaps & empty remainder)
        dc.FillRoundRect(trackRr, tokens.SurfaceMuted);

        var slots = engine.Slots;
        double wall = engine.Wall;
        engine.ComputeLayout(barRect);
        var starts = engine.LayoutStarts;
        var widths = engine.LayoutWidths;

        float segRadius = (float)SplitBarTokens.SegmentRadius;
        double dimOpacity = SplitBarTokens.DimOpacity;
        float capW = (float)SplitBarTokens.CapWidth;

        // 2. Clipped bar interior: tinted segments + solid trailing caps + inside labels
        dc.Save();
        dc.ClipRoundRect(trackRr, antiAlias: true);

        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            var rect = SplitBarEngine.GetVisibleRect(i, slots.Count, starts[i], widths[i], barRect);
            if (rect.Width <= 0.05f) continue;

            Color capColor = slot.Segment.Color ?? SplitBarColors.SeriesColor(tokens, slot.ColorIndex);
            slot.ResolveFills(capColor, tokens.Surface, out Color fillColor, out Color highlightColor);

            float dim = (float)(1.0 - Math.Clamp(slot.Dim.Value(wall), 0.0, 1.0) * (1.0 - dimOpacity));
            float r = MathF.Min(segRadius, MathF.Min(rect.Width, rect.Height) * 0.5f);
            var segRr = new RoundRect(rect, r);

            bool useDimLayer = dim < 0.998f;
            if (useDimLayer)
            {
                dc.PushLayer(new LayerOptions(dim));
            }

            // Resting OKLab-mixed fill
            dc.FillRoundRect(segRr, fillColor);

            // Highlighted OKLab-mixed fill crossfade
            float lit = (float)Math.Clamp(slot.Fill.Value(wall), 0.0, 1.0);
            if (lit > 0.002f)
            {
                dc.FillRoundRect(segRr, new Color(highlightColor.R, highlightColor.G, highlightColor.B, highlightColor.A * lit));
            }

            // 3px solid trailing cap strip — fades smoothly on slivers so a 1% sliver isn't a harsh stripe
            float capAlpha = (float)Math.Clamp((widths[i] - 4.0) / 6.0, 0.0, 1.0);
            if (capAlpha > 0.002f)
            {
                dc.Save();
                dc.ClipRoundRect(segRr, antiAlias: true);
                dc.FillRect(
                    new Rect(rect.Right - capW, rect.Y, capW, rect.Height),
                    new Color(capColor.R, capColor.G, capColor.B, capColor.A * capAlpha));
                dc.Restore();
            }

            // Inside label (name smoothly opens/closes + rolling tabular share, cleanly clipped to segment)
            float insideOpacity = (float)Math.Clamp(slot.Inside.Value(wall), 0.0, 1.0);
            if (insideOpacity > 0.002f && rect.Width > 1f && _textEngine is { } te)
            {
                dc.Save();
                dc.ClipRect(rect, antiAlias: false);

                float open = (float)Math.Clamp(slot.NameOpen.Value(wall), 0.0, 1.0);
                float baseX = (float)(starts[i] + SplitBarTokens.LabelInset);
                float lineH = (float)SplitBarTokens.LabelLineHeight;
                float centerY = rect.Y + (rect.Height - lineH) * 0.5f;
                float nameWidth = 0f;

                if (open > 0.002f && !string.IsNullOrEmpty(slot.Segment.Label))
                {
                    var nameLayout = GetLayout(te, slot.Segment.Label, SplitBarTokens.LabelFontSize, FontWeight.Normal, tabular: false);
                    nameWidth = nameLayout.Width * open;
                    float nameAlpha = insideOpacity * MathF.Pow(open, 1.3f);
                    if (nameAlpha > 0.002f && nameWidth > 0.5f)
                    {
                        dc.Save();
                        dc.ClipRect(new Rect(baseX, rect.Y, nameWidth, rect.Height), antiAlias: false);
                        float ny = centerY + (lineH - nameLayout.Height) * 0.5f;
                        Color fg = tokens.Foreground;
                        nameLayout.Paint(dc, new Point(baseX, ny), new Paint(new Color(fg.R, fg.G, fg.B, fg.A * nameAlpha)));
                        dc.Restore();
                    }
                }

                float shareX = baseX + nameWidth + (float)(SplitBarTokens.LabelNameGap * open);
                Color shareFg = tokens.Foreground;
                PaintRollingNumber(
                    dc,
                    te,
                    slot.InsideShare,
                    wall,
                    shareX,
                    centerY,
                    lineH,
                    SplitBarTokens.LabelFontSize,
                    FontWeight.Medium,
                    new Color(shareFg.R, shareFg.G, shareFg.B, shareFg.A * insideOpacity));

                dc.Restore();
            }

            if (useDimLayer)
            {
                dc.PopLayer();
            }
        }

        dc.Restore();

        // 3. Outside label lane: S-curve cubic Bezier leaders + collision-avoided lane labels
        float leaderTop = (float)(barRect.Bottom + SplitBarTokens.HighlightLift);
        float leaderDepth = (float)SplitBarTokens.LeaderDepth;
        Color leaderBase = tokens.BorderStrong;
        Color laneNameColor = tokens.TextSecondary;
        Color laneShareColor = tokens.Foreground;

        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            float outOpacity = (float)Math.Clamp(slot.Outside.Value(wall), 0.0, 1.0);
            if (outOpacity <= 0.002f) continue;

            float laneX = (float)slot.OutsideX.Value(wall);
            double laneTotalW = slot.LaneWidth;
            if (double.IsNaN(laneTotalW) || laneTotalW <= 0.0)
            {
                laneTotalW = MeasureLabelName(slot.Segment.Label ?? string.Empty)
                    + SplitBarTokens.LaneNameGap
                    + MeasureLabelShare(slot.LaneShare.Text);
            }

            // S-curve cubic Bezier leader from segment center down to lane label center
            float x0 = (float)(starts[i] + widths[i] * 0.5);
            float x1 = (float)(laneX + laneTotalW * 0.5);
            var leaderPath = slot.GetLeaderPath(x0, x1, leaderTop, leaderDepth);
            dc.StrokePath(
                leaderPath,
                new Color(leaderBase.R, leaderBase.G, leaderBase.B, leaderBase.A * outOpacity),
                s_leaderStroke);

            // Lane label: rises 4px into place as it fades in
            if (_textEngine is { } te)
            {
                float labelY = (float)(leaderTop + SplitBarTokens.LaneLabelTop - 4.0 * (1.0 - outOpacity));
                float lineH = (float)SplitBarTokens.LabelLineHeight;
                float cursorX = laneX;

                if (!string.IsNullOrEmpty(slot.Segment.Label))
                {
                    var nameLayout = GetLayout(te, slot.Segment.Label, SplitBarTokens.LabelFontSize, FontWeight.Normal, tabular: false);
                    float ny = labelY + (lineH - nameLayout.Height) * 0.5f;
                    nameLayout.Paint(
                        dc,
                        new Point(cursorX, ny),
                        new Paint(new Color(laneNameColor.R, laneNameColor.G, laneNameColor.B, laneNameColor.A * outOpacity)));
                    cursorX += nameLayout.Width + (float)SplitBarTokens.LaneNameGap;
                }

                PaintRollingNumber(
                    dc,
                    te,
                    slot.LaneShare,
                    wall,
                    cursorX,
                    labelY,
                    lineH,
                    SplitBarTokens.LabelFontSize,
                    FontWeight.Medium,
                    new Color(laneShareColor.R, laneShareColor.G, laneShareColor.B, laneShareColor.A * outOpacity));
            }
        }

        // 4. Keyboard focus ring (2px stroke, 3px outside the bar, radius = barRadius + 3)
        if (showFocusRing)
        {
            var ringRect = barRect.Inflate(3f);
            dc.StrokeRoundRect(new RoundRect(ringRect, barRadius + 3f), tokens.FocusRing, s_focusStroke);
        }
    }

    // ---- Header Readout Measure & Paint (3-Line Crossfade + Odometer Digits) ------------------

    public Size MeasureReadout(TextEngine? textEngine, SplitBarEngine engine)
    {
        if (textEngine is not null)
        {
            BindTextEngine(textEngine);
        }

        double h = Math.Ceiling(SplitBarTokens.ReadoutLineHeight + 6.0);
        int active = engine.ReadoutLine;
        double w = active == 0
            ? MeasureTotalLineWidth(engine)
            : MeasureSegmentLineWidth(engine.GetReadoutSegmentLine(active));

        // Also ensure enough width for any currently fading-out line so right-aligned text never clips
        for (int i = 0; i < 3; i++)
        {
            if (i == active) continue;
            if (engine.GetReadoutLineOpacity(i) > 0.01)
            {
                double altW = i == 0
                    ? MeasureTotalLineWidth(engine)
                    : MeasureSegmentLineWidth(engine.GetReadoutSegmentLine(i));
                if (altW > w) w = altW;
            }
        }

        return new Size((float)Math.Ceiling(Math.Max(48.0, w + 4.0)), (float)h);
    }

    public void PaintReadout(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect contentBox,
        SplitBarEngine engine,
        ArcDesignTokens tokens)
    {
        if (textEngine is not null)
        {
            BindTextEngine(textEngine);
        }
        if (_textEngine is not { } te) return;

        double wall = engine.Wall;
        float rightEdge = contentBox.Width;
        float bottomY = contentBox.Height - 2f;

        for (int i = 0; i < 3; i++)
        {
            float opacity = (float)engine.GetReadoutLineOpacity(i);
            if (opacity <= 0.002f) continue;

            float yOffset = (float)engine.GetReadoutLineY(i);
            float blur = (float)engine.GetReadoutLineBlur(i);

            Filter? blurFilter = SelectBlurFilter(blur);
            bool useLayer = opacity < 0.998f || blurFilter is not null;
            if (useLayer)
            {
                var layerBounds = new Rect(-8f, -12f, contentBox.Width + 16f, contentBox.Height + 24f);
                dc.PushLayer(new LayerOptions(opacity, BlendMode.SrcOver, layerBounds, blurFilter));
            }

            if (MathF.Abs(yOffset) > 0.02f)
            {
                dc.Save();
                dc.Translate(0f, yOffset);
            }

            if (i == 0)
            {
                PaintTotalReadoutLine(dc, te, engine, tokens, wall, rightEdge, bottomY);
            }
            else
            {
                PaintSegmentReadoutLine(dc, te, engine.GetReadoutSegmentLine(i), tokens, wall, rightEdge, bottomY);
            }

            if (MathF.Abs(yOffset) > 0.02f)
            {
                dc.Restore();
            }
            if (useLayer)
            {
                dc.PopLayer();
            }
        }
    }

    private void PaintTotalReadoutLine(
        DrawingContext dc,
        TextEngine te,
        SplitBarEngine engine,
        ArcDesignTokens tokens,
        double wall,
        float rightEdge,
        float bottomY)
    {
        float gap = (float)SplitBarTokens.ReadoutSpacing;
        float bodyH = (float)SplitBarTokens.BodyLineHeight;
        float figH = (float)SplitBarTokens.ReadoutLineHeight;

        TextLayout? labelL = !string.IsNullOrEmpty(engine.TotalLabel)
            ? GetLayout(te, engine.TotalLabel, SplitBarTokens.BodyFontSize, FontWeight.Normal, tabular: false)
            : null;
        float sumW = MeasureRollingWidth(te, engine.SumRoll, SplitBarTokens.ReadoutFontSize, FontWeight.Medium);

        bool hasTotal = double.IsFinite(engine.Total) && engine.Total > 0.0;
        TextLayout? ofTotalL = hasTotal
            ? GetLayout(te, "of " + engine.FormatValue(engine.Total), SplitBarTokens.BodyFontSize, FontWeight.Normal, tabular: true)
            : null;
        TextLayout? unitL = !string.IsNullOrEmpty(engine.Unit)
            ? GetLayout(te, engine.Unit, SplitBarTokens.BodyFontSize, FontWeight.Normal, tabular: false)
            : null;

        float totalW = sumW;
        if (labelL is not null) totalW += labelL.Width + gap;
        if (ofTotalL is not null) totalW += gap + ofTotalL.Width;
        if (unitL is not null) totalW += gap + unitL.Width;

        float x = rightEdge - totalW;

        if (labelL is not null)
        {
            labelL.Paint(dc, new Point(x, bottomY - bodyH + (bodyH - labelL.Height) * 0.5f), new Paint(tokens.TextSecondary));
            x += labelL.Width + gap;
        }

        PaintRollingNumber(
            dc, te, engine.SumRoll, wall,
            x, bottomY - figH, figH,
            SplitBarTokens.ReadoutFontSize, FontWeight.Medium, tokens.Foreground);
        x += sumW;

        if (ofTotalL is not null)
        {
            x += gap;
            ofTotalL.Paint(dc, new Point(x, bottomY - bodyH + (bodyH - ofTotalL.Height) * 0.5f), new Paint(tokens.TextMuted));
            x += ofTotalL.Width;
        }

        if (unitL is not null)
        {
            x += gap;
            unitL.Paint(dc, new Point(x, bottomY - bodyH + (bodyH - unitL.Height) * 0.5f), new Paint(tokens.TextMuted));
        }
    }

    private void PaintSegmentReadoutLine(
        DrawingContext dc,
        TextEngine te,
        SplitBarReadoutSegmentState line,
        ArcDesignTokens tokens,
        double wall,
        float rightEdge,
        float bottomY)
    {
        float gap = (float)SplitBarTokens.ReadoutSpacing;
        float sw = (float)SplitBarTokens.ReadoutSwatchSize;
        float bodyH = (float)SplitBarTokens.BodyLineHeight;
        float figH = (float)SplitBarTokens.ReadoutLineHeight;

        TextLayout? nameL = !string.IsNullOrEmpty(line.Label)
            ? GetLayout(te, line.Label, SplitBarTokens.BodyFontSize, FontWeight.Normal, tabular: false)
            : null;
        float shareW = MeasureRollingWidth(te, line.ShareRoll, SplitBarTokens.ReadoutFontSize, FontWeight.Medium);
        float valueW = MeasureRollingWidth(te, line.ValueRoll, SplitBarTokens.BodyFontSize, FontWeight.Normal);

        float totalW = sw + gap + (nameL is not null ? nameL.Width + gap : 0f) + shareW + gap + valueW;
        float x = rightEdge - totalW;

        // 8px solid color swatch aligned with baseline
        Color swatchColor = line.ExplicitColor ?? SplitBarColors.SeriesColor(tokens, line.ColorIndex);
        dc.FillRoundRect(
            new RoundRect(new Rect(x, bottomY - 6f - sw, sw, sw), (float)SplitBarTokens.ReadoutSwatchRadius),
            swatchColor);
        x += sw + gap;

        if (nameL is not null)
        {
            nameL.Paint(dc, new Point(x, bottomY - bodyH + (bodyH - nameL.Height) * 0.5f), new Paint(tokens.TextSecondary));
            x += nameL.Width + gap;
        }

        PaintRollingNumber(
            dc, te, line.ShareRoll, wall,
            x, bottomY - figH, figH,
            SplitBarTokens.ReadoutFontSize, FontWeight.Medium, tokens.Foreground);
        x += shareW + gap;

        PaintRollingNumber(
            dc, te, line.ValueRoll, wall,
            x, bottomY - bodyH, bodyH,
            SplitBarTokens.BodyFontSize, FontWeight.Normal, tokens.TextMuted);
    }

    private double MeasureTotalLineWidth(SplitBarEngine engine)
    {
        double gap = SplitBarTokens.ReadoutSpacing;
        double w = 0.0;
        if (!string.IsNullOrEmpty(engine.TotalLabel))
        {
            w += MeasureText(engine.TotalLabel, SplitBarTokens.BodyFontSize, FontWeight.Normal, tabular: false) + gap;
        }
        w += MeasureRollingWidthEstimate(engine.SumRoll, SplitBarTokens.ReadoutFontSize, FontWeight.Medium);
        if (double.IsFinite(engine.Total) && engine.Total > 0.0)
        {
            w += gap + MeasureText("of " + engine.FormatValue(engine.Total), SplitBarTokens.BodyFontSize, FontWeight.Normal, tabular: true);
        }
        if (!string.IsNullOrEmpty(engine.Unit))
        {
            w += gap + MeasureText(engine.Unit, SplitBarTokens.BodyFontSize, FontWeight.Normal, tabular: false);
        }
        return w;
    }

    private double MeasureSegmentLineWidth(SplitBarReadoutSegmentState line)
    {
        double gap = SplitBarTokens.ReadoutSpacing;
        double w = SplitBarTokens.ReadoutSwatchSize + gap;
        if (!string.IsNullOrEmpty(line.Label))
        {
            w += MeasureText(line.Label, SplitBarTokens.BodyFontSize, FontWeight.Normal, tabular: false) + gap;
        }
        w += MeasureRollingWidthEstimate(line.ShareRoll, SplitBarTokens.ReadoutFontSize, FontWeight.Medium);
        w += gap + MeasureRollingWidthEstimate(line.ValueRoll, SplitBarTokens.BodyFontSize, FontWeight.Normal);
        return w;
    }

    private double MeasureText(string text, float size, FontWeight weight, bool tabular)
    {
        if (string.IsNullOrEmpty(text)) return 0.0;
        if (_textEngine is { } te)
        {
            return GetLayout(te, text, size, weight, tabular).Width;
        }
        return text.Length * size * (tabular ? 0.60 : 0.56);
    }

    private double MeasureRollingWidthEstimate(SplitBarRollingNumber number, float fontSize, FontWeight weight)
    {
        if (_textEngine is { } te)
        {
            return MeasureRollingWidth(te, number, fontSize, weight);
        }
        return number.Text.Length * fontSize * 0.60;
    }

    // ---- Zero-Allocation Odometer Digit Painting ----------------------------------------------

    private float MeasureRollingWidth(TextEngine te, SplitBarRollingNumber number, float fontSize, FontWeight weight)
    {
        var cols = number.Columns;
        if (cols.Length == 0) return 0f;

        var digits = GetDigitLayouts(te, fontSize, weight);
        float digitW = digits[0].Width;
        float total = 0f;
        for (int i = 0; i < cols.Length; i++)
        {
            total += cols[i].IsDigit ? digitW : GetCharLayout(te, cols[i].Glyph, fontSize, weight).Width;
        }
        return total;
    }

    private void PaintRollingNumber(
        DrawingContext dc,
        TextEngine te,
        SplitBarRollingNumber number,
        double wall,
        float startX,
        float topY,
        float lineHeight,
        float fontSize,
        FontWeight weight,
        Color color)
    {
        var cols = number.Columns;
        if (cols.Length == 0) return;

        var digits = GetDigitLayouts(te, fontSize, weight);
        float digitW = digits[0].Width;
        float digitH = digits[0].Height;
        float baselineY = topY + (lineHeight - digitH) * 0.5f;
        float x = startX;
        var paint = new Paint(color);

        for (int i = 0; i < cols.Length; i++)
        {
            ref readonly var col = ref cols[i];
            if (!col.IsDigit)
            {
                var chLayout = GetCharLayout(te, col.Glyph, fontSize, weight);
                chLayout.Paint(dc, new Point(x, topY + (lineHeight - chLayout.Height) * 0.5f), paint);
                x += chLayout.Width;
                continue;
            }

            double pos = col.Wheel.Value(wall);
            int low = (int)Math.Floor(pos);
            double frac = pos - low;

            if (frac < 0.002 || frac > 0.998)
            {
                int d = (((int)Math.Round(pos) % 10) + 10) % 10;
                digits[d].Paint(dc, new Point(x, baselineY), paint);
            }
            else
            {
                int d0 = ((low % 10) + 10) % 10;
                int d1 = (d0 + 1) % 10;

                dc.Save();
                dc.ClipRect(new Rect(x - 1f, topY, digitW + 2f, lineHeight), antiAlias: false);

                float y0 = baselineY - (float)(frac * lineHeight);
                float y1 = y0 + lineHeight;
                float a0 = (float)(1.0 - frac);
                float a1 = (float)frac;

                digits[d0].Paint(dc, new Point(x, y0), new Paint(new Color(color.R, color.G, color.B, color.A * a0)));
                digits[d1].Paint(dc, new Point(x, y1), new Paint(new Color(color.R, color.G, color.B, color.A * a1)));

                dc.Restore();
            }

            x += digitW;
        }
    }

    // ---- Text Layout Caches (Zero Per-Frame Allocations) --------------------------------------

    private static Filter? SelectBlurFilter(float blurRadius)
    {
        if (blurRadius < 0.15f) return null;
        int idx = Math.Clamp((int)MathF.Round(blurRadius / 0.25f) - 1, 0, s_blurFilters.Length - 1);
        return s_blurFilters[idx];
    }

    private TextLayout[] GetDigitLayouts(TextEngine te, float fontSize, FontWeight weight)
    {
        var key = (fontSize, weight);
        if (_digitCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        var arr = new TextLayout[10];
        for (int d = 0; d < 10; d++)
        {
            arr[d] = GetLayout(te, s_digitStrings[d], fontSize, weight, tabular: true);
        }
        _digitCache[key] = arr;
        return arr;
    }

    private TextLayout GetCharLayout(TextEngine te, char glyph, float fontSize, FontWeight weight)
    {
        var key = (glyph, fontSize, weight);
        if (_charCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_charCache.Count > 128) _charCache.Clear();
        var layout = GetLayout(te, glyph.ToString(), fontSize, weight, tabular: true);
        _charCache[key] = layout;
        return layout;
    }

    private TextLayout GetLayout(TextEngine engine, string text, float fontSize, FontWeight weight, bool tabular)
    {
        var key = (text, fontSize, weight, tabular);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_textCache.Count > 256)
        {
            _textCache.Clear();
        }
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : [],
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            MaxLines = 1,
        };
        var layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        _textCache[key] = layout;
        return layout;
    }
}
