using System;
using System.Collections.Generic;

namespace AwA.Arc.Dock;

/// <summary>
/// Container node splitting space horizontally or vertically among proportional child nodes
/// separated by interactive sash dividers.
/// </summary>
public sealed class DockSplit : DockNode
{
    private readonly List<DockNode> _children = new();
    private DockOrientation _orientation = DockOrientation.Horizontal;

    public DockSplit() : base(ArcDockParts.NextId("dock-split"))
    {
    }

    public DockSplit(DockOrientation orientation, params DockNode[] children) : this()
    {
        _orientation = orientation;
        for (int i = 0; i < children.Length; i++)
        {
            AddChild(children[i]);
        }
    }

    /// <summary>Orientation of this split (<see cref="DockOrientation.Horizontal"/> or <see cref="DockOrientation.Vertical"/>).</summary>
    public DockOrientation Orientation
    {
        get => _orientation;
        set
        {
            if (_orientation != value)
            {
                _orientation = value;
                NotifyWorkspaceChanged(DockLayoutChangeKind.Structure);
            }
        }
    }

    /// <summary>Ordered child nodes of this split.</summary>
    public IReadOnlyList<DockNode> Children => _children;

    /// <summary>Snapshot of proportional weights of each child in order.</summary>
    public IReadOnlyList<double> Weights
    {
        get
        {
            var weights = new double[_children.Count];
            for (int i = 0; i < _children.Count; i++)
            {
                weights[i] = _children[i].Weight;
            }
            return weights;
        }
    }

    public override IEnumerable<DockNode> ChildNodes => _children;

    /// <summary>Appends a child node with optional explicit <paramref name="weight"/>.</summary>
    public void AddChild(DockNode child, double? weight = null)
        => InsertChild(_children.Count, child, weight);

    /// <summary>Inserts a child node at <paramref name="index"/> with optional explicit <paramref name="weight"/>.</summary>
    public void InsertChild(int index, DockNode child, double? weight = null)
    {
        ValidateChild(child);
        if (weight.HasValue)
        {
            child.Weight = weight.Value;
        }
        int insertAt = Math.Clamp(index, 0, _children.Count);
        _children.Insert(insertAt, child);
        child.Parent = this;
        NotifyWorkspaceChanged(DockLayoutChangeKind.Structure);
    }

    /// <summary>Removes <paramref name="child"/> from this split.</summary>
    public bool RemoveChild(DockNode child)
    {
        ArgumentNullException.ThrowIfNull(child);
        int idx = _children.IndexOf(child);
        if (idx < 0)
        {
            return false;
        }
        _children.RemoveAt(idx);
        if (ReferenceEquals(child.Parent, this))
        {
            child.Parent = null;
        }
        NotifyWorkspaceChanged(DockLayoutChangeKind.Structure);
        return true;
    }

    /// <summary>Replaces <paramref name="oldChild"/> in place with <paramref name="newChild"/>.</summary>
    public bool ReplaceChild(DockNode oldChild, DockNode newChild)
    {
        ArgumentNullException.ThrowIfNull(oldChild);
        ArgumentNullException.ThrowIfNull(newChild);
        int idx = _children.IndexOf(oldChild);
        if (idx < 0)
        {
            return false;
        }
        if (ReferenceEquals(oldChild, newChild))
        {
            return true;
        }
        ValidateChild(newChild);
        oldChild.Parent = null;
        newChild.Parent = this;
        _children[idx] = newChild;
        NotifyWorkspaceChanged(DockLayoutChangeKind.Structure);
        return true;
    }

    /// <summary>Sets the weight of the child at <paramref name="index"/>.</summary>
    public void SetWeight(int index, double weight)
    {
        if (index < 0 || index >= _children.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
        _children[index].Weight = weight;
        NotifyWorkspaceChanged(DockLayoutChangeKind.Resize);
    }

    /// <summary>
    /// Adjusts the divider between <c>Children[dividerIndex]</c> and <c>Children[dividerIndex + 1]</c>
    /// by <paramref name="deltaFraction"/> of the total split weight while preserving total sibling weight.
    /// </summary>
    public void ResizeDivider(int dividerIndex, double deltaFraction, double minFraction = 0.06)
    {
        if (dividerIndex < 0 || dividerIndex >= _children.Count - 1)
        {
            return;
        }
        if (!double.IsFinite(deltaFraction) || Math.Abs(deltaFraction) < 1e-7)
        {
            return;
        }

        double total = TotalWeight();
        if (total <= 0)
        {
            NormalizeWeights();
            total = TotalWeight();
        }

        var first = _children[dividerIndex];
        var second = _children[dividerIndex + 1];
        double pairWeight = first.Weight + second.Weight;
        double minWeight = Math.Min(pairWeight * 0.45, Math.Max(0.01, total * Math.Clamp(minFraction, 0.02, 0.4)));
        double deltaWeight = deltaFraction * total;
        double nextFirst = Math.Clamp(first.Weight + deltaWeight, minWeight, pairWeight - minWeight);
        double nextSecond = pairWeight - nextFirst;

        first.Weight = nextFirst;
        second.Weight = nextSecond;
        NotifyWorkspaceChanged(DockLayoutChangeKind.Resize);
    }

    /// <summary>Sets weights directly for an adjacent pair of children.</summary>
    public void ResizeChildren(int firstIndex, double firstWeight, int secondIndex, double secondWeight)
    {
        if (firstIndex < 0 || firstIndex >= _children.Count || secondIndex < 0 || secondIndex >= _children.Count)
        {
            return;
        }
        _children[firstIndex].Weight = Math.Max(0.01, firstWeight);
        _children[secondIndex].Weight = Math.Max(0.01, secondWeight);
        NotifyWorkspaceChanged(DockLayoutChangeKind.Resize);
    }

    /// <summary>Normalizes all child weights so they sum to 1.0.</summary>
    public void NormalizeWeights()
    {
        if (_children.Count == 0)
        {
            return;
        }
        double total = TotalWeight();
        if (total <= 0)
        {
            double equal = 1.0 / _children.Count;
            for (int i = 0; i < _children.Count; i++)
            {
                _children[i].Weight = equal;
            }
            return;
        }
        for (int i = 0; i < _children.Count; i++)
        {
            _children[i].Weight = _children[i].Weight / total;
        }
    }

    /// <summary>Computes the normalized fraction (0..1) of child at <paramref name="index"/>.</summary>
    public double GetChildFraction(int index)
    {
        if (index < 0 || index >= _children.Count)
        {
            return 0;
        }
        double total = TotalWeight();
        return total > 0 ? _children[index].Weight / total : 1.0 / _children.Count;
    }

    /// <summary>
    /// Flattens nested splits of identical orientation and returns the surviving replacement node
    /// (null if empty, the single child if only one child remains, or <c>this</c>).
    /// </summary>
    public DockNode? CollapseIfSingle()
    {
        // Flatten same-orientation nested splits first.
        for (int i = 0; i < _children.Count; i++)
        {
            if (_children[i] is DockSplit inner && inner.Orientation == _orientation)
            {
                double share = inner.Weight;
                double innerTotal = inner.TotalWeight();
                int innerCount = inner._children.Count;
                var moved = new List<DockNode>(innerCount);
                for (int k = 0; k < innerCount; k++)
                {
                    var grandChild = inner._children[k];
                    grandChild.Parent = null;
                    grandChild.Weight = innerTotal > 0 ? share * (grandChild.Weight / innerTotal) : share / Math.Max(1, innerCount);
                    moved.Add(grandChild);
                }
                inner._children.Clear();
                inner.Parent = null;
                _children.RemoveAt(i);
                for (int k = 0; k < moved.Count; k++)
                {
                    moved[k].Parent = this;
                    _children.Insert(i + k, moved[k]);
                }
                i += moved.Count - 1;
            }
        }

        if (_children.Count == 0)
        {
            return null;
        }
        if (_children.Count == 1)
        {
            var only = _children[0];
            _children.RemoveAt(0);
            only.Parent = null;
            only.Weight = Weight;
            return only;
        }
        return this;
    }

    internal double TotalWeight()
    {
        double sum = 0;
        for (int i = 0; i < _children.Count; i++)
        {
            double w = _children[i].Weight;
            if (double.IsFinite(w) && w > 0)
            {
                sum += w;
            }
        }
        return sum;
    }

    internal int IndexOfChild(DockNode child) => _children.IndexOf(child);

    internal void InsertChildInternal(int index, DockNode child)
    {
        int at = Math.Clamp(index, 0, _children.Count);
        _children.Insert(at, child);
        child.Parent = this;
    }

    internal void RemoveChildAtInternal(int index)
    {
        var child = _children[index];
        _children.RemoveAt(index);
        if (ReferenceEquals(child.Parent, this))
        {
            child.Parent = null;
        }
    }

    internal void SetChildAtInternal(int index, DockNode child)
    {
        var old = _children[index];
        if (ReferenceEquals(old.Parent, this))
        {
            old.Parent = null;
        }
        _children[index] = child;
        child.Parent = this;
    }

    internal void ClearChildrenInternal()
    {
        for (int i = 0; i < _children.Count; i++)
        {
            if (ReferenceEquals(_children[i].Parent, this))
            {
                _children[i].Parent = null;
            }
        }
        _children.Clear();
    }
}
