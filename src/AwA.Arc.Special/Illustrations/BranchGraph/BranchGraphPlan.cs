using System;
using System.Collections.Generic;

namespace AwA.Arc.Special;

/// <summary>How an edge leaves its parent: straight down its lane, out to a new branch, or into a merge.</summary>
internal enum BranchGraphEdgeKind
{
    /// <summary>Parent and child share a lane.</summary>
    Straight,

    /// <summary>The child starts a branch: the edge leaves the parent's row and turns into the child's lane.</summary>
    BranchOff,

    /// <summary>The child joins another lane: the edge runs down the parent's lane and turns in just before the child.</summary>
    MergeIn,
}

/// <summary>One commit as planned: its lane, its parents and what it does.</summary>
internal sealed class BranchGraphNode
{
    public required BranchGraphCommit Commit { get; init; }

    public required int Index { get; init; }

    public required string Id { get; init; }

    public required string Branch { get; init; }

    public int Lane { get; set; }

    /// <summary>The branch's position among the branches (its color).</summary>
    public int BranchIndex { get; set; }

    public int[] Parents { get; set; } = [];

    public BranchGraphCommitKind Kind { get; set; }

    /// <summary>For a branch's first commit, the branch it left; for a merge, the branch merged in.</summary>
    public string? Other { get; set; }
}

/// <summary>An edge from a parent to a child.</summary>
internal readonly record struct BranchGraphEdge(int Parent, int Child, BranchGraphEdgeKind Kind);

/// <summary>
/// Lays out a git commit history: every branch gets a lane when its first commit appears (the first branch keeps lane 0;
/// a new branch takes the lowest free lane) and gives it back once it has been merged and has no later commits, so
/// short-lived branches reuse lanes. Parents default to the previous commit on the same branch, or the previous commit
/// overall for a branch's first commit. Pure and deterministic — 1:1 port of official Arc <c>BranchGraphPlan</c>.
/// </summary>
internal sealed class BranchGraphPlan
{
    private static readonly char[] s_parentSeparators = [',', ' ', ';'];

    private BranchGraphPlan(BranchGraphNode[] nodes, BranchGraphEdge[] edges, int lanes, string[] branches, int merges)
    {
        Nodes = nodes;
        Edges = edges;
        LaneCount = lanes;
        Branches = branches;
        MergeCount = merges;
    }

    public BranchGraphNode[] Nodes { get; }

    public BranchGraphEdge[] Edges { get; }

    public int LaneCount { get; }

    /// <summary>The branches in the order they first appear.</summary>
    public string[] Branches { get; }

    public int MergeCount { get; }

    public static BranchGraphPlan Empty { get; } = new([], [], 1, [], 0);

    public static BranchGraphPlan Build(IReadOnlyList<BranchGraphCommit> commits)
    {
        var nodes = new BranchGraphNode[commits.Count];
        var byId = new Dictionary<string, int>(StringComparer.Ordinal);
        var lastOnBranch = new Dictionary<string, int>(StringComparer.Ordinal);
        var branchOrder = new List<string>();

        for (int i = 0; i < commits.Count; i++)
        {
            var commit = commits[i];
            string id = string.IsNullOrWhiteSpace(commit.Id) ? "#" + (i + 1) : commit.Id.Trim();
            string branch = string.IsNullOrWhiteSpace(commit.Branch) ? "main" : commit.Branch.Trim();
            var node = new BranchGraphNode
            {
                Commit = commit,
                Index = i,
                Id = id,
                Branch = branch,
            };

            var parents = new List<int>(2);
            string rawParents = commit.Parents ?? string.Empty;
            if (rawParents.Length > 0)
            {
                string[] parts = rawParents.Split(s_parentSeparators, StringSplitOptions.RemoveEmptyEntries);
                for (int j = 0; j < parts.Length; j++)
                {
                    if (byId.TryGetValue(parts[j], out int p) && !parents.Contains(p))
                    {
                        parents.Add(p);
                    }
                }
            }

            if (parents.Count == 0)
            {
                if (lastOnBranch.TryGetValue(branch, out int previous))
                {
                    parents.Add(previous);
                }
                else if (i > 0)
                {
                    parents.Add(i - 1);
                }
            }

            int pCount = Math.Min(2, parents.Count);
            if (pCount > 0)
            {
                var pArr = new int[pCount];
                for (int j = 0; j < pCount; j++)
                {
                    pArr[j] = parents[j];
                }
                node.Parents = pArr;
            }

            int branchIdx = branchOrder.IndexOf(branch);
            if (branchIdx < 0)
            {
                branchIdx = branchOrder.Count;
                branchOrder.Add(branch);
            }
            node.BranchIndex = branchIdx;

            bool isFirstOnBranch = !lastOnBranch.ContainsKey(branch);
            if (node.Parents.Length == 2)
            {
                node.Kind = BranchGraphCommitKind.Merge;
            }
            else if (isFirstOnBranch && node.Parents.Length == 1)
            {
                node.Kind = BranchGraphCommitKind.Branch;
            }
            else
            {
                node.Kind = BranchGraphCommitKind.Commit;
            }

            nodes[i] = node;
            byId.TryAdd(id, i);
            lastOnBranch[branch] = i;
        }

        for (int i = 0; i < nodes.Length; i++)
        {
            var node = nodes[i];
            if (node.Kind == BranchGraphCommitKind.Branch)
            {
                node.Other = nodes[node.Parents[0]].Branch;
                if (string.Equals(node.Other, node.Branch, StringComparison.Ordinal))
                {
                    node.Kind = BranchGraphCommitKind.Commit;
                    node.Other = null;
                }
            }
            else if (node.Kind == BranchGraphCommitKind.Merge)
            {
                node.Other = nodes[node.Parents[1]].Branch;
            }
        }

        // Lanes: a branch takes one at its first commit and frees it after the merge that ends it.
        var lanes = new Dictionary<string, int>(StringComparer.Ordinal);
        var busy = new List<bool>();
        int laneCount = 1;
        for (int i = 0; i < nodes.Length; i++)
        {
            var node = nodes[i];
            if (!lanes.TryGetValue(node.Branch, out int lane))
            {
                if (lanes.Count == 0)
                {
                    lane = 0;
                }
                else
                {
                    int free = -1;
                    for (int l = 1; l < busy.Count; l++)
                    {
                        if (!busy[l])
                        {
                            free = l;
                            break;
                        }
                    }
                    lane = free >= 1 ? free : Math.Max(1, busy.Count);
                }

                while (busy.Count <= lane)
                {
                    busy.Add(false);
                }
                busy[lane] = true;
                lanes[node.Branch] = lane;
                laneCount = Math.Max(laneCount, lane + 1);
            }
            node.Lane = lane;

            if (node.Kind == BranchGraphCommitKind.Merge)
            {
                string merged = nodes[node.Parents[1]].Branch;
                if (!string.Equals(merged, node.Branch, StringComparison.Ordinal)
                    && lastOnBranch[merged] < i
                    && lanes.TryGetValue(merged, out int mergedLane)
                    && mergedLane != 0)
                {
                    busy[mergedLane] = false;
                    lanes.Remove(merged);
                }
            }
        }

        var edges = new List<BranchGraphEdge>(nodes.Length);
        int merges = 0;
        for (int i = 0; i < nodes.Length; i++)
        {
            var node = nodes[i];
            if (node.Kind == BranchGraphCommitKind.Merge)
            {
                merges++;
            }
            for (int k = 0; k < node.Parents.Length; k++)
            {
                var parent = nodes[node.Parents[k]];
                BranchGraphEdgeKind kind = parent.Lane == node.Lane
                    ? BranchGraphEdgeKind.Straight
                    : (k == 0 && node.Kind == BranchGraphCommitKind.Branch
                        ? BranchGraphEdgeKind.BranchOff
                        : BranchGraphEdgeKind.MergeIn);
                edges.Add(new BranchGraphEdge(parent.Index, node.Index, kind));
            }
        }

        return new BranchGraphPlan(nodes, edges.ToArray(), laneCount, branchOrder.ToArray(), merges);
    }

    /// <summary>The commit at <paramref name="index"/> and every commit it descends from.</summary>
    public bool[] AncestorsOf(int index)
    {
        var seen = new bool[Nodes.Length];
        if (index < 0 || index >= Nodes.Length)
        {
            return seen;
        }
        var stack = new Stack<int>();
        stack.Push(index);
        while (stack.Count > 0)
        {
            int i = stack.Pop();
            if (seen[i])
            {
                continue;
            }
            seen[i] = true;
            int[] parents = Nodes[i].Parents;
            for (int k = 0; k < parents.Length; k++)
            {
                stack.Push(parents[k]);
            }
        }
        return seen;
    }

    /// <summary>The newest commit of <paramref name="branch"/> among the first <paramref name="revealed"/> commits.</summary>
    public int HeadOf(string branch, int revealed)
    {
        for (int i = Math.Min(revealed, Nodes.Length) - 1; i >= 0; i--)
        {
            if (string.Equals(Nodes[i].Branch, branch, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }
}
