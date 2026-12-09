using System;
using System.Collections.Generic;

namespace AwA.Arc.Special;

/// <summary>The planned routing of a full sequence for one Top-K and capacity.</summary>
internal sealed class MixtureOfExpertsPlan
{
    public MixtureOfExpertsPlan(MixtureOfExpertsTokenRoute[] routes, int experts, int k, int capacity)
    {
        Routes = routes;
        ExpertCount = experts;
        K = k;
        Capacity = capacity;
        Empty = new int[experts];
    }

    public MixtureOfExpertsTokenRoute[] Routes { get; }
    public int ExpertCount { get; }
    public int K { get; }
    public int Capacity { get; }
    public bool IsUnlimited => Capacity == int.MaxValue;
    public int[] Empty { get; }

    public IReadOnlyList<int> LoadsAfter(int count)
        => count <= 0 || Routes.Length == 0 ? Empty : Routes[Math.Min(count, Routes.Length) - 1].Loads;

    public int RoutesAfter(int count)
        => count <= 0 || Routes.Length == 0 ? 0 : Routes[Math.Min(count, Routes.Length) - 1].Routes;

    public double? BalanceAfter(int count)
        => count <= 0 || Routes.Length == 0 ? null : Routes[Math.Min(count, Routes.Length) - 1].LoadBalance;

    public double CapacityFill(int load, IReadOnlyList<int> loads)
    {
        if (load <= 0)
        {
            return 0;
        }
        if (!IsUnlimited)
        {
            return Math.Clamp(load / (double)Capacity, 0, 1);
        }
        int max = 0;
        for (int i = 0; i < loads.Count; i++)
        {
            max = Math.Max(max, loads[i]);
        }
        return max <= 0 ? 0 : load / (double)max;
    }
}

/// <summary>
/// Pure sparse Mixture-of-Experts routing arithmetic ported 1:1 from <c>TKCode.Arc</c>:
/// gate normalization, FNV-1a + Mulberry32 deterministic score synthesis, stable Top-K (ties to lower index),
/// renormalized weights, capacity <c>ceil(factor * tokens * k / experts)</c>, sequential capacity enforcement,
/// and load balance <c>(E - max / mean) / (E - 1)</c>.
/// </summary>
internal static class MixtureOfExpertsPlanner
{
    public const int MinExperts = 2;
    public const int MaxExperts = 12;

    public static int Percent(double fraction)
        => (int)Math.Round(fraction * 100.0, MidpointRounding.AwayFromZero);

    public static double[] Normalize(IReadOnlyList<double> raw, int experts)
    {
        var p = new double[experts];
        double sum = 0.0;
        for (int i = 0; i < experts; i++)
        {
            double v = i < raw.Count ? raw[i] : 0.0;
            p[i] = double.IsFinite(v) && v > 0.0 ? v : 0.0;
            sum += p[i];
        }
        for (int i = 0; i < experts; i++)
        {
            p[i] = sum > 0.0 ? p[i] / sum : 1.0 / experts;
        }
        return p;
    }

    public static double[] Synthesize(string text, int experts)
    {
        var random = new Mulberry32(Fnv1a(text));
        int first = Math.Min(experts - 1, (int)(random.Next() * experts));
        int second = (first + 1 + Math.Min(experts - 2, (int)(random.Next() * (experts - 1)))) % experts;
        var raw = new double[experts];
        for (int i = 0; i < experts; i++)
        {
            raw[i] = 3.0 + 5.0 * random.Next();
        }
        raw[first] = 40.0 + 25.0 * random.Next();
        raw[second] = 15.0 + 20.0 * random.Next();
        return Normalize(raw, experts);
    }

    public static uint Fnv1a(string text)
    {
        uint hash = 2166136261u;
        for (int i = 0; i < text.Length; i++)
        {
            hash ^= text[i];
            hash *= 16777619u;
        }
        return hash;
    }

    public static int[] TopK(IReadOnlyList<double> p, int k)
    {
        k = Math.Clamp(k, 0, p.Count);
        var order = new int[p.Count];
        for (int i = 0; i < order.Length; i++)
        {
            order[i] = i;
        }
        // Stable insertion sort descending: equal scores preserve lower expert index.
        for (int i = 1; i < order.Length; i++)
        {
            int current = order[i];
            int j = i - 1;
            while (j >= 0 && p[order[j]] < p[current])
            {
                order[j + 1] = order[j];
                j--;
            }
            order[j + 1] = current;
        }
        return order[..k];
    }

    public static double[] Weights(IReadOnlyList<double> p, IReadOnlyList<int> chosen)
    {
        double sum = 0.0;
        for (int i = 0; i < chosen.Count; i++)
        {
            sum += p[chosen[i]];
        }
        var w = new double[chosen.Count];
        for (int i = 0; i < w.Length; i++)
        {
            w[i] = sum > 0.0 ? p[chosen[i]] / sum : 1.0 / Math.Max(1, w.Length);
        }
        return w;
    }

    public static int Capacity(double factor, int tokens, int k, int experts)
    {
        if (double.IsPositiveInfinity(factor))
        {
            return int.MaxValue;
        }
        if (!(factor > 0.0) || experts <= 0)
        {
            factor = 1.0;
        }
        double raw = factor * tokens * k / Math.Max(1, experts);
        return Math.Max(1, (int)Math.Ceiling(raw - 1e-9));
    }

    public static double? LoadBalance(IReadOnlyList<int> loads)
    {
        int e = loads.Count;
        int total = 0;
        int max = 0;
        for (int i = 0; i < e; i++)
        {
            total += loads[i];
            max = Math.Max(max, loads[i]);
        }
        if (total <= 0 || e < 2)
        {
            return null;
        }
        double mean = total / (double)e;
        return Math.Clamp((e - max / mean) / (e - 1), 0.0, 1.0);
    }

    public static MixtureOfExpertsPlan Plan(
        IReadOnlyList<MixtureOfExpertsToken> tokens,
        int experts,
        int k,
        double capacityFactor)
    {
        experts = Math.Clamp(experts, MinExperts, MaxExperts);
        k = Math.Clamp(k, 1, Math.Min(2, experts));
        int capacity = Capacity(capacityFactor, tokens.Count, k, experts);
        var loads = new int[experts];
        var routes = new MixtureOfExpertsTokenRoute[tokens.Count];
        int total = 0;
        var dropped = new List<int>(2);
        for (int t = 0; t < tokens.Count; t++)
        {
            string text = tokens[t].Text ?? string.Empty;
            var raw = tokens[t].Scores;
            double[] p = raw is { Count: > 0 } ? Normalize(raw, experts) : Synthesize(text, experts);
            int[] chosen = TopK(p, k);
            double[] weights = Weights(p, chosen);
            dropped.Clear();
            for (int r = 0; r < chosen.Length; r++)
            {
                int e = chosen[r];
                if (loads[e] >= capacity)
                {
                    dropped.Add(e);
                }
                else
                {
                    loads[e]++;
                    total++;
                }
            }
            int[] snapshot = (int[])loads.Clone();
            routes[t] = new MixtureOfExpertsTokenRoute(
                t,
                text,
                p,
                chosen,
                weights,
                dropped.ToArray(),
                snapshot,
                total,
                LoadBalance(snapshot));
        }
        return new MixtureOfExpertsPlan(routes, experts, k, capacity);
    }

    private struct Mulberry32
    {
        private uint _state;

        public Mulberry32(uint seed) => _state = seed;

        public double Next()
        {
            _state += 0x6D2B79F5u;
            uint t = _state;
            t = (t ^ (t >> 15)) * (t | 1u);
            t ^= t + (t ^ (t >> 7)) * (t | 61u);
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    }
}
