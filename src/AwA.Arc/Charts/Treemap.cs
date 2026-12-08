using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Hierarchical node of a <see cref="Treemap"/>: a leaf with a value, or a branch summing its children.</summary>
public sealed record TreemapNode(
    string Id,
    string Label,
    double? Value = null,
    double? ColorValue = null,
    IReadOnlyList<TreemapNode>? Children = null,
    Color? Color = null);

/// <summary>Flattened resolved node used by <see cref="TreemapLayout"/>.</summary>
public sealed class TreemapFlatNode
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public double Value { get; set; }
    public double? ColorValue { get; set; }
    public int Depth { get; init; }
    public string? ParentId { get; init; }
    public List<string> ChildIds { get; } = new();
    public required string[] Path { get; init; }
    public required TreemapNode Source { get; init; }
}

/// <summary>Squarified treemap layout (Bruls, Huizing, van Wijk) producing minimal-aspect-ratio nested rectangles.</summary>
public static class TreemapLayout
{
    public const float Gap = 3f;
    public const float Pad = 4f;
    public const float HeaderHeight = 20f;

    public static Dictionary<string, TreemapFlatNode> Flatten(TreemapNode root)
    {
        ArgumentNullException.ThrowIfNull(root);
        var flat = new Dictionary<string, TreemapFlatNode>(StringComparer.Ordinal);
        Visit(root, 0, null, Array.Empty<string>(), flat);
        return flat;
    }

    private static (double Value, double Weighted, double Colored) Visit(
        TreemapNode node,
        int depth,
        string? parentId,
        string[] path,
        Dictionary<string, TreemapFlatNode> flat)
    {
        double value = 0;
        double weighted = 0;
        double colored = 0;
        string[] ownPath = depth == 0 ? [node.Label] : [.. path, node.Label];
        var entry = new TreemapFlatNode
        {
            Id = node.Id,
            Label = node.Label,
            Depth = depth,
            ParentId = parentId,
            Path = ownPath,
            Source = node,
        };
        flat[node.Id] = entry;

        if (node.Children is { Count: > 0 })
        {
            for (int i = 0; i < node.Children.Count; i++)
            {
                var child = node.Children[i];
                if (child is null || flat.ContainsKey(child.Id)) continue;
                entry.ChildIds.Add(child.Id);
                var r = Visit(child, depth + 1, node.Id, depth == 0 ? Array.Empty<string>() : ownPath, flat);
                value += r.Value;
                weighted += r.Weighted;
                colored += r.Colored;
            }
        }
        else
        {
            value = node.Value is { } v && double.IsFinite(v) && v > 0 ? v : 0;
            if (node.ColorValue is { } cv && double.IsFinite(cv))
            {
                weighted = cv * value;
                colored = value;
            }
        }

        entry.Value = value;
        entry.ColorValue = colored > 0 ? weighted / colored : null;
        return (value, weighted, colored);
    }

    public static void Squarify(IReadOnlyList<(string Id, double Value)> items, Rect rect, Dictionary<string, Rect> output)
    {
        var list = items.Where(it => double.IsFinite(it.Value) && it.Value > 0).OrderByDescending(it => it.Value).ToList();
        double total = 0;
        for (int idx = 0; idx < list.Count; idx++) total += list[idx].Value;

        if (total <= 0 || rect.Width <= 0 || rect.Height <= 0)
        {
            for (int idx = 0; idx < items.Count; idx++)
            {
                output[items[idx].Id] = new Rect(rect.Left, rect.Top, 0f, 0f);
            }
            return;
        }

        double scale = (double)rect.Width * rect.Height / total;
        double x = rect.Left, y = rect.Top, w = rect.Width, h = rect.Height;
        int i = 0;

        static double Worst(List<double> row, double side)
        {
            double sum = 0, max = double.MinValue, min = double.MaxValue;
            for (int k = 0; k < row.Count; k++)
            {
                double v = row[k];
                sum += v;
                if (v > max) max = v;
                if (v < min) min = v;
            }
            double s2 = side * side;
            double sum2 = sum * sum;
            return Math.Max(s2 * max / sum2, sum2 / (s2 * min));
        }

        while (i < list.Count)
        {
            double side = Math.Min(w, h);
            if (side <= 1e-6) break;
            var row = new List<double> { list[i].Value * scale };
            int j = i + 1;
            while (j < list.Count)
            {
                var next = new List<double>(row) { list[j].Value * scale };
                if (Worst(next, side) > Worst(row, side)) break;
                row.Add(list[j].Value * scale);
                j++;
            }

            double sum = 0;
            for (int k = 0; k < row.Count; k++) sum += row[k];

            if (w >= h)
            {
                double cw = h > 1e-6 ? sum / h : 0;
                double cy = y;
                for (int k = i; k < j; k++)
                {
                    double th = cw > 1e-6 ? list[k].Value * scale / cw : 0;
                    output[list[k].Id] = new Rect((float)x, (float)cy, (float)cw, (float)th);
                    cy += th;
                }
                x += cw;
                w -= cw;
            }
            else
            {
                double rh = w > 1e-6 ? sum / w : 0;
                double cx = x;
                for (int k = i; k < j; k++)
                {
                    double tw = rh > 1e-6 ? list[k].Value * scale / rh : 0;
                    output[list[k].Id] = new Rect((float)cx, (float)y, (float)tw, (float)rh);
                    cx += tw;
                }
                y += rh;
                h -= rh;
            }
            i = j;
        }

        for (int idx = 0; idx < items.Count; idx++)
        {
            if (!output.ContainsKey(items[idx].Id))
            {
                output[items[idx].Id] = new Rect(rect.Left, rect.Top, 0f, 0f);
            }
        }
    }

    public static Dictionary<string, Rect> Arrange(Dictionary<string, TreemapFlatNode> flat, string focusId, Rect view)
    {
        var output = new Dictionary<string, Rect>(StringComparer.Ordinal);
        if (!flat.ContainsKey(focusId)) return output;

        void Nest(string id, Rect rect, bool isTop)
        {
            var node = flat[id];
            if (node.ChildIds.Count == 0) return;

            Rect room = isTop
                ? rect
                : Inset(rect, rect.Height > 46f && rect.Width > 64f ? HeaderHeight : Pad, Pad);

            var childInputs = new List<(string Id, double Value)>(node.ChildIds.Count);
            for (int i = 0; i < node.ChildIds.Count; i++)
            {
                string cid = node.ChildIds[i];
                childInputs.Add((cid, flat[cid].Value));
            }
            var placed = new Dictionary<string, Rect>(node.ChildIds.Count, StringComparer.Ordinal);
            Squarify(childInputs, room, placed);

            foreach (var (cid, r) in placed)
            {
                var gapped = new Rect(
                    r.Left + Gap * 0.5f,
                    r.Top + Gap * 0.5f,
                    MathF.Max(0f, r.Width - Gap),
                    MathF.Max(0f, r.Height - Gap));
                output[cid] = gapped;
                Nest(cid, gapped, isTop: false);
            }
        }

        Nest(focusId, view, isTop: true);
        return output;
    }

    private static Rect Inset(Rect r, float top, float side)
        => new(r.Left + side, r.Top + top, MathF.Max(0f, r.Width - side * 2f), MathF.Max(0f, r.Height - top - side));
}

/// <summary>
/// Interactive squarified hierarchical treemap with drill-down navigation, clickable breadcrumb trail,
/// proportional tile labels, hover tooltips, and optional semantic color-value shading.
/// </summary>
public sealed partial class Treemap : Component
{
    private readonly State<string?> _focusedId = new((string?)null);
    private readonly State<string?> _hoveredId = new((string?)null);
    private readonly Ref<Element> _surfaceRef = new();

    public string? Title { get; set; }
    public string? Description { get; set; }
    public TreemapNode? RootNode { get; set; }
    public float Width { get; set; } = 500f;
    public float Height { get; set; } = 280f;
    public Func<double, string>? FormatValue { get; set; }
    public Action<string, TreemapNode?>? OnFocusedNodeChanged { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        float width = MathF.Max(180f, Width);
        float height = MathF.Max(120f, Height);

        var root = RootNode;
        var flat = root is not null
            ? TreemapLayout.Flatten(root)
            : new Dictionary<string, TreemapFlatNode>(StringComparer.Ordinal);

        string focusId = _focusedId.Value is { } fid && flat.ContainsKey(fid)
            ? fid
            : (root?.Id ?? string.Empty);

        var rects = !string.IsNullOrEmpty(focusId)
            ? TreemapLayout.Arrange(flat, focusId, new Rect(0f, 0f, width, height))
            : new Dictionary<string, Rect>(StringComparer.Ordinal);

        string? hoveredId = _hoveredId.Value;
        if (hoveredId is not null && !rects.ContainsKey(hoveredId)) hoveredId = null;

        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4, tokens.Accent, tokens.Success];
        var topBranchColor = new Dictionary<string, Color>(StringComparer.Ordinal);
        if (root is not null && flat.TryGetValue(root.Id, out var rootFlat))
        {
            for (int i = 0; i < rootFlat.ChildIds.Count; i++)
            {
                string cid = rootFlat.ChildIds[i];
                var nodeColor = flat[cid].Source.Color ?? palette[i % palette.Length];
                topBranchColor[cid] = nodeColor;
            }
        }

        Color ColorFor(string id)
        {
            if (flat.TryGetValue(id, out var node))
            {
                if (node.Source.Color.HasValue) return node.Source.Color.Value;
                if (node.ColorValue.HasValue)
                {
                    double cv = Math.Clamp(node.ColorValue.Value, -1.0, 1.0);
                    return cv >= 0
                        ? ArcColor.LerpOklab(tokens.SurfaceMuted, tokens.Success, 0.25 + cv * 0.65)
                        : ArcColor.LerpOklab(tokens.SurfaceMuted, tokens.Danger, 0.25 + (-cv) * 0.65);
                }
                string curr = id;
                while (flat.TryGetValue(curr, out var fn))
                {
                    if (topBranchColor.TryGetValue(curr, out var bc)) return bc;
                    if (fn.ParentId is null) break;
                    curr = fn.ParentId;
                }
            }
            return palette[0];
        }

        var surface = new PaintSurface((dc, bounds) => DrawTreemap(
            dc, bounds, flat, rects, focusId, hoveredId, ColorFor, tokens))
        {
            Ref = _surfaceRef,
            Width = width,
            Height = height,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = "block cursor-pointer",
            OnPointerMove = e => UpdateHover(e, flat, rects),
            OnPointerLeave = _ => _hoveredId.Value = null,
            OnPointerDown = e => DrillAt(e, flat, rects, focusId),
        };

        string Fmt(double v) => FormatValue is not null ? FormatValue(v) : v.ToString("N0", CultureInfo.CurrentCulture);

        // Tile labels overlay
        var labelsLayer = new Div { Class = "pointer-events-none absolute inset-0 overflow-hidden" };
        foreach (var (id, r) in rects)
        {
            if (!flat.TryGetValue(id, out var fn)) continue;
            bool isBranch = fn.ChildIds.Count > 0;
            if (isBranch)
            {
                if (r.Width > 64f && r.Height > 46f)
                {
                    labelsLayer.Children.Add(new UIText(fn.Label)
                    {
                        Class = "absolute text-[11px] font-semibold text-foreground truncate",
                        Style = string.Format(CultureInfo.InvariantCulture, "left: {0:0.##}px; top: {1:0.##}px; width: {2:0.##}px;", r.Left + 6f, r.Top + 3f, r.Width - 12f),
                    });
                }
            }
            else if (r.Width >= 52f && r.Height >= 28f)
            {
                var tileText = new Div
                {
                    Class = "absolute flex flex-col justify-start overflow-hidden",
                    Style = string.Format(CultureInfo.InvariantCulture, "left: {0:0.##}px; top: {1:0.##}px; width: {2:0.##}px; height: {3:0.##}px;", r.Left + 6f, r.Top + 5f, r.Width - 12f, r.Height - 8f),
                    Children =
                    [
                        new UIText(fn.Label) { Class = "text-[11px] font-semibold text-foreground truncate" },
                    ],
                };
                if (r.Height >= 42f)
                {
                    tileText.Children.Add(new UIText(Fmt(fn.Value)) { Class = "text-[10px] text-secondary tabular-nums truncate" });
                }
                labelsLayer.Children.Add(tileText);
            }
        }

        // Hover tooltip
        Node? tipContent = null;
        double tipX = width * 0.5;
        double tipY = 8.0;
        if (hoveredId is not null && flat.TryGetValue(hoveredId, out var hNode) && rects.TryGetValue(hoveredId, out var hRect))
        {
            double focusTotal = flat.TryGetValue(focusId, out var fNode) && fNode.Value > 0 ? fNode.Value : 1.0;
            double share = hNode.Value / focusTotal * 100.0;
            tipX = Math.Clamp(hRect.Left + hRect.Width * 0.5, 80.0, Math.Max(80.0, width - 80.0));
            tipY = Math.Clamp(hRect.Top - 44.0, 6.0, Math.Max(6.0, height - 56.0));
            var c = ColorFor(hoveredId);
            tipContent = new Div
            {
                Class = "flex flex-col gap-0.5 text-xs whitespace-nowrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children =
                        [
                            new Div { Class = "size-2 rounded-[2px] shrink-0", Style = "background-color: " + Oklch.ToCssHex(c) + ";" },
                            new UIText(hNode.Label) { Class = "font-semibold text-foreground" },
                        ],
                    },
                    new UIText($"{Fmt(hNode.Value)} ({share:0.#}%)") { Class = "text-[11px] text-secondary tabular-nums" },
                ],
            };
        }

        var children = new NodeList(3);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex flex-col gap-0.5 mb-2" };
            if (!string.IsNullOrEmpty(Title)) header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            if (!string.IsNullOrEmpty(Description)) header.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            children.Add(header);
        }

        // Breadcrumb trail
        if (!string.IsNullOrEmpty(focusId) && flat.ContainsKey(focusId))
        {
            var trail = new List<TreemapFlatNode>();
            string? cur = focusId;
            while (cur is not null && flat.TryGetValue(cur, out var fn))
            {
                trail.Add(fn);
                cur = fn.ParentId;
            }
            trail.Reverse();

            var crumbs = new Div { Class = "flex flex-wrap items-center gap-1 mb-2 text-xs" };
            for (int i = 0; i < trail.Count; i++)
            {
                if (i > 0)
                {
                    crumbs.Children.Add(new UIText("/") { Class = "text-muted mx-0.5" });
                }
                var node = trail[i];
                bool isCurrent = i == trail.Count - 1;
                string targetId = node.Id;
                var btn = new UIButton
                {
                    Class = ArcParts.Cn(
                        "rounded-control px-1.5 py-0.5 transition-colors cursor-pointer",
                        isCurrent ? "font-semibold text-foreground bg-surface-muted/70" : "text-secondary hover:text-foreground hover:bg-surface-muted/50"),
                    OnClick = _ => FocusNode(targetId, flat),
                    Children = [new UIText(node.Label)],
                };
                btn.Attributes["type"] = "button";
                crumbs.Children.Add(btn);
            }
            children.Add(crumbs);
        }

        children.Add(new Div
        {
            Class = "relative",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Children =
            [
                surface,
                labelsLayer,
                new ArcChartTooltip
                {
                    Open = tipContent is not null,
                    TargetX = tipX,
                    TargetY = tipY,
                    CenterX = true,
                    CenterY = false,
                    Content = tipContent,
                },
            ],
        });

        return ArcParts.Style(
            new Div { Children = children },
            "arc-treemap",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void FocusNode(string id, Dictionary<string, TreemapFlatNode> flat)
    {
        _focusedId.Value = id;
        _hoveredId.Value = null;
        flat.TryGetValue(id, out var fn);
        OnFocusedNodeChanged?.Invoke(id, fn?.Source);
    }

    private string? HitTile(PointerEvent e, Dictionary<string, TreemapFlatNode> flat, Dictionary<string, Rect> rects)
    {
        if (rects.Count == 0 || _surfaceRef.Current is not { } el) return null;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float lx = e.Position.X - rect.Left;
        float ly = e.Position.Y - rect.Top;

        string? deepest = null;
        int maxDepth = -1;
        foreach (var (id, r) in rects)
        {
            if (lx >= r.Left && lx <= r.Right && ly >= r.Top && ly <= r.Bottom)
            {
                int d = flat.TryGetValue(id, out var fn) ? fn.Depth : 0;
                if (d >= maxDepth)
                {
                    maxDepth = d;
                    deepest = id;
                }
            }
        }
        return deepest;
    }

    private void UpdateHover(PointerEvent e, Dictionary<string, TreemapFlatNode> flat, Dictionary<string, Rect> rects)
    {
        _hoveredId.Value = HitTile(e, flat, rects);
    }

    private void DrillAt(PointerEvent e, Dictionary<string, TreemapFlatNode> flat, Dictionary<string, Rect> rects, string currentFocus)
    {
        string? hit = HitTile(e, flat, rects);
        if (hit is null || !flat.TryGetValue(hit, out var fn)) return;

        // If the hit node is a branch with children, focus it; if it's a leaf, focus its direct parent branch if deeper than current focus
        if (fn.ChildIds.Count > 0)
        {
            FocusNode(fn.Id, flat);
        }
        else if (fn.ParentId is not null && !string.Equals(fn.ParentId, currentFocus, StringComparison.Ordinal))
        {
            FocusNode(fn.ParentId, flat);
        }
    }

    private static void DrawTreemap(
        DrawingContext dc,
        Rect bounds,
        Dictionary<string, TreemapFlatNode> flat,
        Dictionary<string, Rect> rects,
        string focusId,
        string? hoveredId,
        Func<string, Color> colorFor,
        ArcDesignTokens tokens)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || rects.Count == 0) return;

        // Draw shallowest first so nested children sit on top of parent containers
        var ordered = new List<(string Id, Rect Rect, int Depth, bool IsBranch)>(rects.Count);
        foreach (var (id, r) in rects)
        {
            if (r.Width <= 0.5f || r.Height <= 0.5f) continue;
            if (!flat.TryGetValue(id, out var fn)) continue;
            ordered.Add((id, r, fn.Depth, fn.ChildIds.Count > 0));
        }
        ordered.Sort((a, b) => a.Depth.CompareTo(b.Depth));

        var borderStroke = new Stroke(1f);
        var hoverStroke = new Stroke(2f);

        for (int i = 0; i < ordered.Count; i++)
        {
            var (id, r, _, isBranch) = ordered[i];
            var shifted = new Rect(bounds.Left + r.Left, bounds.Top + r.Top, r.Width, r.Height);
            float rad = isBranch ? 6f : 4f;
            var rr = new RoundRect(shifted, MathF.Min(rad, MathF.Min(r.Width, r.Height) * 0.25f));

            Color baseC = colorFor(id);
            bool isHovered = string.Equals(id, hoveredId, StringComparison.Ordinal);

            if (isBranch)
            {
                dc.FillRoundRect(rr, ArcColor.LerpOklab(tokens.SurfaceMuted, baseC, 0.14));
                dc.StrokeRoundRect(rr, isHovered ? tokens.Foreground : tokens.Border, isHovered ? hoverStroke : borderStroke);
            }
            else
            {
                bool dimmed = hoveredId is not null && !isHovered;
                Color fill = ArcColor.LerpOklab(tokens.Surface, baseC, dimmed ? 0.18 : (isHovered ? 0.44 : 0.30));
                dc.FillRoundRect(rr, fill);
                dc.StrokeRoundRect(rr, isHovered ? baseC : ArcColor.WithOpacity(baseC, 0.45), isHovered ? hoverStroke : borderStroke);
            }
        }
    }
}
