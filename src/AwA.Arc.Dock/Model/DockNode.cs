using System;
using System.Collections.Generic;

namespace AwA.Arc.Dock;

/// <summary>
/// Abstract base class for nodes in a dock layout tree: <see cref="DockSplit"/>,
/// <see cref="DockGroup"/>, or <see cref="DockDocumentArea"/>.
/// </summary>
public abstract class DockNode
{
    /// <summary>Default minimum extent in logical pixels along a parent split axis.</summary>
    public const double DefaultMinSize = 120.0;

    private string _id;
    private double _weight = 1.0;
    private double _minSize = DefaultMinSize;

    protected DockNode(string? id = null)
    {
        _id = string.IsNullOrWhiteSpace(id) ? ArcDockParts.NextId("dock-node") : id;
    }

    /// <summary>Stable identifier for this node.</summary>
    public string Id
    {
        get => _id;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Dock node Id cannot be null or whitespace.", nameof(value));
            }
            _id = value;
        }
    }

    /// <summary>Proportional weight/share of this node relative to siblings inside a <see cref="DockSplit"/>.</summary>
    public double Weight
    {
        get => _weight;
        set
        {
            double clamped = double.IsFinite(value) && value > 0 ? value : 0.01;
            if (Math.Abs(_weight - clamped) > 1e-9)
            {
                _weight = clamped;
                SizeChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>Alias for <see cref="Weight"/> representing this node's proportional share.</summary>
    public double Size
    {
        get => Weight;
        set => Weight = value;
    }

    /// <summary>Minimum extent in logical pixels along the parent split direction.</summary>
    public double MinSize
    {
        get => _minSize;
        set
        {
            double clamped = double.IsFinite(value) && value >= 0 ? value : DefaultMinSize;
            if (Math.Abs(_minSize - clamped) > 1e-9)
            {
                _minSize = clamped;
                SizeChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>Parent <see cref="DockSplit"/> or <see cref="DockDocumentArea"/>, or null if this node is a root.</summary>
    public DockNode? Parent { get; internal set; }

    /// <summary>The <see cref="DockWorkspace"/> owning this node's tree, or null if detached.</summary>
    public DockWorkspace? Workspace => RootOwner switch
    {
        DockWorkspace ws => ws,
        DockFloat fl => fl.Workspace,
        _ => null,
    };

    /// <summary>The <see cref="DockFloat"/> holding this node's tree, or null if in the main tree or detached.</summary>
    public DockFloat? Float => RootOwner as DockFloat;

    /// <summary>True when this node is a <see cref="DockDocumentArea"/> or nested inside one.</summary>
    public bool IsInDocumentArea
    {
        get
        {
            for (var n = this; n is not null; n = n.Parent)
            {
                if (n is DockDocumentArea)
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>The topmost ancestor of this node.</summary>
    internal DockNode Top
    {
        get
        {
            var n = this;
            while (n.Parent is { } p)
            {
                n = p;
            }
            return n;
        }
    }

    /// <summary>Set on root nodes: the <see cref="DockWorkspace"/> or <see cref="DockFloat"/> that owns the root.</summary>
    internal object? Owner { get; set; }

    internal object? RootOwner => Top.Owner;

    /// <summary>Direct child nodes of this node.</summary>
    public abstract IEnumerable<DockNode> ChildNodes { get; }

    /// <summary>Enumerates this node followed by all descendants in depth-first pre-order.</summary>
    public IEnumerable<DockNode> SelfAndDescendants()
    {
        yield return this;
        foreach (var child in ChildNodes)
        {
            foreach (var desc in child.SelfAndDescendants())
            {
                yield return desc;
            }
        }
    }

    /// <summary>Enumerates every <see cref="DockPane"/> in this subtree in tree order.</summary>
    public IEnumerable<DockPane> AllPanes()
    {
        foreach (var node in SelfAndDescendants())
        {
            if (node is DockGroup group)
            {
                var panes = group.Panes;
                for (int i = 0; i < panes.Count; i++)
                {
                    yield return panes[i];
                }
            }
        }
    }

    /// <summary>Raised when <see cref="Weight"/> or <see cref="MinSize"/> changes.</summary>
    public event EventHandler? SizeChanged;

    internal void ValidateChild(DockNode child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (child.Parent is not null || child.Owner is not null)
        {
            throw new InvalidOperationException(
                $"DockNode '{child.Id}' already belongs to another parent or workspace. Remove it first.");
        }
        for (var n = (DockNode?)this; n is not null; n = n.Parent)
        {
            if (ReferenceEquals(n, child))
            {
                throw new InvalidOperationException("A DockNode cannot contain itself.");
            }
        }
        if (child is DockDocumentArea && IsInDocumentArea)
        {
            throw new InvalidOperationException("A DockDocumentArea cannot be nested inside another DockDocumentArea.");
        }
    }

    internal void NotifyWorkspaceChanged(DockLayoutChangeKind kind = DockLayoutChangeKind.Structure, DockPane? pane = null)
        => Workspace?.NotifyNodeMutation(kind, pane);
}
