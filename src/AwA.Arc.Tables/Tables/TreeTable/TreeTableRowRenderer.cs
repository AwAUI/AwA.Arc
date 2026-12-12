using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Renders a single realized <see cref="TreeTableLine"/> row with fixed <c>RowHeight</c>,
/// crisp vertical tree indent guide hairlines, rotating chevron, tri-state checkbox,
/// and OKLCH-tinted stripe/selection/hover surfaces.
/// Mirrors <c>TKCode.Arc/Tables/TreeTable/TreeTableRow.cs</c>.
/// </summary>
internal static class TreeTableRowRenderer
{
    public static Div BuildRow(
        TreeTableLine line,
        IReadOnlyList<TreeTableColumn> columns,
        bool selectable,
        TreeTableCheckState checkState,
        bool isFocused,
        bool isHovered,
        bool striped,
        bool showGuides,
        string? activeBranchId,
        TreeTablePalette palette,
        ArcMotionLevel motionLevel,
        Action<string, bool> onSetExpanded,
        Action<string> onToggleSelection,
        Action<TreeTableRow> onRowClick,
        Action<string, bool> onRowHover,
        Action<KeyEvent, int> onRowKeyDown,
        Ref<Element>? rowRef = null,
        bool isExiting = false)
    {
        var row = line.Row;
        int depth = line.Depth;
        bool hasChildren = line.HasChildren;
        bool isExpanded = line.Expanded;
        bool isSelected = checkState == TreeTableCheckState.Checked;
        bool isMixed = checkState == TreeTableCheckState.Indeterminate;
        bool isOddStripe = striped && (line.VisibleIndex & 1) == 1;
        int rowIndex = line.VisibleIndex;

        var rowCells = new NodeList(columns.Count + (selectable ? 1 : 0));

        if (selectable)
        {
            string rowId = row.Id;
            var cb = new UIButton
            {
                Disabled = row.Disabled,
                Class = ArcParts.Cn(
                    "inline-flex size-4 items-center justify-center rounded border cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40",
                    motionLevel == ArcMotionLevel.Off ? null : "transition-colors",
                    isSelected || isMixed
                        ? "border-accent bg-accent text-accent-foreground"
                        : "border-border-strong bg-surface hover:border-foreground"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    onToggleSelection(rowId);
                },
                Children = isSelected
                    ? [ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")]
                    : isMixed
                        ? [ArcParts.Glyph(ArcIcons.Minus, "size-3 pointer-events-none")]
                        : new NodeList(),
            };
            cb.Attributes["type"] = "button";
            cb.Attributes["tabindex"] = "-1";
            cb.Attributes["role"] = "checkbox";
            cb.Attributes["aria-checked"] = isSelected ? "true" : isMixed ? "mixed" : "false";
            cb.Attributes["aria-label"] = "Select " + row.Id;
            cb.Attributes["data-slot"] = "arc-tree-table-checkbox";
            if (isMixed)
            {
                cb.Attributes["data-indeterminate"] = "true";
            }

            rowCells.Add(new Div
            {
                Class = "flex shrink-0 items-center justify-center",
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0}px;", palette.CheckColumnWidth),
                Children = [cb],
            });
        }

        for (int c = 0; c < columns.Count; c++)
        {
            var col = columns[c];
            row.Cells.TryGetValue(col.Key, out string? cellText);
            cellText ??= "";
            string alignClass = col.AlignRight ? "justify-end text-right tabular-nums" : "justify-start text-left";
            string flexClass = string.IsNullOrWhiteSpace(col.Width)
                ? (c == 0 ? "flex-[1.6] min-w-[160px]" : "flex-1 min-w-[96px]")
                : "shrink-0";
            string? widthStyle = string.IsNullOrWhiteSpace(col.Width) ? null : "width: " + col.Width + ";";

            if (c == 0)
            {
                // Tree column: vertical indent guides + indented chevron + icon + label + badge
                int guideCount = showGuides ? Math.Min(depth, line.AncestorIds.Length) : 0;
                var treeCellChildren = new NodeList(guideCount + 4);

                for (int level = 0; level < guideCount; level++)
                {
                    bool isActiveGuide = activeBranchId is not null
                        && string.Equals(line.AncestorIds[level], activeBranchId, StringComparison.Ordinal);
                    double guideX = Math.Round(palette.TreeCellMargin + level * palette.IndentWidth + palette.ChevronExtent * 0.5);
                    var guide = new Div
                    {
                        Class = "pointer-events-none absolute top-0 bottom-0",
                        Style = string.Format(
                            CultureInfo.InvariantCulture,
                            "left: {0:0}px; width: 1px; background-color: {1};",
                            guideX,
                            isActiveGuide ? palette.GuideActiveColorCss : palette.GuideColorCss),
                    };
                    guide.Attributes["data-slot"] = "arc-tree-table-guide";
                    guide.Attributes["data-level"] = level.ToString(CultureInfo.InvariantCulture);
                    if (isActiveGuide)
                    {
                        guide.Attributes["data-active"] = "true";
                    }
                    treeCellChildren.Add(guide);
                }

                if (hasChildren)
                {
                    string rowId = row.Id;
                    bool nextExpanded = !isExpanded;
                    treeCellChildren.Add(TreeTableGlyphButton.BuildChevron(
                        isExpanded,
                        palette,
                        motionLevel,
                        e =>
                        {
                            e.StopPropagation();
                            onSetExpanded(rowId, nextExpanded);
                        }));
                }
                else
                {
                    treeCellChildren.Add(new Div
                    {
                        Class = "shrink-0",
                        Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0}px; height: {0:0}px;", palette.ChevronExtent),
                    });
                }

                if (row.Icon is not null)
                {
                    treeCellChildren.Add(ArcParts.Glyph(row.Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
                }

                treeCellChildren.Add(new UIText(cellText)
                {
                    Class = ArcParts.Cn("min-w-0 truncate text-sm", hasChildren ? "font-medium text-foreground" : "text-foreground"),
                });

                if (!string.IsNullOrEmpty(row.Badge))
                {
                    treeCellChildren.Add(new Span(row.Badge)
                    {
                        Class = "ml-1.5 inline-flex items-center rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-secondary shrink-0",
                    });
                }

                double padLeft = palette.TreeCellMargin + depth * palette.IndentWidth;
                string treeCellStyle = string.Format(
                    CultureInfo.InvariantCulture,
                    "height: {0:0}px; padding-left: {1:0}px; padding-right: {2:0}px;{3}",
                    palette.RowHeight,
                    padLeft,
                    palette.CellInlinePadding,
                    widthStyle is null ? "" : " " + widthStyle);

                var treeCell = new Div
                {
                    Class = ArcParts.Cn("relative flex items-center gap-1.5 min-w-0", flexClass),
                    Style = treeCellStyle,
                    Children = treeCellChildren,
                };
                treeCell.Attributes["role"] = "gridcell";
                rowCells.Add(treeCell);
            }
            else
            {
                var valueCell = new Div
                {
                    Class = ArcParts.Cn("flex items-center text-sm text-secondary min-w-0", alignClass, flexClass),
                    Style = string.Format(
                        CultureInfo.InvariantCulture,
                        "padding-left: {0:0}px; padding-right: {0:0}px;{1}",
                        palette.CellInlinePadding,
                        widthStyle is null ? "" : " " + widthStyle),
                    Children = [new UIText(cellText) { Class = "truncate" }],
                };
                valueCell.Attributes["role"] = "gridcell";
                rowCells.Add(valueCell);
            }
        }

        // Compute OKLCH row background (Selected > Hover > Stripe > Transparent)
        string? rowBgCss = null;
        if (isSelected)
        {
            rowBgCss = palette.SelectedBgCss;
        }
        else if (isHovered)
        {
            rowBgCss = isOddStripe ? palette.StripeHoverBgCss : palette.RowHoverBgCss;
        }
        else if (isOddStripe)
        {
            rowBgCss = palette.StripeBgCss;
        }

        string rowStyle = rowBgCss is not null
            ? string.Format(CultureInfo.InvariantCulture, "height: {0:0}px; background-color: {1};", palette.RowHeight, rowBgCss)
            : string.Format(CultureInfo.InvariantCulture, "height: {0:0}px;", palette.RowHeight);

        var currentRow = row;
        string currentRowId = row.Id;
        var rowNode = new Div
        {
            Key = currentRowId,
            Ref = rowRef,
            Role = isExiting ? Role.Presentation : Role.Row,
            TabIndex = isExiting ? -1 : 0,
            Class = ArcParts.Cn(
                "flex w-full items-center border-b border-border-subtle last:border-b-0 outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                motionLevel == ArcMotionLevel.Off ? null : "transition-colors",
                isExiting || row.Disabled ? "opacity-50 pointer-events-none" : "cursor-pointer",
                !isExiting && isFocused ? "ring-1 ring-inset ring-accent/45" : null),
            Style = rowStyle,
            OnClick = isExiting ? null : _ => onRowClick(currentRow),
            OnPointerEnter = isExiting ? null : _ => onRowHover(currentRowId, true),
            OnPointerLeave = isExiting ? null : _ => onRowHover(currentRowId, false),
            OnKeyDown = isExiting ? null : e => onRowKeyDown(e, rowIndex),
            Children = rowCells,
        };

        if (isExiting)
        {
            rowNode.Attributes["aria-hidden"] = "true";
            rowNode.Attributes["data-slot"] = "arc-tree-table-row-exiting";
            return rowNode;
        }
        rowNode.Attributes["data-slot"] = "arc-tree-table-row";
        rowNode.Attributes["data-row-id"] = currentRowId;
        rowNode.Attributes["data-depth"] = depth.ToString(CultureInfo.InvariantCulture);
        rowNode.Attributes["aria-level"] = (depth + 1).ToString(CultureInfo.InvariantCulture);
        rowNode.Attributes["aria-posinset"] = line.PositionInSet.ToString(CultureInfo.InvariantCulture);
        rowNode.Attributes["aria-setsize"] = line.SizeOfSet.ToString(CultureInfo.InvariantCulture);
        if (hasChildren)
        {
            rowNode.Attributes["aria-expanded"] = isExpanded ? "true" : "false";
        }
        if (isSelected)
        {
            rowNode.Attributes["data-selected"] = "true";
            rowNode.Attributes["aria-selected"] = "true";
        }
        if (isOddStripe)
        {
            rowNode.Attributes["data-striped"] = "true";
        }

        return rowNode;
    }
}
