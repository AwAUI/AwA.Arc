using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AwA.Arc.Dock;

/// <summary>
/// Captures, serializes, and validates <see cref="DockWorkspace"/> layouts using source-generated
/// <see cref="DockJsonContext"/> with zero reflection.
/// </summary>
public static class DockLayoutSerializer
{
    public const string CurrentFormat = "awa-arc-dock";
    public const int CurrentSchemaVersion = 1;

    private static readonly DockEdge[] s_edges = [DockEdge.Left, DockEdge.Right, DockEdge.Top, DockEdge.Bottom];

    /// <summary>Captures an immutable-ready <see cref="DockLayoutSnapshot"/> of <paramref name="workspace"/>.</summary>
    public static DockLayoutSnapshot Capture(DockWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        var snapshot = new DockLayoutSnapshot
        {
            Format = CurrentFormat,
            SchemaVersion = CurrentSchemaVersion,
            ActivePaneId = workspace.ActivePaneId,
            MaximizedPaneId = workspace.MaximizedPaneId,
            MaximizedGroupId = workspace.MaximizedGroupId,
            Root = CaptureNode(workspace.Root),
        };

        for (int e = 0; e < s_edges.Length; e++)
        {
            var entries = workspace.GetAutoHideEntries(s_edges[e]);
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                snapshot.AutoHide.Add(new DockAutoHideSnapshot
                {
                    PaneId = entry.Pane.Id,
                    Edge = entry.Edge,
                    Extent = Round(entry.Extent),
                    PreviousGroupId = entry.PreviousGroupId,
                    PreviousTabIndex = entry.PreviousTabIndex,
                });
            }
        }

        for (int i = 0; i < workspace.Floats.Count; i++)
        {
            var fl = workspace.Floats[i];
            snapshot.Floats.Add(new DockFloatSnapshot
            {
                Id = fl.Id,
                Title = string.IsNullOrEmpty(fl.ExplicitTitle) ? null : fl.ExplicitTitle,
                X = Round(fl.X),
                Y = Round(fl.Y),
                Width = Round(fl.Width),
                Height = Round(fl.Height),
                ZOrder = fl.ZOrder,
                IsMaximized = fl.IsMaximized,
                Mode = fl.Mode,
                Root = CaptureNode(fl.Root),
            });
        }

        for (int i = 0; i < workspace.ActivationHistory.Count; i++)
        {
            snapshot.ActivationHistory.Add(workspace.ActivationHistory[i]);
        }

        return snapshot;
    }

    /// <summary>Serializes <paramref name="workspace"/> to indented JSON using <see cref="DockJsonContext"/>.</summary>
    public static string Serialize(DockWorkspace workspace)
    {
        var snapshot = Capture(workspace);
        return SerializeSnapshot(snapshot);
    }

    /// <summary>Serializes an existing <see cref="DockLayoutSnapshot"/> to JSON using <see cref="DockJsonContext"/>.</summary>
    public static string SerializeSnapshot(DockLayoutSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return JsonSerializer.Serialize(snapshot, DockJsonContext.Default.DockLayoutSnapshot);
    }

    /// <summary>
    /// Deserializes and validates a layout JSON string. Returns <c>false</c> with a diagnostic <paramref name="error"/>
    /// if the payload is malformed, uses an unsupported format or schema version, or violates tree invariants.
    /// </summary>
    public static bool TryDeserialize(string json, out DockLayoutSnapshot? snapshot, out string? error)
    {
        snapshot = null;
        error = null;

        if (string.IsNullOrWhiteSpace(json))
        {
            error = "Dock layout JSON is empty.";
            return false;
        }

        DockLayoutSnapshot? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize(json, DockJsonContext.Default.DockLayoutSnapshot);
        }
        catch (JsonException ex)
        {
            error = "Invalid dock layout JSON: " + ex.Message;
            return false;
        }

        if (parsed is null)
        {
            error = "Dock layout JSON deserialized to null.";
            return false;
        }

        if (!string.Equals(parsed.Format, CurrentFormat, StringComparison.Ordinal))
        {
            error = $"Unsupported dock layout format '{parsed.Format}'. Expected '{CurrentFormat}'.";
            return false;
        }

        if (parsed.SchemaVersion < 1 || parsed.SchemaVersion > CurrentSchemaVersion)
        {
            error = $"Unsupported dock layout schema version {parsed.SchemaVersion}. Supported version: 1..{CurrentSchemaVersion}.";
            return false;
        }

        if (!ValidateNode(parsed.Root, allowDocumentArea: true, out int docCount, out error))
        {
            return false;
        }
        if (docCount > 1)
        {
            error = "Dock layout contains more than one document area.";
            return false;
        }

        if (parsed.Floats is not null)
        {
            for (int i = 0; i < parsed.Floats.Count; i++)
            {
                if (!ValidateNode(parsed.Floats[i].Root, allowDocumentArea: false, out _, out error))
                {
                    return false;
                }
            }
        }

        snapshot = parsed;
        return true;
    }

    /// <summary>Deserializes and validates a layout JSON string, throwing <see cref="FormatException"/> on failure.</summary>
    public static DockLayoutSnapshot Deserialize(string json)
    {
        if (!TryDeserialize(json, out var snapshot, out var error) || snapshot is null)
        {
            throw new FormatException(error ?? "Invalid dock layout JSON.");
        }
        return snapshot;
    }

    private static DockNodeSnapshot? CaptureNode(DockNode? node)
    {
        switch (node)
        {
            case null:
                return null;

            case DockSplit split:
            {
                var children = new List<DockNodeSnapshot>(split.Children.Count);
                for (int i = 0; i < split.Children.Count; i++)
                {
                    if (CaptureNode(split.Children[i]) is { } childSnap)
                    {
                        children.Add(childSnap);
                    }
                }
                return new DockNodeSnapshot
                {
                    Kind = "split",
                    Id = split.Id,
                    Weight = Round(split.Weight),
                    MinSize = Round(split.MinSize),
                    Orientation = split.Orientation,
                    Children = children,
                };
            }

            case DockGroup group:
            {
                var paneIds = new List<string>(group.Panes.Count);
                for (int i = 0; i < group.Panes.Count; i++)
                {
                    paneIds.Add(group.Panes[i].Id);
                }
                return new DockNodeSnapshot
                {
                    Kind = "group",
                    Id = group.Id,
                    Weight = Round(group.Weight),
                    MinSize = Round(group.MinSize),
                    GroupKind = group.Kind,
                    PaneIds = paneIds,
                    ActivePaneId = group.ActivePaneId,
                };
            }

            case DockDocumentArea area:
            {
                List<DockMdiWindowSnapshot>? mdiList = null;
                if (area.MdiWindowStates.Count > 0)
                {
                    mdiList = new List<DockMdiWindowSnapshot>(area.MdiWindowStates.Count);
                    foreach (var kv in area.MdiWindowStates)
                    {
                        var st = kv.Value;
                        mdiList.Add(new DockMdiWindowSnapshot
                        {
                            PaneId = st.PaneId,
                            X = Round(st.X),
                            Y = Round(st.Y),
                            Width = Round(st.Width),
                            Height = Round(st.Height),
                            ZOrder = st.ZOrder,
                            IsMinimized = st.IsMinimized,
                            IsMaximized = st.IsMaximized,
                        });
                    }
                }
                return new DockNodeSnapshot
                {
                    Kind = "documents",
                    Id = area.Id,
                    Weight = Round(area.Weight),
                    MinSize = Round(area.MinSize),
                    DocumentRoot = CaptureNode(area.Root),
                    DocumentLayoutMode = area.LayoutMode,
                    MdiWindows = mdiList,
                };
            }

            default:
                return null;
        }
    }

    private static bool ValidateNode(DockNodeSnapshot? node, bool allowDocumentArea, out int documentAreaCount, out string? error)
    {
        documentAreaCount = 0;
        error = null;
        if (node is null)
        {
            return true;
        }

        switch (node.Kind)
        {
            case "split":
                if (node.Orientation is null)
                {
                    error = "Split node is missing orientation.";
                    return false;
                }
                if (node.Children is not null)
                {
                    for (int i = 0; i < node.Children.Count; i++)
                    {
                        if (!ValidateNode(node.Children[i], allowDocumentArea, out int childDocs, out error))
                        {
                            return false;
                        }
                        documentAreaCount += childDocs;
                    }
                }
                return true;

            case "group":
                return true;

            case "documents":
                if (!allowDocumentArea)
                {
                    error = "Document area is not allowed inside a nested document area or floating container.";
                    return false;
                }
                documentAreaCount = 1;
                return ValidateNode(node.DocumentRoot, allowDocumentArea: false, out _, out error);

            default:
                error = $"Unknown dock node kind '{node.Kind}'.";
                return false;
        }
    }

    private static double Round(double value)
        => double.IsFinite(value) ? Math.Round(value, 4) : 0.0;
}
