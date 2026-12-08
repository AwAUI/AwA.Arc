using System;
using System.Collections.Generic;

namespace AwA.Arc.Dock;

/// <summary>
/// Dedicated document workspace region inside a <see cref="DockWorkspace"/>.
/// Holds its own root <see cref="DockNode"/> (splits and document <see cref="DockGroup"/>s)
/// and remains present even when all document tabs are closed.
/// </summary>
public sealed class DockDocumentArea : DockNode
{
    private DockNode? _root;

    public DockDocumentArea() : base(ArcDockParts.NextId("dock-documents"))
    {
    }

    public DockDocumentArea(DockNode? root) : this()
    {
        Root = root;
    }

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
