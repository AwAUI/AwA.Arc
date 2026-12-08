using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Hierarchical item for <see cref="TreeView"/>.</summary>
public sealed record TreeNodeItem(
    string Id,
    string Label,
    SvgDocument? Icon = null,
    IReadOnlyList<TreeNodeItem>? Children = null);

/// <summary>
/// Collapsible hierarchical tree navigation list with rotating chevrons and active accent highlighting.
/// </summary>
public sealed partial class TreeView : Component
{
    private readonly State<Dictionary<string, bool>> _expandedOverrides = new(() => new Dictionary<string, bool>(StringComparer.Ordinal));
    private readonly State<string?> _uncontrolledSelected = new((string?)null);

    public IReadOnlyList<TreeNodeItem> Items { get; set; } = Array.Empty<TreeNodeItem>();
    public string? SelectedId { get; set; }
    public Action<string>? SelectedIdChanged { get; set; }
    public IReadOnlyCollection<string>? DefaultExpandedIds { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _expandedOverrides.Peek().Clear();
    }

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<TreeNodeItem>();
        var overrides = _expandedOverrides.Value;
        var defaults = DefaultExpandedIds;
        string? selectedId = SelectedId ?? _uncontrolledSelected.Value;

        var list = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            list.Add(RenderNode(items[i], depth: 0, selectedId, overrides, defaults));
        }

        var root = new Div
        {
            Role = Role.Tree,
            Children = list,
        };

        return ArcParts.Style(
            root,
            "arc-tree-view",
            "flex flex-col gap-0.5 rounded-panel border border-border bg-surface p-2 text-left shadow-resting",
            Class,
            Rest);
    }

    private Node RenderNode(
        TreeNodeItem item,
        int depth,
        string? selectedId,
        Dictionary<string, bool> overrides,
        IReadOnlyCollection<string>? defaults)
    {
        bool hasChildren = item.Children is { Count: > 0 };
        bool isExpanded = overrides.TryGetValue(item.Id, out bool custom)
            ? custom
            : ContainsId(defaults, item.Id);
        bool isSelected = string.Equals(selectedId, item.Id, StringComparison.Ordinal);

        string id = item.Id;
        var rowChildren = new NodeList(4);

        if (hasChildren)
        {
            bool nextExpanded = !isExpanded;
            var chevron = new UIButton
            {
                Class = "inline-flex size-5 items-center justify-center rounded text-muted hover:text-foreground transition-colors cursor-pointer shrink-0",
                OnClick = e =>
                {
                    e.StopPropagation();
                    SetExpanded(id, nextExpanded);
                },
                Children =
                [
                    ArcParts.Glyph(
                        ArcIcons.ChevronRight,
                        ArcParts.Cn("size-3.5 arc-chevron pointer-events-none", isExpanded ? "rotate-90" : null)),
                ],
            };
            chevron.Attributes["type"] = "button";
            chevron.Attributes["aria-label"] = isExpanded ? "Collapse" : "Expand";
            rowChildren.Add(chevron);
        }
        else
        {
            rowChildren.Add(new Div { Class = "size-5 shrink-0" });
        }

        if (item.Icon is not null)
        {
            rowChildren.Add(ArcParts.Glyph(
                item.Icon,
                ArcParts.Cn("size-4 shrink-0 pointer-events-none", isSelected ? "text-accent" : "text-secondary")));
        }

        rowChildren.Add(new UIText(item.Label)
        {
            Class = ArcParts.Cn(
                "flex-1 min-w-0 truncate text-left text-sm",
                isSelected ? "font-medium text-foreground" : "text-secondary"),
        });

        int padLeft = 8 + depth * 18;
        var rowBtn = new UIButton
        {
            Role = Role.TreeItem,
            Class = ArcParts.Cn(
                "w-full flex items-center justify-start gap-1.5 rounded-control py-1.5 pr-3 text-left transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                isSelected
                    ? "bg-accent-subtle text-foreground"
                    : "hover:bg-surface-muted/80 text-secondary hover:text-foreground"),
            Style = string.Format(CultureInfo.InvariantCulture, "padding-left: {0}px;", padLeft),
            OnClick = _ =>
            {
                SelectNode(id);
                if (hasChildren)
                {
                    SetExpanded(id, !isExpanded);
                }
            },
            Children = rowChildren,
        };
        rowBtn.Attributes["type"] = "button";
        rowBtn.Attributes["data-slot"] = "arc-tree-item";
        if (isSelected)
        {
            rowBtn.Attributes["data-selected"] = "true";
        }
        if (hasChildren)
        {
            rowBtn.Attributes["aria-expanded"] = isExpanded ? "true" : "false";
        }

        if (!hasChildren || !isExpanded || item.Children is null)
        {
            return new Div { Key = item.Id, Class = "flex flex-col", Children = [rowBtn] };
        }

        var childrenList = new NodeList(item.Children.Count);
        for (int i = 0; i < item.Children.Count; i++)
        {
            childrenList.Add(RenderNode(item.Children[i], depth + 1, selectedId, overrides, defaults));
        }

        return new Div
        {
            Key = item.Id,
            Class = "flex flex-col gap-0.5",
            Children =
            [
                rowBtn,
                new Div { Class = "flex flex-col gap-0.5 animate-arc-menu-item-in", Children = childrenList },
            ],
        };
    }

    private void SetExpanded(string id, bool expanded)
    {
        var next = new Dictionary<string, bool>(_expandedOverrides.Peek(), StringComparer.Ordinal)
        {
            [id] = expanded,
        };
        _expandedOverrides.Value = next;
    }

    private void SelectNode(string id)
    {
        if (SelectedId is null)
        {
            _uncontrolledSelected.Value = id;
        }
        SelectedIdChanged?.Invoke(id);
    }

    private static bool ContainsId(IReadOnlyCollection<string>? ids, string target)
    {
        if (ids is null || ids.Count == 0)
        {
            return false;
        }

        if (ids is HashSet<string> set)
        {
            return set.Contains(target);
        }

        foreach (string candidate in ids)
        {
            if (string.Equals(candidate, target, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
