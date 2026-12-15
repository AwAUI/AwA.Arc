using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>How a <see cref="TraceService"/> mark is drawn.</summary>
internal enum ObservabilityTraceIconKind
{
    /// <summary>No icon: the first letter of the label.</summary>
    Initial,

    /// <summary>A parsed SVG (path data tinted in the service color, or inline SVG markup) painted on the stage.</summary>
    Vector,

    /// <summary>An image URL / file / resource (full color logo) placed over the stage.</summary>
    Image,

    /// <summary>Arbitrary node content placed over the stage.</summary>
    Content,
}

/// <summary>
/// The immutable story behind an <see cref="ObservabilityTrace"/>: spans ordered as a tree, the slow pick, the service map
/// graph and the story times (in seconds at speed 1) at which the playhead reaches each span's start and end.
/// Everything the stage paints is a pure function of the story time and this model.
/// </summary>
internal sealed class ObservabilityTraceModel
{
    /// <summary>Seconds the playhead takes to sweep the trace at speed 1.</summary>
    internal const double SweepSec = 4.6;

    /// <summary>Seconds the settled trace (slow span and failure highlighted) holds.</summary>
    internal const double HoldSec = 3.5;

    /// <summary>Seconds the rows take to leave, top to bottom.</summary>
    internal const double ExitSec = 1.4;

    /// <summary>One full loop at speed 1 (about 9.5 s).</summary>
    internal const double LoopSec = SweepSec + HoldSec + ExitSec;

    /// <summary>Seconds a packet takes along a service map edge.</summary>
    internal const double PacketSec = 0.5;

    /// <summary>Fraction of the sweep spent easing in (and out) at both ends; the middle runs at trace speed.</summary>
    private const double EaseEdge = 0.1;

    internal sealed class Row
    {
        public required TraceSpan Span;
        public required int Depth;
        public required int Parent;
        public required int Service;
        public required double SelfMs;
        public required bool Failed;
        public required string? Badge;
        public required string DurationText;
        public bool IsSlow;

        /// <summary>"Slow 520 ms" chip text for the slow span; null otherwise.</summary>
        public string? SlowChipText;

        /// <summary>Span start / end in ms relative to the trace start.</summary>
        public double StartMs;
        public double EndMs;

        /// <summary>Story seconds at which the playhead reaches the span start / end.</summary>
        public double TStart;
        public double TEnd;
    }

    internal sealed class Service
    {
        public required string Id;
        public required string Label;
        public required string? Detail;
        public required Color? Color;
        public required ObservabilityTraceIconKind IconKind;
        public SvgDocument? Vector;
        public string? ImageSource;
        public Node? Content;
        public int Layer;
        public int IndexInLayer;
        public int SpanCount;
        public double BusyMs;
        public bool HasError;
        public bool OnSlowPath;

        /// <summary>Story seconds at which the first request reaches this service.</summary>
        public double LitTime = double.PositiveInfinity;
    }

    internal sealed class Edge
    {
        public required int From;
        public required int To;
        public bool OnSlowPath;
        public bool HasError;
        public double FirstTime = double.PositiveInfinity;
    }

    internal readonly record struct Packet(int Edge, double TStart, int Row);

    public readonly List<Row> Rows = [];
    public readonly List<Service> Services = [];
    public readonly List<Edge> Edges = [];
    public readonly List<Packet> Packets = [];
    public double TotalMs = 1.0;
    public int SlowRow = -1;
    public int LayerCount = 1;
    public int MaxPerLayer = 1;
    public bool HasOverlayIcons;
    public string MetaText = string.Empty;
    public string MidText = string.Empty;
    public string TotalText = string.Empty;

    public static ObservabilityTraceModel Build(
        IReadOnlyList<TraceSpan> spans,
        IReadOnlyList<TraceService> services,
        ObservabilityTraceLabels labels)
    {
        var model = new ObservabilityTraceModel();
        var byId = new Dictionary<string, TraceSpan>(StringComparer.Ordinal);
        var children = new Dictionary<string, List<TraceSpan>>(StringComparer.Ordinal);
        var roots = new List<TraceSpan>();
        double minStart = double.PositiveInfinity;
        double maxEnd = 0.0;

        for (int i = 0; i < spans.Count; i++)
        {
            var s = spans[i];
            if (s is null || string.IsNullOrEmpty(s.Id) || byId.ContainsKey(s.Id)) continue;
            byId[s.Id] = s;
            minStart = Math.Min(minStart, SafeMs(s.StartMs));
            maxEnd = Math.Max(maxEnd, SafeMs(s.StartMs) + Math.Max(0.0, SafeMs(s.DurationMs)));
        }

        foreach (var s in byId.Values)
        {
            if (string.IsNullOrEmpty(s.ParentId) || !byId.ContainsKey(s.ParentId!) || s.ParentId == s.Id)
            {
                roots.Add(s);
            }
            else
            {
                if (!children.TryGetValue(s.ParentId!, out var list))
                {
                    list = [];
                    children[s.ParentId!] = list;
                }
                list.Add(s);
            }
        }

        // Ordered as a tree by parent, then by start (stable for ties).
        Comparison<TraceSpan> byStart = (a, b) => SafeMs(a.StartMs).CompareTo(SafeMs(b.StartMs));
        StableSort(roots, byStart);
        foreach (var list in children.Values) StableSort(list, byStart);

        var serviceMeta = new Dictionary<string, TraceService>(StringComparer.Ordinal);
        for (int i = 0; i < services.Count; i++)
        {
            if (services[i] is { Id: { Length: > 0 } id } svc && !serviceMeta.ContainsKey(id)) serviceMeta[id] = svc;
        }

        var serviceIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        var rowIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        double origin = double.IsFinite(minStart) ? minStart : 0.0;
        model.TotalMs = Math.Max(1.0, maxEnd - origin);

        void Visit(TraceSpan s, int depth, int parentRow)
        {
            if (rowIndex.ContainsKey(s.Id)) return;
            int svc = ServiceFor(model, serviceIndex, serviceMeta, s.Service ?? string.Empty, depth);
            double dur = Math.Max(0.0, SafeMs(s.DurationMs));
            bool failed = s.Failed || s.Error is not null;
            string? badge = failed ? (string.IsNullOrWhiteSpace(s.Error) ? labels.Error : s.Error) : null;
            var row = new Row
            {
                Span = s,
                Depth = depth,
                Parent = parentRow,
                Service = svc,
                SelfMs = dur - ChildCoverage(s, children),
                Failed = failed,
                Badge = badge,
                DurationText = FormatMs(dur),
            };
            rowIndex[s.Id] = model.Rows.Count;
            model.Rows.Add(row);
            int me = model.Rows.Count - 1;
            if (children.TryGetValue(s.Id, out var kids))
            {
                for (int k = 0; k < kids.Count; k++) Visit(kids[k], depth + 1, me);
            }
        }

        for (int i = 0; i < roots.Count; i++) Visit(roots[i], 0, -1);
        // Cycles (a -> b -> a) never reach a root; show them flat rather than dropping them.
        foreach (var s in byId.Values) Visit(s, 0, -1);

        // Story times: shift spans so the trace starts at 0 and map ms onto the eased playhead.
        for (int i = 0; i < model.Rows.Count; i++)
        {
            var r = model.Rows[i];
            double start = SafeMs(r.Span.StartMs) - origin;
            double end = start + Math.Max(0.0, SafeMs(r.Span.DurationMs));
            r.StartMs = start;
            r.EndMs = end;
            r.TStart = SweepSec * InverseEase(start / model.TotalMs);
            r.TEnd = SweepSec * InverseEase(end / model.TotalMs);
        }

        // The slow span: an explicit Slow wins, otherwise the span with the most time of its own.
        int slow = -1;
        double best = double.NegativeInfinity;
        for (int i = 0; i < model.Rows.Count; i++)
        {
            if (model.Rows[i].Span.Slow)
            {
                slow = i;
                break;
            }
            if (model.Rows[i].SelfMs > best)
            {
                best = model.Rows[i].SelfMs;
                slow = i;
            }
        }
        model.SlowRow = slow;
        if (slow >= 0)
        {
            model.Rows[slow].IsSlow = true;
            model.Rows[slow].SlowChipText = string.Concat(labels.Slow, " ", model.Rows[slow].DurationText);
        }

        // Per-service tallies and failures.
        for (int i = 0; i < model.Rows.Count; i++)
        {
            var r = model.Rows[i];
            var svc = model.Services[r.Service];
            svc.SpanCount++;
            svc.BusyMs += Math.Max(0.0, SafeMs(r.Span.DurationMs));
            if (r.Failed) svc.HasError = true;
            if (r.Parent < 0) svc.LitTime = Math.Min(svc.LitTime, r.TStart);
        }

        // Edges + packets: every call that crosses into another service carries a packet.
        var edgeIndex = new Dictionary<(int, int), int>();
        for (int i = 0; i < model.Rows.Count; i++)
        {
            var r = model.Rows[i];
            if (r.Parent < 0) continue;
            int from = model.Rows[r.Parent].Service;
            int to = r.Service;
            if (from == to)
            {
                model.Services[to].LitTime = Math.Min(model.Services[to].LitTime, r.TStart);
                continue;
            }
            if (!edgeIndex.TryGetValue((from, to), out int e))
            {
                e = model.Edges.Count;
                edgeIndex[(from, to)] = e;
                model.Edges.Add(new Edge { From = from, To = to });
            }
            var edge = model.Edges[e];
            edge.FirstTime = Math.Min(edge.FirstTime, r.TStart);
            if (r.Failed) edge.HasError = true;
            model.Packets.Add(new Packet(e, r.TStart, i));
            model.Services[to].LitTime = Math.Min(model.Services[to].LitTime, r.TStart + PacketSec);
        }

        // The path to the slow span's service: its ancestor chain.
        if (slow >= 0)
        {
            int cur = slow;
            int guard = 0;
            while (cur >= 0 && guard++ < 256)
            {
                var r = model.Rows[cur];
                model.Services[r.Service].OnSlowPath = true;
                if (r.Parent >= 0)
                {
                    int from = model.Rows[r.Parent].Service;
                    if (from != r.Service && edgeIndex.TryGetValue((from, r.Service), out int e))
                    {
                        model.Edges[e].OnSlowPath = true;
                    }
                }
                cur = r.Parent;
            }
        }

        // Map layers (columns by call depth), at most 5 so the map stays small.
        var perLayer = new Dictionary<int, int>();
        int maxLayer = 0;
        for (int i = 0; i < model.Services.Count; i++)
        {
            var svc = model.Services[i];
            svc.Layer = Math.Min(svc.Layer, 4);
            perLayer.TryGetValue(svc.Layer, out int n);
            svc.IndexInLayer = n;
            perLayer[svc.Layer] = n + 1;
            maxLayer = Math.Max(maxLayer, svc.Layer);
        }
        // Compact empty layers (e.g. a service first seen at depth 3 whose parents share a service).
        var remap = new Dictionary<int, int>();
        int next = 0;
        for (int l = 0; l <= maxLayer; l++)
        {
            if (perLayer.ContainsKey(l)) remap[l] = next++;
        }
        model.LayerCount = Math.Max(1, next);
        model.MaxPerLayer = 1;
        foreach (var kv in perLayer) model.MaxPerLayer = Math.Max(model.MaxPerLayer, kv.Value);
        for (int i = 0; i < model.Services.Count; i++)
        {
            model.Services[i].Layer = remap.TryGetValue(model.Services[i].Layer, out int l) ? l : 0;
            if (model.Services[i].IconKind is ObservabilityTraceIconKind.Image or ObservabilityTraceIconKind.Content)
            {
                model.HasOverlayIcons = true;
            }
        }

        model.MetaText = string.Concat(
            model.Rows.Count.ToString(CultureInfo.InvariantCulture), " ", labels.Spans, " · ",
            model.Services.Count.ToString(CultureInfo.InvariantCulture), " ", labels.Services);
        model.MidText = FormatMs(model.TotalMs * 0.5);
        model.TotalText = FormatMs(model.TotalMs);
        return model;
    }

    private static int ServiceFor(
        ObservabilityTraceModel model,
        Dictionary<string, int> index,
        Dictionary<string, TraceService> meta,
        string id,
        int depth)
    {
        if (index.TryGetValue(id, out int existing))
        {
            var svc = model.Services[existing];
            svc.Layer = Math.Min(svc.Layer, depth);
            return existing;
        }

        meta.TryGetValue(id, out var m);
        string label = !string.IsNullOrWhiteSpace(m?.Label) ? m!.Label : (id.Length > 0 ? id : "service");
        var service = new Service
        {
            Id = id,
            Label = label,
            Detail = m?.Detail,
            Color = m?.Color,
            IconKind = ObservabilityTraceIconKind.Initial,
            Layer = depth,
        };

        if (m?.IconContent is { } content)
        {
            service.IconKind = ObservabilityTraceIconKind.Content;
            service.Content = content;
        }
        else if (!string.IsNullOrWhiteSpace(m?.Icon))
        {
            string icon = m!.Icon!.Trim();
            if (icon.StartsWith("<svg", StringComparison.OrdinalIgnoreCase))
            {
                if (SvgDocument.TryParse(icon, out var doc, out _) && doc is not null)
                {
                    service.IconKind = ObservabilityTraceIconKind.Vector;
                    service.Vector = doc;
                }
            }
            else if (IsPathData(icon))
            {
                string markup = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\"><path fill=\"currentColor\" d=\""
                    + SecurityElement.Escape(icon) + "\"/></svg>";
                if (SvgDocument.TryParse(markup, out var doc, out _) && doc is not null)
                {
                    service.IconKind = ObservabilityTraceIconKind.Vector;
                    service.Vector = doc;
                }
            }
            else
            {
                service.IconKind = ObservabilityTraceIconKind.Image;
                service.ImageSource = icon;
            }
        }

        index[id] = model.Services.Count;
        model.Services.Add(service);
        return model.Services.Count - 1;
    }

    /// <summary>SVG path data: starts with a move command and holds only commands, numbers and separators.</summary>
    internal static bool IsPathData(string text)
    {
        if (text.Length == 0 || (text[0] != 'M' && text[0] != 'm')) return false;
        foreach (char c in text)
        {
            if (char.IsDigit(c) || char.IsWhiteSpace(c)) continue;
            if ("MmLlHhVvCcSsQqTtAaZz.,-+eE".IndexOf(c) >= 0) continue;
            return false;
        }
        return true;
    }

    /// <summary>Time a span spends waiting on its children: the union of child intervals clipped to the span.</summary>
    private static double ChildCoverage(TraceSpan span, Dictionary<string, List<TraceSpan>> children)
    {
        if (!children.TryGetValue(span.Id, out var kids) || kids.Count == 0) return 0.0;
        double s0 = SafeMs(span.StartMs);
        double s1 = s0 + Math.Max(0.0, SafeMs(span.DurationMs));
        double covered = 0.0;
        double curStart = double.NaN;
        double curEnd = double.NaN;
        // kids are sorted by start
        for (int i = 0; i < kids.Count; i++)
        {
            double a = Math.Clamp(SafeMs(kids[i].StartMs), s0, s1);
            double b = Math.Clamp(SafeMs(kids[i].StartMs) + Math.Max(0.0, SafeMs(kids[i].DurationMs)), s0, s1);
            if (b <= a) continue;
            if (double.IsNaN(curStart) || a > curEnd)
            {
                if (!double.IsNaN(curStart)) covered += curEnd - curStart;
                curStart = a;
                curEnd = b;
            }
            else
            {
                curEnd = Math.Max(curEnd, b);
            }
        }
        if (!double.IsNaN(curStart)) covered += curEnd - curStart;
        return covered;
    }

    private static void StableSort(List<TraceSpan> list, Comparison<TraceSpan> cmp)
    {
        // Insertion sort: lists are tiny and ties must keep declaration order.
        for (int i = 1; i < list.Count; i++)
        {
            var item = list[i];
            int j = i - 1;
            while (j >= 0 && cmp(list[j], item) > 0)
            {
                list[j + 1] = list[j];
                j--;
            }
            list[j + 1] = item;
        }
    }

    private static double SafeMs(double v) => double.IsFinite(v) ? v : 0.0;

    internal static string FormatMs(double ms)
    {
        if (ms >= 10000.0) return (ms / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + " s";
        if (ms > 0.0 && ms < 10.0) return ms.ToString("0.#", CultureInfo.InvariantCulture) + " ms";
        return Math.Round(ms).ToString("0", CultureInfo.InvariantCulture) + " ms";
    }

    // ------------------------------------------------------------------ Playhead easing

    /// <summary>
    /// The playhead's progress through the trace for a sweep progress <paramref name="x"/> (0..1): it accelerates over
    /// the first tenth, runs at constant trace speed, and decelerates over the last tenth (C1 continuous).
    /// </summary>
    internal static double Ease(double x)
    {
        x = Math.Clamp(x, 0.0, 1.0);
        const double a = EaseEdge;
        double k = 1.0 / (1.0 - a);
        if (x < a) return k * x * x / (2.0 * a);
        if (x <= 1.0 - a) return k * (x - a * 0.5);
        double u = 1.0 - x;
        return 1.0 - k * u * u / (2.0 * a);
    }

    /// <summary>Inverse of <see cref="Ease"/>: the sweep progress at which the playhead reaches trace fraction <paramref name="y"/>.</summary>
    internal static double InverseEase(double y)
    {
        y = Math.Clamp(y, 0.0, 1.0);
        const double a = EaseEdge;
        double k = 1.0 / (1.0 - a);
        double ya = k * a * 0.5;
        if (y < ya) return Math.Sqrt(2.0 * a * y / k);
        if (y <= 1.0 - ya) return y / k + a * 0.5;
        return 1.0 - Math.Sqrt(2.0 * a * (1.0 - y) / k);
    }
}
