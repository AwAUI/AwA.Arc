using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Self-styled glyph buttons for <see cref="TreeTable"/>: rotating row chevrons and header expand-all toggle.
/// Mirrors <c>TKCode.Arc/Tables/TreeTable/TreeTableGlyphButton.cs</c>.
/// </summary>
internal static class TreeTableGlyphButton
{
    public static UIButton BuildChevron(
        bool expanded,
        TreeTablePalette palette,
        ArcMotionLevel motionLevel,
        Action<PointerEvent> onClick)
    {
        double extent = palette.ChevronExtent;
        string glyphStyle = motionLevel switch
        {
            ArcMotionLevel.Full => FormattableString.Invariant($"transform: rotate({(expanded ? 90 : 0)}deg); transition: transform 467ms var(--ease-arc-snappy);"),
            ArcMotionLevel.Reduced => FormattableString.Invariant($"transform: rotate({(expanded ? 90 : 0)}deg); transition: opacity 100ms ease;"),
            _ => FormattableString.Invariant($"transform: rotate({(expanded ? 90 : 0)}deg);"),
        };

        var glyph = ArcParts.Glyph(ArcIcons.ChevronRight, "size-3.5 arc-chevron pointer-events-none");
        glyph.Style = glyphStyle;

        var btn = new UIButton
        {
            Class = ArcParts.Cn(
                "inline-flex items-center justify-center rounded-[8px] shrink-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                motionLevel == ArcMotionLevel.Off ? null : "transition-colors",
                expanded ? "text-foreground hover:bg-foreground/8" : "text-muted hover:bg-foreground/8 hover:text-foreground"),
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0}px; height: {0:0}px;", extent),
            OnClick = onClick,
            Children = [glyph],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["tabindex"] = "-1";
        btn.Attributes["aria-label"] = expanded ? "Collapse row" : "Expand row";
        btn.Attributes["data-slot"] = "arc-tree-table-toggle";
        btn.Attributes["data-expanded"] = expanded ? "true" : "false";
        return btn;
    }

    public static UIButton BuildExpandAllToggle(
        bool everyOpen,
        ArcMotionLevel motionLevel,
        Action<PointerEvent> onClick)
    {
        SvgDocument icon = everyOpen ? ArcIcons.ChevronsDownUp : ArcIcons.ChevronsUpDown;
        string label = everyOpen ? "Collapse all" : "Expand all";

        var btn = new UIButton
        {
            Class = ArcParts.Cn(
                "inline-flex size-7 items-center justify-center rounded-[10px] shrink-0 text-muted hover:bg-foreground/8 hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                motionLevel == ArcMotionLevel.Off ? null : "transition-colors"),
            OnClick = onClick,
            Children = [ArcParts.Glyph(icon, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["title"] = label;
        btn.Attributes["data-slot"] = "arc-tree-table-expand-all";
        btn.Attributes["data-all-expanded"] = everyOpen ? "true" : "false";
        return btn;
    }
}

/// <summary>
/// Builds the sticky sortable header row for <see cref="TreeTable"/>, including the tri-state select-all checkbox,
/// the expand-all/collapse-all glyph toggle, and sortable column buttons with rotating sort indicators.
/// Mirrors <c>TKCode.Arc/Tables/TreeTable/TreeTableHeader.cs</c>.
/// </summary>
internal static class TreeTableHeader
{
    public static Div Build(
        IReadOnlyList<TreeTableColumn> columns,
        bool selectable,
        bool readOnly,
        TreeTableCheckState selectAllState,
        bool anyExpandable,
        bool everyOpen,
        string? activeSortKey,
        TreeTableSortDirection activeSortDir,
        TreeTablePalette palette,
        ArcMotionLevel motionLevel,
        Action onToggleSelectAll,
        Action onToggleExpandAll,
        Action<string> onToggleSort)
    {
        var headerCells = new NodeList(columns.Count + (selectable ? 1 : 0));

        if (selectable)
        {
            bool isChecked = selectAllState == TreeTableCheckState.Checked;
            bool isMixed = selectAllState == TreeTableCheckState.Indeterminate;
            var selectAllBtn = new UIButton
            {
                Disabled = readOnly,
                Class = ArcParts.Cn(
                    "inline-flex size-4 items-center justify-center rounded border outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    readOnly ? "cursor-default opacity-60" : "cursor-pointer",
                    motionLevel == ArcMotionLevel.Off ? null : "transition-colors",
                    isChecked || isMixed
                        ? "border-accent bg-accent text-accent-foreground"
                        : readOnly
                            ? "border-border-strong bg-surface"
                            : "border-border-strong bg-surface hover:border-foreground"),
                OnClick = readOnly ? null : _ => onToggleSelectAll(),
                Children = isChecked
                    ? [ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")]
                    : isMixed
                        ? [ArcParts.Glyph(ArcIcons.Minus, "size-3 pointer-events-none")]
                        : new NodeList(),
            };
            selectAllBtn.Attributes["type"] = "button";
            selectAllBtn.Attributes["role"] = "checkbox";
            selectAllBtn.Attributes["aria-checked"] = isChecked ? "true" : isMixed ? "mixed" : "false";
            selectAllBtn.Attributes["aria-label"] = isChecked ? "Deselect all rows" : "Select all rows";
            selectAllBtn.Attributes["data-slot"] = "arc-tree-table-select-all";
            if (readOnly)
            {
                selectAllBtn.Attributes["aria-disabled"] = "true";
                selectAllBtn.Attributes["data-readonly"] = "true";
            }
            if (isMixed)
            {
                selectAllBtn.Attributes["data-indeterminate"] = "true";
            }

            headerCells.Add(new Div
            {
                Class = "flex shrink-0 items-center justify-center",
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0}px;", palette.CheckColumnWidth),
                Children = [selectAllBtn],
            });
        }

        for (int c = 0; c < columns.Count; c++)
        {
            var col = columns[c];
            bool isTreeCol = c == 0;
            bool isSorted = string.Equals(activeSortKey, col.Key, StringComparison.Ordinal) && activeSortDir != TreeTableSortDirection.None;
            string alignClass = col.AlignRight ? "justify-end text-right" : "justify-start text-left";
            string flexClass = string.IsNullOrWhiteSpace(col.Width)
                ? (isTreeCol ? "flex-[1.6] min-w-[160px]" : "flex-1 min-w-[96px]")
                : "shrink-0";
            string? widthStyle = string.IsNullOrWhiteSpace(col.Width) ? null : "width: " + col.Width + ";";

            Node labelOrSortNode;
            if (col.Sortable)
            {
                string colKey = col.Key;
                bool isDescending = isSorted && activeSortDir == TreeTableSortDirection.Descending;
                string deg = isDescending ? "180deg" : "0deg";
                string translateY = isSorted ? "0px" : "2px";
                string glyphStyle = motionLevel switch
                {
                    ArcMotionLevel.Off => $"transform: translateY({translateY}) rotate({deg});",
                    ArcMotionLevel.Reduced => $"transform: translateY({translateY}) rotate({deg}); transition: opacity 120ms ease;",
                    _ => $"transform: translateY({translateY}) rotate({deg}); transition: transform 467ms var(--ease-arc-snappy), opacity 200ms var(--ease-arc-enter);",
                };

                var sortGlyph = new Span
                {
                    Key = "__tt-sort-glyph",
                    Class = ArcParts.Cn(
                        "inline-flex size-3.5 shrink-0 items-center justify-center pointer-events-none",
                        isSorted
                            ? "opacity-100 text-foreground"
                            : "opacity-0 text-muted group-hover:opacity-55 group-focus-visible:opacity-55"),
                    Style = glyphStyle,
                    Children = [ArcParts.Glyph(ArcIcons.ArrowUp, "size-3.5 shrink-0 pointer-events-none")],
                };
                sortGlyph.Attributes["aria-hidden"] = "true";
                sortGlyph.Attributes["data-slot"] = "arc-tree-table-sort-icon";
                sortGlyph.Attributes["data-direction"] = !isSorted ? "none" : (isDescending ? "desc" : "asc");

                var btnChildren = new NodeList(2);
                if (col.AlignRight)
                {
                    // 1:1 TKCode.Arc: arrow sits before the label on end-aligned columns
                    btnChildren.Add(sortGlyph);
                    btnChildren.Add(new UIText(col.Header) { Class = "truncate" });
                }
                else
                {
                    btnChildren.Add(new UIText(col.Header) { Class = "truncate" });
                    btnChildren.Add(sortGlyph);
                }

                var sortBtn = new UIButton
                {
                    Class = ArcParts.Cn(
                        "group inline-flex items-center gap-1.5 rounded-[10px] px-2 py-1 text-xs font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring hover:bg-foreground/6",
                        motionLevel == ArcMotionLevel.Off ? null : "transition-colors",
                        isSorted ? "text-foreground" : "text-secondary hover:text-foreground"),
                    OnClick = _ => onToggleSort(colKey),
                    Children = btnChildren,
                };
                sortBtn.Attributes["type"] = "button";
                sortBtn.Attributes["data-slot"] = "arc-tree-table-sort";
                sortBtn.Attributes["data-sort"] = isSorted ? activeSortDir.ToString().ToLowerInvariant() : "none";
                sortBtn.Attributes["aria-sort"] = isSorted
                    ? (activeSortDir == TreeTableSortDirection.Ascending ? "ascending" : "descending")
                    : "none";
                labelOrSortNode = sortBtn;
            }
            else
            {
                labelOrSortNode = new UIText(col.Header)
                {
                    Class = "truncate text-xs font-medium text-secondary",
                };
            }

            if (isTreeCol)
            {
                var treeHeaderChildren = new NodeList(2);
                if (anyExpandable)
                {
                    treeHeaderChildren.Add(TreeTableGlyphButton.BuildExpandAllToggle(
                        everyOpen,
                        motionLevel,
                        _ => onToggleExpandAll()));
                }
                treeHeaderChildren.Add(labelOrSortNode);

                var treeCell = new Div
                {
                    Class = ArcParts.Cn("flex items-center gap-1 min-w-0", alignClass, flexClass),
                    Style = string.Format(
                        CultureInfo.InvariantCulture,
                        "padding-left: {0:0}px; padding-right: {1:0}px;{2}",
                        Math.Max(6, palette.TreeCellMargin - 2),
                        palette.CellInlinePadding,
                        widthStyle is null ? "" : " " + widthStyle),
                    Children = treeHeaderChildren,
                };
                treeCell.Attributes["role"] = "columnheader";
                headerCells.Add(treeCell);
            }
            else
            {
                var cell = new Div
                {
                    Class = ArcParts.Cn("flex items-center min-w-0", alignClass, flexClass),
                    Style = string.Format(
                        CultureInfo.InvariantCulture,
                        "padding-left: {0:0}px; padding-right: {0:0}px;{1}",
                        palette.CellInlinePadding,
                        widthStyle is null ? "" : " " + widthStyle),
                    Children = [labelOrSortNode],
                };
                cell.Attributes["role"] = "columnheader";
                headerCells.Add(cell);
            }
        }

        var header = new Div
        {
            Role = Role.Row,
            Class = "sticky top-0 z-10 flex w-full items-center border-b border-border backdrop-blur-sm",
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "height: {0:0}px; background-color: {1};",
                palette.HeaderHeight,
                palette.HeaderBgCss),
            Children = headerCells,
        };
        header.Attributes["data-slot"] = "arc-tree-table-header";
        return header;
    }
}
