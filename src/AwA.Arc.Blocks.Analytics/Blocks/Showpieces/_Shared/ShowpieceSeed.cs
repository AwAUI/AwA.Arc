using System;
using System.Collections.Generic;

namespace AwA.Arc.Blocks;

/// <summary>Deterministic mulberry32 PRNG for Showpiece layouts and demo datasets.</summary>
internal sealed class ShowpieceSeed
{
    private uint _state;
    private double? _spareGaussian;

    public ShowpieceSeed(uint seed) => _state = seed;

    public uint NextUInt()
    {
        unchecked
        {
            _state += 0x6D2B79F5u;
            var t = _state;
            t = (t ^ (t >> 15)) * (t | 1u);
            t ^= t + (t ^ (t >> 7)) * (t | 61u);
            return t ^ (t >> 14);
        }
    }

    public double NextDouble() => NextUInt() / 4294967296.0;
    public double NextRange(double min, double max) => min + (max - min) * NextDouble();

    public int Next(int maxExclusive)
    {
        if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
        return Math.Min(maxExclusive - 1, (int)(NextDouble() * maxExclusive));
    }

    public bool Chance(double p) => NextDouble() < p;

    public double NextGaussian()
    {
        if (_spareGaussian is { } spare)
        {
            _spareGaussian = null;
            return spare;
        }
        var u1 = 1 - NextDouble();
        var u2 = NextDouble();
        var radius = Math.Sqrt(-2 * Math.Log(u1));
        var angle = 2 * Math.PI * u2;
        _spareGaussian = radius * Math.Sin(angle);
        return radius * Math.Cos(angle);
    }

    public double NextGaussian(double mean, double deviation) => mean + deviation * NextGaussian();
    public double NextLogNormal(double median, double sigma) => Math.Exp(Math.Log(median) + sigma * NextGaussian());

    public double NextTriangular(double min, double mode, double max)
    {
        var u = NextDouble();
        var split = (mode - min) / (max - min);
        return u < split
            ? min + Math.Sqrt(u * (max - min) * (mode - min))
            : max - Math.Sqrt((1 - u) * (max - min) * (max - mode));
    }

    public int NextPoisson(double lambda)
    {
        if (lambda <= 0) return 0;
        if (lambda > 700) return Math.Max(0, (int)Math.Round(NextGaussian(lambda, Math.Sqrt(lambda))));

        var u = NextDouble();
        var k = 0;
        var p = Math.Exp(-lambda);
        var cumulative = p;
        while (u > cumulative && k < 100000)
        {
            k++;
            p *= lambda / k;
            cumulative += p;
            if (p < 1e-300) break;
        }
        return k;
    }

    public T Pick<T>(IReadOnlyList<T> items) => items[Next(items.Count)];

    public int PickWeighted(ReadOnlySpan<double> weights)
    {
        double total = 0;
        foreach (var w in weights) total += Math.Max(0, w);
        if (total <= 0) return weights.Length == 0 ? -1 : Next(weights.Length);

        var target = NextDouble() * total;
        for (var i = 0; i < weights.Length; i++)
        {
            target -= Math.Max(0, weights[i]);
            if (target < 0) return i;
        }
        return weights.Length - 1;
    }

    public void Shuffle<T>(Span<T> items)
    {
        for (var i = items.Length - 1; i > 0; i--)
        {
            var j = Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
