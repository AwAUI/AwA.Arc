using System;
using System.Collections.Generic;

namespace AwA.Arc.Dock;

/// <summary>
/// Restores serialized <see cref="DockLayoutSnapshot"/> or JSON payloads into a live <see cref="DockWorkspace"/>
/// by matching pane IDs against existing panes or a caller-supplied pane factory.
/// </summary>
public static class DockLayoutLoader
{
    /// <summary>
    /// Deserializes <paramref name="json"/> and restores it into <paramref name="workspace"/>.
    /// </summary>
    public static bool TryLoad(
        DockWorkspace workspace,
        string json,
        out string? error,
        Func<string, DockPane?>? paneFactory = null,
        IReadOnlyDictionary<string, DockPane>? existingPanes = null)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        if (!DockLayoutSerializer.TryDeserialize(json, out var snapshot, out error) || snapshot is null)
        {
            return false;
        }
        return Restore(workspace, snapshot, paneFactory, existingPanes);
    }

    /// <summary>
    /// Deserializes <paramref name="json"/> and restores it into <paramref name="workspace"/>.
    /// </summary>
    public static bool TryLoad(
        DockWorkspace workspace,
        string json,
        Func<string, DockPane?>? paneFactory = null,
        IReadOnlyDictionary<string, DockPane>? existingPanes = null)
        => TryLoad(workspace, json, out _, paneFactory, existingPanes);

    /// <summary>
    /// Restores <paramref name="snapshot"/> into <paramref name="workspace"/> using existing panes and/or
    /// <paramref name="paneFactory"/>. Unknown or duplicate pane IDs are skipped gracefully, and the tree
    /// is normalized after restoration.
    /// </summary>
    public static bool Restore(
        DockWorkspace workspace,
        DockLayoutSnapshot snapshot,
        Func<string, DockPane?>? paneFactory = null,
        IReadOnlyDictionary<string, DockPane>? existingPanes = null)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(snapshot);

        var pool = new Dictionary<string, DockPane>(StringComparer.Ordinal);
        foreach (var live in workspace.AllPanes())
        {
            pool.TryAdd(live.Id, live);
        }
        if (existingPanes is not null)
        {
            foreach (var kv in existingPanes)
            {
                if (kv.Value is not null)
                {
                    pool[kv.Key] = kv.Value;
                }
            }
        }

        var used = new HashSet<string>(StringComparer.Ordinal);

        DockPane? ResolvePane(string? id)
        {
            if (string.IsNullOrWhiteSpace(id) || !used.Add(id))
            {
                return null;
            }
            if (pool.TryGetValue(id, out var existing))
            {
                return existing;
            }
            var created = paneFactory?.Invoke(id);
            if (created is null)
            {
                used.Remove(id);
                return null;
            }
            if (!string.Equals(created.Id, id, StringComparison.Ordinal))
            {
                created.Id = id;
            }
            return created;
        }

        using (workspace.BeginBatch())
        {
            workspace.ClearInternal();

            var root = BuildNode(snapshot.Root, ResolvePane);
            workspace.SetRootInternal(root);

            if (snapshot.AutoHide is not null)
            {
                for (int i = 0; i < snapshot.AutoHide.Count; i++)
                {
                    var ah = snapshot.AutoHide[i];
                    if (ResolvePane(ah.PaneId) is { } pane)
                    {
                        var entry = new DockAutoHideEntry(
                            pane,
                            ah.Edge,
                            ah.Extent,
                            ah.PreviousGroupId,
                            ah.PreviousTabIndex);
                        workspace.AddAutoHideEntryInternal(entry);
                    }
                }
            }

            if (snapshot.Floats is not null)
            {
                for (int i = 0; i < snapshot.Floats.Count; i++)
                {
                    var flSnap = snapshot.Floats[i];
                    var floatRoot = BuildNode(flSnap.Root, ResolvePane);
                    if (floatRoot is null || floatRoot is DockDocumentArea)
                    {
                        continue;
                    }
                    var fl = new DockFloat(floatRoot, flSnap.X, flSnap.Y, flSnap.Width, flSnap.Height, flSnap.Title)
                    {
                        ZOrder = flSnap.ZOrder,
                        IsMaximized = flSnap.IsMaximized,
                        Mode = flSnap.Mode,
                    };
                    if (!string.IsNullOrWhiteSpace(flSnap.Id))
                    {
                        fl.Id = flSnap.Id;
                    }
                    workspace.AddFloatInternal(fl);
                }
            }

            workspace.NormalizeInternal();
            workspace.RestoreMetaInternal(
                snapshot.ActivePaneId,
                snapshot.MaximizedPaneId,
                snapshot.MaximizedGroupId,
                snapshot.ActivationHistory);
            workspace.NotifyNodeMutation(DockLayoutChangeKind.Load);
        }

        return true;
    }

    private static DockNode? BuildNode(DockNodeSnapshot? snap, Func<string?, DockPane?> resolvePane)
    {
        if (snap is null)
        {
            return null;
        }

        switch (snap.Kind)
        {
            case "split":
            {
                var split = new DockSplit
                {
                    Orientation = snap.Orientation ?? DockOrientation.Horizontal,
                    Weight = snap.Weight > 0 ? snap.Weight : 1.0,
                    MinSize = snap.MinSize >= 0 ? snap.MinSize : DockNode.DefaultMinSize,
                };
                if (!string.IsNullOrWhiteSpace(snap.Id))
                {
                    split.Id = snap.Id;
                }
                if (snap.Children is not null)
                {
                    for (int i = 0; i < snap.Children.Count; i++)
                    {
                        if (BuildNode(snap.Children[i], resolvePane) is { } child)
                        {
                            split.InsertChildInternal(split.Children.Count, child);
                        }
                    }
                }
                return split;
            }

            case "group":
            {
                var group = new DockGroup
                {
                    Kind = snap.GroupKind ?? DockGroupKind.Tool,
                    Weight = snap.Weight > 0 ? snap.Weight : 1.0,
                    MinSize = snap.MinSize >= 0 ? snap.MinSize : DockNode.DefaultMinSize,
                };
                if (!string.IsNullOrWhiteSpace(snap.Id))
                {
                    group.Id = snap.Id;
                }
                if (snap.PaneIds is not null)
                {
                    for (int i = 0; i < snap.PaneIds.Count; i++)
                    {
                        if (resolvePane(snap.PaneIds[i]) is { } pane)
                        {
                            group.AddPane(pane, activate: false);
                        }
                    }
                }
                if (!string.IsNullOrWhiteSpace(snap.ActivePaneId))
                {
                    group.ActivatePane(snap.ActivePaneId);
                }
                else if (group.Panes.Count > 0)
                {
                    group.ActivatePane(group.Panes[0]);
                }
                return group;
            }

            case "documents":
            {
                var area = new DockDocumentArea
                {
                    Weight = snap.Weight > 0 ? snap.Weight : 1.0,
                    MinSize = snap.MinSize >= 0 ? snap.MinSize : DockNode.DefaultMinSize,
                };
                if (!string.IsNullOrWhiteSpace(snap.Id))
                {
                    area.Id = snap.Id;
                }
                var inner = BuildNode(snap.DocumentRoot, resolvePane);
                if (inner is not null && inner is not DockDocumentArea)
                {
                    area.SetRootInternal(inner);
                }
                List<DockMdiWindowState>? mdiStates = null;
                if (snap.MdiWindows is { Count: > 0 })
                {
                    mdiStates = new List<DockMdiWindowState>(snap.MdiWindows.Count);
                    for (int i = 0; i < snap.MdiWindows.Count; i++)
                    {
                        var m = snap.MdiWindows[i];
                        mdiStates.Add(new DockMdiWindowState
                        {
                            PaneId = m.PaneId,
                            X = m.X,
                            Y = m.Y,
                            Width = m.Width,
                            Height = m.Height,
                            ZOrder = m.ZOrder,
                            IsMinimized = m.IsMinimized,
                            IsMaximized = m.IsMaximized,
                        });
                    }
                }
                area.SetMdiLayoutInternal(snap.DocumentLayoutMode ?? DockDocumentLayoutMode.Tabbed, mdiStates);
                return area;
            }

            default:
                return null;
        }
    }
}
