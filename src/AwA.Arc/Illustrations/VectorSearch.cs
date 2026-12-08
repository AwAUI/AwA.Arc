using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Document indexed inside <see cref="VectorSearch"/>.</summary>
public sealed record VectorSearchDocument(string Title, string Topic, string? Keywords = null);

/// <summary>Scored nearest-neighbor hit returned by <see cref="VectorSearch"/>.</summary>
public sealed record VectorSearchResult(VectorSearchDocument Document, double Score, int Rank);

/// <summary>
/// Interactive vector embedding &amp; cosine-similarity nearest-neighbor search illustration:
/// embeds a natural-language query into a 2D projected vector space, draws similarity rays
/// to the Top-K nearest documents, and displays live ranked scores.
/// </summary>
public sealed partial class VectorSearch : Illustration
{
    public static readonly IReadOnlyList<string> DefaultQueries =
    [
        "How do spring animations work?",
        "Dark mode OKLCH color tokens",
        "Keyboard focus and accessibility",
    ];

    public static readonly IReadOnlyList<VectorSearchDocument> DefaultDocuments =
    [
        new("Spring physics", "Motion", "spring animations harmonic damping velocity motion settle"),
        new("OKLCH theme engine", "Theme", "dark mode oklch color tokens accent contrast palette"),
        new("Focus management", "A11y", "keyboard focus accessibility tabbing aria screen reader"),
        new("Tailwind v4 bridge", "Styling", "css utility classes tokens theme styling layout"),
        new("Overlay portals", "Overlays", "dialog popover tooltip focus trap escape dismiss"),
        new("Virtual rendering", "Performance", "canvas paint surface frame rate batching layout"),
        new("Reduced motion", "Motion", "accessibility reduced motion fade spring off"),
        new("Surface elevation", "Theme", "shadows borders raised floating dark mode surface"),
    ];

    private readonly State<int> _queryIndex = new(0);

    /// <summary>Corpus of documents to embed and rank.</summary>
    public IReadOnlyList<VectorSearchDocument>? Documents { get; set; }

    /// <summary>Preset queries users can switch between.</summary>
    public IReadOnlyList<string>? Queries { get; set; }

    /// <summary>Number of top nearest neighbors to highlight (default 3).</summary>
    public int TopK { get; set; } = 3;

    /// <summary>Invoked whenever the active query or ranked results change.</summary>
    public Action<string, IReadOnlyList<VectorSearchResult>>? OnResultsChanged { get; set; }

    protected override string SlotName => "arc-illustration-vector-search";

    protected override string EffectiveTitle => Title ?? "Vector similarity search";

    protected override string? EffectiveBadge => Badge ?? string.Format(CultureInfo.InvariantCulture, "Top {0} · cosine", Math.Clamp(TopK, 1, 5));

    protected override Node? BuildHeaderExtra()
    {
        var queries = Queries is { Count: > 0 } ? Queries : DefaultQueries;
        int qIdx = Math.Clamp(_queryIndex.Value, 0, queries.Count - 1);
        var docs = Documents is { Count: > 0 } ? Documents : DefaultDocuments;

        var cycleBtn = new UIButton("Next query")
        {
            Class = "inline-flex h-7 items-center rounded-pill border border-border bg-surface px-2.5 text-[11px] font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                int next = (qIdx + 1) % queries.Count;
                _queryIndex.Value = next;
                var results = RankDocuments(queries[next], docs, Math.Clamp(TopK, 1, 5));
                OnResultsChanged?.Invoke(queries[next], results);
            },
        };
        cycleBtn.Attributes["type"] = "button";
        cycleBtn.Attributes["data-slot"] = "arc-vector-search-next-query";
        return cycleBtn;
    }

    protected override string? EffectiveCaption(float phase)
    {
        if (!string.IsNullOrEmpty(Caption)) return Caption;
        var queries = Queries is { Count: > 0 } ? Queries : DefaultQueries;
        int qIdx = Math.Clamp(_queryIndex.Value, 0, queries.Count - 1);
        return string.Format(CultureInfo.InvariantCulture, "Query \"{0}\" embedded and matched against {1} document vectors.", queries[qIdx], (Documents ?? DefaultDocuments).Count);
    }

    protected override Node? BuildFooterExtra(float phase)
    {
        var queries = Queries is { Count: > 0 } ? Queries : DefaultQueries;
        var docs = Documents is { Count: > 0 } ? Documents : DefaultDocuments;
        int qIdx = Math.Clamp(_queryIndex.Value, 0, queries.Count - 1);
        int k = Math.Clamp(TopK, 1, Math.Min(5, docs.Count));
        var results = RankDocuments(queries[qIdx], docs, k);

        var rows = new NodeList(results.Count);
        for (int i = 0; i < results.Count; i++)
        {
            var r = results[i];
            rows.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-control bg-surface-muted/50 px-2.5 py-1.5 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Span("#" + r.Rank.ToString(CultureInfo.InvariantCulture)) { Class = "font-semibold tabular-nums text-accent" },
                            new UIText(r.Document.Title) { Class = "truncate font-medium text-foreground" },
                            new Span(r.Document.Topic) { Class = "rounded-pill bg-surface px-1.5 py-0.5 text-[10px] text-muted" },
                        ],
                    },
                    new UIText(r.Score.ToString("0.00", CultureInfo.InvariantCulture)) { Class = "font-mono text-[11px] font-semibold tabular-nums text-success" },
                ],
            });
        }

        var list = new Div
        {
            Class = "flex flex-col gap-1 border-t border-border-subtle px-4 py-2.5",
            Children = rows,
        };
        list.Attributes["data-slot"] = "arc-vector-search-results";
        return list;
    }

    protected override void PaintScene(DrawingContext dc, Rect bounds, float phase, IllustrationPalette p)
    {
        PaintBackgroundGrid(dc, bounds, p);

        var queries = Queries is { Count: > 0 } ? Queries : DefaultQueries;
        var docs = Documents is { Count: > 0 } ? Documents : DefaultDocuments;
        int qIdx = Math.Clamp(_queryIndex.Value, 0, queries.Count - 1);
        int k = Math.Clamp(TopK, 1, Math.Min(5, docs.Count));
        var results = RankDocuments(queries[qIdx], docs, k);

        var topSet = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < results.Count; i++) topSet.Add(results[i].Document.Title);

        // Query position in 2D vector space
        var qVec = Embed(queries[qIdx]);
        var (qxNorm, qyNorm) = Project(qVec);
        var qPt = MapPoint(bounds, qxNorm, qyNorm);

        // Animated search radius ring around query point
        float ringR = 14f + ((phase * 1.4f) % 1f) * 58f;
        float ringAlpha = Math.Clamp(1f - ((phase * 1.4f) % 1f), 0.1f, 0.7f);
        dc.StrokeRoundRect(
            new RoundRect(new Rect(qPt.X - ringR, qPt.Y - ringR, ringR * 2f, ringR * 2f), ringR),
            new Color(p.Accent.R, p.Accent.G, p.Accent.B, ringAlpha),
            new Stroke(1.5f));

        // Document vectors + similarity rays for Top-K
        for (int i = 0; i < docs.Count; i++)
        {
            var doc = docs[i];
            var vec = Embed(doc.Title + " " + doc.Topic + " " + (doc.Keywords ?? ""));
            var (dx, dy) = Project(vec);
            var pt = MapPoint(bounds, dx, dy);
            bool hit = topSet.Contains(doc.Title);

            if (hit)
            {
                PaintConnector(dc, qPt, pt, p.Accent, 1.75f);
                dc.FillCircle(pt, 7f, p.AccentSubtle);
                dc.FillCircle(pt, 4.5f, p.Success);
            }
            else
            {
                dc.FillCircle(pt, 4f, p.BorderStrong);
            }
        }

        // Query beacon
        dc.FillCircle(qPt, 9f, p.AccentSubtle);
        dc.FillCircle(qPt, 5.5f, p.Accent);
    }

    private static Point MapPoint(Rect bounds, double nx, double ny)
    {
        float padX = 40f;
        float padY = 26f;
        float x = bounds.X + padX + (float)Math.Clamp(nx, 0.0, 1.0) * MathF.Max(20f, bounds.Width - padX * 2f);
        float y = bounds.Y + padY + (float)Math.Clamp(ny, 0.0, 1.0) * MathF.Max(20f, bounds.Height - padY * 2f);
        return new Point(x, y);
    }

    /// <summary>Computes cosine-similarity ranked top-K results for <paramref name="query"/>.</summary>
    public static IReadOnlyList<VectorSearchResult> RankDocuments(
        string query,
        IReadOnlyList<VectorSearchDocument> documents,
        int topK)
    {
        var qVec = Embed(query);
        var scored = new List<(VectorSearchDocument Doc, double Score)>(documents.Count);
        for (int i = 0; i < documents.Count; i++)
        {
            var doc = documents[i];
            var dVec = Embed(doc.Title + " " + doc.Topic + " " + (doc.Keywords ?? ""));
            scored.Add((doc, Cosine(qVec, dVec)));
        }
        scored.Sort((a, b) => b.Score.CompareTo(a.Score));

        int take = Math.Min(topK, scored.Count);
        var results = new VectorSearchResult[take];
        for (int i = 0; i < take; i++)
        {
            results[i] = new VectorSearchResult(scored[i].Doc, scored[i].Score, i + 1);
        }
        return results;
    }

    /// <summary>Deterministic lightweight 32-dimension hashed bag-of-words unit vector embedding.</summary>
    public static double[] Embed(string text)
    {
        const int Dims = 32;
        var vec = new double[Dims];
        if (!string.IsNullOrWhiteSpace(text))
        {
            var tokens = text.ToLowerInvariant().Split([' ', ',', '.', '?', '!', '-', '_'], StringSplitOptions.RemoveEmptyEntries);
            for (int t = 0; t < tokens.Length; t++)
            {
                string tok = tokens[t];
                uint h = 2166136261u;
                for (int c = 0; c < tok.Length; c++)
                {
                    h ^= tok[c];
                    h *= 16777619u;
                }
                int idx = (int)(h % Dims);
                vec[idx] += 1.0;
                int idx2 = (int)((h >> 8) % Dims);
                vec[idx2] += 0.5;
            }
        }
        double norm = 0;
        for (int i = 0; i < Dims; i++) norm += vec[i] * vec[i];
        norm = Math.Sqrt(norm);
        if (norm > 1e-9)
        {
            for (int i = 0; i < Dims; i++) vec[i] /= norm;
        }
        return vec;
    }

    /// <summary>Cosine similarity between two unit vectors in [0, 1].</summary>
    public static double Cosine(double[] a, double[] b)
    {
        double dot = 0;
        int len = Math.Min(a.Length, b.Length);
        for (int i = 0; i < len; i++) dot += a[i] * b[i];
        return Math.Clamp(dot, 0.0, 1.0);
    }

    private static (double X, double Y) Project(double[] vec)
    {
        double sx = 0, sy = 0;
        for (int i = 0; i < vec.Length; i++)
        {
            double angle = (i * 2.0 * Math.PI) / vec.Length;
            sx += vec[i] * Math.Cos(angle);
            sy += vec[i] * Math.Sin(angle);
        }
        return (Math.Clamp(0.5 + sx * 0.42, 0.08, 0.92), Math.Clamp(0.5 + sy * 0.42, 0.12, 0.88));
    }
}
