using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc;

/// <summary>A source of events in a <see cref="DataFlow"/> (name/title and an optional short detail line).</summary>
public sealed record DataFlowSource(string Name, string? Detail = null)
{
    /// <summary>Alias for <see cref="Name"/> matching official <c>TKCode.Arc.DataFlowSource.Title</c>.</summary>
    public string Title => Name;
}

/// <summary>Every visible word of a <see cref="DataFlow"/> (override for another language or domain).</summary>
public sealed class DataFlowLabels
{
    public string Stream { get; init; } = "Event stream";
    public string StreamDetail { get; init; } = "buffered";
    public string Transform { get; init; } = "Transform";
    public string TransformDetail { get; init; } = "validate · enrich";
    public string Warehouse { get; init; } = "Warehouse";
    public string WarehouseDetail { get; init; } = "columnar";
    public string Realtime { get; init; } = "Dashboards";
    public string RealtimeDetail { get; init; } = "streaming";
    public Func<int, string> EventsPerSecond { get; init; } = static n => $"{n} events/s";
    public Func<long, string> Rows { get; init; } = static n => $"{n.ToString("N0", CultureInfo.InvariantCulture)} rows";
    public Func<long, string> Updates { get; init; } = static n => $"{n.ToString("N0", CultureInfo.InvariantCulture)} updates";
    public Func<int, string> Ingest { get; init; } = static sources => $"Events stream in from {sources} sources and are buffered";
    public string TransformStep { get; init; } = "Each batch is validated and enriched; bad events are filtered out";
    public string StoreStep { get; init; } = "Clean events land in the warehouse and update live dashboards";
    public string Summary { get; init; } = "Events from every source are buffered, validated in batches and written to the warehouse and live dashboards";
}

/// <summary>
/// An animated data pipeline matching official <c>TKCode.Arc.DataFlow</c> 1:1: events leave their sources,
/// queue up in an event stream (with live buffer meter), are validated and enriched in batches (with a spinning
/// busy indicator and red filtered drops), and land in a columnar warehouse with live dashboard fan-out.
/// Clicking any stage highlights that step or emits a burst from a source node.
/// </summary>
public sealed partial class DataFlow : Illustration
{
    /// <summary>The sources shown when <see cref="Sources"/> is not set.</summary>
    public static readonly IReadOnlyList<DataFlowSource> DefaultSources =
    [
        new("Web app", "page views"),
        new("Mobile", "taps · sessions"),
        new("Webhooks", "partner events"),
    ];

    private const double SceneW = 844.0;
    private const double SceneH = 264.0;
    private const double BatchInterval = 1.0;
    private const int BatchSize = 8;
    private const int BufferCapacity = 24;

    private static readonly SvgDocument[] s_sourceIcons =
    [
        ArcIcons.Laptop,
        ArcIcons.Smartphone,
        IllustrationGlyphs.Webhook,
        ArcIcons.Server,
    ];

    private double _eventsPerSecond = 18.0;
    private double _filterRatio = 0.14;
    private DataFlowLabels _labels = new();

    private IReadOnlyList<DataFlowSource>? _lastSourcesRef;
    private int _lastSourcesCount = -1;
    private DataFlowLabels? _lastLabelsRef;

    private readonly List<IllustrationEdge> _sourceEdges = new();
    private readonly List<IllustrationNode> _sourceNodes = new();
    private IllustrationNode _stream = null!;
    private IllustrationNode _transform = null!;
    private IllustrationNode _warehouse = null!;
    private IllustrationNode _realtime = null!;
    private IllustrationEdge _toTransform = null!;
    private IllustrationEdge _toWarehouse = null!;
    private IllustrationEdge _toRealtime = null!;
    private IllustrationLabel _rate = null!;
    private IllustrationLabel _rowsLabel = null!;
    private IllustrationLabel _updatesLabel = null!;
    private IllustrationRandom _random = new(0x5EED);
    private double _spawnClock;
    private double _batchClock;
    private double _rateClock;
    private double _nextSpawn;
    private double _arrivalRate;
    private int _arrivedSinceSample;
    private int _buffer;
    private int _batchInFlight;
    private int _sequence;
    private long _rows;
    private long _filtered;
    private long _updates;

    /// <summary>How many events per second the sources emit (clamped to 1–60; default 18).</summary>
    public double EventsPerSecond
    {
        get => _eventsPerSecond;
        set => _eventsPerSecond = double.IsFinite(value) ? Math.Clamp(value, 1.0, 60.0) : 18.0;
    }

    /// <summary>Share of events the transform filters out (clamped to 0–0.5; default 0.14).</summary>
    public double FilterRatio
    {
        get => _filterRatio;
        set => _filterRatio = double.IsFinite(value) ? Math.Clamp(value, 0.0, 0.5) : 0.14;
    }

    /// <summary>The event sources (1–4); defaults to Web app, Mobile, and Webhooks.</summary>
    public IReadOnlyList<DataFlowSource>? Sources { get; set; }

    /// <summary>Node titles, details and caption text of the diagram; set to rename or localize the scene.</summary>
    public DataFlowLabels Labels
    {
        get => _labels;
        set => _labels = value ?? new DataFlowLabels();
    }

    /// <summary>Events written to the warehouse since the story started.</summary>
    public long RowsStored => _rows;

    /// <summary>Events filtered out by the transform.</summary>
    public long EventsFiltered => _filtered;

    /// <summary>Live dashboard updates delivered since the story started.</summary>
    public long DashboardUpdates => _updates;

    public override int StepCount => 3;

    protected override string SlotName => "arc-illustration-data-flow";

    protected override string DefaultAccessibleLabel => "Data flow illustration";

    protected override string EffectiveTitle => Title ?? "Event data pipeline";

    protected override bool HasDynamicBadge => true;

    protected override string? DynamicBadgeText
        => !string.IsNullOrEmpty(Badge)
            ? Badge
            : _labels.EventsPerSecond((int)Math.Round(_arrivalRate > 0 ? _arrivalRate : _eventsPerSecond));

    internal override bool UsesSceneGraph => true;

    internal override double SceneWidth => SceneW;

    internal override double SceneHeight => SceneH;

    private IReadOnlyList<DataFlowSource> EffectiveSources
    {
        get
        {
            var sources = Sources is { Count: > 0 } list ? list : DefaultSources;
            if (sources.Count <= 4) return sources;
            var capped = new DataFlowSource[4];
            for (int i = 0; i < 4; i++) capped[i] = sources[i];
            return capped;
        }
    }

    protected override void SyncSubclassProps()
    {
        int srcCount = Sources?.Count ?? -1;
        bool needRebuild = _lastLabelsRef is not null
            && (!ReferenceEquals(_lastSourcesRef, Sources)
                || _lastSourcesCount != srcCount
                || !ReferenceEquals(_lastLabelsRef, _labels));

        _lastSourcesRef = Sources;
        _lastSourcesCount = srcCount;
        _lastLabelsRef = _labels;

        if (needRebuild)
        {
            RebuildScene();
        }
    }

    internal override void BuildScene()
    {
        var labels = _labels;
        var sources = EffectiveSources;
        const float nodeWidth = 150f;
        const float nodeHeight = 52f;
        const float gap = 72f;
        float centerY = (float)(SceneH * 0.5 - 8.0);
        const float x0 = 14f;
        float x1 = x0 + nodeWidth + gap;
        float x2 = x1 + nodeWidth + gap;
        float x3 = x2 + nodeWidth + gap;

        _sourceEdges.Clear();
        _sourceNodes.Clear();

        _stream = AddNode(new IllustrationNode(
            "stream",
            new Rect(x1, centerY - nodeHeight * 0.5f, nodeWidth, nodeHeight),
            ArcIcons.Layers,
            labels.Stream,
            labels.StreamDetail));
        _stream.Meter.Jump(0.0);

        float spacing = sources.Count switch { 1 => 0f, 2 => 92f, 3 => 74f, _ => 60f };
        for (int i = 0; i < sources.Count; i++)
        {
            float y = centerY + (float)((i - (sources.Count - 1) * 0.5) * spacing);
            var node = AddNode(new IllustrationNode(
                $"source{i}",
                new Rect(x0, y - nodeHeight * 0.5f, nodeWidth, nodeHeight),
                s_sourceIcons[i % s_sourceIcons.Length],
                sources[i].Name,
                sources[i].Detail));
            _sourceNodes.Add(node);
            _sourceEdges.Add(AddEdge(new IllustrationEdge(node, _stream, IllustrationEdge.Curve(node.Right, _stream.Left), curved: true)));
        }

        _transform = AddNode(new IllustrationNode(
            "transform",
            new Rect(x2, centerY - nodeHeight * 0.5f, nodeWidth, nodeHeight),
            IllustrationGlyphs.Workflow,
            labels.Transform,
            labels.TransformDetail));

        _warehouse = AddNode(new IllustrationNode(
            "warehouse",
            new Rect(x3, centerY - 66f - nodeHeight * 0.5f, nodeWidth, nodeHeight),
            ArcIcons.Database,
            labels.Warehouse,
            labels.WarehouseDetail));

        _realtime = AddNode(new IllustrationNode(
            "realtime",
            new Rect(x3, centerY + 56f - nodeHeight * 0.5f, nodeWidth, nodeHeight),
            ArcIcons.Activity,
            labels.Realtime,
            labels.RealtimeDetail));

        _toTransform = AddEdge(new IllustrationEdge(_stream, _transform, IllustrationEdge.Curve(_stream.Right, _transform.Left), curved: true));
        _toWarehouse = AddEdge(new IllustrationEdge(_transform, _warehouse, IllustrationEdge.Curve(_transform.Right, _warehouse.Left), curved: true));
        _toRealtime = AddEdge(new IllustrationEdge(_transform, _realtime, IllustrationEdge.Curve(_transform.Right, _realtime.Left), curved: true));

        _rate = AddLabel(new IllustrationLabel(new Point(_stream.Center.X, _stream.Bounds.Bottom + 10f), string.Empty) { Align = 0, IsMono = true });
        _rowsLabel = AddLabel(new IllustrationLabel(new Point(_warehouse.Center.X, _warehouse.Bounds.Bottom + 8f), string.Empty) { Align = 0, IsMono = true });
        _updatesLabel = AddLabel(new IllustrationLabel(new Point(_realtime.Center.X, _realtime.Bounds.Bottom + 8f), string.Empty) { Align = 0, IsMono = true });
    }

    internal override void BuildScript(IllustrationScript script)
    {
        var labels = _labels;
        script.At(0.0, () =>
        {
            SetStep(0, labels.Ingest(EffectiveSources.Count));
            Highlight(0);
        });
        script.At(2.2, () =>
        {
            SetStep(1, labels.TransformStep);
            Highlight(1);
        });
        script.At(4.4, () =>
        {
            SetStep(2, labels.StoreStep);
            Highlight(2);
        });
        script.Length = 6.6;
    }

    private void Highlight(int step)
    {
        for (int i = 0; i < _sourceEdges.Count; i++)
        {
            _sourceEdges[i].Active.Tween(step == 0 ? 0.7 : 0.0, Now, 0.4);
        }
        _toTransform.Active.Tween(step == 1 ? 0.7 : 0.0, Now, 0.4);
        _toWarehouse.Active.Tween(step == 2 ? 0.7 : 0.0, Now, 0.4);
        _toRealtime.Active.Tween(step == 2 ? 0.7 : 0.0, Now, 0.4);
        _stream.Emphasis.Tween(step == 0 ? 0.6 : 0.0, Now, 0.3);
        _transform.Emphasis.Tween(step == 1 ? 0.6 : 0.0, Now, 0.3);
        _warehouse.Emphasis.Tween(step == 2 ? 0.6 : 0.0, Now, 0.3);
    }

    internal override void OnRestart()
    {
        _random = new IllustrationRandom(0x5EED);
        _spawnClock = _batchClock = _rateClock = 0.0;
        _nextSpawn = 0.0;
        _arrivalRate = _eventsPerSecond;
        _arrivedSinceSample = 0;
        _buffer = 0;
        _batchInFlight = 0;
        _sequence = 0;
        _rows = 1240;
        _filtered = 0;
        _updates = 312;
        _stream.Meter.Jump(0.0);
        UpdateReadouts();
    }

    internal override void ApplyPoster()
    {
        var labels = _labels;
        SetStep(0, labels.Summary);
        for (int i = 0; i < Edges.Count; i++)
        {
            var edge = Edges[i];
            edge.Active.Jump(0.55);
            // Still midpoint packets illustrate flow direction under reduced/off motion.
            Spawn(edge, 1.0, delay: -0.5);
        }
        _stream.Meter.Jump(0.4);
        _arrivalRate = _eventsPerSecond;
        _rate.Text = labels.EventsPerSecond((int)Math.Round(_eventsPerSecond));
        _rowsLabel.Text = labels.Rows(12_480);
        _updatesLabel.Text = labels.Updates(3_120);
        InvalidateBadgeSurface();
    }

    internal override void OnSceneTick(double dt)
    {
        // Sources emit jittered packets at 1 / EventsPerSecond
        _spawnClock += dt;
        while (_spawnClock >= _nextSpawn)
        {
            _spawnClock -= _nextSpawn;
            double interval = 1.0 / _eventsPerSecond;
            _nextSpawn = interval * (0.5 + _random.NextDouble());
            double pick = _random.NextDouble();
            int index = 0;
            double weight = 0.5;
            while (index < _sourceEdges.Count - 1 && pick > weight)
            {
                index++;
                weight += (1.0 - weight) * 0.6;
            }
            if (index < _sourceEdges.Count)
            {
                Spawn(_sourceEdges[index], 0.9 + 0.2 * _random.NextDouble());
            }
        }

        // Transform pulls a batch once per second
        _batchClock += dt;
        if (_batchClock >= BatchInterval)
        {
            _batchClock -= BatchInterval;
            int take = Math.Min(_buffer, BatchSize);
            if (take > 0)
            {
                _buffer -= take;
                _batchInFlight += take;
                _transform.IsBusy = true;
                for (int k = 0; k < take; k++)
                {
                    Spawn(_toTransform, 0.55, delay: k * 0.06, tag: 1);
                }
                _stream.Meter.Tween(_buffer / (double)BufferCapacity, Now, 0.3);
            }
        }

        // Smoothed throughput readout refreshed twice per second
        _rateClock += dt;
        if (_rateClock >= 0.5)
        {
            _arrivalRate = _arrivalRate * 0.6 + (_arrivedSinceSample / _rateClock) * 0.4;
            _arrivedSinceSample = 0;
            _rateClock = 0.0;
            UpdateReadouts();
            InvalidateBadgeSurface();
        }
    }

    internal override void OnPacketArrived(IllustrationEdge edge, int tag, IllustrationTone tone)
    {
        if (ReferenceEquals(edge.To, _stream))
        {
            _arrivedSinceSample++;
            _buffer = Math.Min(BufferCapacity, _buffer + 1);
            _stream.Meter.Tween(_buffer / (double)BufferCapacity, Now, 0.2);
        }
        else if (ReferenceEquals(edge, _toTransform))
        {
            _batchInFlight = Math.Max(0, _batchInFlight - 1);
            _transform.IsBusy = _batchInFlight > 0;
            _sequence++;
            if (_random.NextDouble() < _filterRatio)
            {
                _filtered++;
                Spawn(_toWarehouse, 0.7, IllustrationTone.Danger, dropAt: 0.3);
                return;
            }
            Spawn(_toWarehouse, 0.7, tag: 2);
            if (_sequence % 3 == 0)
            {
                Spawn(_toRealtime, 0.7, IllustrationTone.Success, tag: 3);
            }
        }
        else if (ReferenceEquals(edge, _toWarehouse) && tag == 2)
        {
            _rows++;
        }
        else if (ReferenceEquals(edge, _toRealtime) && tag == 3)
        {
            _updates++;
        }
    }

    internal override void OnSceneClick(Point scenePoint, IllustrationNode? hitNode)
    {
        if (hitNode is null) return;

        // Clicking a source emits a visible burst into the stream; clicking a stage inspects that step.
        for (int i = 0; i < _sourceNodes.Count; i++)
        {
            if (ReferenceEquals(_sourceNodes[i], hitNode))
            {
                if (!IsPoster)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        Spawn(_sourceEdges[i], 0.75, IllustrationTone.Accent, delay: k * 0.08);
                    }
                }
                SetStep(0, _labels.Ingest(EffectiveSources.Count));
                Highlight(0);
                NotifySceneMutated();
                return;
            }
        }

        if (ReferenceEquals(hitNode, _stream))
        {
            SetStep(0, _labels.Ingest(EffectiveSources.Count));
            Highlight(0);
            NotifySceneMutated();
        }
        else if (ReferenceEquals(hitNode, _transform))
        {
            SetStep(1, _labels.TransformStep);
            Highlight(1);
            NotifySceneMutated();
        }
        else if (ReferenceEquals(hitNode, _warehouse) || ReferenceEquals(hitNode, _realtime))
        {
            SetStep(2, _labels.StoreStep);
            Highlight(2);
            NotifySceneMutated();
        }
    }

    private void UpdateReadouts()
    {
        var labels = _labels;
        _rate.Text = labels.EventsPerSecond((int)Math.Round(_arrivalRate));
        _rowsLabel.Text = labels.Rows(_rows);
        _updatesLabel.Text = labels.Updates(_updates);
    }
}
