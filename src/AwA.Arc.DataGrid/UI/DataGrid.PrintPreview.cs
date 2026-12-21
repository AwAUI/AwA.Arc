using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.DataGrid;

public sealed partial class DataGrid
{
    public void OpenPrintPreview(DataGridExportScope? scope = null)
    {
        DataGridPrintOptions opts = (PrintOptions ?? new DataGridPrintOptions()).Clone();
        opts.Title = string.IsNullOrWhiteSpace(opts.Title) ? (Title ?? "DataGrid Report") : opts.Title;
        opts.Scope = scope ?? _exportScope.Peek();
        _printOptionsDraft.Value = opts;
        _printPreviewPage.Value = 0;
        _printPreviewOpen.Value = true;
        _exportMenuOpen.Value = false;
    }

    public void ClosePrintPreview() => _printPreviewOpen.Value = false;

    private Node BuildPrintPreviewOverlay(DataGridStore store, DataGridView view)
    {
        DataGridPrintOptions opts = _printOptionsDraft.Value;
        (IReadOnlyList<DataGridColumn> cols, IReadOnlyList<DataGridRow> rows) =
            DataGridExporter.ResolveScope(store, view, opts.Scope, _selection);

        int rowsPerPage = opts.ComputeRowsPerPage();
        int totalPages = Math.Max(1, (int)Math.Ceiling(rows.Count / (double)rowsPerPage));
        int pageIdx = Math.Clamp(_printPreviewPage.Value, 0, totalPages - 1);
        int startRow = pageIdx * rowsPerPage;
        int endRow = Math.Min(rows.Count, startRow + rowsPerPage);

        Node MakeOptionBtn(string label, bool active, Action onClick)
        {
            var b = new UIButton(label)
            {
                Class = ArcDataGridParts.Cn(
                    "h-7 rounded-control border px-2 text-[11px] font-medium cursor-pointer",
                    active ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-surface text-secondary hover:text-foreground"),
                OnClick = _ => onClick(),
            };
            b.Attributes["type"] = "button";
            return b;
        }

        void UpdateOpts(Action<DataGridPrintOptions> mutate)
        {
            DataGridPrintOptions next = _printOptionsDraft.Peek().Clone();
            mutate(next);
            _printOptionsDraft.Value = next;
            _printPreviewPage.Value = 0;
        }

        // Scope selector
        var scopeRow = new Div
        {
            Class = "flex items-center gap-1",
            Children =
            [
                new UIText("Scope:") { Class = "text-[11px] text-muted pr-1" },
                MakeOptionBtn("All", opts.Scope == DataGridExportScope.All, () => UpdateOpts(o => o.Scope = DataGridExportScope.All)),
                MakeOptionBtn("Filtered", opts.Scope == DataGridExportScope.Filtered, () => UpdateOpts(o => o.Scope = DataGridExportScope.Filtered)),
                MakeOptionBtn($"Selected ({_selection.SelectedRowIds.Count})", opts.Scope == DataGridExportScope.Selected, () => UpdateOpts(o => o.Scope = DataGridExportScope.Selected)),
            ],
        };

        var paperRow = new Div
        {
            Class = "flex items-center gap-1",
            Children =
            [
                new UIText("Paper:") { Class = "text-[11px] text-muted pr-1" },
                MakeOptionBtn("A4", opts.PageSize == DataGridPageSize.A4, () => UpdateOpts(o => o.PageSize = DataGridPageSize.A4)),
                MakeOptionBtn("Letter", opts.PageSize == DataGridPageSize.Letter, () => UpdateOpts(o => o.PageSize = DataGridPageSize.Letter)),
                MakeOptionBtn("Legal", opts.PageSize == DataGridPageSize.Legal, () => UpdateOpts(o => o.PageSize = DataGridPageSize.Legal)),
                MakeOptionBtn("Landscape", opts.Orientation == DataGridPageOrientation.Landscape, () => UpdateOpts(o => o.Orientation = DataGridPageOrientation.Landscape)),
                MakeOptionBtn("Portrait", opts.Orientation == DataGridPageOrientation.Portrait, () => UpdateOpts(o => o.Orientation = DataGridPageOrientation.Portrait)),
            ],
        };

        var togglesRow = new Div
        {
            Class = "flex flex-wrap items-center gap-3",
            Children =
            [
                new Checkbox { Checked = opts.RepeatHeaders, Label = "Repeat headers", CheckedChanged = v => UpdateOpts(o => o.RepeatHeaders = v) },
                new Checkbox { Checked = opts.ShowGridLines, Label = "Gridlines", CheckedChanged = v => UpdateOpts(o => o.ShowGridLines = v) },
                new Checkbox { Checked = opts.ShowTotals, Label = "Totals", CheckedChanged = v => UpdateOpts(o => o.ShowTotals = v) },
                new Checkbox { Checked = opts.ShowPageNumbers, Label = "Page numbers", CheckedChanged = v => UpdateOpts(o => o.ShowPageNumbers = v) },
            ],
        };

        // Preview table sheet
        var sheetRows = new NodeList();
        if (!string.IsNullOrWhiteSpace(opts.Title) && pageIdx == 0)
        {
            sheetRows.Add(new UIText(opts.Title) { Class = "pb-2 text-sm font-semibold text-foreground" });
        }

        if (cols.Count > 0 && (pageIdx == 0 || opts.RepeatHeaders))
        {
            var hCells = new NodeList(cols.Count);
            for (int c = 0; c < cols.Count; c++)
            {
                hCells.Add(new Div
                {
                    Class = ArcDataGridParts.Cn(
                        "flex-1 min-w-[60px] px-2 py-1 text-[10px] font-semibold text-foreground bg-surface-muted/80",
                        opts.ShowGridLines ? "border border-border-subtle" : null,
                        AlignClass(cols[c].EffectiveAlign)),
                    Children = [new UIText(cols[c].Header) { Class = "truncate" }],
                });
            }
            sheetRows.Add(new Div { Class = "flex w-full", Children = hCells });
        }

        for (int r = startRow; r < endRow; r++)
        {
            DataGridRow row = rows[r];
            var rCells = new NodeList(cols.Count);
            for (int c = 0; c < cols.Count; c++)
            {
                DataGridColumn col = cols[c];
                string text = store.GetFormattedValue(row.Id, col.Key, EffectiveCulture);
                rCells.Add(new Div
                {
                    Class = ArcDataGridParts.Cn(
                        "flex-1 min-w-[60px] px-2 py-0.5 text-[10px] text-secondary",
                        opts.ShowGridLines ? "border border-border-subtle/70" : null,
                        AlignClass(col.EffectiveAlign)),
                    Children = [new UIText(text) { Class = "truncate" }],
                });
            }
            sheetRows.Add(new Div { Key = "pp-" + row.Id, Class = "flex w-full", Children = rCells });
        }

        if (opts.ShowTotals && pageIdx == totalPages - 1 && opts.Scope != DataGridExportScope.Selected && view.Totals.Count > 0 && rows.Count > 0)
        {
            var tCells = new NodeList(cols.Count);
            for (int c = 0; c < cols.Count; c++)
            {
                DataGridColumn col = cols[c];
                string txt = string.Empty;
                if (view.Totals.TryGetValue(col.Key, out decimal? val) && val.HasValue)
                {
                    DataGridAggregate aggKind = col.Aggregate != DataGridAggregate.None ? col.Aggregate : DataGridAggregates.DefaultFor(col.ColumnType);
                    txt = DataGridValueFormat.FormatAggregate(val.Value, col, aggKind, EffectiveCulture);
                }
                else if (c == 0)
                {
                    txt = $"Total ({rows.Count})";
                }
                tCells.Add(new Div
                {
                    Class = ArcDataGridParts.Cn(
                        "flex-1 min-w-[60px] bg-surface-muted/60 px-2 py-1 text-[10px] font-semibold text-foreground",
                        opts.ShowGridLines ? "border border-border-subtle" : null,
                        AlignClass(col.EffectiveAlign)),
                    Children = [new UIText(txt) { Class = "truncate tabular-nums" }],
                });
            }
            sheetRows.Add(new Div { Class = "flex w-full", Children = tCells });
        }

        if (opts.ShowPageNumbers)
        {
            sheetRows.Add(new Div
            {
                Class = "flex justify-end pt-2",
                Children = [new UIText($"Page {pageIdx + 1} of {totalPages}") { Class = "text-[10px] text-muted tabular-nums" }],
            });
        }

        var prevBtn = new UIButton("Prev")
        {
            Disabled = pageIdx <= 0,
            Class = "h-7 rounded-control border border-border bg-surface px-2.5 text-xs disabled:opacity-40 cursor-pointer",
            OnClick = _ => _printPreviewPage.Value = Math.Max(0, pageIdx - 1),
        };
        prevBtn.Attributes["type"] = "button";

        var nextBtn = new UIButton("Next")
        {
            Disabled = pageIdx >= totalPages - 1,
            Class = "h-7 rounded-control border border-border bg-surface px-2.5 text-xs disabled:opacity-40 cursor-pointer",
            OnClick = _ => _printPreviewPage.Value = Math.Min(totalPages - 1, pageIdx + 1),
        };
        nextBtn.Attributes["type"] = "button";

        var exportHtmlBtn = new UIButton("Export HTML")
        {
            Class = "h-7 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                string html = DataGridExporter.ExportToHtml(store, view, opts.Scope, _selection, opts, EffectiveCulture);
                OnExportText?.Invoke(DataGridExportFormat.Html, html);
                CopyToClipboard(html, $"Exported HTML ({rows.Count} rows)");
            },
        };
        exportHtmlBtn.Attributes["type"] = "button";

        var exportPdfBtn = new UIButton("Export PDF")
        {
            Class = "h-7 rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
            OnClick = _ =>
            {
                byte[] pdf = DataGridExporter.ExportToPdf(store, view, opts.Scope, _selection, opts, EffectiveCulture);
                OnExportPdf?.Invoke(pdf);
                _statusMessage.Value = $"Generated PDF ({pdf.Length:N0} bytes)";
            },
        };
        exportPdfBtn.Attributes["type"] = "button";

        var printBtn = new UIButton("Print")
        {
            Class = "h-7 rounded-control border border-border bg-foreground px-3 text-xs font-medium text-background hover:opacity-90 cursor-pointer",
            OnClick = _ =>
            {
                OnPrintRequested?.Invoke(opts.Clone());
                _statusMessage.Value = $"Sent {rows.Count} row(s) to print";
            },
        };
        printBtn.Attributes["type"] = "button";

        var modal = new Div
        {
            Class = "flex max-h-[90%] w-full max-w-[860px] flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4 shadow-floating",
            OnClick = e => e.StopPropagation(),
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between border-b border-border-subtle pb-2",
                    Children =
                    [
                        new UIText("Print preview & page setup") { Class = "text-sm font-semibold text-foreground" },
                        MakeSmallIconBtn(ArcIcons.X, "Close print preview", ClosePrintPreview),
                    ],
                },
                new Div { Class = "flex flex-col gap-2", Children = [scopeRow, paperRow, togglesRow] },
                new Div
                {
                    Class = "flex-1 min-h-[200px] overflow-auto rounded-control border border-border bg-surface p-3",
                    Children = sheetRows,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children = [prevBtn, new UIText($"Page {pageIdx + 1} / {totalPages}  ·  {rows.Count:N0} rows") { Class = "text-xs text-muted tabular-nums px-1" }, nextBtn],
                        },
                        new Div { Class = "flex items-center gap-1.5", Children = [exportHtmlBtn, exportPdfBtn, printBtn] },
                    ],
                },
            ],
        };

        var overlay = new Div
        {
            Class = "absolute inset-0 z-50 flex items-center justify-center bg-scrim/45 p-4",
            OnClick = _ => ClosePrintPreview(),
            Children = [modal],
        };
        overlay.Attributes["role"] = "dialog";
        overlay.Attributes["aria-modal"] = "true";
        overlay.Attributes["data-slot"] = "arc-datagrid-print-preview";
        return overlay;
    }
}
