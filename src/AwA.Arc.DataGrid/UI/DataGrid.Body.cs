using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.DataGrid;

public sealed partial class DataGrid
{
    private double GutterWidth => ShowCheckboxes || ShowRowNumbers ? 52.0 : 0.0;

    private Node BuildViewport(
        DataGridStore store,
        DataGridView view,
        DataGridViewportLayout layout,
        List<DataGridSort> sorts,
        Dictionary<string, DataGridFilter> filters,
        bool filterRowOpen,
        Dictionary<string, double> colWidths,
        Dictionary<string, DataGridPinSide> pinOverrides,
        HashSet<string> collapsedGroups,
        HashSet<string> flashedKeys,
        double viewHeight)
    {
        IReadOnlyList<DataGridColumn> visibleCols = view.VisibleColumns;
        double gutterW = GutterWidth;
        double totalW = gutterW + layout.TotalContentWidth;

        // Precompute sticky left & right offsets for pinned columns
        int leftPinCount = view.LeftPinnedColumns.Count;
        int rightPinCount = view.RightPinnedColumns.Count;
        int rightPinStart = visibleCols.Count - rightPinCount;

        var stickyLeft = new double[visibleCols.Count];
        var stickyRight = new double[visibleCols.Count];
        Array.Fill(stickyLeft, -1.0);
        Array.Fill(stickyRight, -1.0);

        double leftCursor = gutterW;
        for (int c = 0; c < leftPinCount; c++)
        {
            stickyLeft[c] = leftCursor;
            leftCursor += layout.ColumnWidths[c];
        }

        double rightCursor = 0.0;
        for (int c = visibleCols.Count - 1; c >= rightPinStart; c--)
        {
            stickyRight[c] = rightCursor;
            rightCursor += layout.ColumnWidths[c];
        }

        var scrollKids = new NodeList();

        // 1. Sticky Header + Optional Filter Row
        scrollKids.Add(BuildHeaderSection(
            store, view, layout, sorts, filters, filterRowOpen,
            gutterW, totalW, stickyLeft, stickyRight, leftPinCount, rightPinStart));

        // 2. Pinned Top Rows band
        if (view.TopPinnedRows.Count > 0)
        {
            var topNodes = new NodeList(view.TopPinnedRows.Count);
            for (int i = 0; i < view.TopPinnedRows.Count; i++)
            {
                topNodes.Add(BuildDataRow(
                    store, view, view.TopPinnedRows[i], displayRowIndex: i, rowNumber: i + 1,
                    layout, gutterW, stickyLeft, stickyRight, leftPinCount, rightPinStart,
                    flashedKeys, topPx: null, isPinnedBand: true));
            }
            var topBand = new Div
            {
                Class = "sticky top-[36px] z-20 flex w-full flex-col border-b-2 border-border bg-surface",
                Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
                Children = topNodes,
            };
            topBand.Attributes["data-slot"] = "arc-datagrid-pinned-top";
            scrollKids.Add(topBand);
        }

        // 3. Virtualized Scrollable Body
        scrollKids.Add(BuildVirtualizedBody(
            store, view, layout, gutterW, totalW, stickyLeft, stickyRight,
            leftPinCount, rightPinStart, collapsedGroups, flashedKeys));

        // 4. Pinned Bottom Rows band
        if (view.BottomPinnedRows.Count > 0)
        {
            int bottomStartDisplayIdx = view.DisplayRows.Count - view.BottomPinnedRows.Count;
            var bottomNodes = new NodeList(view.BottomPinnedRows.Count);
            for (int i = 0; i < view.BottomPinnedRows.Count; i++)
            {
                bottomNodes.Add(BuildDataRow(
                    store, view, view.BottomPinnedRows[i], displayRowIndex: bottomStartDisplayIdx + i,
                    rowNumber: bottomStartDisplayIdx + i + 1,
                    layout, gutterW, stickyLeft, stickyRight, leftPinCount, rightPinStart,
                    flashedKeys, topPx: null, isPinnedBand: true));
            }
            var bottomBand = new Div
            {
                Class = "sticky bottom-[36px] z-20 flex w-full flex-col border-t-2 border-border bg-surface",
                Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
                Children = bottomNodes,
            };
            bottomBand.Attributes["data-slot"] = "arc-datagrid-pinned-bottom";
            scrollKids.Add(bottomBand);
        }

        // 5. Sticky Totals Footer Row
        if (ShowTotals && view.FilteredRows.Count > 0)
        {
            scrollKids.Add(BuildTotalsRow(view, layout, gutterW, totalW, stickyLeft, stickyRight, leftPinCount, rightPinStart));
        }

        var viewport = new Div
        {
            TabIndex = 0,
            Class = "relative w-full overflow-auto outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant($"max-height: {viewHeight:0}px;"),
            OnScroll = e =>
            {
                // Horizontal scrolling does not virtualize columns (viewportWidth is Infinity); avoid rebuilding the entire grid on X scroll.
                // Vertical scrolling only needs to rebuild when approaching the edge of the already-rendered overscan window.
                double rowH = layout.RowHeight;
                if (rowH <= 0.0 || view.BodyLines.Count == 0)
                {
                    return;
                }
                double bufferPx = rowH * 2.0;
                double renderedTop = layout.FirstVisibleRow * rowH;
                double renderedBottom = (layout.LastVisibleRow + 1) * rowH;
                bool nearTop = layout.FirstVisibleRow > 0 && e.Offset.Y < renderedTop + bufferPx;
                bool nearBottom = layout.LastVisibleRow < view.BodyLines.Count - 1 && (e.Offset.Y + viewHeight) > renderedBottom - bufferPx;
                if (nearTop || nearBottom)
                {
                    _scrollTop.Value = e.Offset.Y;
                }
            },
            OnPointerUp = e => EndPointerInteractions(e, store, view),
            OnKeyDown = e => HandleGridKeyDown(e, store, view, (int)Math.Max(1, Math.Floor(viewHeight / layout.RowHeight))),
            Children = scrollKids,
        };
        viewport.Attributes["role"] = "grid";
        viewport.Attributes["aria-rowcount"] = view.DisplayRows.Count.ToString(CultureInfo.InvariantCulture);
        viewport.Attributes["aria-colcount"] = visibleCols.Count.ToString(CultureInfo.InvariantCulture);
        return viewport;
    }

    private Node BuildHeaderSection(
        DataGridStore store,
        DataGridView view,
        DataGridViewportLayout layout,
        List<DataGridSort> sorts,
        Dictionary<string, DataGridFilter> filters,
        bool filterRowOpen,
        double gutterW,
        double totalW,
        double[] stickyLeft,
        double[] stickyRight,
        int leftPinCount,
        int rightPinStart)
    {
        IReadOnlyList<DataGridColumn> visibleCols = view.VisibleColumns;
        var headerCells = new NodeList(visibleCols.Count + 1);

        if (gutterW > 0)
        {
            bool allChecked = view.FilteredRows.Count > 0 && _selection.SelectedRowIds.Count >= Math.Min(view.FilteredRows.Count, 500);
            var gutterHeadKids = new NodeList();
            if (ShowCheckboxes)
            {
                gutterHeadKids.Add(new Div
                {
                    Class = "inline-flex items-center justify-center",
                    OnPointerDown = e => e.StopPropagation(),
                    OnClick = e => e.StopPropagation(),
                    Children =
                    [
                        new Checkbox
                        {
                            Checked = allChecked,
                            CheckedChanged = check => ToggleSelectAllRows(view, check),
                        },
                    ],
                });
            }
            else
            {
                gutterHeadKids.Add(new Span("#") { Class = "text-[11px] font-medium text-muted" });
            }

            var gutterHead = new Div
            {
                Class = "sticky left-0 z-30 flex shrink-0 items-center justify-center border-r border-border-subtle bg-surface-muted/85 cursor-pointer",
                Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                OnClick = _ =>
                {
                    _selection.SelectAll(view.DisplayRows.Count, visibleCols.Count);
                    OnSelectionChanged?.Invoke(_selection);
                    BumpRevision();
                },
                Children = gutterHeadKids,
            };
            headerCells.Add(gutterHead);
        }

        for (int c = 0; c < visibleCols.Count; c++)
        {
            int colIdx = c;
            DataGridColumn col = visibleCols[c];
            double colW = layout.ColumnWidths[c];

            int sortIndex = -1;
            DataGridSortDirection sortDir = DataGridSortDirection.None;
            for (int s = 0; s < sorts.Count; s++)
            {
                if (string.Equals(sorts[s].Key, col.Key, StringComparison.Ordinal))
                {
                    sortIndex = s;
                    sortDir = sorts[s].Direction;
                    break;
                }
            }

            var motion = ArcThemeManager.Peek().MotionLevel;
            bool isSorted = sortDir != DataGridSortDirection.None;
            bool sortDesc = sortDir == DataGridSortDirection.Descending;

            var titleKids = new NodeList(3);
            var headerLabel = new UIText(col.Header)
            {
                Class = ArcDataGridParts.Cn("truncate text-xs font-semibold", isSorted ? "text-foreground" : "text-secondary"),
            };

            if (col.Sortable)
            {
                string deg = sortDesc ? "180deg" : "0deg";
                string scale = isSorted ? "1" : "0.8";
                string glyphStyle = motion == ArcMotionLevel.Off
                    ? $"transform: rotate({deg}) scale({scale});"
                    : motion == ArcMotionLevel.Reduced
                        ? $"transform: rotate({deg}) scale({scale}); transition: opacity 120ms ease;"
                        : $"transform: rotate({deg}) scale({scale}); transition: transform 467ms var(--ease-arc-snappy), opacity 160ms var(--ease-arc-standard);";

                var sortGlyph = new Span
                {
                    Key = "__dg-sort-glyph",
                    Class = ArcDataGridParts.Cn(
                        "inline-flex size-3.5 shrink-0 items-center justify-center pointer-events-none",
                        isSorted
                            ? "opacity-100 text-foreground"
                            : "opacity-0 text-muted group-hover/hdr:opacity-35"),
                    Style = glyphStyle,
                    Children = [ArcDataGridParts.Glyph(ArcIcons.ArrowUp, "size-3 shrink-0 pointer-events-none")],
                };
                sortGlyph.Attributes["aria-hidden"] = "true";
                sortGlyph.Attributes["data-slot"] = "arc-datagrid-sort-icon";
                sortGlyph.Attributes["data-direction"] = !isSorted ? "none" : (sortDesc ? "desc" : "asc");

                if (col.EffectiveAlign == DataGridAlign.Right)
                {
                    if (isSorted && sorts.Count > 1)
                    {
                        titleKids.Add(new Span((sortIndex + 1).ToString(CultureInfo.InvariantCulture))
                        {
                            Class = "text-[10px] font-semibold text-accent tabular-nums",
                        });
                    }
                    titleKids.Add(sortGlyph);
                    titleKids.Add(headerLabel);
                }
                else
                {
                    titleKids.Add(headerLabel);
                    titleKids.Add(sortGlyph);
                    if (isSorted && sorts.Count > 1)
                    {
                        titleKids.Add(new Span((sortIndex + 1).ToString(CultureInfo.InvariantCulture))
                        {
                            Class = "text-[10px] font-semibold text-accent tabular-nums",
                        });
                    }
                }
            }
            else
            {
                titleKids.Add(headerLabel);
            }

            var headerBtn = new UIButton
            {
                Class = ArcDataGridParts.Cn(
                    "group/hdr flex h-full flex-1 min-w-0 items-center gap-1 border-0 bg-transparent px-3 cursor-pointer outline-none",
                    AlignClass(col.EffectiveAlign)),
                OnPointerDown = e =>
                {
                    if (e.Button != PointerButtons.Left) return;
                    bool ctrl = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
                    bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
                    if (ctrl)
                    {
                        _selection.SelectColumn(colIdx, view.DisplayRows.Count, extend: false, additive: true);
                        OnSelectionChanged?.Invoke(_selection);
                        BumpRevision();
                        return;
                    }
                    if (col.Sortable)
                    {
                        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
                        {
                            _flipAnimator.CaptureBeforeReorder(_bodyRef.Current, fadeNewRows: true);
                        }
                        _sorts.Value = new List<DataGridSort>(DataGridSorting.ToggleSort(_sorts.Peek(), col.Key, multiSort: shift));
                        _cachedViewKey = int.MinValue;
                        NotifyLayoutChanged();
                    }
                },
                Children = titleKids,
            };
            headerBtn.Attributes["type"] = "button";

            // Resize handle on right edge of header cell
            var resizeHandle = new Div
            {
                Class = "absolute top-0 right-0 bottom-0 w-1.5 cursor-col-resize hover:bg-accent/60 transition-colors",
                OnPointerDown = e => BeginColumnResize(e, col.Key, colW),
                OnPointerMove = e => MoveColumnResize(e, col),
                OnPointerUp = e => EndColumnResize(e),
                OnPointerCancel = e => EndColumnResize(e),
            };
            resizeHandle.Attributes["data-slot"] = "arc-datagrid-resize-handle";

            string pinStyle = BuildStickyColStyle(colW, stickyLeft[c], stickyRight[c]);
            string pinClass = BuildStickyColClass(c, stickyLeft[c], stickyRight[c], leftPinCount, rightPinStart, isHeader: true);

            var cell = new Div
            {
                Key = "hdr-" + col.Key,
                Class = ArcDataGridParts.Cn(pinClass, "flex h-9 shrink-0 items-center border-r border-border-subtle/60 select-none"),
                Style = pinStyle,
                Children = [headerBtn, resizeHandle],
            };
            cell.Attributes["role"] = "columnheader";
            cell.Attributes["data-col-key"] = col.Key;
            headerCells.Add(cell);
        }

        var headerSectionKids = new NodeList
        {
            new Div
            {
                Class = "flex w-full items-stretch border-b border-border bg-surface-muted/85",
                Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
                Children = headerCells,
            },
        };

        if (filterRowOpen)
        {
            var filterCells = new NodeList(visibleCols.Count + 1);
            if (gutterW > 0)
            {
                filterCells.Add(new Div
                {
                    Class = "sticky left-0 z-30 flex shrink-0 items-center justify-center border-r border-border-subtle bg-surface",
                    Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                    Children = [ArcDataGridParts.Glyph(ArcIcons.Filter, "size-3 text-muted")],
                });
            }

            for (int c = 0; c < visibleCols.Count; c++)
            {
                DataGridColumn col = visibleCols[c];
                double colW = layout.ColumnWidths[c];
                string expr = filters.TryGetValue(col.Key, out DataGridFilter? f) ? (f.Expression ?? string.Empty) : string.Empty;
                bool invalid = col.Filterable && DataGridFilterExpression.IsInvalid(col.ColumnType, expr, EffectiveCulture);

                Node filterContent;
                if (col.Filterable)
                {
                    var finput = new UIInput
                    {
                        Value = expr,
                        Placeholder = col.IsNumeric ? ">100, 10..20" : col.ColumnType == DataGridColumnType.Date ? "2026-01.." : "Filter...",
                        Class = ArcDataGridParts.Cn(
                            "h-6 w-full min-w-0 rounded-[4px] border bg-surface px-1.5 text-[11px] text-foreground placeholder:text-muted outline-none",
                            invalid ? "border-danger text-danger" : "border-border-subtle focus:border-accent"),
                        OnInput = e => SetColumnFilter(col.Key, e.Value),
                    };
                    finput.Attributes["aria-label"] = "Filter " + col.Header;
                    filterContent = finput;
                }
                else
                {
                    filterContent = new Span(string.Empty);
                }

                filterCells.Add(new Div
                {
                    Key = "flt-" + col.Key,
                    Class = ArcDataGridParts.Cn(
                        BuildStickyColClass(c, stickyLeft[c], stickyRight[c], leftPinCount, rightPinStart, isHeader: false),
                        "flex h-8 shrink-0 items-center border-r border-border-subtle/60 bg-surface px-2"),
                    Style = BuildStickyColStyle(colW, stickyLeft[c], stickyRight[c]),
                    Children = [filterContent],
                });
            }

            headerSectionKids.Add(new Div
            {
                Class = "flex w-full items-stretch border-b border-border bg-surface",
                Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
                Children = filterCells,
            });
        }

        var stickyHeader = new Div
        {
            Class = "sticky top-0 z-30 flex w-full flex-col",
            Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
            Children = headerSectionKids,
        };
        stickyHeader.Attributes["data-slot"] = "arc-datagrid-header";
        return stickyHeader;
    }

    private Node BuildVirtualizedBody(
        DataGridStore store,
        DataGridView view,
        DataGridViewportLayout layout,
        double gutterW,
        double totalW,
        double[] stickyLeft,
        double[] stickyRight,
        int leftPinCount,
        int rightPinStart,
        HashSet<string> collapsedGroups,
        HashSet<string> flashedKeys)
    {
        if (view.BodyLines.Count == 0 && view.TopPinnedRows.Count == 0 && view.BottomPinnedRows.Count == 0)
        {
            return new Div
            {
                Class = "flex h-36 w-full flex-col items-center justify-center gap-1.5 text-xs text-muted",
                Children =
                [
                    ArcDataGridParts.Glyph(ArcIcons.Table, "size-5 text-muted/70"),
                    new UIText("No matching rows"),
                ],
            };
        }

        var motion = ArcThemeManager.Peek().MotionLevel;
        _flipAnimator.BeginBuild(isAbsolutePositioned: true);
        var bodyNodes = new NodeList(Math.Max(4, layout.VisibleRowCount + 4));

        // Render only the visible virtualized window [FirstVisibleRow..LastVisibleRow]
        for (int lineIdx = layout.FirstVisibleRow; lineIdx <= layout.LastVisibleRow && lineIdx < view.BodyLines.Count; lineIdx++)
        {
            DataGridViewLine line = view.BodyLines[lineIdx];
            double topPx = layout.RowTop(lineIdx);
            if (line.IsGroupHeader && line.Group is { } group)
            {
                bodyNodes.Add(BuildGroupHeaderRow(
                    view, group, layout, gutterW, totalW, stickyLeft, stickyRight,
                    leftPinCount, rightPinStart, collapsedGroups.Contains(group.Id), topPx));
            }
            else if (line.Row is { } row)
            {
                _flipAnimator.RegisterRow(row.Id, topPx);
                bodyNodes.Add(BuildDataRow(
                    store, view, row, line.DisplayRowIndex, line.RowNumber,
                    layout, gutterW, stickyLeft, stickyRight, leftPinCount, rightPinStart,
                    flashedKeys, topPx, isPinnedBand: false, rowRef: _flipAnimator.GetRowRef(row.Id)));
            }
        }

        _flipAnimator.EndBuild(Root, _bodyRef.Current, motion);

        // Fill preview dashed overlay & draggable fill handle corner square
        int topPinCount = view.TopPinnedRows.Count;
        if (_selection.PrimaryRange is { } primary && view.BodyLines.Count > 0 && view.VisibleColumns.Count > 0)
        {
            DataGridCellRange norm = primary.Normalize();
            int bodyMinR = norm.MinRow - topPinCount;
            int bodyMaxR = norm.MaxRow - topPinCount;
            if (!view.IsGrouped && bodyMinR >= 0 && bodyMaxR < view.BodyLines.Count && norm.MaxColumn < layout.ColumnWidths.Count)
            {
                if (_draggingFill && _fillTarget.HasValue)
                {
                    DataGridCellRange fillBounds = DataGridFillSeries.ComputeAxisLockedBounds(norm, _fillTarget.Value).Normalize();
                    int fMinR = Math.Clamp(fillBounds.MinRow - topPinCount, 0, view.BodyLines.Count - 1);
                    int fMaxR = Math.Clamp(fillBounds.MaxRow - topPinCount, 0, view.BodyLines.Count - 1);
                    int fMinC = Math.Clamp(fillBounds.MinColumn, 0, layout.ColumnWidths.Count - 1);
                    int fMaxC = Math.Clamp(fillBounds.MaxColumn, 0, layout.ColumnWidths.Count - 1);
                    double fx = gutterW + layout.ColumnLefts[fMinC];
                    double fy = fMinR * layout.RowHeight;
                    double fw = (layout.ColumnLefts[fMaxC] + layout.ColumnWidths[fMaxC]) - layout.ColumnLefts[fMinC];
                    double fh = (fMaxR - fMinR + 1) * layout.RowHeight;

                    bodyNodes.Add(new Div
                    {
                        Key = "__dg-fill-preview",
                        Class = "pointer-events-none absolute top-0 left-0 z-[24] rounded-[2px] border-[1.5px] border-dashed border-accent bg-accent-subtle/30",
                        Style = FormattableString.Invariant($"transform: translate3d({fx:0.##}px, {fy:0.##}px, 0); width: {fw:0.##}px; height: {fh:0.##}px;"),
                    });
                }

                // Draggable fill handle square at bottom-right corner of selection
                if (!_editSession.IsEditing && view.VisibleColumns[norm.MaxColumn].Editable)
                {
                    double hx = gutterW + layout.ColumnLefts[norm.MaxColumn] + layout.ColumnWidths[norm.MaxColumn] - 7.0;
                    double hy = (bodyMaxR + 1) * layout.RowHeight - 7.0;
                    var fillHandle = new Div
                    {
                        Key = "__dg-fill-handle",
                        Class = "absolute z-[28] flex size-[14px] items-center justify-center cursor-crosshair",
                        Style = FormattableString.Invariant($"left: {hx:0.##}px; top: {hy:0.##}px;"),
                        OnPointerDown = e => BeginFillDrag(e, norm.MaxRow, norm.MaxColumn),
                        Children =
                        [
                            new Div
                            {
                                Class = "pointer-events-none size-[8px] rounded-[1.5px] border-[1.5px] border-surface bg-accent shadow-sm",
                            },
                        ],
                    };
                    fillHandle.Attributes["data-slot"] = "arc-datagrid-fill-handle";
                    bodyNodes.Add(fillHandle);
                }
            }
        }

        return new Div
        {
            Ref = _bodyRef,
            Class = "relative w-full",
            Style = FormattableString.Invariant($"height: {layout.TotalContentHeight:0}px; min-width: {totalW:0}px;"),
            OnPointerMove = e => HandleBodyPointerMove(e, view, layout),
            OnPointerUp = e => EndPointerInteractions(e, store, view),
            OnPointerCancel = e => EndPointerInteractions(e, store, view),
            Children = bodyNodes,
        };
    }

    private Node BuildGroupHeaderRow(
        DataGridView view,
        DataGridGroupNode group,
        DataGridViewportLayout layout,
        double gutterW,
        double totalW,
        double[] stickyLeft,
        double[] stickyRight,
        int leftPinCount,
        int rightPinStart,
        bool isCollapsed,
        double topPx)
    {
        var cells = new NodeList(view.VisibleColumns.Count + 1);
        if (gutterW > 0)
        {
            cells.Add(new Div
            {
                Class = "sticky left-0 z-10 flex shrink-0 items-center justify-center border-r border-border-subtle bg-surface-muted/65",
                Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
            });
        }

        for (int c = 0; c < view.VisibleColumns.Count; c++)
        {
            DataGridColumn col = view.VisibleColumns[c];
            double colW = layout.ColumnWidths[c];
            Node inner;
            if (c == 0)
            {
                int indentPx = group.Level * 14;
                var toggleBtn = new UIButton
                {
                    Class = "flex w-full items-center gap-1.5 border-0 bg-transparent text-left text-xs font-semibold text-foreground cursor-pointer",
                    Style = indentPx > 0 ? FormattableString.Invariant($"padding-left: {indentPx}px;") : string.Empty,
                    OnClick = _ => ToggleGroupCollapsed(group.Id),
                    Children =
                    [
                        ArcDataGridParts.Glyph(isCollapsed ? ArcIcons.ChevronRight : ArcIcons.ChevronDown, "size-3.5 text-muted shrink-0"),
                        new UIText(group.DisplayLabel) { Class = "truncate" },
                        new Span(group.RowCount.ToString("N0", CultureInfo.InvariantCulture))
                        {
                            Class = "rounded-pill bg-surface px-1.5 py-0.5 text-[10px] font-medium text-muted tabular-nums",
                        },
                    ],
                };
                toggleBtn.Attributes["type"] = "button";
                inner = toggleBtn;
            }
            else if (group.Aggregates.TryGetValue(col.Key, out decimal? aggVal) && aggVal.HasValue)
            {
                DataGridAggregate aggKind = col.Aggregate != DataGridAggregate.None
                    ? col.Aggregate
                    : DataGridAggregates.DefaultFor(col.ColumnType);
                string formatted = DataGridValueFormat.FormatAggregate(aggVal.Value, col, aggKind, EffectiveCulture);
                inner = new UIText(formatted)
                {
                    Class = "truncate text-xs font-medium text-secondary tabular-nums",
                };
            }
            else
            {
                inner = new Span(string.Empty);
            }

            cells.Add(new Div
            {
                Key = "gc-" + col.Key,
                Class = ArcDataGridParts.Cn(
                    BuildStickyColClass(c, stickyLeft[c], stickyRight[c], leftPinCount, rightPinStart, isHeader: false),
                    "flex shrink-0 items-center bg-surface-muted/65 px-3",
                    AlignClass(col.EffectiveAlign)),
                Style = BuildStickyColStyle(colW, stickyLeft[c], stickyRight[c]),
                Children = [inner],
            });
        }

        var rowDiv = new Div
        {
            Key = "grp-row-" + group.Id,
            Class = "absolute inset-x-0 top-0 flex items-stretch border-b border-border-subtle bg-surface-muted/65",
            Style = FormattableString.Invariant($"height: {layout.RowHeight:0}px; min-width: {totalW:0}px; transform: translateY({topPx:0.##}px);"),
            Children = cells,
        };
        rowDiv.Attributes["data-slot"] = "arc-datagrid-group-row";
        return rowDiv;
    }

    private Node BuildDataRow(
        DataGridStore store,
        DataGridView view,
        DataGridRow row,
        int displayRowIndex,
        int rowNumber,
        DataGridViewportLayout layout,
        double gutterW,
        double[] stickyLeft,
        double[] stickyRight,
        int leftPinCount,
        int rightPinStart,
        HashSet<string> flashedKeys,
        double? topPx,
        bool isPinnedBand,
        Ref<Element>? rowRef = null)
    {
        bool isChecked = _selection.SelectedRowIds.Contains(row.Id);
        IReadOnlyList<DataGridColumn> visibleCols = view.VisibleColumns;
        var rowCells = new NodeList(visibleCols.Count + 1);

        if (gutterW > 0)
        {
            var gKids = new NodeList();
            if (ShowCheckboxes)
            {
                gKids.Add(new Div
                {
                    Class = "inline-flex items-center justify-center",
                    OnPointerDown = e => e.StopPropagation(),
                    OnClick = e => e.StopPropagation(),
                    Children =
                    [
                        new Checkbox
                        {
                            Checked = isChecked,
                            CheckedChanged = chk =>
                            {
                                _selection.SetRowChecked(row.Id, chk);
                                OnSelectionChanged?.Invoke(_selection);
                                BumpRevision();
                            },
                        },
                    ],
                });
            }
            if (ShowRowNumbers)
            {
                gKids.Add(new Span(rowNumber.ToString(CultureInfo.InvariantCulture))
                {
                    Class = "text-[11px] text-muted tabular-nums",
                });
            }

            var gutterCell = new Div
            {
                Class = ArcDataGridParts.Cn(
                    "sticky left-0 z-10 flex shrink-0 items-center justify-center gap-1 border-r border-border-subtle cursor-pointer",
                    isChecked ? "bg-accent-subtle/40" : "bg-surface"),
                Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                OnPointerDown = e =>
                {
                    if (e.Button != PointerButtons.Left) return;
                    bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
                    bool ctrl = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
                    _selection.SelectRow(displayRowIndex, visibleCols.Count, extend: shift, additive: ctrl);
                    OnSelectionChanged?.Invoke(_selection);
                    BumpRevision();
                },
                Children = gKids,
            };
            rowCells.Add(gutterCell);
        }

        for (int c = 0; c < visibleCols.Count; c++)
        {
            int colIdx = c;
            DataGridColumn col = visibleCols[c];
            double colW = layout.ColumnWidths[c];
            object? val = store.GetValue(row.Id, col.Key);
            string formatted = DataGridValueFormat.Format(val, col, EffectiveCulture);

            bool isSelected = _selection.ContainsCell(displayRowIndex, colIdx);
            bool isActive = _selection.ActiveCell is { } act && act.Row == displayRowIndex && act.Column == colIdx;
            bool isEditing = _editSession.IsEditing &&
                             string.Equals(_editSession.RowId, row.Id, StringComparison.Ordinal) &&
                             string.Equals(_editSession.ColumnKey, col.Key, StringComparison.Ordinal);
            bool isFlashed = flashedKeys.Contains(row.Id + ":" + col.Key);
            bool isFindCurrent = _findController.IsOpen && _findController.IsCurrentMatch(displayRowIndex, colIdx);
            bool isFindMatch = !isFindCurrent && _findController.IsOpen && _findController.IsMatch(displayRowIndex, colIdx);

            Node cellContent = isEditing
                ? BuildCellEditor(store, view, col, val)
                : BuildTypedCellContent(store, row, col, val, formatted, c == 0);

            string bgClass = isEditing
                ? "z-30 bg-surface"
                : isFindCurrent
                    ? "bg-warning-subtle"
                    : isFindMatch
                        ? "bg-warning-subtle/45"
                        : isFlashed
                            ? "arc-dg-cell-flash"
                            : isSelected
                                ? "bg-accent-subtle/25"
                                : string.Empty;

            var cellDiv = new Div
            {
                Key = col.Key,
                Class = ArcDataGridParts.Cn(
                    BuildStickyColClass(c, stickyLeft[c], stickyRight[c], leftPinCount, rightPinStart, isHeader: false),
                    isEditing
                        ? "relative flex shrink-0 items-center overflow-visible border-r border-border-subtle/40 px-3 cursor-cell select-none"
                        : "flex shrink-0 items-center overflow-hidden border-r border-border-subtle/40 px-3 cursor-cell select-none",
                    AlignClass(col.EffectiveAlign),
                    ArcDataGridParts.Cn(bgClass, isActive && !isEditing ? "ring-2 ring-inset ring-accent z-20" : null)),
                Style = BuildStickyColStyle(colW, stickyLeft[c], stickyRight[c]),
                OnPointerDown = e => HandleCellPointerDown(e, store, view, displayRowIndex, colIdx),
                OnPointerEnter = _ => HandleCellPointerEnter(displayRowIndex, colIdx),
                Children = [cellContent],
            };
            cellDiv.Attributes["role"] = "gridcell";
            cellDiv.Attributes["data-slot"] = "arc-datagrid-cell";
            cellDiv.Attributes["data-col-key"] = col.Key;
            rowCells.Add(cellDiv);
        }

        bool isEditingRow = _editSession.IsEditing && string.Equals(_editSession.RowId, row.Id, StringComparison.Ordinal);
        string stripeClass = Striped && (displayRowIndex % 2 == 1) ? "bg-surface-muted/25" : "bg-surface";
        string rowPosClass = topPx.HasValue
            ? "arc-dg-row absolute inset-x-0 top-0 flex items-stretch border-b border-border-subtle"
            : "arc-dg-row flex items-stretch border-b border-border-subtle";

        var rowEl = new Div
        {
            Key = row.Id,
            Ref = rowRef,
            Class = ArcDataGridParts.Cn(
                rowPosClass,
                isEditingRow ? (topPx.HasValue ? "z-40" : "relative z-40") : null,
                isChecked ? "bg-accent-subtle/30" : (isPinnedBand ? "bg-surface-muted/35" : stripeClass),
                "hover:bg-surface-muted/40"),
            Style = topPx.HasValue
                ? FormattableString.Invariant($"height: {layout.RowHeight:0}px; transform: translateY({topPx.Value:0.##}px);")
                : FormattableString.Invariant($"height: {layout.RowHeight:0}px;"),
            OnClick = _ => OnRowClick?.Invoke(row),
            Children = rowCells,
        };
        rowEl.Attributes["role"] = "row";
        rowEl.Attributes["data-slot"] = "arc-datagrid-row";
        return rowEl;
    }

    private Node BuildTypedCellContent(
        DataGridStore store,
        DataGridRow row,
        DataGridColumn col,
        object? value,
        string formatted,
        bool isFirstCol)
    {
        if (col.ColumnType == DataGridColumnType.Boolean)
        {
            bool flag = value is bool b && b;
            return new Div
            {
                Class = "inline-flex items-center justify-center",
                OnPointerDown = e => e.StopPropagation(),
                OnClick = e => e.StopPropagation(),
                Children =
                [
                    new Checkbox
                    {
                        Checked = flag,
                        Disabled = !col.Editable,
                        CheckedChanged = next =>
                        {
                            if (col.Editable)
                            {
                                store.SetCellValue(row.Id, col.Key, next, DataGridChangeReason.Edit);
                                BumpRevision();
                            }
                        },
                    },
                ],
            };
        }

        if (col.ColumnType == DataGridColumnType.Badge)
        {
            return BuildStatusBadge(formatted);
        }

        return new UIText(formatted)
        {
            Class = ArcDataGridParts.Cn(
                "truncate text-xs",
                isFirstCol ? "font-medium text-foreground" : "text-secondary",
                col.IsNumeric ? "tabular-nums font-medium text-foreground" : null),
        };
    }

    private Node BuildCellEditor(DataGridStore store, DataGridView view, DataGridColumn col, object? currentVal)
    {
        if (col.ColumnType == DataGridColumnType.Select && col.SelectOptions is { Count: > 0 } opts)
        {
            string currentStr = DataGridValueFormat.Format(currentVal, col, EffectiveCulture);
            var optNodes = new NodeList(opts.Count);
            for (int i = 0; i < opts.Count; i++)
            {
                string opt = opts[i];
                var btn = new UIButton(opt)
                {
                    Key = opt,
                    Class = ArcDataGridParts.Cn(
                        "flex w-full items-center justify-start rounded-[5px] border-0 px-2 py-1 text-left text-xs cursor-pointer",
                        string.Equals(opt, currentStr, StringComparison.OrdinalIgnoreCase)
                            ? "bg-accent-subtle text-accent font-medium"
                            : "bg-transparent text-foreground hover:bg-surface-muted"),
                    OnPointerDown = e => e.StopPropagation(),
                    OnClick = _ =>
                    {
                        _editSession.CommitValue(store, opt);
                        BumpRevision();
                    },
                };
                btn.Attributes["type"] = "button";
                optNodes.Add(btn);
            }
            return new Div
            {
                Class = "absolute top-full left-0 z-40 mt-0.5 flex min-w-[140px] flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-floating",
                OnPointerDown = e => e.StopPropagation(),
                Children = optNodes,
            };
        }

        bool invalid = !_editSession.Validation.IsValid;
        var input = new UIInput
        {
            Value = _editSession.DraftText,
            Class = ArcDataGridParts.Cn(
                "h-7 w-full min-w-0 rounded-[4px] border bg-surface px-1.5 text-xs text-foreground outline-none",
                invalid ? "border-danger arc-dg-shake" : "border-accent",
                col.EffectiveAlign == DataGridAlign.Right ? "text-right tabular-nums" : null),
            OnInput = e =>
            {
                _editSession.UpdateDraft(e.Value);
                BumpRevision();
            },
            OnSubmit = _ => CommitActiveEditAndMove(store, view, moveDown: true, moveRight: false),
            OnKeyDown = e =>
            {
                if (e.Key == "Escape")
                {
                    e.PreventDefault();
                    _editSession.Cancel();
                    BumpRevision();
                }
                else if (e.Key == "Tab")
                {
                    e.PreventDefault();
                    bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
                    CommitActiveEditAndMove(store, view, moveDown: false, moveRight: !shift, moveLeft: shift);
                }
            },
        };
        input.Attributes["aria-label"] = "Edit " + col.Header;

        if (!invalid)
        {
            return input;
        }

        return new Div
        {
            Class = "relative flex w-full flex-col",
            Children =
            [
                input,
                new Div
                {
                    Class = "absolute top-full left-0 z-40 mt-0.5 whitespace-nowrap rounded border border-danger/40 bg-danger-subtle px-2 py-0.5 text-[11px] font-medium text-danger shadow-raised",
                    Children = [new UIText(_editSession.Validation.ErrorMessage ?? "Invalid value")],
                },
            ],
        };
    }

    private Node BuildTotalsRow(
        DataGridView view,
        DataGridViewportLayout layout,
        double gutterW,
        double totalW,
        double[] stickyLeft,
        double[] stickyRight,
        int leftPinCount,
        int rightPinStart)
    {
        var cells = new NodeList(view.VisibleColumns.Count + 1);
        if (gutterW > 0)
        {
            cells.Add(new Div
            {
                Class = "sticky left-0 z-30 flex shrink-0 items-center justify-center border-r border-border-subtle bg-surface",
                Style = FormattableString.Invariant($"flex: 0 0 {gutterW:0}px; width: {gutterW:0}px;"),
                Children = [new Span("Σ") { Class = "text-xs font-semibold text-muted" }],
            });
        }

        for (int c = 0; c < view.VisibleColumns.Count; c++)
        {
            DataGridColumn col = view.VisibleColumns[c];
            double colW = layout.ColumnWidths[c];
            Node content;

            if (view.Totals.TryGetValue(col.Key, out decimal? aggVal) && aggVal.HasValue)
            {
                DataGridAggregate aggKind = col.Aggregate != DataGridAggregate.None
                    ? col.Aggregate
                    : DataGridAggregates.DefaultFor(col.ColumnType);
                string prefix = aggKind switch
                {
                    DataGridAggregate.Avg => "Avg",
                    DataGridAggregate.Min => "Min",
                    DataGridAggregate.Max => "Max",
                    DataGridAggregate.Count => "Cnt",
                    _ => "Sum",
                };
                string formatted = DataGridValueFormat.FormatAggregate(aggVal.Value, col, aggKind, EffectiveCulture);
                content = new Div
                {
                    Class = "inline-flex items-center gap-1.5 text-xs font-medium tabular-nums text-foreground",
                    Children =
                    [
                        new Span(prefix) { Class = "text-[11px] font-normal text-muted" },
                        new ArcRollingDigits { Text = formatted },
                    ],
                };
            }
            else if (c == 0)
            {
                content = new Div
                {
                    Class = "inline-flex items-center gap-1 text-xs font-medium text-muted tabular-nums",
                    Children =
                    [
                        new ArcRollingDigits { Text = view.FilteredRows.Count.ToString("N0", CultureInfo.InvariantCulture) },
                        new UIText("rows"),
                    ],
                };
            }
            else
            {
                content = new Span(string.Empty);
            }

            var totCell = new Div
            {
                Key = "tot-" + col.Key,
                Class = ArcDataGridParts.Cn(
                    BuildStickyColClass(c, stickyLeft[c], stickyRight[c], leftPinCount, rightPinStart, isHeader: false),
                    "flex h-9 shrink-0 items-center overflow-hidden bg-surface px-3",
                    AlignClass(col.EffectiveAlign)),
                Style = BuildStickyColStyle(colW, stickyLeft[c], stickyRight[c]),
                Children = [content],
            };
            totCell.Attributes["data-col-key"] = col.Key;
            cells.Add(totCell);
        }

        var row = new Div
        {
            Class = "sticky bottom-0 z-20 flex w-full items-stretch border-t border-border bg-surface",
            Style = FormattableString.Invariant($"min-width: {totalW:0}px;"),
            Children = cells,
        };
        row.Attributes["data-slot"] = "arc-datagrid-totals";
        return row;
    }

    private static string AlignClass(DataGridAlign align) => align switch
    {
        DataGridAlign.Right => "justify-end text-right",
        DataGridAlign.Center => "justify-center text-center",
        _ => "justify-start text-left",
    };

    private static string BuildStickyColStyle(double colW, double leftOffset, double rightOffset)
    {
        if (leftOffset >= 0.0)
        {
            return FormattableString.Invariant($"flex: 0 0 {colW:0}px; width: {colW:0}px; left: {leftOffset:0}px;");
        }
        if (rightOffset >= 0.0)
        {
            return FormattableString.Invariant($"flex: 0 0 {colW:0}px; width: {colW:0}px; right: {rightOffset:0}px;");
        }
        return FormattableString.Invariant($"flex: 0 0 {colW:0}px; width: {colW:0}px;");
    }

    private static string BuildStickyColClass(
        int colIdx,
        double leftOffset,
        double rightOffset,
        int leftPinCount,
        int rightPinStart,
        bool isHeader)
    {
        string z = isHeader ? "z-30 bg-surface-muted/95" : "z-10 bg-surface";
        if (leftOffset >= 0.0)
        {
            string edge = colIdx == leftPinCount - 1 ? "border-r border-border arc-dg-pin-left-edge" : string.Empty;
            return ArcDataGridParts.Cn("sticky", z, edge);
        }
        if (rightOffset >= 0.0)
        {
            string edge = colIdx == rightPinStart ? "border-l border-border arc-dg-pin-right-edge" : string.Empty;
            return ArcDataGridParts.Cn("sticky", z, edge);
        }
        return "relative";
    }

    private static Node BuildStatusBadge(string value)
    {
        BadgeVariant variant = BadgeVariant.Secondary;
        if (value.Equals("active", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("healthy", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("paid", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("done", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("live", StringComparison.OrdinalIgnoreCase))
        {
            variant = BadgeVariant.Success;
        }
        else if (value.Equals("committed", StringComparison.OrdinalIgnoreCase) ||
                 value.Equals("in progress", StringComparison.OrdinalIgnoreCase))
        {
            variant = BadgeVariant.Accent;
        }
        else if (value.Equals("pending", StringComparison.OrdinalIgnoreCase) ||
                 value.Equals("review", StringComparison.OrdinalIgnoreCase) ||
                 value.Equals("warning", StringComparison.OrdinalIgnoreCase))
        {
            variant = BadgeVariant.Warning;
        }
        else if (value.Equals("failed", StringComparison.OrdinalIgnoreCase) ||
                 value.Equals("blocked", StringComparison.OrdinalIgnoreCase) ||
                 value.Equals("error", StringComparison.OrdinalIgnoreCase))
        {
            variant = BadgeVariant.Danger;
        }

        return new Badge { Variant = variant, ShowDot = true, Children = [new UIText(value)] };
    }
}
