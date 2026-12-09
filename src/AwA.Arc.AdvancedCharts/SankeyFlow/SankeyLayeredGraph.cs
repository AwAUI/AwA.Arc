using System;
using System.Collections.Generic;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Simplified Sugiyama layered-graph cycle breaker and barycenter crossing minimizer ported 1:1 from
/// <c>TKCode.Arc.Primitives.LayeredGraphLayout</c>. Reverses DFS back-edges to form a DAG, assigns
/// longest-path ranks, routes long edges through dummy nodes, and runs barycenter sweeps scored by a
/// Fenwick-tree inversion counter to produce crossing-minimized initial column seed orders.
/// </summary>
internal static class SankeyLayeredGraph
{
    public readonly record struct Edge(int Source, int Target);

    public readonly struct Result
    {
        public required int[] Orders { get; init; }
        public required int[] ReversedEdges { get; init; }
        public required int Crossings { get; init; }
    }

    public static Result Arrange(int nodeCount, IReadOnlyList<Edge> edges, int orderingSweeps = 6)
    {
        if (nodeCount <= 0)
        {
            return new Result { Orders = [], ReversedEdges = [], Crossings = 0 };
        }

        var (dagEdges, reversed) = BreakCycles(nodeCount, edges);
        var ranks = AssignRanks(nodeCount, dagEdges, out int rankCount);
        var graph = new LayeredGraph(nodeCount, ranks, rankCount, dagEdges);
        int crossings = Order(graph, orderingSweeps);

        var orders = new int[nodeCount];
        for (int r = 0; r < rankCount; r++)
        {
            int order = 0;
            foreach (int v in graph.Layers[r])
            {
                if (v < nodeCount)
                {
                    orders[v] = order++;
                }
            }
        }

        return new Result { Orders = orders, ReversedEdges = reversed, Crossings = crossings };
    }

    private static (List<(int From, int To)> Edges, int[] Reversed) BreakCycles(int n, IReadOnlyList<Edge> edges)
    {
        var outgoing = new List<int>[n];
        for (int v = 0; v < n; v++)
        {
            outgoing[v] = [];
        }

        var seen = new HashSet<(int, int)>();
        for (int i = 0; i < edges.Count; i++)
        {
            int s = edges[i].Source;
            int t = edges[i].Target;
            if ((uint)s >= (uint)n || (uint)t >= (uint)n)
            {
                continue;
            }
            if (s != t && seen.Add((s, t)))
            {
                outgoing[s].Add(i);
            }
        }

        // Iterative DFS in node and edge order; an edge into a node still on the stack closes a cycle.
        var state = new byte[n];
        var back = new bool[edges.Count];
        var stack = new Stack<(int Node, int Next)>();
        for (int root = 0; root < n; root++)
        {
            if (state[root] != 0)
            {
                continue;
            }
            state[root] = 1;
            stack.Push((root, 0));
            while (stack.Count > 0)
            {
                var (v, next) = stack.Pop();
                if (next < outgoing[v].Count)
                {
                    stack.Push((v, next + 1));
                    int e = outgoing[v][next];
                    int w = edges[e].Target;
                    if (state[w] == 1)
                    {
                        back[e] = true;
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

        var result = new List<(int, int)>();
        var reversed = new List<int>();
        var kept = new HashSet<(int, int)>();
        for (int v = 0; v < n; v++)
        {
            foreach (int e in outgoing[v])
            {
                int s = edges[e].Source;
                int t = edges[e].Target;
                if (back[e])
                {
                    (s, t) = (t, s);
                    reversed.Add(e);
                }
                if (kept.Add((s, t)))
                {
                    result.Add((s, t));
                }
            }
        }
        reversed.Sort();
        return (result, reversed.ToArray());
    }

    private static int[] AssignRanks(int n, List<(int From, int To)> edges, out int rankCount)
    {
        var successors = new List<int>[n];
        var predecessorCount = new int[n];
        for (int v = 0; v < n; v++)
        {
            successors[v] = [];
        }
        foreach (var (from, to) in edges)
        {
            successors[from].Add(to);
            predecessorCount[to]++;
        }

        var topo = new List<int>(n);
        var remaining = (int[])predecessorCount.Clone();
        var queue = new Queue<int>();
        for (int v = 0; v < n; v++)
        {
            if (remaining[v] == 0)
            {
                queue.Enqueue(v);
            }
        }
        while (queue.Count > 0)
        {
            int v = queue.Dequeue();
            topo.Add(v);
            foreach (int w in successors[v])
            {
                if (--remaining[w] == 0)
                {
                    queue.Enqueue(w);
                }
            }
        }

        var ranks = new int[n];
        foreach (int v in topo)
        {
            foreach (int w in successors[v])
            {
                ranks[w] = Math.Max(ranks[w], ranks[v] + 1);
            }
        }

        // Pull sources down next to their earliest successor to shorten long spans.
        for (int i = topo.Count - 1; i >= 0; i--)
        {
            int v = topo[i];
            if (predecessorCount[v] == 0 && successors[v].Count > 0)
            {
                int first = int.MaxValue;
                foreach (int w in successors[v])
                {
                    first = Math.Min(first, ranks[w]);
                }
                ranks[v] = first - 1;
            }
        }

        var used = new SortedSet<int>(ranks);
        var map = new Dictionary<int, int>(used.Count);
        foreach (int r in used)
        {
            map[r] = map.Count;
        }
        for (int v = 0; v < n; v++)
        {
            ranks[v] = map[ranks[v]];
        }
        rankCount = map.Count;
        return ranks;
    }

    private static int Order(LayeredGraph graph, int sweeps)
    {
        int best = graph.CountCrossings();
        var bestLayers = graph.SnapshotOrder();
        for (int sweep = 0; sweep < sweeps && best > 0; sweep++)
        {
            bool down = (sweep & 1) == 0;
            if (down)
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

            int crossings = graph.CountCrossings();
            if (crossings < best)
            {
                best = crossings;
                bestLayers = graph.SnapshotOrder();
            }
        }
        graph.RestoreOrder(bestLayers);
        return best;
    }

    private sealed class LayeredGraph
    {
        public readonly List<int>[] Layers;
        public readonly List<int>[] Up;
        public readonly List<int>[] Down;
        private readonly int[] _position;

        public LayeredGraph(int realCount, int[] ranks, int rankCount, List<(int From, int To)> edges)
        {
            var nodeRanks = new List<int>(ranks);
            var links = new List<(int, int)>();
            foreach (var (from, to) in edges)
            {
                int previous = from;
                for (int r = ranks[from] + 1; r < ranks[to]; r++)
                {
                    int dummy = nodeRanks.Count;
                    nodeRanks.Add(r);
                    links.Add((previous, dummy));
                    previous = dummy;
                }
                links.Add((previous, to));
            }

            int count = nodeRanks.Count;
            Up = new List<int>[count];
            Down = new List<int>[count];
            for (int v = 0; v < count; v++)
            {
                Up[v] = [];
                Down[v] = [];
            }
            foreach (var (u, v) in links)
            {
                Down[u].Add(v);
                Up[v].Add(u);
            }

            Layers = new List<int>[rankCount];
            for (int r = 0; r < rankCount; r++)
            {
                Layers[r] = [];
            }
            for (int v = 0; v < count; v++)
            {
                Layers[nodeRanks[v]].Add(v);
            }
            _position = new int[count];
            UpdatePositions();
        }

        public void Reorder(int rank, List<int>[] neighbours)
        {
            var layer = Layers[rank];
            var movable = new List<(double Key, int Position, int Node)>();
            foreach (int v in layer)
            {
                var adjacent = neighbours[v];
                if (adjacent.Count == 0)
                {
                    continue;
                }
                double sum = 0.0;
                foreach (int u in adjacent)
                {
                    sum += _position[u];
                }
                movable.Add((sum / adjacent.Count, _position[v], v));
            }

            movable.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Position.CompareTo(b.Position));
            int next = 0;
            for (int i = 0; i < layer.Count; i++)
            {
                if (neighbours[layer[i]].Count > 0)
                {
                    layer[i] = movable[next++].Node;
                }
            }
            for (int i = 0; i < layer.Count; i++)
            {
                _position[layer[i]] = i;
            }
        }

        public int CountCrossings()
        {
            int total = 0;
            var pairs = new List<(int Upper, int Lower)>();
            for (int r = 0; r + 1 < Layers.Length; r++)
            {
                pairs.Clear();
                foreach (int u in Layers[r])
                {
                    foreach (int v in Down[u])
                    {
                        pairs.Add((_position[u], _position[v]));
                    }
                }
                pairs.Sort();
                int size = Layers[r + 1].Count;
                var tree = new int[size + 1];
                int inserted = 0;
                foreach (var (_, lower) in pairs)
                {
                    int notGreater = 0;
                    for (int i = lower + 1; i > 0; i -= i & -i)
                    {
                        notGreater += tree[i];
                    }
                    total += inserted - notGreater;
                    for (int i = lower + 1; i <= size; i += i & -i)
                    {
                        tree[i]++;
                    }
                    inserted++;
                }
            }
            return total;
        }

        public int[][] SnapshotOrder()
        {
            var snapshot = new int[Layers.Length][];
            for (int r = 0; r < Layers.Length; r++)
            {
                snapshot[r] = Layers[r].ToArray();
            }
            return snapshot;
        }

        public void RestoreOrder(int[][] snapshot)
        {
            for (int r = 0; r < Layers.Length; r++)
            {
                Layers[r].Clear();
                Layers[r].AddRange(snapshot[r]);
            }
            UpdatePositions();
        }

        private void UpdatePositions()
        {
            foreach (var layer in Layers)
            {
                for (int i = 0; i < layer.Count; i++)
                {
                    _position[layer[i]] = i;
                }
            }
        }
    }
}
