using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Cached layout and bounding box for one exterior axis label.</summary>
internal sealed class RadarAxisLabelLayout
{
    public required string Text { get; init; }
    public required int Side { get; init; }
    public required double Width { get; init; }
    public required double Height { get; init; }
    public required int LineCount { get; init; }
    public TextLayout? RestLayout { get; init; }
    public TextLayout? ActiveLayout { get; init; }
    public Point Origin { get; set; }
    public Rect Box { get; set; }
}

/// <summary>One row of the comparative multi-series floating tooltip matching TKCode.Arc's <c>ChartsBTipRow</c>.</summary>
internal sealed class RadarTooltipRow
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
    public Color? LineKeyColor { get; init; }
    public int LineKeyPatternIndex { get; init; } = -1;
    public double Indent { get; init; }
    public double MarginTop { get; init; }
    public double MinHeight { get; init; }
}

/// <summary>
/// Zero-allocation per-frame vector &amp; typography renderer for <see cref="RadarChart"/> on AwAUI's
/// <see cref="DrawingSurface"/>, reproducing TKCode.Arc's <c>RadarChart.Drawing.cs</c> and <c>ChartsBTooltip.cs</c> 1:1.
/// </summary>
internal sealed class RadarChartRenderer
{
    public const double CompactWidth = 360.0;
    public const double MinRadius = 24.0;
    public const double Inset = 4.0;
    public const double InnerRingAlpha = 0.6;

    public const double TooltipPadX = 12.0;
    public const double TooltipPadY = 10.0;
    public const double TooltipMinWidth = 170.0;
    public const double TooltipMaxWidth = 260.0;
    public const double TooltipRadius = 14.0;
    public const double TooltipRowGap = 2.0;
    public const double TooltipColumnGap = 12.0;
    public const double LineKeyGap = 7.0;

    /// <summary>
    /// Six distinct dash patterns (in pen-thickness multiples, matching TKCode.Arc's <c>s_lineKeys</c>).
    /// More patterns than hues (6 vs 4), so repeating a hue never repeats the line pattern.
    /// </summary>
    private static readonly (float[]? Multipliers, string Name)[] s_lineKeys =
    [
        (null, "solid"),
        ([3f, 3f], "dashed"),
        ([0.01f, 2.5f], "dotted"),
        ([4f, 2.5f, 0.01f, 2.5f], "dash-dot"),
        ([7f, 3f], "long-dashed"),
        ([7f, 2.5f, 0.01f, 2.5f], "long dash-dot"),
    ];

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_gridStroke = new(1f);
    private static readonly Stroke s_activeSpokeStroke = new(1.25f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_focusRingStroke = new(2f);
    private static readonly Stroke s_tooltipBorderStroke = new(1f);

    // ShadowFloating matching ArcDesignTokens (light 2-layer / dark 1-layer)
    private static readonly BoxShadow s_floatingShadowLight1 = new(0f, 16f, 36f, 0f, Color.FromRgba(0, 0, 0, 26));
    private static readonly BoxShadow s_floatingShadowLight2 = new(0f, 3f, 10f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_floatingShadowDark = new(0f, 18f, 42f, 0f, Color.FromRgba(0, 0, 0, 87));

    // Cached ring geometries (rebuilt only when center, radius, rings, axis count, or grid shape change)
    private readonly List<VectorPath> _ringPaths = new();
    private (float Cx, float Cy, double Radius, int Rings, int AxisCount, RadarGridShape Shape) _ringKey;

    // Cached series strokes per (patternIndex, quantized thickness)
    private float _cachedStrokeThickness = -1f;
    private readonly Stroke[] _seriesStrokes = new Stroke[s_lineKeys.Length];
    private Stroke _solidMarkerStroke = new(2f, StrokeCap.Round, StrokeJoin.Round);

    // Cached text layouts (keyed without color so color changes never re-shape glyphs)
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<(string Text, float FontSize, FontWeight Weight, bool Tabular, TextAlign Align, bool Wrap, float MaxWidth), TextLayout> _textCache = new();

    public readonly struct WebLayout
    {
        public required Point Center { get; init; }
        public required double Radius { get; init; }
        public required double WebHeight { get; init; }
        public required Rect WebRect { get; init; }
        public required bool IsCompact { get; init; }
        public required double LabelGap { get; init; }
        public required double LabelMaxWidth { get; init; }
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required bool IsEmpty { get; init; }
        public required string EmptyLabel { get; init; }
        public required RadarGridShape GridShape { get; init; }
        public required int Rings { get; init; }
        public required double FillOpacity { get; init; }
        public required double StrokeThickness { get; init; }
        public required double MarkerRadius { get; init; }
        public required double LineKeyWidth { get; init; }
        public required WebLayout Layout { get; init; }
        public required double[] UnitX { get; init; }
        public required double[] UnitY { get; init; }
        public required IReadOnlyList<RadarChartShape> Shapes { get; init; }
        public required IReadOnlySet<string> HiddenSeries { get; init; }
        public required IReadOnlyList<RadarAxisLabelLayout> Labels { get; init; }
        public required double RevealFade { get; init; }
        public required double Unfold { get; init; }
        public required double Dim { get; init; }
        public required int ForwardIndex { get; init; }
        public required int ActiveAxisIndex { get; init; }
        public required double AxisPosition { get; init; }
        public required double MarkerFade { get; init; }
        public required bool ShowFocusRing { get; init; }
        public required IReadOnlyList<RadarTooltipRow> TooltipRows { get; init; }
        public required Point TooltipOrigin { get; init; }
        public required Size TooltipSize { get; init; }
        public required double TooltipPresence { get; init; }
    }

    public static string LineKeyName(int index)
        => s_lineKeys[((index % s_lineKeys.Length) + s_lineKeys.Length) % s_lineKeys.Length].Name;

    public static Color SeriesColor(ArcDesignTokens tokens, int index, Color? explicitColor = null)
    {
        if (explicitColor.HasValue)
        {
            return explicitColor.Value;
        }
        return (((index % 4) + 4) % 4) switch
        {
            0 => tokens.Series1,
            1 => tokens.Series2,
            2 => tokens.Series3,
            _ => tokens.Series4,
        };
    }

    /// <summary>-1 for labels left of the web, 1 for labels right of it, 0 for labels centred over or under it.</summary>
    public static int Side(double unitX) => unitX > 0.2 ? 1 : unitX < -0.2 ? -1 : 0;

    /// <summary>Creates a stroke for the given line-key pattern index (scaled by stroke thickness for AwAUI pixel space).</summary>
    public static Stroke CreateLineKeyStroke(int patternIndex, float thickness)
    {
        float t = MathF.Max(0.5f, thickness);
        int idx = ((patternIndex % s_lineKeys.Length) + s_lineKeys.Length) % s_lineKeys.Length;
        var mults = s_lineKeys[idx].Multipliers;
        if (mults is null)
        {
            return new Stroke(t, StrokeCap.Round, StrokeJoin.Round);
        }
        var dashes = new float[mults.Length];
        for (int i = 0; i < mults.Length; i++)
        {
            dashes[i] = mults[i] * t;
        }
        return new Stroke(t, StrokeCap.Round, StrokeJoin.Round, dashes: dashes);
    }

    public Stroke GetSeriesStroke(int seriesIndex, double thickness)
    {
        float t = MathF.Max(0.5f, (float)thickness);
        EnsureStrokes(t);
        int idx = ((seriesIndex % s_lineKeys.Length) + s_lineKeys.Length) % s_lineKeys.Length;
        return _seriesStrokes[idx];
    }

    private void EnsureStrokes(float thickness)
    {
        if (MathF.Abs(_cachedStrokeThickness - thickness) <= 0.01f && _seriesStrokes[0] is not null)
        {
            return;
        }
        _cachedStrokeThickness = thickness;
        for (int i = 0; i < s_lineKeys.Length; i++)
        {
            _seriesStrokes[i] = CreateLineKeyStroke(i, thickness);
        }
        _solidMarkerStroke = new Stroke(thickness, StrokeCap.Round, StrokeJoin.Round);
    }

    /// <summary>
    /// Computes axis label layouts and fits the largest web (up to <paramref name="maxDiameter"/>) whose
    /// exterior axis labels fit cleanly inside <paramref name="width"/> × <paramref name="height"/> without colliding
    /// with the web or clipping outside the box — exact 1:1 port of TKCode.Arc's <c>Fit</c> + <c>PlaceLabels</c>.
    /// </summary>
    public WebLayout ComputeLayout(
        TextEngine? textEngine,
        ArcDesignTokens tokens,
        IReadOnlyList<RadarAxis> axes,
        double[] unitX,
        double[] unitY,
        double width,
        double height,
        double maxDiameter,
        double labelGap,
        double compactLabelGap,
        double labelWidth,
        double compactLabelWidth,
        List<RadarAxisLabelLayout> labelsOut)
    {
        if (!ReferenceEquals(textEngine, _lastTextEngine))
        {
            _lastTextEngine = textEngine;
            _textCache.Clear();
        }

        bool compact = width < CompactWidth;
        double gap = compact ? compactLabelGap : labelGap;
        double maxLabelW = compact ? compactLabelWidth : labelWidth;
        float fontSize = (float)tokens.TypeXS;

        labelsOut.Clear();
        for (int i = 0; i < axes.Count; i++)
        {
            int side = Side(unitX[i]);
            var align = side > 0 ? TextAlign.Left : side < 0 ? TextAlign.Right : TextAlign.Center;
            string text = axes[i].Label ?? string.Empty;
            TextLayout? rest = null;
            TextLayout? active = null;
            double w;
            double h;
            int lineCount;
            if (textEngine is not null)
            {
                rest = GetLayout(textEngine, text, fontSize, FontWeight.Normal, tabular: false, align, wrap: compact, (float)maxLabelW);
                active = GetLayout(textEngine, text, fontSize, FontWeight.Medium, tabular: false, align, wrap: compact, (float)maxLabelW);
                w = Math.Min(maxLabelW, Math.Max(rest.Width, active.Width));
                h = Math.Max(rest.Height, active.Height);
                lineCount = Math.Max(1, rest.LineCount);
            }
            else
            {
                double estW = EstimateTextWidth(text, fontSize);
                if (compact && estW > maxLabelW && text.Contains(' ', StringComparison.Ordinal))
                {
                    w = Math.Min(maxLabelW, estW * 0.62);
                    h = fontSize * 2.6;
                    lineCount = 2;
                }
                else
                {
                    w = Math.Min(maxLabelW, estW);
                    h = fontSize * 1.35;
                    lineCount = 1;
                }
            }

            labelsOut.Add(new RadarAxisLabelLayout
            {
                Text = text,
                Side = side,
                Width = w,
                Height = h,
                LineCount = lineCount,
                RestLayout = rest,
                ActiveLayout = active,
            });
        }

        double radius = Math.Max(MinRadius, maxDiameter * 0.5);
        double half = width * 0.5 - Inset;
        for (int i = 0; i < labelsOut.Count; i++)
        {
            double ax = Math.Abs(unitX[i]);
            if (ax < 0.01)
            {
                continue;
            }
            double reach = labelsOut[i].Side == 0 ? labelsOut[i].Width * 0.5 : labelsOut[i].Width;
            radius = Math.Min(radius, (half - reach) / ax - gap);
        }
        radius = Math.Max(MinRadius, radius);

        var (above, below) = VerticalExtent(radius, gap, unitY, labelsOut);
        if (!double.IsInfinity(height) && above + below + 2.0 * Inset > height)
        {
            double up = 0.0;
            double down = 0.0;
            for (int i = 0; i < labelsOut.Count; i++)
            {
                up = Math.Max(up, -unitY[i]);
                down = Math.Max(down, unitY[i]);
            }
            radius = Math.Max(MinRadius, radius - (above + below + 2.0 * Inset - height) / Math.Max(0.1, up + down));
            (above, below) = VerticalExtent(radius, gap, unitY, labelsOut);
        }

        double webHeight = above + below + 2.0 * Inset;
        double spare = double.IsInfinity(height) ? 0.0 : Math.Max(0.0, height - webHeight) * 0.5;
        var center = new Point((float)(width * 0.5), (float)(Inset + above + spare));
        var webRect = new Rect(0f, (float)spare, (float)width, (float)webHeight);

        // Place each exterior label with side-aware anchor alignment
        for (int i = 0; i < labelsOut.Count; i++)
        {
            var lbl = labelsOut[i];
            double ax = center.X + unitX[i] * (radius + gap);
            double ay = center.Y + unitY[i] * (radius + gap);
            double top = unitY[i] < -0.2 ? ay - lbl.Height : unitY[i] > 0.2 ? ay : ay - lbl.Height * 0.5;
            double originX = lbl.Side > 0 ? ax : lbl.Side < 0 ? ax - maxLabelW : ax - maxLabelW * 0.5;
            double boxX = lbl.Side > 0 ? ax : lbl.Side < 0 ? ax - lbl.Width : ax - lbl.Width * 0.5;
            lbl.Origin = new Point((float)originX, (float)top);
            lbl.Box = new Rect((float)boxX, (float)top, (float)lbl.Width, (float)lbl.Height);
        }

        return new WebLayout
        {
            Center = center,
            Radius = radius,
            WebHeight = webHeight,
            WebRect = webRect,
            IsCompact = compact,
            LabelGap = gap,
            LabelMaxWidth = maxLabelW,
        };
    }

    public double ComputePreferredHeight(
        TextEngine? textEngine,
        ArcDesignTokens tokens,
        IReadOnlyList<RadarAxis> axes,
        double[] unitX,
        double[] unitY,
        double width,
        double maxDiameter,
        double labelGap,
        double compactLabelGap,
        double labelWidth,
        double compactLabelWidth)
    {
        if (axes.Count < 3)
        {
            return 160.0;
        }
        var scratch = new List<RadarAxisLabelLayout>(axes.Count);
        var layout = ComputeLayout(
            textEngine,
            tokens,
            axes,
            unitX,
            unitY,
            width,
            double.PositiveInfinity,
            maxDiameter,
            labelGap,
            compactLabelGap,
            labelWidth,
            compactLabelWidth,
            scratch);
        return Math.Ceiling(layout.WebHeight);
    }

    public Size MeasureTooltip(TextEngine? textEngine, IReadOnlyList<RadarTooltipRow> rows, double chartWidth)
    {
        if (rows.Count == 0)
        {
            return default;
        }
        double maxW = Math.Max(120.0, Math.Min(TooltipMaxWidth, chartWidth > 0 ? chartWidth : TooltipMaxWidth));
        double minW = Math.Min(TooltipMinWidth, maxW);
        double innerMax = Math.Max(20.0, maxW - TooltipPadX * 2.0);
        double maxRowW = 0.0;
        double totalH = 0.0;

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            double lead = row.Indent;
            double rightW = 0.0;
            double rightH = 0.0;
            if (!string.IsNullOrEmpty(row.RightText))
            {
                if (textEngine is not null)
                {
                    var rl = GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, TextAlign.Left, wrap: false, float.PositiveInfinity);
                    rightW = rl.Width;
                    rightH = rl.Height;
                }
                else
                {
                    rightW = EstimateTextWidth(row.RightText, row.RightSize);
                    rightH = row.RightSize * 1.35;
                }
            }

            double leftAvail = Math.Max(10.0, innerMax - lead - (rightW > 0.0 ? rightW + TooltipColumnGap : 0.0));
            double leftW = 0.0;
            double leftH = 0.0;
            if (!string.IsNullOrEmpty(row.LeftText))
            {
                if (textEngine is not null)
                {
                    var ll = GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, TextAlign.Left, wrap: false, (float)leftAvail);
                    leftW = Math.Min(leftAvail, ll.Width);
                    leftH = ll.Height;
                }
                else
                {
                    leftW = Math.Min(leftAvail, EstimateTextWidth(row.LeftText, row.LeftSize));
                    leftH = row.LeftSize * 1.35;
                }
            }

            double rowW = lead + leftW + (rightW > 0.0 ? TooltipColumnGap + rightW : 0.0);
            maxRowW = Math.Max(maxRowW, rowW);
            double rowH = Math.Max(row.MinHeight, Math.Max(leftH, rightH));
            totalH += (i > 0 ? TooltipRowGap : 0.0) + row.MarginTop + rowH;
        }

        double w = Math.Clamp(maxRowW + TooltipPadX * 2.0, minW, maxW);
        double h = totalH + TooltipPadY * 2.0;
        return new Size((float)Math.Ceiling(w), (float)Math.Ceiling(h));
    }

    /// <summary>
    /// Exact 1:1 port of TKCode.Arc's <c>RadarChart.PlaceTooltip</c>: places the comparative tooltip
    /// beyond the active axis label, outward from the web; without room outward it shifts above/below
    /// or beside the label without covering the label or markers, and never leaves the chart bounds.
    /// </summary>
    public static Point PlaceTooltip(
        int axisIndex,
        double[] unitX,
        double[] unitY,
        IReadOnlyList<RadarAxisLabelLayout> labels,
        Size tipSize,
        Size box,
        double tooltipGap)
    {
        if (axisIndex < 0 || axisIndex >= labels.Count || axisIndex >= unitX.Length)
        {
            return default;
        }
        var label = labels[axisIndex].Box;
        double gap = tooltipGap;
        int side = Side(unitX[axisIndex]);
        double above = label.Top - gap - tipSize.Height;
        double below = label.Bottom + gap;
        bool fitsAbove = above >= 0.0;
        bool fitsBelow = below + tipSize.Height <= box.Height;
        double x;
        double y;

        if (side != 0)
        {
            x = side > 0 ? label.Right + gap : label.Left - gap - tipSize.Width;
            y = label.Center.Y - tipSize.Height * 0.5;
            if (x < 0.0 || x + tipSize.Width > box.Width)
            {
                // No room outward: place above or below the label, flush to the outer edge on that side
                // so the tooltip stays clear of both the active label and neighbouring top/bottom axis labels.
                x = side > 0 ? box.Width - tipSize.Width : 0.0;
                y = (unitY[axisIndex] <= 0.0 && fitsAbove) || !fitsBelow ? above : below;
            }
        }
        else
        {
            x = label.Center.X - tipSize.Width * 0.5;
            y = unitY[axisIndex] < 0.0 ? above : below;
            if (unitY[axisIndex] < 0.0 ? !fitsAbove : !fitsBelow)
            {
                double right = label.Right + gap;
                double left = label.Left - gap - tipSize.Width;
                if (right + tipSize.Width <= box.Width)
                {
                    x = right;
                    y = label.Top;
                }
                else if (left >= 0.0)
                {
                    x = left;
                    y = label.Top;
                }
                else
                {
                    // Too narrow beside it as well: move to the far edge of the chart so this axis stays clear.
                    y = unitY[axisIndex] < 0.0 ? box.Height - tipSize.Height : 0.0;
                }
            }
        }

        double cx = Math.Clamp(x, 0.0, Math.Max(0.0, box.Width - tipSize.Width));
        double cy = Math.Clamp(y, 0.0, Math.Max(0.0, box.Height - tipSize.Height));
        return new Point((float)cx, (float)cy);
    }

    public void Paint(DrawingSurfacePaintContext ctx, in PaintState state)
    {
        var dc = ctx.DrawingContext;
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }

        var textEngine = ctx.TextEngine;
        if (!ReferenceEquals(textEngine, _lastTextEngine))
        {
            _lastTextEngine = textEngine;
            _textCache.Clear();
        }

        EnsureStrokes((float)state.StrokeThickness);
        var tokens = state.Tokens;

        if (state.IsEmpty)
        {
            PaintEmpty(dc, textEngine, tokens, box, state.EmptyLabel);
            return;
        }

        double revealFade = Math.Clamp(state.RevealFade, 0.0, 1.0);
        if (revealFade <= 0.001)
        {
            return;
        }

        bool useRevealLayer = revealFade < 0.995;
        if (useRevealLayer)
        {
            dc.PushLayer(new LayerOptions((float)revealFade));
        }

        double unfold = Math.Max(0.0, state.Unfold);
        var center = state.Layout.Center;
        if (unfold > 0.001)
        {
            bool useUnfoldScale = Math.Abs(unfold - 1.0) > 0.0005;
            if (useUnfoldScale)
            {
                dc.Save();
                dc.Transform(Matrix3x2.CreateScale((float)unfold, (float)unfold, new Vector2(center.X, center.Y)));
            }

            PaintGrid(dc, tokens, state);
            PaintShapes(dc, tokens, state);
            PaintMarkers(dc, tokens, state);

            if (useUnfoldScale)
            {
                dc.Restore();
            }
        }

        // Exterior axis labels fade in alongside unfold without scaling away from their anchor positions
        double labelAlpha = Math.Clamp(unfold, 0.0, 1.0);
        if (labelAlpha > 0.001)
        {
            PaintAxisLabels(dc, textEngine, tokens, state, labelAlpha);
        }

        if (state.ShowFocusRing)
        {
            var ringRect = state.Layout.WebRect.Inflate(-1f);
            if (ringRect.Width > 4f && ringRect.Height > 4f)
            {
                dc.StrokeRoundRect(new RoundRect(ringRect, (float)tokens.RadiusControl), tokens.FocusRing, s_focusRingStroke);
            }
        }

        if (state.TooltipPresence > 0.001 && state.TooltipRows.Count > 0 && textEngine is not null)
        {
            PaintTooltip(dc, textEngine, tokens, state);
        }

        if (useRevealLayer)
        {
            dc.PopLayer();
        }
    }

    private void PaintEmpty(DrawingContext dc, TextEngine? textEngine, ArcDesignTokens tokens, Rect box, string emptyLabel)
    {
        if (textEngine is null || string.IsNullOrEmpty(emptyLabel))
        {
            return;
        }
        var layout = GetLayout(textEngine, emptyLabel, (float)tokens.TypeSM, FontWeight.Normal, tabular: false, TextAlign.Left, wrap: false, float.PositiveInfinity);
        float x = (box.Width - layout.Width) * 0.5f;
        float y = (box.Height - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(x, y), new Paint(tokens.TextMuted));
    }

    private void PaintGrid(DrawingContext dc, ArcDesignTokens tokens, in PaintState state)
    {
        int rings = Math.Max(1, state.Rings);
        int axisCount = state.UnitX.Length;
        if (axisCount < 3)
        {
            return;
        }

        var center = state.Layout.Center;
        double radius = state.Layout.Radius;
        EnsureRingPaths(center, radius, rings, state.UnitX, state.UnitY, state.GridShape);

        var innerColor = Oklch.WithAlpha(tokens.BorderStrong, InnerRingAlpha);
        var outerColor = tokens.BorderStrong;

        for (int i = 0; i < _ringPaths.Count; i++)
        {
            dc.StrokePath(_ringPaths[i], i == _ringPaths.Count - 1 ? outerColor : innerColor, s_gridStroke);
        }

        if (axisCount > 0)
        {
            LineSegment[]? rented = axisCount > 64 ? ArrayPool<LineSegment>.Shared.Rent(axisCount) : null;
            Span<LineSegment> spokes = rented is not null ? rented.AsSpan(0, axisCount) : stackalloc LineSegment[64];
            try
            {
                for (int i = 0; i < axisCount; i++)
                {
                    var end = new Point((float)(center.X + state.UnitX[i] * radius), (float)(center.Y + state.UnitY[i] * radius));
                    spokes[i] = new LineSegment(center, end);
                }
                dc.DrawLines(spokes[..axisCount], innerColor, s_gridStroke);
            }
            finally
            {
                if (rented is not null) ArrayPool<LineSegment>.Shared.Return(rented);
            }
        }
    }

    private void EnsureRingPaths(Point center, double radius, int rings, double[] unitX, double[] unitY, RadarGridShape shape)
    {
        var key = (center.X, center.Y, radius, rings, unitX.Length, shape);
        if (_ringKey == key && _ringPaths.Count == rings)
        {
            return;
        }
        _ringKey = key;
        _ringPaths.Clear();

        for (int ring = 1; ring <= rings; ring++)
        {
            double r = radius * ring / rings;
            if (shape == RadarGridShape.Polygon)
            {
                var pb = new PathBuilder();
                pb.MoveTo((float)(center.X + unitX[0] * r), (float)(center.Y + unitY[0] * r));
                for (int i = 1; i < unitX.Length; i++)
                {
                    pb.LineTo((float)(center.X + unitX[i] * r), (float)(center.Y + unitY[i] * r));
                }
                _ringPaths.Add(pb.Close().ToPath());
            }
            else
            {
                _ringPaths.Add(new PathBuilder().AddCircle(center, (float)r).ToPath());
            }
        }
    }

    private void PaintShapes(DrawingContext dc, ArcDesignTokens tokens, in PaintState state)
    {
        double dim = Math.Clamp(state.Dim, 0.0, 1.0);
        int forward = dim > 0.001 && state.ForwardIndex >= 0 && state.ForwardIndex < state.Shapes.Count
            ? state.ForwardIndex
            : -1;
        double fillOpacity = Math.Clamp(state.FillOpacity, 0.0, 1.0);
        float dimAlpha = (float)(1.0 - 0.6 * dim);

        for (int i = 0; i < state.Shapes.Count; i++)
        {
            if (i == forward)
            {
                continue;
            }
            var shape = state.Shapes[i];
            if (state.HiddenSeries.Contains(shape.Series.Key))
            {
                continue;
            }
            PaintSingleShape(dc, tokens, shape, fillOpacity, state.StrokeThickness, dim > 0.001 ? dimAlpha : 1f, isForward: false);
        }

        if (forward >= 0)
        {
            var shape = state.Shapes[forward];
            if (!state.HiddenSeries.Contains(shape.Series.Key))
            {
                PaintSingleShape(dc, tokens, shape, fillOpacity, state.StrokeThickness, 1f, isForward: true);
            }
        }
    }

    private void PaintSingleShape(
        DrawingContext dc,
        ArcDesignTokens tokens,
        RadarChartShape shape,
        double fillOpacity,
        double strokeThickness,
        float groupOpacity,
        bool isForward)
    {
        if (shape.Path is not { } path)
        {
            return;
        }
        var hue = SeriesColor(tokens, shape.Index, shape.Series.Color);
        var fillColor = Oklch.WithAlpha(hue, fillOpacity);
        var stroke = GetSeriesStroke(shape.Index, strokeThickness);

        bool useLayer = groupOpacity < 0.995f;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions(groupOpacity));
        }

        dc.FillPath(path, fillColor);
        dc.StrokePath(path, hue, stroke);

        // Crisp subtle vertex dots on polygon corners
        float dotRadius = isForward ? 3f : 2.25f;
        var pts = shape.ScreenPoints;
        if (pts.Length > 0)
        {
            dc.FillCircles(pts, dotRadius, hue);
        }

        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    private void PaintMarkers(DrawingContext dc, ArcDesignTokens tokens, in PaintState state)
    {
        double presence = Math.Clamp(state.MarkerFade, 0.0, 1.0);
        int count = state.UnitX.Length;
        if (presence <= 0.001 || count < 3)
        {
            return;
        }

        double pos = state.AxisPosition % count;
        if (pos < 0.0)
        {
            pos += count;
        }
        int from = ((int)Math.Floor(pos)) % count;
        int to = (from + 1) % count;
        double t = pos - Math.Floor(pos);

        bool useLayer = presence < 0.995;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions((float)presence));
        }

        var center = state.Layout.Center;
        double radius = state.Layout.Radius;
        double angle = (from + t) * 2.0 * Math.PI / count;
        var spokeEnd = new Point((float)(center.X + Math.Sin(angle) * radius), (float)(center.Y - Math.Cos(angle) * radius));
        dc.DrawLine(center, spokeEnd, tokens.TextMuted, s_activeSpokeStroke);

        float markerR = MathF.Max(2f, (float)state.MarkerRadius);
        var surfaceColor = tokens.Surface;
        for (int i = 0; i < state.Shapes.Count; i++)
        {
            var shape = state.Shapes[i];
            if (state.HiddenSeries.Contains(shape.Series.Key))
            {
                continue;
            }
            double x = shape.NowX[from] + (shape.NowX[to] - shape.NowX[from]) * t;
            double y = shape.NowY[from] + (shape.NowY[to] - shape.NowY[from]) * t;
            var pt = new Point((float)(center.X + x * radius), (float)(center.Y + y * radius));
            var hue = SeriesColor(tokens, shape.Index, shape.Series.Color);

            dc.FillCircle(pt, markerR, surfaceColor);
            dc.StrokeRoundRect(
                new RoundRect(new Rect(pt.X - markerR, pt.Y - markerR, markerR * 2f, markerR * 2f), markerR),
                hue,
                _solidMarkerStroke);
        }

        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    private void PaintAxisLabels(DrawingContext dc, TextEngine? textEngine, ArcDesignTokens tokens, in PaintState state, double alpha)
    {
        if (textEngine is null)
        {
            return;
        }
        bool useLayer = alpha < 0.995;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions((float)alpha));
        }

        int active = state.ActiveAxisIndex;
        var restPaint = new Paint(tokens.TextSecondary);
        var activePaint = new Paint(tokens.Foreground);
        for (int i = 0; i < state.Labels.Count; i++)
        {
            var lbl = state.Labels[i];
            bool isActive = i == active;
            var layout = isActive ? lbl.ActiveLayout : lbl.RestLayout;
            layout?.Paint(dc, lbl.Origin, isActive ? activePaint : restPaint);
        }

        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    private void PaintTooltip(DrawingContext dc, TextEngine textEngine, ArcDesignTokens tokens, in PaintState state)
    {
        double presence = Math.Clamp(state.TooltipPresence, 0.0, 1.0);
        var rect = new Rect(state.TooltipOrigin.X, state.TooltipOrigin.Y, state.TooltipSize.Width, state.TooltipSize.Height);
        if (rect.Width <= 2f || rect.Height <= 2f)
        {
            return;
        }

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
        double keyWidth = state.LineKeyWidth;

        for (int i = 0; i < state.TooltipRows.Count; i++)
        {
            var row = state.TooltipRows[i];
            y += (i > 0 ? TooltipRowGap : 0.0) + row.MarginTop;

            TextLayout? rightLayout = !string.IsNullOrEmpty(row.RightText)
                ? GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, TextAlign.Left, wrap: false, float.PositiveInfinity)
                : null;

            double leftAvail = Math.Max(12.0, innerMax - row.Indent - (rightLayout is not null ? rightLayout.Width + TooltipColumnGap : 0.0));
            TextLayout? leftLayout = !string.IsNullOrEmpty(row.LeftText)
                ? GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, TextAlign.Left, wrap: false, (float)leftAvail)
                : null;

            double rowH = Math.Max(row.MinHeight, Math.Max(leftLayout?.Height ?? 0.0, rightLayout?.Height ?? 0.0));

            // Draw authentic series line key (matching exact solid/dashed/dotted pattern)
            if (row.LineKeyColor is { } keyColor && row.LineKeyPatternIndex >= 0)
            {
                float keyY = (float)(y + rowH * 0.5);
                float keyX0 = (float)(rect.Left + TooltipPadX);
                float keyX1 = (float)(keyX0 + keyWidth);
                var keyStroke = GetSeriesStroke(row.LineKeyPatternIndex, state.StrokeThickness);
                dc.DrawLine(new Point(keyX0, keyY), new Point(keyX1, keyY), keyColor, keyStroke);
            }

            double textX = rect.Left + TooltipPadX + row.Indent;
            if (leftLayout is not null)
            {
                leftLayout.Paint(dc, new Point((float)textX, (float)(y + (rowH - leftLayout.Height) * 0.5)), new Paint(row.LeftColor));
            }
            if (rightLayout is not null)
            {
                rightLayout.Paint(dc, new Point((float)(rightEdge - rightLayout.Width), (float)(y + (rowH - rightLayout.Height) * 0.5)), new Paint(row.RightColor));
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

    private static (double Above, double Below) VerticalExtent(
        double radius,
        double gap,
        double[] unitY,
        List<RadarAxisLabelLayout> labels)
    {
        double above = radius;
        double below = radius;
        for (int i = 0; i < labels.Count; i++)
        {
            double y = unitY[i] * (radius + gap);
            double h = labels[i].Height;
            above = Math.Max(above, unitY[i] < -0.2 ? -y + h : -y + h * 0.5);
            below = Math.Max(below, unitY[i] > 0.2 ? y + h : y + h * 0.5);
        }
        return (above, below);
    }

    private TextLayout GetLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        TextAlign align,
        bool wrap,
        float maxWidth)
    {
        float quantizedW = float.IsInfinity(maxWidth) ? float.PositiveInfinity : MathF.Round(maxWidth * 2f) * 0.5f;
        var key = (text, fontSize, weight, tabular, align, wrap, quantizedW);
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
            TextAlign = align,
            WhiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap,
            MaxLines = wrap ? 2 : 1,
            Ellipsis = float.IsInfinity(quantizedW) ? null : ParagraphStyle.HorizontalEllipsis,
        };
        var layout = engine.CreateLayout(text, para, quantizedW);
        _textCache[key] = layout;
        return layout;
    }

    private static double EstimateTextWidth(string text, float fontSize)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0.0;
        }
        return text.Length * fontSize * 0.56;
    }
}
