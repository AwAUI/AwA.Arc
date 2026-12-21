using System;
using System.Collections.Generic;
using System.Text.Json;
using AwAUI;

namespace AwA.Arc.Planning;

/// <summary>Auto-layout algorithm for <see cref="MindMap"/>.</summary>
public enum MindMapLayoutMode
{
    Radial,
    Balanced,
    TreeRight,
    TreeLeft,
}

/// <summary>Immutable node inside a <see cref="MindMapDocument"/>.</summary>
public sealed record MindMapNode(
    string Id,
    string? ParentId,
    string Text,
    Color? Color = null,
    bool Collapsed = false,
    int Order = 0,
    string? Note = null);

/// <summary>Complete mind map graph document supporting AOT-safe JSON save/load.</summary>
public sealed record MindMapDocument(
    string RootId,
    MindMapLayoutMode Layout,
    IReadOnlyList<MindMapNode> Nodes)
{
    /// <summary>Serializes this document to AOT-safe JSON via <see cref="PlanningJsonContext"/>.</summary>
    public string ToJson()
    {
        var nodeSnaps = new List<MindMapNodeSnapshot>(Nodes.Count);
        for (int i = 0; i < Nodes.Count; i++)
        {
            var n = Nodes[i];
            nodeSnaps.Add(new MindMapNodeSnapshot(
                n.Id,
                n.ParentId,
                n.Text,
                n.Color is { } c ? PlanningParts.ColorToHex(c) : null,
                n.Collapsed,
                n.Order,
                n.Note));
        }
        var snap = new MindMapDocumentSnapshot(1, RootId, Layout, nodeSnaps);
        return JsonSerializer.Serialize(snap, PlanningJsonContext.Default.MindMapDocumentSnapshot);
    }

    /// <summary>Parses a mind map JSON document without runtime reflection.</summary>
    public static MindMapDocument? FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        var snap = JsonSerializer.Deserialize(json, PlanningJsonContext.Default.MindMapDocumentSnapshot);
        if (snap is null) return null;
        var nodes = new List<MindMapNode>(snap.Nodes.Count);
        for (int i = 0; i < snap.Nodes.Count; i++)
        {
            var ns = snap.Nodes[i];
            nodes.Add(new MindMapNode(
                ns.Id,
                ns.ParentId,
                ns.Text,
                PlanningParts.TryParseHexColor(ns.ColorHex),
                ns.Collapsed,
                ns.Order,
                ns.Note));
        }
        return new MindMapDocument(snap.RootId, snap.Layout, nodes);
    }
}

/// <summary>Positioned node computed by <see cref="MindMapEngine"/>.</summary>
public sealed record MindMapLayoutNode(
    MindMapNode Node,
    double X,
    double Y,
    double Width,
    double Height,
    int Depth,
    bool HasChildren);

/// <summary>Curved branch edge connecting two nodes in a mind map.</summary>
public sealed record MindMapLayoutEdge(
    string FromId,
    string ToId,
    double FromX,
    double FromY,
    double ToX,
    double ToY,
    Color? Color);
