using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI;

namespace AwA.Arc.Planning;

/// <summary>
/// Pure tree layout, cycle-guard validation, search matching, and SVG export engine for <see cref="OrgChart"/>.
/// </summary>
public static class OrgChartEngine
{
    public const double DefaultNodeWidth = 188.0;
    public const double DefaultNodeHeight = 68.0;
    public const double HorizontalGap = 28.0;
    public const double VerticalGap = 52.0;

    /// <summary>
    /// Checks whether reparenting <paramref name="nodeId"/> under <paramref name="newParentId"/> is valid
    /// (blocks self-parenting, unknown nodes, and descendant cycles!).
    /// </summary>
    public static OrgReparentResult ValidateReparent(IReadOnlyList<OrgNode> nodes, string nodeId, string? newParentId)
    {
        var byId = new Dictionary<string, OrgNode>(nodes.Count, StringComparer.Ordinal);
        for (int i = 0; i < nodes.Count; i++) byId[nodes[i].Id] = nodes[i];

        if (!byId.TryGetValue(nodeId, out var target))
        {
            return new OrgReparentResult(false, nodeId, null, newParentId, "Node does not exist.");
        }
        if (newParentId is null)
        {
            return new OrgReparentResult(true, nodeId, target.ParentId, null);
        }
        if (string.Equals(nodeId, newParentId, StringComparison.Ordinal))
        {
            return new OrgReparentResult(false, nodeId, target.ParentId, newParentId, "Cannot reparent a node to itself.");
        }
        if (!byId.ContainsKey(newParentId))
        {
            return new OrgReparentResult(false, nodeId, target.ParentId, newParentId, "Target parent does not exist.");
        }

        // Walk upward from newParentId to root; hitting nodeId means a cycle!
        var visited = new HashSet<string>(StringComparer.Ordinal);
        string? cur = newParentId;
        while (cur is not null)
        {
            if (string.Equals(cur, nodeId, StringComparison.Ordinal))
            {
                return new OrgReparentResult(false, nodeId, target.ParentId, newParentId, "Cannot reparent a node under its own descendant (cycle detected).");
            }
            if (!visited.Add(cur)) break;
            cur = byId.TryGetValue(cur, out var p) ? p.ParentId : null;
        }

        return new OrgReparentResult(true, nodeId, target.ParentId, newParentId);
    }

    /// <summary>Attempts to reparent a node, returning the updated node list when valid.</summary>
    public static (OrgReparentResult Result, List<OrgNode> Nodes) TryReparent(
        IReadOnlyList<OrgNode> nodes,
        string nodeId,
        string? newParentId)
    {
        var validation = ValidateReparent(nodes, nodeId, newParentId);
        if (!validation.Succeeded)
        {
            return (validation, new List<OrgNode>(nodes));
        }

        var updated = new List<OrgNode>(nodes.Count);
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            updated.Add(string.Equals(n.Id, nodeId, StringComparison.Ordinal) ? n with { ParentId = newParentId } : n);
        }
        return (validation, updated);
    }

    /// <summary>Computes tidy non-overlapping tree layout nodes and parent-child connector edges.</summary>
    public static (List<OrgLayoutNode> Nodes, List<OrgLayoutEdge> Edges, Rect Bounds) ComputeLayout(
        IReadOnlyList<OrgNode> nodes,
        IReadOnlySet<string>? collapsedIds = null,
        OrgChartOrientation orientation = OrgChartOrientation.TopToBottom,
        string? searchQuery = null,
        double nodeWidth = DefaultNodeWidth,
        double nodeHeight = DefaultNodeHeight)
    {
        if (nodes.Count == 0) return ([], [], new Rect(0, 0, 0, 0));

        var byId = new Dictionary<string, OrgNode>(nodes.Count, StringComparer.Ordinal);
        var children = new Dictionary<string, List<OrgNode>>(StringComparer.Ordinal);
        var roots = new List<OrgNode>();
        for (int i = 0; i < nodes.Count; i++) byId[nodes[i].Id] = nodes[i];

        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n.ParentId is { Length: > 0 } pid && !string.Equals(pid, n.Id, StringComparison.Ordinal) && byId.ContainsKey(pid))
            {
                if (!children.TryGetValue(pid, out var list))
                {
                    list = [];
                    children[pid] = list;
                }
                list.Add(n);
            }
            else
            {
                roots.Add(n);
            }
        }

        string query = (searchQuery ?? "").Trim();
        var matches = new HashSet<string>(StringComparer.Ordinal);
        var autoExpand = new HashSet<string>(StringComparer.Ordinal);
        if (query.Length > 0)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                bool hit = n.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || (n.Subtitle?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (n.Badge?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)
                    || n.Id.Contains(query, StringComparison.OrdinalIgnoreCase);
                if (!hit) continue;
                matches.Add(n.Id);
                var seen = new HashSet<string>(StringComparer.Ordinal);
                string? pid = n.ParentId;
                while (pid is not null && seen.Add(pid) && byId.TryGetValue(pid, out var parent))
                {
                    autoExpand.Add(pid);
                    pid = parent.ParentId;
                }
            }
        }

        var descCountCache = new Dictionary<string, int>(nodes.Count, StringComparer.Ordinal);
        var visiting = new HashSet<string>(StringComparer.Ordinal);
        int CountDescendants(string id)
        {
            if (descCountCache.TryGetValue(id, out int c)) return c;
            if (!visiting.Add(id)) return 0;
            int total = 0;
            if (children.TryGetValue(id, out var kids))
            {
                for (int i = 0; i < kids.Count; i++) total += 1 + CountDescendants(kids[i].Id);
            }
            visiting.Remove(id);
            descCountCache[id] = total;
            return total;
        }

        bool IsCollapsed(OrgNode n)
            => !autoExpand.Contains(n.Id) && ((collapsedIds?.Contains(n.Id) ?? false) || n.Collapsed);

        double unitBreadth = orientation == OrgChartOrientation.TopToBottom ? nodeWidth : nodeHeight;
        double gapBreadth = orientation == OrgChartOrientation.TopToBottom ? HorizontalGap : 24.0;
        double unitDepth = orientation == OrgChartOrientation.TopToBottom ? nodeHeight : nodeWidth;
        double gapDepth = orientation == OrgChartOrientation.TopToBottom ? VerticalGap : 64.0;

        var spanCache = new Dictionary<string, double>(nodes.Count, StringComparer.Ordinal);
        double MeasureSpan(OrgNode n)
        {
            if (spanCache.TryGetValue(n.Id, out double cached)) return cached;
            if (!children.TryGetValue(n.Id, out var kids) || kids.Count == 0 || IsCollapsed(n))
            {
                spanCache[n.Id] = unitBreadth;
                return unitBreadth;
            }
            double sum = 0;
            for (int i = 0; i < kids.Count; i++)
            {
                if (i > 0) sum += gapBreadth;
                sum += MeasureSpan(kids[i]);
            }
            double final = Math.Max(unitBreadth, sum);
            spanCache[n.Id] = final;
            return final;
        }

        var layoutNodes = new List<OrgLayoutNode>(nodes.Count);
        var layoutById = new Dictionary<string, OrgLayoutNode>(nodes.Count, StringComparer.Ordinal);
        var edges = new List<OrgLayoutEdge>(nodes.Count);
        var placed = new HashSet<string>(StringComparer.Ordinal);

        void Place(OrgNode n, double startBreadth, int depth)
        {
            if (!placed.Add(n.Id)) return;
            double span = MeasureSpan(n);
            double centerBreadth = startBreadth + span * 0.5;
            double x = orientation == OrgChartOrientation.TopToBottom ? centerBreadth - nodeWidth * 0.5 : depth * (unitDepth + gapDepth);
            double y = orientation == OrgChartOrientation.TopToBottom ? depth * (unitDepth + gapDepth) : centerBreadth - nodeHeight * 0.5;

            bool hasKids = children.TryGetValue(n.Id, out var kids) && kids.Count > 0;
            bool collapsed = hasKids && IsCollapsed(n);
            var ln = new OrgLayoutNode(n, x, y, nodeWidth, nodeHeight, depth, hasKids, collapsed, CountDescendants(n.Id), matches.Contains(n.Id));
            layoutNodes.Add(ln);
            layoutById[n.Id] = ln;

            if (hasKids && !collapsed)
            {
                double cursor = startBreadth;
                for (int i = 0; i < kids!.Count; i++)
                {
                    var kid = kids[i];
                    double kSpan = MeasureSpan(kid);
                    Place(kid, cursor, depth + 1);
                    if (layoutById.TryGetValue(kid.Id, out var kl))
                    {
                        if (orientation == OrgChartOrientation.TopToBottom)
                        {
                            edges.Add(new OrgLayoutEdge(n.Id, kid.Id, ln.X + ln.Width * 0.5, ln.Y + ln.Height, kl.X + kl.Width * 0.5, kl.Y));
                        }
                        else
                        {
                            edges.Add(new OrgLayoutEdge(n.Id, kid.Id, ln.X + ln.Width, ln.Y + ln.Height * 0.5, kl.X, kl.Y + kl.Height * 0.5));
                        }
                    }
                    cursor += kSpan + gapBreadth;
                }
            }
        }

        double rootCursor = 0;
        for (int i = 0; i < roots.Count; i++)
        {
            if (i > 0) rootCursor += gapBreadth * 1.5;
            Place(roots[i], rootCursor, 0);
            rootCursor += MeasureSpan(roots[i]);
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
        var bounds = new Rect((float)minX, (float)minY, (float)Math.Max(0, maxX - minX), (float)Math.Max(0, maxY - minY));
        return (layoutNodes, edges, bounds);
    }

    /// <summary>Exports the laid-out org chart as a standalone, XML-escaped SVG document.</summary>
    public static string ExportSvg(
        IReadOnlyList<OrgNode> nodes,
        IReadOnlySet<string>? collapsedIds = null,
        OrgChartOrientation orientation = OrgChartOrientation.TopToBottom,
        string? searchQuery = null,
        ArcDesignTokens? tokens = null)
    {
        var t = tokens ?? ArcThemeManager.PeekTokens();
        var (layoutNodes, edges, bounds) = ComputeLayout(nodes, collapsedIds, orientation, searchQuery);
        const double pad = 32.0;
        double vx = bounds.Left - pad;
        double vy = bounds.Top - pad;
        double vw = Math.Max(200.0, bounds.Width + pad * 2);
        double vh = Math.Max(120.0, bounds.Height + pad * 2);

        string bg = PlanningParts.ColorToHex(t.Background);
        string cardFill = PlanningParts.ColorToHex(t.Surface);
        string border = PlanningParts.ColorToHex(t.Border);
        string fg = PlanningParts.ColorToHex(t.Foreground);
        string secondary = PlanningParts.ColorToHex(t.TextSecondary);
        string accent = PlanningParts.ColorToHex(t.Accent);

        var sb = new StringBuilder(1024 + layoutNodes.Count * 220);
        sb.Append(string.Create(CultureInfo.InvariantCulture,
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{vx:0.##} {vy:0.##} {vw:0.##} {vh:0.##}\" width=\"{vw:0.##}\" height=\"{vh:0.##}\">\n"));
        sb.Append(string.Create(CultureInfo.InvariantCulture,
            $"  <rect x=\"{vx:0.##}\" y=\"{vy:0.##}\" width=\"{vw:0.##}\" height=\"{vh:0.##}\" fill=\"{bg}\"/>\n"));

        // Connectors
        for (int i = 0; i < edges.Count; i++)
        {
            var e = edges[i];
            if (orientation == OrgChartOrientation.TopToBottom)
            {
                double midY = (e.FromY + e.ToY) * 0.5;
                sb.Append(string.Create(CultureInfo.InvariantCulture,
                    $"  <path d=\"M {e.FromX:0.##} {e.FromY:0.##} L {e.FromX:0.##} {midY:0.##} L {e.ToX:0.##} {midY:0.##} L {e.ToX:0.##} {e.ToY:0.##}\" fill=\"none\" stroke=\"{border}\" stroke-width=\"1.5\"/>\n"));
            }
            else
            {
                double midX = (e.FromX + e.ToX) * 0.5;
                sb.Append(string.Create(CultureInfo.InvariantCulture,
                    $"  <path d=\"M {e.FromX:0.##} {e.FromY:0.##} L {midX:0.##} {e.FromY:0.##} L {midX:0.##} {e.ToY:0.##} L {e.ToX:0.##} {e.ToY:0.##}\" fill=\"none\" stroke=\"{border}\" stroke-width=\"1.5\"/>\n"));
            }
        }

        // Node cards
        for (int i = 0; i < layoutNodes.Count; i++)
        {
            var ln = layoutNodes[i];
            string stroke = ln.IsSearchMatch ? accent : (ln.Node.AccentColor is { } ac ? PlanningParts.ColorToHex(ac) : border);
            double strokeW = ln.IsSearchMatch ? 2.5 : 1.25;
            sb.Append(string.Create(CultureInfo.InvariantCulture,
                $"  <g data-node-id=\"{PlanningParts.EscapeXml(ln.Node.Id)}\">\n"));
            sb.Append(string.Create(CultureInfo.InvariantCulture,
                $"    <rect x=\"{ln.X:0.##}\" y=\"{ln.Y:0.##}\" width=\"{ln.Width:0.##}\" height=\"{ln.Height:0.##}\" rx=\"10\" fill=\"{cardFill}\" stroke=\"{stroke}\" stroke-width=\"{strokeW:0.##}\"/>\n"));
            sb.Append(string.Create(CultureInfo.InvariantCulture,
                $"    <text x=\"{ln.X + 14:0.##}\" y=\"{ln.Y + 28:0.##}\" font-family=\"system-ui, sans-serif\" font-size=\"13\" font-weight=\"600\" fill=\"{fg}\">{PlanningParts.EscapeXml(ln.Node.Title)}</text>\n"));
            if (!string.IsNullOrEmpty(ln.Node.Subtitle))
            {
                sb.Append(string.Create(CultureInfo.InvariantCulture,
                    $"    <text x=\"{ln.X + 14:0.##}\" y=\"{ln.Y + 48:0.##}\" font-family=\"system-ui, sans-serif\" font-size=\"11\" fill=\"{secondary}\">{PlanningParts.EscapeXml(ln.Node.Subtitle)}</text>\n"));
            }
            sb.Append("  </g>\n");
        }

        sb.Append("</svg>");
        return sb.ToString();
    }
}
