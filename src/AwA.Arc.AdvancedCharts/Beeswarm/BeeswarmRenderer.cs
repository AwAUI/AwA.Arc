using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Live spring-animated visual state of a single dot on a <see cref="Beeswarm"/> plot.</summary>
internal sealed class BeeswarmDotVisual
{
    public required string StableKey;
    public int PlacementIndex;
    public int CategoryIndex;
    public Color? FixedColor;
    public double X;
    public double Y;
    public double R;
    public double Alpha;
    public double Vx;
    public double Vy;
    public double Vr;
    public double Va;
    public double StartX;
    public double StartY;
    public double StartR;
    public double StartAlpha;
    public double StartVx;
    public double StartVy;
    public double StartVr;
    public double StartVa;
    public double TargetX;
    public double TargetY;
    public double TargetR;
    public double TargetAlpha;
    public double Delay;
    public double Elapsed;
    public bool Settled;
}

internal enum BeeswarmBrushHitPart
{
    None,
    StartHandle,
    EndHandle,
    Body,
}

internal enum BeeswarmBrushDragMode
{
    None,
    Create,
    Move,
    ResizeStart,
    ResizeEnd,
}

internal readonly record struct BeeswarmTooltipRowSpec(
    string Left,
    string? Right,
    Color LeftColor,
    Color RightColor,
    float LeftSize,
    float RightSize,
    FontWeight LeftWeight,
    FontWeight RightWeight,
    Color? Swatch,
    double MarginTop,
    double MinHeight);

/// <summary>
/// Formatting helpers matching official <c>TKCode.Arc</c> <c>ChartsBMath</c> and <c>ArcFormatting</c>.
/// </summary>
internal static class BeeswarmFormatting
{
    public static readonly CultureInfo EnUs = global::AwA.Arc.ArcCulture.Get("en-US");

    public static string Grouped(double value) => value.ToString("#,0.#", EnUs);

    public static string Percent(double fraction, int maxDigits = 0)
        => (fraction * 100.0).ToString(maxDigits > 0 ? "#,0." + new string('#', maxDigits) : "#,0", EnUs) + "%";

    public static string Compact(double value)
    {
        double abs = Math.Abs(value);
        string sign = value < 0 ? "−" : string.Empty;
        if (abs >= 1_000_000_000.0)
        {
            return sign + (abs / 1_000_000_000.0).ToString("0.#", EnUs) + "B";
        }
        if (abs >= 1_000_000.0)
        {
            return sign + (abs / 1_000_000.0).ToString("0.#", EnUs) + "M";
        }
        if (abs >= 1_000.0)
        {
            return sign + (abs / 1_000.0).ToString("0.#", EnUs) + "K";
        }
        return Grouped(value).Replace("-", "−");
    }
}

/// <summary>
/// Zero-allocation per-frame vector &amp; typography renderer for <see cref="Beeswarm"/> on AwAUI's
/// <see cref="DrawingSurface"/>, reproducing official <c>TKCode.Arc</c> <c>Beeswarm.Render.cs</c>
/// and <c>ChartsBTooltip.cs</c> 1:1.
/// </summary>
internal sealed class BeeswarmRenderer
{
    public const double BrushDimOpacity = 0.22;
    public const double IsolatedDimOpacity = 0.14;
    public const double ReferenceCaptionTopPadding = 2.0;
    public const double BadgePadX = 7.0;
    public const double BadgePadY = 2.0;
    public const double TooltipPadX = 12.0;
    public const double TooltipPadY = 10.0;
    public const double TooltipMinWidth = 176.0;
    public const double TooltipMaxWidth = 264.0;
    public const double TooltipRadius = 14.0;
    public const double TooltipRowGap = 2.0;
    public const double TooltipColumnGap = 12.0;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_hairlineStroke = new(1.0f);
    private static readonly Stroke s_railStroke = new(1.5f);
    private static readonly Stroke s_medianTickStroke = new(1.5f, StrokeCap.Round);
    private static readonly Stroke s_dotSeparatorStroke = new(0.75f);
    private static readonly Stroke s_activeOuterRingStroke = new(2.0f);
    private static readonly Stroke s_activeFocusRingStroke = new(1.5f);
    private static readonly Stroke s_activeInnerStroke = new(1.25f);
    private static readonly Stroke s_referenceDashStroke = new(1.0f, StrokeCap.Butt, StrokeJoin.Miter, 4f, [3f, 3f]);

    private static readonly BoxShadow s_tipShadowLight1 = new(0f, 10f, 28f, -4f, Color.FromRgba(0, 0, 0, 28));
    private static readonly BoxShadow s_tipShadowLight2 = new(0f, 2f, 8f, -2f, Color.FromRgba(0, 0, 0, 14));
    private static readonly BoxShadow s_tipShadowDark1 = new(0f, 12f, 32f, -4f, Color.FromRgba(0, 0, 0, 110));
    private static readonly BoxShadow s_tipShadowDark2 = new(0f, 2f, 8f, -2f, Color.FromRgba(0, 0, 0, 64));

    private TextEngine? _lastTextEngine;
    private ArcDesignTokens? _lastTokens;
    private BeeswarmPlacement? _lastPlacement;
    private double _lastWidth;
    private string _lastSummaryText = string.Empty;
    private string _lastBrushBadgeText = string.Empty;
    private string _lastRefText = string.Empty;
    private string _lastEmptyLabel = string.Empty;
    private bool _lastHasBrush;

    private readonly List<TextLayout> _tickLayouts = new();
    private readonly List<TextLayout?> _rowLayouts = new();
    private readonly List<TextLayout?> _rowCountLayouts = new();
    private TextLayout? _summaryLayout;
    private TextLayout? _clearPillLayout;
    private TextLayout? _referenceLayout;
    private TextLayout? _brushBadgeLayout;
    private TextLayout? _emptyLayout;

    // Cached tooltip layouts
    private string? _lastTipSignature;
    private readonly List<(BeeswarmTooltipRowSpec Spec, TextLayout? Left, TextLayout? Right, double Height)> _tipRows = new();
    private Size _tipSize;

    /// <summary>Last rendered clickable Clear pill bounds in surface-local coordinates.</summary>
    public Rect ClearPillRect { get; private set; }

    /// <summary>Measured tooltip size for the active dot.</summary>
    public Size TooltipSize => _tipSize;

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required BeeswarmPlacement Placement { get; init; }
        public required IReadOnlyList<BeeswarmDotVisual> Dots { get; init; }
        public required bool IsSummaryVisible { get; init; }
        public required string SummaryText { get; init; }
        public required double SummaryFade { get; init; }
        public required string EmptyLabel { get; init; }
        public required bool ShowReferenceLine { get; init; }
        public required bool ShowRowMedians { get; init; }
        public required bool HasReferenceValue { get; init; }
        public required double ReferenceValue { get; init; }
        public required string ReferenceCaption { get; init; }
        public required BeeswarmRange? ActiveBrush { get; init; }
        public required string BrushBadgeText { get; init; }
        public required double RowGap { get; init; }
        public required double BrushHandleWidth { get; init; }
        public required bool ClearPillHovered { get; init; }
        public required BeeswarmBrushHitPart HoverPart { get; init; }
        public required BeeswarmBrushDragMode DragMode { get; init; }
        public required int ActiveIndex { get; init; }
        public required bool FocusVisible { get; init; }
        public required string? IsolatedCategory { get; init; }
        public required Func<double, string> FormatTick { get; init; }
        public required Func<double, string> FormatValue { get; init; }
        public required string? TooltipSignature { get; init; }
        public required IReadOnlyList<BeeswarmTooltipRowSpec>? TooltipRows { get; init; }
        public required double TooltipPresence { get; init; }
        public required Point TooltipPosition { get; init; }
    }

    public static Color SeriesColor(ArcDesignTokens tokens, int categoryIndex, Color? fixedColor = null)
    {
        if (fixedColor.HasValue)
        {
            return fixedColor.Value;
        }
        int idx = ((categoryIndex % 4) + 4) % 4;
        return idx switch
        {
            0 => tokens.Series1,
            1 => tokens.Series2,
            2 => tokens.Series3,
            _ => tokens.Series4,
        };
    }

    private static TextLayout CreateLayout(
        TextEngine engine,
        string text,
        float fontSize,
        Color color,
        FontWeight? weight = null,
        float maxWidth = float.PositiveInfinity,
        bool tabular = false)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = weight ?? FontWeight.Normal,
            Color = color,
            Features = tabular ? s_tabularFeatures : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = float.IsInfinity(maxWidth) ? null : ParagraphStyle.HorizontalEllipsis,
        };
        return engine.CreateLayout(text, para, float.IsInfinity(maxWidth) ? float.PositiveInfinity : MathF.Max(1f, maxWidth));
    }

    public void EnsureTooltipLayouts(TextEngine engine, string? signature, IReadOnlyList<BeeswarmTooltipRowSpec>? specs)
    {
        if (specs is null || specs.Count == 0 || string.IsNullOrEmpty(signature))
        {
            return;
        }
        bool engineChanged = !ReferenceEquals(_lastTextEngine, engine);
        if (!engineChanged && string.Equals(_lastTipSignature, signature, StringComparison.Ordinal) && _tipRows.Count > 0)
        {
            return;
        }
        _lastTipSignature = signature;
        _tipRows.Clear();

        double inner = TooltipMaxWidth - TooltipPadX * 2.0;
        double maxRowW = 0.0;
        double totalH = 0.0;

        for (int i = 0; i < specs.Count; i++)
        {
            var spec = specs[i];
            double lead = spec.Swatch.HasValue ? 18.0 : 0.0;
            TextLayout? rightLayout = !string.IsNullOrEmpty(spec.Right)
                ? CreateLayout(engine, spec.Right, spec.RightSize, spec.RightColor, spec.RightWeight, tabular: true)
                : null;
            double rightW = rightLayout?.Width ?? 0.0;
            float leftMaxW = (float)Math.Max(10.0, inner - lead - (rightLayout is null ? 0.0 : rightW + TooltipColumnGap));
            TextLayout? leftLayout = !string.IsNullOrEmpty(spec.Left)
                ? CreateLayout(engine, spec.Left, spec.LeftSize, spec.LeftColor, spec.LeftWeight, maxWidth: leftMaxW)
                : null;

            double leftW = leftLayout?.Width ?? 0.0;
            double rowW = lead + leftW + (rightLayout is null ? 0.0 : TooltipColumnGap + rightW);
            if (rowW > maxRowW) maxRowW = rowW;

            double rowH = Math.Max(spec.MinHeight, Math.Max(leftLayout?.Height ?? 0.0, rightLayout?.Height ?? 0.0));
            totalH += (i > 0 ? TooltipRowGap : 0.0) + spec.MarginTop + rowH;
            _tipRows.Add((spec, leftLayout, rightLayout, rowH));
        }

        double w = Math.Clamp(maxRowW + TooltipPadX * 2.0, TooltipMinWidth, TooltipMaxWidth);
        double h = totalH + TooltipPadY * 2.0;
        _tipSize = new Size((float)Math.Ceiling(w), (float)Math.Ceiling(h));
    }

    private void EnsureStaticLayouts(TextEngine engine, double width, in PaintState state)
    {
        var tokens = state.Tokens;
        var placement = state.Placement;
        bool engineOrThemeChanged = !ReferenceEquals(_lastTextEngine, engine) || !ReferenceEquals(_lastTokens, tokens);
        bool placementChanged = !ReferenceEquals(_lastPlacement, placement);
        bool widthChanged = Math.Abs(width - _lastWidth) > 0.5;
        bool hasBrush = state.ActiveBrush.HasValue;

        if (engineOrThemeChanged)
        {
            _lastTextEngine = engine;
            _lastTokens = tokens;
            _clearPillLayout = CreateLayout(engine, "Clear", 12f, tokens.TextSecondary, FontWeight.Medium);
        }

        string refText = state.ShowReferenceLine && state.HasReferenceValue && !placement.IsEmpty
            ? $"{state.ReferenceCaption} {state.FormatValue(state.ReferenceValue)}"
            : string.Empty;

        if (engineOrThemeChanged || placementChanged || !string.Equals(_lastEmptyLabel, state.EmptyLabel, StringComparison.Ordinal) || !string.Equals(_lastRefText, refText, StringComparison.Ordinal))
        {
            _lastPlacement = placement;
            _lastEmptyLabel = state.EmptyLabel;
            _lastRefText = refText;

            _tickLayouts.Clear();
            _rowLayouts.Clear();
            _rowCountLayouts.Clear();

            _emptyLayout = CreateLayout(engine, state.EmptyLabel, 14f, tokens.TextMuted);
            _referenceLayout = string.IsNullOrEmpty(refText)
                ? null
                : CreateLayout(engine, refText, 12f, tokens.TextMuted, tabular: true);

            if (!placement.IsEmpty)
            {
                for (int i = 0; i < placement.Ticks.Length; i++)
                {
                    string text = state.FormatTick(placement.Ticks[i].Value);
                    _tickLayouts.Add(CreateLayout(engine, text, 12f, tokens.TextMuted, tabular: true));
                }

                if (placement.IsGrouped)
                {
                    float maxLabel = placement.CompactRowHeaders
                        ? MathF.Max(48f, placement.PlotRight - placement.PlotLeft - 48f)
                        : MathF.Max(32f, placement.RowLabelWidth - 14f);
                    for (int i = 0; i < placement.Rows.Length; i++)
                    {
                        var row = placement.Rows[i];
                        _rowLayouts.Add(CreateLayout(engine, row.Label, 12f, tokens.TextSecondary, FontWeight.Medium, maxLabel));
                        _rowCountLayouts.Add(CreateLayout(engine, row.Count.ToString(BeeswarmFormatting.EnUs), 12f, tokens.TextMuted, tabular: true));
                    }
                }
            }
        }

        if (engineOrThemeChanged || widthChanged || _lastHasBrush != hasBrush || !string.Equals(_lastSummaryText, state.SummaryText, StringComparison.Ordinal))
        {
            _lastWidth = width;
            _lastHasBrush = hasBrush;
            _lastSummaryText = state.SummaryText;
            float clearReserve = hasBrush ? 64f : 0f;
            float maxSummaryW = MathF.Max(80f, (float)width - clearReserve);
            _summaryLayout = string.IsNullOrEmpty(state.SummaryText)
                ? null
                : CreateLayout(engine, state.SummaryText, 14f, tokens.Foreground, FontWeight.Medium, maxSummaryW, tabular: true);
        }

        if (engineOrThemeChanged || !string.Equals(_lastBrushBadgeText, state.BrushBadgeText, StringComparison.Ordinal))
        {
            _lastBrushBadgeText = state.BrushBadgeText;
            _brushBadgeLayout = string.IsNullOrEmpty(state.BrushBadgeText)
                ? null
                : CreateLayout(engine, state.BrushBadgeText, 12f, tokens.Foreground, FontWeight.Medium, tabular: true);
        }

        if (!string.IsNullOrEmpty(state.TooltipSignature) && state.TooltipRows is { Count: > 0 })
        {
            EnsureTooltipLayouts(engine, state.TooltipSignature, state.TooltipRows);
        }
    }

    public static Rect ComputeBrushRect(BeeswarmPlacement placement, BeeswarmRange range)
    {
        float x0 = Math.Clamp(placement.ValueToX(range.Start), placement.PlotLeft, placement.PlotRight);
        float x1 = Math.Clamp(placement.ValueToX(range.End), placement.PlotLeft, placement.PlotRight);
        float left = MathF.Min(x0, x1);
        float right = MathF.Max(x0, x1);
        return new Rect(left, placement.PlotTop, MathF.Max(2f, right - left), MathF.Max(1f, placement.PlotBottom - placement.PlotTop));
    }

    private Rect ComputeBrushBadgeRect(BeeswarmPlacement placement, Rect brushBand)
    {
        if (_brushBadgeLayout is null)
        {
            return default;
        }
        float bw = MathF.Ceiling(_brushBadgeLayout.Width + (float)(BadgePadX * 2.0));
        float bh = MathF.Ceiling(_brushBadgeLayout.Height + (float)(BadgePadY * 2.0));
        float bx = Math.Clamp(
            brushBand.X + brushBand.Width * 0.5f - bw * 0.5f,
            placement.PlotLeft + 2f,
            MathF.Max(placement.PlotLeft + 2f, placement.PlotRight - bw - 2f));
        return new Rect(bx, placement.PlotTop + 4f, bw, bh);
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, in PaintState state)
    {
        if (bounds.Width <= 4f || bounds.Height <= 4f)
        {
            return;
        }

        EnsureStaticLayouts(textEngine, bounds.Width, in state);

        float ox = bounds.Left;
        float oy = bounds.Top;
        float width = bounds.Width;
        var placement = state.Placement;

        DrawSummaryHeader(dc, ox, oy, width, in state);

        if (placement.IsEmpty && state.Dots.Count == 0)
        {
            DrawEmptyState(dc, ox, oy, width, placement, state.Tokens);
            return;
        }

        DrawGridAndAxis(dc, ox, oy, width, placement, state.Tokens);
        DrawRows(dc, ox, oy, placement, state.Tokens, (float)state.RowGap, state.ShowRowMedians);

        Rect brushBand = default;
        Rect brushBadgeRect = default;
        bool hasBrush = false;
        if (state.ActiveBrush is { } activeRange && !placement.IsEmpty)
        {
            hasBrush = true;
            brushBand = ComputeBrushRect(placement, activeRange);
            brushBadgeRect = ComputeBrushBadgeRect(placement, brushBand);
        }

        if (state.ShowReferenceLine && state.HasReferenceValue && !placement.IsEmpty)
        {
            DrawReferenceLine(dc, ox, oy, placement, state.ReferenceValue, brushBadgeRect, state.Tokens);
        }

        if (hasBrush)
        {
            DrawBrushBackdrop(dc, ox, oy, brushBand, state.Tokens);
        }

        DrawDots(dc, ox, oy, in state, hasBrush);

        if (hasBrush)
        {
            DrawBrushHandlesAndBadge(dc, ox, oy, brushBand, brushBadgeRect, in state);
        }

        if (state.TooltipPresence > 0.005 && _tipRows.Count > 0)
        {
            DrawTooltip(dc, ox, oy, state.TooltipPosition, state.TooltipPresence, state.Tokens);
        }
    }

    private void DrawSummaryHeader(DrawingContext dc, float ox, float oy, float width, in PaintState state)
    {
        ClearPillRect = default;
        if (!state.IsSummaryVisible || _summaryLayout is null)
        {
            return;
        }

        var tokens = state.Tokens;
        float rowHeight = MathF.Max(22f, _summaryLayout.Height);
        float textY = oy + (rowHeight - _summaryLayout.Height) * 0.5f;
        Color sumColor = state.SummaryFade >= 0.995
            ? tokens.Foreground
            : AdvChartParts.WithAlpha(tokens.Foreground, (float)(tokens.Foreground.A * Math.Clamp(state.SummaryFade, 0.0, 1.0)));
        _summaryLayout.Paint(dc, new Point(ox, textY), new Paint(sumColor));

        if (state.ActiveBrush.HasValue && _clearPillLayout is not null)
        {
            float pillW = MathF.Ceiling(_clearPillLayout.Width + 16f);
            float pillH = MathF.Max(22f, MathF.Ceiling(_clearPillLayout.Height + 6f));
            float pillX = MathF.Max(0f, width - pillW);
            float pillY = (rowHeight - pillH) * 0.5f;
            ClearPillRect = new Rect(pillX, pillY, pillW, pillH);

            var drawRect = new Rect(ox + pillX, oy + pillY, pillW, pillH);
            Color bg = AdvChartParts.WithAlpha(tokens.Foreground, state.ClearPillHovered ? 0.09f : 0.045f);
            var rr = new RoundRect(drawRect.Inflate(-0.5f), 6f);
            dc.FillRoundRect(rr, bg);
            dc.StrokeRoundRect(rr, tokens.BorderSubtle, s_hairlineStroke);
            _clearPillLayout.Paint(
                dc,
                new Point(
                    drawRect.X + (drawRect.Width - _clearPillLayout.Width) * 0.5f,
                    drawRect.Y + (drawRect.Height - _clearPillLayout.Height) * 0.5f),
                new Paint(tokens.TextSecondary));
        }
    }

    private void DrawEmptyState(DrawingContext dc, float ox, float oy, float width, BeeswarmPlacement placement, ArcDesignTokens tokens)
    {
        float baselineY = oy + MathF.Floor(placement.PlotBottom) + 0.5f;
        dc.DrawLine(new Point(ox, baselineY), new Point(ox + width, baselineY), tokens.BorderSubtle, s_hairlineStroke);
        if (_emptyLayout is not null)
        {
            float x = ox + (width - _emptyLayout.Width) * 0.5f;
            float y = oy + placement.PlotTop + (placement.PlotBottom - placement.PlotTop - _emptyLayout.Height) * 0.5f;
            _emptyLayout.Paint(dc, new Point(x, y), new Paint(tokens.TextMuted));
        }
    }

    private void DrawGridAndAxis(DrawingContext dc, float ox, float oy, float width, BeeswarmPlacement placement, ArcDesignTokens tokens)
    {
        Color gridColor = AdvChartParts.WithAlpha(tokens.BorderSubtle, tokens.BorderSubtle.A * 0.65f);
        float axisY = oy + MathF.Floor(placement.PlotBottom) + 0.5f;
        float plotTop = oy + placement.PlotTop;

        float lastLabelRight = float.NegativeInfinity;
        for (int i = 0; i < placement.Ticks.Length; i++)
        {
            var tick = placement.Ticks[i];
            float tx = ox + MathF.Floor(tick.X) + 0.5f;
            dc.DrawLine(new Point(tx, plotTop), new Point(tx, axisY), gridColor, s_hairlineStroke);
            dc.DrawLine(new Point(tx, axisY), new Point(tx, axisY + 4f), tokens.Border, s_hairlineStroke);

            if (i < _tickLayouts.Count)
            {
                var label = _tickLayouts[i];
                float lw = label.Width;
                float lx = Math.Clamp(tick.X - lw * 0.5f, 0f, MathF.Max(0f, width - lw));
                if (lx >= lastLabelRight + 8f)
                {
                    label.Paint(dc, new Point(ox + MathF.Round(lx), axisY + 6f), new Paint(tokens.TextMuted));
                    lastLabelRight = lx + lw;
                }
            }
        }

        dc.DrawLine(
            new Point(ox + placement.PlotLeft, axisY),
            new Point(ox + placement.PlotRight, axisY),
            tokens.Border,
            s_hairlineStroke);
    }

    private void DrawRows(DrawingContext dc, float ox, float oy, BeeswarmPlacement placement, ArcDesignTokens tokens, float rowGap, bool showRowMedians)
    {
        Color centerColor = AdvChartParts.WithAlpha(tokens.BorderSubtle, tokens.BorderSubtle.A * 0.70f);
        Color dividerColor = AdvChartParts.WithAlpha(tokens.BorderSubtle, tokens.BorderSubtle.A * 0.45f);
        Color rowMedianColor = AdvChartParts.WithAlpha(tokens.Foreground, 0.40f);

        for (int r = 0; r < placement.Rows.Length; r++)
        {
            var row = placement.Rows[r];
            if (placement.IsGrouped && r > 0)
            {
                float divY = oy + MathF.Floor(row.Top - rowGap * 0.5f) + 0.5f;
                dc.DrawLine(new Point(ox, divY), new Point(ox + placement.PlotRight, divY), dividerColor, s_hairlineStroke);
            }

            float cy = oy + MathF.Floor(row.CenterY) + 0.5f;
            dc.DrawLine(new Point(ox + placement.PlotLeft, cy), new Point(ox + placement.PlotRight, cy), centerColor, s_hairlineStroke);

            // Per-row median tick notch on grouped bands so cohort medians compare directly
            if (placement.IsGrouped && showRowMedians && row.Count > 0 && double.IsFinite(row.Median))
            {
                float mx = ox + MathF.Floor(placement.ValueToX(row.Median)) + 0.5f;
                float halfH = Math.Clamp((row.Bottom - row.Top) * 0.30f, 6f, 16f);
                dc.DrawLine(new Point(mx, cy - halfH), new Point(mx, cy + halfH), rowMedianColor, s_medianTickStroke);
            }

            if (placement.IsGrouped && r < _rowLayouts.Count && _rowLayouts[r] is { } label)
            {
                var countLayout = r < _rowCountLayouts.Count ? _rowCountLayouts[r] : null;
                if (placement.CompactRowHeaders)
                {
                    float lx = ox + placement.PlotLeft;
                    float ly = oy + row.Top + 1f;
                    label.Paint(dc, new Point(lx, ly), new Paint(tokens.TextSecondary));
                    if (countLayout is not null)
                    {
                        countLayout.Paint(dc, new Point(lx + label.Width + 6f, ly), new Paint(tokens.TextMuted));
                    }
                }
                else
                {
                    float ly = oy + row.CenterY - label.Height * 0.5f;
                    label.Paint(dc, new Point(ox, ly), new Paint(tokens.TextSecondary));
                }
            }
        }
    }

    private void DrawReferenceLine(
        DrawingContext dc,
        float ox,
        float oy,
        BeeswarmPlacement placement,
        double refVal,
        Rect brushBadgeRect,
        ArcDesignTokens tokens)
    {
        float rawX = placement.ValueToX(refVal);
        if (rawX < placement.PlotLeft - 1f || rawX > placement.PlotRight + 1f)
        {
            return;
        }
        float rx = ox + MathF.Floor(rawX) + 0.5f;
        float lineTop = placement.PlotTop;

        if (_referenceLayout is { } caption)
        {
            float cw = caption.Width;
            float ch = caption.Height;
            float cx = Math.Clamp(rawX - cw * 0.5f, placement.PlotLeft, MathF.Max(placement.PlotLeft, placement.PlotRight - cw));
            var captionRect = new Rect(cx - 4f, placement.PlotTop + (float)ReferenceCaptionTopPadding, cw + 8f, ch + 2f);
            bool overlapsBadge = brushBadgeRect.Width > 0f && captionRect.Intersects(brushBadgeRect.Inflate(4f));
            if (!overlapsBadge)
            {
                var drawCap = new Rect(ox + captionRect.X, oy + captionRect.Y, captionRect.Width, captionRect.Height);
                dc.FillRoundRect(new RoundRect(drawCap, 4f), AdvChartParts.WithAlpha(tokens.Surface, 0.85f));
                caption.Paint(dc, new Point(ox + cx, oy + placement.PlotTop + (float)ReferenceCaptionTopPadding + 1f), new Paint(tokens.TextMuted));
                lineTop = captionRect.Bottom + 2f;
            }
        }

        if (lineTop < placement.PlotBottom)
        {
            Color dashColor = AdvChartParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * 0.55f);
            dc.DrawLine(new Point(rx, oy + lineTop), new Point(rx, oy + placement.PlotBottom), dashColor, s_referenceDashStroke);
        }
    }

    private static void DrawBrushBackdrop(DrawingContext dc, float ox, float oy, Rect band, ArcDesignTokens tokens)
    {
        var drawBand = new Rect(ox + band.X, oy + band.Y, band.Width, band.Height);
        dc.FillRoundRect(new RoundRect(drawBand, 4f), AdvChartParts.WithAlpha(tokens.Accent, 0.10f));
        Color railColor = AdvChartParts.WithAlpha(tokens.Accent, 0.72f);
        float leftX = MathF.Floor(drawBand.Left) + 0.5f;
        float rightX = MathF.Floor(drawBand.Right) + 0.5f;
        dc.DrawLine(new Point(leftX, drawBand.Top), new Point(leftX, drawBand.Bottom), railColor, s_railStroke);
        dc.DrawLine(new Point(rightX, drawBand.Top), new Point(rightX, drawBand.Bottom), railColor, s_railStroke);
    }

    private void DrawBrushHandlesAndBadge(DrawingContext dc, float ox, float oy, Rect band, Rect badgeRect, in PaintState state)
    {
        var tokens = state.Tokens;
        float handleW = MathF.Max(4f, (float)state.BrushHandleWidth);
        float handleH = Math.Clamp(band.Height * 0.28f, 18f, 30f);
        float handleY = oy + band.Y + (band.Height - handleH) * 0.5f;
        float radius = handleW * 0.5f;

        bool startHot = state.HoverPart == BeeswarmBrushHitPart.StartHandle || state.DragMode == BeeswarmBrushDragMode.ResizeStart;
        bool endHot = state.HoverPart == BeeswarmBrushHitPart.EndHandle || state.DragMode == BeeswarmBrushDragMode.ResizeEnd;

        DrawBrushHandle(dc, new Rect(ox + band.Left - handleW * 0.5f, handleY, handleW, handleH), radius, startHot, tokens);
        DrawBrushHandle(dc, new Rect(ox + band.Right - handleW * 0.5f, handleY, handleW, handleH), radius, endHot, tokens);

        if (_brushBadgeLayout is not null && badgeRect.Width > 0f)
        {
            var drawBadge = new Rect(ox + badgeRect.X, oy + badgeRect.Y, badgeRect.Width, badgeRect.Height);
            var rr = new RoundRect(drawBadge.Inflate(-0.5f), 6f);
            dc.FillRoundRect(rr, tokens.SurfaceRaised);
            dc.StrokeRoundRect(rr, tokens.Border, s_hairlineStroke);
            _brushBadgeLayout.Paint(
                dc,
                new Point(drawBadge.X + (float)BadgePadX, drawBadge.Y + (float)BadgePadY),
                new Paint(tokens.Foreground));
        }
    }

    private static void DrawBrushHandle(DrawingContext dc, Rect rect, float radius, bool hot, ArcDesignTokens tokens)
    {
        var rr = new RoundRect(rect, radius);
        dc.FillRoundRect(rr, hot ? tokens.Accent : tokens.SurfaceRaised);
        dc.StrokeRoundRect(rr, tokens.Accent, s_railStroke);
    }

    private static void StrokeCircle(DrawingContext dc, Point center, float radius, Color color, Stroke stroke)
    {
        if (radius <= 0.1f) return;
        var rect = new Rect(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
        dc.StrokeRoundRect(new RoundRect(rect, radius), color, stroke);
    }

    private static void DrawDots(DrawingContext dc, float ox, float oy, in PaintState state, bool hasBrush)
    {
        var tokens = state.Tokens;
        var placement = state.Placement;
        var dots = state.Dots;
        int activeIndex = state.ActiveIndex;
        string? isolated = state.IsolatedCategory;
        var brush = state.ActiveBrush.GetValueOrDefault();
        Color separatorColor = AdvChartParts.WithAlpha(tokens.Surface, 0.70f);
        int isolatedCategoryIndex = -1;
        if (isolated is not null)
        {
            for (int c = 0; c < placement.ResolvedCategories.Length; c++)
            {
                if (string.Equals(placement.ResolvedCategories[c].Key, isolated, StringComparison.Ordinal))
                {
                    isolatedCategoryIndex = c;
                    break;
                }
            }
        }

        Color series0 = tokens.Series1;
        Color series1 = tokens.Series2;
        Color series2 = tokens.Series3;
        Color series3 = tokens.Series4;
        double dimFactor = isolated is not null
            ? QuantizeOpacity(IsolatedDimOpacity)
            : hasBrush
                ? QuantizeOpacity(BrushDimOpacity)
                : 1.0;
        Color dim0 = default;
        Color dim1 = default;
        Color dim2 = default;
        Color dim3 = default;
        if (dimFactor < 1.0)
        {
            float df = (float)dimFactor;
            dim0 = AdvChartParts.WithAlpha(series0, series0.A * df);
            dim1 = AdvChartParts.WithAlpha(series1, series1.A * df);
            dim2 = AdvChartParts.WithAlpha(series2, series2.A * df);
            dim3 = AdvChartParts.WithAlpha(series3, series3.A * df);
        }

        BeeswarmDotVisual? activeVisual = null;
        var dotBatch = t_dotBatch ??= new List<CircleInstance>(256);
        var separatorBatch = t_separatorBatch ??= new List<(Point Center, float Radius)>(256);
        dotBatch.Clear();
        separatorBatch.Clear();

        for (int i = 0; i < dots.Count; i++)
        {
            var dot = dots[i];
            if (dot.R <= 0.1 || dot.Alpha <= 0.01)
            {
                continue;
            }
            if (dot.PlacementIndex == activeIndex && activeIndex >= 0)
            {
                activeVisual = dot;
                continue;
            }

            double opacity = dot.Alpha;
            bool isDimmed = false;
            if (isolated is not null)
            {
                if (dot.CategoryIndex != isolatedCategoryIndex)
                {
                    opacity *= IsolatedDimOpacity;
                    isDimmed = true;
                }
            }
            else if (hasBrush && dot.PlacementIndex >= 0 && dot.PlacementIndex < placement.Dots.Length)
            {
                if (!brush.Contains(placement.Dots[dot.PlacementIndex].Value))
                {
                    opacity *= BrushDimOpacity;
                    isDimmed = true;
                }
            }

            double q = QuantizeOpacity(opacity);
            if (q <= 0.0)
            {
                continue;
            }

            Color fill;
            if (dot.FixedColor is { } fixedColor)
            {
                fill = q >= 0.995 ? fixedColor : AdvChartParts.WithAlpha(fixedColor, (float)(fixedColor.A * q));
            }
            else if (q >= 0.995)
            {
                fill = (dot.CategoryIndex & 3) switch
                {
                    0 => series0,
                    1 => series1,
                    2 => series2,
                    _ => series3,
                };
            }
            else if (isDimmed && dot.Alpha >= 0.995 && q == dimFactor)
            {
                fill = (dot.CategoryIndex & 3) switch
                {
                    0 => dim0,
                    1 => dim1,
                    2 => dim2,
                    _ => dim3,
                };
            }
            else
            {
                Color baseColor = (dot.CategoryIndex & 3) switch
                {
                    0 => series0,
                    1 => series1,
                    2 => series2,
                    _ => series3,
                };
                fill = AdvChartParts.WithAlpha(baseColor, (float)(baseColor.A * q));
            }

            var center = new Point(ox + (float)dot.X, oy + (float)dot.Y);
            float r = (float)dot.R;

            if (r > 0f && float.IsFinite(r) && !fill.IsTransparent && float.IsFinite(center.X) && float.IsFinite(center.Y))
            {
                dotBatch.Add(new CircleInstance(center, r, fill));
                if (r >= 3.2f && q >= 0.85)
                {
                    separatorBatch.Add((center, r));
                }
            }
        }

        if (dotBatch.Count > 0)
        {
            dc.FillCircles(CollectionsMarshal.AsSpan(dotBatch));
            for (int i = 0; i < separatorBatch.Count; i++)
            {
                var (center, r) = separatorBatch[i];
                StrokeCircle(dc, center, r, separatorColor, s_dotSeparatorStroke);
            }
        }

        // Draw the hovered or keyboard-focused dot last, with a soft halo and ring in its own category hue.
        if (activeVisual is not null)
        {
            Color hue = SeriesColor(tokens, activeVisual.CategoryIndex, activeVisual.FixedColor);
            var center = new Point(ox + (float)activeVisual.X, oy + (float)activeVisual.Y);
            float r = MathF.Max((float)activeVisual.R, 2.5f);

            dc.FillCircle(center, r + 5.5f, AdvChartParts.WithAlpha(hue, 0.16f));
            StrokeCircle(dc, center, r + 3.2f, hue, s_activeOuterRingStroke);
            if (state.FocusVisible)
            {
                StrokeCircle(dc, center, r + 6.2f, tokens.FocusRing, s_activeFocusRingStroke);
            }
            dc.FillCircle(center, r, hue);
            StrokeCircle(dc, center, r, tokens.Surface, s_activeInnerStroke);
        }
    }

    [ThreadStatic]
    private static List<CircleInstance>? t_dotBatch;
    [ThreadStatic]
    private static List<(Point Center, float Radius)>? t_separatorBatch;

    private void DrawTooltip(DrawingContext dc, float ox, float oy, Point pos, double presence, ArcDesignTokens tokens)
    {
        float alpha = (float)Math.Clamp(presence, 0.0, 1.0);
        float scale = 0.96f + 0.04f * alpha;
        var rect = new Rect(ox + pos.X, oy + pos.Y, _tipSize.Width, _tipSize.Height);
        float cx = rect.X + rect.Width * 0.5f;
        float cy = rect.Y + rect.Height * 0.5f;

        dc.Save();
        if (scale < 0.995f)
        {
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(cx, cy)));
        }
        bool pushedLayer = alpha < 0.995f;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions(alpha));
        }

        var rr = new RoundRect(rect.Inflate(-0.5f), (float)TooltipRadius);
        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(rr, s_tipShadowDark1);
            dc.DrawBoxShadow(rr, s_tipShadowDark2);
        }
        else
        {
            dc.DrawBoxShadow(rr, s_tipShadowLight1);
            dc.DrawBoxShadow(rr, s_tipShadowLight2);
        }
        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(rr, tokens.Border, s_hairlineStroke);

        float y = rect.Y + (float)TooltipPadY;
        float rightEdge = rect.Right - (float)TooltipPadX;

        for (int i = 0; i < _tipRows.Count; i++)
        {
            var (spec, left, right, height) = _tipRows[i];
            y += (float)((i > 0 ? TooltipRowGap : 0.0) + spec.MarginTop);
            float h = (float)height;
            float x = rect.X + (float)TooltipPadX;

            if (spec.Swatch is { } swatch)
            {
                dc.FillCircle(new Point(x + 5f, y + h * 0.5f), 5f, swatch);
                x += 18f;
            }
            if (left is not null)
            {
                left.Paint(dc, new Point(x, y + (h - left.Height) * 0.5f), new Paint(spec.LeftColor));
            }
            if (right is not null)
            {
                right.Paint(dc, new Point(rightEdge - right.Width, y + (h - right.Height) * 0.5f), new Paint(spec.RightColor));
            }
            y += h;
        }

        if (pushedLayer)
        {
            dc.PopLayer();
        }
        dc.Restore();
    }

    private static double QuantizeOpacity(double opacity)
    {
        if (opacity >= 0.995) return 1.0;
        if (opacity <= 0.005) return 0.0;
        return Math.Round(opacity * 32.0) / 32.0;
    }
}
