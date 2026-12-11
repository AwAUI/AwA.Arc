using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Which way a <see cref="FunnelChart"/> runs.</summary>
public enum FunnelOrientation
{
    /// <summary>Left to right, and top to bottom when the chart is narrower than 420 pixels.</summary>
    Auto,

    /// <summary>Always left to right, with the stage labels above the band.</summary>
    Horizontal,

    /// <summary>Always top to bottom, with the stage labels to the right of the band.</summary>
    Vertical,
}

/// <summary>One part of the audience that a <see cref="FunnelChart"/> can split or isolate.</summary>
public sealed record FunnelSegment(
    string Key,
    string Label,
    Color? Color = null);

/// <summary>One step of a <see cref="FunnelChart"/>.</summary>
public sealed record FunnelStage(
    string Id,
    string Label,
    double Value,
    Color? Color = null,
    IReadOnlyDictionary<string, double>? SegmentValues = null,
    IReadOnlyList<double>? Values = null)
{
    /// <summary>Creates a stage with one count per segment, in the order of <see cref="FunnelChart.Segments"/>.</summary>
    public FunnelStage(string key, string label, params double[] values)
        : this(key, label, SumPositive(values), null, null, values)
    {
    }

    /// <summary>Stable identity alias matching official <c>TKCode.Arc</c> <c>FunnelStage.Key</c>.</summary>
    public string Key => Id;

    private static double SumPositive(double[]? values)
    {
        if (values is null || values.Length == 0)
        {
            return 0.0;
        }
        double sum = 0.0;
        for (int i = 0; i < values.Length; i++)
        {
            double v = values[i];
            if (double.IsFinite(v) && v > 0.0)
            {
                sum += v;
            }
        }
        return sum;
    }
}

/// <summary>Arguments of <see cref="FunnelChart.ActiveIndexChanged"/> and <see cref="FunnelChart.OnActiveIndexChanged"/>.</summary>
public sealed class FunnelActiveIndexChangedEventArgs : EventArgs
{
    internal FunnelActiveIndexChangedEventArgs(
        int? index,
        FunnelStage? stage,
        double count,
        double fromPrevious,
        double fromFirst)
    {
        Index = index;
        Stage = stage;
        Count = count;
        RetentionFromPrevious = fromPrevious;
        RetentionFromFirst = fromFirst;
    }

    /// <summary>The focused step, or null when the reading was cleared.</summary>
    public int? Index { get; }

    /// <summary>The focused stage, or null.</summary>
    public FunnelStage? Stage { get; }

    /// <summary>The step's count in the current view (0 when cleared).</summary>
    public double Count { get; }

    /// <summary>Share of the previous step that reached this one, from 0 to 1 (the first step is 1).</summary>
    public double RetentionFromPrevious { get; }

    /// <summary>Share of the first step that reached this one, from 0 to 1.</summary>
    public double RetentionFromFirst { get; }
}

/// <summary>Numeric and color helpers matching official <c>TKCode.Arc</c> <c>ChartsBMath</c>.</summary>
internal static class FunnelFormatting
{
    public static readonly CultureInfo EnUs = global::AwA.Arc.ArcCulture.Get("en-US");

    public static double Clamp(double value, double low, double high) => Math.Min(high, Math.Max(low, value));

    /// <summary>Arc's default number format: en-US grouping, at most one fraction digit.</summary>
    public static string Grouped(double value) => value.ToString("#,0.#", EnUs);

    /// <summary>A percentage with at most <paramref name="maxDigits"/> fraction digits.</summary>
    public static string Percent(double fraction, int maxDigits = 0)
        => (fraction * 100.0).ToString(maxDigits > 0 ? "#,0." + new string('#', maxDigits) : "#,0", EnUs) + "%";

    /// <summary>Formats a count with optional custom formatter and unit (non-breaking space before letters).</summary>
    public static string FormatCount(double value, Func<double, string>? formatter, string? unit)
    {
        if (formatter is not null)
        {
            return formatter(value);
        }
        string text = Grouped(value);
        if (string.IsNullOrEmpty(unit))
        {
            return text;
        }
        return char.IsLetter(unit[0]) ? text + "\u00A0" + unit : text + unit;
    }

    /// <summary>Straight sRGB interpolation matching <c>ChartsBMath.Lerp</c>.</summary>
    public static Color Lerp(Color a, Color b, double t)
    {
        float f = (float)Clamp(t, 0.0, 1.0);
        return new Color(
            a.R + (b.R - a.R) * f,
            a.G + (b.G - a.G) * f,
            a.B + (b.B - a.B) * f,
            a.A + (b.A - a.A) * f);
    }

    /// <summary>Color at <paramref name="alpha"/> multiplied into its existing alpha.</summary>
    public static Color Alpha(Color color, double alpha)
        => new(color.R, color.G, color.B, (float)(color.A * Clamp(alpha, 0.0, 1.0)));

    /// <summary>CSS <c>color-mix(in oklab, color percent%, other)</c> matching <c>ChartsBMath.MixIn</c>.</summary>
    public static Color MixIn(Color color, double percent, Color other)
        => Oklch.MixOklab(other, color, Clamp(percent, 0.0, 1.0));
}
