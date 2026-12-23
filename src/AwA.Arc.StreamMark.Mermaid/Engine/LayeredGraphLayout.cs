using System.Runtime.InteropServices;
using System.Text;

namespace StreamMark.Mermaid.Engine;

internal enum LayoutDirection
{
    TD,
    BT,
    LR,
    RL,
}

internal sealed class LayoutNode
{
    public required string Id { get; init; }
    public double Width { get; set; }
    public double Height { get; set; }
    public string? SubgraphId { get; set; }

    /// <summary>Outline used to end edges on the border instead of the bounding box.</summary>
    public FlowchartNodeShape Shape { get; init; } = FlowchartNodeShape.Rectangle;
    public double X { get; set; }
    public double Y { get; set; }
    public double CenterX => X + Width * 0.5;
    public double CenterY => Y + Height * 0.5;
}

internal sealed class LayoutEdge
{
    /// <summary>A node id, or a subgraph id when no node has that id.</summary>
    public required string SourceId { get; init; }
    public required string TargetId { get; init; }
    public string? Label { get; init; }

    /// <summary>Layers the edge has to span at least, as asked for by <c>----></c>.</summary>
    public int MinLength { get; init; } = 1;

    /// <summary>Position in the caller's edge list; <see cref="LayoutResult.Edges"/> may omit edges, so never pair them by position.</summary>
    public int Index { get; set; }

    /// <summary>Route from source to target. Runs along the flow and changes sides only between two consecutive points.</summary>
    public List<(double X, double Y)> Points { get; set; } = NoPoints;
    private static readonly List<(double X, double Y)> NoPoints = [];
    public bool Horizontal { get; set; }
    public bool IsLoop { get; set; }
    public double LabelX { get; set; }
    public double LabelY { get; set; }
}

internal sealed class LayoutSubgraph
{
    public required string Id { get; init; }
    public required string Title { get; set; }
    public string? ParentId { get; init; }

    /// <summary>Own flow direction. As in mermaid.js it only applies while no edge crosses the subgraph border.</summary>
    public LayoutDirection? Direction { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public int Depth { get; set; }
}

internal sealed record LayoutResult(
    double Width,
    double Height,
    Dictionary<string, LayoutNode> Nodes,
    List<LayoutEdge> Edges,
    List<LayoutSubgraph> Subgraphs);

/// <summary>
/// Zero-dependency layered graph layout supporting TD/TB/BT/LR/RL and nested subgraphs. Each container is laid out on its own
/// (<see cref="LayoutLevel"/>) and then takes part in its parent as a single box, so a subgraph holds exactly its members and
/// never overlaps a sibling. Edges crossing a border are routed through a port on it, one leg per container.
/// </summary>
internal static class LayeredGraphLayout
{
    /// <summary>Deeper subgraphs are laid out as children of the last allowed level, which bounds the recursion.</summary>
    private const int MaxNesting = 32;
    private const double ClusterPadding = 18;
    private const double TitledClusterPadding = 34;
    private const double LoopReach = 28;
    private const double LoopStep = 10;

    private sealed class Container
    {
        public LayoutSubgraph? Subgraph;
        public int Parent = -1;
        public int Depth;
        public readonly List<int> Items = [];
        /// <summary>Edges whose ends meet in this container.</summary>
        public readonly List<int> Edges = [];
        public readonly List<Leg> Legs = [];
        public double Width, Height, X, Y;
    }

    /// <summary>The attachment of a border-crossing edge on a container border.</summary>
    private sealed class Port(int edge, int endpoint, bool atStart, bool atSource)
    {
        public readonly int Edge = edge;
        public readonly int Endpoint = endpoint;
        public readonly bool AtStart = atStart;
        /// <summary>Whether the container holds the edge's source (the edge leaves through this port).</summary>
        public readonly bool AtSource = atSource;
        /// <summary>Cross-axis offset from the container center.</summary>
        public double Offset;
    }

    private enum LegKind : byte
    {
        Middle,
        Source,
        Target,
    }

    /// <summary>The part of an edge inside one container, in container coordinates and drawing order.</summary>
    private readonly record struct Leg(int Edge, LegKind Kind, List<(double X, double Y)> Points);

    private sealed class Context
    {
        public required LayoutNode[] Nodes;
        public required Container[] Containers;
        public required List<LayoutEdge> Edges;
        public required (int Source, int Target)[] Ends;
        public required double NodeSpacing;
        public required double LayerSpacing;
        public required double LabelFontSize;
        public required double Padding;
        public required double TopOffset;

        // Items are nodes followed by subgraphs; container 0 is the canvas, subgraph j is container j + 1
        public int ItemOf(int container) => Nodes.Length + container - 1;
        public bool IsNode(int item) => item < Nodes.Length;
        public int ContainerOfSubgraphItem(int item) => item - Nodes.Length + 1;
        public required int[] ParentOf;
        public required int[] LocalOf;
    }

    public static LayoutResult Compute(
        IReadOnlyList<LayoutNode> nodes,
        IReadOnlyList<LayoutEdge> edges,
        IReadOnlyList<LayoutSubgraph>? subgraphs,
        LayoutDirection direction,
        MermaidResourceLimits limits,
        double nodeSpacing = 36,
        double layerSpacing = 56,
        double padding = 24,
        double topOffset = 0,
        double labelFontSize = 12)
    {
        var nodeArray = nodes.Take(limits.MaxNodes).ToArray();
        var nodeMap = new Dictionary<string, LayoutNode>(nodeArray.Length, StringComparer.Ordinal);
        var itemOf = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < nodeArray.Length; i++)
        {
            nodeMap[nodeArray[i].Id] = nodeArray[i];
            itemOf[nodeArray[i].Id] = i;
        }

        // A subgraph / namespace may be reopened under the same id: the first declaration owns the box.
        var subgraphList = new List<LayoutSubgraph>();
        var containerOf = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var sg in subgraphs ?? [])
        {
            if (subgraphList.Count >= limits.MaxNodes) break;
            if (!containerOf.TryAdd(sg.Id, subgraphList.Count + 1)) continue;
            itemOf.TryAdd(sg.Id, nodeArray.Length + subgraphList.Count);
            subgraphList.Add(sg);
        }

        var validEdges = new List<LayoutEdge>(Math.Min(edges.Count, limits.MaxEdges));
        var ends = new List<(int, int)>();
        for (int i = 0; i < edges.Count && validEdges.Count < limits.MaxEdges; i++)
        {
            var e = edges[i];
            e.Index = i;
            if (!itemOf.TryGetValue(e.SourceId, out int s) || !itemOf.TryGetValue(e.TargetId, out int t)) continue;
            validEdges.Add(e);
            ends.Add((s, t));
        }

        if (nodeArray.Length == 0 && subgraphList.Count == 0)
        {
            return new LayoutResult(padding * 2 + 120, padding * 2 + 60 + topOffset, nodeMap, validEdges, subgraphList);
        }

        var containers = BuildContainers(subgraphList, containerOf);
        var context = new Context
        {
            Nodes = nodeArray,
            Containers = containers,
            Edges = validEdges,
            Ends = ends.ToArray(),
            NodeSpacing = nodeSpacing,
            LayerSpacing = layerSpacing,
            LabelFontSize = labelFontSize,
            Padding = padding,
            TopOffset = topOffset,
            ParentOf = new int[nodeArray.Length + subgraphList.Count],
            LocalOf = new int[nodeArray.Length + subgraphList.Count],
        };
        for (int i = 0; i < nodeArray.Length; i++)
        {
            int c = nodeArray[i].SubgraphId is { } id && containerOf.TryGetValue(id, out int found) ? found : 0;
            context.ParentOf[i] = c;
            containers[c].Items.Add(i);
        }
        for (int c = 1; c < containers.Length; c++)
        {
            context.ParentOf[context.ItemOf(c)] = containers[c].Parent;
            containers[containers[c].Parent].Items.Add(context.ItemOf(c));
        }
        for (int i = 0; i < validEdges.Count; i++)
        {
            containers[MeetingContainer(context, ends[i].Item1, ends[i].Item2)].Edges.Add(i);
        }

        LayoutContainer(context, 0, direction, []);
        PlaceOnCanvas(context);
        return new LayoutResult(containers[0].Width, containers[0].Height, nodeMap, validEdges, [.. subgraphList.OrderBy(s => s.Depth)]);
    }

    // ---------------------------------------------------------------- containment

    private static Container[] BuildContainers(List<LayoutSubgraph> subgraphs, Dictionary<string, int> containerOf)
    {
        var containers = new Container[subgraphs.Count + 1];
        for (int c = 0; c < containers.Length; c++) containers[c] = new Container { Subgraph = c == 0 ? null : subgraphs[c - 1] };
        for (int c = 1; c < containers.Length; c++)
        {
            containers[c].Parent = subgraphs[c - 1].ParentId is { } id && containerOf.TryGetValue(id, out int p) ? p : 0;
        }
        for (int c = 1; c < containers.Length; c++)
        {
            // Declarations such as "group a in b" / "group b in a" can form a loop: cut it at the first member
            int steps = 0;
            for (int p = containers[c].Parent; p > 0; p = containers[p].Parent)
            {
                if (p != c && ++steps <= containers.Length) continue;
                containers[c].Parent = 0;
                break;
            }
        }
        for (int c = 1; c < containers.Length; c++) SetDepth(c);
        for (int c = 1; c < containers.Length; c++)
        {
            while (containers[containers[c].Parent].Depth >= MaxNesting) containers[c].Parent = containers[containers[c].Parent].Parent;
        }
        for (int c = 1; c < containers.Length; c++) SetDepth(c);
        return containers;

        void SetDepth(int c)
        {
            int depth = 1;
            for (int p = containers[c].Parent; p > 0; p = containers[p].Parent) depth++;
            containers[c].Depth = depth;
            containers[c].Subgraph!.Depth = depth - 1;
        }
    }

    /// <summary>The innermost container both ends live in. An edge between a subgraph and its own content meets inside that subgraph.</summary>
    private static int MeetingContainer(Context context, int source, int target)
    {
        if (source == target) return context.ParentOf[source];
        int a = Innermost(source), b = Innermost(target);
        while (a != b)
        {
            if (context.Containers[a].Depth >= context.Containers[b].Depth) a = context.Containers[a].Parent;
            else b = context.Containers[b].Parent;
        }
        return a;

        int Innermost(int item) => context.IsNode(item) ? context.ParentOf[item] : context.ContainerOfSubgraphItem(item);
    }

    /// <summary>The direct child of <paramref name="container"/> holding <paramref name="item"/>, or -1 for the container itself.</summary>
    private static int ChildHolding(Context context, int container, int item)
    {
        if (!context.IsNode(item) && context.ContainerOfSubgraphItem(item) == container) return -1;
        while (context.ParentOf[item] != container) item = context.ItemOf(context.ParentOf[item]);
        return item;
    }

    // ---------------------------------------------------------------- one container

    private static void LayoutContainer(Context context, int index, LayoutDirection inherited, List<Port> ports)
    {
        var container = context.Containers[index];
        var direction = ports.Count == 0 && container.Subgraph?.Direction is { } own ? own : inherited;
        bool horizontal = direction is LayoutDirection.LR or LayoutDirection.RL;
        bool reversed = direction is LayoutDirection.BT or LayoutDirection.RL;

        var level = new LayoutLevel(context.NodeSpacing, context.LayerSpacing);
        foreach (int item in container.Items)
        {
            context.LocalOf[item] = level.Vertices.Count;
            level.Vertices.Add(new LayoutLevel.Vertex());
        }

        // Legs of edges coming through the border, then the edges that meet here
        var portVertex = new List<int>();
        List<(LayoutLevel.Edge Route, int Edge, LegKind Kind)> legs = [with(capacity: ports.Count + container.Edges.Count)];
        foreach (var port in ports)
        {
            int child = ChildHolding(context, index, port.Endpoint);
            AddLeg(port.Edge, port.AtSource ? LegKind.Source : LegKind.Target, child, AddPort(port.AtStart), leaving: port.AtSource);
        }
        var loops = new List<int>();
        foreach (int e in container.Edges)
        {
            var (source, target) = context.Ends[e];
            if (source == target)
            {
                loops.Add(e);
                continue;
            }
            int from = ChildHolding(context, index, source);
            int to = ChildHolding(context, index, target);
            if (from < 0) AddLeg(e, LegKind.Middle, to, AddPort(true), leaving: false);
            else if (to < 0) AddLeg(e, LegKind.Middle, from, AddPort(false), leaving: true);
            else AddEdge(e, LegKind.Middle, context.LocalOf[from], context.LocalOf[to], true);
        }
        container.Legs.EnsureCapacity(legs.Count + loops.Count);
        level.Rank();

        // Now that the flow is known, nested containers learn on which side their crossing edges arrive
        var childPorts = new Dictionary<int, List<Port>>();
        var fromPorts = new Port?[legs.Count];
        var toPorts = new Port?[legs.Count];
        for (int i = 0; i < legs.Count; i++)
        {
            var (route, e, kind) = legs[i];
            var (source, target) = context.Ends[e];
            fromPorts[i] = Attach(route.From, route.Forward ? source : target, atStart: false, atSource: route.Forward);
            toPorts[i] = Attach(route.To, route.Forward ? target : source, atStart: true, atSource: !route.Forward);

            Port? Attach(int vertex, int endpoint, bool atStart, bool atSource)
            {
                if (vertex >= container.Items.Count) return null;
                int item = container.Items[vertex];
                if (item == endpoint) return null;
                var port = new Port(e, endpoint, atStart, atSource);
                if (!childPorts.TryGetValue(item, out var list)) childPorts[item] = list = [];
                list.Add(port);
                return port;
            }
        }

        for (int v = 0; v < container.Items.Count; v++)
        {
            int item = container.Items[v];
            double width, height;
            if (context.IsNode(item))
            {
                (width, height) = (context.Nodes[item].Width, context.Nodes[item].Height);
            }
            else
            {
                int child = context.ContainerOfSubgraphItem(item);
                LayoutContainer(context, child, direction, childPorts.GetValueOrDefault(item) ?? []);
                (width, height) = (context.Containers[child].Width, context.Containers[child].Height);
            }
            ref var vertex = ref level.Vertices[v];
            vertex.Before = vertex.After = (horizontal ? height : width) * 0.5;
            vertex.MainSize = horizontal ? width : height;
        }
        for (int i = 0; i < legs.Count; i++)
        {
            var route = legs[i].Route;
            if (fromPorts[i] is { } from) (route.FromOffset, route.FromFixed) = (from.Offset, true);
            if (toPorts[i] is { } to) (route.ToOffset, route.ToFixed) = (to.Offset, true);
            if (legs[i].Kind == LegKind.Middle && !string.IsNullOrWhiteSpace(context.Edges[legs[i].Edge].Label))
            {
                var (w, h) = SvgBuilder.MeasureEdgeLabel(context.Edges[legs[i].Edge].Label, context.LabelFontSize);
                (route.LabelCross, route.LabelMain) = horizontal ? (h, w) : (w, h);
            }
        }
        ReserveLoops();
        level.Arrange();

        // Container box: content plus padding, widened for the title
        bool titled = container.Subgraph is { } sg && !string.IsNullOrWhiteSpace(sg.Title);
        double side = index == 0 ? context.Padding : ClusterPadding;
        double top = index == 0 ? context.Padding + context.TopOffset : titled ? TitledClusterPadding : ClusterPadding;
        double contentCross = level.CrossMax - level.CrossMin;
        double contentWidth = horizontal ? level.MainLength : contentCross;
        double contentHeight = horizontal ? contentCross : level.MainLength;
        double minWidth = index == 0 ? 0 : Math.Max(76, titled ? SvgBuilder.MeasureText(container.Subgraph!.Title, 13) + 32 : 0);
        container.Width = Math.Max(minWidth, contentWidth + side * 2);
        container.Height = contentHeight + top + side;
        double left = (container.Width - contentWidth) * 0.5;
        double mainTotal = horizontal ? container.Width : container.Height;

        double CrossOnScreen(double cross) => cross - level.CrossMin + (horizontal ? top : left);
        (double X, double Y) Map(double cross, double main)
        {
            double start = horizontal ? left : top;
            double m = reversed ? start + level.MainLength - main : start + main;
            return horizontal ? (m, CrossOnScreen(cross)) : (CrossOnScreen(cross), m);
        }
        (double X, double Y) MapBorder(double cross, bool atStart)
        {
            double m = atStart != reversed ? 0 : mainTotal;
            return horizontal ? (m, CrossOnScreen(cross)) : (CrossOnScreen(cross), m);
        }

        for (int v = 0; v < container.Items.Count; v++)
        {
            ref var vertex = ref level.Vertices[v];
            double middle = (level.LayerStart[vertex.Layer] + level.LayerEnd[vertex.Layer]) * 0.5;
            var (x, y) = Map(vertex.Cross, middle);
            int item = container.Items[v];
            if (context.IsNode(item))
            {
                var node = context.Nodes[item];
                (node.X, node.Y) = (x - node.Width * 0.5, y - node.Height * 0.5);
            }
            else
            {
                var child = context.Containers[context.ContainerOfSubgraphItem(item)];
                (child.X, child.Y) = (x - child.Width * 0.5, y - child.Height * 0.5);
            }
        }
        double half = (horizontal ? container.Height : container.Width) * 0.5;
        for (int i = 0; i < ports.Count; i++) ports[i].Offset = CrossOnScreen(level.Vertices[portVertex[i]].Cross) - half;

        foreach (var (route, e, kind) in legs)
        {
            var points = TraceRoute(route);
            if (!route.Forward) points.Reverse();
            container.Legs.Add(new Leg(e, kind, points));
            var edge = context.Edges[e];
            if (kind != LegKind.Middle) continue;
            edge.Horizontal = horizontal;
            if (route.LabelVertex >= 0)
            {
                var label = level.Vertices[route.LabelVertex];
                (edge.LabelX, edge.LabelY) = Map(label.Cross, (level.LayerStart[label.Layer] + level.LayerEnd[label.Layer]) * 0.5);
            }
            else
            {
                (edge.LabelX, edge.LabelY) = ((points[0].X + points[^1].X) * 0.5, (points[0].Y + points[^1].Y) * 0.5);
            }
        }
        TraceLoops();
        return;

        int AddPort(bool atStart)
        {
            int vertex = level.Vertices.Add(new LayoutLevel.Vertex { Kind = atStart ? LayoutLevel.VertexKind.StartPort : LayoutLevel.VertexKind.EndPort });
            portVertex.Add(vertex);
            return vertex;
        }

        void AddLeg(int e, LegKind kind, int child, int port, bool leaving)
        {
            bool atStart = level.Vertices[port].Kind == LayoutLevel.VertexKind.StartPort;
            int inner = context.LocalOf[child];
            // The flow always runs from a start port and into an end port; the arrow may point the other way
            if (atStart) AddEdge(e, kind, port, inner, !leaving);
            else AddEdge(e, kind, inner, port, leaving);
        }

        void AddEdge(int e, LegKind kind, int from, int to, bool forward)
        {
            var route = new LayoutLevel.Edge { From = from, To = to, Forward = forward, MinLength = kind == LegKind.Middle ? Math.Clamp(context.Edges[e].MinLength, 1, 10) : 1 };
            level.Edges.Add(route);
            legs.Add((route, e, kind));
        }

        List<(double X, double Y)> TraceRoute(LayoutLevel.Edge route)
        {
            // Most bends of a long edge lie on one straight line, which needs two points only
            List<(double X, double Y)> points = [with(capacity: Math.Min(4 + route.Via.Length * 2, 8))];
            ref readonly var from = ref level.Vertices[route.From];
            ref readonly var to = ref level.Vertices[route.To];
            if (from.Kind == LayoutLevel.VertexKind.StartPort)
            {
                AddPoint(points, MapBorder(from.Cross, true));
            }
            else
            {
                double cross = from.Cross + route.FromOffset;
                double middle = (level.LayerStart[from.Layer] + level.LayerEnd[from.Layer]) * 0.5;
                AddPoint(points, Map(cross, middle + from.MainSize * 0.5 - Inset(route.From, false, route.FromOffset)));
                AddPoint(points, Map(cross, level.LayerEnd[from.Layer]));
            }
            foreach (int via in route.Via)
            {
                ref readonly var v = ref level.Vertices[via];
                AddPoint(points, Map(v.Cross, level.LayerStart[v.Layer]));
                AddPoint(points, Map(v.Cross, level.LayerEnd[v.Layer]));
            }
            if (to.Kind == LayoutLevel.VertexKind.EndPort)
            {
                AddPoint(points, MapBorder(to.Cross, false));
            }
            else
            {
                double cross = to.Cross + route.ToOffset;
                double middle = (level.LayerStart[to.Layer] + level.LayerEnd[to.Layer]) * 0.5;
                AddPoint(points, Map(cross, level.LayerStart[to.Layer]));
                AddPoint(points, Map(cross, middle - to.MainSize * 0.5 + Inset(route.To, true, route.ToOffset)));
            }
            return points;
        }

        void AddPoint(List<(double X, double Y)> points, (double X, double Y) p)
        {
            if (points.Count > 0 && points[^1] is var last)
            {
                if (Math.Abs(last.X - p.X) < 0.05 && Math.Abs(last.Y - p.Y) < 0.05) return;
                if (points.Count > 1 && points[^2] is var before && IsAligned(before, last) && IsAligned(before, p))
                {
                    points[^1] = p;
                    return;
                }
            }
            points.Add(p);
        }

        bool IsAligned((double X, double Y) a, (double X, double Y) b) => Math.Abs(horizontal ? a.Y - b.Y : a.X - b.X) < 0.05;

        double Inset(int vertex, bool atStart, double offset)
        {
            int item = container.Items[vertex];
            if (!context.IsNode(item)) return 0;
            var node = context.Nodes[item];
            var nodeSide = horizontal
                ? atStart != reversed ? NodeSide.Left : NodeSide.Right
                : atStart != reversed ? NodeSide.Top : NodeSide.Bottom;
            return SvgBuilder.BorderInset(node.Shape, node.Width, node.Height, nodeSide, offset);
        }

        // Self loops hang off the far cross side (right, or bottom in horizontal flows). Several loops of one node are nested,
        // with their labels side by side beyond the outermost, so no loop runs through the label of another.
        void ReserveLoops()
        {
            foreach (var group in loops.GroupBy(e => context.Ends[e].Source))
            {
                ref var vertex = ref level.Vertices[context.LocalOf[group.Key]];
                double reach = LoopReach + (group.Count() - 1) * LoopStep;
                foreach (int e in group)
                {
                    var (w, h) = LoopLabel(e);
                    reach += (horizontal ? h : w) + 4;
                    vertex.MainReserve = Math.Max(vertex.MainReserve, horizontal ? w : h);
                }
                vertex.MainReserve = Math.Max(vertex.MainReserve, 44);
                vertex.After = vertex.Before + reach;
            }
        }

        (double Width, double Height) LoopLabel(int e) => string.IsNullOrWhiteSpace(context.Edges[e].Label)
            ? (0, 0)
            : SvgBuilder.MeasureEdgeLabel(context.Edges[e].Label, context.LabelFontSize);

        void TraceLoops()
        {
            foreach (var group in loops.GroupBy(e => context.Ends[e].Source))
            {
                ref var vertex = ref level.Vertices[context.LocalOf[group.Key]];
                double main = (level.LayerStart[vertex.Layer] + level.LayerEnd[vertex.Layer]) * 0.5;
                double border = vertex.Cross + vertex.Before;
                double labelStart = border + LoopReach + (group.Count() - 1) * LoopStep;
                double room = vertex.MainSize * 0.4;
                int index = 0;
                foreach (int e in group)
                {
                    double spread = Math.Min(10, room * 0.6) + (group.Count() > 1 ? index * Math.Max(0, Math.Min(4, (room - 10) / group.Count())) : 0);
                    double far = border + LoopReach + index++ * LoopStep;
                    container.Legs.Add(new Leg(e, LegKind.Middle,
                    [
                        Map(border, main - spread),
                        Map(far, main - spread - 8),
                        Map(far, main + spread + 8),
                        Map(border, main + spread),
                    ]));
                    var edge = context.Edges[e];
                    var (w, h) = LoopLabel(e);
                    double size = horizontal ? h : w;
                    edge.IsLoop = true;
                    edge.Horizontal = horizontal;
                    (edge.LabelX, edge.LabelY) = Map(labelStart + size * 0.5, main);
                    labelStart += size + 4;
                }
            }
        }
    }

    // ---------------------------------------------------------------- canvas

    private static void PlaceOnCanvas(Context context)
    {
        var order = Enumerable.Range(0, context.Containers.Length).OrderBy(c => context.Containers[c].Depth).ToArray();
        foreach (int c in order)
        {
            var container = context.Containers[c];
            if (c > 0)
            {
                var parent = context.Containers[container.Parent];
                (container.X, container.Y) = (container.X + parent.X, container.Y + parent.Y);
                var sg = container.Subgraph!;
                (sg.X, sg.Y, sg.Width, sg.Height) = (container.X, container.Y, container.Width, container.Height);
            }
            foreach (int item in container.Items)
            {
                if (!context.IsNode(item)) continue;
                context.Nodes[item].X += container.X;
                context.Nodes[item].Y += container.Y;
            }
            foreach (var leg in container.Legs)
            {
                for (int i = 0; i < leg.Points.Count; i++) leg.Points[i] = (leg.Points[i].X + container.X, leg.Points[i].Y + container.Y);
                if (leg.Kind == LegKind.Middle)
                {
                    context.Edges[leg.Edge].LabelX += container.X;
                    context.Edges[leg.Edge].LabelY += container.Y;
                }
            }
        }

        // Join the legs in drawing order: out of the source's containers, across the middle, into the target's containers
        for (int i = order.Length - 1; i >= 0; i--) Append(order[i], LegKind.Source);
        for (int i = 0; i < order.Length; i++) Append(order[i], LegKind.Middle);
        for (int i = 0; i < order.Length; i++) Append(order[i], LegKind.Target);

        void Append(int c, LegKind kind)
        {
            foreach (var leg in context.Containers[c].Legs)
            {
                if (leg.Kind != kind) continue;
                var edge = context.Edges[leg.Edge];
                if (edge.Points.Count == 0)
                {
                    edge.Points = leg.Points;
                    continue;
                }
                var points = edge.Points;
                foreach (var p in leg.Points)
                {
                    if (points.Count > 0 && Math.Abs(points[^1].X - p.X) < 0.05 && Math.Abs(points[^1].Y - p.Y) < 0.05) continue;
                    points.Add(p);
                }
            }
        }
    }

    public static string BuildEdgePath(LayoutEdge edge, bool rounded)
    {
        var sb = new StringBuilder(64);
        AppendEdgePath(sb, edge, rounded);
        return sb.ToString();
    }

    public static void AppendEdgePath(StringBuilder sb, LayoutEdge edge, bool rounded)
    {
        var points = CollectionsMarshal.AsSpan(edge.Points);
        if (points.Length < 2) return;
        sb.Append($"M {SvgBuilder.F(points[0].X)} {SvgBuilder.F(points[0].Y)}");

        if (edge.IsLoop && points.Length == 4)
        {
            if (rounded)
            {
                Curve(points[1], points[2], points[3]);
                return;
            }
            foreach (var p in points[1..]) Line(p);
            return;
        }

        for (int i = 1; i < points.Length; i++)
        {
            var (a, b) = (points[i - 1], points[i]);
            if (Math.Abs(edge.Horizontal ? a.Y - b.Y : a.X - b.X) < 0.5)
            {
                // Merge runs of collinear points, which remain where the legs of two containers meet
                while (i + 1 < points.Length && Math.Abs(edge.Horizontal ? points[i + 1].Y - b.Y : points[i + 1].X - b.X) < 0.05) b = points[++i];
                Line(b);
                continue;
            }
            double middle = edge.Horizontal ? (a.X + b.X) * 0.5 : (a.Y + b.Y) * 0.5;
            var c1 = edge.Horizontal ? (middle, a.Y) : (a.X, middle);
            var c2 = edge.Horizontal ? (middle, b.Y) : (b.X, middle);
            if (rounded)
            {
                Curve(c1, c2, b);
                continue;
            }
            Line(c1);
            Line(c2);
            Line(b);
        }

        void Line((double X, double Y) p) => sb.Append($" L {SvgBuilder.F(p.X)} {SvgBuilder.F(p.Y)}");
        void Curve((double X, double Y) c1, (double X, double Y) c2, (double X, double Y) p) =>
            sb.Append($" C {SvgBuilder.F(c1.X)} {SvgBuilder.F(c1.Y)}, {SvgBuilder.F(c2.X)} {SvgBuilder.F(c2.Y)}, {SvgBuilder.F(p.X)} {SvgBuilder.F(p.Y)}");
    }
}
