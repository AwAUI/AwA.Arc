using System;
using System.Collections.Generic;
using AwAUI.Svg;
using AwAUI.UI;

namespace AwA.Arc.Dock;

/// <summary>
/// A dockable pane (tool panel or document tab) managed by a <see cref="DockWorkspace"/>.
/// </summary>
public sealed class DockPane
{
    /// <summary>Default preferred extent in logical pixels when auto-hidden or edge-docked.</summary>
    public const double DefaultPreferredSize = 280.0;

    private string _id;
    private string _title;
    private SvgDocument? _icon;
    private Func<Node>? _contentFactory;
    private Node? _content;
    private bool _canClose = true;
    private bool _canFloat = true;
    private bool _canAutoHide = true;
    private bool _canMaximize = true;
    private bool _canMove = true;
    private bool _canDockAsDocument;
    private bool _isPinned = true;
    private bool _isDirty;
    private DockEdge? _preferredEdge;
    private double _preferredSize = DefaultPreferredSize;
    private readonly Dictionary<string, string> _metadata = new(StringComparer.Ordinal);

    public DockPane()
        : this(ArcDockParts.NextId("pane"), "Untitled", contentFactory: null)
    {
    }

    public DockPane(string id, string title, Func<Node>? contentFactory = null)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("DockPane Id cannot be null or whitespace.", nameof(id));
        }
        _id = id;
        _title = title ?? "";
        _contentFactory = contentFactory;
    }

    public DockPane(string id, string title, Node? content)
        : this(id, title, contentFactory: null)
    {
        _content = content;
    }

    /// <summary>Unique pane identifier used for activation, lookup, and layout serialization.</summary>
    public string Id
    {
        get => _id;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("DockPane Id cannot be null or whitespace.", nameof(value));
            }
            if (!string.Equals(_id, value, StringComparison.Ordinal))
            {
                _id = value;
                RaiseChanged();
            }
        }
    }

    /// <summary>Display title shown in tabs, auto-hide strips, floating titlebars, and the pane switcher.</summary>
    public string Title
    {
        get => _title;
        set
        {
            string next = value ?? "";
            if (!string.Equals(_title, next, StringComparison.Ordinal))
            {
                _title = next;
                RaiseChanged();
            }
        }
    }

    /// <summary>Optional SVG glyph displayed alongside <see cref="Title"/>.</summary>
    public SvgDocument? Icon
    {
        get => _icon;
        set
        {
            if (!ReferenceEquals(_icon, value))
            {
                _icon = value;
                RaiseChanged();
            }
        }
    }

    /// <summary>Lazy content factory invoked when rendering the active pane body.</summary>
    public Func<Node>? ContentFactory
    {
        get => _contentFactory;
        set
        {
            if (!ReferenceEquals(_contentFactory, value))
            {
                _contentFactory = value;
                RaiseChanged();
            }
        }
    }

    /// <summary>Static content node used when <see cref="ContentFactory"/> is null.</summary>
    public Node? Content
    {
        get => _content;
        set
        {
            if (!ReferenceEquals(_content, value))
            {
                _content = value;
                RaiseChanged();
            }
        }
    }

    /// <summary>Whether the user can close this pane.</summary>
    public bool CanClose
    {
        get => _canClose;
        set { if (_canClose != value) { _canClose = value; RaiseChanged(); } }
    }

    /// <summary>Whether the user can detach this pane into a floating window/card.</summary>
    public bool CanFloat
    {
        get => _canFloat;
        set { if (_canFloat != value) { _canFloat = value; RaiseChanged(); } }
    }

    /// <summary>Whether the user can collapse this pane to an auto-hide strip.</summary>
    public bool CanAutoHide
    {
        get => _canAutoHide;
        set { if (_canAutoHide != value) { _canAutoHide = value; RaiseChanged(); } }
    }

    /// <summary>Whether this pane or its hosting group can be maximized.</summary>
    public bool CanMaximize
    {
        get => _canMaximize;
        set { if (_canMaximize != value) { _canMaximize = value; RaiseChanged(); } }
    }

    /// <summary>Whether this pane can be dragged or repositioned.</summary>
    public bool CanMove
    {
        get => _canMove;
        set { if (_canMove != value) { _canMove = value; RaiseChanged(); } }
    }

    /// <summary>Whether a tool pane is allowed to dock inside a <see cref="DockDocumentArea"/>.</summary>
    public bool CanDockAsDocument
    {
        get => _canDockAsDocument;
        set { if (_canDockAsDocument != value) { _canDockAsDocument = value; RaiseChanged(); } }
    }

    /// <summary>True when pinned (docked), false when unpinned/auto-hidden.</summary>
    public bool IsPinned
    {
        get => _isPinned;
        set { if (_isPinned != value) { _isPinned = value; RaiseChanged(); } }
    }

    /// <summary>Indicates unsaved changes (renders a dirty indicator dot in the tab).</summary>
    public bool IsDirty
    {
        get => _isDirty;
        set { if (_isDirty != value) { _isDirty = value; RaiseChanged(); } }
    }

    /// <summary>Alias for <see cref="IsDirty"/>.</summary>
    public bool IsModified
    {
        get => _isDirty;
        set => IsDirty = value;
    }

    /// <summary>Preferred edge when auto-hiding or placing a tool pane without an explicit target.</summary>
    public DockEdge? PreferredEdge
    {
        get => _preferredEdge;
        set { if (_preferredEdge != value) { _preferredEdge = value; RaiseChanged(); } }
    }

    /// <summary>Preferred width or height in logical pixels when auto-hidden or edge-docked.</summary>
    public double PreferredSize
    {
        get => _preferredSize;
        set
        {
            double clamped = double.IsFinite(value) && value >= 80 ? value : DefaultPreferredSize;
            if (Math.Abs(_preferredSize - clamped) > 1e-9)
            {
                _preferredSize = clamped;
                RaiseChanged();
            }
        }
    }

    /// <summary>Current docking state (Docked, AutoHidden, or Floating).</summary>
    public DockPaneState State { get; internal set; } = DockPaneState.Docked;

    /// <summary>The <see cref="DockGroup"/> currently hosting this pane, or null when auto-hidden/detached.</summary>
    public DockGroup? Group { get; internal set; }

    /// <summary>The edge strip hosting this pane when <see cref="State"/> is <see cref="DockPaneState.AutoHidden"/>.</summary>
    public DockEdge? AutoHideEdge { get; internal set; }

    /// <summary>Arbitrary string metadata associated with this pane (AOT-safe).</summary>
    public IDictionary<string, string> Metadata => _metadata;

    /// <summary>Resolves the renderable AwAUI <see cref="Node"/> for this pane.</summary>
    public Node? ResolveContent() => _contentFactory is not null ? _contentFactory() : _content;

    /// <summary>Raised when any visual property of this pane changes.</summary>
    public event EventHandler? Changed;

    internal void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

    public override string ToString() => $"{Title} ({Id})";
}
