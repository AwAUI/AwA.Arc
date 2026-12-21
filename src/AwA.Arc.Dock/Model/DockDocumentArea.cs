using System;
using System.Collections.Generic;
using System.Linq;

namespace AwA.Arc.Dock;

/// <summary>
/// Persisted geometry and window chrome state for a document pane when a <see cref="DockDocumentArea"/>
/// is in <see cref="DockDocumentLayoutMode.Mdi"/> mode.
/// </summary>
public sealed class DockMdiWindowState
{
    public const double DefaultWidth = 480.0;
    public const double DefaultHeight = 320.0;
    public const double MinWidth = 220.0;
    public const double MinHeight = 140.0;

    public string PaneId { get; set; } = string.Empty;
    public double X { get; set; } = 16.0;
    public double Y { get; set; } = 16.0;
    public double Width { get; set; } = DefaultWidth;
    public double Height { get; set; } = DefaultHeight;
    public int ZOrder { get; set; } = 1;
    public bool IsMinimized { get; set; }
    public bool IsMaximized { get; set; }
}

/// <summary>
/// Dedicated document workspace region inside a <see cref="DockWorkspace"/>.
/// Holds its own root <see cref="DockNode"/> (splits and document <see cref="DockGroup"/>s),
/// remains present even when all document tabs are closed, and supports toggleable
/// <see cref="DockDocumentLayoutMode.Tabbed"/> vs <see cref="DockDocumentLayoutMode.Mdi"/> mode.
/// </summary>
public sealed class DockDocumentArea : DockNode
{
    private DockNode? _root;
    private DockDocumentLayoutMode _layoutMode = DockDocumentLayoutMode.Tabbed;
    private readonly Dictionary<string, DockMdiWindowState> _mdiStates = new(StringComparer.Ordinal);
    private int _nextMdiZOrder = 1;

    public DockDocumentArea() : base(ArcDockParts.NextId("dock-documents"))
    {
    }

    public DockDocumentArea(DockNode? root) : this()
    {
        Root = root;
    }

    /// <summary>Active document layout mode (<see cref="DockDocumentLayoutMode.Tabbed"/> or <see cref="DockDocumentLayoutMode.Mdi"/>).</summary>
    public DockDocumentLayoutMode LayoutMode
    {
        get => _layoutMode;
        set
        {
            if (_layoutMode == value)
            {
                return;
            }
            _layoutMode = value;
            if (value == DockDocumentLayoutMode.Mdi)
            {
                EnsureMdiStates();
            }
            NotifyWorkspaceChanged(DockLayoutChangeKind.Structure);
        }
    }

    /// <summary>MDI child window state keyed by <see cref="DockPane.Id"/>.</summary>
    public IReadOnlyDictionary<string, DockMdiWindowState> MdiWindowStates => _mdiStates;

    /// <summary>Root node (document <see cref="DockGroup"/> or <see cref="DockSplit"/>) inside this document area.</summary>
    public DockNode? Root
    {
        get => _root;
        set
        {
            if (ReferenceEquals(_root, value))
            {
                return;
            }
            if (value is not null)
            {
                ValidateChild(value);
                if (value is DockDocumentArea)
                {
                    throw new InvalidOperationException("A DockDocumentArea cannot contain another DockDocumentArea.");
                }
            }
            if (_root is not null && ReferenceEquals(_root.Parent, this))
            {
                _root.Parent = null;
            }
            _root = value;
            if (_root is not null)
            {
                _root.Parent = this;
                MarkDocumentGroups(_root);
            }
            NotifyWorkspaceChanged(DockLayoutChangeKind.Structure);
        }
    }

    public override IEnumerable<DockNode> ChildNodes
    {
        get
        {
            if (_root is not null)
            {
                yield return _root;
            }
        }
    }

    /// <summary>Enumerates all document panes currently hosted inside this document area.</summary>
    public IReadOnlyList<DockPane> GetDocumentPanes()
        => _root is null ? Array.Empty<DockPane>() : _root.AllPanes().ToList();

    /// <summary>Returns the existing MDI window state for <paramref name="paneId"/>, or <c>null</c>.</summary>
    public DockMdiWindowState? GetMdiState(string paneId)
        => !string.IsNullOrEmpty(paneId) && _mdiStates.TryGetValue(paneId, out var state) ? state : null;

    /// <summary>Gets or initializes MDI window state for <paramref name="pane"/>.</summary>
    public DockMdiWindowState GetOrCreateMdiState(DockPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (_mdiStates.TryGetValue(pane.Id, out var existing))
        {
            return existing;
        }
        int offsetIndex = _mdiStates.Count % 8;
        var created = new DockMdiWindowState
        {
            PaneId = pane.Id,
            X = 16.0 + offsetIndex * 28.0,
            Y = 16.0 + offsetIndex * 28.0,
            Width = DockMdiWindowState.DefaultWidth,
            Height = DockMdiWindowState.DefaultHeight,
            ZOrder = _nextMdiZOrder++,
        };
        _mdiStates[pane.Id] = created;
        return created;
    }

    /// <summary>Ensures every live document pane has an initialized MDI state and drops stale entries.</summary>
    public void EnsureMdiStates()
    {
        var panes = GetDocumentPanes();
        var liveIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < panes.Count; i++)
        {
            liveIds.Add(panes[i].Id);
            var st = GetOrCreateMdiState(panes[i]);
            if (st.ZOrder >= _nextMdiZOrder)
            {
                _nextMdiZOrder = st.ZOrder + 1;
            }
        }
        if (_mdiStates.Count > liveIds.Count)
        {
            var stale = _mdiStates.Keys.Where(id => !liveIds.Contains(id)).ToList();
            for (int i = 0; i < stale.Count; i++)
            {
                _mdiStates.Remove(stale[i]);
            }
        }
    }

    /// <summary>Updates position and size of an MDI child document window.</summary>
    public void SetMdiWindowBounds(string paneId, double x, double y, double width, double height, bool notify = true)
    {
        var pane = GetDocumentPanes().FirstOrDefault(p => string.Equals(p.Id, paneId, StringComparison.Ordinal));
        if (pane is null) return;
        var state = GetOrCreateMdiState(pane);
        state.X = double.IsFinite(x) ? Math.Max(0.0, x) : state.X;
        state.Y = double.IsFinite(y) ? Math.Max(0.0, y) : state.Y;
        state.Width = double.IsFinite(width) ? Math.Max(DockMdiWindowState.MinWidth, width) : state.Width;
        state.Height = double.IsFinite(height) ? Math.Max(DockMdiWindowState.MinHeight, height) : state.Height;
        if (notify)
        {
            NotifyWorkspaceChanged(DockLayoutChangeKind.Resize, pane);
        }
    }

    /// <summary>Raises the specified MDI child document window above siblings and activates it.</summary>
    public void BringMdiWindowToFront(string paneId)
    {
        var pane = GetDocumentPanes().FirstOrDefault(p => string.Equals(p.Id, paneId, StringComparison.Ordinal));
        if (pane is null) return;
        var state = GetOrCreateMdiState(pane);
        state.ZOrder = _nextMdiZOrder++;
        if (state.IsMinimized)
        {
            state.IsMinimized = false;
        }
        if (Workspace is { } ws)
        {
            ws.ActivatePane(pane);
        }
        else
        {
            pane.Group?.ActivatePane(pane);
        }
    }

    /// <summary>Minimizes an MDI child document window to the minimize bar.</summary>
    public void MinimizeMdiWindow(string paneId)
    {
        var pane = GetDocumentPanes().FirstOrDefault(p => string.Equals(p.Id, paneId, StringComparison.Ordinal));
        if (pane is null) return;
        var state = GetOrCreateMdiState(pane);
        state.IsMinimized = true;
        state.IsMaximized = false;
        NotifyWorkspaceChanged(DockLayoutChangeKind.Resize, pane);
    }

    /// <summary>Maximizes an MDI child document window to fill the MDI stage.</summary>
    public void MaximizeMdiWindow(string paneId)
    {
        var pane = GetDocumentPanes().FirstOrDefault(p => string.Equals(p.Id, paneId, StringComparison.Ordinal));
        if (pane is null) return;
        var state = GetOrCreateMdiState(pane);
        state.IsMinimized = false;
        state.IsMaximized = true;
        state.ZOrder = _nextMdiZOrder++;
        NotifyWorkspaceChanged(DockLayoutChangeKind.Maximize, pane);
    }

    /// <summary>Restores a minimized or maximized MDI child document window to its floating bounds.</summary>
    public void RestoreMdiWindow(string paneId)
    {
        var pane = GetDocumentPanes().FirstOrDefault(p => string.Equals(p.Id, paneId, StringComparison.Ordinal));
        if (pane is null) return;
        var state = GetOrCreateMdiState(pane);
        state.IsMinimized = false;
        state.IsMaximized = false;
        state.ZOrder = _nextMdiZOrder++;
        NotifyWorkspaceChanged(DockLayoutChangeKind.Restore, pane);
    }

    /// <summary>
    /// Arranges all document panes in a classic diagonal cascade inside the MDI stage.
    /// Automatically switches <see cref="LayoutMode"/> to <see cref="DockDocumentLayoutMode.Mdi"/>.
    /// </summary>
    public void Cascade(
        double areaWidth = 960.0,
        double areaHeight = 600.0,
        double stepX = 28.0,
        double stepY = 28.0)
    {
        _layoutMode = DockDocumentLayoutMode.Mdi;
        var panes = GetDocumentPanes();
        if (panes.Count == 0)
        {
            NotifyWorkspaceChanged(DockLayoutChangeKind.Structure);
            return;
        }

        double safeW = Math.Max(DockMdiWindowState.MinWidth + 32.0, double.IsFinite(areaWidth) ? areaWidth : 960.0);
        double safeH = Math.Max(DockMdiWindowState.MinHeight + 32.0, double.IsFinite(areaHeight) ? areaHeight : 600.0);
        double winW = Math.Max(DockMdiWindowState.MinWidth, Math.Min(safeW * 0.68, safeW - 24.0));
        double winH = Math.Max(DockMdiWindowState.MinHeight, Math.Min(safeH * 0.68, safeH - 24.0));
        double maxOffsetX = Math.Max(0.0, safeW - winW - 8.0);
        double maxOffsetY = Math.Max(0.0, safeH - winH - 8.0);

        for (int i = 0; i < panes.Count; i++)
        {
            var st = GetOrCreateMdiState(panes[i]);
            double x = 12.0 + (stepX * i);
            double y = 12.0 + (stepY * i);
            if (maxOffsetX > 0.0) x = 12.0 + ((stepX * i) % Math.Max(stepX, maxOffsetX));
            if (maxOffsetY > 0.0) y = 12.0 + ((stepY * i) % Math.Max(stepY, maxOffsetY));
            st.X = Math.Clamp(x, 0.0, maxOffsetX);
            st.Y = Math.Clamp(y, 0.0, maxOffsetY);
            st.Width = winW;
            st.Height = winH;
            st.IsMinimized = false;
            st.IsMaximized = false;
            st.ZOrder = _nextMdiZOrder++;
        }

        NotifyWorkspaceChanged(DockLayoutChangeKind.Resize);
    }

    /// <summary>
    /// Tiles all document panes horizontally (stacked top-to-bottom bands spanning full width).
    /// Automatically switches <see cref="LayoutMode"/> to <see cref="DockDocumentLayoutMode.Mdi"/>.
    /// </summary>
    public void TileHorizontal(double areaWidth = 960.0, double areaHeight = 600.0)
    {
        _layoutMode = DockDocumentLayoutMode.Mdi;
        var panes = GetDocumentPanes();
        if (panes.Count == 0)
        {
            NotifyWorkspaceChanged(DockLayoutChangeKind.Structure);
            return;
        }

        double safeW = Math.Max(DockMdiWindowState.MinWidth, double.IsFinite(areaWidth) ? areaWidth : 960.0);
        double safeH = Math.Max(DockMdiWindowState.MinHeight, double.IsFinite(areaHeight) ? areaHeight : 600.0);
        double bandH = Math.Max(DockMdiWindowState.MinHeight, safeH / panes.Count);

        for (int i = 0; i < panes.Count; i++)
        {
            var st = GetOrCreateMdiState(panes[i]);
            st.X = 0.0;
            st.Y = i * bandH;
            st.Width = safeW;
            st.Height = i == panes.Count - 1 ? Math.Max(DockMdiWindowState.MinHeight, safeH - st.Y) : bandH;
            st.IsMinimized = false;
            st.IsMaximized = false;
            st.ZOrder = _nextMdiZOrder++;
        }

        NotifyWorkspaceChanged(DockLayoutChangeKind.Resize);
    }

    /// <summary>
    /// Tiles all document panes vertically (side-by-side columns spanning full height).
    /// Automatically switches <see cref="LayoutMode"/> to <see cref="DockDocumentLayoutMode.Mdi"/>.
    /// </summary>
    public void TileVertical(double areaWidth = 960.0, double areaHeight = 600.0)
    {
        _layoutMode = DockDocumentLayoutMode.Mdi;
        var panes = GetDocumentPanes();
        if (panes.Count == 0)
        {
            NotifyWorkspaceChanged(DockLayoutChangeKind.Structure);
            return;
        }

        double safeW = Math.Max(DockMdiWindowState.MinWidth, double.IsFinite(areaWidth) ? areaWidth : 960.0);
        double safeH = Math.Max(DockMdiWindowState.MinHeight, double.IsFinite(areaHeight) ? areaHeight : 600.0);
        double colW = Math.Max(DockMdiWindowState.MinWidth, safeW / panes.Count);

        for (int i = 0; i < panes.Count; i++)
        {
            var st = GetOrCreateMdiState(panes[i]);
            st.X = i * colW;
            st.Y = 0.0;
            st.Width = i == panes.Count - 1 ? Math.Max(DockMdiWindowState.MinWidth, safeW - st.X) : colW;
            st.Height = safeH;
            st.IsMinimized = false;
            st.IsMaximized = false;
            st.ZOrder = _nextMdiZOrder++;
        }

        NotifyWorkspaceChanged(DockLayoutChangeKind.Resize);
    }

    /// <summary>Finds the first <see cref="DockGroup"/> inside this document area, or null when empty.</summary>
    public DockGroup? FindFirstGroup()
    {
        if (_root is null)
        {
            return null;
        }
        foreach (var node in _root.SelfAndDescendants())
        {
            if (node is DockGroup g)
            {
                return g;
            }
        }
        return null;
    }

    /// <summary>Adds a document pane to the first document group, creating one if necessary.</summary>
    public DockGroup AddDocument(DockPane pane, bool activate = true)
    {
        ArgumentNullException.ThrowIfNull(pane);
        var group = FindFirstGroup();
        if (group is null)
        {
            group = new DockGroup(DockGroupKind.Document);
            Root = group;
        }
        group.AddPane(pane, activate);
        if (_layoutMode == DockDocumentLayoutMode.Mdi)
        {
            GetOrCreateMdiState(pane);
        }
        return group;
    }

    internal void SetRootInternal(DockNode? value)
    {
        if (_root is not null && ReferenceEquals(_root.Parent, this))
        {
            _root.Parent = null;
        }
        _root = value;
        if (_root is not null)
        {
            _root.Parent = this;
            MarkDocumentGroups(_root);
        }
    }

    internal void SetMdiLayoutInternal(DockDocumentLayoutMode mode, IReadOnlyList<DockMdiWindowState>? windows)
    {
        _layoutMode = mode;
        _mdiStates.Clear();
        _nextMdiZOrder = 1;
        if (windows is not null)
        {
            for (int i = 0; i < windows.Count; i++)
            {
                var w = windows[i];
                if (string.IsNullOrWhiteSpace(w.PaneId)) continue;
                _mdiStates[w.PaneId] = new DockMdiWindowState
                {
                    PaneId = w.PaneId,
                    X = double.IsFinite(w.X) ? Math.Max(0.0, w.X) : 16.0,
                    Y = double.IsFinite(w.Y) ? Math.Max(0.0, w.Y) : 16.0,
                    Width = double.IsFinite(w.Width) ? Math.Max(DockMdiWindowState.MinWidth, w.Width) : DockMdiWindowState.DefaultWidth,
                    Height = double.IsFinite(w.Height) ? Math.Max(DockMdiWindowState.MinHeight, w.Height) : DockMdiWindowState.DefaultHeight,
                    ZOrder = Math.Max(1, w.ZOrder),
                    IsMinimized = w.IsMinimized,
                    IsMaximized = w.IsMaximized,
                };
                if (w.ZOrder >= _nextMdiZOrder)
                {
                    _nextMdiZOrder = w.ZOrder + 1;
                }
            }
        }
    }

    private static void MarkDocumentGroups(DockNode node)
    {
        foreach (var desc in node.SelfAndDescendants())
        {
            if (desc is DockGroup g)
            {
                g.Kind = DockGroupKind.Document;
            }
        }
    }
}
