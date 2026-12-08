using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Single named numeric series for <see cref="LineChart"/>.</summary>
public sealed record LineSeries(string Name, IReadOnlyList<double> Values, Color? Color = null);

/// <summary>
/// Multi-series line and area chart with theme-reactive series colors, interactive hover crosshair,
/// data point markers, and toggleable legend pills.
/// </summary>
public sealed partial class LineChart : Component
{
    private const float PadLeft = 14f;
    private const float PadRight = 14f;
    private const float PadTop = 14f;
    private const float PadBottom = 10f;

    private readonly State<int> _hoveredIndex = new(-1);
    private readonly State<HashSet<int>> _hiddenSeries = new(() => new HashSet<int>());
    private readonly Ref<Element> _surfaceRef = new();

    public IReadOnlyList<LineSeries> Series { get; set; } = Array.Empty<LineSeries>();
    public IReadOnlyList<string>? Labels { get; set; }
    public float Width { get; set; } = 480f;
    public float Height { get; set; } = 240f;
    public bool ShowArea { get; set; } = true;
    public bool ShowDots { get; set; } = true;
    public bool ShowLegend { get; set; } = true;
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var seriesList = Series ?? Array.Empty<LineSeries>();
        var labels = Labels;
        float width = MathF.Max(140f, Width);
        float height = MathF.Max(100f, Height);
        var hidden = _hiddenSeries.Value;

        int maxPoints = labels?.Count ?? 0;
        for (int i = 0; i < seriesList.Count; i++)
        {
            if (seriesList[i].Values is { Count: > 0 } vals && vals.Count > maxPoints)
            {
                maxPoints = vals.Count;
            }
        }

        int hovered = _hoveredIndex.Value;
        if (hovered >= maxPoints)
        {
            hovered = -1;
        }

        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4];
        bool showArea = ShowArea;
        bool showDots = ShowDots;

        var surface = new PaintSurface((dc, bounds) => DrawLines(
            dc, bounds, seriesList, hidden, palette, tokens.BorderSubtle, tokens.Border, tokens.BorderStrong, tokens.Surface,
            maxPoints, showArea, showDots, hovered))
        {
            Ref = _surfaceRef,
            Width = width,
            Height = height,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = "block cursor-crosshair",
            OnPointerMove = e => UpdateHover(e, maxPoints),
            OnPointerLeave = _ => _hoveredIndex.Value = -1,
        };

        var children = new NodeList(3);

        double tipX = width * 0.5;
        double tipY = 10.0;
        Node? tipContent = null;
        if (hovered >= 0 && maxPoints > 0)
        {
            double plotW = Math.Max(1.0, width - PadLeft - PadRight);
            double ptX = maxPoints <= 1 ? PadLeft + plotW * 0.5 : PadLeft + plotW * (hovered / (double)(maxPoints - 1));
            // Flip card to the side with more space relative to crosshair, matching AtomUI.Arc ChartTooltip!
            bool placeRight = ptX + 168.0 <= width - 8.0;
            tipX = placeRight ? ptX + 12.0 : Math.Max(8.0, ptX - 156.0);
            tipY = 10.0;

            string xLabel = labels is not null && hovered < labels.Count
                ? labels[hovered]
                : (hovered + 1).ToString(CultureInfo.InvariantCulture);

            var tipLines = new NodeList
            {
                new UIText(xLabel) { Class = "text-[11px] font-medium text-secondary mb-0.5" },
            };
            for (int si = 0; si < seriesList.Count; si++)
            {
                if (hidden.Contains(si)) continue;
                var s = seriesList[si];
                if (s.Values is null || hovered >= s.Values.Count) continue;
                var c = s.Color ?? palette[si % palette.Length];
                tipLines.Add(new Div
                {
                    Class = "flex items-center justify-between gap-3 text-xs",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(c) + ";" },
                                new UIText(s.Name) { Class = "text-muted" },
                            ],
                        },
                        new UIText(s.Values[hovered].ToString("0.##", CultureInfo.CurrentCulture)) { Class = "font-semibold tabular-nums text-foreground" },
                    ],
                });
            }
            tipContent = new Div { Class = "flex flex-col gap-0.5 min-w-[128px]", Children = tipLines };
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
                    CenterX = false,
                    CenterY = false,
                    Content = tipContent,
                },
            ],
        };
        children.Add(plotWrapper);

        if (labels is { Count: > 0 })
        {
            var axisLabels = new Div
            {
                Class = "flex items-center justify-between mt-1.5",
                Style = string.Format(
                    CultureInfo.InvariantCulture,
                    "width: {0:0.##}px; padding-left: {1:0.##}px; padding-right: {2:0.##}px;",
                    width,
                    PadLeft,
                    PadRight),
            };
            for (int i = 0; i < labels.Count; i++)
            {
                axisLabels.Children.Add(new UIText(labels[i])
                {
                    Class = ArcParts.Cn(
                        "text-xs truncate transition-colors",
                        i == hovered ? "text-foreground font-medium" : "text-muted"),
                });
            }
            children.Add(axisLabels);
        }

        if (ShowLegend && seriesList.Count > 0)
        {
            var legend = new Div
            {
                Class = "flex flex-wrap items-center gap-2 mt-3 pt-2.5 border-t border-border-subtle",
            };
            for (int si = 0; si < seriesList.Count; si++)
            {
                int index = si;
                var s = seriesList[si];
                bool isHidden = hidden.Contains(si);
                var c = s.Color ?? palette[si % palette.Length];
                var pill = new UIButton
                {
                    Class = ArcParts.Cn(
                        "inline-flex items-center gap-1.5 rounded-pill border px-2.5 py-1 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        isHidden
                            ? "border-border-subtle bg-transparent text-muted opacity-55"
                            : "border-border bg-surface-muted/70 text-foreground hover:bg-surface-muted"),
                    OnClick = _ => ToggleSeries(index),
                    Children =
                    [
                        new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(c) + ";" },
                        new UIText(s.Name) { Class = "truncate" },
                    ],
                };
                pill.Attributes["type"] = "button";
                pill.Attributes["aria-pressed"] = isHidden ? "false" : "true";
                legend.Children.Add(pill);
            }
            children.Add(legend);
        }

        return ArcParts.Style(
            new Div { Children = children },
            "arc-line-chart",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void ToggleSeries(int index)
    {
        var next = new HashSet<int>(_hiddenSeries.Peek());
        if (!next.Add(index))
        {
            next.Remove(index);
        }
        _hiddenSeries.Value = next;
    }

    private void UpdateHover(PointerEvent e, int maxPoints)
    {
        if (maxPoints <= 0 || _surfaceRef.Current is not { } el)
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
        if (localX < -8f || localX > plotW + 8f)
        {
            _hoveredIndex.Value = -1;
            return;
        }

        if (maxPoints == 1)
        {
            _hoveredIndex.Value = 0;
            return;
        }

        float t = Math.Clamp(localX / plotW, 0f, 1f);
        _hoveredIndex.Value = Math.Clamp((int)MathF.Round(t * (maxPoints - 1)), 0, maxPoints - 1);
    }

    private static void DrawLines(
        DrawingContext dc,
        Rect bounds,
        IReadOnlyList<LineSeries> seriesList,
        HashSet<int> hidden,
        Color[] palette,
        Color gridColor,
        Color axisColor,
        Color guideColor,
        Color surfaceColor,
        int maxPoints,
        bool showArea,
        bool showDots,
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

        var gridStroke = new Stroke(1f);
        for (int g = 0; g < 4; g++)
        {
            float y = top + plotH * (g / 4f);
            dc.DrawLine(new Point(left, y), new Point(right, y), gridColor, gridStroke);
        }
        dc.DrawLine(new Point(left, bottom), new Point(right, bottom), axisColor, gridStroke);

        if (seriesList.Count == 0 || maxPoints == 0)
        {
            return;
        }

        double minVal = double.PositiveInfinity;
        double maxVal = double.NegativeInfinity;
        bool hasAny = false;

        for (int si = 0; si < seriesList.Count; si++)
        {
            if (hidden.Contains(si)) continue;
            var vals = seriesList[si].Values;
            if (vals is null) continue;
            for (int pi = 0; pi < vals.Count; pi++)
            {
                double v = vals[pi];
                if (double.IsNaN(v) || double.IsInfinity(v)) continue;
                hasAny = true;
                if (v < minVal) minVal = v;
                if (v > maxVal) maxVal = v;
            }
        }

        if (!hasAny)
        {
            return;
        }

        if (minVal > 0) minVal = 0;
        if (Math.Abs(maxVal - minVal) < 1e-9)
        {
            maxVal = minVal + 1.0;
        }

        int denom = Math.Max(1, maxPoints - 1);

        if (hovered >= 0 && hovered < maxPoints)
        {
            float hx = maxPoints == 1 ? left + plotW * 0.5f : left + plotW * ((float)hovered / denom);
            dc.DrawLine(new Point(hx, top), new Point(hx, bottom), ArcColor.WithOpacity(guideColor, 0.5), new Stroke(1f));
        }

        for (int si = 0; si < seriesList.Count; si++)
        {
            if (hidden.Contains(si)) continue;
            var s = seriesList[si];
            if (s.Values is null || s.Values.Count == 0) continue;

            var color = s.Color ?? palette[si % palette.Length];
            var pts = new List<(int Index, Point Pos)>(s.Values.Count);
            for (int pi = 0; pi < s.Values.Count; pi++)
            {
                double v = s.Values[pi];
                if (double.IsNaN(v) || double.IsInfinity(v)) continue;
                float nx = maxPoints == 1 ? 0.5f : (float)pi / denom;
                float ny = (float)((v - minVal) / (maxVal - minVal));
                pts.Add((pi, new Point(left + nx * plotW, bottom - ny * plotH)));
            }

            if (pts.Count == 0) continue;

            if (showArea && pts.Count >= 2)
            {
                var area = new PathBuilder();
                area.MoveTo(pts[0].Pos);
                for (int i = 1; i < pts.Count; i++)
                {
                    area.LineTo(pts[i].Pos);
                }
                area.LineTo(pts[^1].Pos.X, bottom);
                area.LineTo(pts[0].Pos.X, bottom);
                area.Close();
                dc.FillPath(area.ToPath(), ArcColor.WithOpacity(color, 0.14));
            }

            if (pts.Count >= 2)
            {
                var line = new PathBuilder();
                line.MoveTo(pts[0].Pos);
                for (int i = 1; i < pts.Count; i++)
                {
                    line.LineTo(pts[i].Pos);
                }
                dc.StrokePath(line.ToPath(), color, new Stroke(2.25f, StrokeCap.Round, StrokeJoin.Round));
            }

            if (showDots)
            {
                for (int i = 0; i < pts.Count; i++)
                {
                    bool isHovered = pts[i].Index == hovered;
                    float r = isHovered ? 5f : 3.2f;
                    if (isHovered)
                    {
                        dc.FillCircle(pts[i].Pos, 8f, ArcColor.WithOpacity(color, 0.2));
                    }
                    dc.FillCircle(pts[i].Pos, r + 1.5f, surfaceColor);
                    dc.FillCircle(pts[i].Pos, r, color);
                }
            }
        }
    }
}
