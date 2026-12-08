using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.DataGrid;

public sealed partial class DataGrid
{
    private Node BuildToolbar(
        DataGridStore store,
        DataGridView view,
        string searchQuery,
        Dictionary<string, DataGridFilter> filters,
        List<string> groupBy,
        HashSet<string> hiddenCols,
        Dictionary<string, DataGridPinSide> pinOverrides,
        DataGridDensity density,
        bool filterRowOpen,
        bool colsMenuOpen,
        bool groupMenuOpen,
        bool exportMenuOpen,
        bool findOpen)
    {
        var searchInput = new UIInput
        {
            Value = searchQuery,
            Placeholder = SearchPlaceholder,
            Class = "h-7 flex-1 min-w-0 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
            OnInput = e =>
            {
                _searchQuery.Value = e.Value;
                _scrollTop.Value = 0f;
                _cachedViewKey = int.MinValue;
            },
        };
        searchInput.Attributes["aria-label"] = "Search " + (Title ?? "data grid");

        var searchBox = new Div
        {
            Class = "flex h-8 w-[200px] items-center gap-2 overflow-hidden rounded-control border border-border-subtle bg-surface-muted/45 px-2.5 focus-within:border-border-strong focus-within:bg-surface transition-colors",
            Children =
            [
                ArcDataGridParts.Glyph(ArcIcons.Search, "size-3.5 text-muted shrink-0 pointer-events-none"),
                searchInput,
            ],
        };

        var leftGroup = new NodeList();
        if (!string.IsNullOrEmpty(Title))
        {
            leftGroup.Add(new UIText(Title)
            {
                Class = "text-xs font-semibold text-foreground pr-1",
            });
        }
        leftGroup.Add(searchBox);
        leftGroup.Add(new Div
        {
            Class = "inline-flex items-center gap-1 text-xs text-muted tabular-nums pl-1",
            Children =
            [
                new ArcRollingDigits { Text = view.FilteredRows.Count.ToString("N0", CultureInfo.InvariantCulture) },
                new UIText("rows"),
            ],
        });

        for (int g = 0; g < groupBy.Count; g++)
        {
            string gk = groupBy[g];
            string label = store.GetColumn(gk)?.Header ?? gk;
            var chip = new UIButton($"Group: {label} ×")
            {
                Key = "grp-" + gk,
                Class = "h-6 rounded-pill border border-accent/35 bg-accent-subtle px-2 text-[11px] font-medium text-accent cursor-pointer",
                OnClick = _ => RemoveGroupBy(gk),
            };
            chip.Attributes["type"] = "button";
            leftGroup.Add(chip);
        }

        // Right toolbar controls
        var undoBtn = new UIButton
        {
            Disabled = !store.CanUndo,
            Class = "inline-flex size-8 items-center justify-center rounded-control border-0 bg-transparent text-muted hover:bg-surface-muted hover:text-foreground disabled:opacity-30 transition-colors cursor-pointer outline-none",
            OnClick = _ => Undo(),
            Children = [ArcDataGridParts.Glyph(ArcIcons.RotateCcw)],
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["aria-label"] = "Undo";
        undoBtn.Attributes["data-slot"] = "arc-datagrid-undo";

        var redoBtn = new UIButton
        {
            Disabled = !store.CanRedo,
            Class = "inline-flex size-8 items-center justify-center rounded-control border-0 bg-transparent text-muted hover:bg-surface-muted hover:text-foreground disabled:opacity-30 transition-colors cursor-pointer outline-none",
            OnClick = _ => Redo(),
            Children = [ArcDataGridParts.Glyph(ArcIcons.RotateCw)],
        };
        redoBtn.Attributes["type"] = "button";
        redoBtn.Attributes["aria-label"] = "Redo";
        redoBtn.Attributes["data-slot"] = "arc-datagrid-redo";

        var findBtn = new UIButton
        {
            Class = ArcDataGridParts.Cn(
                "inline-flex size-8 items-center justify-center rounded-control border-0 transition-colors cursor-pointer outline-none",
                findOpen ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ =>
            {
                if (findOpen) CloseFind();
                else OpenFind();
            },
            Children = [ArcDataGridParts.Glyph(ArcIcons.ScanText)],
        };
        findBtn.Attributes["type"] = "button";
        findBtn.Attributes["aria-label"] = "Find and replace";

        int activeFilters = filters.Count;
        var filterBtn = new UIButton
        {
            Class = ArcDataGridParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-control border-0 px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none",
                filterRowOpen || activeFilters > 0 ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ => _filterRowOpen.Value = !_filterRowOpen.Peek(),
            Children =
            [
                ArcDataGridParts.Glyph(ArcIcons.ListFilter),
                new UIText(activeFilters > 0 ? $"Filter ({activeFilters})" : "Filter"),
            ],
        };
        filterBtn.Attributes["type"] = "button";
        filterBtn.Attributes["data-slot"] = "arc-datagrid-filter-toggle";

        // Group By dropdown trigger + menu
        var groupTrigger = new UIButton
        {
            Class = ArcDataGridParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-control border-0 px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none",
                groupMenuOpen || groupBy.Count > 0 ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ =>
            {
                _groupMenuOpen.Value = !_groupMenuOpen.Peek();
                _columnsMenuOpen.Value = false;
                _exportMenuOpen.Value = false;
            },
            Children =
            [
                ArcDataGridParts.Glyph(ArcIcons.Layers),
                new UIText("Group"),
            ],
        };
        groupTrigger.Attributes["type"] = "button";

        var groupContainerKids = new NodeList { groupTrigger };
        if (groupMenuOpen)
        {
            var gItems = new NodeList();
            for (int i = 0; i < store.ColumnCount; i++)
            {
                DataGridColumn col = store.Columns[i];
                bool isGrouped = groupBy.Contains(col.Key);
                var item = new UIButton
                {
                    Key = "gopt-" + col.Key,
                    Class = ArcDataGridParts.Cn(
                        "flex w-full items-center justify-between gap-2 rounded-[5px] border-0 px-2 py-1.5 text-left text-xs cursor-pointer",
                        isGrouped ? "bg-accent-subtle text-accent font-medium" : "bg-transparent text-foreground hover:bg-surface-muted"),
                    OnClick = _ => ToggleGroupBy(col.Key),
                    Children =
                    [
                        new UIText(col.Header),
                        isGrouped ? ArcDataGridParts.Glyph(ArcIcons.Check, "size-3 text-accent") : new Span(string.Empty),
                    ],
                };
                item.Attributes["type"] = "button";
                gItems.Add(item);
            }
            if (groupBy.Count > 0)
            {
                var clearGrp = new UIButton("Clear grouping")
                {
                    Class = "mt-1 flex w-full items-center justify-center rounded-[5px] border-t border-border-subtle pt-1.5 text-xs text-muted hover:text-foreground cursor-pointer",
                    OnClick = _ =>
                    {
                        _groupBy.Value = new List<string>();
                        _groupMenuOpen.Value = false;
                        _cachedViewKey = int.MinValue;
                        NotifyLayoutChanged();
                    },
                };
                clearGrp.Attributes["type"] = "button";
                gItems.Add(clearGrp);
            }
            groupContainerKids.Add(new Div
            {
                Class = "absolute right-0 top-full z-40 mt-1 flex min-w-[180px] flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-floating",
                Children = gItems,
            });
        }
        var groupWrapper = new Div { Class = "relative", Children = groupContainerKids };

        // Density switcher
        string densityLbl = density switch
        {
            DataGridDensity.Compact => "Compact",
            DataGridDensity.Comfortable => "Comfortable",
            _ => "Standard",
        };
        var densityBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1 rounded-control border-0 bg-transparent px-2 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => CycleDensity(),
            Children =
            [
                ArcDataGridParts.Glyph(ArcIcons.Rows2),
                new UIText(densityLbl),
            ],
        };
        densityBtn.Attributes["type"] = "button";
        densityBtn.Attributes["aria-label"] = "Row density: " + densityLbl;
        densityBtn.Attributes["data-slot"] = "arc-datagrid-density";

        // Columns visibility & pinning menu
        var colsTrigger = new UIButton
        {
            Class = ArcDataGridParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-control border-0 px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none",
                colsMenuOpen ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ =>
            {
                _columnsMenuOpen.Value = !_columnsMenuOpen.Peek();
                _groupMenuOpen.Value = false;
                _exportMenuOpen.Value = false;
            },
            Children =
            [
                ArcDataGridParts.Glyph(ArcIcons.Columns2),
                new UIText("Columns"),
            ],
        };
        colsTrigger.Attributes["type"] = "button";

        var colsWrapperKids = new NodeList { colsTrigger };
        if (colsMenuOpen)
        {
            var colItems = new NodeList();
            for (int i = 0; i < store.ColumnCount; i++)
            {
                DataGridColumn col = store.Columns[i];
                bool isHidden = hiddenCols.Contains(col.Key);
                DataGridPinSide pinSide = pinOverrides.TryGetValue(col.Key, out DataGridPinSide ov) ? ov : col.PinSide;

                var visBtn = new UIButton
                {
                    Class = "flex flex-1 items-center gap-1.5 border-0 bg-transparent text-left text-xs text-foreground cursor-pointer",
                    OnClick = _ => ToggleColumnVisibility(col.Key, store.ColumnCount),
                    Children =
                    [
                        ArcDataGridParts.Glyph(isHidden ? ArcIcons.EyeOff : ArcIcons.Eye, isHidden ? "size-3 text-muted" : "size-3 text-accent"),
                        new UIText(col.Header) { Class = isHidden ? "text-muted line-through" : "text-foreground" },
                    ],
                };
                visBtn.Attributes["type"] = "button";

                var pinLeftBtn = new UIButton("L")
                {
                    Class = ArcDataGridParts.Cn(
                        "size-5 rounded text-[10px] font-semibold border-0 cursor-pointer",
                        pinSide == DataGridPinSide.Left ? "bg-accent text-accent-foreground" : "bg-surface-muted text-muted hover:text-foreground"),
                    OnClick = _ => SetColumnPin(col.Key, pinSide == DataGridPinSide.Left ? DataGridPinSide.None : DataGridPinSide.Left),
                };
                pinLeftBtn.Attributes["type"] = "button";
                pinLeftBtn.Attributes["aria-label"] = "Pin left";

                var pinRightBtn = new UIButton("R")
                {
                    Class = ArcDataGridParts.Cn(
                        "size-5 rounded text-[10px] font-semibold border-0 cursor-pointer",
                        pinSide == DataGridPinSide.Right ? "bg-accent text-accent-foreground" : "bg-surface-muted text-muted hover:text-foreground"),
                    OnClick = _ => SetColumnPin(col.Key, pinSide == DataGridPinSide.Right ? DataGridPinSide.None : DataGridPinSide.Right),
                };
                pinRightBtn.Attributes["type"] = "button";
                pinRightBtn.Attributes["aria-label"] = "Pin right";

                colItems.Add(new Div
                {
                    Key = "cmenu-" + col.Key,
                    Class = "flex items-center justify-between gap-2 rounded-[5px] px-2 py-1 hover:bg-surface-muted/60",
                    Children =
                    [
                        visBtn,
                        new Div { Class = "flex items-center gap-0.5 shrink-0", Children = [pinLeftBtn, pinRightBtn] },
                    ],
                });
            }

            colsWrapperKids.Add(new Div
            {
                Class = "absolute right-0 top-full z-40 mt-1 flex min-w-[220px] max-h-[280px] flex-col overflow-y-auto rounded-panel border border-border bg-surface-raised p-1 shadow-floating",
                Children = colItems,
            });
        }
        var colsWrapper = new Div { Class = "relative", Children = colsWrapperKids };

        // Export dropdown
        var exportTrigger = new UIButton
        {
            Class = ArcDataGridParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-control border-0 px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none",
                exportMenuOpen ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ =>
            {
                _exportMenuOpen.Value = !_exportMenuOpen.Peek();
                _columnsMenuOpen.Value = false;
                _groupMenuOpen.Value = false;
            },
            Children =
            [
                ArcDataGridParts.Glyph(ArcIcons.Download),
                new UIText("Export"),
            ],
        };
        exportTrigger.Attributes["type"] = "button";

        var exportKids = new NodeList { exportTrigger };
        if (exportMenuOpen)
        {
            var csvBtn = MakeMenuAction("Export CSV", () => TriggerExport(DataGridExportFormat.Csv));
            var tsvBtn = MakeMenuAction("Export TSV", () => TriggerExport(DataGridExportFormat.Tsv));
            var jsonBtn = MakeMenuAction("Export JSON", () => TriggerExport(DataGridExportFormat.Json));
            var xlsxBtn = MakeMenuAction("Export XLSX", () => TriggerExport(DataGridExportFormat.Xlsx));
            exportKids.Add(new Div
            {
                Class = "absolute right-0 top-full z-40 mt-1 flex min-w-[140px] flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-floating",
                Children = [csvBtn, tsvBtn, jsonBtn, xlsxBtn],
            });
        }
        var exportWrapper = new Div { Class = "relative", Children = exportKids };

        var toolbar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle px-3 py-2",
            Children =
            [
                new Div { Class = "flex flex-wrap items-center gap-2", Children = leftGroup },
                new Div { Class = "flex items-center gap-1", Children = [undoBtn, redoBtn, findBtn, filterBtn, groupWrapper, densityBtn, colsWrapper, exportWrapper] },
            ],
        };
        toolbar.Attributes["data-slot"] = "arc-datagrid-toolbar";
        return toolbar;
    }

    private Node BuildFindBar(
        DataGridStore store,
        DataGridView view,
        string findQuery,
        string replaceDraft,
        bool matchCase,
        bool matchWhole)
    {
        var findInput = new UIInput
        {
            Value = findQuery,
            Placeholder = "Find in grid...",
            Class = "h-7 w-[180px] rounded-control border border-border-subtle bg-surface px-2 text-xs text-foreground outline-none focus:border-accent",
            OnInput = e => _findQuery.Value = e.Value,
            OnSubmit = _ => NavigateFind(next: true),
        };

        var replaceInput = new UIInput
        {
            Value = replaceDraft,
            Placeholder = "Replace with...",
            Class = "h-7 w-[160px] rounded-control border border-border-subtle bg-surface px-2 text-xs text-foreground outline-none focus:border-accent",
            OnInput = e => _replaceDraft.Value = e.Value,
        };

        int count = _findController.MatchCount;
        string matchLabel = count == 0
            ? (findQuery.Length > 0 ? "0 matches" : string.Empty)
            : FormattableString.Invariant($"{_findController.CurrentIndex + 1} of {count}");

        var prevBtn = MakeSmallIconBtn(ArcIcons.ChevronUp, "Previous match", () => NavigateFind(next: false));
        var nextBtn = MakeSmallIconBtn(ArcIcons.ChevronDown, "Next match", () => NavigateFind(next: true));

        var caseBtn = new UIButton("Aa")
        {
            Class = ArcDataGridParts.Cn(
                "h-7 rounded-control border px-2 text-xs font-medium cursor-pointer",
                matchCase ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-transparent text-muted hover:text-foreground"),
            OnClick = _ => _findMatchCase.Value = !_findMatchCase.Peek(),
        };
        caseBtn.Attributes["type"] = "button";

        var wholeBtn = new UIButton("Exact")
        {
            Class = ArcDataGridParts.Cn(
                "h-7 rounded-control border px-2 text-xs font-medium cursor-pointer",
                matchWhole ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-transparent text-muted hover:text-foreground"),
            OnClick = _ => _findMatchWholeCell.Value = !_findMatchWholeCell.Peek(),
        };
        wholeBtn.Attributes["type"] = "button";

        var replaceBtn = new UIButton("Replace")
        {
            Disabled = count == 0,
            Class = "h-7 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted disabled:opacity-40 cursor-pointer",
            OnClick = _ =>
            {
                if (_findController.ReplaceCurrent(store, view, _replaceDraft.Peek(), EffectiveCulture))
                {
                    _statusMessage.Value = "Replaced match";
                    BumpRevision();
                }
            },
        };
        replaceBtn.Attributes["type"] = "button";

        var replaceAllBtn = new UIButton("Replace all")
        {
            Disabled = count == 0,
            Class = "h-7 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted disabled:opacity-40 cursor-pointer",
            OnClick = _ =>
            {
                int replaced = _findController.ReplaceAll(store, view, _replaceDraft.Peek(), EffectiveCulture);
                _statusMessage.Value = $"Replaced {replaced} cells";
                BumpRevision();
            },
        };
        replaceAllBtn.Attributes["type"] = "button";

        var closeBtn = MakeSmallIconBtn(ArcIcons.X, "Close find bar", CloseFind);

        var bar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle bg-surface-muted/40 px-3 py-1.5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5",
                    Children = [findInput, prevBtn, nextBtn, caseBtn, wholeBtn, new UIText(matchLabel) { Class = "text-xs text-muted tabular-nums px-1" }],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children = [replaceInput, replaceBtn, replaceAllBtn, closeBtn],
                },
            ],
        };
        bar.Attributes["data-slot"] = "arc-datagrid-findbar";
        return bar;
    }

    private Node BuildSelectionActionBar(DataGridStore store, DataGridView view)
    {
        int count = _selection.SelectedRowIds.Count;
        var copyBtn = new UIButton("Copy rows")
        {
            Class = "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                string tsv = DataGridExporter.ExportToTsv(store, view, DataGridExportScope.Selected, _selection, includeHeaders: true, EffectiveCulture);
                CopyToClipboard(tsv, $"Copied {count} selected row(s)");
            },
        };
        copyBtn.Attributes["type"] = "button";

        var exportSelBtn = new UIButton("Export selected")
        {
            Class = "h-7 rounded-pill bg-foreground px-3 text-xs font-medium text-background hover:opacity-90 cursor-pointer",
            OnClick = _ =>
            {
                string csv = DataGridExporter.ExportToCsv(store, view, DataGridExportScope.Selected, _selection, includeHeaders: true, neutralizeFormulas: true, EffectiveCulture);
                OnExportText?.Invoke(DataGridExportFormat.Csv, csv);
                CopyToClipboard(csv, $"Exported {count} selected row(s)");
            },
        };
        exportSelBtn.Attributes["type"] = "button";

        var deleteBtn = new UIButton("Delete")
        {
            Class = "h-7 rounded-pill border border-danger/35 bg-danger-subtle px-2.5 text-xs font-medium text-danger hover:opacity-90 cursor-pointer",
            OnClick = _ =>
            {
                int deleted = store.RemoveRows(_selection.SelectedRowIds);
                _selection.ClearCheckedRows();
                _statusMessage.Value = $"Deleted {deleted} row(s)";
                BumpRevision();
            },
        };
        deleteBtn.Attributes["type"] = "button";

        var clearBtn = new UIButton("Clear")
        {
            Class = "h-7 rounded-pill border-0 bg-transparent px-2 text-xs text-muted hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                _selection.ClearCheckedRows();
                BumpRevision();
            },
        };
        clearBtn.Attributes["type"] = "button";

        return new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle bg-accent-subtle/35 px-3 py-1.5",
            Children =
            [
                new UIText($"{count} row(s) selected") { Class = "text-xs font-medium text-foreground tabular-nums" },
                new Div { Class = "flex items-center gap-1.5", Children = [copyBtn, exportSelBtn, deleteBtn, clearBtn] },
            ],
        };
    }

    private static UIButton MakeMenuAction(string label, Action onClick)
    {
        var btn = new UIButton(label)
        {
            Class = "flex w-full items-center justify-start rounded-[5px] border-0 bg-transparent px-2.5 py-1.5 text-left text-xs text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => onClick(),
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private static UIButton MakeSmallIconBtn(AwAUI.Svg.SvgDocument icon, string ariaLabel, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "inline-flex size-7 items-center justify-center rounded-control border-0 bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => onClick(),
            Children = [ArcDataGridParts.Glyph(icon, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        return btn;
    }

    private void TriggerExport(DataGridExportFormat format)
    {
        _exportMenuOpen.Value = false;
        switch (format)
        {
            case DataGridExportFormat.Csv:
                string csv = ExportCsv();
                OnExportText?.Invoke(format, csv);
                CopyToClipboard(csv, $"Exported {_currentView.FilteredRows.Count:N0} rows (CSV copied)");
                break;
            case DataGridExportFormat.Tsv:
                string tsv = ExportTsv();
                OnExportText?.Invoke(format, tsv);
                CopyToClipboard(tsv, $"Exported {_currentView.FilteredRows.Count:N0} rows (TSV copied)");
                break;
            case DataGridExportFormat.Json:
                string json = ExportJson();
                OnExportText?.Invoke(format, json);
                CopyToClipboard(json, $"Exported {_currentView.FilteredRows.Count:N0} rows (JSON copied)");
                break;
            case DataGridExportFormat.Xlsx:
                byte[] xlsx = ExportXlsx();
                OnExportXlsx?.Invoke(xlsx);
                _statusMessage.Value = $"Generated XLSX ({xlsx.Length:N0} bytes)";
                break;
        }
    }

    private void CycleDensity()
    {
        _density.Value = _density.Peek() switch
        {
            DataGridDensity.Compact => DataGridDensity.Standard,
            DataGridDensity.Standard => DataGridDensity.Comfortable,
            _ => DataGridDensity.Compact,
        };
        NotifyLayoutChanged();
    }

    private void ToggleColumnVisibility(string key, int totalColumns)
    {
        var next = new HashSet<string>(_hiddenCols.Peek(), StringComparer.Ordinal);
        if (!next.Remove(key) && totalColumns - next.Count > 1)
        {
            next.Add(key);
        }
        _hiddenCols.Value = next;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
    }

    private void SetColumnPin(string key, DataGridPinSide side)
    {
        var next = new Dictionary<string, DataGridPinSide>(_pinOverrides.Peek(), StringComparer.Ordinal)
        {
            [key] = side,
        };
        _pinOverrides.Value = next;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
    }

    private void ToggleGroupBy(string key)
    {
        var next = new List<string>(_groupBy.Peek());
        if (!next.Remove(key))
        {
            next.Add(key);
        }
        _groupBy.Value = next;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
    }

    private void RemoveGroupBy(string key)
    {
        var next = new List<string>(_groupBy.Peek());
        if (next.Remove(key))
        {
            _groupBy.Value = next;
            _cachedViewKey = int.MinValue;
            NotifyLayoutChanged();
        }
    }

    private void NavigateFind(bool next)
    {
        DataGridCellAddress? addr = next ? _findController.Next() : _findController.Previous();
        if (addr.HasValue)
        {
            _selection.SelectCell(addr.Value.Row, addr.Value.Column);
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
        }
    }
}
