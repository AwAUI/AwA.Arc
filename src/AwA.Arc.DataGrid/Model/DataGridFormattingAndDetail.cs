using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Svg;
using AwAUI.UI;

namespace AwA.Arc.DataGrid;

/// <summary>Condition matching kind for conditional formatting rules.</summary>
public enum DataGridConditionalRuleType
{
    Value = 0,
    Expression = 1,
    Text = 2,
    Date = 3,
    Duplicate = 4,
    TopN = 5,
    Custom = 6,
}

/// <summary>Visual renderer type for conditional formatting rules.</summary>
public enum DataGridConditionalVisualType
{
    Style = 0,
    DataBar = 1,
    ColorScale = 2,
    IconSet = 3,
}

/// <summary>Built-in icon set presets for conditional formatting.</summary>
public enum DataGridConditionalIconSet
{
    Arrows = 0,
    TrafficLights = 1,
    Trend = 2,
    Checks = 3,
}

/// <summary>Declarative conditional formatting rule supporting style highlights, data bars, color scales, and icon sets.</summary>
public sealed class DataGridConditionalFormatRule
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N")[..8];

    public string Name { get; init; } = string.Empty;

    /// <summary>Target column key; empty or null applies when <see cref="RowLevel"/> is true or across matching cells.</summary>
    public string ColumnKey { get; init; } = string.Empty;

    public DataGridConditionalRuleType RuleType { get; init; } = DataGridConditionalRuleType.Value;

    public DataGridConditionalVisualType VisualType { get; init; } = DataGridConditionalVisualType.Style;

    /// <summary>Evaluation priority (lower numbers take precedence).</summary>
    public int Priority { get; init; } = 10;

    public bool Enabled { get; set; } = true;

    public DataGridFilterOperator Operator { get; init; } = DataGridFilterOperator.GreaterThan;

    public string? Value { get; init; }

    public string? ValueTo { get; init; }

    public string? Expression { get; init; }

    public string? TextPattern { get; init; }

    public int TopNCount { get; init; } = 5;

    public bool TopNIsPercent { get; init; }

    public bool TopNBottom { get; init; }

    public Func<object?, DataGridRow, bool>? Predicate { get; init; }

    /// <summary>When true, applies style formatting across the whole row.</summary>
    public bool RowLevel { get; init; }

    // Style options
    public string? BackgroundCss { get; init; }

    public string? ForegroundCss { get; init; }

    public string? FontWeight { get; init; }

    public string? BorderCss { get; init; }

    // DataBar options
    public string BarColorCss { get; init; } = "var(--arc-accent-subtle)";

    public decimal? BarMin { get; init; }

    public decimal? BarMax { get; init; }

    public bool ShowValue { get; init; } = true;

    // ColorScale options (hex RGB for deterministic interpolation)
    public string ScaleLowHex { get; init; } = "#FEE2E2";

    public string ScaleMidHex { get; init; } = "#FEF3C7";

    public string ScaleHighHex { get; init; } = "#DCFCE7";

    // IconSet options
    public DataGridConditionalIconSet IconSet { get; init; } = DataGridConditionalIconSet.Arrows;

    public decimal? LowThreshold { get; init; }

    public decimal? HighThreshold { get; init; }
}

/// <summary>Computed conditional formatting outcome for one cell.</summary>
public readonly record struct DataGridConditionalCellResult(
    string? InlineStyle,
    double? DataBarFraction,
    string? DataBarColorCss,
    bool HideValue,
    DataGridConditionalIconSet? IconSet,
    int IconLevel);

/// <summary>
/// Precomputes column statistics (min/max/duplicates/top-N) and evaluates conditional formatting rules
/// in priority order for fast O(1)/O(R) per-cell lookup during rendering.
/// </summary>
public sealed class DataGridConditionalFormatEngine
{
    private readonly DataGridConditionalFormatRule[] _orderedRules;
    private readonly Dictionary<string, ColumnStats> _statsByCol;
    private readonly CultureInfo _culture;

    private sealed class ColumnStats
    {
        public decimal Min;
        public decimal Max;
        public bool HasNumbers;
        public HashSet<string> Duplicates = new(StringComparer.OrdinalIgnoreCase);
        public List<decimal> SortedNumbers = [];
    }

    public DataGridConditionalFormatEngine(
        IEnumerable<DataGridConditionalFormatRule>? rules,
        DataGridStore store,
        int[] filteredIndices,
        CultureInfo? culture = null)
    {
        _culture = culture ?? CultureInfo.InvariantCulture;
        _orderedRules = rules is null
            ? Array.Empty<DataGridConditionalFormatRule>()
            : rules.Where(static r => r is not null && r.Enabled)
                   .OrderBy(static r => r.Priority)
                   .ToArray();

        _statsByCol = new Dictionary<string, ColumnStats>(StringComparer.Ordinal);
        if (_orderedRules.Length == 0)
        {
            return;
        }

        var neededCols = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < _orderedRules.Length; i++)
        {
            DataGridConditionalFormatRule rule = _orderedRules[i];
            if (!string.IsNullOrEmpty(rule.ColumnKey) &&
                (rule.RuleType is DataGridConditionalRuleType.Duplicate or DataGridConditionalRuleType.TopN ||
                 rule.VisualType is DataGridConditionalVisualType.DataBar or DataGridConditionalVisualType.ColorScale or DataGridConditionalVisualType.IconSet))
            {
                neededCols.Add(rule.ColumnKey);
            }
        }

        foreach (string colKey in neededCols)
        {
            int colIdx = store.IndexOfColumn(colKey);
            if (colIdx < 0) continue;
            object?[] values = store.GetNormalizedColumn(colIdx);
            var stats = new ColumnStats();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int r = 0; r < filteredIndices.Length; r++)
            {
                object? val = values[filteredIndices[r]];
                if (!DataGridSorting.IsEmpty(val))
                {
                    string key = DataGridSorting.TextOf(val);
                    if (!seen.Add(key))
                    {
                        stats.Duplicates.Add(key);
                    }
                }
                if (val is decimal d || DataGridValueParser.TryToDecimal(val, out d))
                {
                    stats.SortedNumbers.Add(d);
                    if (!stats.HasNumbers)
                    {
                        stats.Min = d;
                        stats.Max = d;
                        stats.HasNumbers = true;
                    }
                    else
                    {
                        if (d < stats.Min) stats.Min = d;
                        if (d > stats.Max) stats.Max = d;
                    }
                }
            }
            stats.SortedNumbers.Sort();
            _statsByCol[colKey] = stats;
        }
    }

    public bool HasActiveRules => _orderedRules.Length > 0;

    /// <summary>Evaluates all matching rules for a cell in priority order.</summary>
    public DataGridConditionalCellResult EvaluateCell(DataGridColumn column, DataGridRow row, object? normalizedValue)
    {
        if (_orderedRules.Length == 0)
        {
            return default;
        }

        string? bg = null;
        string? fg = null;
        string? weight = null;
        string? border = null;
        double? barFraction = null;
        string? barColor = null;
        bool hideValue = false;
        DataGridConditionalIconSet? iconSet = null;
        int iconLevel = 0;

        for (int i = 0; i < _orderedRules.Length; i++)
        {
            DataGridConditionalFormatRule rule = _orderedRules[i];
            if (!rule.Enabled) continue;
            if (!string.IsNullOrEmpty(rule.ColumnKey) && !string.Equals(rule.ColumnKey, column.Key, StringComparison.Ordinal))
            {
                continue;
            }

            if (rule.VisualType == DataGridConditionalVisualType.DataBar)
            {
                if (!barFraction.HasValue && TryGetNormalizedFraction(rule, column.Key, normalizedValue, out double frac))
                {
                    barFraction = frac;
                    barColor = rule.BarColorCss;
                    if (!rule.ShowValue) hideValue = true;
                }
                continue;
            }

            if (rule.VisualType == DataGridConditionalVisualType.ColorScale)
            {
                if (bg is null && TryGetNormalizedFraction(rule, column.Key, normalizedValue, out double frac))
                {
                    bg = InterpolateThreeColorHex(rule.ScaleLowHex, rule.ScaleMidHex, rule.ScaleHighHex, frac);
                }
                continue;
            }

            if (rule.VisualType == DataGridConditionalVisualType.IconSet)
            {
                if (!iconSet.HasValue && TryGetIconLevel(rule, column.Key, normalizedValue, out int level))
                {
                    iconSet = rule.IconSet;
                    iconLevel = level;
                }
                continue;
            }

            if (MatchesRule(rule, column, row, normalizedValue))
            {
                bg ??= rule.BackgroundCss;
                fg ??= rule.ForegroundCss;
                weight ??= rule.FontWeight;
                border ??= rule.BorderCss;
            }
        }

        string? inline = null;
        if (bg is not null || fg is not null || weight is not null || border is not null)
        {
            var sb = new StringBuilder();
            if (bg is not null) sb.Append("background-color: ").Append(bg).Append("; ");
            if (fg is not null) sb.Append("color: ").Append(fg).Append("; ");
            if (weight is not null) sb.Append("font-weight: ").Append(weight).Append("; ");
            if (border is not null) sb.Append("box-shadow: inset 0 0 0 1px ").Append(border).Append("; ");
            inline = sb.ToString();
        }

        return new DataGridConditionalCellResult(inline, barFraction, barColor, hideValue, iconSet, iconLevel);
    }

    /// <summary>Evaluates row-level conditional formatting style overrides.</summary>
    public string? EvaluateRowStyle(DataGridStore store, DataGridRow row)
    {
        if (_orderedRules.Length == 0) return null;
        string? bg = null;
        string? fg = null;
        string? weight = null;

        for (int i = 0; i < _orderedRules.Length; i++)
        {
            DataGridConditionalFormatRule rule = _orderedRules[i];
            if (!rule.Enabled || !rule.RowLevel || rule.VisualType != DataGridConditionalVisualType.Style) continue;

            DataGridColumn? col = !string.IsNullOrEmpty(rule.ColumnKey) ? store.GetColumn(rule.ColumnKey) : null;
            object? val = col is not null ? store.GetValue(row.Id, col.Key) : null;
            if (col is not null && MatchesRule(rule, col, row, val))
            {
                bg ??= rule.BackgroundCss;
                fg ??= rule.ForegroundCss;
                weight ??= rule.FontWeight;
            }
            else if (col is null && rule.Predicate is { } pred && pred(null, row))
            {
                bg ??= rule.BackgroundCss;
                fg ??= rule.ForegroundCss;
                weight ??= rule.FontWeight;
            }
        }

        if (bg is null && fg is null && weight is null) return null;
        var sb = new StringBuilder();
        if (bg is not null) sb.Append("background-color: ").Append(bg).Append("; ");
        if (fg is not null) sb.Append("color: ").Append(fg).Append("; ");
        if (weight is not null) sb.Append("font-weight: ").Append(weight).Append("; ");
        return sb.ToString();
    }

    private bool MatchesRule(DataGridConditionalFormatRule rule, DataGridColumn column, DataGridRow row, object? value)
    {
        switch (rule.RuleType)
        {
            case DataGridConditionalRuleType.Custom:
                return rule.Predicate is not null && rule.Predicate(value, row);

            case DataGridConditionalRuleType.Expression:
                return DataGridFilterExpression.Evaluate(value, column, rule.Expression, _culture);

            case DataGridConditionalRuleType.Text:
                if (string.IsNullOrEmpty(rule.TextPattern)) return false;
                return DataGridFilterExpression.EvaluateOperator(
                    value, column, rule.Operator, rule.TextPattern, null, _culture);

            case DataGridConditionalRuleType.Date:
            case DataGridConditionalRuleType.Value:
                return DataGridFilterExpression.EvaluateOperator(
                    value, column, rule.Operator, rule.Value, rule.ValueTo, _culture);

            case DataGridConditionalRuleType.Duplicate:
                if (DataGridSorting.IsEmpty(value)) return false;
                return _statsByCol.TryGetValue(column.Key, out ColumnStats? dupStats) &&
                       dupStats.Duplicates.Contains(DataGridSorting.TextOf(value));

            case DataGridConditionalRuleType.TopN:
                if (!_statsByCol.TryGetValue(column.Key, out ColumnStats? topStats) || topStats.SortedNumbers.Count == 0)
                {
                    return false;
                }
                if (value is not decimal d && !DataGridValueParser.TryToDecimal(value, out d))
                {
                    return false;
                }
                int total = topStats.SortedNumbers.Count;
                int k = rule.TopNIsPercent
                    ? Math.Max(1, (int)Math.Ceiling(total * Math.Clamp(rule.TopNCount, 1, 100) / 100.0))
                    : Math.Clamp(rule.TopNCount, 1, total);
                if (rule.TopNBottom)
                {
                    decimal cutoff = topStats.SortedNumbers[k - 1];
                    return d <= cutoff;
                }
                else
                {
                    decimal cutoff = topStats.SortedNumbers[total - k];
                    return d >= cutoff;
                }

            default:
                return false;
        }
    }

    private bool TryGetNormalizedFraction(DataGridConditionalFormatRule rule, string colKey, object? value, out double fraction)
    {
        fraction = 0.0;
        if (value is not decimal d && !DataGridValueParser.TryToDecimal(value, out d))
        {
            return false;
        }

        decimal min = rule.BarMin ?? (_statsByCol.TryGetValue(colKey, out ColumnStats? s) && s.HasNumbers ? s.Min : 0m);
        decimal max = rule.BarMax ?? (_statsByCol.TryGetValue(colKey, out ColumnStats? s2) && s2.HasNumbers ? s2.Max : 100m);
        if (max <= min)
        {
            fraction = d > 0m ? 1.0 : 0.0;
            return true;
        }

        fraction = Math.Clamp((double)((d - min) / (max - min)), 0.0, 1.0);
        return true;
    }

    private bool TryGetIconLevel(DataGridConditionalFormatRule rule, string colKey, object? value, out int level)
    {
        level = 0;
        if (value is not decimal d && !DataGridValueParser.TryToDecimal(value, out d))
        {
            return false;
        }

        decimal low;
        decimal high;
        if (rule.LowThreshold.HasValue && rule.HighThreshold.HasValue)
        {
            low = rule.LowThreshold.Value;
            high = rule.HighThreshold.Value;
        }
        else if (_statsByCol.TryGetValue(colKey, out ColumnStats? s) && s.HasNumbers && s.Max > s.Min)
        {
            decimal span = s.Max - s.Min;
            low = s.Min + span / 3m;
            high = s.Min + (span * 2m) / 3m;
        }
        else
        {
            low = 33m;
            high = 66m;
        }

        level = d >= high ? 2 : d >= low ? 1 : 0;
        return true;
    }

    public static string InterpolateThreeColorHex(string lowHex, string midHex, string highHex, double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        (int r0, int g0, int b0) = ParseHex(lowHex);
        (int r1, int g1, int b1) = ParseHex(midHex);
        (int r2, int g2, int b2) = ParseHex(highHex);

        int r, g, b;
        if (t < 0.5)
        {
            double k = t * 2.0;
            r = (int)Math.Round(r0 + (r1 - r0) * k);
            g = (int)Math.Round(g0 + (g1 - g0) * k);
            b = (int)Math.Round(b0 + (b1 - b0) * k);
        }
        else
        {
            double k = (t - 0.5) * 2.0;
            r = (int)Math.Round(r1 + (r2 - r1) * k);
            g = (int)Math.Round(g1 + (g2 - g1) * k);
            b = (int)Math.Round(b1 + (b2 - b1) * k);
        }
        return FormattableString.Invariant($"#{r:X2}{g:X2}{b:X2}");
    }

    private static (int R, int G, int B) ParseHex(string hex)
    {
        ReadOnlySpan<char> s = hex.AsSpan().Trim();
        if (s.StartsWith('#')) s = s[1..];
        if (s.Length == 6 &&
            int.TryParse(s[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int r) &&
            int.TryParse(s.Slice(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int g) &&
            int.TryParse(s.Slice(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int b))
        {
            return (r, g, b);
        }
        return (240, 240, 240);
    }
}

/// <summary>Zero-dependency inline SVG sparkline generator for <see cref="DataGridColumnType.Sparkline"/> cells.</summary>
public static class DataGridSparklineSvg
{
    public static double[] ExtractSeries(object? value)
    {
        switch (value)
        {
            case null:
                return Array.Empty<double>();
            case double[] arr:
                return arr;
            case IReadOnlyList<double> list:
            {
                var res = new double[list.Count];
                for (int i = 0; i < list.Count; i++) res[i] = double.IsFinite(list[i]) ? list[i] : 0.0;
                return res;
            }
            case IReadOnlyList<decimal> decList:
            {
                var res = new double[decList.Count];
                for (int i = 0; i < decList.Count; i++) res[i] = (double)decList[i];
                return res;
            }
            case IReadOnlyList<int> intList:
            {
                var res = new double[intList.Count];
                for (int i = 0; i < intList.Count; i++) res[i] = intList[i];
                return res;
            }
            case string text when text.Length > 0:
            {
                string[] parts = text.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var list = new List<double>(parts.Length);
                for (int i = 0; i < parts.Length; i++)
                {
                    if (double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && double.IsFinite(v))
                    {
                        list.Add(v);
                    }
                }
                return list.ToArray();
            }
            default:
                return Array.Empty<double>();
        }
    }

    public static SvgDocument? Build(
        IReadOnlyList<double> values,
        DataGridSparklineMode mode,
        int width = 88,
        int height = 22,
        string strokeColor = "currentColor")
    {
        if (values is null || values.Count == 0)
        {
            return null;
        }

        double min = values[0];
        double max = values[0];
        for (int i = 1; i < values.Count; i++)
        {
            if (values[i] < min) min = values[i];
            if (values[i] > max) max = values[i];
        }
        double range = Math.Max(0.0001, max - min);
        double pad = 2.0;
        double plotW = Math.Max(4.0, width - pad * 2.0);
        double plotH = Math.Max(4.0, height - pad * 2.0);

        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture,
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\" fill=\"none\">");

        if (mode == DataGridSparklineMode.Bar)
        {
            double baseline = max <= 0.0 ? 0.0 : (min >= 0.0 ? min : 0.0);
            double barGap = 1.5;
            double barW = Math.Max(1.5, (plotW - barGap * (values.Count - 1)) / values.Count);
            double bRange = Math.Max(0.0001, Math.Max(max, baseline) - Math.Min(min, baseline));
            double zeroY = pad + (Math.Max(max, baseline) - baseline) / bRange * plotH;

            for (int i = 0; i < values.Count; i++)
            {
                double x = pad + i * (barW + barGap);
                double valY = pad + (Math.Max(max, baseline) - values[i]) / bRange * plotH;
                double y = Math.Min(valY, zeroY);
                double h = Math.Max(1.5, Math.Abs(zeroY - valY));
                sb.Append(CultureInfo.InvariantCulture,
                    $"<rect x=\"{x:0.##}\" y=\"{y:0.##}\" width=\"{barW:0.##}\" height=\"{h:0.##}\" rx=\"1\" fill=\"{strokeColor}\" opacity=\"0.85\"/>");
            }
        }
        else
        {
            double stepX = values.Count == 1 ? 0.0 : plotW / (values.Count - 1);
            sb.Append("<path d=\"");
            for (int i = 0; i < values.Count; i++)
            {
                double x = values.Count == 1 ? width * 0.5 : pad + i * stepX;
                double y = pad + (1.0 - (values[i] - min) / range) * plotH;
                sb.Append(i == 0 ? 'M' : 'L');
                sb.Append(CultureInfo.InvariantCulture, $"{x:0.##} {y:0.##} ");
            }
            sb.Append(CultureInfo.InvariantCulture,
                $"\" stroke=\"{strokeColor}\" stroke-width=\"1.6\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>");
            // Highlight last point
            double lx = values.Count == 1 ? width * 0.5 : pad + (values.Count - 1) * stepX;
            double ly = pad + (1.0 - (values[^1] - min) / range) * plotH;
            sb.Append(CultureInfo.InvariantCulture, $"<circle cx=\"{lx:0.##}\" cy=\"{ly:0.##}\" r=\"2\" fill=\"{strokeColor}\"/>");
        }

        sb.Append("</svg>");
        return SvgDocument.Parse(sb.ToString());
    }
}

/// <summary>Descriptor for a tab inside an expanded master-detail row panel.</summary>
public sealed class DataGridDetailTab
{
    public required string Id { get; init; }

    public required string Title { get; init; }

    /// <summary>Custom content builder rendered when this tab is selected.</summary>
    public Func<DataGridRow, Node>? ContentBuilder { get; init; }

    /// <summary>Optional sub-table column definitions rendered inside this tab.</summary>
    public IReadOnlyList<DataGridColumn>? SubColumns { get; init; }

    /// <summary>Optional selector returning sub-table rows for the expanded parent row.</summary>
    public Func<DataGridRow, IReadOnlyList<DataGridRow>>? SubRowsSelector { get; init; }

    /// <summary>Optional async lazy-loading content builder with loading/error/retry support.</summary>
    public Func<DataGridRow, CancellationToken, Task<Node>>? AsyncLoader { get; init; }
}

/// <summary>Page setup options for print preview and PDF/HTML printing.</summary>
public sealed class DataGridPrintOptions
{
    public DataGridExportScope Scope { get; set; } = DataGridExportScope.Filtered;

    public string Title { get; set; } = "DataGrid Report";

    public DataGridPageSize PageSize { get; set; } = DataGridPageSize.A4;

    public DataGridPageOrientation Orientation { get; set; } = DataGridPageOrientation.Landscape;

    public double MarginPoints { get; set; } = 32.0;

    public double FontSizePoints { get; set; } = 8.5;

    public bool RepeatHeaders { get; set; } = true;

    public bool ShowGridLines { get; set; } = true;

    public bool ShowTotals { get; set; } = true;

    public bool ShowPageNumbers { get; set; } = true;

    public bool FitToWidth { get; set; } = true;

    public (double Width, double Height) GetPageDimensionsPoints()
    {
        (double w, double h) = PageSize switch
        {
            DataGridPageSize.Letter => (612.0, 792.0),
            DataGridPageSize.Legal => (612.0, 1008.0),
            _ => (595.28, 841.89),
        };
        return Orientation == DataGridPageOrientation.Landscape ? (h, w) : (w, h);
    }

    public int ComputeRowsPerPage()
    {
        (_, double height) = GetPageDimensionsPoints();
        double usable = Math.Max(60.0, height - MarginPoints * 2.0 - 64.0);
        double rowH = Math.Max(14.0, FontSizePoints * 2.05);
        return Math.Max(1, (int)Math.Floor(usable / rowH));
    }

    public DataGridPrintOptions Clone() => new()
    {
        Scope = Scope,
        Title = Title,
        PageSize = PageSize,
        Orientation = Orientation,
        MarginPoints = MarginPoints,
        FontSizePoints = FontSizePoints,
        RepeatHeaders = RepeatHeaders,
        ShowGridLines = ShowGridLines,
        ShowTotals = ShowTotals,
        ShowPageNumbers = ShowPageNumbers,
        FitToWidth = FitToWidth,
    };
}
