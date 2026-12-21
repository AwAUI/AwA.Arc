using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;

namespace AwA.Arc;

/// <summary>Color ramp strategy for the generic 2D matrix <see cref="Heatmap"/>.</summary>
public enum HeatmapColorScale
{
    /// <summary>Perceptually uniform single-direction OKLab ramp from low neutral/tint to high accent.</summary>
    Sequential,

    /// <summary>Three-stop OKLab diverging ramp centered on <see cref="Heatmap.CenterValue"/> (or 0 when domain spans zero).</summary>
    Diverging,

    /// <summary>Multi-stop OKLab ramp across the active theme's <c>Series1..Series4</c> palette (or <see cref="Heatmap.Palette"/>).</summary>
    ThemePalette,
}

/// <summary>Sparse cell entry for <see cref="Heatmap.Cells"/>.</summary>
public sealed record HeatmapCell(int Row, int Column, double? Value, string? Label = null);

/// <summary>Resolved metadata for a cell in <see cref="Heatmap"/> (used by tooltips and callbacks).</summary>
public sealed record HeatmapCellInfo(
    int Row,
    int Column,
    string RowLabel,
    string ColumnLabel,
    double? Value,
    double? Normalized,
    string? CustomLabel = null);

/// <summary>Resolved dense 2D matrix model for <see cref="Heatmap"/>.</summary>
public sealed class HeatmapModel
{
    private readonly double?[] _values;
    private readonly string?[] _labels;

    public IReadOnlyList<string> XLabels { get; }
    public IReadOnlyList<string> YLabels { get; }
    public int Columns { get; }
    public int Rows { get; }
    public double Min { get; }
    public double Max { get; }
    public double Center { get; }
    public bool HasValues { get; }
    public HeatmapColorScale Scale { get; }

    private HeatmapModel(
        IReadOnlyList<string> xLabels,
        IReadOnlyList<string> yLabels,
        double?[] values,
        string?[] labels,
        double min,
        double max,
        double center,
        bool hasValues,
        HeatmapColorScale scale)
    {
        XLabels = xLabels;
        YLabels = yLabels;
        Columns = xLabels.Count;
        Rows = yLabels.Count;
        _values = values;
        _labels = labels;
        Min = min;
        Max = max;
        Center = center;
        HasValues = hasValues;
        Scale = scale;
    }

    public static HeatmapModel Build(
        IReadOnlyList<string>? xLabels,
        IReadOnlyList<string>? yLabels,
        IReadOnlyList<IReadOnlyList<double?>>? denseValues,
        IReadOnlyList<HeatmapCell>? sparseCells,
        HeatmapColorScale scale = HeatmapColorScale.Sequential,
        double? explicitMin = null,
        double? explicitMax = null,
        double? explicitCenter = null)
    {
        var cols = xLabels is { Count: > 0 } ? xLabels : Array.Empty<string>();
        var rows = yLabels is { Count: > 0 } ? yLabels : Array.Empty<string>();
        int cCount = cols.Count;
        int rCount = rows.Count;

        if (rCount == 0 && denseValues is { Count: > 0 })
        {
            var generated = new string[denseValues.Count];
            for (int r = 0; r < generated.Length; r++) generated[r] = $"R{r + 1}";
            rows = generated;
            rCount = rows.Count;
        }
        if (cCount == 0 && denseValues is { Count: > 0 } && denseValues[0] is { Count: > 0 })
        {
            var generated = new string[denseValues[0].Count];
            for (int c = 0; c < generated.Length; c++) generated[c] = $"C{c + 1}";
            cols = generated;
            cCount = cols.Count;
        }

        int total = checked(rCount * cCount);
        var values = new double?[total];
        var labels = new string?[total];

        if (denseValues is not null)
        {
            int copyRows = Math.Min(rCount, denseValues.Count);
            for (int r = 0; r < copyRows; r++)
            {
                var rowData = denseValues[r];
                if (rowData is null) continue;
                int copyCols = Math.Min(cCount, rowData.Count);
                for (int c = 0; c < copyCols; c++)
                {
                    double? v = rowData[c];
                    values[r * cCount + c] = v.HasValue && double.IsFinite(v.Value) ? v.Value : null;
                }
            }
        }

        if (sparseCells is not null)
        {
            for (int i = 0; i < sparseCells.Count; i++)
            {
                var cell = sparseCells[i];
                if (cell is null) continue;
                if ((uint)cell.Row >= (uint)rCount || (uint)cell.Column >= (uint)cCount) continue;
                int idx = cell.Row * cCount + cell.Column;
                values[idx] = cell.Value.HasValue && double.IsFinite(cell.Value.Value) ? cell.Value.Value : null;
                if (cell.Label is not null)
                {
                    labels[idx] = cell.Label;
                }
            }
        }

        bool hasValues = false;
        double dMin = double.PositiveInfinity;
        double dMax = double.NegativeInfinity;
        for (int i = 0; i < values.Length; i++)
        {
            if (values[i] is { } v)
            {
                hasValues = true;
                if (v < dMin) dMin = v;
                if (v > dMax) dMax = v;
            }
        }

        double min = explicitMin.HasValue && double.IsFinite(explicitMin.Value)
            ? explicitMin.Value
            : (hasValues ? dMin : 0.0);
        double max = explicitMax.HasValue && double.IsFinite(explicitMax.Value)
            ? explicitMax.Value
            : (hasValues ? dMax : 1.0);
        if (max < min)
        {
            (min, max) = (max, min);
        }

        double center;
        if (explicitCenter.HasValue && double.IsFinite(explicitCenter.Value))
        {
            center = explicitCenter.Value;
        }
        else if (scale == HeatmapColorScale.Diverging && min < 0.0 && max > 0.0)
        {
            center = 0.0;
        }
        else
        {
            center = (min + max) * 0.5;
        }

        return new HeatmapModel(cols, rows, values, labels, min, max, center, hasValues, scale);
    }

    public bool HasValue(int row, int col) => GetValue(row, col).HasValue;

    public double? GetValue(int row, int col)
    {
        if ((uint)row >= (uint)Rows || (uint)col >= (uint)Columns) return null;
        return _values[row * Columns + col];
    }

    public string? GetCustomLabel(int row, int col)
    {
        if ((uint)row >= (uint)Rows || (uint)col >= (uint)Columns) return null;
        return _labels[row * Columns + col];
    }

    /// <summary>Normalizes a cell value to [0, 1] (for diverging scale, 0.5 represents <see cref="Center"/>).</summary>
    public double? GetNormalized(int row, int col)
        => GetValue(row, col) is { } v ? Normalize(v) : null;

    public double Normalize(double value)
    {
        if (Scale == HeatmapColorScale.Diverging)
        {
            if (Math.Abs(value - Center) <= 1e-12) return 0.5;
            if (value < Center)
            {
                double span = Center - Min;
                return span > 1e-12 ? Math.Clamp(0.5 - 0.5 * ((Center - value) / span), 0.0, 0.5) : 0.5;
            }
            else
            {
                double span = Max - Center;
                return span > 1e-12 ? Math.Clamp(0.5 + 0.5 * ((value - Center) / span), 0.5, 1.0) : 0.5;
            }
        }

        double range = Max - Min;
        return range > 1e-12 ? Math.Clamp((value - Min) / range, 0.0, 1.0) : 0.5;
    }

    public HeatmapCellInfo GetCellInfo(int row, int col)
    {
        double? v = GetValue(row, col);
        double? n = v.HasValue ? Normalize(v.Value) : null;
        return new HeatmapCellInfo(
            row,
            col,
            (uint)row < (uint)YLabels.Count ? YLabels[row] : string.Empty,
            (uint)col < (uint)XLabels.Count ? XLabels[col] : string.Empty,
            v,
            n,
            GetCustomLabel(row, col));
    }
}

/// <summary>
/// OKLab color scale interpolation, contrast-aware ink selection, and formatting helpers for <see cref="Heatmap"/>.
/// </summary>
public static class HeatmapMath
{
    public const int BandCount = 5;

    /// <summary>Builds the color stops for the requested scale, honoring theme tokens and optional overrides.</summary>
    public static Color[] BuildStops(
        ArcDesignTokens tokens,
        HeatmapColorScale scale,
        IReadOnlyList<Color>? palette = null,
        Color? lowColor = null,
        Color? midColor = null,
        Color? highColor = null)
    {
        if (palette is { Count: >= 2 })
        {
            var copy = new Color[palette.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = palette[i];
            return copy;
        }

        return scale switch
        {
            HeatmapColorScale.Diverging =>
            [
                lowColor ?? tokens.Danger,
                midColor ?? Oklch.MixOklab(tokens.Surface, tokens.SurfaceMuted, tokens.IsDark ? 0.45 : 0.65),
                highColor ?? tokens.Accent,
            ],
            HeatmapColorScale.ThemePalette =>
            [
                lowColor ?? tokens.Series1,
                tokens.Series2,
                tokens.Series3,
                highColor ?? tokens.Series4,
            ],
            _ => BuildSequentialStops(tokens, lowColor, midColor, highColor),
        };
    }

    private static Color[] BuildSequentialStops(ArcDesignTokens tokens, Color? lowColor, Color? midColor, Color? highColor)
    {
        Color high = highColor ?? tokens.Accent;
        Color low = lowColor ?? Oklch.MixOklab(tokens.Surface, tokens.Foreground, tokens.IsDark ? 0.08 : 0.06);
        if (midColor.HasValue)
        {
            return [low, midColor.Value, high];
        }
        return
        [
            low,
            Oklch.MixOklab(low, high, 0.34),
            Oklch.MixOklab(low, high, 0.67),
            high,
        ];
    }

    /// <summary>Samples a multi-stop OKLab ramp at normalized position <paramref name="t"/> in [0, 1].</summary>
    public static Color SampleStops(ReadOnlySpan<Color> stops, double t)
    {
        if (stops.Length == 0) return Color.Transparent;
        if (stops.Length == 1) return stops[0];
        double clamped = Math.Clamp(t, 0.0, 1.0);
        double scaled = clamped * (stops.Length - 1);
        int lo = (int)Math.Floor(scaled);
        int hi = Math.Min(lo + 1, stops.Length - 1);
        return Oklch.MixOklab(stops[lo], stops[hi], scaled - lo);
    }

    /// <summary>Computes WCAG relative luminance for an sRGB color.</summary>
    public static double RelativeLuminance(Color c)
    {
        static double Linearize(float ch)
        {
            double s = Math.Clamp(ch, 0f, 1f);
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Linearize(c.R) + 0.7152 * Linearize(c.G) + 0.0722 * Linearize(c.B);
    }

    /// <summary>Computes WCAG contrast ratio (1..21) between two colors.</summary>
    public static double ContrastRatio(Color a, Color b)
    {
        double la = RelativeLuminance(a);
        double lb = RelativeLuminance(b);
        double hi = Math.Max(la, lb);
        double lo = Math.Min(la, lb);
        return (hi + 0.05) / (lo + 0.05);
    }

    /// <summary>Selects the higher-contrast ink color (light or dark) against <paramref name="background"/>.</summary>
    public static Color ContrastInk(Color background)
    {
        Color darkInk = Color.FromRgb(17, 24, 39);
        Color lightInk = Color.White;
        return ContrastRatio(background, darkInk) >= ContrastRatio(background, lightInk) ? darkInk : lightInk;
    }

    /// <summary>Maps a normalized value [0, 1] into one of <see cref="BandCount"/> legend filter bands (0..4).</summary>
    public static int BandOf(double normalized)
    {
        double c = Math.Clamp(normalized, 0.0, 1.0);
        return Math.Min(BandCount - 1, (int)Math.Floor(c * BandCount));
    }

    /// <summary>Formats a numeric matrix value using the optional custom formatter or invariant compact formatting.</summary>
    public static string FormatValue(double value, Func<double, string>? formatter)
    {
        if (formatter is not null) return formatter(value);
        double abs = Math.Abs(value);
        if (abs >= 1000.0) return value.ToString("#,0.#", CultureInfo.InvariantCulture);
        if (abs >= 10.0) return value.ToString("0.#", CultureInfo.InvariantCulture);
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
