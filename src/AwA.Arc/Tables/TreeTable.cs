using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Sort direction for <see cref="TreeTable"/> columns.</summary>
public enum TreeTableSortDirection
{
    None,
    Ascending,
    Descending,
}

/// <summary>Column definition for <see cref="TreeTable"/>.</summary>
public sealed record TreeTableColumn(
    string Key,
    string Header,
    bool AlignRight = false,
    bool Sortable = false,
    string? Width = null);

/// <summary>Hierarchical row item for <see cref="TreeTable"/>.</summary>
public sealed record TreeTableRow(
    string Id,
    IReadOnlyDictionary<string, string> Cells,
    IReadOnlyList<TreeTableRow>? Children = null,
    SvgDocument? Icon = null,
    string? Badge = null,
    bool Disabled = false);

/// <summary>
/// Hierarchical data table combining multi-column sorting, expandable tree rows, row selection,
/// and keyboard navigation.
/// </summary>
public sealed partial class TreeTable : Component
{
    private readonly State<Dictionary<string, bool>> _expandedOverrides = new(() => new Dictionary<string, bool>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _uncontrolledSelection = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<string?> _uncontrolledSortKey = new((string?)null);
    private readonly State<TreeTableSortDirection> _uncontrolledSortDir = new(TreeTableSortDirection.None);
    private readonly State<string?> _focusedId = new((string?)null);

    /// <summary>Column schema rendered in the header and each row.</summary>
    public IReadOnlyList<TreeTableColumn> Columns { get; set; } = Array.Empty<TreeTableColumn>();

    /// <summary>Root hierarchical rows.</summary>
    public IReadOnlyList<TreeTableRow> Rows { get; set; } = Array.Empty<TreeTableRow>();

    /// <summary>Controlled expanded row IDs. When null, expansion state is managed internally.</summary>
    public IReadOnlyCollection<string>? ExpandedIds { get; set; }

    /// <summary>Initial expanded row IDs in uncontrolled mode.</summary>
    public IReadOnlyCollection<string>? DefaultExpandedIds { get; set; }

    /// <summary>Invoked when a row is expanded or collapsed.</summary>
    public Action<IReadOnlyList<string>>? ExpandedIdsChanged { get; set; }

    /// <summary>Enables row selection checkboxes.</summary>
    public bool Selectable { get; set; }

    /// <summary>Controlled selected row IDs.</summary>
    public IReadOnlyCollection<string>? SelectedIds { get; set; }

    /// <summary>Invoked when the selection changes.</summary>
    public Action<IReadOnlyList<string>>? SelectedIdsChanged { get; set; }

    /// <summary>Controlled active sort column key.</summary>
    public string? SortKey { get; set; }

    /// <summary>Controlled active sort direction.</summary>
    public TreeTableSortDirection? SortDirection { get; set; }

    /// <summary>Invoked when a sortable column header is clicked.</summary>
    public Action<string?, TreeTableSortDirection>? SortChanged { get; set; }

    /// <summary>Invoked when a row is clicked or activated via Enter.</summary>
    public Action<TreeTableRow>? OnRowActivated { get; set; }

    /// <summary>Alternates subtle row background shading.</summary>
    public bool Striped { get; set; }

    /// <summary>Optional table caption/aria-label.</summary>
    public string? Caption { get; set; }

    /// <summary>Message shown when <see cref="Rows"/> is empty.</summary>
    public string EmptyMessage { get; set; } = "No rows to display.";

    /// <summary>Additional Tailwind classes merged onto the outer container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _expandedOverrides.Peek().Clear();
        _uncontrolledSelection.Peek().Clear();
    }

    protected override Node Build()
    {
        var columns = Columns ?? Array.Empty<TreeTableColumn>();
        var roots = Rows ?? Array.Empty<TreeTableRow>();
        var overrides = _expandedOverrides.Value;
        var selectedSet = ResolveSelection();
        string? activeSortKey = SortKey ?? _uncontrolledSortKey.Value;
        var activeSortDir = SortDirection ?? _uncontrolledSortDir.Value;
        string? focusedId = _focusedId.Value;

        var flattened = new List<(TreeTableRow Row, int Depth, bool HasChildren, bool Expanded)>();
        FlattenRows(roots, 0, activeSortKey, activeSortDir, overrides, flattened);

        // Header row
        var headerCells = new NodeList(columns.Count + (Selectable ? 1 : 0));
        if (Selectable)
        {
            bool allSelected = flattened.Count > 0 && AllVisibleSelected(flattened, selectedSet);
            var selectAllBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex size-4 items-center justify-center rounded border transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    allSelected ? "border-accent bg-accent text-accent-foreground" : "border-border-strong bg-surface hover:border-foreground"),
                OnClick = _ => ToggleSelectAll(flattened, selectedSet),
                Children = allSelected ? [ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")] : new NodeList(),
            };
            selectAllBtn.Attributes["type"] = "button";
            selectAllBtn.Attributes["aria-label"] = allSelected ? "Deselect all rows" : "Select all rows";
            selectAllBtn.Attributes["data-slot"] = "arc-tree-table-select-all";

            headerCells.Add(new Div
            {
                Class = "flex w-10 shrink-0 items-center justify-center px-2 py-2.5",
                Children = [selectAllBtn],
            });
        }

        for (int c = 0; c < columns.Count; c++)
        {
            var col = columns[c];
            bool isSorted = string.Equals(activeSortKey, col.Key, StringComparison.Ordinal) && activeSortDir != TreeTableSortDirection.None;
            string alignClass = col.AlignRight ? "justify-end text-right" : "justify-start text-left";
            string flexClass = string.IsNullOrWhiteSpace(col.Width) ? (c == 0 ? "flex-[1.6] min-w-[160px]" : "flex-1 min-w-[96px]") : "shrink-0";
            string? widthStyle = string.IsNullOrWhiteSpace(col.Width) ? null : "width: " + col.Width + ";";

            if (col.Sortable)
            {
                string colKey = col.Key;
                var sortIcon = isSorted
                    ? (activeSortDir == TreeTableSortDirection.Ascending ? ArcIcons.ChevronUp : ArcIcons.ChevronDown)
                    : ArcIcons.ChevronsUpDown;

                var sortBtn = new UIButton
                {
                    Class = ArcParts.Cn(
                        "flex items-center gap-1.5 px-3 py-2.5 text-xs font-medium text-secondary hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        alignClass,
                        flexClass),
                    Style = widthStyle,
                    OnClick = _ => ToggleSort(colKey, activeSortKey, activeSortDir),
                    Children =
                    [
                        new UIText(col.Header) { Class = "truncate" },
                        ArcParts.Glyph(sortIcon, ArcParts.Cn("size-3.5 shrink-0 pointer-events-none", isSorted ? "text-accent" : "text-muted")),
                    ],
                };
                sortBtn.Attributes["type"] = "button";
                sortBtn.Attributes["data-slot"] = "arc-tree-table-sort";
                sortBtn.Attributes["data-sort"] = isSorted ? activeSortDir.ToString().ToLowerInvariant() : "none";
                headerCells.Add(sortBtn);
            }
            else
            {
                headerCells.Add(new Div
                {
                    Class = ArcParts.Cn("flex items-center px-3 py-2.5 text-xs font-medium text-secondary", alignClass, flexClass),
                    Style = widthStyle,
                    Children = [new UIText(col.Header) { Class = "truncate" }],
                });
            }
        }

        var header = new Div
        {
            Role = Role.Row,
            Class = "flex w-full items-center border-b border-border bg-surface-muted/60",
            Children = headerCells,
        };
        header.Attributes["data-slot"] = "arc-tree-table-header";

        var bodyNodes = new NodeList(Math.Max(1, flattened.Count));
        if (flattened.Count == 0)
        {
            bodyNodes.Add(new Div
            {
                Class = "flex items-center justify-center px-4 py-8 text-sm text-muted",
                Children = [new UIText(EmptyMessage)],
            });
        }
        else
        {
            for (int i = 0; i < flattened.Count; i++)
            {
                var (row, depth, hasChildren, isExpanded) = flattened[i];
                bool isSelected = selectedSet.Contains(row.Id);
                bool isFocused = string.Equals(focusedId, row.Id, StringComparison.Ordinal);
                int rowIndex = i;
                var rowCells = new NodeList(columns.Count + (Selectable ? 1 : 0));

                if (Selectable)
                {
                    string rowId = row.Id;
                    var cb = new UIButton
                    {
                        Disabled = row.Disabled,
                        Class = ArcParts.Cn(
                            "inline-flex size-4 items-center justify-center rounded border transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40",
                            isSelected ? "border-accent bg-accent text-accent-foreground" : "border-border-strong bg-surface hover:border-foreground"),
                        OnClick = e =>
                        {
                            e.StopPropagation();
                            ToggleSelection(rowId, selectedSet);
                        },
                        Children = isSelected ? [ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")] : new NodeList(),
                    };
                    cb.Attributes["type"] = "button";
                    cb.Attributes["aria-label"] = "Select " + row.Id;
                    cb.Attributes["data-slot"] = "arc-tree-table-checkbox";
                    rowCells.Add(new Div
                    {
                        Class = "flex w-10 shrink-0 items-center justify-center px-2 py-2.5",
                        Children = [cb],
                    });
                }

                for (int c = 0; c < columns.Count; c++)
                {
                    var col = columns[c];
                    row.Cells.TryGetValue(col.Key, out string? cellText);
                    cellText ??= "";
                    string alignClass = col.AlignRight ? "justify-end text-right tabular-nums" : "justify-start text-left";
                    string flexClass = string.IsNullOrWhiteSpace(col.Width) ? (c == 0 ? "flex-[1.6] min-w-[160px]" : "flex-1 min-w-[96px]") : "shrink-0";
                    string? widthStyle = string.IsNullOrWhiteSpace(col.Width) ? null : "width: " + col.Width + ";";

                    if (c == 0)
                    {
                        var firstChildren = new NodeList(4);
                        if (hasChildren)
                        {
                            string rowId = row.Id;
                            bool nextExpanded = !isExpanded;
                            var expBtn = new UIButton
                            {
                                Class = "inline-flex size-5 items-center justify-center rounded text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer shrink-0",
                                OnClick = e =>
                                {
                                    e.StopPropagation();
                                    SetExpanded(rowId, nextExpanded, roots);
                                },
                                Children =
                                [
                                    ArcParts.Glyph(
                                        ArcIcons.ChevronRight,
                                        ArcParts.Cn("size-3.5 arc-chevron pointer-events-none", isExpanded ? "rotate-90" : null)),
                                ],
                            };
                            expBtn.Attributes["type"] = "button";
                            expBtn.Attributes["aria-label"] = isExpanded ? "Collapse row" : "Expand row";
                            expBtn.Attributes["data-slot"] = "arc-tree-table-toggle";
                            firstChildren.Add(expBtn);
                        }
                        else
                        {
                            firstChildren.Add(new Div { Class = "size-5 shrink-0" });
                        }

                        if (row.Icon is not null)
                        {
                            firstChildren.Add(ArcParts.Glyph(row.Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
                        }

                        firstChildren.Add(new UIText(cellText)
                        {
                            Class = ArcParts.Cn("min-w-0 truncate text-sm", hasChildren ? "font-medium text-foreground" : "text-foreground"),
                        });

                        if (!string.IsNullOrEmpty(row.Badge))
                        {
                            firstChildren.Add(new Span(row.Badge)
                            {
                                Class = "ml-1.5 inline-flex items-center rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-secondary shrink-0",
                            });
                        }

                        int padLeft = 12 + depth * 20;
                        string style = string.Format(CultureInfo.InvariantCulture, "padding-left: {0}px;{1}", padLeft, widthStyle is null ? "" : " " + widthStyle);
                        rowCells.Add(new Div
                        {
                            Class = ArcParts.Cn("flex items-center gap-1.5 py-2.5 pr-3 min-w-0", flexClass),
                            Style = style,
                            Children = firstChildren,
                        });
                    }
                    else
                    {
                        rowCells.Add(new Div
                        {
                            Class = ArcParts.Cn("flex items-center px-3 py-2.5 text-sm text-secondary min-w-0", alignClass, flexClass),
                            Style = widthStyle,
                            Children = [new UIText(cellText) { Class = "truncate" }],
                        });
                    }
                }

                var currentRow = row;
                var rowNode = new Div
                {
                    Key = row.Id,
                    Role = Role.Row,
                    TabIndex = 0,
                    Class = ArcParts.Cn(
                        "flex w-full items-center border-b border-border-subtle last:border-b-0 transition-colors outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                        row.Disabled ? "opacity-50 pointer-events-none" : "cursor-pointer",
                        isSelected
                            ? "bg-accent-subtle/70"
                            : Striped && (i % 2 == 1)
                                ? "bg-surface-muted/35 hover:bg-surface-muted/70"
                                : "hover:bg-surface-muted/50",
                        isFocused ? "ring-1 ring-inset ring-accent/40" : null),
                    OnClick = _ =>
                    {
                        _focusedId.Value = currentRow.Id;
                        if (Selectable)
                        {
                            ToggleSelection(currentRow.Id, selectedSet);
                        }
                        OnRowActivated?.Invoke(currentRow);
                    },
                    OnKeyDown = e => HandleRowKeyDown(e, rowIndex, flattened, roots, selectedSet),
                    Children = rowCells,
                };
                rowNode.Attributes["data-slot"] = "arc-tree-table-row";
                rowNode.Attributes["data-row-id"] = row.Id;
                rowNode.Attributes["data-depth"] = depth.ToString(CultureInfo.InvariantCulture);
                if (hasChildren)
                {
                    rowNode.Attributes["aria-expanded"] = isExpanded ? "true" : "false";
                }
                if (isSelected)
                {
                    rowNode.Attributes["data-selected"] = "true";
                }

                bodyNodes.Add(rowNode);
            }
        }

        var table = new Div
        {
            Role = Role.Grid,
            AriaLabel = Caption ?? "Tree table",
            Children = [header, new Div { Class = "flex flex-col", Children = bodyNodes }],
        };

        return ArcParts.Style(
            table,
            "arc-tree-table",
            "flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }

    private void FlattenRows(
        IReadOnlyList<TreeTableRow> rows,
        int depth,
        string? sortKey,
        TreeTableSortDirection sortDir,
        Dictionary<string, bool> overrides,
        List<(TreeTableRow Row, int Depth, bool HasChildren, bool Expanded)> output)
    {
        IReadOnlyList<TreeTableRow> ordered = rows;
        if (!string.IsNullOrEmpty(sortKey) && sortDir != TreeTableSortDirection.None && rows.Count > 1)
        {
            var copy = new List<TreeTableRow>(rows);
            copy.Sort((a, b) =>
            {
                a.Cells.TryGetValue(sortKey, out string? av);
                b.Cells.TryGetValue(sortKey, out string? bv);
                int cmp = CompareCellValues(av ?? "", bv ?? "");
                return sortDir == TreeTableSortDirection.Descending ? -cmp : cmp;
            });
            ordered = copy;
        }

        for (int i = 0; i < ordered.Count; i++)
        {
            var r = ordered[i];
            bool hasChildren = r.Children is { Count: > 0 };
            bool expanded = hasChildren && IsRowExpanded(r.Id, overrides);
            output.Add((r, depth, hasChildren, expanded));
            if (expanded && r.Children is not null)
            {
                FlattenRows(r.Children, depth + 1, sortKey, sortDir, overrides, output);
            }
        }
    }

    private static int CompareCellValues(string a, string b)
    {
        if (double.TryParse(a, NumberStyles.Any, CultureInfo.InvariantCulture, out double da) &&
            double.TryParse(b, NumberStyles.Any, CultureInfo.InvariantCulture, out double db))
        {
            return da.CompareTo(db);
        }
        return StringComparer.OrdinalIgnoreCase.Compare(a, b);
    }

    private bool IsRowExpanded(string id, Dictionary<string, bool> overrides)
    {
        if (ExpandedIds is not null)
        {
            return ContainsId(ExpandedIds, id);
        }
        if (overrides.TryGetValue(id, out bool custom))
        {
            return custom;
        }
        return ContainsId(DefaultExpandedIds, id);
    }

    private void SetExpanded(string id, bool expanded, IReadOnlyList<TreeTableRow> roots)
    {
        if (ExpandedIds is not null)
        {
            var next = new List<string>();
            foreach (var existing in ExpandedIds)
            {
                if (!string.Equals(existing, id, StringComparison.Ordinal))
                {
                    next.Add(existing);
                }
            }
            if (expanded) next.Add(id);
            ExpandedIdsChanged?.Invoke(next);
            return;
        }

        var nextMap = new Dictionary<string, bool>(_expandedOverrides.Peek(), StringComparer.Ordinal)
        {
            [id] = expanded,
        };
        _expandedOverrides.Value = nextMap;

        if (ExpandedIdsChanged is not null)
        {
            var ids = new List<string>();
            CollectExpandedIds(roots, nextMap, ids);
            ExpandedIdsChanged.Invoke(ids);
        }
    }

    private void CollectExpandedIds(IReadOnlyList<TreeTableRow> rows, Dictionary<string, bool> map, List<string> target)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r.Children is { Count: > 0 })
            {
                bool exp = map.TryGetValue(r.Id, out bool custom) ? custom : ContainsId(DefaultExpandedIds, r.Id);
                if (exp) target.Add(r.Id);
                CollectExpandedIds(r.Children, map, target);
            }
        }
    }

    private HashSet<string> ResolveSelection()
    {
        if (SelectedIds is not null)
        {
            return new HashSet<string>(SelectedIds, StringComparer.Ordinal);
        }
        return _uncontrolledSelection.Value;
    }

    private void ToggleSelection(string id, HashSet<string> current)
    {
        var next = new HashSet<string>(current, StringComparer.Ordinal);
        if (!next.Add(id)) next.Remove(id);
        if (SelectedIds is null)
        {
            _uncontrolledSelection.Value = next;
        }
        SelectedIdsChanged?.Invoke(new List<string>(next));
    }

    private void ToggleSelectAll(
        List<(TreeTableRow Row, int Depth, bool HasChildren, bool Expanded)> visible,
        HashSet<string> current)
    {
        bool allSelected = AllVisibleSelected(visible, current);
        var next = new HashSet<string>(current, StringComparer.Ordinal);
        for (int i = 0; i < visible.Count; i++)
        {
            if (visible[i].Row.Disabled) continue;
            if (allSelected) next.Remove(visible[i].Row.Id);
            else next.Add(visible[i].Row.Id);
        }
        if (SelectedIds is null)
        {
            _uncontrolledSelection.Value = next;
        }
        SelectedIdsChanged?.Invoke(new List<string>(next));
    }

    private static bool AllVisibleSelected(
        List<(TreeTableRow Row, int Depth, bool HasChildren, bool Expanded)> visible,
        HashSet<string> selected)
    {
        int selectableCount = 0;
        for (int i = 0; i < visible.Count; i++)
        {
            if (visible[i].Row.Disabled) continue;
            selectableCount++;
            if (!selected.Contains(visible[i].Row.Id)) return false;
        }
        return selectableCount > 0;
    }

    private void ToggleSort(string key, string? currentKey, TreeTableSortDirection currentDir)
    {
        TreeTableSortDirection nextDir;
        string? nextKey = key;
        if (!string.Equals(currentKey, key, StringComparison.Ordinal) || currentDir == TreeTableSortDirection.None)
        {
            nextDir = TreeTableSortDirection.Ascending;
        }
        else if (currentDir == TreeTableSortDirection.Ascending)
        {
            nextDir = TreeTableSortDirection.Descending;
        }
        else
        {
            nextDir = TreeTableSortDirection.None;
            nextKey = null;
        }

        if (SortKey is null && SortDirection is null)
        {
            _uncontrolledSortKey.Value = nextKey;
            _uncontrolledSortDir.Value = nextDir;
        }
        SortChanged?.Invoke(nextKey, nextDir);
    }

    private void HandleRowKeyDown(
        KeyEvent e,
        int index,
        List<(TreeTableRow Row, int Depth, bool HasChildren, bool Expanded)> visible,
        IReadOnlyList<TreeTableRow> roots,
        HashSet<string> selectedSet)
    {
        var item = visible[index];
        switch (e.Key)
        {
            case "ArrowDown" when index + 1 < visible.Count:
                e.PreventDefault();
                _focusedId.Value = visible[index + 1].Row.Id;
                break;
            case "ArrowUp" when index > 0:
                e.PreventDefault();
                _focusedId.Value = visible[index - 1].Row.Id;
                break;
            case "ArrowRight" when item.HasChildren && !item.Expanded:
                e.PreventDefault();
                SetExpanded(item.Row.Id, true, roots);
                break;
            case "ArrowLeft" when item.HasChildren && item.Expanded:
                e.PreventDefault();
                SetExpanded(item.Row.Id, false, roots);
                break;
            case "Enter":
                e.PreventDefault();
                OnRowActivated?.Invoke(item.Row);
                break;
            case " " when Selectable && !item.Row.Disabled:
                e.PreventDefault();
                ToggleSelection(item.Row.Id, selectedSet);
                break;
        }
    }

    private static bool ContainsId(IReadOnlyCollection<string>? set, string id)
    {
        if (set is null) return false;
        foreach (var item in set)
        {
            if (string.Equals(item, id, StringComparison.Ordinal)) return true;
        }
        return false;
    }
}
