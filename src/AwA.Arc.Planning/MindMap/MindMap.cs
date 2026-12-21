using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Planning;

/// <summary>
/// Interactive MindMap control featuring radial/balanced/left/right auto-layout,
/// inline node editing, add child/sibling/delete, collapse/expand, drag-to-reparent with cycle guard,
/// pan/zoom/fit-to-view, undo/redo history, AOT-safe JSON save/load, and SVG export.
/// </summary>
public sealed partial class MindMap : Component
{
    private static readonly SegmentedOption[] s_layoutOptions =
    [
        new("Radial", "Radial"),
        new("Balanced", "Balanced"),
        new("TreeRight", "Right"),
        new("TreeLeft", "Left"),
    ];

    private readonly State<int> _version = new(0);
    private readonly State<string> _announcement = new("");
    private readonly MindMapHistory _history = new();

    private readonly Ref<Element> _stageRef = new();
    private string? _lastClickNodeId;
    private TimeSpan _lastClickTime;
    private MindMapDocument _doc = new("root", MindMapLayoutMode.Balanced, []);
    private MindMapDocument? _syncedDoc;
    private string? _selectedId;
    private string? _editingId;
    private string _editDraft = "";
    private string? _draggingId;
    private double _zoom = 1.0;
    private double _panX = 360.0;
    private double _panY = 220.0;
    private double _viewportW = 900.0;
    private double _viewportH = 460.0;
    private bool _panning;
    private Point _panStart;
    private (double X, double Y) _panOrigin;
    private bool _initialized;

    // ---- Public Controlled API ----
    public MindMapDocument? Document { get; set; }
    public bool ReadOnly { get; set; }
    public double Height { get; set; } = 480.0;
    public string AriaLabel { get; set; } = "Mind map";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public Action<MindMapDocument>? OnDocumentChange { get; set; }
    public Action<MindMapNode?>? OnNodeSelect { get; set; }
    public Action<string>? OnExportSvg { get; set; }

    public MindMapDocument CurrentDocument => _doc;
    public string? SelectedNodeId => _selectedId;
    public string? EditingNodeId => _editingId;
    public bool CanUndo => _history.CanUndo;
    public bool CanRedo => _history.CanRedo;
    public double Zoom => _zoom;

    // ---- Public Commands ----

    public void SetLayout(MindMapLayoutMode layout)
    {
        if (_doc.Layout == layout) return;
        CommitDocument(_doc with { Layout = layout });
        FitToView();
    }

    public string? AddChild(string? parentId = null, string text = "New topic")
    {
        if (ReadOnly) return null;
        string targetParent = parentId ?? _selectedId ?? _doc.RootId;
        if (_doc.Nodes.Count == 0) return null;
        string id = PlanningParts.NextId("mm");
        CommitDocument(MindMapEngine.AddChild(_doc, targetParent, text, id));
        _selectedId = id;
        _announcement.Value = "Added child topic";
        return id;
    }

    public string? AddSibling(string? nodeId = null, string text = "New sibling")
    {
        if (ReadOnly) return null;
        string target = nodeId ?? _selectedId ?? _doc.RootId;
        if (_doc.Nodes.Count == 0) return null;
        string id = PlanningParts.NextId("mm");
        CommitDocument(MindMapEngine.AddSibling(_doc, target, text, id));
        _selectedId = id;
        _announcement.Value = "Added sibling topic";
        return id;
    }

    public bool DeleteNode(string? nodeId = null)
    {
        if (ReadOnly) return false;
        string target = nodeId ?? _selectedId ?? "";
        if (target.Length == 0 || string.Equals(target, _doc.RootId, StringComparison.Ordinal)) return false;
        CommitDocument(MindMapEngine.DeleteSubtree(_doc, target));
        _selectedId = _doc.RootId;
        _announcement.Value = "Deleted topic branch";
        return true;
    }

    public void BeginInlineEdit(string nodeId)
    {
        if (ReadOnly) return;
        var n = FindNode(nodeId);
        if (n is null) return;
        _selectedId = nodeId;
        _editingId = nodeId;
        _editDraft = n.Text;
        Bump();
    }

    public void CommitInlineEdit(string? text = null)
    {
        if (_editingId is not { } id) return;
        string nextText = (text ?? _editDraft).Trim();
        _editingId = null;
        if (nextText.Length > 0)
        {
            CommitDocument(MindMapEngine.UpdateText(_doc, id, nextText));
        }
        else
        {
            Bump();
        }
    }

    public void CancelInlineEdit()
    {
        _editingId = null;
        Bump();
    }

    public void ToggleCollapse(string nodeId)
    {
        CommitDocument(MindMapEngine.ToggleCollapse(_doc, nodeId));
    }

    public bool ReparentNode(string nodeId, string newParentId)
    {
        if (ReadOnly || !MindMapEngine.CanReparent(_doc, nodeId, newParentId)) return false;
        CommitDocument(MindMapEngine.Reparent(_doc, nodeId, newParentId));
        return true;
    }

    public bool Undo()
    {
        var prev = _history.Undo(_doc);
        if (prev is null) return false;
        _doc = prev;
        OnDocumentChange?.Invoke(_doc);
        _announcement.Value = "Undid mind map change";
        Bump();
        return true;
    }

    public bool Redo()
    {
        var next = _history.Redo(_doc);
        if (next is null) return false;
        _doc = next;
        OnDocumentChange?.Invoke(_doc);
        _announcement.Value = "Redid mind map change";
        Bump();
        return true;
    }

    public string SaveJson() => _doc.ToJson();

    public bool LoadJson(string json)
    {
        var loaded = MindMapDocument.FromJson(json);
        if (loaded is null) return false;
        _history.Clear();
        _doc = loaded;
        _selectedId = loaded.RootId;
        OnDocumentChange?.Invoke(_doc);
        FitToView();
        return true;
    }

    public string ExportSvg()
    {
        string svg = MindMapEngine.ExportSvg(_doc);
        OnExportSvg?.Invoke(svg);
        return svg;
    }

    public void SetZoom(double zoom)
    {
        _zoom = Math.Clamp(zoom, 0.3, 2.5);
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
        var (_, _, bounds) = MindMapEngine.ComputeLayout(_doc);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            _zoom = 1.0;
            _panX = vw * 0.5;
            _panY = vh * 0.5;
        }
        else
        {
            const double pad = 56.0;
            double sx = (vw - pad) / bounds.Width;
            double sy = (vh - pad) / bounds.Height;
            _zoom = Math.Clamp(Math.Min(sx, sy), 0.3, 1.5);
            _panX = (vw - bounds.Width * _zoom) * 0.5 - bounds.Left * _zoom;
            _panY = (vh - bounds.Height * _zoom) * 0.5 - bounds.Top * _zoom;
        }
        Bump();
    }

    private void CommitDocument(MindMapDocument next)
    {
        _history.Record(_doc);
        _doc = next;
        OnDocumentChange?.Invoke(_doc);
        Bump();
    }

    // ---- Build ----
    protected override Node Build()
    {
        SyncProps();
        _ = _version.Value;

        var (nodes, edges, bounds) = MindMapEngine.ComputeLayout(_doc);
        var tokens = ArcThemeManager.PeekTokens();

        var toolbar = new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border bg-surface-raised px-3 py-2 flex-wrap",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 flex-wrap",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Options = s_layoutOptions,
                            Value = _doc.Layout.ToString(),
                            Size = ControlSize.Small,
                            OnValueChange = v =>
                            {
                                if (Enum.TryParse<MindMapLayoutMode>(v, ignoreCase: true, out var m)) SetLayout(m);
                            },
                        },
                        PlanningParts.ToolbarButton("Child", () => AddChild(), ArcIcons.Plus, disabled: ReadOnly || _doc.Nodes.Count == 0),
                        PlanningParts.ToolbarButton("Sibling", () => AddSibling(), disabled: ReadOnly || _doc.Nodes.Count == 0),
                        PlanningParts.ToolbarButton("Delete", () => DeleteNode(), ArcIcons.Trash2, disabled: ReadOnly || _selectedId is null || string.Equals(_selectedId, _doc.RootId, StringComparison.Ordinal)),
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        PlanningParts.ToolbarButton(null, () => Undo(), ArcIcons.Undo2, disabled: !_history.CanUndo, ariaLabel: "Undo"),
                        PlanningParts.ToolbarButton(null, () => Redo(), ArcIcons.Redo2, disabled: !_history.CanRedo, ariaLabel: "Redo"),
                        PlanningParts.ToolbarButton("Fit", () => FitToView(), ArcIcons.Maximize2, ariaLabel: "Fit to view"),
                        PlanningParts.ToolbarButton("SVG", () => ExportSvg(), ArcIcons.Download, ariaLabel: "Export SVG"),
                    ],
                },
            ],
        };

        var worldChildren = new NodeList(nodes.Count + 1);
        if (edges.Count > 0)
        {
            double vx = bounds.Left - 80;
            double vy = bounds.Top - 80;
            double vw = Math.Max(300, bounds.Width + 160);
            double vh = Math.Max(200, bounds.Height + 160);
            var sb = new System.Text.StringBuilder(edges.Count * 120 + 128);
            sb.Append(string.Create(CultureInfo.InvariantCulture,
                $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{vw:0}\" height=\"{vh:0}\" viewBox=\"{vx:0} {vy:0} {vw:0} {vh:0}\" fill=\"none\">"));
            for (int i = 0; i < edges.Count; i++)
            {
                var e = edges[i];
                double mx = (e.FromX + e.ToX) * 0.5;
                string col = PlanningParts.ColorToHex(e.Color ?? tokens.BorderStrong);
                sb.Append(string.Create(CultureInfo.InvariantCulture,
                    $"<path d=\"M {e.FromX:0.##} {e.FromY:0.##} C {mx:0.##} {e.FromY:0.##}, {mx:0.##} {e.ToY:0.##}, {e.ToX:0.##} {e.ToY:0.##}\" stroke=\"{col}\" stroke-width=\"2\" stroke-linecap=\"round\"/>"));
            }
            sb.Append("</svg>");
            var svgNode = new AwAUI.UI.Svg(AwAUI.Svg.SvgDocument.Parse(sb.ToString()))
            {
                Class = "pointer-events-none absolute",
                Style = string.Create(CultureInfo.InvariantCulture, $"left: {vx:0}px; top: {vy:0}px;"),
            };
            svgNode.Attributes["aria-hidden"] = "true";
            worldChildren.Add(svgNode);
        }

        for (int i = 0; i < nodes.Count; i++)
        {
            worldChildren.Add(BuildNode(nodes[i]));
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
                _draggingId = null;
            },
            OnWheel = e => SetZoom(_zoom + (e.DeltaY < 0 ? 0.1 : -0.1)),
            OnKeyDown = e =>
            {
                bool mod = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
                if (mod && string.Equals(e.Key, "z", StringComparison.OrdinalIgnoreCase)) { if ((e.Modifiers & KeyModifiers.Shift) != 0) Redo(); else Undo(); }
                else if (mod && string.Equals(e.Key, "y", StringComparison.OrdinalIgnoreCase)) Redo();
                else if (e.Key == "Tab" && _selectedId is not null) AddChild(_selectedId);
                else if (e.Key == "Enter" && _editingId is null && _selectedId is not null) AddSibling(_selectedId);
                else if (e.Key == "F2" && _selectedId is not null) BeginInlineEdit(_selectedId);
                else if ((e.Key == "Delete" || e.Key == "Backspace") && _editingId is null) DeleteNode();
            },
        };
        stage.Attributes["data-slot"] = "arc-mindmap-stage";

        var root = new Div
        {
            Children = [toolbar, stage, PlanningParts.Announcer(() => _announcement.Value)],
        };
        root.Attributes["role"] = "tree";
        root.Attributes["aria-label"] = AriaLabel;

        return PlanningParts.Style(
            root,
            "arc-mindmap",
            "flex w-full min-w-0 flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private Div BuildNode(MindMapLayoutNode ln)
    {
        var n = ln.Node;
        bool isRoot = ln.Depth == 0;
        bool selected = string.Equals(_selectedId, n.Id, StringComparison.Ordinal);
        bool editing = string.Equals(_editingId, n.Id, StringComparison.Ordinal);

        Node body = editing
            ? new Input
            {
                Size = ControlSize.Small,
                Value = _editDraft,
                Class = "w-full h-7 text-xs",
                ValueChanged = v => _editDraft = v,
                OnSubmit = _ => CommitInlineEdit(),
                OnChange = _ => CommitInlineEdit(),
            }
            : new UIText(n.Text)
            {
                Class = isRoot ? "text-xs font-bold text-accent-foreground truncate" : "text-xs font-medium text-foreground truncate",
            };

        var children = new NodeList(2) { body };
        if (ln.HasChildren)
        {
            children.Add(PlanningParts.ToolbarButton(
                n.Collapsed ? "+" : "−",
                () => ToggleCollapse(n.Id),
                ariaLabel: (n.Collapsed ? "Expand " : "Collapse ") + n.Text,
                slot: "arc-mindmap-toggle",
                extraClass: "absolute -right-2.5 top-1/2 -translate-y-1/2 h-5 w-5 px-0 rounded-pill text-[10px] bg-surface text-foreground"));
        }

        var el = new Div
        {
            Class = PlanningParts.Cn(
                "absolute flex items-center justify-center rounded-pill border px-3 shadow-resting select-none",
                isRoot ? "bg-accent border-accent text-accent-foreground" : "bg-surface border-border hover:border-border-strong",
                selected && !isRoot ? "border-accent ring-2 ring-focus-ring" : (selected ? "ring-2 ring-focus-ring" : null)),
            Style = string.Create(CultureInfo.InvariantCulture, $"left: {ln.X:0.##}px; top: {ln.Y:0.##}px; width: {ln.Width:0.##}px; height: {ln.Height:0.##}px;"),
            TabIndex = 0,
            Children = children,
            OnPointerDown = e =>
            {
                if (string.Equals(_lastClickNodeId, n.Id, StringComparison.Ordinal)
                    && (e.Timestamp - _lastClickTime) <= TimeSpan.FromMilliseconds(400))
                {
                    _lastClickNodeId = null;
                    BeginInlineEdit(n.Id);
                    e.StopPropagation();
                    return;
                }
                _lastClickNodeId = n.Id;
                _lastClickTime = e.Timestamp;
                _selectedId = n.Id;
                OnNodeSelect?.Invoke(n);
                if (!ReadOnly && !editing) _draggingId = n.Id;
                e.StopPropagation();
                Bump();
            },
            OnPointerUp = e =>
            {
                if (_draggingId is { } src && !string.Equals(src, n.Id, StringComparison.Ordinal))
                {
                    _draggingId = null;
                    ReparentNode(src, n.Id);
                    e.StopPropagation();
                }
            },
            OnKeyDown = e =>
            {
                if (editing && e.Key == "Escape") { CancelInlineEdit(); e.StopPropagation(); }
                else if (editing && e.Key == "Enter") { CommitInlineEdit(); e.StopPropagation(); }
            },
        };
        el.Attributes["data-slot"] = "arc-mindmap-node";
        el.Attributes["data-node-id"] = n.Id;
        el.Attributes["role"] = "treeitem";
        return el;
    }

    private void SyncProps()
    {
        if (Document is not null && !ReferenceEquals(_syncedDoc, Document))
        {
            _initialized = true;
            _syncedDoc = Document;
            _doc = Document;
            _selectedId ??= Document.RootId;
        }
        else if (!_initialized)
        {
            _initialized = true;
            _selectedId = _doc.RootId;
        }
    }

    private MindMapNode? FindNode(string id)
    {
        for (int i = 0; i < _doc.Nodes.Count; i++)
        {
            if (string.Equals(_doc.Nodes[i].Id, id, StringComparison.Ordinal)) return _doc.Nodes[i];
        }
        return null;
    }

    private void Bump() => _version.Value = _version.Peek() + 1;
}
