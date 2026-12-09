using System;
using System.Collections.Generic;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// The funnel's numbers: cleaned counts per segment and stage, the counts, retention and drop-off of a view, and the
/// band edges of a view in band units (the band's full thickness is 1, the centre line is 0).
/// Exact 1:1 port of official <c>TKCode.Arc</c> <c>FunnelModel</c>.
/// </summary>
public sealed class FunnelModel
{
    public const string TotalView = "total";
    public const string SplitView = "split";

    private readonly double[][] _layers;
    private readonly double[] _totals;

    public FunnelModel(IReadOnlyList<FunnelStage> stages, IReadOnlyList<FunnelSegment> segments)
    {
        Stages = stages;
        Segments = segments;
        int stageCount = stages.Count;
        LayerCount = Math.Max(1, segments.Count);
        _layers = new double[LayerCount][];
        for (int k = 0; k < LayerCount; k++)
        {
            var layer = new double[stageCount];
            for (int i = 0; i < stageCount; i++)
            {
                // A stage cannot hold more people than the one before it: drop-off is never negative.
                double raw = Clean(ReadCount(stages[i], k, segments));
                layer[i] = i == 0 ? raw : Math.Min(raw, layer[i - 1]);
            }
            _layers[k] = layer;
        }
        _totals = new double[stageCount];
        for (int i = 0; i < stageCount; i++)
        {
            for (int k = 0; k < LayerCount; k++)
            {
                _totals[i] += _layers[k][i];
            }
        }
    }

    public IReadOnlyList<FunnelStage> Stages { get; }

    public IReadOnlyList<FunnelSegment> Segments { get; }

    public int StageCount => Stages.Count;

    /// <summary>Bands the geometry holds: one per segment, or one without segments.</summary>
    public int LayerCount { get; }

    /// <summary>Number of values the band springs animate: both edges per layer and stage, plus the split amount.</summary>
    public int SpringLength => LayerCount * StageCount * 2 + 1;

    public static int SpringIndex(int layer, int stage, int stageCount) => (layer * stageCount + stage) * 2;

    private static double Clean(double value) => double.IsFinite(value) && value > 0.0 ? value : 0.0;

    private static double ReadCount(FunnelStage stage, int layer, IReadOnlyList<FunnelSegment> segments)
    {
        int segmentCount = segments.Count;
        if (segmentCount == 0)
        {
            if (stage.Values is { Count: > 0 } all)
            {
                double sum = 0.0;
                for (int i = 0; i < all.Count; i++)
                {
                    sum += Clean(all[i]);
                }
                return sum;
            }
            if (stage.Value > 0.0 || stage.SegmentValues is not { Count: > 0 } segMap)
            {
                return stage.Value;
            }
            double mapSum = 0.0;
            foreach (var kv in segMap)
            {
                mapSum += Clean(kv.Value);
            }
            return mapSum;
        }

        if (stage.Values is { } values && layer < values.Count)
        {
            return values[layer];
        }
        if (stage.SegmentValues is { } dict && layer < segmentCount && dict.TryGetValue(segments[layer].Key, out double v))
        {
            return v;
        }
        return 0.0;
    }

    /// <summary>A known view: "split" needs segments, any other unknown name falls back to "total".</summary>
    public string ResolveView(string? view)
    {
        if (string.Equals(view, SplitView, StringComparison.Ordinal) && Segments.Count > 0)
        {
            return SplitView;
        }
        return IsolatedLayer(view) >= 0 ? view! : TotalView;
    }

    /// <summary>The segment a view isolates, or -1. "total" and "split" stay views even if a segment uses those keys.</summary>
    public int IsolatedLayer(string? view)
    {
        if (view is null || string.Equals(view, TotalView, StringComparison.Ordinal) || string.Equals(view, SplitView, StringComparison.Ordinal))
        {
            return -1;
        }
        for (int k = 0; k < Segments.Count; k++)
        {
            if (string.Equals(Segments[k].Key, view, StringComparison.Ordinal))
            {
                return k;
            }
        }
        return -1;
    }

    public double LayerCountAt(int layer, int stage) => _layers[layer][stage];

    public double CountAt(string? view, int stage)
    {
        int isolated = IsolatedLayer(view);
        return isolated >= 0 ? _layers[isolated][stage] : _totals[stage];
    }

    public bool IsEmpty(string? view) => StageCount == 0 || CountAt(view, 0) <= 0.0;

    /// <summary>Share of <paramref name="from"/> that reached <paramref name="count"/>, always between 0 and 1.</summary>
    public static double Retention(double count, double from) => from > 0.0 ? Math.Clamp(count / from, 0.0, 1.0) : 0.0;

    public double FromPrevious(string? view, int stage)
    {
        if (stage == 0)
        {
            return CountAt(view, 0) > 0.0 ? 1.0 : 0.0;
        }
        return Retention(CountAt(view, stage), CountAt(view, stage - 1));
    }

    public double FromFirst(string? view, int stage) => Retention(CountAt(view, stage), CountAt(view, 0));

    public double DropOff(string? view, int stage) => stage == 0 ? 0.0 : Math.Max(0.0, CountAt(view, stage - 1) - CountAt(view, stage));

    /// <summary>The chance that a dot of a layer that reached <c>stage - 1</c> leaves before <paramref name="stage"/>.</summary>
    public double ExitChance(int layer, int stage) => stage <= 0 ? 0.0 : 1.0 - Retention(_layers[layer][stage], _layers[layer][stage - 1]);

    /// <summary>Writes the band edges of a view, plus the split amount (0 total, 1 otherwise) in the last slot.</summary>
    /// <param name="target">At least <see cref="SpringLength"/> values.</param>
    /// <param name="view">The view.</param>
    /// <param name="gap">The gap between split bands, as a fraction of the band thickness.</param>
    public void FillTargets(Span<double> target, string? view, double gap)
    {
        string resolved = ResolveView(view);
        int isolated = IsolatedLayer(resolved);
        bool split = string.Equals(resolved, SplitView, StringComparison.Ordinal);
        int stageCount = StageCount;
        double first = stageCount > 0 ? CountAt(resolved, 0) : 0.0;
        int gaps = 0;
        if (split && stageCount > 0)
        {
            for (int k = 0; k < LayerCount; k++)
            {
                gaps += _layers[k][0] > 0.0 ? 1 : 0;
            }
            gaps = Math.Max(0, gaps - 1);
        }

        // The first step of a view always fills the band: isolating a segment rescales it, gaps come out of the thickness.
        double scale = first > 0.0 ? Math.Max(0.2, 1.0 - gap * gaps) / first : 0.0;
        for (int i = 0; i < stageCount; i++)
        {
            if (isolated >= 0)
            {
                double half = _layers[isolated][i] * scale * 0.5;
                for (int k = 0; k < LayerCount; k++)
                {
                    int index = SpringIndex(k, i, stageCount);
                    target[index] = k == isolated ? -half : 0.0;
                    target[index + 1] = k == isolated ? half : 0.0;
                }
                continue;
            }

            int present = 0;
            for (int k = 0; k < LayerCount; k++)
            {
                present += _layers[k][i] > 0.0 ? 1 : 0;
            }
            double between = split ? gap : 0.0;
            double cursor = -(_totals[i] * scale + between * Math.Max(0, present - 1)) * 0.5;
            for (int k = 0; k < LayerCount; k++)
            {
                double thickness = _layers[k][i] * scale;
                int index = SpringIndex(k, i, stageCount);
                target[index] = cursor;
                target[index + 1] = cursor + thickness;
                cursor += thickness;
                if (thickness > 0.0)
                {
                    present--;
                    cursor += present > 0 ? between : 0.0;
                }
            }
        }
        target[SpringLength - 1] = string.Equals(resolved, TotalView, StringComparison.Ordinal) ? 0.0 : 1.0;
    }
}
