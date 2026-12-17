using System;
using System.Collections.Generic;
using System.Linq;

namespace AwA.Arc;

/// <summary>A document in a <see cref="VectorSearch"/> index.</summary>
/// <param name="Title">What the results list shows.</param>
/// <param name="Topic">The cluster it belongs to (labels the plot).</param>
/// <param name="Keywords">Extra words that count toward its embedding but are not shown.</param>
public sealed record VectorSearchDocument(
    string Title,
    string Topic,
    string? Keywords = null,
    IllustrationBrandMark SourceMark = IllustrationBrandMark.GitHub,
    double? PlaneX = null,
    double? PlaneY = null);

/// <summary>One result of a <see cref="VectorSearch"/> query.</summary>
/// <param name="Document">The matching document.</param>
/// <param name="Score">Cosine similarity with the query (−1 to 1).</param>
/// <param name="Rank">1 for the best match.</param>
public sealed record VectorSearchResult(VectorSearchDocument Document, double Score, int Rank);

/// <summary>
/// Real semantic search engine ported 1:1 from official <c>TKCode.Arc/Illustrations/VectorSearch/VectorSearchIndex.cs</c>:
/// words are lowercased, stop words dropped and plurals/-ing/-ed endings trimmed, then each word and its character
/// trigrams are hashed via FNV-1a into a signed 256-dimension L2-normalized vector. Documents are ranked by cosine
/// similarity and placed onto a 2D map via power-iterated principal components refined with 300 deterministic stress
/// minimization steps so Euclidean distances reflect cosine distances.
/// </summary>
internal sealed class VectorSearchIndex
{
    public const int Dimensions = 256;

    /// <summary>Weight of each character trigram relative to its whole word.</summary>
    private const double TrigramWeight = 0.3;

    private static readonly HashSet<string> s_stopWords = new(StringComparer.Ordinal)
    {
        "a", "an", "the", "for", "my", "to", "of", "and", "in", "on", "how", "do", "i", "is", "with", "can", "what", "where",
        "why", "was", "your", "you", "or", "at", "by", "from", "it", "me", "be", "are", "this", "that", "our", "we",
    };

    private readonly double[] _mean = new double[Dimensions];
    private readonly double[] _axisX = new double[Dimensions];
    private readonly double[] _axisY = new double[Dimensions];

    public VectorSearchIndex(IReadOnlyList<VectorSearchDocument> documents)
    {
        Documents = documents;
        Vectors = new double[documents.Count][];
        for (int i = 0; i < documents.Count; i++)
        {
            var d = documents[i];
            Vectors[i] = Embed($"{d.Title} {d.Topic} {d.Keywords}");
        }
        ComputeAxes();
        var seed = new (double X, double Y)[Vectors.Length];
        for (int i = 0; i < Vectors.Length; i++)
        {
            seed[i] = Project(Vectors[i]);
        }
        Positions = Layout(seed);
    }

    public IReadOnlyList<VectorSearchDocument> Documents { get; }

    public double[][] Vectors { get; }

    /// <summary>Projects a 256-dim embedding onto 16 signed display bars via deterministic random projection.</summary>
    public static void Project16(double[] vector, double[] bars)
    {
        int len = Math.Min(16, bars.Length);
        Array.Clear(bars, 0, len);
        if (vector is null || vector.Length == 0) return;

        for (int b = 0; b < len; b++)
        {
            double sum = 0.0;
            uint h = (uint)(0x9E3779B9u * (b + 1));
            for (int d = 0; d < vector.Length; d++)
            {
                h ^= h << 13;
                h ^= h >> 17;
                h ^= h << 5;
                double sign = (h & 1u) == 0 ? 1.0 : -1.0;
                sum += vector[d] * sign;
            }
            bars[b] = sum / Math.Sqrt(vector.Length * 0.25);
        }
    }

    /// <summary>Each document's 2D map coordinates (unscaled).</summary>
    public (double X, double Y)[] Positions { get; }

    /// <summary>Lowercase words with stop words dropped and plural / -ing / -ed endings trimmed.</summary>
    public static IEnumerable<string> Tokens(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            yield break;
        }
        int start = -1;
        for (int i = 0; i <= text.Length; i++)
        {
            bool letter = i < text.Length && char.IsLetterOrDigit(text[i]);
            if (letter && start < 0)
            {
                start = i;
            }
            else if (!letter && start >= 0)
            {
                string word = text[start..i].ToLowerInvariant();
                start = -1;
                if (s_stopWords.Contains(word))
                {
                    continue;
                }
                yield return Stem(word);
            }
        }
    }

    private static string Stem(string word)
    {
        if (word.Length > 5 && word.EndsWith("ing", StringComparison.Ordinal))
        {
            return word[..^3];
        }
        if (word.Length > 4 && word.EndsWith("ed", StringComparison.Ordinal))
        {
            return word[..^2];
        }
        if (word.Length > 3 && word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal))
        {
            return word[..^1];
        }
        return word;
    }

    /// <summary>L2-normalized 256-dimension embedding of <paramref name="text"/> (zero vector when no tokens remain).</summary>
    public static double[] Embed(string text)
    {
        var vector = new double[Dimensions];
        foreach (var token in Tokens(text))
        {
            Add(vector, Fnv(token), 1.0);
            Add(vector, Fnv(token + "\u0001"), 1.0);
            string padded = $"#{token}#";
            for (int i = 0; i + 3 <= padded.Length; i++)
            {
                Add(vector, Fnv(padded.AsSpan(i, 3)), TrigramWeight);
            }
        }
        double sumSq = 0.0;
        for (int i = 0; i < Dimensions; i++)
        {
            sumSq += vector[i] * vector[i];
        }
        double length = Math.Sqrt(sumSq);
        if (length > 0.0)
        {
            for (int i = 0; i < Dimensions; i++)
            {
                vector[i] /= length;
            }
        }
        return vector;
    }

    private static void Add(double[] vector, uint hash, double weight)
        => vector[hash % Dimensions] += ((hash >> 9) & 1) == 0 ? weight : -weight;

    private static uint Fnv(ReadOnlySpan<char> text)
    {
        uint hash = 2166136261u;
        for (int i = 0; i < text.Length; i++)
        {
            hash ^= text[i];
            hash *= 16777619u;
        }
        return hash;
    }

    public static double Cosine(double[] a, double[] b)
    {
        int len = Math.Min(a.Length, b.Length);
        double dot = 0.0;
        for (int i = 0; i < len; i++)
        {
            dot += a[i] * b[i];
        }
        return dot;
    }

    /// <summary>The <paramref name="k"/> most similar documents, best first.</summary>
    public IReadOnlyList<VectorSearchResult> Search(double[] query, int k)
    {
        if (Documents.Count == 0)
        {
            return Array.Empty<VectorSearchResult>();
        }
        int take = Math.Clamp(k, 1, Documents.Count);
        var scored = new (int Index, double Score)[Vectors.Length];
        for (int i = 0; i < Vectors.Length; i++)
        {
            scored[i] = (i, Cosine(query, Vectors[i]));
        }
        Array.Sort(scored, static (a, b) =>
        {
            int cmp = b.Score.CompareTo(a.Score);
            return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
        });
        var results = new VectorSearchResult[take];
        for (int i = 0; i < take; i++)
        {
            results[i] = new VectorSearchResult(Documents[scored[i].Index], scored[i].Score, i + 1);
        }
        return results;
    }

    /// <summary>
    /// Refines the PCA-seeded 2D positions via 300 deterministic stress-minimization iterations so map distances
    /// follow cosine distances.
    /// </summary>
    private (double X, double Y)[] Layout((double X, double Y)[] seed)
    {
        int n = seed.Length;
        if (n < 3)
        {
            return seed;
        }
        var x = new double[n];
        var y = new double[n];
        double spread = 1e-6;
        for (int i = 0; i < n; i++)
        {
            spread = Math.Max(spread, Math.Max(Math.Abs(seed[i].X), Math.Abs(seed[i].Y)));
        }
        for (int i = 0; i < n; i++)
        {
            x[i] = seed[i].X / spread;
            y[i] = seed[i].Y / spread;
        }

        var target = new double[n * n];
        for (int i = 0; i < n; i++)
        {
            for (int j = i + 1; j < n; j++)
            {
                double d = 1.0 - Cosine(Vectors[i], Vectors[j]);
                target[i * n + j] = d;
                target[j * n + i] = d;
            }
        }

        for (int iteration = 0; iteration < 300; iteration++)
        {
            double rate = 0.08 * (1.0 - iteration / 300.0) + 0.005;
            for (int i = 0; i < n; i++)
            {
                double dx = 0.0;
                double dy = 0.0;
                int rowOffset = i * n;
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    double vx = x[i] - x[j];
                    double vy = y[i] - y[j];
                    double distance = Math.Sqrt(vx * vx + vy * vy) + 1e-6;
                    double t = target[rowOffset + j];
                    double weight = 1.0 / (t * t + 0.05);
                    double force = (t - distance) / distance * weight;
                    dx += vx * force;
                    dy += vy * force;
                }
                x[i] += rate * dx / n;
                y[i] += rate * dy / n;
            }
        }

        var result = new (double X, double Y)[n];
        for (int i = 0; i < n; i++)
        {
            result[i] = (x[i], y[i]);
        }
        return result;
    }

    /// <summary>Places a query point among its nearest documents, weighted by squared similarity.</summary>
    public (double X, double Y) Place(IReadOnlyList<VectorSearchResult> results)
    {
        double x = 0.0;
        double y = 0.0;
        double total = 0.0;
        for (int i = 0; i < results.Count; i++)
        {
            var result = results[i];
            int index = IndexOf(result.Document);
            if (index < 0) continue;
            double s = Math.Max(0.05, result.Score);
            double weight = s * s;
            x += Positions[index].X * weight;
            y += Positions[index].Y * weight;
            total += weight;
        }
        return total <= 0.0 ? (0.0, 0.0) : (x / total, y / total);
    }

    public int IndexOf(VectorSearchDocument document)
    {
        for (int i = 0; i < Documents.Count; i++)
        {
            if (ReferenceEquals(Documents[i], document))
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Projects a vector onto the top two principal components.</summary>
    public (double X, double Y) Project(double[] vector)
    {
        double x = 0.0;
        double y = 0.0;
        for (int i = 0; i < Dimensions; i++)
        {
            double centered = vector[i] - _mean[i];
            x += centered * _axisX[i];
            y += centered * _axisY[i];
        }
        return (x, y);
    }

    private void ComputeAxes()
    {
        int n = Vectors.Length;
        if (n == 0) return;

        for (int r = 0; r < n; r++)
        {
            var v = Vectors[r];
            for (int i = 0; i < Dimensions; i++)
            {
                _mean[i] += v[i] / n;
            }
        }
        PowerIterate(_axisX, null, seed: 1);
        PowerIterate(_axisY, _axisX, seed: 2);
    }

    private void PowerIterate(double[] axis, double[]? exclude, int seed)
    {
        for (int i = 0; i < Dimensions; i++)
        {
            axis[i] = Math.Sin(seed * 12.9898 + i * 78.233);
        }
        var scores = new double[Vectors.Length];
        for (int iteration = 0; iteration < 60; iteration++)
        {
            for (int r = 0; r < Vectors.Length; r++)
            {
                double s = 0.0;
                var vr = Vectors[r];
                for (int i = 0; i < Dimensions; i++)
                {
                    s += (vr[i] - _mean[i]) * axis[i];
                }
                scores[r] = s;
            }
            Array.Clear(axis);
            for (int r = 0; r < Vectors.Length; r++)
            {
                double sc = scores[r];
                var vr = Vectors[r];
                for (int i = 0; i < Dimensions; i++)
                {
                    axis[i] += (vr[i] - _mean[i]) * sc;
                }
            }
            if (exclude is not null)
            {
                double along = 0.0;
                for (int i = 0; i < Dimensions; i++)
                {
                    along += axis[i] * exclude[i];
                }
                for (int i = 0; i < Dimensions; i++)
                {
                    axis[i] -= along * exclude[i];
                }
            }
            double sumSq = 0.0;
            for (int i = 0; i < Dimensions; i++)
            {
                sumSq += axis[i] * axis[i];
            }
            double length = Math.Sqrt(sumSq);
            if (length < 1e-12) return;
            for (int i = 0; i < Dimensions; i++)
            {
                axis[i] /= length;
            }
        }
    }
}
