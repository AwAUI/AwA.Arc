using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Numeric scale used along the horizontal axis of a <see cref="Beeswarm"/> chart.</summary>
public enum BeeswarmScale
{
    Linear,
    Log,
}

/// <summary>A selected horizontal value interval on a <see cref="Beeswarm"/> plot.</summary>
public readonly record struct BeeswarmRange
{
    public BeeswarmRange(double start, double end)
    {
        if (start <= end) { Start = start; End = end; }
        else { Start = end; End = start; }
    }

    public double Start { get; }
    public double End { get; }
    public double Span => End - Start;

    public bool Contains(double value) => double.IsFinite(value) && value >= Start && value <= End;
}

/// <summary>One measure that a <see cref="Beeswarm"/> chart can display along its x axis.</summary>
public sealed record BeeswarmMetric(
    string Key,
    string Label,
    BeeswarmScale Scale = BeeswarmScale.Linear,
    string? Unit = null,
    Func<double, string>? ValueFormatter = null);

/// <summary>One category of a <see cref="Beeswarm"/> chart defining legend toggle and dot color.</summary>
public sealed record BeeswarmCategory(string Key, string Label, Color? Color = null);

/// <summary>One datum plotted as a single non-overlapping dot in a <see cref="Beeswarm"/> chart.</summary>
public sealed class BeeswarmItem
{
    public BeeswarmItem() { }

    public BeeswarmItem(string id, string label, string category, double value, string? group = null, double? size = null)
    {
        Id = id;
        Label = label;
        Category = category;
        Value = value;
        Group = group;
        Size = size;
    }

    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public double Value { get; set; } = double.NaN;
    public double? Size { get; set; }
    public string? Group { get; set; }
    public IDictionary<string, double> Values { get; set; } = new Dictionary<string, double>(StringComparer.Ordinal);
    public IDictionary<string, string> Groups { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

    public double ValueOf(string? metricKey)
        => !string.IsNullOrEmpty(metricKey) && Values.TryGetValue(metricKey, out double v) ? v : Value;

    public string? GroupOf(string? groupBy)
        => !string.IsNullOrEmpty(groupBy) && Groups.TryGetValue(groupBy, out string? g) ? g : Group;
}

/// <summary>One collision-free placed dot produced by <see cref="BeeswarmLayout"/>.</summary>
public sealed class BeeswarmDotPlacement
{
    public required BeeswarmItem Item { get; init; }
    public required double Value { get; init; }
    public required float X { get; init; }
    public float Y { get; set; }
    public float OffsetY { get; set; }
    public float Radius { get; set; }
    public required int CategoryIndex { get; init; }
    public required int RowIndex { get; init; }
}

/// <summary>One horizontal band of dots in a <see cref="BeeswarmPlacement"/>.</summary>
public sealed record BeeswarmRowPlacement(string Label, int Index, float Top, float Bottom, float CenterY, int Count, double Median);

/// <summary>Complete deterministic placement produced by <see cref="BeeswarmLayout.Arrange"/>.</summary>
public sealed class BeeswarmPlacement
{
    public required BeeswarmDotPlacement[] Dots { get; init; }
    public required BeeswarmRowPlacement[] Rows { get; init; }
    public required BeeswarmCategory[] Categories { get; init; }
    public required BeeswarmScale Scale { get; init; }
    public required double DomainMin { get; init; }
    public required double DomainMax { get; init; }
    public required double LogMin { get; init; }
    public required double LogMax { get; init; }
    public required float PlotLeft { get; init; }
    public required float PlotRight { get; init; }
    public required float PlotTop { get; init; }
    public required float PlotBottom { get; init; }

    public float ValueToX(double value)
    {
        float spanPx = MathF.Max(1f, PlotRight - PlotLeft);
        if (!double.IsFinite(value)) return PlotLeft;
        if (Scale == BeeswarmScale.Log)
        {
            if (value <= 0) return PlotLeft;
            double logSpan = LogMax - LogMin;
            if (Math.Abs(logSpan) < 1e-12) return PlotLeft + spanPx * 0.5f;
            return PlotLeft + (float)((Math.Log10(value) - LogMin) / logSpan) * spanPx;
        }
        double span = DomainMax - DomainMin;
        if (Math.Abs(span) < 1e-12) return PlotLeft + spanPx * 0.5f;
        return PlotLeft + (float)((value - DomainMin) / span) * spanPx;
    }

    public double XToValue(float x)
    {
        float spanPx = MathF.Max(1f, PlotRight - PlotLeft);
        double t = Math.Clamp((x - PlotLeft) / spanPx, 0.0, 1.0);
        if (Scale == BeeswarmScale.Log)
        {
            return Math.Pow(10.0, LogMin + t * (LogMax - LogMin));
        }
        return DomainMin + t * (DomainMax - DomainMin);
    }
}

/// <summary>Deterministic exact circle-packing layout for <see cref="Beeswarm"/> charts.</summary>
public static class BeeswarmLayout
{
    public static BeeswarmPlacement Arrange(
        IReadOnlyList<BeeswarmItem>? items,
        IReadOnlyList<BeeswarmCategory>? categories,
        IReadOnlySet<string>? hiddenCategories,
        float width,
        float height,
        string? metricKey = null,
        BeeswarmScale scale = BeeswarmScale.Linear,
        string? groupBy = null,
        float baseRadius = 5f,
        float dotGap = 1.6f)
    {
        var rawItems = items ?? Array.Empty<BeeswarmItem>();
        var catList = new List<BeeswarmCategory>();
        var catIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        if (categories is not null)
        {
            for (int i = 0; i < categories.Count; i++)
            {
                var c = categories[i];
                if (string.IsNullOrEmpty(c.Key) || catIndex.ContainsKey(c.Key)) continue;
                catIndex[c.Key] = catList.Count;
                catList.Add(c);
            }
        }
        for (int i = 0; i < rawItems.Count; i++)
        {
            string k = string.IsNullOrEmpty(rawItems[i].Category) ? "default" : rawItems[i].Category;
            if (!catIndex.ContainsKey(k))
            {
                catIndex[k] = catList.Count;
                catList.Add(new BeeswarmCategory(k, k));
            }
        }

        // Filter valid visible items
        var visible = new List<(BeeswarmItem Item, double Val, int CatIdx, string RowKey)>(rawItems.Count);
        bool hasGroups = false;
        double minVal = double.PositiveInfinity;
        double maxVal = double.NegativeInfinity;
        double minSize = double.PositiveInfinity;
        double maxSize = double.NegativeInfinity;

        for (int i = 0; i < rawItems.Count; i++)
        {
            var item = rawItems[i];
            string ck = string.IsNullOrEmpty(item.Category) ? "default" : item.Category;
            if (hiddenCategories is not null && hiddenCategories.Contains(ck)) continue;
            double v = item.ValueOf(metricKey);
            if (!double.IsFinite(v)) continue;
            if (scale == BeeswarmScale.Log && v <= 0) continue;

            string? grp = item.GroupOf(groupBy);
            if (!string.IsNullOrEmpty(grp)) hasGroups = true;

            visible.Add((item, v, catIndex[ck], grp ?? string.Empty));
            if (v < minVal) minVal = v;
            if (v > maxVal) maxVal = v;
            if (item.Size is { } sz && double.IsFinite(sz) && sz > 0)
            {
                if (sz < minSize) minSize = sz;
                if (sz > maxSize) maxSize = sz;
            }
        }

        float labelCol = hasGroups ? 86f : 16f;
        float plotLeft = labelCol;
        float plotRight = MathF.Max(plotLeft + 40f, width - 16f);
        float plotTop = 16f;
        float plotBottom = MathF.Max(plotTop + 40f, height - 22f);

        if (visible.Count == 0)
        {
            return new BeeswarmPlacement
            {
                Dots = Array.Empty<BeeswarmDotPlacement>(),
                Rows = Array.Empty<BeeswarmRowPlacement>(),
                Categories = catList.ToArray(),
                Scale = scale,
                DomainMin = 0,
                DomainMax = 100,
                LogMin = 0,
                LogMax = 2,
                PlotLeft = plotLeft,
                PlotRight = plotRight,
                PlotTop = plotTop,
                PlotBottom = plotBottom,
            };
        }

        double domainMin = minVal;
        double domainMax = maxVal;
        double logMin = scale == BeeswarmScale.Log ? Math.Log10(Math.Max(1e-9, minVal)) : 0;
        double logMax = scale == BeeswarmScale.Log ? Math.Log10(Math.Max(1e-9, maxVal)) : 1;

        if (scale == BeeswarmScale.Log)
        {
            double lpad = Math.Max(0.08, (logMax - logMin) * 0.05);
            logMin -= lpad;
            logMax += lpad;
        }
        else
        {
            double pad = Math.Max(1e-3, (domainMax - domainMin) * 0.05);
            domainMin -= pad;
            domainMax += pad;
        }

        float MapX(double v)
        {
            float spanPx = MathF.Max(1f, plotRight - plotLeft);
            if (scale == BeeswarmScale.Log)
            {
                double ls = Math.Max(1e-9, logMax - logMin);
                return plotLeft + (float)((Math.Log10(v) - logMin) / ls) * spanPx;
            }
            double ds = Math.Max(1e-9, domainMax - domainMin);
            return plotLeft + (float)((v - domainMin) / ds) * spanPx;
        }

        // Build rows
        var rowNames = new List<string>();
        var rowMap = new Dictionary<string, int>(StringComparer.Ordinal);
        if (!hasGroups)
        {
            rowNames.Add(string.Empty);
            rowMap[string.Empty] = 0;
        }
        else
        {
            for (int i = 0; i < visible.Count; i++)
            {
                string rk = string.IsNullOrEmpty(visible[i].RowKey) ? "Other" : visible[i].RowKey;
                if (!rowMap.ContainsKey(rk))
                {
                    rowMap[rk] = rowNames.Count;
                    rowNames.Add(rk);
                }
            }
        }

        int rowCount = rowNames.Count;
        float rowGap = rowCount > 1 ? 8f : 0f;
        float rowH = MathF.Max(24f, (plotBottom - plotTop - rowGap * (rowCount - 1)) / rowCount);
        bool hasSize = double.IsFinite(minSize) && double.IsFinite(maxSize) && maxSize > minSize;

        // Sort visible items by value ascending for deterministic greedy closest-to-axis packing
        visible.Sort((a, b) =>
        {
            int cmp = a.Val.CompareTo(b.Val);
            return cmp != 0 ? cmp : string.CompareOrdinal(a.Item.Id, b.Item.Id);
        });

        var dots = new BeeswarmDotPlacement[visible.Count];
        var perRowDots = new List<BeeswarmDotPlacement>[rowCount];
        var perRowValues = new List<double>[rowCount];
        for (int r = 0; r < rowCount; r++)
        {
            perRowDots[r] = new List<BeeswarmDotPlacement>();
            perRowValues[r] = new List<double>();
        }

        for (int i = 0; i < visible.Count; i++)
        {
            var (item, val, cIdx, rawRk) = visible[i];
            int rIdx = hasGroups ? rowMap[string.IsNullOrEmpty(rawRk) ? "Other" : rawRk] : 0;
            float rad = baseRadius;
            if (hasSize && item.Size is { } sz && double.IsFinite(sz) && sz > 0)
            {
                double t = Math.Sqrt((sz - minSize) / Math.Max(1e-9, maxSize - minSize));
                rad = Math.Clamp((float)(baseRadius * 0.72 + t * baseRadius * 0.95), 3f, baseRadius * 1.8f);
            }

            var d = new BeeswarmDotPlacement
            {
                Item = item,
                Value = val,
                X = MapX(val),
                Radius = rad,
                CategoryIndex = cIdx,
                RowIndex = rIdx,
            };
            dots[i] = d;
            perRowDots[rIdx].Add(d);
            perRowValues[rIdx].Add(val);
        }

        // Exact collision-free circle packing per row along Y around centerY
        var rows = new BeeswarmRowPlacement[rowCount];
        for (int r = 0; r < rowCount; r++)
        {
            float rTop = plotTop + r * (rowH + rowGap);
            float rBot = rTop + rowH;
            float centerY = (rTop + rBot) * 0.5f;
            float halfBand = MathF.Max(2f, rowH * 0.5f - baseRadius - 2f);

            var rDots = perRowDots[r];
            var placed = new List<BeeswarmDotPlacement>(rDots.Count);
            float maxAbsOffset = 0f;

            for (int i = 0; i < rDots.Count; i++)
            {
                var cur = rDots[i];
                float bestOffset = 0f;
                if (Collides(cur.X, 0f, cur.Radius, dotGap, placed))
                {
                    float bestAbs = float.PositiveInfinity;
                    for (int j = placed.Count - 1; j >= 0; j--)
                    {
                        var other = placed[j];
                        float dx = cur.X - other.X;
                        float minDist = cur.Radius + other.Radius + dotGap;
                        if (dx > minDist) break; // sorted by X
                        float dySq = minDist * minDist - dx * dx;
                        if (dySq < 0f) continue;
                        float dy = MathF.Sqrt(dySq) + 0.05f;

                        float candUp = other.OffsetY - dy;
                        if (MathF.Abs(candUp) < bestAbs && !Collides(cur.X, candUp, cur.Radius, dotGap, placed))
                        {
                            bestAbs = MathF.Abs(candUp);
                            bestOffset = candUp;
                        }
                        float candDown = other.OffsetY + dy;
                        if (MathF.Abs(candDown) < bestAbs && !Collides(cur.X, candDown, cur.Radius, dotGap, placed))
                        {
                            bestAbs = MathF.Abs(candDown);
                            bestOffset = candDown;
                        }
                    }
                }
                cur.OffsetY = bestOffset;
                if (MathF.Abs(bestOffset) > maxAbsOffset) maxAbsOffset = MathF.Abs(bestOffset);
                placed.Add(cur);
            }

            float compress = maxAbsOffset > halfBand && maxAbsOffset > 1e-3f ? halfBand / maxAbsOffset : 1f;
            for (int i = 0; i < rDots.Count; i++)
            {
                rDots[i].OffsetY *= compress;
                rDots[i].Y = centerY + rDots[i].OffsetY;
            }

            var vals = perRowValues[r];
            double med = vals.Count == 0 ? 0 : vals[vals.Count / 2];
            rows[r] = new BeeswarmRowPlacement(rowNames[r], r, rTop, rBot, centerY, rDots.Count, med);
        }

        return new BeeswarmPlacement
        {
            Dots = dots,
            Rows = rows,
            Categories = catList.ToArray(),
            Scale = scale,
            DomainMin = domainMin,
            DomainMax = domainMax,
            LogMin = logMin,
            LogMax = logMax,
            PlotLeft = plotLeft,
            PlotRight = plotRight,
            PlotTop = plotTop,
            PlotBottom = plotBottom,
        };
    }

    private static bool Collides(float x, float offsetY, float radius, float gap, List<BeeswarmDotPlacement> placed)
    {
        for (int i = placed.Count - 1; i >= 0; i--)
        {
            var o = placed[i];
            float dx = x - o.X;
            float minDist = radius + o.Radius + gap;
            if (dx > minDist) break;
            float dy = offsetY - o.OffsetY;
            if (dx * dx + dy * dy < minDist * minDist - 0.01f)
            {
                return true;
            }
        }
        return false;
    }
}

/// <summary>
/// Arc Pro Beeswarm plot: deterministic collision-free dot distribution supporting linear and log scales,
/// optional grouping rows, area size encoding, interactive drag-brushing, category legend toggles,
/// and hover/click inspection.
/// </summary>
public sealed partial class Beeswarm : Component
{
    private readonly State<string?> _hoveredId = new((string?)null);
    private readonly State<string?> _activeId = new((string?)null);
    private readonly State<HashSet<string>> _hiddenCategories = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<BeeswarmRange?> _brush = new((BeeswarmRange?)null);
    private readonly Ref<Element> _surfaceRef = new();

    private bool _isBrushing;
    private double _brushAnchorVal;

    public string? Title { get; set; }
    public string? Description { get; set; }
    public IReadOnlyList<BeeswarmItem> Items { get; set; } = Array.Empty<BeeswarmItem>();
    public IReadOnlyList<BeeswarmCategory>? Categories { get; set; }
    public BeeswarmMetric? Metric { get; set; }
    public BeeswarmScale Scale { get; set; } = BeeswarmScale.Linear;
    public string? GroupBy { get; set; }
    public float DotRadius { get; set; } = 5f;
    public float Width { get; set; } = 520f;
    public float Height { get; set; } = 240f;
    public bool ShowMedian { get; set; } = true;
    public bool ShowLegend { get; set; } = true;
    public Func<double, string>? FormatValue { get; set; }
    public Action<BeeswarmItem?>? OnItemInvoked { get; set; }
    public Action<BeeswarmRange?, IReadOnlyList<BeeswarmItem>>? OnBrushChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        float width = MathF.Max(220f, Width);
        float height = MathF.Max(140f, Height);
        var scale = Metric?.Scale ?? Scale;
        string? metricKey = Metric?.Key;
        var hidden = _hiddenCategories.Value;

        var placement = BeeswarmLayout.Arrange(
            Items, Categories, hidden, width, height, metricKey, scale, GroupBy, Math.Clamp(DotRadius, 2.5f, 12f));

        string? hoveredId = _hoveredId.Value;
        string? activeId = _activeId.Value;
        string? focusId = hoveredId ?? activeId;
        var brush = _brush.Value;
        bool showMedian = ShowMedian;

        var surface = new PaintSurface((dc, bounds) => DrawBeeswarm(
            dc, bounds, placement, tokens, focusId, brush, showMedian))
        {
            Ref = _surfaceRef,
            Width = width,
            Height = height,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = "block cursor-crosshair",
            OnPointerMove = e => OnSurfaceMove(e, placement),
            OnPointerDown = e => OnSurfaceDown(e, placement),
            OnPointerUp = _ => _isBrushing = false,
            OnPointerLeave = _ => { _hoveredId.Value = null; _isBrushing = false; },
        };

        string Fmt(double v)
        {
            if (Metric?.ValueFormatter is not null) return Metric.ValueFormatter(v);
            if (FormatValue is not null) return FormatValue(v);
            string s = v.ToString("0.##", CultureInfo.CurrentCulture);
            return string.IsNullOrEmpty(Metric?.Unit) ? s : $"{s} {Metric.Unit}";
        }

        // Row label overlay
        var rowOverlay = new Div { Class = "pointer-events-none absolute inset-0" };
        if (placement.Rows.Length > 1 || (placement.Rows.Length == 1 && !string.IsNullOrEmpty(placement.Rows[0].Label)))
        {
            for (int r = 0; r < placement.Rows.Length; r++)
            {
                var row = placement.Rows[r];
                rowOverlay.Children.Add(new UIText(row.Label)
                {
                    Class = "absolute left-0 text-right text-xs text-secondary font-medium truncate",
                    Style = string.Format(CultureInfo.InvariantCulture, "top: {0:0.##}px; width: {1:0.##}px;", row.CenterY - 8f, placement.PlotLeft - 10f),
                });
            }
        }

        // Tooltip
        Node? tipContent = null;
        double tipX = width * 0.5;
        double tipY = 8.0;
        if (focusId is not null)
        {
            for (int i = 0; i < placement.Dots.Length; i++)
            {
                var dot = placement.Dots[i];
                if (!string.Equals(dot.Item.Id, focusId, StringComparison.Ordinal)) continue;
                var cat = placement.Categories[dot.CategoryIndex];
                var c = AdvChartParts.SeriesColor(tokens, dot.CategoryIndex, cat.Color);
                tipX = Math.Clamp(dot.X, 76.0, Math.Max(76.0, width - 76.0));
                tipY = Math.Max(4.0, dot.Y - dot.Radius - 42.0);
                tipContent = new Div
                {
                    Class = "flex flex-col gap-0.5 text-xs whitespace-nowrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + AdvChartParts.CssColor(c) + ";" },
                                new UIText(dot.Item.Label) { Class = "font-semibold text-foreground" },
                            ],
                        },
                        new UIText($"{cat.Label} · {Fmt(dot.Value)}") { Class = "text-[11px] text-secondary tabular-nums" },
                    ],
                };
                break;
            }
        }

        var children = new NodeList(4);
        var header = new Div { Class = "flex items-center justify-between gap-3 mb-2" };
        var titleBlock = new Div { Class = "flex flex-col gap-0.5" };
        if (!string.IsNullOrEmpty(Title)) titleBlock.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
        if (!string.IsNullOrEmpty(Description)) titleBlock.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
        header.Children.Add(titleBlock);

        if (brush.HasValue)
        {
            int selectedCount = 0;
            for (int i = 0; i < placement.Dots.Length; i++)
            {
                if (brush.Value.Contains(placement.Dots[i].Value)) selectedCount++;
            }
            var clearBtn = new UIButton
            {
                Class = "rounded-control border border-border bg-surface-muted/70 px-2 py-0.5 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => ClearBrush(),
                Children = [new UIText($"Clear brush ({selectedCount})")],
            };
            clearBtn.Attributes["type"] = "button";
            header.Children.Add(clearBtn);
        }
        if (titleBlock.Children.Count > 0 || brush.HasValue)
        {
            children.Add(header);
        }

        children.Add(new Div
        {
            Class = "relative",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Children =
            [
                surface,
                rowOverlay,
                new ArcChartTooltip
                {
                    Open = tipContent is not null,
                    TargetX = tipX,
                    TargetY = tipY,
                    CenterX = true,
                    CenterY = false,
                    Content = tipContent,
                },
            ],
        });

        // X-axis tick labels
        double midVal = scale == BeeswarmScale.Log
            ? Math.Pow(10.0, (placement.LogMin + placement.LogMax) * 0.5)
            : (placement.DomainMin + placement.DomainMax) * 0.5;
        double minTick = scale == BeeswarmScale.Log ? Math.Pow(10.0, placement.LogMin) : placement.DomainMin;
        double maxTick = scale == BeeswarmScale.Log ? Math.Pow(10.0, placement.LogMax) : placement.DomainMax;
        children.Add(new Div
        {
            Class = "flex items-center justify-between mt-1 text-[11px] text-muted tabular-nums",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; padding-left: {1:0.##}px; padding-right: 16px;", width, placement.PlotLeft),
            Children = [new UIText(Fmt(minTick)), new UIText(Fmt(midVal)), new UIText(Fmt(maxTick))],
        });

        if (ShowLegend && placement.Categories.Length > 0)
        {
            var legend = new Div { Class = "flex flex-wrap items-center gap-2 mt-3 pt-2.5 border-t border-border-subtle" };
            for (int ci = 0; ci < placement.Categories.Length; ci++)
            {
                var cat = placement.Categories[ci];
                string key = cat.Key;
                bool isHidden = hidden.Contains(key);
                var c = AdvChartParts.SeriesColor(tokens, ci, cat.Color);
                var pill = new UIButton
                {
                    Class = AdvChartParts.Cn(
                        "inline-flex items-center gap-1.5 rounded-pill border px-2.5 py-1 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        isHidden
                            ? "border-border-subtle bg-transparent text-muted opacity-55"
                            : "border-border bg-surface-muted/70 text-foreground hover:bg-surface-muted"),
                    OnClick = _ => ToggleCategory(key),
                    Children =
                    [
                        new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + AdvChartParts.CssColor(c) + ";" },
                        new UIText(cat.Label) { Class = "truncate" },
                    ],
                };
                pill.Attributes["type"] = "button";
                pill.Attributes["aria-pressed"] = isHidden ? "false" : "true";
                legend.Children.Add(pill);
            }
            children.Add(legend);
        }

        return AdvChartParts.Style(
            new Div { Children = children },
            "arc-beeswarm",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void ToggleCategory(string key)
    {
        var next = new HashSet<string>(_hiddenCategories.Peek(), StringComparer.Ordinal);
        if (!next.Add(key)) next.Remove(key);
        _hiddenCategories.Value = next;
    }

    private void ClearBrush()
    {
        _brush.Value = null;
        OnBrushChanged?.Invoke(null, Array.Empty<BeeswarmItem>());
    }

    private (float X, float Y, bool Ok) LocalPoint(PointerEvent e)
    {
        if (_surfaceRef.Current is not { } el) return (0, 0, false);
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        return (e.Position.X - rect.Left, e.Position.Y - rect.Top, true);
    }

    private static BeeswarmDotPlacement? HitDot(float lx, float ly, BeeswarmPlacement placement)
    {
        BeeswarmDotPlacement? best = null;
        float bestDistSq = float.PositiveInfinity;
        for (int i = 0; i < placement.Dots.Length; i++)
        {
            var d = placement.Dots[i];
            float dx = lx - d.X;
            float dy = ly - d.Y;
            float distSq = dx * dx + dy * dy;
            float hitR = d.Radius + 5f;
            if (distSq <= hitR * hitR && distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = d;
            }
        }
        return best;
    }

    private void OnSurfaceMove(PointerEvent e, BeeswarmPlacement placement)
    {
        var (lx, ly, ok) = LocalPoint(e);
        if (!ok) return;
        if (_isBrushing)
        {
            double curVal = placement.XToValue(lx);
            var range = new BeeswarmRange(_brushAnchorVal, curVal);
            _brush.Value = range;
            var selected = placement.Dots.Where(d => range.Contains(d.Value)).Select(d => d.Item).ToArray();
            OnBrushChanged?.Invoke(range, selected);
            return;
        }
        var hit = HitDot(lx, ly, placement);
        _hoveredId.Value = hit?.Item.Id;
    }

    private void OnSurfaceDown(PointerEvent e, BeeswarmPlacement placement)
    {
        var (lx, ly, ok) = LocalPoint(e);
        if (!ok) return;
        var hit = HitDot(lx, ly, placement);
        if (hit is not null)
        {
            bool same = string.Equals(_activeId.Peek(), hit.Item.Id, StringComparison.Ordinal);
            _activeId.Value = same ? null : hit.Item.Id;
            OnItemInvoked?.Invoke(same ? null : hit.Item);
            return;
        }
        if (lx >= placement.PlotLeft && lx <= placement.PlotRight)
        {
            _isBrushing = true;
            _brushAnchorVal = placement.XToValue(lx);
        }
    }

    private static void DrawBeeswarm(
        DrawingContext dc,
        Rect bounds,
        BeeswarmPlacement placement,
        ArcDesignTokens tokens,
        string? focusId,
        BeeswarmRange? brush,
        bool showMedian)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        float ox = bounds.Left;
        float oy = bounds.Top;
        var axisStroke = new Stroke(1f);

        // Horizontal row center guides & median ticks
        for (int r = 0; r < placement.Rows.Length; r++)
        {
            var row = placement.Rows[r];
            float cy = oy + row.CenterY;
            dc.DrawLine(new Point(ox + placement.PlotLeft, cy), new Point(ox + placement.PlotRight, cy), tokens.BorderSubtle, axisStroke);
            if (showMedian && row.Count > 0)
            {
                float mx = ox + placement.ValueToX(row.Median);
                dc.DrawLine(new Point(mx, oy + row.Top + 4f), new Point(mx, oy + row.Bottom - 4f), AdvChartParts.WithAlpha(tokens.Foreground, 0.35f), new Stroke(1.25f));
            }
        }

        // Bottom axis line
        dc.DrawLine(
            new Point(ox + placement.PlotLeft, oy + placement.PlotBottom),
            new Point(ox + placement.PlotRight, oy + placement.PlotBottom),
            tokens.Border,
            axisStroke);

        // Brushed interval highlight
        if (brush.HasValue)
        {
            float bx0 = ox + placement.ValueToX(brush.Value.Start);
            float bx1 = ox + placement.ValueToX(brush.Value.End);
            float bl = MathF.Min(bx0, bx1);
            float bw = MathF.Max(2f, MathF.Abs(bx1 - bx0));
            var bRect = new Rect(bl, oy + placement.PlotTop, bw, placement.PlotBottom - placement.PlotTop);
            dc.FillRect(bRect, AdvChartParts.WithAlpha(tokens.Accent, 0.12f));
            dc.StrokeRect(bRect, AdvChartParts.WithAlpha(tokens.Accent, 0.55f), new Stroke(1f));
        }

        // Dots
        for (int i = 0; i < placement.Dots.Length; i++)
        {
            var dot = placement.Dots[i];
            var cat = placement.Categories[dot.CategoryIndex];
            Color baseColor = AdvChartParts.SeriesColor(tokens, dot.CategoryIndex, cat.Color);
            bool isFocused = focusId is not null && string.Equals(dot.Item.Id, focusId, StringComparison.Ordinal);
            bool outOfBrush = brush.HasValue && !brush.Value.Contains(dot.Value);
            bool dimmed = outOfBrush || (focusId is not null && !isFocused);

            var center = new Point(ox + dot.X, oy + dot.Y);
            if (isFocused)
            {
                dc.FillCircle(center, dot.Radius + 3.5f, AdvChartParts.WithAlpha(baseColor, 0.25f));
                dc.FillCircle(center, dot.Radius + 1.5f, tokens.Surface);
            }
            dc.FillCircle(center, dot.Radius, dimmed ? AdvChartParts.WithAlpha(baseColor, 0.24f) : baseColor);
        }
    }
}
