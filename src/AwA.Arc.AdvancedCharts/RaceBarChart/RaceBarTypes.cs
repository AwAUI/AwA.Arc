using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Category group descriptor for <see cref="RaceBarChart"/>: the first four take series hues and appear in the legend.</summary>
public sealed record RaceBarGroup(
    string Id,
    string Label,
    Color? Color = null);

/// <summary>One competitor of a <see cref="RaceBarChart"/>: a row that keeps its identity from period to period.</summary>
public sealed class RaceBarItem
{
    public RaceBarItem()
    {
    }

    public RaceBarItem(string id, string label, string? group = null, Color? color = null)
    {
        Id = id;
        Label = label;
        Group = group;
        Color = color;
    }

    /// <summary>Stable identity, matched against entry/value ids in every frame.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>The name drawn beside or inside the bar.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Id of the <see cref="RaceBarGroup"/> whose hue the bar takes, or null.</summary>
    public string? Group { get; set; }

    /// <summary>Optional explicit override color for this competitor.</summary>
    public Color? Color { get; set; }
}

/// <summary>The value of one item in one <see cref="RaceBarFrame"/>.</summary>
public sealed class RaceBarValue
{
    public RaceBarValue()
    {
    }

    public RaceBarValue(string id, double value)
    {
        Id = id;
        Value = value;
    }

    /// <summary>Id of the <see cref="RaceBarItem"/> this value belongs to.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>The value in this period. Negative values draw an empty bar; values that are not finite count as zero.</summary>
    public double Value { get; set; }
}

/// <summary>Single contestant's value at a specific frame in <see cref="RaceBarChart"/>.</summary>
public sealed record RaceBarEntry(
    string Id,
    string Label,
    double Value,
    Color? Color = null,
    string? Group = null);

/// <summary>One time period keyframe in <see cref="RaceBarChart"/>.</summary>
public sealed record RaceBarFrame(
    string PeriodLabel,
    IReadOnlyList<RaceBarEntry> Entries)
{
    /// <summary>Official Arc alias for <see cref="PeriodLabel"/>.</summary>
    public string Period => PeriodLabel;

    /// <summary>Creates a frame from values keyed by item id (official Arc constructor).</summary>
    [OverloadResolutionPriority(-1)]
    public RaceBarFrame(string period, IEnumerable<KeyValuePair<string, double>> values)
        : this(period, ConvertPairs(values))
    {
    }

    /// <summary>Creates a frame from a list of <see cref="RaceBarValue"/> items.</summary>
    [OverloadResolutionPriority(-2)]
    public RaceBarFrame(string period, IReadOnlyList<RaceBarValue> values)
        : this(period, ConvertValues(values))
    {
    }

    private static RaceBarEntry[] ConvertPairs(IEnumerable<KeyValuePair<string, double>>? values)
    {
        if (values is null) return Array.Empty<RaceBarEntry>();
        var list = values is ICollection<KeyValuePair<string, double>> col
            ? new List<RaceBarEntry>(col.Count)
            : new List<RaceBarEntry>();
        foreach (var (id, value) in values)
        {
            list.Add(new RaceBarEntry(id, string.Empty, value));
        }
        return list.ToArray();
    }

    private static RaceBarEntry[] ConvertValues(IReadOnlyList<RaceBarValue>? values)
    {
        if (values is null || values.Count == 0) return Array.Empty<RaceBarEntry>();
        var arr = new RaceBarEntry[values.Count];
        for (int i = 0; i < values.Count; i++)
        {
            var v = values[i];
            arr[i] = new RaceBarEntry(v.Id, string.Empty, v.Value);
        }
        return arr;
    }
}

/// <summary>Arguments of <see cref="RaceBarChart.FrameChanged"/>.</summary>
public sealed class RaceBarFrameChangedEventArgs : EventArgs
{
    public RaceBarFrameChangedEventArgs(int previousIndex, int index, string period, RaceBarItem? leader)
    {
        PreviousIndex = previousIndex;
        Index = index;
        Period = period;
        Leader = leader;
    }

    /// <summary>The period shown before this change.</summary>
    public int PreviousIndex { get; }

    /// <summary>The period now shown.</summary>
    public int Index { get; }

    /// <summary>The name of the period now shown.</summary>
    public string Period { get; }

    /// <summary>The item ranked first in that period, or null without items.</summary>
    public RaceBarItem? Leader { get; }
}

/// <summary>Arguments of <see cref="RaceBarChart.PlayingChanged"/>.</summary>
public sealed class RaceBarPlayingChangedEventArgs : EventArgs
{
    public RaceBarPlayingChangedEventArgs(bool isPlaying, int index)
    {
        IsPlaying = isPlaying;
        Index = index;
    }

    /// <summary>Whether the timeline is now playing.</summary>
    public bool IsPlaying { get; }

    /// <summary>The period shown when playback started or stopped.</summary>
    public int Index { get; }
}

/// <summary>
/// Pure algorithmic &amp; layout math helpers for <see cref="RaceBarChart"/> matching TKCode.Arc 1:1.
/// </summary>
public static class RaceBarMath
{
    /// <summary>How close two rows may come, in rows, before the labels of the passed row start to fade.</summary>
    public const double LabelClearRows = 0.8;

    /// <summary>"Nice" step for about <paramref name="count"/> ticks: 1, 2 or 5 × 10ⁿ (from ChartsBMath.NiceStep).</summary>
    public static double NiceStep(double span, int count) => RaceBarEngine.NiceStep(span, count);

    /// <summary>Advances up the 1-2-5 ladder until <c>domain / step &lt;= tickCount</c>.</summary>
    public static double TickStepFor(double domain, int tickCount) => RaceBarEngine.TickStepFor(domain, tickCount);

    /// <summary>
    /// Opacity of the labels at rank <paramref name="rank"/>: full unless a visible bar of a better rank,
    /// which draws over this one, is within <see cref="LabelClearRows"/> of its row.
    /// </summary>
    public static double LabelOpacity(double[] rows, double[] presence, int[] order, int rank)
        => RaceBarRenderer.LabelOpacity(rows, presence, order, rank);

    /// <summary>Leading-digit quantization key (exact double bits on whole periods, quantized mid-flight).</summary>
    public static long KeyOf(double value, bool exact, int digits) => RaceBarRenderer.KeyOf(value, exact, digits);

    /// <summary>Automatic dark/white text contrast color for narrow inside-bar labels (luminance &gt; 0.36).</summary>
    public static Color OnBarColor(Color bar) => RaceBarRenderer.OnBarColor(bar);
}
