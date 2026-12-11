using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure arithmetic, slider stops, stable cost ranking, and US-dollar formatting for <see cref="LlmCostCalculator"/>
/// (1:1 port of official <c>TKCode.Arc.LlmCostCalculatorMath</c>).
/// </summary>
internal static class LlmCostCalculatorMath
{
    /// <summary>Input tokens per request, 250 to 200,000.</summary>
    public static readonly int[] InputStops = [250, 500, 1_000, 2_000, 4_000, 8_000, 16_000, 32_000, 64_000, 128_000, 200_000];

    /// <summary>Output tokens per request, 100 to 16,000.</summary>
    public static readonly int[] OutputStops = [100, 250, 500, 1_000, 2_000, 4_000, 8_000, 16_000];

    /// <summary>Requests a day, 100 to 1,000,000.</summary>
    public static readonly int[] RequestStops =
        [100, 250, 500, 1_000, 2_500, 5_000, 10_000, 25_000, 50_000, 100_000, 250_000, 500_000, 1_000_000];

    /// <summary>Prompt cache hit rate percentage stops, 0% to 95%.</summary>
    public static readonly int[] CacheRateStops = [0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 95];

    /// <summary>Monthly costs at or above this threshold switch to compact figures (<c>$420K</c>, <c>$4.2M</c>).</summary>
    public const double CompactFrom = 100_000.0;

    internal static readonly CultureInfo UsCulture = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>Computes exact monthly and per-request cost for <paramref name="model"/> and <paramref name="usage"/>.</summary>
    public static LlmCost Compute(LlmModelPrice model, LlmUsage usage, double cacheHitRate, double daysPerMonth)
    {
        double rate = double.IsFinite(cacheHitRate) ? Math.Clamp(cacheHitRate, 0.0, 1.0) : 0.0;
        double days = double.IsFinite(daysPerMonth) ? Math.Max(0.0, daysPerMonth) : 0.0;
        double requests = Math.Max(0.0, usage.RequestsPerDay) * days;
        double inputTokens = Math.Max(0.0, usage.InputTokens) * requests;
        double outputTokens = Math.Max(0.0, usage.OutputTokens) * requests;
        double share = usage.Cached ? rate : 0.0;
        double cachedTokens = inputTokens * share;
        double input = (inputTokens - cachedTokens) / 1_000_000.0 * model.Input;
        double cached = cachedTokens / 1_000_000.0 * (model.CachedInput ?? model.Input);
        double output = outputTokens / 1_000_000.0 * model.Output;
        double total = input + cached + output;
        return new LlmCost(input, cached, output, total, requests > 0.0 ? total / requests : 0.0);
    }

    /// <summary>Computes monthly US-dollar savings achieved by prompt caching compared to uncached billing.</summary>
    public static double ComputeCacheSavings(LlmModelPrice model, LlmUsage usage, double cacheHitRate, double daysPerMonth)
    {
        if (!usage.Cached || model.CachedInput is null)
        {
            return 0.0;
        }
        var withCache = Compute(model, usage, cacheHitRate, daysPerMonth);
        var withoutCache = Compute(model, usage with { Cached = false }, cacheHitRate, daysPerMonth);
        return Math.Max(0.0, withoutCache.Total - withCache.Total);
    }

    /// <summary>Returns the index of the stop nearest to <paramref name="value"/> (first of two equally near).</summary>
    public static int NearestStop(int[] stops, int value)
    {
        int best = 0;
        double bestDist = Math.Abs(stops[0] - (double)value);
        for (int i = 1; i < stops.Length; i++)
        {
            double dist = Math.Abs(stops[i] - (double)value);
            if (dist < bestDist)
            {
                best = i;
                bestDist = dist;
            }
        }
        return best;
    }

    /// <summary>Returns model indices ordered by monthly cost ascending; ties preserve original model order.</summary>
    public static int[] Rank(IReadOnlyList<LlmCost> costs)
    {
        int n = costs.Count;
        int[] order = new int[n];
        for (int i = 0; i < n; i++)
        {
            order[i] = i;
        }
        // Stable insertion sort (fast and zero-allocation for typical 4..32 models)
        for (int i = 1; i < n; i++)
        {
            int idx = order[i];
            double key = costs[idx].Total;
            int j = i - 1;
            while (j >= 0 && costs[order[j]].Total > key)
            {
                order[j + 1] = order[j];
                j--;
            }
            order[j + 1] = idx;
        }
        return order;
    }

    /// <summary>Row monthly cost: compact from $100,000 (<c>$420K</c>, <c>$4.2M</c>, <c>$1.2B</c>), whole dollars from $100, cents below.</summary>
    public static LlmCostFigure Monthly(double value)
    {
        value = double.IsFinite(value) ? Math.Max(0.0, value) : 0.0;
        if (value >= 1_000_000_000.0)
        {
            return new LlmCostFigure(Round(value / 1_000_000_000.0, 1), 1, "B");
        }
        if (value >= 1_000_000.0)
        {
            return new LlmCostFigure(Round(value / 1_000_000.0, 1), 1, "M");
        }
        if (value >= CompactFrom)
        {
            return new LlmCostFigure(Math.Round(value / 1_000.0, MidpointRounding.AwayFromZero), 0, "K");
        }
        return value >= 100.0
            ? new LlmCostFigure(Math.Round(value, MidpointRounding.AwayFromZero), 0, string.Empty)
            : new LlmCostFigure(Round(value, 2), 2, string.Empty);
    }

    /// <summary>Headline total: every digit, with cents.</summary>
    public static LlmCostFigure Total(double value)
    {
        value = double.IsFinite(value) ? Math.Max(0.0, value) : 0.0;
        return new LlmCostFigure(Round(value, 2), 2, string.Empty);
    }

    /// <summary>Per-request cost: four decimals under $1, two decimals from $1 up.</summary>
    public static LlmCostFigure PerRequest(double value)
    {
        value = double.IsFinite(value) ? Math.Max(0.0, value) : 0.0;
        return value < 1.0
            ? new LlmCostFigure(Round(value, 4), 4, string.Empty)
            : new LlmCostFigure(Round(value, 2), 2, string.Empty);
    }

    /// <summary>Price per 1M tokens: <c>"$3"</c>, <c>"$0.30"</c>, <c>"$0.025"</c>.</summary>
    public static string Price(double value)
    {
        value = double.IsFinite(value) ? Math.Max(0.0, value) : 0.0;
        int decimals = value == Math.Round(value) && value >= 1.0
            ? 0
            : value * 100.0 == Math.Round(value * 100.0)
                ? 2
                : 3;
        return "$" + value.ToString("N" + decimals, UsCulture);
    }

    /// <summary>Whole count with US thousands separators (e.g. <c>"16,000"</c>).</summary>
    public static string Count(double value)
        => Math.Round(double.IsFinite(value) ? Math.Max(0.0, value) : 0.0).ToString("N0", UsCulture);

    private static double Round(double value, int decimals)
        => Math.Round(value, decimals, MidpointRounding.AwayFromZero);
}
