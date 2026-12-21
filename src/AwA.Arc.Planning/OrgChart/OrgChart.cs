using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Planning;

/// <summary>
/// Reusable hierarchical organization chart supporting custom <see cref="RenderNode"/> templates,
/// expand/collapse, pan/zoom/fit-to-view, drag-to-reparent with cycle guard, search highlighting,
/// and XML-escaped SVG export.
/// </summary>
public sealed partial class OrgChart : Component
{
    private readonly State<int> _version = new(0);
    private readonly State<string> _announcement = new("");

    private List<OrgNode> _nodes = [];
    private IReadOnlyList<OrgNode>? _syncedNodes;
    private readonly HashSet<string> _collapsedIds = new(StringComparer.Ordinal);

    private readonly Ref<Element> _stageRef = new();
    private double _zoom = 1.0;
    private double _panX = 40.0;
    private double _panY = 40.0;
    private double _viewportW = 900.0;
    private double _viewportH = 480.0;
    private string? _selectedId;
    private string? _draggingNodeId;
    private string? _dropTargetId;
    private bool _panning;
    private Point _panStart;
    private (double X, double Y) _panOrigin;
    private string _searchQuery = "";
    private string? _syncedSearch;
    private bool _initialized;

    // ---- Public Controlled API ----
    public IReadOnlyList<OrgNode>? Nodes { get; set; }
    public Func<OrgNode, OrgNodeContext, Node>? RenderNode { get; set; }
    public OrgChartOrientation Orientation { get; set; } = OrgChartOrientation.TopToBottom;
    public string? SearchQuery { get; set; }
    public string? SelectedNodeId { get; set; }
    public bool AllowReparent { get; set; } = true;
    public double Height { get; set; } = 500.0;
    public string AriaLabel { get; set; } = "Organization chart";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public Action<OrgReparentEvent>? OnReparent { get; set; }
    public Action<OrgReparentResult>? OnReparentRejected { get; set; }
    public Action<OrgNode?>? OnNodeSelect { get; set; }
    public Action<string, bool>? OnToggleCollapse { get; set; }
    public Action<string>? OnExportSvg { get; set; }

    public IReadOnlyList<OrgNode> CurrentNodes => _nodes;
    public double Zoom => _zoom;
    public double PanX => _panX;
    public double PanY => _panY;

    // ---- Public Commands ----

    public OrgReparentResult TryReparentNode(string nodeId, string? newParentId)
    {
        if (!AllowReparent)
        {
            return new OrgReparentResult(false, nodeId, null, newParentId, "Reparenting is disabled.");
        }
        var (res, next) = OrgChartEngine.TryReparent(_nodes, nodeId, newParentId);
        if (!res.Succeeded)
        {
            OnReparentRejected?.Invoke(res);
            _announcement.Value = res.ErrorReason ?? "Reparent rejected.";
            return res;
        }
        _nodes = next;
        OnReparent?.Invoke(new OrgReparentEvent(res.NodeId, res.OldParentId, res.NewParentId, _nodes));
        _announcement.Value = string.Concat("Moved ", nodeId, " under ", newParentId ?? "root");
        Bump();
        return res;
    }

    public void ToggleCollapse(string nodeId)
    {
        bool collapsed = _collapsedIds.Add(nodeId);
        if (!collapsed) _collapsedIds.Remove(nodeId);
        OnToggleCollapse?.Invoke(nodeId, collapsed);
        Bump();
    }

    public void SetSearchQuery(string query)
    {
        _searchQuery = query ?? "";
        Bump();
    }

    public void SetZoom(double zoom)
    {
        _zoom = Math.Clamp(zoom, 0.25, 2.5);
        Bump();
    }

    public void FitToView(double viewportWidth = 0, double viewportHeight = 0)
    {
        if (_stageRef.Current is { BoundingRect: { IsFinite: true, Width: > 1f, Height: > 1f } sr })
        {
            _viewportW = sr.Width;
            _viewportH = sr.Height;
        }
        double vw = viewportWidth > 0 ? viewportWidth : _viewportW;
        double vh = viewportHeight > 0 ? viewportHeight : _viewportH;
        var (_, _, bounds) = OrgChartEngine.ComputeLayout(_nodes, _collapsedIds, Orientation, _searchQuery);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            _zoom = 1.0;
            _panX = 24.0;
            _panY = 24.0;
        }
        else
        {
            double pad = 48.0;
            double sx = Math.Max(0.25, (vw - pad) / bounds.Width);
            double sy = Math.Max(0.25, (vh - pad) / bounds.Height);
            _zoom = Math.Clamp(Math.Min(sx, sy), 0.25, 1.5);
            _panX = (vw - bounds.Width * _zoom) * 0.5 - bounds.Left * _zoom;
            _panY = (vh - bounds.Height * _zoom) * 0.5 - bounds.Top * _zoom;
        }
        Bump();
    }

    public string ExportSvg()
    {
        string svg = OrgChartEngine.ExportSvg(_nodes, _collapsedIds, Orientation, _searchQuery);
        OnExportSvg?.Invoke(svg);
        return svg;
    }

    // ---- Build ----
    protected override Node Build()
    {
        SyncProps();
        _ = _version.Value;

        var (layoutNodes, edges, bounds) = OrgChartEngine.ComputeLayout(_nodes, _collapsedIds, Orientation, _searchQuery);
        var tokens = ArcThemeManager.PeekTokens();

        var toolbar = new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border bg-surface-raised px-3 py-2 flex-wrap",
            Children =
            [
                new Input
                {
                    Size = ControlSize.Small,
                    Placeholder = "Search org chart...",
                    Value = _searchQuery,
                    Class = "w-52",
                    ValueChanged = SetSearchQuery,
                },
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        PlanningParts.ToolbarButton("−", () => SetZoom(_zoom - 0.15), ariaLabel: "Zoom out"),
                        new UIText(string.Create(CultureInfo.InvariantCulture, $"{Math.Round(_zoom * 100):0}%")) { Class = "text-xs tabular-nums text-secondary w-10 text-center" },
                        PlanningParts.ToolbarButton("+", () => SetZoom(_zoom + 0.15), ariaLabel: "Zoom in"),
                        PlanningParts.ToolbarButton("Fit", () => FitToView(), ArcIcons.Maximize2, ariaLabel: "Fit to view"),
                        PlanningParts.ToolbarButton("SVG", () => ExportSvg(), ArcIcons.Download, ariaLabel: "Export SVG"),
                    ],
                },
            ],
        };

        var worldChildren = new NodeList(layoutNodes.Count + 1);
        // Connector SVG overlay
        if (edges.Count > 0)
        {
            double svgW = Math.Max(400, bounds.Right + 120);
            double svgH = Math.Max(300, bounds.Bottom + 120);
            var sb = new System.Text.StringBuilder(edges.Count * 120 + 128);
            string strokeHex = PlanningParts.ColorToHex(tokens.BorderStrong);
            sb.Append(string.Create(CultureInfo.InvariantCulture,
                $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{svgW:0}\" height=\"{svgH:0}\" viewBox=\"0 0 {svgW:0} {svgH:0}\" fill=\"none\">"));
            for (int i = 0; i < edges.Count; i++)
            {
                var e = edges[i];
                if (Orientation == OrgChartOrientation.TopToBottom)
                {
                    double my = (e.FromY + e.ToY) * 0.5;
                    sb.Append(string.Create(CultureInfo.InvariantCulture,
                        $"<path d=\"M {e.FromX:0.##} {e.FromY:0.##} L {e.FromX:0.##} {my:0.##} L {e.ToX:0.##} {my:0.##} L {e.ToX:0.##} {e.ToY:0.##}\" stroke=\"{strokeHex}\" stroke-width=\"1.5\"/>"));
                }
                else
                {
                    double mx = (e.FromX + e.ToX) * 0.5;
                    sb.Append(string.Create(CultureInfo.InvariantCulture,
                        $"<path d=\"M {e.FromX:0.##} {e.FromY:0.##} L {mx:0.##} {e.FromY:0.##} L {mx:0.##} {e.ToY:0.##} L {e.ToX:0.##} {e.ToY:0.##}\" stroke=\"{strokeHex}\" stroke-width=\"1.5\"/>"));
                }
            }
            sb.Append("</svg>");
            var conn = new AwAUI.UI.Svg(AwAUI.Svg.SvgDocument.Parse(sb.ToString()))
            {
                Class = "pointer-events-none absolute left-0 top-0",
            };
            conn.Attributes["aria-hidden"] = "true";
            worldChildren.Add(conn);
        }

        for (int i = 0; i < layoutNodes.Count; i++)
        {
            worldChildren.Add(BuildNodeCard(layoutNodes[i]));
        }

        var world = new Div
        {
            Class = "absolute left-0 top-0 origin-top-left",
            Style = string.Create(CultureInfo.InvariantCulture, $"transform: translate({_panX:0.##}px, {_panY:0.##}px) scale({_zoom:0.###});"),
            Children = worldChildren,
        };

        var stage = new Div
        {
            Ref = _stageRef,
            Class = "relative flex-1 min-h-0 overflow-hidden bg-background cursor-grab",
            Style = string.Create(CultureInfo.InvariantCulture, $"height: {Math.Max(200, Height):0}px;"),
            TabIndex = 0,
            Children = [world],
            OnPointerDown = e =>
            {
                _panning = true;
                _panStart = e.Position;
                _panOrigin = (_panX, _panY);
            },
            OnPointerMove = e =>
            {
                if (!_panning) return;
                _panX = _panOrigin.X + (e.Position.X - _panStart.X);
                _panY = _panOrigin.Y + (e.Position.Y - _panStart.Y);
                Bump();
            },
            OnPointerUp = _ =>
            {
                _panning = false;
                _draggingNodeId = null;
                _dropTargetId = null;
            },
            OnWheel = e =>
            {
                SetZoom(_zoom + (e.DeltaY < 0 ? 0.1 : -0.1));
            },
        };
        stage.Attributes["data-slot"] = "arc-orgchart-stage";

        var root = new Div
        {
            Children = [toolbar, stage, PlanningParts.Announcer(() => _announcement.Value)],
        };
        root.Attributes["role"] = "tree";
        root.Attributes["aria-label"] = AriaLabel;

        return PlanningParts.Style(
            root,
            "arc-orgchart",
            "flex w-full min-w-0 flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private Div BuildNodeCard(OrgLayoutNode ln)
    {
        var n = ln.Node;
        bool selected = string.Equals(SelectedNodeId ?? _selectedId, n.Id, StringComparison.Ordinal);
        bool isDrop = string.Equals(_dropTargetId, n.Id, StringComparison.Ordinal);
        bool invalidDrop = isDrop && _draggingNodeId is not null && !OrgChartEngine.ValidateReparent(_nodes, _draggingNodeId, n.Id).Succeeded;
        var ctx = new OrgNodeContext(selected, ln.IsSearchMatch, ln.IsCollapsed, ln.HasChildren, ln.DescendantCount, isDrop && !invalidDrop, invalidDrop);

        Node inner = RenderNode?.Invoke(n, ctx) ?? BuildDefaultNodeContent(ln);
        var children = new NodeList(2) { inner };
        if (ln.HasChildren)
        {
            var toggle = PlanningParts.ToolbarButton(
                ln.IsCollapsed ? string.Create(CultureInfo.InvariantCulture, $"+{ln.DescendantCount}") : "−",
                () => ToggleCollapse(n.Id),
                ariaLabel: (ln.IsCollapsed ? "Expand " : "Collapse ") + n.Title,
                slot: "arc-orgchart-toggle",
                extraClass: "absolute -bottom-3 left-1/2 -translate-x-1/2 h-5 px-1.5 rounded-pill text-[10px] bg-surface");
            children.Add(toggle);
        }

        string cardClass = PlanningParts.Cn(
            "absolute flex flex-col justify-center rounded-panel border bg-surface px-3 py-2 shadow-resting select-none",
            invalidDrop ? "border-danger ring-2 ring-danger" : (isDrop ? "border-accent ring-2 ring-focus-ring" : (ln.IsSearchMatch ? "border-accent bg-accent-subtle/35 ring-2 ring-focus-ring" : (selected ? "border-accent" : "border-border hover:border-border-strong"))));

        var card = new Div
        {
            Class = cardClass,
            Style = string.Create(CultureInfo.InvariantCulture, $"left: {ln.X:0.##}px; top: {ln.Y:0.##}px; width: {ln.Width:0.##}px; height: {ln.Height:0.##}px;"),
            TabIndex = 0,
            Children = children,
            OnPointerDown = e =>
            {
                _selectedId = n.Id;
                OnNodeSelect?.Invoke(n);
                if (AllowReparent) _draggingNodeId = n.Id;
                e.StopPropagation();
                Bump();
            },
            OnPointerEnter = _ =>
            {
                if (_draggingNodeId is not null && !string.Equals(_draggingNodeId, n.Id, StringComparison.Ordinal))
                {
                    _dropTargetId = n.Id;
                    Bump();
                }
            },
            OnPointerUp = e =>
            {
                if (_draggingNodeId is { } src && !string.Equals(src, n.Id, StringComparison.Ordinal))
                {
                    _draggingNodeId = null;
                    _dropTargetId = null;
                    TryReparentNode(src, n.Id);
                    e.StopPropagation();
                }
            },
        };
        card.Attributes["data-slot"] = "arc-orgchart-node";
        card.Attributes["data-node-id"] = n.Id;
        card.Attributes["role"] = "treeitem";
        if (ln.HasChildren)
        {
            card.Attributes["aria-expanded"] = ln.IsCollapsed ? "false" : "true";
        }
        return card;
    }

    private static Div BuildDefaultNodeContent(OrgLayoutNode ln)
    {
        var lines = new NodeList(3)
        {
            new UIText(ln.Node.Title) { Class = "text-xs font-semibold text-foreground truncate" },
        };
        if (!string.IsNullOrEmpty(ln.Node.Subtitle))
        {
            lines.Add(new UIText(ln.Node.Subtitle) { Class = "text-[11px] text-secondary truncate" });
        }
        if (!string.IsNullOrEmpty(ln.Node.Badge))
        {
            lines.Add(new Badge { Variant = BadgeVariant.Default, Class = "mt-0.5 w-fit", Children = [new UIText(ln.Node.Badge)] });
        }
        return new Div { Class = "flex flex-col min-w-0", Children = lines };
    }

    private void SyncProps()
    {
        var nodes = Nodes ?? Array.Empty<OrgNode>();
        if (!_initialized || !ReferenceEquals(_syncedNodes, nodes))
        {
            _initialized = true;
            _syncedNodes = nodes;
            _nodes = new List<OrgNode>(nodes);
            _collapsedIds.Clear();
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].Collapsed) _collapsedIds.Add(_nodes[i].Id);
            }
        }
        if (!string.Equals(_syncedSearch, SearchQuery, StringComparison.Ordinal))
        {
            _syncedSearch = SearchQuery;
            _searchQuery = SearchQuery ?? "";
        }
    }

    private void Bump() => _version.Value = _version.Peek() + 1;
}
