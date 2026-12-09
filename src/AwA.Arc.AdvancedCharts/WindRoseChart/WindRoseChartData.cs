using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>What the length of a <see cref="WindRoseChart"/> petal measures.</summary>
public enum WindRoseRadialAxis
{
    /// <summary>Percent of all observations, calm included.</summary>
    Percent,

    /// <summary>The amounts as given, such as observation counts.</summary>
    Count,
}

/// <summary>Which way sectors sweep around the wind rose from sector 0 (north).</summary>
public enum WindRoseSweepDirection
{
    /// <summary>Clockwise, matching a compass rose (default).</summary>
    Clockwise,

    /// <summary>Counter-clockwise.</summary>
    CounterClockwise,
}

/// <summary>One raw wind observation: direction (degrees clockwise from north) and speed.</summary>
public readonly record struct WindObservation(double Direction, double Speed);

/// <summary>
/// One direction sector row with amounts per speed bin (the wide form of the data).
/// Several rows for the same sector add up.
/// </summary>
public sealed record WindRoseRow(double Direction, IReadOnlyList<double> Values)
{
    /// <summary>
    /// Optional textual direction (compass abbreviation such as <c>"NNE"</c> or <c>"SW"</c>, custom label,
    /// or degree string such as <c>"225°"</c>). When set, takes precedence over numeric <see cref="Direction"/>.
    /// </summary>
    public string? DirectionText { get; init; }

    /// <summary>Creates a row for a compass direction name such as <c>"NNE"</c> or <c>"SW"</c>.</summary>
    public WindRoseRow(string direction, params double[] values)
        : this(double.NaN, (IReadOnlyList<double>)values)
    {
        DirectionText = direction;
    }

    /// <summary>Creates a row for a compass direction name with an existing list of bin values.</summary>
    public WindRoseRow(string direction, IReadOnlyList<double> values)
        : this(double.NaN, values)
    {
        DirectionText = direction;
    }
}

/// <summary>One long-form wind rose observation count: a direction, speed bin index, and amount.</summary>
public sealed record WindRoseRecord(object? Direction, int Bin, double Value);

/// <summary>One speed bin band in a <see cref="WindRoseChart"/>, from its minimum up to the next bin's minimum.</summary>
public sealed record WindRoseBin(double Minimum, string? Label = null, Color? Color = null);

/// <summary>Resolved sector summary reported by <see cref="WindRoseChart"/> selection, invocation, and tooltips.</summary>
public sealed record WindRoseSector(
    int Index,
    string Label,
    double Direction,
    double From,
    double To,
    IReadOnlyList<double> Values,
    double Total,
    double Share);

/// <summary>Raw observations binned into sectors and speed bands by <see cref="WindRoseBinning"/>.</summary>
public sealed record WindRoseData(IReadOnlyList<WindRoseRow> Rows, double Calm, int Total, int Skipped);

/// <summary>Arguments reported when <see cref="WindRoseChart.SelectedIndex"/> changes.</summary>
public sealed record WindRoseSelectionChangedEventArgs(
    int OldIndex,
    int NewIndex,
    WindRoseSector? OldItem,
    WindRoseSector? NewItem);

/// <summary>Arguments reported when the user invokes a sector (click, tap, Enter, or Space).</summary>
public sealed record WindRoseItemInvokedEventArgs(
    int Index,
    WindRoseSector Item,
    int Bin);

/// <summary>
/// Pure direction + speed binner matching meteorological wind-rose conventions and TKCode.Arc's <c>WindRoseBinning</c>.
/// Sector <c>i</c> covers <c>[i·w − w/2, i·w + w/2)</c> degrees with <c>w = 360 / sectorCount</c>, so sector 0 is
/// centred on north and 360° wraps back to north.
/// </summary>
public static class WindRoseBinning
{
    /// <summary>Default speed bin lower bounds (m/s): 0.5, 2, 4, 6, 8, and 10.</summary>
    public static IReadOnlyList<double> DefaultBinMinimums { get; } = [0.5, 2, 4, 6, 8, 10];

    /// <summary>Speeds below 0.5 m/s are calm by default.</summary>
    public const double DefaultCalmThreshold = 0.5;

    /// <summary>The sector a direction (degrees clockwise from north, any number of turns) falls in, or -1 if non-finite.</summary>
    public static int SectorOf(double degrees, int sectorCount)
    {
        if (!double.IsFinite(degrees) || sectorCount <= 0)
        {
            return -1;
        }
        double width = 360.0 / sectorCount;
        double turn = ((degrees % 360.0) + 360.0) % 360.0;
        int index = (int)Math.Floor((turn + width * 0.5) / width);
        return index % sectorCount;
    }

    /// <summary>
    /// The bin a speed falls in: the last one whose minimum is not above it, 0 below the first minimum,
    /// or -1 when non-finite, negative, or <paramref name="binMinimums"/> is empty.
    /// </summary>
    public static int BinOf(double speed, IReadOnlyList<double> binMinimums)
    {
        if (!double.IsFinite(speed) || speed < 0 || binMinimums.Count == 0)
        {
            return -1;
        }
        int bin = 0;
        for (int i = 1; i < binMinimums.Count; i++)
        {
            if (speed >= binMinimums[i])
            {
                bin = i;
            }
        }
        return bin;
    }

    /// <summary>Counts raw <see cref="WindObservation"/> readings per sector and speed bin.</summary>
    public static WindRoseData Bin(
        IEnumerable<WindObservation> observations,
        int sectorCount = 16,
        IReadOnlyList<double>? binMinimums = null,
        double calmThreshold = DefaultCalmThreshold)
        => Bin(observations, static o => o.Direction, static o => o.Speed, sectorCount, binMinimums, calmThreshold);

    /// <summary>Counts arbitrary observation items per sector and speed bin using direction and speed selectors.</summary>
    public static WindRoseData Bin<T>(
        IEnumerable<T> items,
        Func<T, double> direction,
        Func<T, double> speed,
        int sectorCount = 16,
        IReadOnlyList<double>? binMinimums = null,
        double calmThreshold = DefaultCalmThreshold)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(direction);
        ArgumentNullException.ThrowIfNull(speed);
        if (sectorCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sectorCount), sectorCount, "A wind rose needs at least one sector.");
        }

        var mins = binMinimums is { Count: > 0 } ? binMinimums : DefaultBinMinimums;
        var counts = new double[sectorCount, mins.Count];
        int calm = 0;
        int total = 0;
        int skipped = 0;

        foreach (var item in items)
        {
            double s = speed(item);
            if (!double.IsFinite(s) || s < 0)
            {
                skipped++;
                continue;
            }
            if (s < calmThreshold)
            {
                // A calm reading has no meaningful direction (stations often report 0 or nothing).
                calm++;
                total++;
                continue;
            }
            int sector = SectorOf(direction(item), sectorCount);
            if (sector < 0)
            {
                skipped++;
                continue;
            }
            int bin = BinOf(s, mins);
            if (bin < 0)
            {
                skipped++;
                continue;
            }
            counts[sector, bin]++;
            total++;
        }

        var rows = new WindRoseRow[sectorCount];
        for (int i = 0; i < sectorCount; i++)
        {
            var vals = new double[mins.Count];
            for (int b = 0; b < mins.Count; b++)
            {
                vals[b] = counts[i, b];
            }
            rows[i] = new WindRoseRow(i * 360.0 / sectorCount, vals);
        }
        return new WindRoseData(rows, calm, total, skipped);
    }
}

/// <summary>
/// Pure radial-stacking, direction resolution, and nice-ring-step model for <see cref="WindRoseChart"/>,
/// matching TKCode.Arc's <c>WindRoseModel</c> 1:1.
/// </summary>
public sealed class WindRoseModel
{
    /// <summary>The 32 compass points clockwise from north.</summary>
    public static readonly string[] CompassNames =
    [
        "N", "NbE", "NNE", "NEbN", "NE", "NEbE", "ENE", "EbN",
        "E", "EbS", "ESE", "SEbE", "SE", "SEbS", "SSE", "SbE",
        "S", "SbW", "SSW", "SWbS", "SW", "SWbW", "WSW", "WbS",
        "W", "WbN", "WNW", "NWbW", "NW", "NWbN", "NNW", "NbW",
    ];

    private static readonly double[] s_mantissas = [1, 2, 2.5, 5];

    /// <summary>Maximum number of rings produced by an automatic step.</summary>
    public const int MaxAutoRings = 5;

    public int SectorCount { get; }
    public int BinCount { get; }
    public double[] Raw { get; }
    public double[] Display { get; }
    public double[] Top { get; }
    public double[] SectorTotals { get; }
    public double[] SectorStacks { get; }
    public double[] BinTotals { get; }
    public double[] UnfilteredBinTotals { get; }
    public double Calm { get; }
    public double CalmDisplay { get; }
    public double Total { get; }
    public double MaxStack { get; }
    public double Maximum { get; }
    public double Step { get; }
    public bool IsPercent { get; }
    public bool IsEmpty => Total <= 0;

    private WindRoseModel(
        int sectors,
        int bins,
        double[] raw,
        double[] display,
        double[] top,
        double[] sectorTotals,
        double[] sectorStacks,
        double[] binTotals,
        double[] unfilteredBinTotals,
        double calm,
        double calmDisplay,
        double total,
        double maxStack,
        double maximum,
        double step,
        bool isPercent)
    {
        SectorCount = sectors;
        BinCount = bins;
        Raw = raw;
        Display = display;
        Top = top;
        SectorTotals = sectorTotals;
        SectorStacks = sectorStacks;
        BinTotals = binTotals;
        UnfilteredBinTotals = unfilteredBinTotals;
        Calm = calm;
        CalmDisplay = calmDisplay;
        Total = total;
        MaxStack = maxStack;
        Maximum = maximum;
        Step = step;
        IsPercent = isPercent;
    }

    /// <summary>Builds a pure wind rose model from rows (backwards-compatible overload).</summary>
    public static WindRoseModel Build(
        IReadOnlyList<WindRoseRow>? rows,
        int sectorCount,
        int binCount,
        double calm,
        bool percent,
        IReadOnlySet<int>? hiddenBins = null,
        double fixedMaximum = double.NaN,
        double fixedStep = double.NaN)
        => Build(rows, records: null, directionLabels: null, sectorCount, binCount, calm, percent, hiddenBins, fixedMaximum, fixedStep);

    /// <summary>Builds a pure wind rose model from rows and/or long-form records with full direction parsing.</summary>
    public static WindRoseModel Build(
        IReadOnlyList<WindRoseRow>? rows,
        IReadOnlyList<WindRoseRecord>? records,
        IReadOnlyList<string>? directionLabels,
        int sectorCount,
        int binCount,
        double calm,
        bool percent,
        IReadOnlySet<int>? hiddenBins = null,
        double fixedMaximum = double.NaN,
        double fixedStep = double.NaN)
    {
        int sectors = Math.Clamp(sectorCount, 4, 72);
        int bins = Math.Max(1, binCount);
        var raw = new double[sectors * bins];
        var binTotals = new double[bins];
        var unfilteredBinTotals = new double[bins];
        var labels = ResolveLabels(sectors, directionLabels);

        if (rows is not null)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row is null || row.Values is null) continue;
                int s = !string.IsNullOrWhiteSpace(row.DirectionText)
                    ? SectorOf(row.DirectionText, sectors, labels)
                    : WindRoseBinning.SectorOf(row.Direction, sectors);
                if (s < 0) continue;
                for (int b = 0; b < bins && b < row.Values.Count; b++)
                {
                    double v = Clean(row.Values[b]);
                    unfilteredBinTotals[b] += v;
                    if (hiddenBins is not null && hiddenBins.Contains(b)) continue;
                    raw[s * bins + b] += v;
                    binTotals[b] += v;
                }
            }
        }

        if (records is not null)
        {
            for (int i = 0; i < records.Count; i++)
            {
                var rec = records[i];
                if (rec is null || rec.Bin < 0 || rec.Bin >= bins) continue;
                int s = SectorOf(rec.Direction, sectors, labels);
                if (s < 0) continue;
                double v = Clean(rec.Value);
                unfilteredBinTotals[rec.Bin] += v;
                if (hiddenBins is not null && hiddenBins.Contains(rec.Bin)) continue;
                raw[s * bins + rec.Bin] += v;
                binTotals[rec.Bin] += v;
            }
        }

        double sum = 0;
        for (int i = 0; i < raw.Length; i++) sum += raw[i];
        double cleanCalm = Clean(calm);
        double total = sum + cleanCalm;
        double scale = percent ? (total > 0 ? 100.0 / total : 0.0) : 1.0;

        var display = new double[sectors * bins];
        var top = new double[sectors * bins];
        var sectorTotals = new double[sectors];
        var sectorStacks = new double[sectors];
        double maxStack = 0;

        for (int s = 0; s < sectors; s++)
        {
            double stack = 0;
            double sTot = 0;
            for (int b = 0; b < bins; b++)
            {
                int idx = s * bins + b;
                double d = raw[idx] * scale;
                display[idx] = d;
                sTot += raw[idx];
                stack += d;
                top[idx] = stack;
            }
            sectorTotals[s] = sTot;
            sectorStacks[s] = stack;
            if (stack > maxStack) maxStack = stack;
        }

        var (maxVal, stepVal) = ComputeAxis(maxStack, fixedMaximum, fixedStep, !percent);
        return new WindRoseModel(
            sectors, bins, raw, display, top, sectorTotals, sectorStacks, binTotals, unfilteredBinTotals,
            cleanCalm, cleanCalm * scale, total, maxStack, maxVal, stepVal, percent);
    }

    private static double Clean(double value) => double.IsFinite(value) && value > 0 ? value : 0;

    /// <summary>
    /// Computes the outer ring maximum and ring step. A fixed maximum stays as given (with an automatic step
    /// yielding at most <see cref="MaxAutoRings"/> rings); otherwise the maximum is the first multiple of the step
    /// at or above the longest petal. Counts never receive a fractional step.
    /// </summary>
    public static (double Maximum, double Step) ComputeAxis(double maxStack, double fixedMaximum, double fixedStep, bool integers)
    {
        bool hasStep = double.IsFinite(fixedStep) && fixedStep > 0;
        if (double.IsFinite(fixedMaximum) && fixedMaximum > 0)
        {
            double step = hasStep ? fixedStep : AutoStep(fixedMaximum, integers);
            if (fixedMaximum / step > 50) step = AutoStep(fixedMaximum, integers);
            return (fixedMaximum, step);
        }
        double span = maxStack > 0 && double.IsFinite(maxStack) ? maxStack : 1.0;
        double auto = hasStep ? fixedStep : AutoStep(span, integers);
        if (span / auto > 50) auto = AutoStep(span, integers);
        double maxVal = Math.Ceiling(span / auto - 1e-9) * auto;
        return (Math.Max(auto, maxVal), auto);
    }

    /// <summary>The smallest of 1, 2, 2.5, or 5 × 10ⁿ that covers <paramref name="span"/> in at most <see cref="MaxAutoRings"/> rings.</summary>
    public static double AutoStep(double span, bool integers)
    {
        if (!(span > 0) || !double.IsFinite(span)) return 1.0;
        int exp = (int)Math.Floor(Math.Log10(span / MaxAutoRings)) - 1;
        for (int e = exp; e < exp + 4; e++)
        {
            double pow = Math.Pow(10.0, e);
            for (int m = 0; m < s_mantissas.Length; m++)
            {
                double step = s_mantissas[m] * pow;
                if (integers && (step < 1 || Math.Abs(step - Math.Round(step)) > 1e-9)) continue;
                if (Math.Ceiling(span / step - 1e-9) <= MaxAutoRings) return step;
            }
        }
        return Math.Pow(10.0, exp + 4);
    }

    /// <summary>Returns the sequence of ring values from inner to outer (outer maximum last).</summary>
    public double[] RingsOf(double maximum)
    {
        var rings = new List<double>();
        if (Step > 0 && maximum > 0)
        {
            for (int k = 1; k <= 50; k++)
            {
                double value = k * Step;
                if (value >= maximum - Step * 1e-6)
                {
                    break;
                }
                rings.Add(value);
            }
        }
        rings.Add(maximum);
        return rings.ToArray();
    }

    /// <summary>Fraction digits required to display every multiple of <paramref name="step"/> exactly.</summary>
    public static int Digits(double step)
    {
        int digits = 0;
        while (digits < 4 && Math.Abs(step * Math.Pow(10, digits) - Math.Round(step * Math.Pow(10, digits))) > 1e-6)
        {
            digits++;
        }
        return digits;
    }

    /// <summary>Whether default labels for <paramref name="count"/> sectors are compass points (4, 8, 16, or 32).</summary>
    public static bool HasCompassLabels(int count) => count is 4 or 8 or 16 or 32;

    /// <summary>Default direction label for a sector: compass abbreviation for 4/8/16/32 sectors, degrees otherwise.</summary>
    public static string DirectionLabel(int sectorIndex, int sectorCount)
    {
        if (HasCompassLabels(sectorCount))
        {
            int idx = ((sectorIndex % sectorCount) + sectorCount) % sectorCount;
            return CompassNames[idx * (32 / sectorCount)];
        }
        double deg = sectorIndex * 360.0 / sectorCount;
        return deg.ToString("0.#", CultureInfo.InvariantCulture) + "°";
    }

    /// <summary>Resolves sector labels with optional custom overrides.</summary>
    public static string[] ResolveLabels(int sectorCount, IReadOnlyList<string>? customLabels)
    {
        var labels = new string[sectorCount];
        for (int i = 0; i < sectorCount; i++)
        {
            labels[i] = customLabels is not null && i < customLabels.Count && !string.IsNullOrWhiteSpace(customLabels[i])
                ? customLabels[i]
                : DirectionLabel(i, sectorCount);
        }
        return labels;
    }

    /// <summary>
    /// Resolves a numeric degree value, degree string (<c>"225°"</c>), custom label, or 32-point compass abbreviation
    /// (<c>"NNE"</c>, <c>"NbE"</c>, <c>"SW"</c>) into its sector index, or -1 if invalid.
    /// </summary>
    public static int SectorOf(object? direction, int count, IReadOnlyList<string>? labels = null)
    {
        switch (direction)
        {
            case null:
                return -1;
            case double d:
                return WindRoseBinning.SectorOf(d, count);
            case float f:
                return WindRoseBinning.SectorOf(f, count);
            case int i:
                return WindRoseBinning.SectorOf(i, count);
            case long l:
                return WindRoseBinning.SectorOf(l, count);
            case decimal m:
                return WindRoseBinning.SectorOf((double)m, count);
            case string s:
                return SectorOfText(s, count, labels);
            case IConvertible convertible:
                try
                {
                    return WindRoseBinning.SectorOf(convertible.ToDouble(CultureInfo.InvariantCulture), count);
                }
                catch (Exception e) when (e is FormatException or InvalidCastException or OverflowException)
                {
                    return SectorOfText(convertible.ToString(CultureInfo.InvariantCulture), count, labels);
                }
            default:
                return SectorOfText(direction.ToString() ?? string.Empty, count, labels);
        }
    }

    private static int SectorOfText(string text, int count, IReadOnlyList<string>? labels)
    {
        var s = text.Trim();
        if (s.Length == 0)
        {
            return -1;
        }
        var number = s.EndsWith('°') ? s[..^1].Trim() : s;
        if (double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var degrees))
        {
            return WindRoseBinning.SectorOf(degrees, count);
        }
        if (labels is not null)
        {
            for (int i = 0; i < labels.Count && i < count; i++)
            {
                if (string.Equals(labels[i], s, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
        }
        for (int k = 0; k < CompassNames.Length; k++)
        {
            if (string.Equals(CompassNames[k], s, StringComparison.OrdinalIgnoreCase))
            {
                return WindRoseBinning.SectorOf(k * 11.25, count);
            }
        }
        return -1;
    }

    /// <summary>Returns the <see cref="WindRoseSector"/> descriptor for sector <paramref name="index"/>.</summary>
    public WindRoseSector GetSector(int index, IReadOnlyList<string>? labels = null)
    {
        double width = 360.0 / SectorCount;
        double dir = index * width;
        var vals = new double[BinCount];
        for (int b = 0; b < BinCount; b++) vals[b] = Raw[index * BinCount + b];
        double from = ((dir - width * 0.5) % 360.0 + 360.0) % 360.0;
        double to = ((dir + width * 0.5) % 360.0 + 360.0) % 360.0;
        double share = Total > 0 ? SectorTotals[index] / Total : 0;
        string label = labels is not null && index < labels.Count && !string.IsNullOrWhiteSpace(labels[index])
            ? labels[index]
            : DirectionLabel(index, SectorCount);
        return new WindRoseSector(index, label, dir, from, to, vals, SectorTotals[index], share);
    }
}
