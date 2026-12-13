using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Selection mode for <see cref="TreeSelect"/>.</summary>
public enum TreeSelectMode
{
    /// <summary>Clicking a node selects it and closes the dropdown.</summary>
    Single,

    /// <summary>Every row shows a three-state checkbox; checking a parent checks its enabled descendants.</summary>
    Multiple,
}

/// <summary>Which checked nodes <see cref="TreeSelect"/> reports in <see cref="TreeSelectMode.Multiple"/> mode.</summary>
public enum TreeSelectCheckStrategy
{
    /// <summary>Reports only checked leaf nodes.</summary>
    Leaves,

    /// <summary>Reports a fully checked parent in place of its subtree.</summary>
    Parents,

    /// <summary>Reports every fully checked node (parents and leaves).</summary>
    All,
}

/// <summary>Hierarchical node item for <see cref="TreeSelect"/>.</summary>
public sealed record TreeSelectNode(
    string Value,
    string Label,
    SvgDocument? Icon = null,
    bool IsEnabled = true,
    IReadOnlyList<TreeSelectNode>? Children = null);

/// <summary>
/// Arc tree select: dropdown over a collapsible hierarchy supporting single selection (with optional
/// <see cref="LeafOnly"/> and <see cref="ShowFullPath"/>) or multi-select with cascading three-state checkboxes
/// and live ancestor-preserving search filtering.
/// </summary>
public sealed partial class TreeSelect : Component
{
    private const string ContentClass =
        "z-50 min-w-[max(16rem,var(--aw-popper-anchor-width,0px))] max-w-[var(--aw-popper-available-width,100vw)] " +
        "overflow-hidden rounded-[20px] border border-border bg-surface-raised text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out " +
        "data-[state=closed]:pointer-events-none";

    private readonly ControllableState<string> _singleValue = new(StringComparer.Ordinal);
    private readonly ControllableState<IReadOnlyList<string>> _multiValues = new(TreeValueListComparer.Instance);
    private readonly State<bool> _open = new(false);
    private readonly State<string> _query = new("");
    private readonly State<Dictionary<string, bool>> _expandedOverrides = new(() => new Dictionary<string, bool>(StringComparer.Ordinal));
    private readonly Ref<Element> _searchRef = new();
    private readonly ArcListHighlight _highlight = new();
    private int _buildCount;

    internal int BuildCount => _buildCount;

    /// <summary>Root tree nodes.</summary>
    public IReadOnlyList<TreeSelectNode> Nodes { get; set; } = Array.Empty<TreeSelectNode>();

    /// <summary>Single or Multiple selection mode (default Single).</summary>
    public TreeSelectMode SelectionMode { get; set; } = TreeSelectMode.Single;

    /// <summary>Strategy controlling which checked values are emitted in Multiple mode.</summary>
    public TreeSelectCheckStrategy CheckStrategy { get; set; } = TreeSelectCheckStrategy.Leaves;

    /// <summary>Controlled selected node value (Single mode).</summary>
    public string? Value { get; set; }

    /// <summary>Default selected value when uncontrolled (Single mode).</summary>
    public string DefaultValue { get; set; } = "";

    /// <summary>Callback invoked when the single selected value changes.</summary>
    public Action<string>? ValueChanged { get; set; }

    /// <summary>Controlled selected node values (Multiple mode).</summary>
    public IReadOnlyList<string>? Values { get; set; }

    /// <summary>Default selected values when uncontrolled (Multiple mode).</summary>
    public IReadOnlyList<string>? DefaultValues { get; set; }

    /// <summary>Callback invoked when the multi-selected values change.</summary>
    public Action<IReadOnlyList<string>>? ValuesChanged { get; set; }

    /// <summary>In Single mode, only leaf nodes can be selected; clicking a parent toggles expansion.</summary>
    public bool LeafOnly { get; set; }

    /// <summary>In Single mode, shows the full ancestor path in the trigger instead of only the selected node label.</summary>
    public bool ShowFullPath { get; set; }

    /// <summary>Separator placed between path segments when <see cref="ShowFullPath"/> is true.</summary>
    public string PathSeparator { get; set; } = " / ";

    /// <summary>Initial auto-expand depth (0 = collapsed, 1 = roots open, -1 = expand all).</summary>
    public int ExpandDepth { get; set; } = 1;

    /// <summary>Maximum chips shown in Multiple mode before folding into "+N".</summary>
    public int MaxVisibleChips { get; set; } = 2;

    /// <summary>Enables live search input inside the dropdown (default true).</summary>
    public bool IsSearchable { get; set; } = true;

    /// <summary>Shows a clear button when a selection exists (default true).</summary>
    public bool IsClearable { get; set; } = true;

    /// <summary>Placeholder displayed when nothing is selected.</summary>
    public string Placeholder { get; set; } = "Select an option";

    /// <summary>Search input placeholder.</summary>
    public string SearchPlaceholder { get; set; } = "Search tree...";

    /// <summary>Control height preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the trigger.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        var roots = Nodes ?? Array.Empty<TreeSelectNode>();
        bool isMultiple = SelectionMode == TreeSelectMode.Multiple;
        bool open = !Disabled && _open.Value;
        string query = _query.Value;
        string trimmed = query.Trim();

        string singleSelected = _singleValue.Sync(Value is not null, Value ?? "", DefaultValue, ValueChanged);
        var multiRaw = _multiValues.Sync(
            Values is not null,
            Values ?? Array.Empty<string>(),
            DefaultValues ?? Array.Empty<string>(),
            ValuesChanged);

        // Build lookup map & expand checked leaves set for multi-mode
        var nodeMap = new Dictionary<string, TreeSelectNode>(StringComparer.Ordinal);
        var pathMap = new Dictionary<string, string>(StringComparer.Ordinal);
        IndexNodes(roots, "", PathSeparator, nodeMap, pathMap);

        var checkedLeaves = new HashSet<string>(StringComparer.Ordinal);
        if (isMultiple)
        {
            for (int i = 0; i < multiRaw.Count; i++)
            {
                if (nodeMap.TryGetValue(multiRaw[i], out var node))
                {
                    CollectEnabledLeaves(node, checkedLeaves);
                }
            }
        }

        UseEffect(() =>
        {
            if (open && IsSearchable)
            {
                _searchRef.Current?.Focus();
            }
            return null;
        }, open, IsSearchable);

        // Trigger display
        var valueArea = new Div { Class = "flex min-w-0 flex-1 flex-wrap items-center gap-1" };
        bool hasSelection = false;
        if (!isMultiple)
        {
            if (singleSelected.Length > 0 && nodeMap.TryGetValue(singleSelected, out var selNode))
            {
                hasSelection = true;
                string display = ShowFullPath && pathMap.TryGetValue(singleSelected, out var fullPath)
                    ? fullPath
                    : selNode.Label;
                valueArea.Children.Add(new UIText(display) { Class = "truncate text-foreground" });
            }
            else
            {
                valueArea.Children.Add(new UIText(Placeholder) { Class = "truncate text-muted" });
            }
        }
        else
        {
            var reported = CollectReportedNodes(roots, checkedLeaves, CheckStrategy);
            hasSelection = reported.Count > 0;
            if (!hasSelection)
            {
                valueArea.Children.Add(new UIText(Placeholder) { Class = "truncate text-muted" });
            }
            else
            {
                int maxChips = Math.Max(0, MaxVisibleChips);
                int show = Math.Min(reported.Count, maxChips);
                for (int i = 0; i < show; i++)
                {
                    var item = reported[i];
                    var chip = new Div
                    {
                        Key = item.Value,
                        Class = "inline-flex max-w-[140px] items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted py-0.5 pr-1 pl-2 text-xs font-medium text-foreground",
                        Children = [new UIText(item.Label) { Class = "truncate" }],
                    };
                    chip.Attributes["data-slot"] = "arc-tree-select-chip";
                    if (!Disabled)
                    {
                        var capturedNode = item;
                        var rm = new UIButton
                        {
                            Class = "inline-flex size-4 shrink-0 items-center justify-center rounded-pill text-muted hover:bg-control-track hover:text-foreground cursor-pointer",
                            OnClick = e =>
                            {
                                e.StopPropagation();
                                ToggleMultipleNode(roots, capturedNode, checkedLeaves, forceUncheck: true);
                            },
                            Children = [ArcParts.Glyph(ArcIcons.X, "size-2.5 pointer-events-none")],
                        };
                        rm.Attributes["type"] = "button";
                        rm.Attributes["aria-label"] = "Remove " + item.Label;
                        chip.Children.Add(rm);
                    }
                    valueArea.Children.Add(chip);
                }
                if (reported.Count > show)
                {
                    valueArea.Children.Add(new Span("+" + (reported.Count - show).ToString(CultureInfo.InvariantCulture))
                    {
                        Class = "inline-flex items-center rounded-pill bg-accent-subtle px-2 py-0.5 text-xs font-medium tabular-nums text-accent",
                    });
                }
            }
        }

        var trailing = new Div { Class = "flex shrink-0 items-center gap-1" };
        if (IsClearable && hasSelection && !Disabled)
        {
            var clearBtn = ArcParts.IconButton(
                ArcIcons.X,
                "Clear selection",
                e =>
                {
                    e.StopPropagation();
                    if (isMultiple) _multiValues.Set(Array.Empty<string>());
                    else _singleValue.Set("");
                },
                "size-5 rounded-pill");
            clearBtn.Attributes["data-slot"] = "arc-tree-select-clear";
            trailing.Children.Add(clearBtn);
        }
        trailing.Children.Add(ArcParts.Glyph(
            ArcIcons.ChevronDown,
            ArcParts.Cn("size-4 shrink-0 text-muted arc-chevron pointer-events-none", open ? "rotate-180 text-foreground" : null)));

        var trigger = ArcParts.Style(
            new Div
            {
                Role = Role.ComboBox,
                TabIndex = Disabled ? -1 : 0,
                Children = [valueArea, trailing],
                OnClick = e =>
                {
                    if (Disabled || e.DefaultPrevented) return;
                    _open.Value = !open;
                    if (!open) _query.Value = "";
                },
            },
            "arc-tree-select-trigger",
            ArcParts.Cn(
                "inline-flex w-full min-w-0 items-center justify-between gap-2 rounded-control border border-border bg-surface text-left transition-colors hover:border-border-strong outline-none select-none cursor-pointer " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring",
                ArcParts.SizeInputHeightClass(Size),
                Disabled ? "pointer-events-none opacity-50" : null),
            Class,
            Rest);
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";
        trigger.Attributes["data-state"] = open ? "open" : "closed";

        var popupChildren = new NodeList();
        if (open)
        {
            if (IsSearchable)
            {
                var searchInput = new UIInput
                {
                    Ref = _searchRef,
                    Value = query,
                    Placeholder = SearchPlaceholder,
                    Class = "h-8 min-w-0 flex-1 border-0 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
                    OnInput = e => _query.Value = e.Value,
                    OnKeyDown = e =>
                    {
                        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                        {
                            e.PreventDefault();
                            if (query.Length > 0) _query.Value = "";
                            else _open.Value = false;
                        }
                    },
                };
                searchInput.Attributes["data-slot"] = "arc-tree-select-search";
                popupChildren.Add(new Div
                {
                    Class = "flex items-center gap-2 border-b border-border px-3 py-1",
                    Children = [ArcParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"), searchInput],
                });
            }

            var rows = new NodeList();
            var overrides = _expandedOverrides.Value;
            RenderNodes(roots, 0, trimmed, overrides, isMultiple, singleSelected, checkedLeaves, rows);

            NodeList treeChildren;
            if (rows.Count > 0)
            {
                treeChildren = new NodeList(rows.Count + 1);
                treeChildren.Add(_highlight.BuildGlider("rounded-[10px]"));
                treeChildren.AddRange(rows);
            }
            else
            {
                treeChildren = [new UIText("No matching items.") { Class = "py-6 text-center text-sm text-muted" }];
            }

            var treeList = new Div
            {
                Ref = _highlight.ContainerRef,
                Role = Role.Tree,
                Class = "relative isolate flex max-h-64 flex-col gap-0.5 overflow-y-auto overscroll-contain p-1.5",
                OnPointerLeave = _ => _highlight.Hide(),
                Children = treeChildren,
            };
            treeList.Attributes["data-slot"] = "arc-tree-select-tree";
            popupChildren.Add(treeList);
        }

        var contentAttrs = new AttributeDictionary { ["data-slot"] = "arc-tree-select-content" };

        return new PopoverPrimitive.Root
        {
            Open = open,
            OnOpenChange = next =>
            {
                if (Disabled) return;
                _open.Value = next;
                if (!next)
                {
                    _query.Value = "";
                    _highlight.Reset();
                }
            },
            Children =
            [
                new PopoverPrimitive.Anchor { Children = [trigger] },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.Start,
                            SideOffset = 4,
                            Class = ContentClass,
                            Attributes = contentAttrs,
                            OnOpenAutoFocus = e =>
                            {
                                e.PreventDefault();
                                if (IsSearchable) _searchRef.Current?.Focus();
                            },
                            Children = popupChildren,
                        },
                    ],
                },
            ],
        };
    }

    private void RenderNodes(
        IReadOnlyList<TreeSelectNode> nodes,
        int depth,
        string query,
        Dictionary<string, bool> overrides,
        bool isMultiple,
        string singleSelected,
        HashSet<string> checkedLeaves,
        NodeList output)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (query.Length > 0 && !SubtreeMatches(node, query))
            {
                continue;
            }

            bool hasChildren = node.Children is { Count: > 0 };
            bool isExpanded = query.Length > 0 || (overrides.TryGetValue(node.Value, out bool custom)
                ? custom
                : (ExpandDepth < 0 || depth < ExpandDepth));

            var (isChecked, isIndeterminate) = isMultiple
                ? ComputeCheckState(node, checkedLeaves)
                : (string.Equals(node.Value, singleSelected, StringComparison.Ordinal), false);

            var rowChildren = new NodeList();
            if (hasChildren)
            {
                string nodeVal = node.Value;
                bool nextExp = !isExpanded;
                var chev = new UIButton
                {
                    Class = "inline-flex size-5 shrink-0 items-center justify-center rounded text-muted hover:text-foreground cursor-pointer",
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        ToggleExpand(nodeVal, nextExp);
                    },
                    Children = [ArcParts.Glyph(ArcIcons.ChevronRight, ArcParts.Cn("size-3.5 arc-chevron pointer-events-none", isExpanded ? "rotate-90" : null))],
                };
                chev.Attributes["type"] = "button";
                chev.Attributes["aria-label"] = isExpanded ? "Collapse" : "Expand";
                chev.Attributes["data-slot"] = "arc-tree-select-toggle";
                rowChildren.Add(chev);
            }
            else
            {
                rowChildren.Add(new Div { Class = "size-5 shrink-0" });
            }

            if (isMultiple)
            {
                var box = new Span
                {
                    Class = ArcParts.Cn(
                        "inline-flex size-4 shrink-0 items-center justify-center rounded-[4px] border transition-colors",
                        (isChecked || isIndeterminate)
                            ? "border-control-on bg-control-on text-control-glyph"
                            : "border-border-strong bg-surface"),
                    Children = isIndeterminate
                        ? [ArcParts.Glyph(ArcIcons.Minus, "size-2.5 pointer-events-none")]
                        : isChecked
                            ? [ArcParts.Glyph(ArcIcons.Check, "size-2.5 pointer-events-none")]
                            : [],
                };
                box.Attributes["data-slot"] = "arc-tree-select-checkbox";
                box.Attributes["data-state"] = isIndeterminate ? "indeterminate" : isChecked ? "checked" : "unchecked";
                rowChildren.Add(box);
            }

            if (node.Icon is not null)
            {
                rowChildren.Add(ArcParts.Glyph(node.Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
            }

            rowChildren.Add(new UIText(node.Label)
            {
                Class = ArcParts.Cn("min-w-0 flex-1 truncate text-left text-sm", isChecked ? "font-medium text-foreground" : "text-foreground"),
            });

            if (!isMultiple && isChecked)
            {
                rowChildren.Add(ArcParts.Glyph(ArcIcons.Check, "size-4 shrink-0 text-accent pointer-events-none"));
            }

            int indentPx = depth * 16 + 8;
            var captured = node;
            var rowRef = new Ref<Element>();
            var rowBtn = new UIButton
            {
                Key = node.Value,
                Ref = rowRef,
                Role = Role.TreeItem,
                Disabled = !node.IsEnabled && !hasChildren,
                Class = ArcParts.Cn(
                    "relative z-10 flex w-full min-h-[34px] items-center gap-2 rounded-[10px] py-1.5 pr-2.5 text-left transition-colors outline-none select-none cursor-pointer",
                    !node.IsEnabled ? "opacity-45" : null,
                    isChecked && !isMultiple ? "bg-accent-subtle/60" : null),
                Style = "padding-left: " + indentPx.ToString(CultureInfo.InvariantCulture) + "px;",
                OnPointerEnter = _ =>
                {
                    if (captured.IsEnabled || hasChildren) _highlight.MoveTo(rowRef.Current, isScrollable: true);
                },
                OnFocusIn = _ =>
                {
                    if (captured.IsEnabled || hasChildren) _highlight.MoveTo(rowRef.Current, isScrollable: true);
                },
                OnClick = _ =>
                {
                    if (isMultiple)
                    {
                        if (captured.IsEnabled)
                        {
                            ToggleMultipleNode(Nodes ?? Array.Empty<TreeSelectNode>(), captured, checkedLeaves, forceUncheck: false);
                        }
                    }
                    else
                    {
                        if (LeafOnly && hasChildren)
                        {
                            ToggleExpand(captured.Value, !isExpanded);
                        }
                        else if (captured.IsEnabled)
                        {
                            _singleValue.Set(captured.Value);
                            _open.Value = false;
                            _query.Value = "";
                        }
                    }
                },
                Children = rowChildren,
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["data-slot"] = "arc-tree-select-row";
            rowBtn.Attributes["aria-selected"] = isChecked ? "true" : "false";
            if (hasChildren) rowBtn.Attributes["aria-expanded"] = isExpanded ? "true" : "false";
            output.Add(rowBtn);

            if (hasChildren && isExpanded)
            {
                RenderNodes(node.Children!, depth + 1, query, overrides, isMultiple, singleSelected, checkedLeaves, output);
            }
        }
    }

    private void ToggleExpand(string nodeValue, bool expanded)
    {
        var copy = new Dictionary<string, bool>(_expandedOverrides.Peek(), StringComparer.Ordinal)
        {
            [nodeValue] = expanded,
        };
        _expandedOverrides.Value = copy;
    }

    private void ToggleMultipleNode(
        IReadOnlyList<TreeSelectNode> roots,
        TreeSelectNode target,
        HashSet<string> checkedLeaves,
        bool forceUncheck)
    {
        var nextLeaves = new HashSet<string>(checkedLeaves, StringComparer.Ordinal);
        var (wasChecked, _) = ComputeCheckState(target, checkedLeaves);
        bool shouldCheck = !forceUncheck && !wasChecked;

        if (shouldCheck)
        {
            CollectEnabledLeaves(target, nextLeaves);
        }
        else
        {
            RemoveEnabledLeaves(target, nextLeaves);
        }

        var reported = CollectReportedNodes(roots, nextLeaves, CheckStrategy);
        var nextValues = new string[reported.Count];
        for (int i = 0; i < reported.Count; i++)
        {
            nextValues[i] = reported[i].Value;
        }
        _multiValues.Set(nextValues);
    }

    private static void IndexNodes(
        IReadOnlyList<TreeSelectNode> nodes,
        string prefix,
        string sep,
        Dictionary<string, TreeSelectNode> map,
        Dictionary<string, string> paths)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            string path = prefix.Length == 0 ? n.Label : prefix + sep + n.Label;
            map[n.Value] = n;
            paths[n.Value] = path;
            if (n.Children is { Count: > 0 })
            {
                IndexNodes(n.Children, path, sep, map, paths);
            }
        }
    }

    private static bool SubtreeMatches(TreeSelectNode node, string query)
    {
        if (node.Label.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            node.Value.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (node.Children is { Count: > 0 })
        {
            for (int i = 0; i < node.Children.Count; i++)
            {
                if (SubtreeMatches(node.Children[i], query)) return true;
            }
        }
        return false;
    }

    private static void CollectEnabledLeaves(TreeSelectNode node, HashSet<string> leaves)
    {
        if (node.Children is not { Count: > 0 })
        {
            if (node.IsEnabled) leaves.Add(node.Value);
            return;
        }
        for (int i = 0; i < node.Children.Count; i++)
        {
            CollectEnabledLeaves(node.Children[i], leaves);
        }
    }

    private static void RemoveEnabledLeaves(TreeSelectNode node, HashSet<string> leaves)
    {
        if (node.Children is not { Count: > 0 })
        {
            if (node.IsEnabled) leaves.Remove(node.Value);
            return;
        }
        for (int i = 0; i < node.Children.Count; i++)
        {
            RemoveEnabledLeaves(node.Children[i], leaves);
        }
    }

    private static (bool Checked, bool Indeterminate) ComputeCheckState(TreeSelectNode node, HashSet<string> checkedLeaves)
    {
        if (node.Children is not { Count: > 0 })
        {
            return (checkedLeaves.Contains(node.Value), false);
        }

        int total = 0;
        int checkedCount = 0;
        bool anyIndeterminate = false;
        for (int i = 0; i < node.Children.Count; i++)
        {
            var child = node.Children[i];
            if (!child.IsEnabled && child.Children is not { Count: > 0 }) continue;
            total++;
            var (c, ind) = ComputeCheckState(child, checkedLeaves);
            if (c) checkedCount++;
            if (ind) anyIndeterminate = true;
        }
        if (total == 0) return (checkedLeaves.Contains(node.Value), false);
        if (checkedCount == total && !anyIndeterminate) return (true, false);
        if (checkedCount > 0 || anyIndeterminate) return (false, true);
        return (false, false);
    }

    private static List<TreeSelectNode> CollectReportedNodes(
        IReadOnlyList<TreeSelectNode> nodes,
        HashSet<string> checkedLeaves,
        TreeSelectCheckStrategy strategy)
    {
        var result = new List<TreeSelectNode>();
        void Visit(IReadOnlyList<TreeSelectNode> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var node = list[i];
                bool hasChildren = node.Children is { Count: > 0 };
                var (isChecked, _) = ComputeCheckState(node, checkedLeaves);
                if (!hasChildren)
                {
                    if (isChecked) result.Add(node);
                    continue;
                }

                if (strategy == TreeSelectCheckStrategy.Parents && isChecked)
                {
                    result.Add(node);
                    continue;
                }

                if (strategy == TreeSelectCheckStrategy.All && isChecked)
                {
                    result.Add(node);
                }
                Visit(node.Children!);
            }
        }
        Visit(nodes);
        return result;
    }

    private sealed class TreeValueListComparer : IEqualityComparer<IReadOnlyList<string>>
    {
        internal static readonly TreeValueListComparer Instance = new();

        public bool Equals(IReadOnlyList<string>? x, IReadOnlyList<string>? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null || x.Count != y.Count) return false;
            for (int i = 0; i < x.Count; i++)
            {
                if (!string.Equals(x[i], y[i], StringComparison.Ordinal)) return false;
            }
            return true;
        }

        public int GetHashCode(IReadOnlyList<string> obj)
        {
            var hash = new HashCode();
            for (int i = 0; i < obj.Count; i++) hash.Add(obj[i], StringComparer.Ordinal);
            return hash.ToHashCode();
        }
    }
}
