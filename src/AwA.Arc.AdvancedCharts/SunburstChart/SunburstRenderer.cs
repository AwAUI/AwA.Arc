using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>One row of the floating tooltip matching TKCode.Arc's <c>ChartsBTipRow</c>.</summary>
internal sealed class SunburstTooltipRow
{
    public string? LeftText { get; init; }
    public float LeftSize { get; init; }
    public FontWeight LeftWeight { get; init; } = FontWeight.Normal;
    public Color LeftColor { get; init; }
    public string? RightText { get; init; }
    public float RightSize { get; init; }
    public FontWeight RightWeight { get; init; } = FontWeight.Medium;
    public Color RightColor { get; init; }
    public bool RightTabular { get; init; }
    public Color? Swatch { get; init; }
    public bool RoundSwatch { get; init; } = true;
    public double MinHeight { get; init; }
}

/// <summary>
/// Zero-allocation per-frame vector &amp; typography renderer for <see cref="SunburstChart"/> on AwAUI's
/// <see cref="DrawingSurface"/>, reproducing TKCode.Arc's <c>SunburstStage.Render</c>, <c>RollingDigits</c>,
/// and <c>ChartsBTooltip</c> 1:1.
/// </summary>
internal sealed class SunburstRenderer
{
    public const double TooltipPadX = 12.0;
    public const double TooltipPadY = 10.0;
    public const double TooltipMinWidth = 160.0;
    public const double TooltipMaxWidth = 240.0;
    public const double TooltipRadius = 14.0;
    public const double TooltipRowGap = 2.0;
    public const double TooltipColumnGap = 12.0;
    public const double TooltipSwatchSize = 10.0;
    public const double TooltipSwatchLead = 18.0;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly string[] s_digitStrings = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"];

    private static readonly Stroke s_activeStroke = new(2.0f);
    private static readonly Stroke s_focusRingStroke = new(2.0f);
    private static readonly Stroke s_centerRingStroke = new(1.0f);
    private static readonly Stroke s_tooltipBorderStroke = new(1.0f);

    // ShadowFloating tokens matching ArcDesignTokens.Compute (light & dark)
    private static readonly BoxShadow s_floatingShadowLight1 = new(0f, 16f, 36f, 0f, Color.FromRgba(0, 0, 0, 26));
    private static readonly BoxShadow s_floatingShadowLight2 = new(0f, 3f, 10f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_floatingShadowDark = new(0f, 18f, 42f, 0f, Color.FromRgba(0, 0, 0, 87));

    // Cached empty-state ring path
    private VectorPath? _emptyTrack;
    private (float Cx, float Cy, double Outer, double Inner) _emptyTrackKey;

    // Cached text layouts keyed WITHOUT color so hover/dim/fade never re-shape glyphs
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<(string Text, float FontSize, FontWeight Weight, bool Tabular, float MaxWidth), TextLayout> _textCache = new();

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required SunburstTree Tree { get; init; }
        public required SunburstEntry Center { get; init; }
        public required ReadOnlyMemory<double> SpringValues { get; init; }
        public required Point RingCenter { get; init; }
        public required double RingRadius { get; init; }
        public required double HoleRatio { get; init; }
        public required double SegmentGap { get; init; }
        public required double SegmentCorner { get; init; }
        public required bool IsEmpty { get; init; }
        public required string EmptyLabel { get; init; }
        public required SunburstEntry? Active { get; init; }
        public required bool CenterHover { get; init; }
        public required bool KeyboardFocus { get; init; }
        public required double Dim { get; init; }
        public required double LabelFade { get; init; }
        public required double RevealFade { get; init; }
        public required SunburstRollingDigits RollingDigits { get; init; }
        public required string FormattedCenterValue { get; init; }
        public required IReadOnlyList<SunburstTooltipRow> TooltipRows { get; init; }
        public required Point TooltipOrigin { get; init; }
        public required Size TooltipSize { get; init; }
        public required double TooltipPresence { get; init; }
    }

    public void RefreshFits(
        TextEngine? textEngine,
        ArcDesignTokens tokens,
        SunburstTree tree,
        double[] target,
        double radius)
    {
        var nodes = tree.Nodes;
        if (target.Length != nodes.Count * SunburstLayout.Slots)
        {
            return;
        }
        float fontSize = (float)(tokens.TypeXS > 0.0 ? tokens.TypeXS : 12.0);
        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            int at = i * SunburstLayout.Slots;
            node.Fit = SunburstLabelFit.None;
            if (target[at + 4] < 0.5 || radius <= 0.0 || string.IsNullOrEmpty(node.Label))
            {
                continue;
            }
            double textW;
            double textH;
            if (textEngine is not null)
            {
                var layout = GetLayout(textEngine, node.Label, fontSize, FontWeight.Medium, tabular: false, float.PositiveInfinity);
                textW = layout.Width;
                textH = layout.Height;
            }
            else
            {
                textW = node.Label.Length * fontSize * 0.55;
                textH = fontSize * 1.3;
            }
            node.Fit = SunburstLayout.Fit(
                textW,
                textH,
                target[at + 2] * radius,
                target[at + 3] * radius,
                target[at + 1] - target[at]);
        }
    }

    public Size MeasureTooltip(TextEngine? textEngine, IReadOnlyList<SunburstTooltipRow> rows)
    {
        if (rows.Count == 0)
        {
            return default;
        }
        double innerMax = TooltipMaxWidth - TooltipPadX * 2.0;
        double maxRowW = 0.0;
        double totalH = 0.0;

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            double lead = row.Swatch.HasValue ? TooltipSwatchLead : 0.0;
            double rightW = 0.0;
            double rightH = 0.0;
            if (!string.IsNullOrEmpty(row.RightText))
            {
                if (textEngine is not null)
                {
                    var rl = GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, float.PositiveInfinity);
                    rightW = rl.Width;
                    rightH = rl.Height;
                }
                else
                {
                    rightW = row.RightText.Length * row.RightSize * 0.56;
                    rightH = row.RightSize * 1.3;
                }
            }

            double leftAvail = Math.Max(16.0, innerMax - lead - (rightW > 0.0 ? rightW + TooltipColumnGap : 0.0));
            double leftW = 0.0;
            double leftH = 0.0;
            if (!string.IsNullOrEmpty(row.LeftText))
            {
                if (textEngine is not null)
                {
                    var ll = GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, (float)leftAvail);
                    leftW = Math.Min(ll.Width, leftAvail);
                    leftH = ll.Height;
                }
                else
                {
                    leftW = Math.Min(row.LeftText.Length * row.LeftSize * 0.54, leftAvail);
                    leftH = row.LeftSize * 1.3;
                }
            }

            double rowW = lead + leftW + (rightW > 0.0 ? TooltipColumnGap + rightW : 0.0);
            if (rowW > maxRowW) maxRowW = rowW;
            double rowH = Math.Max(row.MinHeight, Math.Max(leftH, rightH));
            totalH += (i > 0 ? TooltipRowGap : 0.0) + rowH;
        }

        double width = Math.Clamp(maxRowW + TooltipPadX * 2.0, TooltipMinWidth, TooltipMaxWidth);
        double height = totalH + TooltipPadY * 2.0;
        return new Size((float)width, (float)height);
    }

    public void Paint(DrawingContext dc, TextEngine? textEngine, in PaintState state)
    {
        if (!ReferenceEquals(_lastTextEngine, textEngine))
        {
            _lastTextEngine = textEngine;
            _textCache.Clear();
        }

        var center = state.RingCenter;
        double radius = state.RingRadius;
        if (radius <= 1.0)
        {
            return;
        }

        if (state.IsEmpty)
        {
            DrawEmpty(dc, textEngine, state, center, radius);
            return;
        }

        double revealFade = Math.Clamp(state.RevealFade, 0.0, 1.0);
        if (revealFade <= 0.005)
        {
            return;
        }

        var tokens = state.Tokens;
        var nodes = state.Tree.Nodes;
        var values = state.SpringValues.Span;
        var active = state.Active;
        double dim = Math.Clamp(state.Dim, 0.0, 1.0);
        double gap = state.SegmentGap;
        double corner = state.SegmentCorner;

        // 1. Draw every visible annular sector (node 0 is root, drawn inside hole)
        for (int i = 1; i < nodes.Count; i++)
        {
            int at = i * SunburstLayout.Slots;
            if (at + 4 >= values.Length)
            {
                break;
            }
            double alpha = values[at + 4];
            if (alpha < 0.01)
            {
                continue;
            }
            var node = nodes[i];
            double t0 = Math.Clamp(values[at], 0.0, 1.0);
            double t1 = Math.Clamp(values[at + 1], 0.0, 1.0);
            double r0 = values[at + 2];
            double r1 = values[at + 3];

            var path = EnsureSectorPath(node, center, radius, t0, t1, r0, r1, gap, corner);
            if (path is null)
            {
                continue;
            }

            // Thin slivers fade smoothly instead of drawing aliased hairlines.
            double breadth = Math.Clamp((SunburstLayout.SectorBreadth(r1 * radius, t0, t1, gap) - 1.0) / 3.0, 0.0, 1.0);
            if (breadth <= 0.005)
            {
                continue;
            }

            // Ancestor-trail + descendant spotlighting: illuminates root -> active -> children while dimming siblings.
            bool related = active is null || node.IsUnder(active) || active.IsUnder(node);
            double spotFactor = related ? 1.0 : (1.0 - 0.45 * dim);
            double finalAlpha = Math.Min(alpha, 1.0) * breadth * spotFactor * revealFade;
            if (finalAlpha <= 0.005)
            {
                continue;
            }

            var fill = finalAlpha >= 0.999 ? node.Fill : Oklch.WithAlpha(node.Fill, node.Fill.A * finalAlpha);
            dc.FillPath(path, fill);
        }

        // 2. Auto-oriented curved (Tangent) and Radial arc labels
        if (textEngine is not null)
        {
            DrawLabels(dc, textEngine, state, center, radius, values, revealFade);
        }

        // 3. Active segment crisp 2px outline
        if (active is not null)
        {
            int at = active.Index * SunburstLayout.Slots;
            if (at + 4 < values.Length && values[at + 4] > 0.5 && active.CachedPath is { } outline)
            {
                Color strokeColor = state.KeyboardFocus ? tokens.FocusRing : tokens.Foreground;
                dc.StrokePath(outline, strokeColor, s_activeStroke);
            }
        }

        // 4. Center hole (zoom-out ring + center label + rolling digits total)
        DrawCenter(dc, textEngine, state, center, radius, revealFade);

        // 5. Keyboard focus ring on outer boundary when ring is focused with no active segment
        if (state.KeyboardFocus && active is null)
        {
            var ring = new PathBuilder().AddCircle(center, (float)Math.Max(2.0, radius - 1.0)).ToPath();
            dc.StrokePath(ring, tokens.FocusRing, s_focusRingStroke);
        }

        // 6. Floating 3-row tooltip (above all rings, unclipped)
        if (textEngine is not null && state.TooltipPresence > 0.001 && state.TooltipRows.Count > 0)
        {
            DrawTooltip(dc, textEngine, state);
        }
    }

    private void DrawLabels(
        DrawingContext dc,
        TextEngine textEngine,
        in PaintState state,
        Point center,
        double radius,
        ReadOnlySpan<double> values,
        double revealFade)
    {
        double labelFade = Math.Clamp(state.LabelFade, 0.0, 1.0) * revealFade;
        if (labelFade < 0.01)
        {
            return;
        }

        var tokens = state.Tokens;
        var nodes = state.Tree.Nodes;
        var active = state.Active;
        double dim = Math.Clamp(state.Dim, 0.0, 1.0);
        float fontSize = (float)(tokens.TypeXS > 0.0 ? tokens.TypeXS : 12.0);

        for (int i = 1; i < nodes.Count; i++)
        {
            var node = nodes[i];
            int at = i * SunburstLayout.Slots;
            if (at + 4 >= values.Length)
            {
                break;
            }
            if (node.Fit == SunburstLabelFit.None || string.IsNullOrEmpty(node.Label) || values[at + 4] < 0.5)
            {
                continue;
            }

            double turn = (values[at] + values[at + 1]) * 0.5;
            double angle = turn * SunburstLayout.Tau - Math.PI * 0.5;
            double middle = (values[at + 2] + values[at + 3]) * 0.5 * radius;
            float x = (float)(center.X + middle * Math.Cos(angle));
            float y = (float)(center.Y + middle * Math.Sin(angle));

            // Upright orientation along the arc (Tangent) or across the band (Radial): never upside down.
            double rotation = node.Fit == SunburstLabelFit.Tangent
                ? angle + Math.PI * 0.5 + (Math.Sin(angle) > 0.0 ? Math.PI : 0.0)
                : angle + (Math.Cos(angle) < 0.0 ? Math.PI : 0.0);

            bool related = active is null || node.IsUnder(active) || active.IsUnder(node);
            double alpha = labelFade * (related ? 1.0 : 1.0 - 0.45 * dim);
            if (alpha <= 0.01)
            {
                continue;
            }

            var layout = GetLayout(textEngine, node.Label, fontSize, FontWeight.Medium, tabular: false, float.PositiveInfinity);
            dc.Save();
            dc.Transform(Matrix3x2.CreateRotation((float)rotation) * Matrix3x2.CreateTranslation(x, y));
            layout.Paint(
                dc,
                new Point(-layout.Width * 0.5f, -layout.Height * 0.5f),
                new Paint(Oklch.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha)));
            dc.Restore();
        }
    }

    private void DrawCenter(
        DrawingContext dc,
        TextEngine? textEngine,
        in PaintState state,
        Point center,
        double radius,
        double revealFade)
    {
        var tokens = state.Tokens;
        double hole = Math.Max(4.0, radius * state.HoleRatio - state.SegmentGap);
        bool canZoomOut = state.Center.Parent is not null;

        if (canZoomOut)
        {
            if (state.CenterHover)
            {
                dc.FillCircle(center, (float)hole, Oklch.WithAlpha(tokens.Foreground, 0.06));
                var hoverRing = new PathBuilder().AddCircle(center, (float)Math.Max(2.0, hole - 0.5)).ToPath();
                dc.StrokePath(hoverRing, Oklch.WithAlpha(tokens.Foreground, 0.18), s_centerRingStroke);
            }
            else
            {
                var zoomRing = new PathBuilder().AddCircle(center, (float)Math.Max(2.0, hole - 0.5)).ToPath();
                dc.StrokePath(zoomRing, Oklch.WithAlpha(tokens.Border, 0.72), s_centerRingStroke);
            }
        }

        if (textEngine is null)
        {
            return;
        }

        double textFade = Math.Clamp(state.LabelFade, 0.0, 1.0) * revealFade;
        double valueFade = revealFade;

        float xsSize = (float)(tokens.TypeXS > 0.0 ? tokens.TypeXS : 12.0);
        float xlSize = (float)(tokens.TypeXL > 0.0 ? tokens.TypeXL : 20.0);
        float baseSize = (float)(tokens.TypeBase > 0.0 ? tokens.TypeBase : 15.0);

        double labelRoom = Math.Max(10.0, hole * 2.0 * 0.80);
        double valueRoom = Math.Max(10.0, hole * 2.0 * 0.84);

        var labelLayout = GetLayout(textEngine, state.Center.Label, xsSize, FontWeight.Normal, tabular: false, (float)labelRoom);
        double labelHeight = xsSize * 1.4;

        // Measure value height (either rolling digits or fallback constrained text)
        var rolling = state.RollingDigits;
        bool useRolling = rolling.HasNumber && rolling.Columns.Count > 0;
        double valueHeight;
        double valueWidth;
        float digitCellW = 0f;
        float lineHeight = 0f;
        TextLayout? prefixLayout = null;
        TextLayout? suffixLayout = null;
        TextLayout? fallbackLayout = null;

        if (useRolling)
        {
            var zeroLayout = GetLayout(textEngine, "0", xlSize, FontWeight.Medium, tabular: true, float.PositiveInfinity);
            digitCellW = zeroLayout.Width;
            lineHeight = zeroLayout.Height;
            valueHeight = lineHeight;

            if (!string.IsNullOrEmpty(rolling.Prefix))
            {
                string safePrefix = rolling.Prefix.Replace(' ', '\u00A0');
                prefixLayout = GetLayout(textEngine, safePrefix, xlSize, FontWeight.Medium, tabular: true, float.PositiveInfinity);
            }
            if (!string.IsNullOrEmpty(rolling.Suffix))
            {
                string safeSuffix = rolling.Suffix.Replace(' ', '\u00A0');
                suffixLayout = GetLayout(textEngine, safeSuffix, xlSize, FontWeight.Medium, tabular: true, float.PositiveInfinity);
            }

            double w = (prefixLayout?.Width ?? 0.0) + (suffixLayout?.Width ?? 0.0);
            for (int i = 0; i < rolling.Columns.Count; i++)
            {
                var col = rolling.Columns[i];
                if (col.IsDigit)
                {
                    w += digitCellW;
                }
                else
                {
                    var sep = GetLayout(textEngine, col.Glyph.ToString(), xlSize, FontWeight.Medium, tabular: true, float.PositiveInfinity);
                    w += sep.Width;
                }
            }
            valueWidth = w;
        }
        else
        {
            fallbackLayout = GetLayout(textEngine, state.FormattedCenterValue, baseSize, FontWeight.Medium, tabular: true, (float)valueRoom);
            valueWidth = fallbackLayout.Width;
            valueHeight = fallbackLayout.Height;
        }

        double scale = useRolling && valueWidth > valueRoom && valueWidth > 0.0 ? valueRoom / valueWidth : 1.0;
        double scaledValueH = valueHeight * scale;
        double totalBlockH = labelHeight + scaledValueH;
        double top = center.Y - totalBlockH * 0.5;

        // Center node label
        if (textFade > 0.01)
        {
            labelLayout.Paint(
                dc,
                new Point((float)(center.X - labelLayout.Width * 0.5), (float)(top + (labelHeight - labelLayout.Height) * 0.5)),
                new Paint(Oklch.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * textFade)));
        }

        // Center value (rolling odometer or constrained fallback)
        if (valueFade > 0.01)
        {
            var fgPaint = new Paint(Oklch.WithAlpha(tokens.Foreground, tokens.Foreground.A * valueFade));
            if (useRolling)
            {
                double valCenterY = top + labelHeight + scaledValueH * 0.5;
                dc.Save();
                if (scale < 0.999)
                {
                    dc.Transform(Matrix3x2.CreateScale((float)scale, (float)scale, new Vector2(center.X, (float)valCenterY)));
                }

                double cursorX = center.X - valueWidth * 0.5;
                double lineTop = valCenterY - lineHeight * 0.5;
                double pitch = xlSize * 1.1;

                if (prefixLayout is not null)
                {
                    prefixLayout.Paint(dc, new Point((float)cursorX, (float)lineTop), fgPaint);
                    cursorX += prefixLayout.Width;
                }

                for (int i = 0; i < rolling.Columns.Count; i++)
                {
                    var col = rolling.Columns[i];
                    if (col.IsDigit)
                    {
                        double pos = col.Pos;
                        int baseInt = (int)Math.Floor(pos);
                        double frac = pos - baseInt;
                        int d0 = ((baseInt % 10) + 10) % 10;
                        int d1 = (d0 + 1) % 10;

                        if (frac <= 0.001)
                        {
                            var dl = GetLayout(textEngine, s_digitStrings[d0], xlSize, FontWeight.Medium, tabular: true, float.PositiveInfinity);
                            dl.Paint(dc, new Point((float)(cursorX + (digitCellW - dl.Width) * 0.5), (float)lineTop), fgPaint);
                        }
                        else
                        {
                            dc.Save();
                            dc.ClipRect(new Rect((float)(cursorX - 1.0), (float)lineTop, digitCellW + 2f, lineHeight));
                            var dl0 = GetLayout(textEngine, s_digitStrings[d0], xlSize, FontWeight.Medium, tabular: true, float.PositiveInfinity);
                            var dl1 = GetLayout(textEngine, s_digitStrings[d1], xlSize, FontWeight.Medium, tabular: true, float.PositiveInfinity);
                            double y0 = lineTop - frac * pitch;
                            double y1 = y0 + pitch;
                            dl0.Paint(dc, new Point((float)(cursorX + (digitCellW - dl0.Width) * 0.5), (float)y0), fgPaint);
                            dl1.Paint(dc, new Point((float)(cursorX + (digitCellW - dl1.Width) * 0.5), (float)y1), fgPaint);
                            dc.Restore();
                        }
                        cursorX += digitCellW;
                    }
                    else
                    {
                        var sep = GetLayout(textEngine, col.Glyph.ToString(), xlSize, FontWeight.Medium, tabular: true, float.PositiveInfinity);
                        sep.Paint(dc, new Point((float)cursorX, (float)lineTop), fgPaint);
                        cursorX += sep.Width;
                    }
                }

                if (suffixLayout is not null)
                {
                    suffixLayout.Paint(dc, new Point((float)cursorX, (float)lineTop), fgPaint);
                }

                dc.Restore();
            }
            else if (fallbackLayout is not null)
            {
                fallbackLayout.Paint(
                    dc,
                    new Point((float)(center.X - fallbackLayout.Width * 0.5), (float)(top + labelHeight)),
                    fgPaint);
            }
        }
    }

    private void DrawEmpty(DrawingContext dc, TextEngine? textEngine, in PaintState state, Point center, double radius)
    {
        var tokens = state.Tokens;
        double outer = Math.Max(2.0, radius - 1.0);
        double inner = Math.Max(1.0, radius * state.HoleRatio);
        var key = (center.X, center.Y, outer, inner);
        if (_emptyTrackKey != key || _emptyTrack is null)
        {
            _emptyTrackKey = key;
            _emptyTrack = SunburstLayout.BuildSectorPath(center, outer, inner, 0.0, 1.0, 0.0, 0.0);
        }

        if (_emptyTrack is not null)
        {
            dc.FillPath(_emptyTrack, Oklch.MixOklab(tokens.Surface, tokens.Foreground, 0.06));
        }

        if (textEngine is not null && !string.IsNullOrEmpty(state.EmptyLabel))
        {
            float xs = (float)(tokens.TypeXS > 0.0 ? tokens.TypeXS : 12.0);
            double room = Math.Max(10.0, inner * 2.0 * 0.94);
            var layout = GetLayout(textEngine, state.EmptyLabel, xs, FontWeight.Normal, tabular: false, (float)room);
            layout.Paint(
                dc,
                new Point(center.X - layout.Width * 0.5f, center.Y - layout.Height * 0.5f),
                new Paint(tokens.TextMuted));
        }
    }

    private void DrawTooltip(DrawingContext dc, TextEngine textEngine, in PaintState state)
    {
        double presence = Math.Clamp(state.TooltipPresence, 0.0, 1.0);
        var rect = new Rect(state.TooltipOrigin.X, state.TooltipOrigin.Y, state.TooltipSize.Width, state.TooltipSize.Height);
        if (rect.Width <= 2f || rect.Height <= 2f)
        {
            return;
        }

        var tokens = state.Tokens;
        var rr = new RoundRect(rect, (float)TooltipRadius);
        float scale = (float)(0.96 + 0.04 * presence);
        var center = rect.Center;

        bool useLayer = presence < 0.995;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions((float)presence));
        }

        bool useScale = MathF.Abs(scale - 1f) > 0.0005f;
        if (useScale)
        {
            dc.Save();
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(center.X, center.Y)));
        }

        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(rr, s_floatingShadowDark);
        }
        else
        {
            dc.DrawBoxShadow(rr, s_floatingShadowLight1);
            dc.DrawBoxShadow(rr, s_floatingShadowLight2);
        }

        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), (float)TooltipRadius), tokens.Border, s_tooltipBorderStroke);

        double y = rect.Top + TooltipPadY;
        double rightEdge = rect.Right - TooltipPadX;
        double innerMax = Math.Max(16.0, rect.Width - TooltipPadX * 2.0);

        for (int i = 0; i < state.TooltipRows.Count; i++)
        {
            var row = state.TooltipRows[i];
            if (i > 0) y += TooltipRowGap;

            TextLayout? rightLayout = !string.IsNullOrEmpty(row.RightText)
                ? GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, float.PositiveInfinity)
                : null;

            double lead = row.Swatch.HasValue ? TooltipSwatchLead : 0.0;
            double leftAvail = Math.Max(16.0, innerMax - lead - (rightLayout is not null ? rightLayout.Width + TooltipColumnGap : 0.0));
            TextLayout? leftLayout = !string.IsNullOrEmpty(row.LeftText)
                ? GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, (float)leftAvail)
                : null;

            double rowH = Math.Max(row.MinHeight, Math.Max(leftLayout?.Height ?? 0.0, rightLayout?.Height ?? 0.0));
            double x = rect.Left + TooltipPadX;

            if (row.Swatch is { } swatch)
            {
                float sw = (float)TooltipSwatchSize;
                var swRect = new Rect((float)x, (float)(y + (rowH - sw) * 0.5), sw, sw);
                float swRad = row.RoundSwatch ? sw * 0.5f : 3f;
                dc.FillRoundRect(new RoundRect(swRect, swRad), swatch);
                x += TooltipSwatchLead;
            }

            if (leftLayout is not null)
            {
                leftLayout.Paint(dc, new Point((float)x, (float)(y + (rowH - leftLayout.Height) * 0.5)), new Paint(row.LeftColor));
            }

            if (rightLayout is not null)
            {
                rightLayout.Paint(
                    dc,
                    new Point((float)(rightEdge - rightLayout.Width), (float)(y + (rowH - rightLayout.Height) * 0.5)),
                    new Paint(row.RightColor));
            }

            y += rowH;
        }

        if (useScale)
        {
            dc.Restore();
        }
        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    private static VectorPath? EnsureSectorPath(
        SunburstEntry node,
        Point center,
        double radius,
        double t0,
        double t1,
        double r0,
        double r1,
        double gap,
        double corner)
    {
        var key = (center.X, center.Y, radius, t0, t1, r0, r1, gap, corner);
        if (node.PathKey != key)
        {
            node.PathKey = key;
            double outer = r1 * radius - gap * 0.5;
            double inner = Math.Max(0.5, r0 * radius + gap * 0.5);
            node.CachedPath = outer - inner < 0.5
                ? null
                : SunburstLayout.BuildSectorPath(center, outer, inner, t0, t1, gap, corner);
        }
        return node.CachedPath;
    }

    private TextLayout GetLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth)
    {
        float quantizedW = float.IsInfinity(maxWidth) ? float.PositiveInfinity : MathF.Round(maxWidth * 2f) * 0.5f;
        var key = (text, fontSize, weight, tabular, quantizedW);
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
            Ellipsis = float.IsInfinity(quantizedW) ? null : ParagraphStyle.HorizontalEllipsis,
        };
        var layout = engine.CreateLayout(text, para, quantizedW);
        _textCache[key] = layout;
        return layout;
    }
}
