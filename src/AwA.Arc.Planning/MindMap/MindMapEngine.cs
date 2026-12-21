using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI;

namespace AwA.Arc.Planning;

/// <summary>Immutable snapshot-based undo/redo history stack for <see cref="MindMap"/>.</summary>
public sealed class MindMapHistory
{
    private readonly List<MindMapDocument> _undo = [];
    private readonly List<MindMapDocument> _redo = [];
    private readonly int _maxEntries;

    public MindMapHistory(int maxEntries = 100) => _maxEntries = Math.Max(1, maxEntries);

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public int UndoCount => _undo.Count;
    public int RedoCount => _redo.Count;

    public void Record(MindMapDocument previousState)
    {
        if (_undo.Count >= _maxEntries) _undo.RemoveAt(0);
        _undo.Add(previousState);
        _redo.Clear();
    }

    public MindMapDocument? Undo(MindMapDocument current)
    {
        if (_undo.Count == 0) return null;
        var prev = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Add(current);
        return prev;
    }

    public MindMapDocument? Redo(MindMapDocument current)
    {
        if (_redo.Count == 0) return null;
        var next = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        _undo.Add(current);
        return next;
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
    }
}

/// <summary>
/// Pure graph mutation, Radial/Tree auto-layout, cycle guard, and SVG export engine for <see cref="MindMap"/>.
/// </summary>
public static class MindMapEngine
{
    public const double NodeHeight = 36.0;

    public static double EstimateNodeWidth(string text)
        => Math.Clamp(72.0 + (text?.Length ?? 0) * 7.2, 96.0, 240.0);

    public static MindMapDocument AddChild(MindMapDocument doc, string parentId, string text, string? newId = null)
    {
        string id = newId ?? PlanningParts.NextId("mm");
        int order = 0;
        for (int i = 0; i < doc.Nodes.Count; i++)
        {
            if (string.Equals(doc.Nodes[i].ParentId, parentId, StringComparison.Ordinal))
            {
                order = Math.Max(order, doc.Nodes[i].Order + 1);
            }
        }
        var next = new List<MindMapNode>(doc.Nodes.Count + 1);
        for (int i = 0; i < doc.Nodes.Count; i++)
        {
            var n = doc.Nodes[i];
            next.Add(string.Equals(n.Id, parentId, StringComparison.Ordinal) ? n with { Collapsed = false } : n);
        }
        next.Add(new MindMapNode(id, parentId, text, Order: order));
        return doc with { Nodes = next };
    }

    public static MindMapDocument AddSibling(MindMapDocument doc, string nodeId, string text, string? newId = null)
    {
        MindMapNode? target = null;
        for (int i = 0; i < doc.Nodes.Count; i++)
        {
            if (string.Equals(doc.Nodes[i].Id, nodeId, StringComparison.Ordinal)) { target = doc.Nodes[i]; break; }
        }
        if (target is null || target.ParentId is null) return AddChild(doc, doc.RootId, text, newId);
        return AddChild(doc, target.ParentId, text, newId);
    }

    public static MindMapDocument DeleteSubtree(MindMapDocument doc, string nodeId)
    {
        if (string.Equals(nodeId, doc.RootId, StringComparison.Ordinal)) return doc;
        var toRemove = new HashSet<string>(StringComparer.Ordinal) { nodeId };
        bool added;
        do
        {
            added = false;
            for (int i = 0; i < doc.Nodes.Count; i++)
            {
                var n = doc.Nodes[i];
                if (n.ParentId is not null && toRemove.Contains(n.ParentId) && toRemove.Add(n.Id))
                {
                    added = true;
                }
            }
        } while (added);

        var next = new List<MindMapNode>(doc.Nodes.Count);
        for (int i = 0; i < doc.Nodes.Count; i++)
        {
            if (!toRemove.Contains(doc.Nodes[i].Id)) next.Add(doc.Nodes[i]);
        }
        return doc with { Nodes = next };
    }

    public static MindMapDocument UpdateText(MindMapDocument doc, string nodeId, string text)
    {
        var next = new List<MindMapNode>(doc.Nodes.Count);
        for (int i = 0; i < doc.Nodes.Count; i++)
        {
            var n = doc.Nodes[i];
            next.Add(string.Equals(n.Id, nodeId, StringComparison.Ordinal) ? n with { Text = text } : n);
        }
        return doc with { Nodes = next };
    }

    public static MindMapDocument ToggleCollapse(MindMapDocument doc, string nodeId)
    {
        var next = new List<MindMapNode>(doc.Nodes.Count);
        for (int i = 0; i < doc.Nodes.Count; i++)
        {
            var n = doc.Nodes[i];
            next.Add(string.Equals(n.Id, nodeId, StringComparison.Ordinal) ? n with { Collapsed = !n.Collapsed } : n);
        }
        return doc with { Nodes = next };
    }

    public static bool CanReparent(MindMapDocument doc, string nodeId, string newParentId)
    {
        if (string.Equals(nodeId, doc.RootId, StringComparison.Ordinal)) return false;
        if (string.Equals(nodeId, newParentId, StringComparison.Ordinal)) return false;
        var byId = new Dictionary<string, MindMapNode>(doc.Nodes.Count, StringComparer.Ordinal);
        for (int i = 0; i < doc.Nodes.Count; i++) byId[doc.Nodes[i].Id] = doc.Nodes[i];
        if (!byId.ContainsKey(nodeId) || !byId.ContainsKey(newParentId)) return false;

        var seen = new HashSet<string>(StringComparer.Ordinal);
        string? cur = newParentId;
        while (cur is not null)
        {
            if (string.Equals(cur, nodeId, StringComparison.Ordinal)) return false;
            if (!seen.Add(cur)) break;
            cur = byId.TryGetValue(cur, out var p) ? p.ParentId : null;
        }
        return true;
    }

    public static MindMapDocument Reparent(MindMapDocument doc, string nodeId, string newParentId)
    {
        if (!CanReparent(doc, nodeId, newParentId)) return doc;
        var next = new List<MindMapNode>(doc.Nodes.Count);
        for (int i = 0; i < doc.Nodes.Count; i++)
        {
            var n = doc.Nodes[i];
            if (string.Equals(n.Id, nodeId, StringComparison.Ordinal)) next.Add(n with { ParentId = newParentId });
            else if (string.Equals(n.Id, newParentId, StringComparison.Ordinal)) next.Add(n with { Collapsed = false });
            else next.Add(n);
        }
        return doc with { Nodes = next };
    }

    /// <summary>Computes Radial, Balanced, TreeRight, or TreeLeft layout geometry.</summary>
    public static (List<MindMapLayoutNode> Nodes, List<MindMapLayoutEdge> Edges, Rect Bounds) ComputeLayout(MindMapDocument doc)
    {
        if (doc.Nodes.Count == 0) return ([], [], new Rect(0, 0, 0, 0));

        var byId = new Dictionary<string, MindMapNode>(doc.Nodes.Count, StringComparer.Ordinal);
        var children = new Dictionary<string, List<MindMapNode>>(StringComparer.Ordinal);
        for (int i = 0; i < doc.Nodes.Count; i++) byId[doc.Nodes[i].Id] = doc.Nodes[i];
        if (!byId.TryGetValue(doc.RootId, out var root))
        {
            root = doc.Nodes[0];
        }

        for (int i = 0; i < doc.Nodes.Count; i++)
        {
            var n = doc.Nodes[i];
            if (n.ParentId is not null && !string.Equals(n.Id, root.Id, StringComparison.Ordinal) && byId.ContainsKey(n.ParentId))
            {
                if (!children.TryGetValue(n.ParentId, out var list))
                {
                    list = [];
                    children[n.ParentId] = list;
                }
                list.Add(n);
            }
        }
        foreach (var list in children.Values)
        {
            list.Sort(static (a, b) => a.Order.CompareTo(b.Order));
        }

        var layoutNodes = new List<MindMapLayoutNode>(doc.Nodes.Count);
        var edges = new List<MindMapLayoutEdge>(doc.Nodes.Count);
        var layoutMap = new Dictionary<string, MindMapLayoutNode>(doc.Nodes.Count, StringComparer.Ordinal);

        double MeasureHeight(MindMapNode n)
        {
            if (n.Collapsed || !children.TryGetValue(n.Id, out var kids) || kids.Count == 0) return NodeHeight + 16.0;
            double sum = 0;
            for (int i = 0; i < kids.Count; i++) sum += MeasureHeight(kids[i]);
            return Math.Max(NodeHeight + 16.0, sum);
        }

        void PlaceTreeBranch(MindMapNode n, double x, double centerY, int depth, int dirSign)
        {
            double w = EstimateNodeWidth(n.Text);
            double left = dirSign >= 0 ? x : x - w;
            bool hasKids = children.TryGetValue(n.Id, out var kids) && kids.Count > 0;
            var ln = new MindMapLayoutNode(n, left, centerY - NodeHeight * 0.5, w, NodeHeight, depth, hasKids);
            layoutNodes.Add(ln);
            layoutMap[n.Id] = ln;

            if (!hasKids || n.Collapsed) return;
            double totalH = 0;
            for (int i = 0; i < kids!.Count; i++) totalH += MeasureHeight(kids[i]);
            double cursorY = centerY - totalH * 0.5;
            for (int i = 0; i < kids.Count; i++)
            {
                var k = kids[i];
                double kh = MeasureHeight(k);
                double ky = cursorY + kh * 0.5;
                double nextX = dirSign >= 0 ? left + w + 56.0 : left - 56.0;
                PlaceTreeBranch(k, nextX, ky, depth + 1, dirSign);
                if (layoutMap.TryGetValue(k.Id, out var kl))
                {
                    double fx = dirSign >= 0 ? left + w : left;
                    double tx = dirSign >= 0 ? kl.X : kl.X + kl.Width;
                    edges.Add(new MindMapLayoutEdge(n.Id, k.Id, fx, centerY, tx, ky, k.Color));
                }
                cursorY += kh;
            }
        }

        double rootW = EstimateNodeWidth(root.Text);
        bool rootHasKids = children.TryGetValue(root.Id, out var rootKids) && rootKids.Count > 0;

        if (doc.Layout == MindMapLayoutMode.Radial)
        {
            var rln = new MindMapLayoutNode(root, -rootW * 0.5, -NodeHeight * 0.5, rootW, NodeHeight, 0, rootHasKids);
            layoutNodes.Add(rln);
            layoutMap[root.Id] = rln;

            if (rootHasKids && !root.Collapsed)
            {
                void PlaceRadial(MindMapNode n, double angleStart, double angleEnd, int depth)
                {
                    if (n.Collapsed || !children.TryGetValue(n.Id, out var kids) || kids.Count == 0) return;
                    double radius = 175.0 * depth;
                    double slice = (angleEnd - angleStart) / Math.Max(1, kids.Count);
                    var parentLn = layoutMap[n.Id];
                    double pcx = parentLn.X + parentLn.Width * 0.5;
                    double pcy = parentLn.Y + parentLn.Height * 0.5;

                    for (int i = 0; i < kids.Count; i++)
                    {
                        var k = kids[i];
                        double a0 = angleStart + i * slice;
                        double a1 = a0 + slice;
                        double mid = (a0 + a1) * 0.5;
                        double cx = Math.Cos(mid) * radius;
                        double cy = Math.Sin(mid) * radius;
                        double kw = EstimateNodeWidth(k.Text);
                        bool kHas = children.TryGetValue(k.Id, out var kk) && kk.Count > 0;
                        var kln = new MindMapLayoutNode(k, cx - kw * 0.5, cy - NodeHeight * 0.5, kw, NodeHeight, depth, kHas);
                        layoutNodes.Add(kln);
                        layoutMap[k.Id] = kln;
                        edges.Add(new MindMapLayoutEdge(n.Id, k.Id, pcx, pcy, cx, cy, k.Color));
                        PlaceRadial(k, a0, a1, depth + 1);
                    }
                }
                PlaceRadial(root, 0, Math.PI * 2.0, 1);
            }
        }
        else if (doc.Layout == MindMapLayoutMode.TreeRight)
        {
            PlaceTreeBranch(root, 0, 0, 0, +1);
        }
        else if (doc.Layout == MindMapLayoutMode.TreeLeft)
        {
            PlaceTreeBranch(root, 0, 0, 0, -1);
        }
        else // Balanced
        {
            var rln = new MindMapLayoutNode(root, -rootW * 0.5, -NodeHeight * 0.5, rootW, NodeHeight, 0, rootHasKids);
            layoutNodes.Add(rln);
            layoutMap[root.Id] = rln;
            if (rootHasKids && !root.Collapsed)
            {
                var rightKids = new List<MindMapNode>();
                var leftKids = new List<MindMapNode>();
                for (int i = 0; i < rootKids!.Count; i++)
                {
                    if ((i & 1) == 0) rightKids.Add(rootKids[i]);
                    else leftKids.Add(rootKids[i]);
                }

                void LayoutSide(List<MindMapNode> side, int dir)
                {
                    double totalH = 0;
                    for (int i = 0; i < side.Count; i++) totalH += MeasureHeight(side[i]);
                    double cy = -totalH * 0.5;
                    for (int i = 0; i < side.Count; i++)
                    {
                        var k = side[i];
                        double kh = MeasureHeight(k);
                        double ky = cy + kh * 0.5;
                        double x = dir > 0 ? rootW * 0.5 + 56.0 : -rootW * 0.5 - 56.0;
                        PlaceTreeBranch(k, x, ky, 1, dir);
                        if (layoutMap.TryGetValue(k.Id, out var kl))
                        {
                            edges.Add(new MindMapLayoutEdge(root.Id, k.Id, dir > 0 ? rootW * 0.5 : -rootW * 0.5, 0, dir > 0 ? kl.X : kl.X + kl.Width, ky, k.Color));
                        }
                        cy += kh;
                    }
                }
                LayoutSide(rightKids, +1);
                LayoutSide(leftKids, -1);
            }
        }

        double minX = double.PositiveInfinity, minY = double.PositiveInfinity;
        double maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
        for (int i = 0; i < layoutNodes.Count; i++)
        {
            var ln = layoutNodes[i];
            minX = Math.Min(minX, ln.X);
            minY = Math.Min(minY, ln.Y);
            maxX = Math.Max(maxX, ln.X + ln.Width);
            maxY = Math.Max(maxY, ln.Y + ln.Height);
        }
        return (layoutNodes, edges, new Rect((float)minX, (float)minY, (float)Math.Max(0, maxX - minX), (float)Math.Max(0, maxY - minY)));
    }

    /// <summary>Exports the mind map as a standalone XML-escaped SVG with curved cubic Bezier branches.</summary>
    public static string ExportSvg(MindMapDocument doc, ArcDesignTokens? tokens = null)
    {
        var t = tokens ?? ArcThemeManager.PeekTokens();
        var (nodes, edges, bounds) = ComputeLayout(doc);
        const double pad = 40.0;
        double vx = bounds.Left - pad;
        double vy = bounds.Top - pad;
        double vw = Math.Max(200.0, bounds.Width + pad * 2);
        double vh = Math.Max(140.0, bounds.Height + pad * 2);

        string bg = PlanningParts.ColorToHex(t.Background);
        string fill = PlanningParts.ColorToHex(t.Surface);
        string fg = PlanningParts.ColorToHex(t.Foreground);
        string accent = PlanningParts.ColorToHex(t.Accent);

        var sb = new StringBuilder(1024 + nodes.Count * 180);
        sb.Append(string.Create(CultureInfo.InvariantCulture,
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{vx:0.##} {vy:0.##} {vw:0.##} {vh:0.##}\" width=\"{vw:0.##}\" height=\"{vh:0.##}\">\n"));
        sb.Append(string.Create(CultureInfo.InvariantCulture,
            $"  <rect x=\"{vx:0.##}\" y=\"{vy:0.##}\" width=\"{vw:0.##}\" height=\"{vh:0.##}\" fill=\"{bg}\"/>\n"));

        for (int i = 0; i < edges.Count; i++)
        {
            var e = edges[i];
            double mx = (e.FromX + e.ToX) * 0.5;
            string col = PlanningParts.ColorToHex(e.Color ?? t.BorderStrong);
            sb.Append(string.Create(CultureInfo.InvariantCulture,
                $"  <path d=\"M {e.FromX:0.##} {e.FromY:0.##} C {mx:0.##} {e.FromY:0.##}, {mx:0.##} {e.ToY:0.##}, {e.ToX:0.##} {e.ToY:0.##}\" fill=\"none\" stroke=\"{col}\" stroke-width=\"2\" stroke-linecap=\"round\"/>\n"));
        }

        for (int i = 0; i < nodes.Count; i++)
        {
            var ln = nodes[i];
            bool isRoot = ln.Depth == 0;
            string nf = isRoot ? accent : fill;
            string ns = PlanningParts.ColorToHex(ln.Node.Color ?? (isRoot ? t.Accent : t.Border));
            string nt = isRoot ? PlanningParts.ColorToHex(t.AccentForeground) : fg;
            sb.Append(string.Create(CultureInfo.InvariantCulture,
                $"  <rect x=\"{ln.X:0.##}\" y=\"{ln.Y:0.##}\" width=\"{ln.Width:0.##}\" height=\"{ln.Height:0.##}\" rx=\"12\" fill=\"{nf}\" stroke=\"{ns}\" stroke-width=\"1.5\"/>\n"));
            sb.Append(string.Create(CultureInfo.InvariantCulture,
                $"  <text x=\"{ln.X + ln.Width * 0.5:0.##}\" y=\"{ln.Y + ln.Height * 0.5 + 4:0.##}\" text-anchor=\"middle\" font-family=\"system-ui, sans-serif\" font-size=\"12.5\" font-weight=\"{(isRoot ? "700" : "500")}\" fill=\"{nt}\">{PlanningParts.EscapeXml(ln.Node.Text)}</text>\n"));
        }

        sb.Append("</svg>");
        return sb.ToString();
    }
}
