using System;
using System.Collections.Generic;

namespace AwA.Arc.Spreadsheet;

/// <summary>
/// Cross-sheet formula dependency graph with incremental topological recalculation (Kahn's algorithm)
/// and iterative Tarjan SCC cycle detection so deep chains never overflow the stack.
/// </summary>
internal sealed class SpreadsheetDependencyGraph
{
    private sealed class NodeDeps
    {
        public FormulaExpr Ast { get; }
        public HashSet<SpreadsheetSheetCellRef> Precedents { get; } = new();
        public List<(string SheetName, SpreadsheetRange Range)> RangePrecedents { get; } = new();

        public NodeDeps(FormulaExpr ast)
        {
            Ast = ast;
        }
    }

    private readonly Dictionary<SpreadsheetSheetCellRef, NodeDeps> _nodes = new();
    private readonly Dictionary<SpreadsheetSheetCellRef, HashSet<SpreadsheetSheetCellRef>> _exactDependents = new();
    private readonly Dictionary<string, List<(SpreadsheetRange Range, SpreadsheetSheetCellRef Dependent)>> _rangeDependentsBySheet =
        new(StringComparer.OrdinalIgnoreCase);

    public void Clear()
    {
        _nodes.Clear();
        _exactDependents.Clear();
        _rangeDependentsBySheet.Clear();
    }

    public FormulaExpr? GetAst(SpreadsheetSheetCellRef node)
        => _nodes.TryGetValue(node, out NodeDeps? deps) ? deps.Ast : null;

    public IReadOnlyCollection<SpreadsheetSheetCellRef> GetPrecedents(SpreadsheetSheetCellRef node)
        => _nodes.TryGetValue(node, out NodeDeps? deps) ? deps.Precedents : Array.Empty<SpreadsheetSheetCellRef>();

    public IReadOnlyList<(string SheetName, SpreadsheetRange Range)> GetRangePrecedents(SpreadsheetSheetCellRef node)
        => _nodes.TryGetValue(node, out NodeDeps? deps) ? deps.RangePrecedents : Array.Empty<(string, SpreadsheetRange)>();

    public List<SpreadsheetSheetCellRef> GetDirectDependents(SpreadsheetSheetCellRef cell)
    {
        var result = new List<SpreadsheetSheetCellRef>();
        HashSet<SpreadsheetSheetCellRef>? seen = null;

        if (_exactDependents.TryGetValue(cell, out HashSet<SpreadsheetSheetCellRef>? exact))
        {
            foreach (SpreadsheetSheetCellRef dep in exact)
            {
                seen ??= new HashSet<SpreadsheetSheetCellRef>();
                if (seen.Add(dep)) result.Add(dep);
            }
        }

        if (_rangeDependentsBySheet.TryGetValue(cell.SheetName, out List<(SpreadsheetRange Range, SpreadsheetSheetCellRef Dependent)>? ranges))
        {
            for (int i = 0; i < ranges.Count; i++)
            {
                if (ranges[i].Range.Contains(cell.Row, cell.Column))
                {
                    seen ??= new HashSet<SpreadsheetSheetCellRef>();
                    if (seen.Add(ranges[i].Dependent)) result.Add(ranges[i].Dependent);
                }
            }
        }

        return result;
    }

    public void SetFormula(SpreadsheetSheetCellRef cell, string formula)
    {
        RemoveFormula(cell);
        FormulaExpr ast = SpreadsheetFormulaParser.Parse(formula);
        FormulaDependencies raw = SpreadsheetFormulaParser.CollectDependencies(ast, cell.SheetName);

        var entry = new NodeDeps(ast);
        for (int i = 0; i < raw.Cells.Count; i++)
        {
            SpreadsheetSheetCellRef p = raw.Cells[i];
            if (entry.Precedents.Add(p))
            {
                if (!_exactDependents.TryGetValue(p, out HashSet<SpreadsheetSheetCellRef>? deps))
                {
                    deps = new HashSet<SpreadsheetSheetCellRef>();
                    _exactDependents[p] = deps;
                }
                deps.Add(cell);
            }
        }

        for (int i = 0; i < raw.Ranges.Count; i++)
        {
            (string sheetName, SpreadsheetRange range) = raw.Ranges[i];
            entry.RangePrecedents.Add((sheetName, range));
            if (!_rangeDependentsBySheet.TryGetValue(sheetName, out List<(SpreadsheetRange, SpreadsheetSheetCellRef)>? list))
            {
                list = new List<(SpreadsheetRange, SpreadsheetSheetCellRef)>();
                _rangeDependentsBySheet[sheetName] = list;
            }
            list.Add((range, cell));
        }

        _nodes[cell] = entry;
    }

    public void RemoveFormula(SpreadsheetSheetCellRef cell)
    {
        if (!_nodes.Remove(cell, out NodeDeps? old)) return;

        foreach (SpreadsheetSheetCellRef p in old.Precedents)
        {
            if (_exactDependents.TryGetValue(p, out HashSet<SpreadsheetSheetCellRef>? deps))
            {
                deps.Remove(cell);
                if (deps.Count == 0) _exactDependents.Remove(p);
            }
        }

        for (int i = 0; i < old.RangePrecedents.Count; i++)
        {
            string sheetName = old.RangePrecedents[i].SheetName;
            if (_rangeDependentsBySheet.TryGetValue(sheetName, out List<(SpreadsheetRange Range, SpreadsheetSheetCellRef Dependent)>? list))
            {
                for (int j = list.Count - 1; j >= 0; j--)
                {
                    if (list[j].Dependent.Equals(cell))
                    {
                        list.RemoveAt(j);
                    }
                }
                if (list.Count == 0) _rangeDependentsBySheet.Remove(sheetName);
            }
        }
    }

    /// <summary>
    /// Computes the dirty closure of formula cells reachable from <paramref name="roots"/>,
    /// returns them in safe topological evaluation order, and isolates cycle SCC members.
    /// </summary>
    public (List<SpreadsheetSheetCellRef> EvalOrder, HashSet<SpreadsheetSheetCellRef> CycleNodes)
        BuildEvaluationPlan(IEnumerable<SpreadsheetSheetCellRef> roots)
    {
        var dirtySet = new HashSet<SpreadsheetSheetCellRef>();
        var queue = new Queue<SpreadsheetSheetCellRef>();

        foreach (SpreadsheetSheetCellRef root in roots)
        {
            if (_nodes.ContainsKey(root) && dirtySet.Add(root))
            {
                queue.Enqueue(root);
            }
            else
            {
                // Even if root itself is a literal, enqueue its dependents
                List<SpreadsheetSheetCellRef> deps = GetDirectDependents(root);
                for (int i = 0; i < deps.Count; i++)
                {
                    if (_nodes.ContainsKey(deps[i]) && dirtySet.Add(deps[i]))
                    {
                        queue.Enqueue(deps[i]);
                    }
                }
            }
        }

        while (queue.Count > 0)
        {
            SpreadsheetSheetCellRef cur = queue.Dequeue();
            List<SpreadsheetSheetCellRef> deps = GetDirectDependents(cur);
            for (int i = 0; i < deps.Count; i++)
            {
                if (_nodes.ContainsKey(deps[i]) && dirtySet.Add(deps[i]))
                {
                    queue.Enqueue(deps[i]);
                }
            }
        }

        return PlanForDirtySet(dirtySet);
    }

    public (List<SpreadsheetSheetCellRef> EvalOrder, HashSet<SpreadsheetSheetCellRef> CycleNodes)
        BuildFullEvaluationPlan()
        => PlanForDirtySet(new HashSet<SpreadsheetSheetCellRef>(_nodes.Keys));

    private (List<SpreadsheetSheetCellRef> EvalOrder, HashSet<SpreadsheetSheetCellRef> CycleNodes)
        PlanForDirtySet(HashSet<SpreadsheetSheetCellRef> dirtySet)
    {
        var evalOrder = new List<SpreadsheetSheetCellRef>(dirtySet.Count);
        var cycleNodes = new HashSet<SpreadsheetSheetCellRef>();
        if (dirtySet.Count == 0) return (evalOrder, cycleNodes);

        // Compute induced subgraph adjacency (precedent -> dependents) and in-degree counts
        var inDegree = new Dictionary<SpreadsheetSheetCellRef, int>(dirtySet.Count);
        var adj = new Dictionary<SpreadsheetSheetCellRef, List<SpreadsheetSheetCellRef>>(dirtySet.Count);
        foreach (SpreadsheetSheetCellRef u in dirtySet)
        {
            inDegree[u] = 0;
        }

        foreach (SpreadsheetSheetCellRef u in dirtySet)
        {
            List<SpreadsheetSheetCellRef> deps = GetDirectDependents(u);
            if (deps.Count == 0) continue;
            var filtered = new List<SpreadsheetSheetCellRef>();
            for (int i = 0; i < deps.Count; i++)
            {
                SpreadsheetSheetCellRef v = deps[i];
                if (dirtySet.Contains(v))
                {
                    filtered.Add(v);
                    inDegree[v]++;
                }
            }
            if (filtered.Count > 0) adj[u] = filtered;
        }

        // Kahn's topological sort
        var ready = new Queue<SpreadsheetSheetCellRef>();
        foreach (KeyValuePair<SpreadsheetSheetCellRef, int> kv in inDegree)
        {
            if (kv.Value == 0) ready.Enqueue(kv.Key);
        }

        var visited = new HashSet<SpreadsheetSheetCellRef>(dirtySet.Count);
        while (ready.Count > 0)
        {
            SpreadsheetSheetCellRef u = ready.Dequeue();
            visited.Add(u);
            evalOrder.Add(u);
            if (adj.TryGetValue(u, out List<SpreadsheetSheetCellRef>? nexts))
            {
                for (int i = 0; i < nexts.Count; i++)
                {
                    SpreadsheetSheetCellRef v = nexts[i];
                    int deg = --inDegree[v];
                    if (deg == 0) ready.Enqueue(v);
                }
            }
        }

        if (visited.Count == dirtySet.Count)
        {
            return (evalOrder, cycleNodes);
        }

        // Remaining nodes contain one or more cycles (plus possibly their downstream dependents).
        // Use iterative Tarjan's SCC on the remaining induced subgraph so cycles are marked #CIRCULAR!
        // and downstream cells (e.g. IFERROR(cycleCell, 42)) still evaluate cleanly afterwards.
        var remaining = new HashSet<SpreadsheetSheetCellRef>();
        foreach (SpreadsheetSheetCellRef u in dirtySet)
        {
            if (!visited.Contains(u)) remaining.Add(u);
        }

        List<List<SpreadsheetSheetCellRef>> sccs = FindSccsIterative(remaining, adj);
        // Tarjan emits sinks first on precedent->dependent edges; reversing gives upstream SCCs first.
        for (int i = sccs.Count - 1; i >= 0; i--)
        {
            List<SpreadsheetSheetCellRef> scc = sccs[i];
            if (scc.Count > 1)
            {
                for (int j = 0; j < scc.Count; j++) cycleNodes.Add(scc[j]);
            }
            else
            {
                SpreadsheetSheetCellRef single = scc[0];
                bool selfLoop = false;
                if (adj.TryGetValue(single, out List<SpreadsheetSheetCellRef>? nexts))
                {
                    for (int j = 0; j < nexts.Count; j++)
                    {
                        if (nexts[j].Equals(single)) { selfLoop = true; break; }
                    }
                }
                if (selfLoop)
                {
                    cycleNodes.Add(single);
                }
                else
                {
                    evalOrder.Add(single);
                }
            }
        }

        return (evalOrder, cycleNodes);
    }

    private static List<List<SpreadsheetSheetCellRef>> FindSccsIterative(
        HashSet<SpreadsheetSheetCellRef> nodes,
        Dictionary<SpreadsheetSheetCellRef, List<SpreadsheetSheetCellRef>> adj)
    {
        var indexMap = new Dictionary<SpreadsheetSheetCellRef, int>(nodes.Count);
        var lowLink = new Dictionary<SpreadsheetSheetCellRef, int>(nodes.Count);
        var onStack = new HashSet<SpreadsheetSheetCellRef>(nodes.Count);
        var tarjanStack = new Stack<SpreadsheetSheetCellRef>();
        var callStack = new Stack<(SpreadsheetSheetCellRef Node, int EdgeIndex)>();
        var result = new List<List<SpreadsheetSheetCellRef>>();
        int nextIndex = 0;

        foreach (SpreadsheetSheetCellRef start in nodes)
        {
            if (indexMap.ContainsKey(start)) continue;

            indexMap[start] = nextIndex;
            lowLink[start] = nextIndex;
            nextIndex++;
            tarjanStack.Push(start);
            onStack.Add(start);
            callStack.Push((start, 0));

            while (callStack.Count > 0)
            {
                (SpreadsheetSheetCellRef v, int edgeIdx) = callStack.Pop();
                List<SpreadsheetSheetCellRef>? neighbors = adj.TryGetValue(v, out List<SpreadsheetSheetCellRef>? list) ? list : null;
                bool descended = false;

                while (neighbors is not null && edgeIdx < neighbors.Count)
                {
                    SpreadsheetSheetCellRef w = neighbors[edgeIdx++];
                    if (!nodes.Contains(w)) continue;

                    if (!indexMap.ContainsKey(w))
                    {
                        callStack.Push((v, edgeIdx));
                        indexMap[w] = nextIndex;
                        lowLink[w] = nextIndex;
                        nextIndex++;
                        tarjanStack.Push(w);
                        onStack.Add(w);
                        callStack.Push((w, 0));
                        descended = true;
                        break;
                    }
                    if (onStack.Contains(w))
                    {
                        lowLink[v] = Math.Min(lowLink[v], indexMap[w]);
                    }
                }

                if (descended) continue;

                if (lowLink[v] == indexMap[v])
                {
                    var scc = new List<SpreadsheetSheetCellRef>();
                    while (true)
                    {
                        SpreadsheetSheetCellRef w = tarjanStack.Pop();
                        onStack.Remove(w);
                        scc.Add(w);
                        if (w.Equals(v)) break;
                    }
                    result.Add(scc);
                }

                if (callStack.Count > 0)
                {
                    SpreadsheetSheetCellRef parent = callStack.Peek().Node;
                    lowLink[parent] = Math.Min(lowLink[parent], lowLink[v]);
                }
            }
        }

        return result;
    }
}
