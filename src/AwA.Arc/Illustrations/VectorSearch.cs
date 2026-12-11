using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>Every visible word of a <see cref="VectorSearch"/> (override for another language or domain).</summary>
public sealed class VectorSearchLabels
{
    public string Model { get; init; } = "Embedding model";
    public string ModelDetail { get; init; } = "256 dimensions";
    public Func<int, string> Header { get; init; } = static k => $"Top {k} · cosine similarity";
    public string Typing { get; init; } = "A question comes in";
    public string Embedding { get; init; } = "The model turns it into a 256-dimension vector";
    public Func<int, string> Comparing { get; init; } = static n => $"The vector is compared with {n} document vectors";
    public Func<int, string> Answers { get; init; } = static k => $"The {k} nearest documents become the answers";
    public string Summary { get; init; } = "A question is embedded as a vector and answered with the documents whose vectors are most similar";
}

/// <summary>
/// An animated semantic search matching official <c>TKCode.Arc.VectorSearch</c> 1:1: a question is typed character
/// by character, embedded by the 256-dimension model into a 16-bar bipolar vector projection, launched into a
/// stress-minimized 2D document map, and matched to its Top-K nearest neighbors by cosine similarity with animated
/// similarity rays, search ring, and ranked score bars. Click any document point or result row to search it live.
/// </summary>
public sealed partial class VectorSearch : Illustration
{
    /// <summary>The questions used when <see cref="Queries"/> is not set.</summary>
    public static readonly IReadOnlyList<string> DefaultQueries =
    [
        "refund my annual plan",
        "reset two-factor on a new device",
        "my package is delayed",
    ];

    /// <summary>The 32 help-center documents used when <see cref="Documents"/> is not set.</summary>
    public static readonly IReadOnlyList<VectorSearchDocument> DefaultDocuments = CreateDefaultDocuments();

    private const double SceneW = 844.0;
    private const double SceneH = 330.0;
    private const int Cells = 16;
    private const double CharDelay = 0.045;
    private const float ResultsTop = 168f;
    private const float RowHeight = 28f;

    private static readonly Rect s_queryBox = new(14f, 18f, 320f, 40f);
    private static readonly Rect s_strip = new(212f, 98f, 122f, 40f);
    private static readonly Rect s_plot = new(362f, 18f, 468f, 300f);

    // Shared lazily built default index (avoids repeating 300 stress-minimization iterations per instance).
    private static readonly Lazy<VectorSearchIndex> s_defaultIndex = new(() => new VectorSearchIndex(DefaultDocuments));

    private int _topK = 3;
    private VectorSearchLabels _labels = new();
    private IReadOnlyList<VectorSearchDocument>? _lastDocsRef;
    private int _lastDocsCount = -1;
    private IReadOnlyList<string>? _lastQueriesRef;
    private int _lastQueriesCount = -1;
    private int _lastTopK = 3;
    private VectorSearchLabels? _lastLabelsRef;

    private VectorSearchIndex _index = null!;
    private VectorSearchIndex? _customIndex;
    private VectorSearchDocument[]? _customIndexDocuments;
    private Point[] _points = Array.Empty<Point>();
    private (string Topic, Point At)[] _clusters = Array.Empty<(string, Point)>();
    private IllustrationValue[] _highlight = Array.Empty<IllustrationValue>();
    private readonly IllustrationValue[] _cells = new IllustrationValue[Cells];
    private readonly double[] _cellTargets = new double[Cells];
    private readonly IllustrationValue[] _rows = new IllustrationValue[5];
    private IllustrationValue _queryShown = new(0.0);
    private IllustrationValue _radius = new(0.0);
    private IllustrationNode _queryNode = null!;
    private IllustrationNode _model = null!;
    private IllustrationNode _stripNode = null!;
    private IllustrationNode _pointNode = null!;
    private IllustrationEdge _flight = null!;
    private IllustrationEdge _toModel = null!;
    private IllustrationEdge _toStrip = null!;

    private string _query = string.Empty;
    private string _typedText = string.Empty;
    private int _typedCount = -1;
    private float _caretX = s_queryBox.X + 40f;
    private bool _caretDrawn;
    private string _header = string.Empty;
    private string[] _rankTexts = Array.Empty<string>();
    private string[] _scoreTexts = Array.Empty<string>();
    private int[] _resultIndices = Array.Empty<int>();
    private IReadOnlyList<VectorSearchResult> _results = Array.Empty<VectorSearchResult>();
    private Point _queryPoint;
    private double _ringRadius;
    private double _typeStart = double.NaN;
    private int _queryIndex;
    private (double MinX, double MaxX, double MinY, double MaxY, Rect Area) _mapBounds;

    /// <summary>The documents to search (defaults to 32 help-center articles in four topics).</summary>
    public IReadOnlyList<VectorSearchDocument>? Documents { get; set; }

    /// <summary>The questions the story cycles through.</summary>
    public IReadOnlyList<string>? Queries { get; set; }

    /// <summary>How many answers are shown (clamped to 1–5; default 3).</summary>
    public int TopK
    {
        get => _topK;
        set => _topK = Math.Clamp(value, 1, 5);
    }

    /// <summary>Step titles, badges and caption text of the diagram.</summary>
    public VectorSearchLabels Labels
    {
        get => _labels;
        set => _labels = value ?? new VectorSearchLabels();
    }

    /// <summary>The question currently shown.</summary>
    public string Query => _query;

    /// <summary>The ranked answers for the current question, best first.</summary>
    public IReadOnlyList<VectorSearchResult> Results => _results;

    /// <summary>Raised when the answers of a question are known (official TKCode.Arc event).</summary>
    public event EventHandler? ResultsChanged;

    /// <summary>Invoked whenever the active query or ranked results change.</summary>
    public Action<string, IReadOnlyList<VectorSearchResult>>? OnResultsChanged { get; set; }

    public override int StepCount => 4;

    protected override string SlotName => "arc-illustration-vector-search";

    protected override string DefaultAccessibleLabel => "Vector search illustration";

    protected override string EffectiveTitle => Title ?? "Vector similarity search";

    protected override bool HasDynamicBadge => true;

    protected override string? DynamicBadgeText
        => !string.IsNullOrEmpty(Badge)
            ? Badge
            : string.Format(CultureInfo.InvariantCulture, "Top {0} · cosine", _topK);

    internal override bool UsesSceneGraph => true;

    internal override double SceneWidth => SceneW;

    internal override double SceneHeight => SceneH;

    private IReadOnlyList<string> EffectiveQueries => Queries is { Count: > 0 } list ? list : DefaultQueries;

    protected override void SyncSubclassProps()
    {
        int docsCount = Documents?.Count ?? -1;
        int queriesCount = Queries?.Count ?? -1;
        bool needRebuild = _lastLabelsRef is not null
            && (!ReferenceEquals(_lastDocsRef, Documents)
                || _lastDocsCount != docsCount
                || !ReferenceEquals(_lastQueriesRef, Queries)
                || _lastQueriesCount != queriesCount
                || _lastTopK != _topK
                || !ReferenceEquals(_lastLabelsRef, _labels));

        _lastDocsRef = Documents;
        _lastDocsCount = docsCount;
        _lastQueriesRef = Queries;
        _lastQueriesCount = queriesCount;
        _lastTopK = _topK;
        _lastLabelsRef = _labels;

        if (needRebuild)
        {
            RebuildScene();
        }
    }

    protected override Node? BuildHeaderExtra()
    {
        var cycleBtn = new UIButton("Next query")
        {
            Class = "inline-flex h-7 items-center rounded-pill border border-border bg-surface px-2.5 text-[11px] font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => CycleNextQuery(),
        };
        cycleBtn.Attributes["type"] = "button";
        cycleBtn.Attributes["data-slot"] = "arc-vector-search-next-query";
        return cycleBtn;
    }

    /// <summary>Shows <paramref name="query"/> now (typed, embedded, matched); the story then continues cycling.</summary>
    public void Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return;
        }
        EnsureIndexReady();
        CancelPending();
        if (IsPoster)
        {
            ShowFinal(query);
            NotifySceneMutated();
            return;
        }
        StartQuery(query);
        NotifySceneMutated();
    }

    private void CycleNextQuery()
    {
        EnsureIndexReady();
        var queries = EffectiveQueries;
        _queryIndex = (_queryIndex + 1) % queries.Count;
        string nextQuery = queries[_queryIndex];
        CancelPending();
        if (IsPoster)
        {
            ShowFinal(nextQuery);
        }
        else
        {
            StartQuery(nextQuery);
            // Notify interactive listeners immediately with the real cosine matches for the newly chosen query.
            ResultsChanged?.Invoke(this, EventArgs.Empty);
            OnResultsChanged?.Invoke(_query, _results);
        }
        NotifySceneMutated();
    }

    private void EnsureIndexReady()
    {
        if (_index is null)
        {
            RebuildScene();
        }
    }

    // ---- Scene Graph --------------------------------------------------------------------------

    internal override void BuildScene()
    {
        var labels = _labels;
        _index = Documents is { Count: > 0 } docs ? IndexFor(docs) : s_defaultIndex.Value;
        _header = labels.Header(_topK);

        _queryNode = AddNode(new IllustrationNode("query", s_queryBox, null, string.Empty) { IsHidden = true });
        _model = AddNode(new IllustrationNode("model", new Rect(14f, 92f, 186f, 52f), IllustrationGlyphs.BrainCircuit, labels.Model, labels.ModelDetail));
        _stripNode = AddNode(new IllustrationNode("vector", s_strip, null, string.Empty) { IsHidden = true });
        _pointNode = AddNode(new IllustrationNode("point", new Rect(s_plot.Center.X, s_plot.Center.Y, 1f, 1f), null, string.Empty) { IsHidden = true });

        var from = new Point(_model.Center.X, s_queryBox.Bottom);
        _toModel = AddEdge(new IllustrationEdge(_queryNode, _model, IllustrationEdge.Curve(from, _model.Top, vertical: true), curved: true));
        _toStrip = AddEdge(new IllustrationEdge(_model, _stripNode, IllustrationEdge.Curve(_model.Right, new Point(s_strip.Left - 6f, s_strip.Center.Y)), curved: true));
        _flight = AddEdge(new IllustrationEdge(_stripNode, _pointNode,
            IllustrationEdge.Curve(new Point(s_strip.Right + 4f, s_strip.Center.Y), s_plot.Center), curved: true, dashed: true));

        LayoutPoints();
        InvalidateBadgeSurface();
    }

    private VectorSearchIndex IndexFor(IReadOnlyList<VectorSearchDocument> documents)
    {
        var known = _customIndexDocuments;
        bool same = known is not null && known.Length == documents.Count;
        for (int i = 0; same && i < documents.Count; i++)
        {
            same = ReferenceEquals(known![i], documents[i]);
        }
        if (!same || _customIndex is null)
        {
            _customIndexDocuments = documents.ToArray();
            _customIndex = new VectorSearchIndex(_customIndexDocuments);
        }
        return _customIndex;
    }

    private void LayoutPoints()
    {
        var positions = _index.Positions;
        _highlight = new IllustrationValue[positions.Length];
        if (positions.Length == 0)
        {
            _points = Array.Empty<Point>();
            _clusters = Array.Empty<(string, Point)>();
            return;
        }

        double minX = double.PositiveInfinity, maxX = double.NegativeInfinity;
        double minY = double.PositiveInfinity, maxY = double.NegativeInfinity;
        for (int i = 0; i < positions.Length; i++)
        {
            if (positions[i].X < minX) minX = positions[i].X;
            if (positions[i].X > maxX) maxX = positions[i].X;
            if (positions[i].Y < minY) minY = positions[i].Y;
            if (positions[i].Y > maxY) maxY = positions[i].Y;
        }

        var area = new Rect(s_plot.X + 34f, s_plot.Y + 40f, s_plot.Width - 68f, s_plot.Height - 66f);
        _points = new Point[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            _points[i] = Map(positions[i].X, positions[i].Y, minX, maxX, minY, maxY, area);
        }

        var topicGroups = new Dictionary<string, (double SumX, double MinY, int Count)>(StringComparer.Ordinal);
        var topicOrder = new List<string>();
        for (int i = 0; i < _index.Documents.Count; i++)
        {
            string topic = _index.Documents[i].Topic;
            var pt = _points[i];
            if (topicGroups.TryGetValue(topic, out var agg))
            {
                topicGroups[topic] = (agg.SumX + pt.X, Math.Min(agg.MinY, pt.Y), agg.Count + 1);
            }
            else
            {
                topicGroups[topic] = (pt.X, pt.Y, 1);
                topicOrder.Add(topic);
            }
        }
        _clusters = new (string, Point)[topicOrder.Count];
        for (int i = 0; i < topicOrder.Count; i++)
        {
            string topic = topicOrder[i];
            var agg = topicGroups[topic];
            _clusters[i] = (topic, new Point((float)(agg.SumX / agg.Count), (float)(agg.MinY - 16.0)));
        }

        _mapBounds = (minX, maxX, minY, maxY, area);
    }

    private static Point Map(double x, double y, double minX, double maxX, double minY, double maxY, Rect area)
    {
        double fx = maxX - minX < 1e-9 ? 0.5 : (x - minX) / (maxX - minX);
        double fy = maxY - minY < 1e-9 ? 0.5 : (y - minY) / (maxY - minY);
        return new Point((float)(area.X + fx * area.Width), (float)(area.Y + fy * area.Height));
    }

    internal override void BuildScript(IllustrationScript script)
    {
        script.At(0.0, () => StartQuery(EffectiveQueries[_queryIndex % EffectiveQueries.Count]));
    }

    internal override void OnRestart()
    {
        _queryIndex = 0;
        _typeStart = double.NaN;
        ResetQueryVisuals(animate: false);
    }

    internal override void ApplyPoster()
    {
        ShowFinal(EffectiveQueries[0]);
        SetStep(0, _labels.Summary);
    }

    // ---- Story Script -------------------------------------------------------------------------

    private void ResetQueryVisuals(bool animate)
    {
        for (int i = 0; i < Cells; i++)
        {
            if (animate) _cells[i].Tween(0.0, Now, 0.2);
            else _cells[i].Jump(0.0);
        }
        for (int i = 0; i < _highlight.Length; i++)
        {
            if (animate) _highlight[i].Tween(0.0, Now, 0.25);
            else _highlight[i].Jump(0.0);
        }
        for (int i = 0; i < _rows.Length; i++)
        {
            if (animate) _rows[i].Tween(0.0, Now, 0.2);
            else _rows[i].Jump(0.0);
        }
        if (animate)
        {
            _queryShown.Tween(0.0, Now, 0.2);
            _radius.Tween(0.0, Now, 0.2);
        }
        else
        {
            _queryShown.Jump(0.0);
            _radius.Jump(0.0);
        }
        _flight.Shown.Jump(0.0);
        _model.IsBusy = false;
    }

    private void Compute(string query)
    {
        _query = query;
        var vector = VectorSearchIndex.Embed(query);
        _results = _index.Search(vector, _topK);

        _resultIndices = new int[_results.Count];
        _rankTexts = new string[_results.Count];
        _scoreTexts = new string[_results.Count];
        for (int i = 0; i < _results.Count; i++)
        {
            _resultIndices[i] = Math.Max(0, _index.IndexOf(_results[i].Document));
            _rankTexts[i] = _results[i].Rank.ToString(CultureInfo.InvariantCulture);
            _scoreTexts[i] = _results[i].Score.ToString("0.00", CultureInfo.InvariantCulture);
        }
        _typedCount = -1;

        var (minX, maxX, minY, maxY, area) = _mapBounds;
        var (px, py) = _index.Place(_results);
        var point = Map(px, py, minX, maxX, minY, maxY, area);

        float toCenterX = s_plot.Center.X - point.X;
        float toCenterY = s_plot.Center.Y - point.Y;
        float length = MathF.Sqrt(toCenterX * toCenterX + toCenterY * toCenterY);
        if (length > 1f)
        {
            point = new Point(point.X + toCenterX / length * 12f, point.Y + toCenterY / length * 12f);
        }
        _queryPoint = new Point(
            Math.Clamp(point.X, area.Left, area.Right),
            Math.Clamp(point.Y, area.Top, area.Bottom));

        _ringRadius = 14.0;
        for (int i = 0; i < _resultIndices.Length; i++)
        {
            int idx = _resultIndices[i];
            if (idx < _points.Length)
            {
                double dx = _points[idx].X - _queryPoint.X;
                double dy = _points[idx].Y - _queryPoint.Y;
                _ringRadius = Math.Max(_ringRadius, Math.Sqrt(dx * dx + dy * dy) + 8.0);
            }
        }
        _ringRadius = Math.Min(_ringRadius, 110.0);

        // 16-bar random projection of the 256-dim vector
        double max = 1e-9;
        for (int j = 0; j < Cells; j++)
        {
            double value = 0.0;
            for (int i = 0; i < VectorSearchIndex.Dimensions; i++)
            {
                value += vector[i] * Math.Sin((i + 1) * (j + 3) * 0.61);
            }
            _cellTargets[j] = value;
            max = Math.Max(max, Math.Abs(value));
        }
        for (int j = 0; j < Cells; j++)
        {
            _cellTargets[j] /= max;
        }

        _flight.SetRoute(IllustrationEdge.Curve(new Point(s_strip.Right + 4f, s_strip.Center.Y), _queryPoint));
        _pointNode.Bounds = new Rect(_queryPoint.X, _queryPoint.Y, 1f, 1f);
    }

    private void StartQuery(string query)
    {
        var labels = _labels;
        ResetQueryVisuals(animate: true);
        Compute(query);
        _typeStart = Now + 0.25;
        SetStep(0, labels.Typing);

        double typed = 0.25 + query.Length * CharDelay + 0.2;
        After(typed, () =>
        {
            SetStep(1, labels.Embedding);
            _toModel.Active.Tween(0.8, Now, 0.3);
            Spawn(_toModel, 0.5, eased: true);
        });
        After(typed + 0.5, () => _model.IsBusy = true);
        After(typed + 0.95, () =>
        {
            _model.IsBusy = false;
            _toModel.Active.Tween(0.0, Now, 0.4);
            _toStrip.Active.Tween(0.8, Now, 0.3);
            Spawn(_toStrip, 0.3, eased: true);
            for (int j = 0; j < Cells; j++)
            {
                _cells[j].Tween(_cellTargets[j], Now, 0.35, IllustrationEasing.Standard, delay: 0.2 + j * 0.025);
            }
        });
        After(typed + 1.6, () =>
        {
            SetStep(2, labels.Comparing(_index.Documents.Count));
            _toStrip.Active.Tween(0.0, Now, 0.4);
            _flight.Shown.Tween(1.0, Now, 0.2);
            _flight.Active.Jump(0.8);
            Spawn(_flight, 0.7, eased: true);
        });
        After(typed + 2.3, () =>
        {
            _queryShown.Jump(0.0);
            _queryShown.Spring(1.0, Now, ArcMotionPresets.Snappy);
            _flight.Shown.Tween(0.0, Now, 0.4);
            _radius.Tween(_ringRadius, Now, 0.5);
        });
        After(typed + 2.6, () =>
        {
            SetStep(3, labels.Answers(_results.Count));
            for (int r = 0; r < _resultIndices.Length; r++)
            {
                if (_resultIndices[r] < _highlight.Length)
                {
                    _highlight[_resultIndices[r]].Spring(1.0, Now, ArcMotionPresets.Snappy, delay: r * 0.15);
                }
                if (r < _rows.Length)
                {
                    _rows[r].Tween(1.0, Now, 0.3, IllustrationEasing.Enter, delay: 0.15 + r * 0.1);
                }
            }
            ResultsChanged?.Invoke(this, EventArgs.Empty);
            OnResultsChanged?.Invoke(_query, _results);
        });
        After(typed + 2.6 + 0.15 + _results.Count * 0.1 + 2.6, () =>
        {
            _queryIndex++;
            StartQuery(EffectiveQueries[_queryIndex % EffectiveQueries.Count]);
        });
    }

    private void ShowFinal(string query)
    {
        Compute(query);
        _typeStart = double.NegativeInfinity;
        for (int j = 0; j < Cells; j++) _cells[j].Jump(_cellTargets[j]);
        for (int i = 0; i < _highlight.Length; i++) _highlight[i].Jump(0.0);
        for (int r = 0; r < _rows.Length; r++) _rows[r].Jump(r < _resultIndices.Length ? 1.0 : 0.0);
        for (int i = 0; i < _resultIndices.Length; i++)
        {
            if (_resultIndices[i] < _highlight.Length) _highlight[_resultIndices[i]].Jump(1.0);
        }
        _queryShown.Jump(1.0);
        _radius.Jump(_ringRadius);
        _flight.Shown.Jump(0.0);
        SetStep(3, _labels.Answers(_results.Count));
        ResultsChanged?.Invoke(this, EventArgs.Empty);
        OnResultsChanged?.Invoke(_query, _results);
    }

    // ---- Custom Two-Layer Rendering -----------------------------------------------------------

    internal override void RenderUnderlay(DrawingContext dc, TextEngine? textEngine, double scale)
    {
        var p = RendererPalette;
        var plot = new RoundRect(s_plot, 16f);
        dc.FillRoundRect(plot, p.Tint(IllustrationInk.SurfaceMuted, 0.55));
        dc.StrokeRoundRect(plot, p.ColorOf(IllustrationInk.Line), IllustrationRendererPalette.Stroke1);

        dc.Save();
        dc.ClipRoundRect(plot);
        for (int i = 0; i < _clusters.Length; i++)
        {
            var (topic, at) = _clusters[i];
            var text = p.GetText(textEngine, topic, small: true, medium: true);
            if (text is not null)
            {
                p.DrawText(dc, text, new Point(at.X - text.Width * 0.5f, at.Y - text.Height * 0.5f), IllustrationInk.Muted);
            }
        }
        Color dotColor = p.ColorOf(IllustrationInk.StrongLine);
        for (int i = 0; i < _points.Length; i++)
        {
            dc.FillCircle(_points[i], 3f, dotColor);
        }
        dc.Restore();
    }

    internal override void RenderOverlay(DrawingContext dc, TextEngine? textEngine, double scale)
    {
        var p = RendererPalette;
        var box = new RoundRect(s_queryBox, s_queryBox.Height * 0.5f);
        dc.DrawBoxShadow(box, p.RestingShadow);
        dc.FillRoundRect(box, p.ColorOf(IllustrationInk.Surface));
        dc.StrokeRoundRect(box, p.ColorOf(IllustrationInk.Line), IllustrationRendererPalette.Stroke1);
        p.DrawIcon(dc, ArcIcons.Search, new Rect(s_queryBox.X + 14f, s_queryBox.Center.Y - 8f, 16f, 16f), IllustrationInk.Muted);

        int typedCount = TypedCount(Now);
        float textX = s_queryBox.X + 40f;
        float caretX = textX;
        if (typedCount != _typedCount)
        {
            _typedCount = typedCount;
            _typedText = _query.Length > 0 && typedCount > 0 ? _query[..typedCount] : string.Empty;
        }
        if (typedCount > 0)
        {
            var text = p.GetText(textEngine, _typedText, small: false);
            if (text is not null)
            {
                dc.Save();
                dc.ClipRect(new Rect(textX, s_queryBox.Y, s_queryBox.Right - textX - 14f, s_queryBox.Height));
                p.DrawText(dc, text, new Point(textX, s_queryBox.Center.Y - text.Height * 0.5f), IllustrationInk.Foreground);
                dc.Restore();
                caretX = MathF.Min(textX + text.Width + 1f, s_queryBox.Right - 14f);
            }
        }
        _caretX = caretX;

        float mid = s_strip.Center.Y;
        dc.DrawLine(new Point(s_strip.Left, mid), new Point(s_strip.Right, mid), p.ColorOf(IllustrationInk.SubtleLine), IllustrationRendererPalette.Stroke1);

        var headerLayout = p.GetText(textEngine, _header, small: true, medium: true);
        p.DrawText(dc, headerLayout, new Point(14f, ResultsTop), IllustrationInk.Muted);
    }

    private bool IsTyping(double now)
        => !double.IsNaN(_typeStart) && !double.IsNegativeInfinity(_typeStart) && (now - _typeStart) / CharDelay < _query.Length;

    private int TypedCount(double now)
        => double.IsNaN(_typeStart)
            ? 0
            : double.IsNegativeInfinity(_typeStart)
                ? _query.Length
                : (int)Math.Clamp((now - _typeStart) / CharDelay, 0.0, _query.Length);

    private bool CaretVisible(double now)
        => IsTyping(now) || (!IsPoster && now % 1.0 < 0.55);

    internal override bool IsMoving(double now) => TypedCount(now) != _typedCount;

    internal override bool NeedsMotionFrame(double now)
    {
        if (CaretVisible(now) != _caretDrawn || IsTyping(now) || _queryShown.IsMoving(now) || _radius.IsMoving(now))
        {
            return true;
        }
        for (int i = 0; i < _cells.Length; i++)
        {
            if (_cells[i].IsMoving(now)) return true;
        }
        for (int i = 0; i < _rows.Length; i++)
        {
            if (_rows[i].IsMoving(now)) return true;
        }
        for (int i = 0; i < _highlight.Length; i++)
        {
            if (_highlight[i].IsMoving(now)) return true;
        }
        return false;
    }

    internal override void RenderMotionOverlay(DrawingContext dc, TextEngine? textEngine, double scale)
    {
        var p = RendererPalette;
        double now = Now;

        // 1. Scatter plot animated overlay: search radius ring, similarity rays, highlighted neighbors, query beacon
        dc.Save();
        dc.ClipRoundRect(new RoundRect(s_plot, 16f));

        float radius = (float)_radius.Value(now);
        if (radius > 1f)
        {
            var ringRect = new Rect(_queryPoint.X - radius, _queryPoint.Y - radius, radius * 2f, radius * 2f);
            var ringRR = new RoundRect(ringRect, radius);
            dc.FillRoundRect(ringRR, p.Tint(IllustrationInk.Accent, 0.05));
            dc.StrokeRoundRect(ringRR, p.ColorOf(IllustrationInk.Accent), IllustrationRendererPalette.DashedStroke1);
        }

        for (int i = 0; i < _resultIndices.Length; i++)
        {
            int idx = _resultIndices[i];
            if (idx >= _highlight.Length || idx >= _points.Length) continue;
            double h = Math.Clamp(_highlight[idx].Value(now), 0.0, 1.2);
            if (h <= 0.01) continue;

            double lineAlpha = Math.Min(1.0, h);
            dc.DrawLine(_queryPoint, _points[idx], p.Tint(IllustrationInk.Accent, 0.55 * lineAlpha), IllustrationRendererPalette.Stroke1);
            dc.FillCircle(_points[idx], (float)(7.0 * h), p.Tint(IllustrationInk.Accent, 0.2 * lineAlpha));
            dc.FillCircle(_points[idx], (float)(3.0 + 1.2 * h), p.ColorOf(IllustrationInk.Accent));
        }

        double shown = Math.Clamp(_queryShown.Value(now), 0.0, 1.3);
        if (shown > 0.01)
        {
            float r = (float)(5.0 * shown);
            dc.FillCircle(_queryPoint, r * 2.2f, p.Tint(IllustrationInk.Accent, 0.22));
            dc.FillCircle(_queryPoint, r, p.ColorOf(IllustrationInk.Accent));
            var beaconRR = new RoundRect(new Rect(_queryPoint.X - r, _queryPoint.Y - r, r * 2f, r * 2f), r);
            dc.StrokeRoundRect(beaconRR, p.ColorOf(IllustrationInk.Surface), IllustrationRendererPalette.Stroke2);
        }
        dc.Restore();

        // 2. 16-bar bipolar vector projection strip
        float mid = s_strip.Center.Y;
        const float barWidth = 5.5f;
        float pitch = (s_strip.Width - barWidth) / (Cells - 1);
        for (int j = 0; j < Cells; j++)
        {
            double v = Math.Clamp(_cells[j].Value(now), -1.2, 1.2);
            if (Math.Abs(v) < 0.01) continue;
            float barH = (float)(Math.Abs(v) * (s_strip.Height * 0.5 - 2.0));
            float x = s_strip.Left + j * pitch;
            var rect = v > 0.0 ? new Rect(x, mid - barH, barWidth, barH) : new Rect(x, mid, barWidth, barH);
            dc.FillRoundRect(new RoundRect(rect, 1.5f), p.Tint(IllustrationInk.Accent, 0.35 + 0.55 * Math.Min(1.0, Math.Abs(v))));
        }

        // 3. Animated rising Top-K result rows with rank, title, mono cosine score, and similarity bar
        for (int r = 0; r < _results.Count && r < _rows.Length; r++)
        {
            double rowShown = Math.Clamp(_rows[r].Value(now), 0.0, 1.0);
            if (rowShown <= 0.01) continue;

            var result = _results[r];
            float y = ResultsTop + 24f + r * RowHeight + (float)((1.0 - rowShown) * 8.0);

            var rankLayout = p.GetText(textEngine, _rankTexts[r], small: true, medium: false, mono: true);
            p.DrawText(dc, rankLayout, new Point(14f, y), IllustrationInk.Muted, rowShown);

            var scoreLayout = p.GetText(textEngine, _scoreTexts[r], small: true, medium: false, mono: true);
            float scoreW = scoreLayout?.Width ?? 28f;
            p.DrawText(dc, scoreLayout, new Point(334f - scoreW, y), IllustrationInk.Secondary, rowShown);

            var titleLayout = p.GetText(
                textEngine,
                result.Document.Title,
                small: true,
                medium: r == 0,
                mono: false,
                maxWidth: Math.Max(40.0, 334.0 - scoreW - 44.0));
            p.DrawText(dc, titleLayout, new Point(32f, y), IllustrationInk.Foreground, rowShown);

            float titleH = titleLayout?.Height ?? 14f;
            var track = new Rect(32f, y + titleH + 3f, 334f - 32f, 2f);
            dc.FillRoundRect(new RoundRect(track, 1f), p.Tint(IllustrationInk.SubtleLine, rowShown));
            float fillW = track.Width * (float)(Math.Clamp(result.Score, 0.0, 1.0) * rowShown);
            if (fillW > 0.5f)
            {
                dc.FillRoundRect(
                    new RoundRect(new Rect(track.X, track.Y, fillW, track.Height), 1f),
                    p.Tint(IllustrationInk.Accent, 0.75 * rowShown));
            }
        }

        // 4. Blinking accent caret in query box
        _caretDrawn = CaretVisible(now);
        if (_caretDrawn)
        {
            dc.DrawLine(
                new Point(_caretX, s_queryBox.Center.Y - 8f),
                new Point(_caretX, s_queryBox.Center.Y + 8f),
                p.ColorOf(IllustrationInk.Accent),
                IllustrationRendererPalette.Stroke1_5);
        }
    }

    // ---- Interactive Canvas Hit Testing (Document Points, Result Rows, Query Box) -------------

    internal override bool IsScenePointInteractive(Point scenePoint, IllustrationNode? hitNode)
    {
        if (hitNode is not null || s_queryBox.Contains(scenePoint)) return true;
        if (HitTestDocumentPoint(scenePoint) >= 0) return true;
        if (HitTestResultRow(scenePoint) >= 0) return true;
        return false;
    }

    internal override void OnSceneClick(Point scenePoint, IllustrationNode? hitNode)
    {
        if (s_queryBox.Contains(scenePoint))
        {
            CycleNextQuery();
            return;
        }
        int docIdx = HitTestDocumentPoint(scenePoint);
        if (docIdx >= 0 && docIdx < _index.Documents.Count)
        {
            Search(_index.Documents[docIdx].Title);
            return;
        }
        int rowIdx = HitTestResultRow(scenePoint);
        if (rowIdx >= 0 && rowIdx < _results.Count)
        {
            Search(_results[rowIdx].Document.Title);
        }
    }

    private int HitTestDocumentPoint(Point p)
    {
        if (!s_plot.Contains(p)) return -1;
        int best = -1;
        float bestDistSq = 12f * 12f;
        for (int i = 0; i < _points.Length; i++)
        {
            float dx = _points[i].X - p.X;
            float dy = _points[i].Y - p.Y;
            float d2 = dx * dx + dy * dy;
            if (d2 <= bestDistSq)
            {
                bestDistSq = d2;
                best = i;
            }
        }
        return best;
    }

    private int HitTestResultRow(Point p)
    {
        if (p.X < 14f || p.X > 334f) return -1;
        for (int r = 0; r < _results.Count && r < _rows.Length; r++)
        {
            float y = ResultsTop + 24f + r * RowHeight;
            if (p.Y >= y - 2f && p.Y <= y + RowHeight - 2f)
            {
                return r;
            }
        }
        return -1;
    }

    // ---- Static Backward-Compatible Helpers (now backed by real 256-dim VectorSearchIndex) ----

    /// <summary>Computes cosine-similarity ranked Top-K results for <paramref name="query"/>.</summary>
    public static IReadOnlyList<VectorSearchResult> RankDocuments(
        string query,
        IReadOnlyList<VectorSearchDocument> documents,
        int topK)
    {
        if (documents is null || documents.Count == 0)
        {
            return Array.Empty<VectorSearchResult>();
        }
        var qVec = VectorSearchIndex.Embed(query);
        var scored = new (int Index, VectorSearchDocument Doc, double Score)[documents.Count];
        for (int i = 0; i < documents.Count; i++)
        {
            var d = documents[i];
            var dVec = VectorSearchIndex.Embed($"{d.Title} {d.Topic} {d.Keywords}");
            scored[i] = (i, d, VectorSearchIndex.Cosine(qVec, dVec));
        }
        Array.Sort(scored, static (a, b) =>
        {
            int cmp = b.Score.CompareTo(a.Score);
            return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
        });
        int take = Math.Clamp(topK, 1, documents.Count);
        var results = new VectorSearchResult[take];
        for (int i = 0; i < take; i++)
        {
            results[i] = new VectorSearchResult(scored[i].Doc, scored[i].Score, i + 1);
        }
        return results;
    }

    /// <summary>Deterministic 256-dimension signed hashed word + trigram L2-normalized embedding.</summary>
    public static double[] Embed(string text) => VectorSearchIndex.Embed(text);

    /// <summary>Cosine similarity between two L2-normalized vectors.</summary>
    public static double Cosine(double[] a, double[] b) => VectorSearchIndex.Cosine(a, b);

    private static IReadOnlyList<VectorSearchDocument> CreateDefaultDocuments()
    {
        const string billing = "billing payment invoice charge";
        const string accounts = "account workspace profile member";
        const string shipping = "shipping delivery order carrier";
        const string security = "security login password device";
        return
        [
            new("Refund policy for annual plans", "Billing", billing),
            new("Update your payment method", "Billing", billing),
            new("Download invoices and receipts", "Billing", billing),
            new("Change your billing currency", "Billing", billing),
            new("Cancel or pause a subscription", "Billing", billing),
            new("Why was I charged twice?", "Billing", billing),
            new("Switch from monthly to annual billing", "Billing", billing),
            new("Apply a discount code", "Billing", billing),
            new("Invite teammates to your workspace", "Accounts", accounts),
            new("Change your email address", "Accounts", accounts),
            new("Transfer account ownership", "Accounts", accounts),
            new("Delete your account", "Accounts", accounts),
            new("Manage roles and permissions", "Accounts", accounts),
            new("Merge duplicate accounts", "Accounts", accounts),
            new("Update your profile and avatar", "Accounts", accounts),
            new("Leave a workspace", "Accounts", accounts),
            new("Track a delayed package", "Shipping", shipping),
            new("Change a delivery address", "Shipping", shipping),
            new("International shipping times", "Shipping", shipping),
            new("Return a damaged order", "Shipping", shipping),
            new("Schedule a pickup with the carrier", "Shipping", shipping),
            new("Shipping rates by region", "Shipping", shipping),
            new("Missing items in a package", "Shipping", shipping),
            new("Hold a package at a pickup point", "Shipping", shipping),
            new("Reset two-factor authentication", "Security", security),
            new("Change your password", "Security", security),
            new("Review active sessions and devices", "Security", security),
            new("Set up single sign-on", "Security", security),
            new("Recover a locked account", "Security", security),
            new("Report a suspicious login", "Security", security),
            new("Create recovery codes", "Security", security),
            new("Use passkeys to sign in", "Security", security),
        ];
    }
}
