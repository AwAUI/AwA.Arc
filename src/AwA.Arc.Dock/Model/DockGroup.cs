using System;
using System.Collections.Generic;

namespace AwA.Arc.Dock;

/// <summary>
/// A tabbed group of <see cref="DockPane"/> items with one active pane displayed at a time.
/// </summary>
public sealed class DockGroup : DockNode
{
    private readonly List<DockPane> _panes = new();
    private string? _activePaneId;
    private DockGroupKind _kind = DockGroupKind.Tool;

    public DockGroup() : base(ArcDockParts.NextId("dock-group"))
    {
    }

    public DockGroup(DockGroupKind kind, params DockPane[] panes) : this()
    {
        _kind = kind;
        for (int i = 0; i < panes.Length; i++)
        {
            AddPane(panes[i], activate: i == 0);
        }
    }

    public DockGroup(params DockPane[] panes) : this(DockGroupKind.Tool, panes)
    {
    }

    /// <summary>Panes currently in this group, in tab order.</summary>
    public IReadOnlyList<DockPane> Panes => _panes;

    /// <summary>Role of this group (<see cref="DockGroupKind.Tool"/> or <see cref="DockGroupKind.Document"/>).</summary>
    public DockGroupKind Kind
    {
        get => _kind;
        set
        {
            if (_kind != value)
            {
                _kind = value;
                NotifyWorkspaceChanged(DockLayoutChangeKind.Structure);
            }
        }
    }

    /// <summary>True when this group is a document group or lives inside a <see cref="DockDocumentArea"/>.</summary>
    public bool IsDocumentGroup => _kind == DockGroupKind.Document || IsInDocumentArea;

    /// <summary>True when this group has no panes.</summary>
    public bool IsEmpty => _panes.Count == 0;

    /// <summary>Id of the active pane in this group, or null when empty.</summary>
    public string? ActivePaneId
    {
        get
        {
            EnsureValidActivePane();
            return _activePaneId;
        }
        set
        {
            if (value is null)
            {
                _activePaneId = _panes.Count > 0 ? _panes[0].Id : null;
                return;
            }
            ActivatePane(value);
        }
    }

    /// <summary>The active <see cref="DockPane"/> in this group, or null when empty.</summary>
    public DockPane? ActivePane
    {
        get
        {
            EnsureValidActivePane();
            return _activePaneId is null ? null : FindPane(_activePaneId);
        }
        set
        {
            if (value is null)
            {
                _activePaneId = _panes.Count > 0 ? _panes[0].Id : null;
                return;
            }
            ActivatePane(value);
        }
    }

    public override IEnumerable<DockNode> ChildNodes => Array.Empty<DockNode>();

    /// <summary>Adds <paramref name="pane"/> at the end of this group.</summary>
    public void AddPane(DockPane pane, bool activate = true)
        => InsertPane(_panes.Count, pane, activate);

    /// <summary>Inserts <paramref name="pane"/> at <paramref name="index"/> in this group.</summary>
    public void InsertPane(int index, DockPane pane, bool activate = true)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (pane.Group is not null && !ReferenceEquals(pane.Group, this))
        {
            pane.Group.RemovePaneInternal(pane);
        }
        if (ReferenceEquals(pane.Group, this))
        {
            int existingIdx = _panes.IndexOf(pane);
            if (existingIdx >= 0)
            {
                int clamped = Math.Clamp(index, 0, _panes.Count - 1);
                if (existingIdx != clamped)
                {
                    ReorderPane(existingIdx, clamped);
                }
                if (activate)
                {
                    ActivatePane(pane);
                }
                return;
            }
        }

        int insertAt = Math.Clamp(index, 0, _panes.Count);
        _panes.Insert(insertAt, pane);
        pane.Group = this;
        pane.AutoHideEdge = null;
        pane.IsPinned = true;
        pane.State = Float is not null ? DockPaneState.Floating : DockPaneState.Docked;

        if (activate || _activePaneId is null)
        {
            _activePaneId = pane.Id;
        }
        NotifyWorkspaceChanged(DockLayoutChangeKind.Open, pane);
    }

    /// <summary>Removes <paramref name="pane"/> from this group.</summary>
    public bool RemovePane(DockPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (!RemovePaneInternal(pane))
        {
            return false;
        }
        NotifyWorkspaceChanged(DockLayoutChangeKind.Close, pane);
        return true;
    }

    /// <summary>Removes the pane with <paramref name="paneId"/> from this group.</summary>
    public bool RemovePane(string paneId)
    {
        var pane = FindPane(paneId);
        return pane is not null && RemovePane(pane);
    }

    internal bool RemovePaneInternal(DockPane pane)
    {
        int idx = _panes.IndexOf(pane);
        if (idx < 0)
        {
            return false;
        }
        _panes.RemoveAt(idx);
        if (ReferenceEquals(pane.Group, this))
        {
            pane.Group = null;
        }
        if (string.Equals(_activePaneId, pane.Id, StringComparison.Ordinal))
        {
            if (_panes.Count > 0)
            {
                int nextIdx = Math.Clamp(idx, 0, _panes.Count - 1);
                _activePaneId = _panes[nextIdx].Id;
            }
            else
            {
                _activePaneId = null;
            }
        }
        return true;
    }

    /// <summary>Reorders a tab from <paramref name="fromIndex"/> to <paramref name="toIndex"/>.</summary>
    public bool ReorderPane(int fromIndex, int toIndex)
    {
        if (fromIndex < 0 || fromIndex >= _panes.Count || toIndex < 0 || toIndex >= _panes.Count || fromIndex == toIndex)
        {
            return false;
        }
        var pane = _panes[fromIndex];
        _panes.RemoveAt(fromIndex);
        _panes.Insert(toIndex, pane);
        NotifyWorkspaceChanged(DockLayoutChangeKind.Reorder, pane);
        return true;
    }

    /// <summary>Reorders the pane with <paramref name="paneId"/> to <paramref name="toIndex"/>.</summary>
    public bool ReorderPane(string paneId, int toIndex)
    {
        int from = IndexOf(paneId);
        return from >= 0 && ReorderPane(from, toIndex);
    }

    /// <summary>Activates the pane with <paramref name="paneId"/> inside this group.</summary>
    public bool ActivatePane(string paneId)
    {
        var pane = FindPane(paneId);
        return pane is not null && ActivatePane(pane);
    }

    /// <summary>Activates <paramref name="pane"/> inside this group.</summary>
    public bool ActivatePane(DockPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (!_panes.Contains(pane))
        {
            return false;
        }
        if (string.Equals(_activePaneId, pane.Id, StringComparison.Ordinal))
        {
            return true;
        }
        _activePaneId = pane.Id;
        NotifyWorkspaceChanged(DockLayoutChangeKind.Activate, pane);
        return true;
    }

    /// <summary>Finds a pane in this group by <paramref name="paneId"/>, or null.</summary>
    public DockPane? FindPane(string paneId)
    {
        for (int i = 0; i < _panes.Count; i++)
        {
            if (string.Equals(_panes[i].Id, paneId, StringComparison.Ordinal))
            {
                return _panes[i];
            }
        }
        return null;
    }

    /// <summary>Returns the tab index of <paramref name="pane"/> or -1.</summary>
    public int IndexOf(DockPane pane) => _panes.IndexOf(pane);

    /// <summary>Returns the tab index of the pane with <paramref name="paneId"/> or -1.</summary>
    public int IndexOf(string paneId)
    {
        for (int i = 0; i < _panes.Count; i++)
        {
            if (string.Equals(_panes[i].Id, paneId, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    internal void SyncPaneStates()
    {
        var state = Float is not null ? DockPaneState.Floating : DockPaneState.Docked;
        for (int i = 0; i < _panes.Count; i++)
        {
            _panes[i].Group = this;
            _panes[i].State = state;
            _panes[i].IsPinned = true;
            _panes[i].AutoHideEdge = null;
        }
        EnsureValidActivePane();
    }

    internal void ClearPanesInternal()
    {
        for (int i = 0; i < _panes.Count; i++)
        {
            if (ReferenceEquals(_panes[i].Group, this))
            {
                _panes[i].Group = null;
            }
        }
        _panes.Clear();
        _activePaneId = null;
    }

    private void EnsureValidActivePane()
    {
        if (_panes.Count == 0)
        {
            _activePaneId = null;
            return;
        }
        if (_activePaneId is not null && FindPane(_activePaneId) is not null)
        {
            return;
        }
        _activePaneId = _panes[0].Id;
    }
}
