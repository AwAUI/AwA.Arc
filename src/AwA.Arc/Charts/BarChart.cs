using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Single labeled numeric datum for <see cref="BarChart"/> and <see cref="DonutChart"/>.</summary>
public sealed record ChartDatum(string Label, double Value, Color? Color = null);

/// <summary>
/// Interactive vertical bar chart with rounded-top bars, horizontal gridlines, theme-reactive series colors,
/// and hover highlight with a live value badge.
/// </summary>
public sealed partial class BarChart : Component
{
    private const float PadLeft = 10f;
    private const float PadRight = 10f;
    private const float PadTop = 14f;
    private const float PadBottom = 6f;

    private readonly State<int> _hoveredIndex = new(-1);
    private readonly Ref<Element> _surfaceRef = new();

    public IReadOnlyList<ChartDatum> Data { get; set; } = Array.Empty<ChartDatum>();
    public float Width { get; set; } = 440f;
    public float Height { get; set; } = 220f;
    public bool ShowGrid { get; set; } = true;
    public bool ShowLabels { get; set; } = true;
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var data = Data ?? Array.Empty<ChartDatum>();
        float width = MathF.Max(120f, Width);
        float height = MathF.Max(80f, Height);
        int hovered = _hoveredIndex.Value;
        if (hovered >= data.Count)
        {
            hovered = -1;
        }

        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4];
        Color gridColor = tokens.BorderSubtle;
        Color axisColor = tokens.Border;
        bool showGrid = ShowGrid;

        var surface = new PaintSurface((dc, bounds) => DrawBars(dc, bounds, data, palette, gridColor, axisColor, showGrid, hovered))
        {
            Ref = _surfaceRef,
            Width = width,
            Height = height,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = "block cursor-pointer",
            OnPointerMove = e => UpdateHover(e, data.Count),
            OnPointerLeave = _ => _hoveredIndex.Value = -1,
        };

        var children = new NodeList(2);

        double tipX = width * 0.5;
        double tipY = 8.0;
        Node? tipContent = null;
        if (hovered >= 0 && hovered < data.Count)
        {
            var datum = data[hovered];
            var dotColor = datum.Color ?? palette[hovered % palette.Length];
            double plotW = Math.Max(1.0, width - PadLeft - PadRight);
            double slotW = plotW / data.Count;
            double barCenterX = PadLeft + slotW * (hovered + 0.5);
            tipX = Math.Clamp(barCenterX, 74.0, Math.Max(74.0, width - 74.0));

            double maxVal = 0;
            for (int i = 0; i < data.Count; i++)
            {
                if (!double.IsNaN(data[i].Value) && !double.IsInfinity(data[i].Value) && data[i].Value > maxVal) maxVal = data[i].Value;
            }
            if (maxVal <= 0) maxVal = 1;
            double plotH = Math.Max(1.0, height - PadTop - PadBottom);
            double barH = Math.Clamp(datum.Value / maxVal, 0, 1) * plotH;
            double barTop = PadTop + (plotH - barH);
            tipY = Math.Clamp(barTop - 44.0, 6.0, Math.Max(6.0, height - 54.0));

            tipContent = new Div
            {
                Class = "flex items-center gap-2 text-xs whitespace-nowrap",
                Children =
                [
                    new Div
                    {
                        Class = "size-2 rounded-pill shrink-0",
                        Style = "background-color: " + Oklch.ToCssHex(dotColor) + ";",
                    },
                    new UIText(datum.Label) { Class = "text-secondary font-medium" },
                    new UIText(datum.Value.ToString("N0", CultureInfo.CurrentCulture)) { Class = "text-foreground font-semibold tabular-nums" },
                ],
            };
        }

        var plotWrapper = new Div
        {
            Class = "relative",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Children =
            [
                surface,
                new ArcChartTooltip
                {
                    Open = tipContent is not null,
                    TargetX = tipX,
                    TargetY = tipY,
                    CenterX = true,
                    CenterY = false,
                    Content = tipContent,
                    Class = "px-2.5 py-1.5",
                },
            ],
        };
        children.Add(plotWrapper);

        if (ShowLabels && data.Count > 0)
        {
            var labelsRow = new Div
            {
                Class = "flex items-center mt-1.5",
                Style = string.Format(
                    CultureInfo.InvariantCulture,
                    "width: {0:0.##}px; padding-left: {1:0.##}px; padding-right: {2:0.##}px;",
                    width,
                    PadLeft,
                    PadRight),
            };
            for (int i = 0; i < data.Count; i++)
            {
                bool active = i == hovered;
                labelsRow.Children.Add(new UIText(data[i].Label)
                {
                    Class = ArcParts.Cn(
                        "flex-1 min-w-0 text-center text-xs truncate transition-colors",
                        active ? "text-foreground font-medium" : "text-muted"),
                });
            }
            children.Add(labelsRow);
        }

        return ArcParts.Style(
            new Div { Children = children },
            "arc-bar-chart",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void UpdateHover(PointerEvent e, int count)
    {
        if (count <= 0 || _surfaceRef.Current is not { } el)
        {
            _hoveredIndex.Value = -1;
            return;
        }

        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float plotW = rect.Width - PadLeft - PadRight;
        if (plotW <= 0)
        {
            _hoveredIndex.Value = -1;
            return;
        }

        float localX = e.Position.X - rect.Left - PadLeft;
        if (localX < 0 || localX > plotW)
        {
            _hoveredIndex.Value = -1;
            return;
        }

        int idx = Math.Clamp((int)(localX / (plotW / count)), 0, count - 1);
        _hoveredIndex.Value = idx;
    }

    private static void DrawBars(
        DrawingContext dc,
        Rect bounds,
        IReadOnlyList<ChartDatum> data,
        Color[] palette,
        Color gridColor,
        Color axisColor,
        bool showGrid,
        int hovered)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        float left = bounds.Left + PadLeft;
        float right = bounds.Right - PadRight;
        float top = bounds.Top + PadTop;
        float bottom = bounds.Bottom - PadBottom;
        float plotW = MathF.Max(1f, right - left);
        float plotH = MathF.Max(1f, bottom - top);

        if (showGrid)
        {
            var gridStroke = new Stroke(1f);
            for (int g = 0; g < 4; g++)
            {
                float y = top + plotH * (g / 4f);
                dc.DrawLine(new Point(left, y), new Point(right, y), gridColor, gridStroke);
            }
        }

        dc.DrawLine(new Point(left, bottom), new Point(right, bottom), axisColor, new Stroke(1f));

        if (data.Count == 0)
        {
            return;
        }

        double maxVal = 0;
        for (int i = 0; i < data.Count; i++)
        {
            double v = data[i].Value;
            if (!double.IsNaN(v) && !double.IsInfinity(v) && v > maxVal)
            {
                maxVal = v;
            }
        }
        if (maxVal <= 0) maxVal = 1;

        float slotW = plotW / data.Count;
        float gap = MathF.Min(16f, slotW * 0.28f);
        float barW = MathF.Max(4f, slotW - gap);

        for (int i = 0; i < data.Count; i++)
        {
            double raw = data[i].Value;
            if (double.IsNaN(raw) || double.IsInfinity(raw) || raw <= 0) continue;

            float ratio = (float)Math.Clamp(raw / maxVal, 0.0, 1.0);
            float barH = MathF.Max(2f, plotH * ratio);
            float x = left + i * slotW + (slotW - barW) * 0.5f;
            float y = bottom - barH;

            Color baseColor = data[i].Color ?? palette[i % palette.Length];
            bool isHovered = i == hovered;

            if (isHovered)
            {
                var band = new Rect(left + i * slotW + 2f, top, MathF.Max(2f, slotW - 4f), plotH);
                dc.FillRoundRect(new RoundRect(band, 8f), ArcColor.WithOpacity(baseColor, 0.08));
            }

            Color fillColor = hovered >= 0 && !isHovered
                ? ArcColor.WithOpacity(baseColor, 0.52)
                : baseColor;

            float radius = MathF.Min(8f, MathF.Min(barW * 0.35f, barH));
            var barRect = new Rect(x, y, barW, barH);
            dc.FillRoundRect(new RoundRect(barRect, radius, radius, 0f, 0f), fillColor);
        }
    }
}
