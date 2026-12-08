using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Segmented donut ring chart rendered via <see cref="VectorPath"/> arcs with a centered metric readout
/// and an interactive legend that highlights individual segments.
/// </summary>
public sealed partial class DonutChart : Component
{
    private readonly State<int> _activeIndex = new(-1);

    public IReadOnlyList<ChartDatum> Data { get; set; } = Array.Empty<ChartDatum>();
    public float Size { get; set; } = 180f;
    public float Thickness { get; set; } = 24f;
    public string? CenterLabel { get; set; }
    public string? CenterValue { get; set; }
    public bool ShowLegend { get; set; } = true;
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var data = Data ?? Array.Empty<ChartDatum>();
        float size = MathF.Max(80f, Size);
        float thickness = Math.Clamp(Thickness, 4f, size * 0.42f);
        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4];
        Color trackColor = tokens.BorderSubtle;

        double total = 0;
        for (int i = 0; i < data.Count; i++)
        {
            double v = data[i].Value;
            if (!double.IsNaN(v) && !double.IsInfinity(v) && v > 0)
            {
                total += v;
            }
        }

        int active = _activeIndex.Value;
        if (active >= data.Count)
        {
            active = -1;
        }

        string centerVal;
        string? centerLbl;
        if (active >= 0 && active < data.Count)
        {
            centerVal = ArcFormatting.Compact(data[active].Value, CultureInfo.CurrentCulture);
            centerLbl = data[active].Label;
        }
        else
        {
            centerVal = CenterValue ?? ArcFormatting.Compact(total, CultureInfo.CurrentCulture);
            centerLbl = CenterLabel;
        }

        string boxStyle = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {0:0.##}px;", size);

        var surface = new PaintSurface((dc, bounds) => DrawDonut(dc, bounds, data, total, thickness, palette, trackColor, active))
        {
            Width = size,
            Height = size,
            Style = boxStyle,
            Class = "block",
        };

        var centerChildren = new NodeList(2);
        centerChildren.Add(new UIText(centerVal)
        {
            Class = "text-xl font-semibold tabular-nums text-foreground leading-tight",
        });
        if (!string.IsNullOrEmpty(centerLbl))
        {
            centerChildren.Add(new UIText(centerLbl)
            {
                Class = "text-xs text-muted mt-0.5 max-w-[110px] truncate",
            });
        }

        var ringHost = new Div
        {
            Class = "relative inline-flex items-center justify-center shrink-0",
            Style = boxStyle,
            Children =
            [
                surface,
                new Div
                {
                    Class = "absolute inset-0 flex flex-col items-center justify-center text-center pointer-events-none px-4",
                    Children = centerChildren,
                },
            ],
        };

        var rootChildren = new NodeList(2);
        rootChildren.Add(ringHost);

        if (ShowLegend && data.Count > 0)
        {
            var legend = new Div { Class = "flex flex-col gap-1.5 min-w-[140px]" };
            for (int i = 0; i < data.Count; i++)
            {
                int index = i;
                var datum = data[i];
                var c = datum.Color ?? palette[i % palette.Length];
                bool isActive = i == active;
                double pct = total > 0 && datum.Value > 0 ? (datum.Value / total) * 100.0 : 0.0;

                var btn = new UIButton
                {
                    Class = ArcParts.Cn(
                        "flex items-center justify-between gap-3 rounded-control px-2.5 py-1.5 text-xs transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        isActive ? "bg-surface-muted text-foreground" : "hover:bg-surface-muted/60 text-secondary"),
                    OnPointerEnter = _ => _activeIndex.Value = index,
                    OnPointerLeave = _ =>
                    {
                        if (_activeIndex.Peek() == index) _activeIndex.Value = -1;
                    },
                    OnClick = _ => _activeIndex.Value = _activeIndex.Peek() == index ? -1 : index,
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 min-w-0",
                            Children =
                            [
                                new Div { Class = "size-2.5 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(c) + ";" },
                                new UIText(datum.Label) { Class = ArcParts.Cn("truncate", isActive ? "font-medium text-foreground" : "text-secondary") },
                            ],
                        },
                        new UIText(pct.ToString("0.#", CultureInfo.CurrentCulture) + "%")
                        {
                            Class = "font-medium tabular-nums text-foreground shrink-0",
                        },
                    ],
                };
                btn.Attributes["type"] = "button";
                legend.Children.Add(btn);
            }
            rootChildren.Add(legend);
        }

        return ArcParts.Style(
            new Div { Children = rootChildren },
            "arc-donut-chart",
            "inline-flex flex-wrap items-center gap-6 rounded-panel border border-border bg-surface p-5 shadow-resting",
            Class,
            Rest);
    }

    private static void DrawDonut(
        DrawingContext dc,
        Rect bounds,
        IReadOnlyList<ChartDatum> data,
        double total,
        float thickness,
        Color[] palette,
        Color trackColor,
        int activeIndex)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        float minSide = MathF.Min(bounds.Width, bounds.Height);
        float radius = MathF.Max(4f, (minSide - thickness) * 0.5f - 4f);
        var center = bounds.Center;

        // Background track ring
        var track = new PathBuilder();
        track.AddArc(center, radius, radius, -MathF.PI * 0.5f, MathF.PI * 2f);
        dc.StrokePath(track.ToPath(), trackColor, new Stroke(thickness, StrokeCap.Butt, StrokeJoin.Round));

        if (total <= 0 || data.Count == 0)
        {
            return;
        }

        int positiveCount = 0;
        for (int i = 0; i < data.Count; i++)
        {
            if (data[i].Value > 0 && !double.IsNaN(data[i].Value) && !double.IsInfinity(data[i].Value))
            {
                positiveCount++;
            }
        }

        float gapRad = positiveCount > 1 ? 0.025f : 0f;
        float angle = -MathF.PI * 0.5f;

        for (int i = 0; i < data.Count; i++)
        {
            double v = data[i].Value;
            if (double.IsNaN(v) || double.IsInfinity(v) || v <= 0) continue;

            float fullSweep = (float)((v / total) * (Math.PI * 2.0));
            float drawSweep = MathF.Max(0.005f, fullSweep - gapRad);
            float drawStart = angle + gapRad * 0.5f;

            bool isActive = i == activeIndex;
            Color color = data[i].Color ?? palette[i % palette.Length];
            if (activeIndex >= 0 && !isActive)
            {
                color = ArcColor.WithOpacity(color, 0.45);
            }

            float strokeW = isActive ? thickness + 3f : thickness;
            var seg = new PathBuilder();
            seg.AddArc(center, radius, radius, drawStart, drawSweep);
            dc.StrokePath(seg.ToPath(), color, new Stroke(strokeW, StrokeCap.Butt, StrokeJoin.Round));

            angle += fullSweep;
        }
    }
}
