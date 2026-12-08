using System;
using System.Collections.Generic;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Numeric scale used along the horizontal axis of a <see cref="Beeswarm"/> chart.</summary>
public enum BeeswarmScale
{
    /// <summary>Linear spacing proportional to raw metric values.</summary>
    Linear,

    /// <summary>Base-10 logarithmic spacing for positive values spanning orders of magnitude.</summary>
    Log,
}

/// <summary>A selected horizontal value interval on a <see cref="Beeswarm"/> plot, in the active metric's units.</summary>
public readonly record struct BeeswarmRange
{
    /// <summary>Creates a range, normalizing <paramref name="start"/> and <paramref name="end"/> so <see cref="Start"/> is not greater than <see cref="End"/>.</summary>
    public BeeswarmRange(double start, double end)
    {
        if (start <= end)
        {
            Start = start;
            End = end;
        }
        else
        {
            Start = end;
            End = start;
        }
    }

    /// <summary>Lower inclusive bound of the brushed range in metric units.</summary>
    public double Start { get; }

    /// <summary>Upper inclusive bound of the brushed range in metric units.</summary>
    public double End { get; }

    /// <summary>Width of the range (<c>End - Start</c>).</summary>
    public double Span => End - Start;

    /// <summary>Returns true when <paramref name="value"/> lies within [<see cref="Start"/>, <see cref="End"/>].</summary>
    public bool Contains(double value) => double.IsFinite(value) && value >= Start && value <= End;
}

/// <summary>One measure that a <see cref="Beeswarm"/> chart can display along its x axis.</summary>
public sealed record BeeswarmMetric(
    string Key,
    string Label,
    BeeswarmScale Scale = BeeswarmScale.Linear,
    string? Unit = null,
    Func<double, string>? ValueFormatter = null)
{
    /// <summary>Optional custom formatter for x-axis tick labels; falls back to <see cref="ValueFormatter"/> or compact/grouped numbers.</summary>
    public Func<double, string>? TickFormatter { get; init; }

    /// <summary>Official Arc overload accepting value and tick formatters directly.</summary>
    public BeeswarmMetric(
        string key,
        string label,
        BeeswarmScale scale,
        Func<double, string> valueFormatter,
        Func<double, string>? tickFormatter = null,
        string? unit = null)
        : this(key, label, scale, unit, valueFormatter)
    {
        TickFormatter = tickFormatter;
    }

    /// <summary>Allows assigning a metric key string directly to <see cref="Beeswarm.Metric"/>.</summary>
    public static implicit operator BeeswarmMetric?(string? key)
        => key is null ? null : new BeeswarmMetric(key, key);
}

/// <summary>One category of a <see cref="Beeswarm"/> chart defining legend toggle and dot color.</summary>
public sealed record BeeswarmCategory(string Key, string Label, Color? Color = null);

/// <summary>One datum plotted as a single non-overlapping dot in a <see cref="Beeswarm"/> chart.</summary>
public sealed class BeeswarmItem
{
    /// <summary>Creates an empty item.</summary>
    public BeeswarmItem() { }

    /// <summary>Creates a single-metric item with an optional row group and size encoding.</summary>
    public BeeswarmItem(string id, string label, string category, double value, string? group = null, double? size = null)
    {
        Id = id;
        Label = label;
        Category = category;
        Value = value;
        Group = group;
        Size = size;
    }

    /// <summary>Creates a multi-metric item with named measure values, optional row groups, and optional size encoding.</summary>
    public BeeswarmItem(
        string id,
        string label,
        string category,
        IEnumerable<KeyValuePair<string, double>> values,
        IEnumerable<KeyValuePair<string, string>>? groups = null,
        double? size = null)
    {
        Id = id;
        Label = label;
        Category = category;
        Size = size;
        if (values is not null)
        {
            foreach (var (k, v) in values)
            {
                Values[k] = v;
            }
        }
        if (groups is not null)
        {
            foreach (var (k, v) in groups)
            {
                Groups[k] = v;
            }
        }
    }

    /// <summary>Stable identity so dots flow along springs when the metric, grouping, or data change.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Display name shown in the tooltip and announced to assistive technology.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Category key matching <see cref="BeeswarmCategory.Key"/>.</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>Direct measure value used when <see cref="Beeswarm.Metric"/> is not specified or absent from <see cref="Values"/>.</summary>
    public double Value { get; set; } = double.NaN;

    /// <summary>Optional positive value encoding dot area; when present on any visible item, dot radii scale without overlap.</summary>
    public double? Size { get; set; }

    /// <summary>Direct row group name used when <see cref="Beeswarm.GroupBy"/> is null.</summary>
    public string? Group { get; set; }

    /// <summary>Measure values keyed by <see cref="BeeswarmMetric.Key"/>.</summary>
    public IDictionary<string, double> Values { get; set; } = new Dictionary<string, double>(StringComparer.Ordinal);

    /// <summary>Row-grouping attributes keyed by <see cref="Beeswarm.GroupBy"/>.</summary>
    public IDictionary<string, string> Groups { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Returns the value for <paramref name="metricKey"/>, falling back to <see cref="Value"/> when appropriate.</summary>
    public double ValueOf(string? metricKey)
        => !string.IsNullOrEmpty(metricKey) && Values.TryGetValue(metricKey, out double v) ? v : Value;

    /// <summary>Returns the group value for <paramref name="groupBy"/>, falling back to <see cref="Group"/> when appropriate.</summary>
    public string? GroupOf(string? groupBy)
        => !string.IsNullOrEmpty(groupBy) && Groups.TryGetValue(groupBy, out string? g) ? g : Group;
}

/// <summary>Resolved category metadata kept in declaration order so colors never depend on rank or visibility.</summary>
public sealed class BeeswarmResolvedCategory
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public required Color? FixedColor { get; init; }
    public required int PaletteIndex { get; init; }
    public int TotalCount { get; set; }
    public int VisibleCount { get; set; }
    public bool IsHidden { get; set; }
}

/// <summary>One collision-free placed dot produced by <see cref="BeeswarmLayout"/>.</summary>
public sealed class BeeswarmDotPlacement
{
    public string StableKey { get; init; } = string.Empty;
    public required BeeswarmItem Item { get; init; }
    public required double Value { get; init; }
    public required float X { get; init; }
    public float Y { get; set; }
    public float OffsetY { get; set; }
    public float Radius { get; set; }
    public required int CategoryIndex { get; init; }
    public required int RowIndex { get; init; }
    public int OrderIndex { get; set; }
}

/// <summary>One horizontal band of dots in a <see cref="BeeswarmPlacement"/>.</summary>
public sealed record BeeswarmRowPlacement(
    string Label,
    int Index,
    float Top,
    float Bottom,
    float CenterY,
    int Count,
    double Median)
{
    public string Key { get; init; } = Label;
    public double Mean { get; init; } = double.NaN;
    public int[] DotIndices { get; init; } = Array.Empty<int>();
}

/// <summary>One x-axis tick mark and its mapped horizontal pixel coordinate.</summary>
public readonly record struct BeeswarmTick(double Value, float X);

/// <summary>Summary statistics for a set of beeswarm items.</summary>
public readonly record struct BeeswarmStats(int Count, double Sum, double Mean, double Median, double Min, double Max)
{
    public static readonly BeeswarmStats Empty = new(0, 0, double.NaN, double.NaN, double.NaN, double.NaN);
}

/// <summary>Inputs to <see cref="BeeswarmLayout.Arrange(IReadOnlyList{BeeswarmItem}?, IReadOnlyList{BeeswarmCategory}?, IReadOnlySet{string}?, in BeeswarmLayoutOptions)"/>.</summary>
public readonly record struct BeeswarmLayoutOptions(
    double Width,
    double PlotTop,
    double PlotHeight,
    double MaxDotRadius,
    double MinDotRadius,
    double DotGap,
    double RowGap,
    double RowLabelWidth,
    bool CompactRowHeaders,
    string? MetricKey,
    BeeswarmScale Scale,
    string? GroupBy,
    IDictionary<string, IReadOnlyList<string>>? GroupOrder);

/// <summary>Complete deterministic placement produced by <see cref="BeeswarmLayout.Arrange"/>.</summary>
public sealed class BeeswarmPlacement
{
    public required BeeswarmDotPlacement[] Dots { get; init; }
    public required BeeswarmRowPlacement[] Rows { get; init; }
    public required BeeswarmCategory[] Categories { get; init; }
    public BeeswarmResolvedCategory[] ResolvedCategories { get; init; } = Array.Empty<BeeswarmResolvedCategory>();
    public BeeswarmTick[] Ticks { get; init; } = Array.Empty<BeeswarmTick>();
    public required BeeswarmScale Scale { get; init; }
    public required double DomainMin { get; init; }
    public required double DomainMax { get; init; }
    public required double LogMin { get; init; }
    public required double LogMax { get; init; }
    public required float PlotLeft { get; init; }
    public required float PlotRight { get; init; }
    public required float PlotTop { get; init; }
    public required float PlotBottom { get; init; }
    public float RowLabelWidth { get; init; }
    public bool CompactRowHeaders { get; init; }
    public float BaseRadius { get; init; } = 5f;
    public float EffectiveGap { get; init; } = 1.5f;
    public bool HasSizeEncoding { get; init; }
    public BeeswarmStats Stats { get; init; } = BeeswarmStats.Empty;
    public bool IsGrouped { get; init; }

    public bool IsEmpty => Dots.Length == 0;

    /// <summary>Maps a value in active metric units onto the horizontal pixel range [<see cref="PlotLeft"/>, <see cref="PlotRight"/>].</summary>
    public float ValueToX(double value)
    {
        double spanPx = PlotRight - PlotLeft;
        if (spanPx <= 0 || !double.IsFinite(value))
        {
            return PlotLeft;
        }
        if (Scale == BeeswarmScale.Log)
        {
            if (value <= 0)
            {
                return PlotLeft;
            }
            double logSpan = LogMax - LogMin;
            if (Math.Abs(logSpan) < 1e-12)
            {
                return (float)(PlotLeft + spanPx * 0.5);
            }
            double t = (Math.Log10(value) - LogMin) / logSpan;
            return (float)(PlotLeft + t * spanPx);
        }
        double span = DomainMax - DomainMin;
        if (Math.Abs(span) < 1e-12)
        {
            return (float)(PlotLeft + spanPx * 0.5);
        }
        return (float)(PlotLeft + (value - DomainMin) / span * spanPx);
    }

    /// <summary>Inverts a horizontal pixel coordinate back into active metric units.</summary>
    public double XToValue(float x)
    {
        double spanPx = PlotRight - PlotLeft;
        double t = spanPx > 1e-9 ? Math.Clamp((x - PlotLeft) / spanPx, 0.0, 1.0) : 0.0;
        if (Scale == BeeswarmScale.Log)
        {
            return Math.Pow(10.0, LogMin + t * (LogMax - LogMin));
        }
        return DomainMin + t * (DomainMax - DomainMin);
    }

    /// <summary>Computes summary statistics for visible dots inside <paramref name="range"/>, or all visible dots when null.</summary>
    public BeeswarmStats ComputeStats(BeeswarmRange? range)
    {
        if (range is null)
        {
            return Stats;
        }
        if (Dots.Length == 0)
        {
            return BeeswarmStats.Empty;
        }
        var r = range.Value;
        int first = -1;
        int last = -1;
        double sum = 0.0;
        for (int i = 0; i < Dots.Length; i++)
        {
            double v = Dots[i].Value;
            if (v >= r.Start && v <= r.End)
            {
                if (first < 0)
                {
                    first = i;
                }
                last = i;
                sum += v;
            }
        }
        if (first < 0)
        {
            return BeeswarmStats.Empty;
        }
        int count = last - first + 1;
        int mid = first + count / 2;
        double median = (count & 1) == 1 ? Dots[mid].Value : (Dots[mid - 1].Value + Dots[mid].Value) * 0.5;
        return new BeeswarmStats(count, sum, sum / count, median, Dots[first].Value, Dots[last].Value);
    }

    /// <summary>Returns visible items falling inside <paramref name="range"/> in ascending value order.</summary>
    public List<BeeswarmItem> ItemsInRange(BeeswarmRange? range)
    {
        var result = new List<BeeswarmItem>();
        if (range is not { } r || Dots.Length == 0)
        {
            return result;
        }
        for (int i = 0; i < Dots.Length; i++)
        {
            var dot = Dots[i];
            if (dot.Value >= r.Start && dot.Value <= r.End)
            {
                result.Add(dot.Item);
            }
        }
        return result;
    }

    /// <summary>Returns all visible items in ascending value order.</summary>
    public List<BeeswarmItem> AllVisibleItems()
    {
        var result = new List<BeeswarmItem>(Dots.Length);
        for (int i = 0; i < Dots.Length; i++)
        {
            result.Add(Dots[i].Item);
        }
        return result;
    }
}

/// <summary>Payload for range brush selection changes.</summary>
public sealed class BeeswarmBrushChangedEventArgs : EventArgs
{
    public BeeswarmBrushChangedEventArgs(BeeswarmRange? range, IReadOnlyList<BeeswarmItem> selectedItems)
    {
        Range = range;
        SelectedItems = selectedItems;
    }

    public BeeswarmRange? Range { get; }
    public IReadOnlyList<BeeswarmItem> SelectedItems { get; }
}

/// <summary>Payload for category visibility toggles.</summary>
public sealed class BeeswarmHiddenCategoriesChangedEventArgs : EventArgs
{
    public BeeswarmHiddenCategoriesChangedEventArgs(IReadOnlyList<string> hiddenCategories)
    {
        HiddenCategories = hiddenCategories;
    }

    public IReadOnlyList<string> HiddenCategories { get; }
}

/// <summary>Payload for active or invoked dot events.</summary>
public sealed class BeeswarmItemEventArgs : EventArgs
{
    public BeeswarmItemEventArgs(BeeswarmItem? item, double value, string? category, string? row)
    {
        Item = item;
        Value = value;
        Category = category;
        Row = row;
    }

    public BeeswarmItem? Item { get; }
    public double Value { get; }
    public string? Category { get; }
    public string? Row { get; }
}
