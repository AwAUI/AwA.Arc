using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Column specification for <see cref="Table"/>.</summary>
public sealed record TableColumn(string Header, string Key, bool AlignRight = false, bool Sortable = true);

/// <summary>Row specification for <see cref="Table"/> with string cell values and optional custom <see cref="Node"/> overrides.</summary>
public sealed record TableRow(
    string Id,
    IReadOnlyDictionary<string, string> Cells,
    IReadOnlyDictionary<string, Node>? CellNodes = null);

/// <summary>
/// Arc-framed data table with sortable column headers, optional zebra striping, hover highlight, and row selection.
/// </summary>
public sealed partial class Table : Component
{
    private readonly State<string?> _sortKey = new((string?)null);
    private readonly State<bool> _sortDesc = new(false);
    private readonly State<int> _uncontrolledSelected = new(-1);

    public IReadOnlyList<TableColumn> Columns { get; set; } = Array.Empty<TableColumn>();
    public IReadOnlyList<TableRow> Rows { get; set; } = Array.Empty<TableRow>();
    public bool Striped { get; set; }
    public bool Hoverable { get; set; } = true;
    public int? SelectedIndex { get; set; }
    public Action<int>? SelectedIndexChanged { get; set; }
    public string EmptyText { get; set; } = "No rows to display.";
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var columns = Columns ?? Array.Empty<TableColumn>();
        var rows = Rows ?? Array.Empty<TableRow>();
        string? sortKey = _sortKey.Value;
        bool sortDesc = _sortDesc.Value;
        int selected = SelectedIndex ?? _uncontrolledSelected.Value;

        var ordered = new List<(TableRow Row, int OriginalIndex)>(rows.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            ordered.Add((rows[i], i));
        }

        if (!string.IsNullOrEmpty(sortKey))
        {
            string key = sortKey;
            ordered.Sort((a, b) =>
            {
                string sa = a.Row.Cells.TryGetValue(key, out var va) ? va ?? "" : "";
                string sb = b.Row.Cells.TryGetValue(key, out var vb) ? vb ?? "" : "";
                int cmp = CompareCellValues(sa, sb);
                if (cmp == 0)
                {
                    cmp = a.OriginalIndex.CompareTo(b.OriginalIndex);
                }
                return sortDesc ? -cmp : cmp;
            });
        }

        var headerCells = new NodeList(columns.Count);
        for (int ci = 0; ci < columns.Count; ci++)
        {
            var col = columns[ci];
            bool isSorted = string.Equals(sortKey, col.Key, StringComparison.Ordinal);

            if (col.Sortable)
            {
                string colKey = col.Key;
                var sortIcon = !isSorted
                    ? ArcIcons.ArrowUpDown
                    : (sortDesc ? ArcIcons.ArrowDown : ArcIcons.ArrowUp);

                var btn = new UIButton
                {
                    Class = ArcParts.Cn(
                        "flex-1 min-w-0 inline-flex items-center gap-1.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded",
                        col.AlignRight ? "justify-end text-right" : "justify-start text-left",
                        isSorted ? "text-foreground" : "text-secondary hover:text-foreground"),
                    OnClick = _ => ToggleSort(colKey),
                    Children =
                    [
                        new UIText(col.Header) { Class = "truncate" },
                        ArcParts.Glyph(sortIcon, ArcParts.Cn("size-3.5 shrink-0 pointer-events-none", isSorted ? "text-accent" : "opacity-50")),
                    ],
                };
                btn.Attributes["type"] = "button";
                headerCells.Add(btn);
            }
            else
            {
                headerCells.Add(new Div
                {
                    Class = ArcParts.Cn(
                        "flex-1 min-w-0 flex items-center text-xs font-medium text-secondary",
                        col.AlignRight ? "justify-end text-right" : "justify-start text-left"),
                    Children = [new UIText(col.Header) { Class = "truncate" }],
                });
            }
        }

        var headerRow = new Div
        {
            Role = Role.Row,
            Class = "flex items-center gap-4 border-b border-border bg-surface-muted/75 px-4 py-2.5",
            Children = headerCells,
        };
        headerRow.Attributes["data-slot"] = "arc-table-header";

        var bodyChildren = new NodeList(Math.Max(1, ordered.Count));
        if (ordered.Count == 0)
        {
            bodyChildren.Add(new Div
            {
                Class = "flex items-center justify-center px-4 py-10 text-sm text-muted",
                Children = [new UIText(EmptyText ?? "")],
            });
        }
        else
        {
            for (int ri = 0; ri < ordered.Count; ri++)
            {
                var (row, originalIndex) = ordered[ri];
                bool isSelected = selected == originalIndex;
                bool isStriped = Striped && (ri % 2 == 1);

                var cellNodes = new NodeList(columns.Count);
                for (int ci = 0; ci < columns.Count; ci++)
                {
                    var col = columns[ci];
                    Node content;
                    if (row.CellNodes is not null && row.CellNodes.TryGetValue(col.Key, out var customNode) && customNode is not null)
                    {
                        content = customNode;
                    }
                    else
                    {
                        string text = row.Cells.TryGetValue(col.Key, out var val) ? val ?? "" : "";
                        content = new UIText(text)
                        {
                            Class = ArcParts.Cn("truncate", col.AlignRight ? "tabular-nums" : null),
                        };
                    }

                    cellNodes.Add(new Div
                    {
                        Role = Role.Cell,
                        Class = ArcParts.Cn(
                            "flex-1 min-w-0 flex items-center text-sm text-foreground",
                            col.AlignRight ? "justify-end text-right" : "justify-start text-left"),
                        Children = [content],
                    });
                }

                int selectIdx = originalIndex;
                var rowEl = new Div
                {
                    Key = row.Id,
                    Role = Role.Row,
                    Class = ArcParts.Cn(
                        "flex items-center gap-4 border-b border-border-subtle last:border-b-0 px-4 py-3 transition-colors",
                        isSelected
                            ? "bg-accent-subtle"
                            : isStriped
                                ? "bg-surface-muted/35"
                                : "bg-transparent",
                        Hoverable && !isSelected ? "hover:bg-surface-muted/70" : null,
                        SelectedIndexChanged is not null || SelectedIndex.HasValue ? "cursor-pointer" : null),
                    OnClick = _ => SelectRow(selectIdx),
                    Children = cellNodes,
                };
                rowEl.Attributes["data-slot"] = "arc-table-row";
                if (isSelected)
                {
                    rowEl.Attributes["data-selected"] = "true";
                }
                bodyChildren.Add(rowEl);
            }
        }

        var tableRoot = new Div
        {
            Role = Role.Grid,
            Children =
            [
                headerRow,
                new Div
                {
                    Class = "flex flex-col",
                    Children = bodyChildren,
                },
            ],
        };

        return ArcParts.Style(
            tableRoot,
            "arc-table",
            "flex flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }

    private void ToggleSort(string key)
    {
        if (string.Equals(_sortKey.Peek(), key, StringComparison.Ordinal))
        {
            if (!_sortDesc.Peek())
            {
                _sortDesc.Value = true;
            }
            else
            {
                _sortKey.Value = null;
                _sortDesc.Value = false;
            }
        }
        else
        {
            _sortKey.Value = key;
            _sortDesc.Value = false;
        }
    }

    private void SelectRow(int index)
    {
        if (SelectedIndex is null)
        {
            _uncontrolledSelected.Value = index;
        }
        SelectedIndexChanged?.Invoke(index);
    }

    private static int CompareCellValues(string a, string b)
    {
        if (double.TryParse(a, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double da) &&
            double.TryParse(b, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double db))
        {
            return da.CompareTo(db);
        }

        return StringComparer.CurrentCultureIgnoreCase.Compare(a, b);
    }
}
