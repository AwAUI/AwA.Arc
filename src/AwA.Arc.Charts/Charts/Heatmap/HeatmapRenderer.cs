using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Retained <see cref="DrawingSurface"/> vector &amp; typography renderer for the generic 2D matrix <see cref="Heatmap"/>.
/// Renders column/row headers, OKLab-colored cells, missing-value hatching, contrast-aware cell value labels,
/// hover/focus/selection rings, and floating inverted tooltip card.
/// </summary>
internal sealed class HeatmapRenderer
{
    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_focusStroke = new(2.0f);
    private static readonly Stroke s_selectStroke = new(2.0f);
    private static readonly Stroke s_hoverStroke = new(1.5f);
    private static readonly Stroke s_hatchStroke = new(1.0f);
    private static readonly Stroke s_borderStroke = new(0.75f);
    private static readonly Stroke s_tipBorderStroke = new(1.0f);

    private readonly record struct TextKey(string Text, int SizeTenth, bool Medium, int MaxWidthPx, bool Tabular);

    private TextEngine? _lastEngine;
    private readonly Dictionary<TextKey, TextLayout> _textCache = new(128);

    public readonly struct MatrixLayout
    {
        public float RowLabelWidth { get; init; }
        public float ColLabelHeight { get; init; }
        public float GridLeft { get; init; }
        public float GridTop { get; init; }
        public float GridWidth { get; init; }
        public float GridHeight { get; init; }
        public float CellWidth { get; init; }
        public float CellHeight { get; init; }
        public float CellGap { get; init; }
        public float SurfaceWidth { get; init; }
        public float SurfaceHeight { get; init; }
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required HeatmapModel Model { get; init; }
        public required MatrixLayout Layout { get; init; }
        public required Color[] Stops { get; init; }
        public required Color MissingColor { get; init; }
        public required float CellRadius { get; init; }
        public required bool ShowRowLabels { get; init; }
        public required bool ShowColumnLabels { get; init; }
        public required bool ShowCellValues { get; init; }
        public required Func<double, string>? ValueFormatter { get; init; }
        public required int? HighlightBand { get; init; }
        public required (int Row, int Column)? HoverCell { get; init; }
        public required (int Row, int Column)? FocusCell { get; init; }
        public required (int Row, int Column)? SelectedCell { get; init; }
        public required bool ShowKeyboardFocus { get; init; }
        public required bool ShowTooltip { get; init; }
        public required double TooltipOpacity { get; init; }
        public required double TooltipX { get; init; }
        public required double TooltipY { get; init; }
        public required string? TooltipPrimary { get; init; }
        public required string? TooltipSecondary { get; init; }
        public required string EmptyLabel { get; init; }
    }

    public MatrixLayout ComputeLayout(
        HeatmapModel model,
        float availableWidth,
        float cellHeight,
        float cellGap,
        bool showRowLabels,
        bool showColLabels,
        ArcDesignTokens tokens)
    {
        float gap = Math.Clamp(cellGap, 0f, 12f);
        float cH = Math.Clamp(cellHeight, 16f, 96f);

        int maxRowLen = 0;
        if (showRowLabels)
        {
            for (int r = 0; r < model.Rows; r++)
            {
                int len = model.YLabels[r]?.Length ?? 0;
                if (len > maxRowLen) maxRowLen = len;
            }
        }
        float rowW = showRowLabels ? Math.Clamp(maxRowLen * 7.2f + 16f, 44f, 140f) : 0f;
        float colH = showColLabels && model.Columns > 0 ? MathF.Ceiling((float)Math.Max(11.0, tokens.TypeXS) * 1.6f) + 6f : 0f;

        float safeW = MathF.Max(120f, availableWidth);
        float gridLeft = rowW;
        float gridTop = colH;
        float gridW = MathF.Max(40f, safeW - gridLeft);
        int cols = Math.Max(1, model.Columns);
        int rows = Math.Max(1, model.Rows);

        float cellW = MathF.Max(12f, (gridW - gap * Math.Max(0, cols - 1)) / cols);
        float gridH = model.Rows > 0 ? rows * cH + Math.Max(0, rows - 1) * gap : 120f;

        return new MatrixLayout
        {
            RowLabelWidth = rowW,
            ColLabelHeight = colH,
            GridLeft = gridLeft,
            GridTop = gridTop,
            GridWidth = model.Columns > 0 ? cols * cellW + Math.Max(0, cols - 1) * gap : gridW,
            GridHeight = gridH,
            CellWidth = cellW,
            CellHeight = cH,
            CellGap = gap,
            SurfaceWidth = safeW,
            SurfaceHeight = colH + gridH,
        };
    }

    public void Paint(DrawingContext dc, TextEngine? engine, Rect bounds, in PaintState state)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;
        SyncEngine(engine);

        var tokens = state.Tokens;
        var model = state.Model;
        var layout = state.Layout;

        if (model.Rows == 0 || model.Columns == 0)
        {
            if (engine is not null)
            {
                var emptyLayout = GetText(engine, state.EmptyLabel, (float)Math.Max(12.0, tokens.TypeSM), false, bounds.Width - 16f, false);
                emptyLayout.Paint(
                    dc,
                    new Point(
                        bounds.X + (bounds.Width - emptyLayout.Width) * 0.5f,
                        bounds.Y + (bounds.Height - emptyLayout.Height) * 0.5f),
                    new Paint(tokens.TextMuted));
            }
            return;
        }

        float xs = (float)Math.Max(10.0, tokens.TypeXS);
        float radius = MathF.Min(MathF.Max(0f, state.CellRadius), MathF.Min(layout.CellWidth, layout.CellHeight) * 0.4f);
        float ox = bounds.X;
        float oy = bounds.Y;

        // 1. Column labels
        if (state.ShowColumnLabels && engine is not null)
        {
            int stride = ComputeLabelStride(model.Columns, layout.CellWidth);
            for (int c = 0; c < model.Columns; c += stride)
            {
                string label = model.XLabels[c] ?? string.Empty;
                if (label.Length == 0) continue;
                float cx = ox + layout.GridLeft + c * (layout.CellWidth + layout.CellGap) + layout.CellWidth * 0.5f;
                float maxW = MathF.Max(16f, layout.CellWidth * stride + layout.CellGap * Math.Max(0, stride - 1) - 2f);
                var tl = GetText(engine, label, xs, false, maxW, false);
                tl.Paint(dc, new Point(cx - tl.Width * 0.5f, oy + (layout.ColLabelHeight - 6f - tl.Height) * 0.5f), new Paint(tokens.TextMuted));
            }
        }

        // 2. Row labels + matrix cells
        Color subtleBorder = Oklch.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.12 : 0.08);
        Color hatchColor = Oklch.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.14 : 0.10);

        for (int r = 0; r < model.Rows; r++)
        {
            float cy = oy + layout.GridTop + r * (layout.CellHeight + layout.CellGap);

            if (state.ShowRowLabels && engine is not null)
            {
                string rowLabel = model.YLabels[r] ?? string.Empty;
                if (rowLabel.Length > 0)
                {
                    var tl = GetText(engine, rowLabel, xs, false, MathF.Max(16f, layout.RowLabelWidth - 10f), false);
                    tl.Paint(
                        dc,
                        new Point(ox + layout.RowLabelWidth - 8f - tl.Width, cy + (layout.CellHeight - tl.Height) * 0.5f),
                        new Paint(tokens.TextSecondary));
                }
            }

            for (int c = 0; c < model.Columns; c++)
            {
                float cx = ox + layout.GridLeft + c * (layout.CellWidth + layout.CellGap);
                var rect = new Rect(cx, cy, layout.CellWidth, layout.CellHeight);
                var rr = new RoundRect(rect, radius);

                double? raw = model.GetValue(r, c);
                bool hasVal = raw.HasValue;
                bool dimmed = false;
                Color fill;
                if (hasVal)
                {
                    double norm = model.Normalize(raw!.Value);
                    fill = HeatmapMath.SampleStops(state.Stops, norm);
                    if (state.HighlightBand is { } hb && HeatmapMath.BandOf(norm) != hb)
                    {
                        dimmed = true;
                        fill = Oklch.MixOklab(fill, tokens.Surface, tokens.IsDark ? 0.72 : 0.74);
                    }
                }
                else
                {
                    fill = state.MissingColor;
                    if (state.HighlightBand.HasValue)
                    {
                        dimmed = true;
                        fill = Oklch.MixOklab(fill, tokens.Surface, 0.5);
                    }
                }

                dc.FillRoundRect(rr, fill);

                if (!hasVal)
                {
                    // Subtle diagonal hatch line to distinguish missing cells from zero values
                    dc.Save();
                    dc.ClipRect(rect);
                    float step = 8f;
                    for (float d = -rect.Height; d < rect.Width; d += step)
                    {
                        dc.DrawLine(new Point(rect.X + d, rect.Bottom), new Point(rect.X + d + rect.Height, rect.Top), hatchColor, s_hatchStroke);
                    }
                    dc.Restore();
                }

                dc.StrokeRoundRect(rr, subtleBorder, s_borderStroke);

                // Optional contrast-aware value label
                if (state.ShowCellValues && engine is not null && layout.CellWidth >= 26f && layout.CellHeight >= 18f)
                {
                    string text = hasVal
                        ? (model.GetCustomLabel(r, c) ?? HeatmapMath.FormatValue(raw!.Value, state.ValueFormatter))
                        : "–";
                    if (text.Length > 0)
                    {
                        float labelSize = Math.Clamp(MathF.Min(layout.CellHeight * 0.38f, xs), 9f, 12.5f);
                        var tl = GetText(engine, text, labelSize, hasVal, layout.CellWidth - 6f, tabular: true);
                        Color ink = hasVal
                            ? (dimmed ? Oklch.WithAlpha(HeatmapMath.ContrastInk(fill), 0.45) : HeatmapMath.ContrastInk(fill))
                            : tokens.TextMuted;
                        tl.Paint(dc, new Point(rect.X + (rect.Width - tl.Width) * 0.5f, rect.Y + (rect.Height - tl.Height) * 0.5f), new Paint(ink));
                    }
                }
            }
        }

        // 3. Selection / hover / keyboard focus rings
        if (state.SelectedCell is { } sel && IsValid(sel, model))
        {
            var rect = CellRect(ox, oy, layout, sel.Row, sel.Column);
            dc.StrokeRoundRect(new RoundRect(rect.Inflate(-1f), MathF.Max(0f, radius - 0.5f)), tokens.Foreground, s_selectStroke);
        }

        if (state.HoverCell is { } hov && IsValid(hov, model))
        {
            var rect = CellRect(ox, oy, layout, hov.Row, hov.Column);
            dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.75f), MathF.Max(0f, radius - 0.5f)), tokens.Accent, s_hoverStroke);
        }

        if (state.ShowKeyboardFocus && state.FocusCell is { } foc && IsValid(foc, model))
        {
            var rect = CellRect(ox, oy, layout, foc.Row, foc.Column);
            dc.StrokeRoundRect(new RoundRect(rect.Inflate(1.5f), radius + 1.5f), tokens.FocusRing, s_focusStroke);
        }

        // 4. Floating inverted tooltip card
        if (state.ShowTooltip && state.TooltipOpacity > 0.01 && engine is not null && !string.IsNullOrEmpty(state.TooltipPrimary))
        {
            PaintTooltip(dc, engine, tokens, bounds, in state);
        }
    }

    private void PaintTooltip(DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, Rect bounds, in PaintState state)
    {
        float alpha = (float)Math.Clamp(state.TooltipOpacity, 0.0, 1.0);
        float xs = (float)Math.Max(10.0, tokens.TypeXS);
        var pLayout = GetText(engine, state.TooltipPrimary!, xs, true, 240f, false);
        TextLayout? sLayout = !string.IsNullOrEmpty(state.TooltipSecondary)
            ? GetText(engine, state.TooltipSecondary!, xs, false, 240f, true)
            : null;

        float padX = 10f;
        float padY = 6f;
        float tw = MathF.Max(pLayout.Width, sLayout?.Width ?? 0f) + padX * 2f;
        float th = pLayout.Height + (sLayout is not null ? sLayout.Height + 2f : 0f) + padY * 2f;

        float tx = Math.Clamp((float)state.TooltipX - tw * 0.5f, bounds.X + 2f, MathF.Max(bounds.X + 2f, bounds.Right - tw - 2f));
        float ty = (float)state.TooltipY - th - 8f;
        if (ty < bounds.Y - 4f)
        {
            ty = (float)state.TooltipY + 12f;
        }

        var box = new Rect(tx, ty, tw, th);
        var rr = new RoundRect(box, 8f);
        Color bg = Oklch.WithAlpha(tokens.Foreground, alpha * 0.96);
        Color fg = Oklch.WithAlpha(tokens.Surface, alpha);
        Color fgMuted = Oklch.WithAlpha(tokens.Surface, alpha * 0.78);
        Color border = Oklch.WithAlpha(tokens.Background, alpha * 0.14);

        dc.Save();
        var shadow = tokens.IsDark
            ? new BoxShadow(0f, 10f, 24f, -4f, Color.FromRgba(0, 0, 0, (byte)(110f * alpha)))
            : new BoxShadow(0f, 8f, 20f, -4f, Color.FromRgba(0, 0, 0, (byte)(34f * alpha)));
        dc.DrawBoxShadow(rr, shadow);
        dc.FillRoundRect(rr, bg);
        dc.StrokeRoundRect(rr, border, s_tipBorderStroke);
        pLayout.Paint(dc, new Point(tx + padX, ty + padY), new Paint(fg));
        if (sLayout is not null)
        {
            sLayout.Paint(dc, new Point(tx + padX, ty + padY + pLayout.Height + 2f), new Paint(fgMuted));
        }
        dc.Restore();
    }

    public static Rect CellRect(float ox, float oy, in MatrixLayout layout, int row, int col)
        => new(
            ox + layout.GridLeft + col * (layout.CellWidth + layout.CellGap),
            oy + layout.GridTop + row * (layout.CellHeight + layout.CellGap),
            layout.CellWidth,
            layout.CellHeight);

    private static bool IsValid((int Row, int Column) cell, HeatmapModel model)
        => (uint)cell.Row < (uint)model.Rows && (uint)cell.Column < (uint)model.Columns;

    private static int ComputeLabelStride(int columns, float cellWidth)
    {
        if (cellWidth >= 34f) return 1;
        if (cellWidth >= 20f) return 2;
        return Math.Max(2, (int)MathF.Ceiling(38f / MathF.Max(1f, cellWidth)));
    }

    private void SyncEngine(TextEngine? engine)
    {
        if (!ReferenceEquals(_lastEngine, engine))
        {
            _lastEngine = engine;
            _textCache.Clear();
        }
        if (_textCache.Count > 1024)
        {
            _textCache.Clear();
        }
    }

    private TextLayout GetText(TextEngine engine, string text, float size, bool medium, float maxWidth, bool tabular)
    {
        int sizeTenth = Math.Max(1, (int)MathF.Round(size * 10f));
        int maxW = float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Floor(maxWidth)) : 0;
        var key = new TextKey(text, sizeTenth, medium, maxW, tabular);
        if (!_textCache.TryGetValue(key, out var layout))
        {
            var para = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = s_fonts,
                    FontSize = sizeTenth / 10f,
                    FontWeight = medium ? FontWeight.Medium : FontWeight.Normal,
                    Color = Color.Black,
                    Features = tabular ? s_tabularFeatures : null,
                },
                MaxLines = 1,
                Ellipsis = maxW > 0 ? ParagraphStyle.HorizontalEllipsis : null,
            };
            layout = engine.CreateLayout(text, para, maxW > 0 ? maxW : float.PositiveInfinity);
            _textCache[key] = layout;
        }
        return layout;
    }
}
