using System;
using System.Collections.Generic;
using System.Linq;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// A node's pose in flow coordinates: <see cref="Main"/> runs along the flow and <see cref="Cross"/>
/// runs across it; both are leading edges.
/// </summary>
public struct SankeyNodePose
{
    public double Main;
    public double Cross;
    public double Extent;
    public double Thickness;

    public readonly double CrossCenter => Cross + Extent * 0.5;

    public static SankeyNodePose Mix(in SankeyNodePose a, in SankeyNodePose b, double t) => new()
    {
        Main = a.Main + (b.Main - a.Main) * t,
        Cross = a.Cross + (b.Cross - a.Cross) * t,
        Extent = Math.Max(0.0, a.Extent + (b.Extent - a.Extent) * t),
        Thickness = Math.Max(0.0, a.Thickness + (b.Thickness - a.Thickness) * t),
    };
}

/// <summary>
/// A ribbon's pose in flow coordinates: its centerline runs from <c>(M0, C0)</c> to <c>(M1, C1)</c>
/// with <see cref="Thick"/> across the flow.
/// </summary>
public struct SankeyLinkPose
{
    public double M0;
    public double M1;
    public double C0;
    public double C1;
    public double Thick;

    /// <summary>How far cubic Bézier control handles reach along the flow (or a loop for back-edges).</summary>
    public readonly double Reach => M1 >= M0 ? (M1 - M0) * 0.5 : (M0 - M1) * 0.5 + 48.0;

    public readonly double MainAt(double t)
    {
        double u = 1.0 - t;
        double reach = Reach;
        return u * u * u * M0
            + 3.0 * u * u * t * (M0 + reach)
            + 3.0 * u * t * t * (M1 - reach)
            + t * t * t * M1;
    }

    public readonly double CrossAt(double t) => C0 + (C1 - C0) * t * t * (3.0 - 2.0 * t);

    public static SankeyLinkPose Mix(in SankeyLinkPose a, in SankeyLinkPose b, double t) => new()
    {
        M0 = a.M0 + (b.M0 - a.M0) * t,
        M1 = a.M1 + (b.M1 - a.M1) * t,
        C0 = a.C0 + (b.C0 - a.C0) * t,
        C1 = a.C1 + (b.C1 - a.C1) * t,
        Thick = Math.Max(0.0, a.Thick + (b.Thick - a.Thick) * t),
    };
}

/// <summary>Layout bounds and spacing inputs for <see cref="SankeyFlowLayout.Arrange"/>.</summary>
public readonly record struct SankeyFlowLayoutOptions(
    double MainStart,
    double MainEnd,
    double CrossStart,
    double CrossEnd,
    double NodeThickness,
    double NodeGap);

/// <summary>Resolved node and ribbon poses plus column orders sorted across the flow.</summary>
public sealed record SankeyFlowPlacement(
    SankeyNodePose[] Nodes,
    SankeyLinkPose[] Links,
    int[][] Columns,
    double Scale);

/// <summary>
/// Multi-column Sankey layout solver ported 1:1 from <c>TKCode.Arc.SankeyFlowLayout</c>:
/// one global value scale so every node and ribbon thickness is strictly proportional, columns spread
/// evenly along the flow, 8-pass value-weighted barycenter relaxation across the flow with stable overlap
/// resolution, and per-node ribbons stacked in the order of what they connect to.
/// </summary>
public static class SankeyFlowLayout
{
    private const int Passes = 8;
    private const double MinExtent = 2.0;

    public static SankeyFlowPlacement Arrange(SankeyFlowModel model, in SankeyFlowLayoutOptions options)
    {
        var nodes = new SankeyNodePose[model.Nodes.Count];
        var links = new SankeyLinkPose[model.Links.Count];
        var columns = new int[model.ColumnCount][];
        if (nodes.Length == 0)
        {
            return new SankeyFlowPlacement(nodes, links, columns, 0.0);
        }

        double span = Math.Max(1.0, options.CrossEnd - options.CrossStart);
        var gaps = new double[model.ColumnCount];
        double scale = double.PositiveInfinity;

        for (int c = 0; c < model.ColumnCount; c++)
        {
            var members = (int[])model.Columns[c].Clone();
            columns[c] = members;
            gaps[c] = members.Length > 1 ? Math.Min(options.NodeGap, span * 0.35 / (members.Length - 1)) : 0.0;
            double sum = 0.0;
            foreach (int n in members)
            {
                sum += model.Nodes[n].Value;
            }
            if (sum > 0.0)
            {
                scale = Math.Min(scale, (span - gaps[c] * (members.Length - 1)) / sum);
            }
        }
        if (double.IsInfinity(scale) || scale < 0.0)
        {
            scale = 0.0;
        }

        double run = Math.Max(0.0, options.MainEnd - options.MainStart - options.NodeThickness);
        for (int c = 0; c < model.ColumnCount; c++)
        {
            double main = options.MainStart + (model.ColumnCount == 1 ? run * 0.5 : run * c / (model.ColumnCount - 1));
            var members = columns[c];
            double used = gaps[c] * Math.Max(0, members.Length - 1);
            foreach (int n in members)
            {
                used += Math.Max(MinExtent, model.Nodes[n].Value * scale);
            }
            double cross = options.CrossStart + Math.Max(0.0, (span - used) * 0.5);
            foreach (int n in members)
            {
                double extent = Math.Max(MinExtent, model.Nodes[n].Value * scale);
                nodes[n] = new SankeyNodePose
                {
                    Main = main,
                    Cross = cross,
                    Extent = extent,
                    Thickness = options.NodeThickness,
                };
                cross += extent + gaps[c];
            }
        }

        // Relax toward the value-weighted center of neighbours, alternating left-to-right and right-to-left.
        for (int pass = 0; pass < Passes; pass++)
        {
            double alpha = 0.85 * Math.Pow(0.82, pass);
            for (int c = 1; c < model.ColumnCount; c++)
            {
                Relax(model, nodes, columns[c], alpha, fromSources: true);
                Resolve(nodes, columns[c], gaps[c], options.CrossStart, options.CrossEnd);
            }
            for (int c = model.ColumnCount - 2; c >= 0; c--)
            {
                Relax(model, nodes, columns[c], alpha, fromSources: false);
                Resolve(nodes, columns[c], gaps[c], options.CrossStart, options.CrossEnd);
            }
        }

        // Stack each node's outgoing & incoming ribbons in the order of what they connect to, centered on the node.
        foreach (var node in model.Nodes)
        {
            var pose = nodes[node.Index];
            double cursor = StackStart(model, pose, node.OutLinks, scale);
            foreach (int l in node.OutLinks.OrderBy(l => nodes[model.Links[l].Target].CrossCenter).ThenBy(l => l))
            {
                double thick = model.Links[l].Value * scale;
                links[l].M0 = pose.Main + pose.Thickness;
                links[l].C0 = cursor + thick * 0.5;
                links[l].Thick = thick;
                cursor += thick;
            }

            cursor = StackStart(model, pose, node.InLinks, scale);
            foreach (int l in node.InLinks.OrderBy(l => nodes[model.Links[l].Source].CrossCenter).ThenBy(l => l))
            {
                double thick = model.Links[l].Value * scale;
                links[l].M1 = pose.Main;
                links[l].C1 = cursor + thick * 0.5;
                cursor += thick;
            }
        }

        return new SankeyFlowPlacement(nodes, links, columns, scale);
    }

    private static double StackStart(SankeyFlowModel model, in SankeyNodePose pose, List<int> members, double scale)
    {
        double used = 0.0;
        foreach (int l in members)
        {
            used += model.Links[l].Value * scale;
        }
        return pose.Cross + Math.Max(0.0, pose.Extent - used) * 0.5;
    }

    private static void Relax(SankeyFlowModel model, SankeyNodePose[] nodes, int[] members, double alpha, bool fromSources)
    {
        foreach (int n in members)
        {
            var node = model.Nodes[n];
            double weight = 0.0;
            double sum = 0.0;
            foreach (int l in fromSources ? node.InLinks : node.OutLinks)
            {
                var link = model.Links[l];
                if (link.IsBack)
                {
                    continue;
                }
                weight += link.Value;
                sum += nodes[fromSources ? link.Source : link.Target].CrossCenter * link.Value;
            }
            if (weight > 0.0)
            {
                nodes[n].Cross += (sum / weight - nodes[n].CrossCenter) * alpha;
            }
        }
    }

    private static void Resolve(SankeyNodePose[] nodes, int[] members, double gap, double start, double end)
    {
        // Stable insertion sort: nearly sorted, and ties preserve order.
        for (int i = 1; i < members.Length; i++)
        {
            int member = members[i];
            double center = nodes[member].CrossCenter;
            int j = i - 1;
            while (j >= 0 && nodes[members[j]].CrossCenter > center)
            {
                members[j + 1] = members[j];
                j--;
            }
            members[j + 1] = member;
        }

        double cursor = start;
        foreach (int n in members)
        {
            nodes[n].Cross = Math.Max(nodes[n].Cross, cursor);
            cursor = nodes[n].Cross + nodes[n].Extent + gap;
        }

        cursor = end;
        for (int i = members.Length - 1; i >= 0; i--)
        {
            int n = members[i];
            if (nodes[n].Cross + nodes[n].Extent <= cursor)
            {
                break;
            }
            nodes[n].Cross = cursor - nodes[n].Extent;
            cursor = nodes[n].Cross - gap;
        }
    }
}
