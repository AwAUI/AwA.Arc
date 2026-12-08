using System;
using System.Collections.Generic;
using AwAUI;

namespace AwA.Arc.Workflow;

/// <summary>Configuration options for <see cref="WorkflowAutoLayout"/>.</summary>
public sealed class WorkflowAutoLayoutOptions
{
    public static WorkflowAutoLayoutOptions Default { get; } = new();

    /// <summary>Primary flow axis (<see cref="WorkflowLayoutDirection.LeftToRight"/> or <see cref="WorkflowLayoutDirection.TopToBottom"/>).</summary>
    public WorkflowLayoutDirection Direction { get; set; } = WorkflowLayoutDirection.LeftToRight;

    /// <summary>Horizontal spacing between columns (or sibling nodes in <see cref="WorkflowLayoutDirection.TopToBottom"/>).</summary>
    public double HorizontalSpacing { get; set; } = 80.0;

    /// <summary>Vertical spacing between rows (or sibling nodes in <see cref="WorkflowLayoutDirection.LeftToRight"/>).</summary>
    public double VerticalSpacing { get; set; } = 48.0;

    /// <summary>Extra separation between disconnected graph components.</summary>
    public double ComponentSpacing { get; set; } = 72.0;

    /// <summary>World X origin of the arranged layout.</summary>
    public double OriginX { get; set; } = 40.0;

    /// <summary>World Y origin of the arranged layout.</summary>
    public double OriginY { get; set; } = 40.0;

    /// <summary>When true, snaps each arranged node's X and Y to multiples of <see cref="GridSize"/>.</summary>
    public bool SnapToGrid { get; set; }

    /// <summary>Grid pitch used when <see cref="SnapToGrid"/> is enabled.</summary>
    public double GridSize { get; set; } = 20.0;

    /// <summary>Number of barycenter crossing-reduction sweeps.</summary>
    public int OrderingSweeps { get; set; } = 12;

    /// <summary>Number of alternating coordinate-centering passes.</summary>
    public int PositioningPasses { get; set; } = 4;

    /// <summary>When true, nodes with <see cref="WorkflowNode.IsLocked"/> keep their existing positions.</summary>
    public bool RespectLockedNodes { get; set; }
}

/// <summary>Deterministic result produced by <see cref="WorkflowAutoLayout"/>.</summary>
public sealed class WorkflowAutoLayoutResult
{
    internal WorkflowAutoLayoutResult(
        Dictionary<string, Point> positions,
        Dictionary<string, int> ranks,
        int rankCount,
        int componentCount,
        int reversedEdgeCount,
        int crossings,
        Rect bounds)
    {
        Positions = positions;
        Ranks = ranks;
        RankCount = rankCount;
        ComponentCount = componentCount;
        ReversedEdgeCount = reversedEdgeCount;
        Crossings = crossings;
        Bounds = bounds;
    }

    /// <summary>Computed top-left world position for each node ID.</summary>
    public IReadOnlyDictionary<string, Point> Positions { get; }

    /// <summary>Assigned topological rank (0-based) for each node ID within its component.</summary>
    public IReadOnlyDictionary<string, int> Ranks { get; }

    /// <summary>Maximum number of ranks across all components.</summary>
    public int RankCount { get; }

    /// <summary>Number of weakly connected components laid out.</summary>
    public int ComponentCount { get; }

    /// <summary>Number of cyclic back-edges temporarily reversed during layout.</summary>
    public int ReversedEdgeCount { get; }

    /// <summary>Remaining edge crossings between adjacent ranks.</summary>
    public int Crossings { get; }

    /// <summary>Bounding box of the arranged graph.</summary>
    public Rect Bounds { get; }
}

/// <summary>
/// Layered Sugiyama-style topological DAG auto-layout for <see cref="WorkflowGraph"/>.
/// Supports <see cref="WorkflowLayoutDirection.LeftToRight"/> and <see cref="WorkflowLayoutDirection.TopToBottom"/>,
/// handles disconnected components and cyclic graphs gracefully, minimizes edge crossings via barycenter sweeps,
/// centers nodes over neighbors via weighted isotonic regression, and supports optional snap-to-grid.
/// </summary>
public static class WorkflowAutoLayout
{
    private const double DummyWeight = 4.0;
    private const double LooseWeight = 0.01;

    /// <summary>Computes arranged node positions without mutating <paramref name="graph"/>.</summary>
    public static WorkflowAutoLayoutResult Compute(WorkflowGraph graph, WorkflowAutoLayoutOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(graph);
        options ??= WorkflowAutoLayoutOptions.Default;

        int totalNodes = graph.Nodes.Count;
        var positions = new Dictionary<string, Point>(totalNodes, StringComparer.Ordinal);
        var ranks = new Dictionary<string, int>(totalNodes, StringComparer.Ordinal);
        if (totalNodes == 0)
        {
            return new WorkflowAutoLayoutResult(positions, ranks, 0, 0, 0, 0, Rect.Empty);
        }

        var indexById = new Dictionary<string, int>(totalNodes, StringComparer.Ordinal);
        for (int i = 0; i < totalNodes; i++)
        {
            indexById[graph.Nodes[i].Id] = i;
        }

        // Partition into weakly connected components in deterministic node order.
        var components = PartitionComponents(totalNodes, graph, indexById);

        bool topToBottom = options.Direction == WorkflowLayoutDirection.TopToBottom;
        double rankGap = Math.Max(8.0, topToBottom ? options.VerticalSpacing : options.HorizontalSpacing);
        double nodeGap = Math.Max(4.0, topToBottom ? options.HorizontalSpacing : options.VerticalSpacing);
        double compGap = Math.Max(8.0, options.ComponentSpacing);

        double cursorCross = 0.0;
        int maxRankCount = 0;
        int totalReversed = 0;
        int totalCrossings = 0;

        for (int c = 0; c < components.Count; c++)
        {
            var compIndices = components[c];
            var localIndex = new Dictionary<int, int>(compIndices.Count);
            var sizes = new Size[compIndices.Count];
            for (int i = 0; i < compIndices.Count; i++)
            {
                localIndex[compIndices[i]] = i;
                var n = graph.Nodes[compIndices[i]];
                sizes[i] = new Size((float)Math.Max(1.0, n.Width), (float)Math.Max(1.0, n.Height));
            }

            var compEdges = new List<(int Source, int Target)>();
            for (int i = 0; i < graph.Edges.Count; i++)
            {
                var e = graph.Edges[i];
                if (indexById.TryGetValue(e.SourceNodeId, out int gs)
                    && indexById.TryGetValue(e.TargetNodeId, out int gt)
                    && localIndex.TryGetValue(gs, out int ls)
                    && localIndex.TryGetValue(gt, out int lt)
                    && ls != lt)
                {
                    compEdges.Add((ls, lt));
                }
            }

            var compResult = ArrangeComponent(
                sizes,
                compEdges,
                topToBottom,
                rankGap,
                nodeGap,
                Math.Max(0, options.OrderingSweeps),
                Math.Max(0, options.PositioningPasses));

            maxRankCount = Math.Max(maxRankCount, compResult.RankCount);
            totalReversed += compResult.ReversedEdges;
            totalCrossings += compResult.Crossings;

            for (int i = 0; i < compIndices.Count; i++)
            {
                var node = graph.Nodes[compIndices[i]];
                double rawX = options.OriginX + compResult.Positions[i].X + (topToBottom ? cursorCross : 0.0);
                double rawY = options.OriginY + compResult.Positions[i].Y + (topToBottom ? 0.0 : cursorCross);

                if (options.RespectLockedNodes && node.IsLocked)
                {
                    rawX = node.X;
                    rawY = node.Y;
                }
                else if (options.SnapToGrid && options.GridSize > 0)
                {
                    rawX = WorkflowParts.Snap(rawX, options.GridSize);
                    rawY = WorkflowParts.Snap(rawY, options.GridSize);
                }

                positions[node.Id] = new Point((float)rawX, (float)rawY);
                ranks[node.Id] = compResult.Ranks[i];
            }

            double compCrossSpan = topToBottom ? compResult.Size.Width : compResult.Size.Height;
            cursorCross += compCrossSpan + compGap;
        }

        // Compute aggregate bounding box
        double minX = double.PositiveInfinity;
        double minY = double.PositiveInfinity;
        double maxX = double.NegativeInfinity;
        double maxY = double.NegativeInfinity;
        for (int i = 0; i < totalNodes; i++)
        {
            var node = graph.Nodes[i];
            var pt = positions[node.Id];
            minX = Math.Min(minX, pt.X);
            minY = Math.Min(minY, pt.Y);
            maxX = Math.Max(maxX, pt.X + Math.Max(1.0, node.Width));
            maxY = Math.Max(maxY, pt.Y + Math.Max(1.0, node.Height));
        }

        var bounds = double.IsFinite(minX)
            ? new Rect((float)minX, (float)minY, (float)(maxX - minX), (float)(maxY - minY))
            : Rect.Empty;

        return new WorkflowAutoLayoutResult(
            positions,
            ranks,
            maxRankCount,
            components.Count,
            totalReversed,
            totalCrossings,
            bounds);
    }

    /// <summary>Computes and applies the layered layout to <paramref name="graph"/> as a single undoable transaction.</summary>
    public static WorkflowAutoLayoutResult Apply(
        WorkflowGraph graph,
        WorkflowAutoLayoutOptions? options = null,
        bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(graph);
        var result = Compute(graph, options);
        if (result.Positions.Count == 0)
        {
            return result;
        }

        void ApplyPositions()
        {
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                var node = graph.Nodes[i];
                if (result.Positions.TryGetValue(node.Id, out var pos))
                {
                    node.X = pos.X;
                    node.Y = pos.Y;
                }
            }
            graph.NotifyChanged();
        }

        if (recordHistory)
        {
            graph.History.RecordMutation("Auto-layout", ApplyPositions);
        }
        else
        {
            ApplyPositions();
        }
        return result;
    }

    private static List<List<int>> PartitionComponents(int n, WorkflowGraph graph, Dictionary<string, int> indexById)
    {
        var adj = new List<int>[n];
        for (int i = 0; i < n; i++) adj[i] = new List<int>();

        for (int i = 0; i < graph.Edges.Count; i++)
        {
            var e = graph.Edges[i];
            if (indexById.TryGetValue(e.SourceNodeId, out int s)
                && indexById.TryGetValue(e.TargetNodeId, out int t)
                && s != t)
            {
                adj[s].Add(t);
                adj[t].Add(s);
            }
        }

        var visited = new bool[n];
        var components = new List<List<int>>();
        var queue = new Queue<int>();

        for (int root = 0; root < n; root++)
        {
            if (visited[root]) continue;
            var comp = new List<int>();
            visited[root] = true;
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                int u = queue.Dequeue();
                comp.Add(u);
                for (int i = 0; i < adj[u].Count; i++)
                {
                    int v = adj[u][i];
                    if (!visited[v])
                    {
                        visited[v] = true;
                        queue.Enqueue(v);
                    }
                }
            }
            comp.Sort();
            components.Add(comp);
        }
        return components;
    }

    private readonly record struct ComponentLayout(
        Point[] Positions,
        int[] Ranks,
        int RankCount,
        Size Size,
        int ReversedEdges,
        int Crossings);

    private static ComponentLayout ArrangeComponent(
        Size[] sizes,
        List<(int Source, int Target)> edges,
        bool topToBottom,
        double rankGap,
        double nodeGap,
        int orderingSweeps,
        int positioningPasses)
    {
        int n = sizes.Length;
        if (n == 1)
        {
            return new ComponentLayout([new Point(0, 0)], [0], 1, sizes[0], 0, 0);
        }

        var (dagEdges, reversedCount) = BreakCycles(n, edges);
        var ranks = AssignRanks(n, dagEdges, out int rankCount);
        var layered = new LayeredGraph(n, ranks, rankCount, dagEdges);
        int crossings = ReduceCrossings(layered, orderingSweeps);

        var breadth = new double[layered.Count];
        for (int v = 0; v < n; v++)
        {
            breadth[v] = topToBottom ? sizes[v].Width : sizes[v].Height;
        }

        var cross = AssignCrossCoordinates(layered, breadth, nodeGap, positioningPasses);

        // Main-axis rank offsets
        var rankStart = new double[rankCount];
        for (int r = 0; r + 1 < rankCount; r++)
        {
            double maxDepth = 0.0;
            for (int i = 0; i < layered.Layers[r].Count; i++)
            {
                int v = layered.Layers[r][i];
                if (v < n)
                {
                    maxDepth = Math.Max(maxDepth, topToBottom ? sizes[v].Height : sizes[v].Width);
                }
            }
            rankStart[r + 1] = rankStart[r] + maxDepth + rankGap;
        }

        double minCross = double.PositiveInfinity;
        for (int v = 0; v < n; v++)
        {
            minCross = Math.Min(minCross, cross[v]);
        }

        var positions = new Point[n];
        double maxW = 0.0;
        double maxH = 0.0;
        for (int r = 0; r < rankCount; r++)
        {
            var layer = layered.Layers[r];
            for (int i = 0; i < layer.Count; i++)
            {
                int v = layer[i];
                if (v >= n) continue;
                double cCoord = cross[v] - minCross;
                positions[v] = topToBottom
                    ? new Point((float)cCoord, (float)rankStart[r])
                    : new Point((float)rankStart[r], (float)cCoord);
                maxW = Math.Max(maxW, positions[v].X + sizes[v].Width);
                maxH = Math.Max(maxH, positions[v].Y + sizes[v].Height);
            }
        }

        return new ComponentLayout(positions, ranks, rankCount, new Size((float)maxW, (float)maxH), reversedCount, crossings);
    }

    private static (List<(int From, int To)> Edges, int ReversedCount) BreakCycles(int n, List<(int Source, int Target)> edges)
    {
        var outgoing = new List<int>[n];
        var inDegree = new int[n];
        for (int v = 0; v < n; v++) outgoing[v] = new List<int>();

        var seen = new HashSet<(int, int)>();
        for (int i = 0; i < edges.Count; i++)
        {
            var (s, t) = edges[i];
            if (s != t && seen.Add((s, t)))
            {
                outgoing[s].Add(i);
                inDegree[t]++;
            }
        }

        // Visit zero-indegree roots first so DAGs never reverse forward edges.
        var order = new List<int>(n);
        for (int v = 0; v < n; v++)
        {
            if (inDegree[v] == 0) order.Add(v);
        }
        for (int v = 0; v < n; v++)
        {
            if (inDegree[v] > 0) order.Add(v);
        }

        var state = new byte[n]; // 0 unvisited, 1 on stack, 2 done
        var back = new bool[edges.Count];
        var stack = new Stack<(int Node, int Next)>();

        for (int oi = 0; oi < order.Count; oi++)
        {
            int root = order[oi];
            if (state[root] != 0) continue;
            state[root] = 1;
            stack.Push((root, 0));
            while (stack.Count > 0)
            {
                var (v, next) = stack.Pop();
                if (next < outgoing[v].Count)
                {
                    stack.Push((v, next + 1));
                    int eIdx = outgoing[v][next];
                    int w = edges[eIdx].Target;
                    if (state[w] == 1)
                    {
                        back[eIdx] = true;
                    }
                    else if (state[w] == 0)
                    {
                        state[w] = 1;
                        stack.Push((w, 0));
                    }
                }
                else
                {
                    state[v] = 2;
                }
            }
        }

        var dagEdges = new List<(int, int)>(edges.Count);
        var kept = new HashSet<(int, int)>();
        int reversedCount = 0;
        for (int v = 0; v < n; v++)
        {
            for (int j = 0; j < outgoing[v].Count; j++)
            {
                int eIdx = outgoing[v][j];
                var (s, t) = edges[eIdx];
                if (back[eIdx])
                {
                    (s, t) = (t, s);
                    reversedCount++;
                }
                if (kept.Add((s, t)))
                {
                    dagEdges.Add((s, t));
                }
            }
        }

        return (dagEdges, reversedCount);
    }

    private static int[] AssignRanks(int n, List<(int From, int To)> edges, out int rankCount)
    {
        var succ = new List<int>[n];
        var inDeg = new int[n];
        for (int v = 0; v < n; v++) succ[v] = new List<int>();
        for (int i = 0; i < edges.Count; i++)
        {
            var (from, to) = edges[i];
            succ[from].Add(to);
            inDeg[to]++;
        }

        // Kahn topological sort
        var topo = new List<int>(n);
        var rem = (int[])inDeg.Clone();
        var queue = new Queue<int>();
        for (int v = 0; v < n; v++)
        {
            if (rem[v] == 0) queue.Enqueue(v);
        }
        while (queue.Count > 0)
        {
            int v = queue.Dequeue();
            topo.Add(v);
            for (int i = 0; i < succ[v].Count; i++)
            {
                int w = succ[v][i];
                if (--rem[w] == 0) queue.Enqueue(w);
            }
        }

        // Longest path from sources
        var ranks = new int[n];
        for (int i = 0; i < topo.Count; i++)
        {
            int v = topo[i];
            for (int j = 0; j < succ[v].Count; j++)
            {
                int w = succ[v][j];
                if (ranks[w] < ranks[v] + 1)
                {
                    ranks[w] = ranks[v] + 1;
                }
            }
        }

        // Pull sources forward to sit adjacent to their earliest successor
        for (int i = topo.Count - 1; i >= 0; i--)
        {
            int v = topo[i];
            if (inDeg[v] == 0 && succ[v].Count > 0)
            {
                int earliest = int.MaxValue;
                for (int j = 0; j < succ[v].Count; j++)
                {
                    earliest = Math.Min(earliest, ranks[succ[v][j]]);
                }
                ranks[v] = earliest - 1;
            }
        }

        // Compact ranks to 0..rankCount-1
        var used = new SortedSet<int>(ranks);
        var remap = new Dictionary<int, int>(used.Count);
        foreach (int r in used)
        {
            remap[r] = remap.Count;
        }
        for (int v = 0; v < n; v++)
        {
            ranks[v] = remap[ranks[v]];
        }
        rankCount = remap.Count;
        return ranks;
    }

    private static int ReduceCrossings(LayeredGraph graph, int sweeps)
    {
        int best = graph.CountCrossings();
        var bestOrder = graph.SnapshotOrder();
        for (int sweep = 0; sweep < sweeps && best > 0; sweep++)
        {
            if (sweep % 2 == 0)
            {
                for (int r = 1; r < graph.Layers.Length; r++)
                {
                    graph.Reorder(r, graph.Up);
                }
            }
            else
            {
                for (int r = graph.Layers.Length - 2; r >= 0; r--)
                {
                    graph.Reorder(r, graph.Down);
                }
            }
            int c = graph.CountCrossings();
            if (c < best)
            {
                best = c;
                bestOrder = graph.SnapshotOrder();
            }
        }
        graph.RestoreOrder(bestOrder);
        return best;
    }

    private static double[] AssignCrossCoordinates(LayeredGraph graph, double[] breadth, double gap, int passes)
    {
        var x = new double[graph.Count];
        double widest = 0.0;
        var widths = new double[graph.Layers.Length];
        for (int r = 0; r < graph.Layers.Length; r++)
        {
            var layer = graph.Layers[r];
            double w = 0.0;
            for (int i = 0; i < layer.Count; i++)
            {
                w += breadth[layer[i]] + (i > 0 ? gap : 0.0);
            }
            widths[r] = w;
            widest = Math.Max(widest, w);
        }
        for (int r = 0; r < graph.Layers.Length; r++)
        {
            double cursor = (widest - widths[r]) * 0.5;
            var layer = graph.Layers[r];
            for (int i = 0; i < layer.Count; i++)
            {
                int v = layer[i];
                x[v] = cursor;
                cursor += breadth[v] + gap;
            }
        }

        for (int pass = 0; pass < passes; pass++)
        {
            if (pass % 2 == 0)
            {
                for (int r = 1; r < graph.Layers.Length; r++)
                {
                    CenterLayer(graph.Layers[r], graph.Up, graph.RealCount, breadth, gap, x);
                }
            }
            else
            {
                for (int r = graph.Layers.Length - 2; r >= 0; r--)
                {
                    CenterLayer(graph.Layers[r], graph.Down, graph.RealCount, breadth, gap, x);
                }
            }
        }
        return x;
    }

    private static void CenterLayer(List<int> layer, List<int>[] neighbors, int realCount, double[] breadth, double gap, double[] x)
    {
        int count = layer.Count;
        if (count == 0) return;

        var targets = new double[count];
        var weights = new double[count];
        var offsets = new double[count];

        for (int i = 0; i < count; i++)
        {
            int v = layer[i];
            offsets[i] = i == 0 ? 0.0 : offsets[i - 1] + breadth[layer[i - 1]] + gap;
            var adj = neighbors[v];
            double center;
            if (adj.Count > 0)
            {
                center = 0.0;
                for (int j = 0; j < adj.Count; j++)
                {
                    int u = adj[j];
                    center += x[u] + breadth[u] * 0.5;
                }
                center /= adj.Count;
                weights[i] = adj.Count * (v >= realCount ? DummyWeight : 1.0);
            }
            else
            {
                center = x[v] + breadth[v] * 0.5;
                weights[i] = LooseWeight;
            }
            targets[i] = center - breadth[v] * 0.5 - offsets[i];
        }

        // Pool-adjacent-violators (weighted isotonic regression)
        var bWeight = new double[count];
        var bSum = new double[count];
        var bLen = new int[count];
        int blocks = 0;

        for (int i = 0; i < count; i++)
        {
            bWeight[blocks] = weights[i];
            bSum[blocks] = weights[i] * targets[i];
            bLen[blocks] = 1;
            blocks++;

            while (blocks > 1 && bSum[blocks - 2] / bWeight[blocks - 2] > bSum[blocks - 1] / bWeight[blocks - 1])
            {
                bWeight[blocks - 2] += bWeight[blocks - 1];
                bSum[blocks - 2] += bSum[blocks - 1];
                bLen[blocks - 2] += bLen[blocks - 1];
                blocks--;
            }
        }

        int idx = 0;
        for (int b = 0; b < blocks; b++)
        {
            double val = bSum[b] / bWeight[b];
            for (int k = 0; k < bLen[b]; k++, idx++)
            {
                x[layer[idx]] = val + offsets[idx];
            }
        }
    }

    private sealed class LayeredGraph
    {
        public readonly int RealCount;
        public readonly List<int>[] Layers;
        public readonly List<int>[] Up;
        public readonly List<int>[] Down;
        private readonly int[] _position;

        public LayeredGraph(int realCount, int[] ranks, int rankCount, List<(int From, int To)> edges)
        {
            RealCount = realCount;
            var nodeRanks = new List<int>(ranks);
            var links = new List<(int, int)>();

            for (int i = 0; i < edges.Count; i++)
            {
                var (from, to) = edges[i];
                int prev = from;
                for (int r = ranks[from] + 1; r < ranks[to]; r++)
                {
                    int dummy = nodeRanks.Count;
                    nodeRanks.Add(r);
                    links.Add((prev, dummy));
                    prev = dummy;
                }
                links.Add((prev, to));
            }

            int total = nodeRanks.Count;
            Up = new List<int>[total];
            Down = new List<int>[total];
            for (int v = 0; v < total; v++)
            {
                Up[v] = new List<int>();
                Down[v] = new List<int>();
            }
            for (int i = 0; i < links.Count; i++)
            {
                var (u, v) = links[i];
                Down[u].Add(v);
                Up[v].Add(u);
            }

            Layers = new List<int>[rankCount];
            for (int r = 0; r < rankCount; r++) Layers[r] = new List<int>();
            for (int v = 0; v < total; v++) Layers[nodeRanks[v]].Add(v);

            _position = new int[total];
            UpdatePositions();
        }

        public int Count => _position.Length;

        public void Reorder(int rank, List<int>[] neighbors)
        {
            var layer = Layers[rank];
            var movable = new List<(double Key, int Pos, int Node)>();
            for (int i = 0; i < layer.Count; i++)
            {
                int v = layer[i];
                var adj = neighbors[v];
                if (adj.Count == 0) continue;
                double sum = 0.0;
                for (int j = 0; j < adj.Count; j++) sum += _position[adj[j]];
                movable.Add((sum / adj.Count, _position[v], v));
            }
            movable.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Pos.CompareTo(b.Pos));
            int next = 0;
            for (int i = 0; i < layer.Count; i++)
            {
                if (neighbors[layer[i]].Count > 0)
                {
                    layer[i] = movable[next++].Node;
                }
            }
            for (int i = 0; i < layer.Count; i++) _position[layer[i]] = i;
        }

        public int CountCrossings()
        {
            int total = 0;
            var pairs = new List<(int Upper, int Lower)>();
            for (int r = 0; r + 1 < Layers.Length; r++)
            {
                pairs.Clear();
                var upper = Layers[r];
                for (int i = 0; i < upper.Count; i++)
                {
                    int u = upper[i];
                    var down = Down[u];
                    for (int j = 0; j < down.Count; j++)
                    {
                        pairs.Add((_position[u], _position[down[j]]));
                    }
                }
                pairs.Sort();
                int size = Layers[r + 1].Count;
                var tree = new int[size + 1];
                int inserted = 0;
                for (int p = 0; p < pairs.Count; p++)
                {
                    int lower = pairs[p].Lower;
                    int notGreater = 0;
                    for (int i = lower + 1; i > 0; i -= i & -i) notGreater += tree[i];
                    total += inserted - notGreater;
                    for (int i = lower + 1; i <= size; i += i & -i) tree[i]++;
                    inserted++;
                }
            }
            return total;
        }

        public int[][] SnapshotOrder()
        {
            var snap = new int[Layers.Length][];
            for (int r = 0; r < Layers.Length; r++) snap[r] = Layers[r].ToArray();
            return snap;
        }

        public void RestoreOrder(int[][] snap)
        {
            for (int r = 0; r < Layers.Length; r++)
            {
                Layers[r].Clear();
                Layers[r].AddRange(snap[r]);
            }
            UpdatePositions();
        }

        private void UpdatePositions()
        {
            for (int r = 0; r < Layers.Length; r++)
            {
                var layer = Layers[r];
                for (int i = 0; i < layer.Count; i++) _position[layer[i]] = i;
            }
        }
    }
}
