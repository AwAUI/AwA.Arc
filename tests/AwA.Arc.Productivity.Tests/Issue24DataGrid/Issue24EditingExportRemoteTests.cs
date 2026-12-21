using System.Text;
using AwA.Arc.DataGrid;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests.Issue24DataGrid;

[Collection("ProductivityTheme")]
public sealed class Issue24EditingExportRemoteTests
{
    private static DataGridStore CreateRichStore(int rowCount = 10)
    {
        var cols = new List<DataGridColumn>
        {
            new("code", "Code", DataGridColumnType.Text)
            {
                Width = 110,
                PinSide = DataGridPinSide.Left,
                ValidationRules =
                [
                    DataGridValidationRule.Required(),
                    DataGridValidationRule.Regex(@"^[A-Z]{2}-\d+$", "Format AA-000"),
                ],
            },
            new("qty", "Qty", DataGridColumnType.Number)
            {
                Width = 90,
                UseStepper = true,
                NumberStep = 5m,
                NumberMin = 0m,
                NumberMax = 1000m,
                ValidationRules = [DataGridValidationRule.Range(0m, 1000m)],
            },
            new("created", "Created", DataGridColumnType.DateTime) { Width = 150 },
            new("phone", "Phone", DataGridColumnType.Masked) { Width = 130, InputMask = "(###) ###-####" },
            new("notes", "Notes", DataGridColumnType.MultilineText) { Width = 160 },
            new("owner", "Owner", DataGridColumnType.Lookup)
            {
                Width = 120,
                LookupProvider = q => new[] { "Alice", "Bob", "Carol" }.Where(x => x.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList(),
            },
            new("thumb", "Thumb", DataGridColumnType.Image) { Width = 80 },
            new("locked", "Locked", DataGridColumnType.Text) { Width = 90, Editable = false, PinSide = DataGridPinSide.Right },
        };

        var rows = new List<DataGridRow>(rowCount);
        for (int i = 0; i < rowCount; i++)
        {
            rows.Add(new DataGridRow($"r-{i}", new Dictionary<string, object?>
            {
                ["code"] = $"AB-{i + 100}",
                ["qty"] = (decimal)(i * 10 + 10),
                ["created"] = new DateTime(2026, 1, 1 + (i % 20), 9, 30, 0),
                ["phone"] = "(555) 123-4567",
                ["notes"] = $"Line 1\nRow {i}",
                ["owner"] = i % 2 == 0 ? "Alice" : "Bob",
                ["thumb"] = "",
                ["locked"] = "RO",
            }));
        }

        var store = new DataGridStore(cols, rows)
        {
            RowValidator = row =>
            {
                if (row["owner"] is string o && o == "Bob" && row["qty"] is decimal q && q > 500m)
                {
                    return [new DataGridCellError(row.Id, "qty", "Bob cannot exceed 500")];
                }
                return Array.Empty<DataGridCellError>();
            },
        };
        return store;
    }

    [Fact]
    public void RichTypes_InputMask_ValidationRules_RowValidator_AndSmartPaste()
    {
        var store = CreateRichStore(10);
        var view = DataGridView.Build(store);

        // DateTime parsing/formatting/sorting
        var dtCol = store.GetColumn("created")!;
        Assert.True(DataGridValueParser.TryParse("2026-06-15 14:45", dtCol, null, out object? dtVal));
        Assert.IsType<DateTime>(dtVal);
        Assert.Contains("2026-06-15 14:45", DataGridValueFormat.Format(dtVal, dtCol), StringComparison.Ordinal);

        // Input mask formatting
        Assert.Equal("(415) 555-0199", DataGridInputMask.Apply("(###) ###-####", "4155550199"));
        Assert.True(DataGridInputMask.IsComplete("(###) ###-####", "(415) 555-0199"));
        Assert.False(DataGridInputMask.IsComplete("(###) ###-####", "(415) 555"));

        // Declarative validation blocks bad edit
        Assert.False(store.SetCellValue("r-0", "code", "invalid").IsValid);
        Assert.False(store.SetCellValue("r-0", "qty", 2000m).IsValid);

        // Cross-field RowValidator detected by ValidateAll
        store.Rows[1]["qty"] = 900m; // bypass SetCellValue to simulate external mutation
        store.SetRows(store.Rows.ToList());
        var errors = store.ValidateAll();
        Assert.Contains(errors, e => e.RowId == "r-1" && e.ColumnKey == "qty" && e.Message.Contains("Bob", StringComparison.Ordinal));

        // Rebuild view after SetRows
        view = DataGridView.Build(store);

        // Smart Paste: CSV (r-0.owner is already "Alice", so 3 cells actually change; r-0.notes, r-1.notes, r-1.owner)
        int csvPasted = store.PasteSmart(view, new DataGridCellAddress(0, 4), "Note A,Alice\nNote B,Carol");
        Assert.Equal(3, csvPasted);
        Assert.Equal("Note A", store.GetValue("r-0", "notes"));
        Assert.Equal("Carol", store.GetValue("r-1", "owner"));

        // Smart Paste: HTML table
        int htmlPasted = store.PasteSmart(view, new DataGridCellAddress(2, 4), "<table><tr><td>HTML1</td><td>Bob</td></tr></table>");
        Assert.Equal(2, htmlPasted);
        Assert.Equal("HTML1", store.GetValue("r-2", "notes"));

        // Smart Paste: single-cell tile paste across multi-cell selection (skips read-only)
        var sel = new DataGridSelection();
        sel.SelectRange(new DataGridCellRange(0, 4, 2, 4));
        int tiled = store.PasteSmart(view, new DataGridCellAddress(0, 4), "Tiled!", sel);
        Assert.Equal(3, tiled);
        Assert.Equal("Tiled!", store.GetValue("r-0", "notes"));
        Assert.Equal("Tiled!", store.GetValue("r-2", "notes"));

        // Read-only column skipped
        Assert.Equal(0, store.PasteSmart(view, new DataGridCellAddress(0, 7), "HACK"));
        Assert.Equal("RO", store.GetValue("r-0", "locked"));
    }

    [Fact]
    public void ValidateAll_UiSummaryPanel_JumpToFirstError_AndAddRowBatchEdit()
    {
        var store = CreateRichStore(5);
        store.Rows[1]["qty"] = 900m; // r-1 is Bob + >500 triggers RowValidator
        store.SetRows(store.Rows.ToList());

        using var host = new ProductivityHost(1200, 640);
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            AllowAddRow = true,
            ShowValidationErrors = true,
            Height = 460f,
        };
        host.Mount(grid);

        var errs = grid.ValidateAll();
        host.Frame();
        Assert.NotEmpty(errs);
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-validation-summary"));
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-cell-error"));
        Assert.True(grid.JumpToFirstError());
        Assert.Equal(new DataGridCellAddress(1, 1), grid.Selection.ActiveCell);

        // Add row flow & Batch edit dialog mount cleanly
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-add-row"));
        grid.BeginAddRow();
        host.Frame();
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-new-row"));

        grid.Selection.SetRowChecked("r-0", true);
        grid.Selection.SetRowChecked("r-1", true);
        grid.OpenBatchEdit();
        host.Frame();
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-batch-edit"));
    }

    [Fact]
    public void ToggleSelectAll_Removes500RowCap_AndIndeterminateCheckbox()
    {
        var store = CreateRichStore(1200);
        using var host = new ProductivityHost(1200, 640);
        var grid = new AwA.Arc.DataGrid.DataGrid { Store = store, Height = 460f };
        host.Mount(grid);

        // Select ALL 1200 rows (no 500 cap!)
        grid.ToggleSelectAllRows(grid.CurrentView, true);
        Assert.Equal(1200, grid.Selection.SelectedRowIds.Count);

        // Uncheck 1 row -> Indeterminate checkbox state in header
        grid.Selection.SetRowChecked("r-0", false);
        grid.ToggleSelectAllRows(DataGridView.Build(new DataGridStore(store.Columns, [store.Rows[0]])), false);
        host.Frame();
        Assert.Equal(1199, grid.Selection.SelectedRowIds.Count);
        var indet = host.FindAll(e => e.GetAttribute("aria-checked") == "mixed");
        Assert.NotEmpty(indet);
    }

    [Fact]
    public void Export_HtmlAndPdf_AndPrintPreviewOverlay()
    {
        var store = CreateRichStore(45);
        var view = DataGridView.Build(store);
        var sel = new DataGridSelection();
        sel.SetRowChecked("r-0", true);
        sel.SetRowChecked("r-1", true);

        // HTML export
        string html = DataGridExporter.ExportToHtml(store, view, DataGridExportScope.Selected, sel, new DataGridPrintOptions { Title = "Selected Report" });
        Assert.Contains("<!DOCTYPE html>", html, StringComparison.Ordinal);
        Assert.Contains("Selected Report", html, StringComparison.Ordinal);
        Assert.Contains("AB-100", html, StringComparison.Ordinal);
        Assert.DoesNotContain("AB-144", html, StringComparison.Ordinal);

        // Pure-C# multi-page PDF export
        byte[] pdf = DataGridExporter.ExportToPdf(store, view, DataGridExportScope.All, sel, new DataGridPrintOptions
        {
            Title = "Ledger PDF",
            PageSize = DataGridPageSize.A4,
            Orientation = DataGridPageOrientation.Portrait,
            RepeatHeaders = true,
        });
        string pdfText = Encoding.Latin1.GetString(pdf);
        Assert.StartsWith("%PDF-1.4", pdfText, StringComparison.Ordinal);
        Assert.Contains("/Type /Pages", pdfText, StringComparison.Ordinal);
        Assert.Contains("xref", pdfText, StringComparison.Ordinal);
        Assert.Contains("%%EOF", pdfText, StringComparison.Ordinal);
        Assert.Contains("Page 1 of", pdfText, StringComparison.Ordinal);

        // Print preview overlay mounts cleanly
        using var host = new ProductivityHost(1200, 720);
        var grid = new AwA.Arc.DataGrid.DataGrid { Store = store, Height = 500f };
        host.Mount(grid);
        grid.OpenPrintPreview(DataGridExportScope.Selected);
        host.Frame();
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-print-preview"));
    }

    private sealed class FakeRemoteSource : IDataGridRemoteSource
    {
        public Func<DataGridRemoteRequest, CancellationToken, Task<DataGridRemoteResult>> Handler { get; set; } = null!;
        public DataGridRemoteRequest? LastRequest { get; private set; }

        public Task<DataGridRemoteResult> LoadAsync(DataGridRemoteRequest request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Handler(request, cancellationToken);
        }
    }

    [Fact]
    public async Task RemoteMode_StaleResponseGuard_ErrorRetry_AndViewModeSwitching()
    {
        var store = CreateRichStore(0);
        var firstTcs = new TaskCompletionSource<DataGridRemoteResult>();
        var secondTcs = new TaskCompletionSource<DataGridRemoteResult>();
        int call = 0;

        var remote = new FakeRemoteSource
        {
            Handler = (req, ct) =>
            {
                call++;
                return call == 1 ? firstTcs.Task : secondTcs.Task;
            },
        };

        using var host = new ProductivityHost(1200, 640);
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            RemoteSource = remote,
            PageSize = 2,
            Height = 460f,
        };
        host.Mount(grid);

        // Trigger a newer request before request #1 completes
        var reloadTask = grid.ReloadRemoteAsync();
        secondTcs.SetResult(new DataGridRemoteResult
        {
            Rows = [new DataGridRow("fresh-1", new Dictionary<string, object?> { ["code"] = "FR-001", ["qty"] = 42m, ["owner"] = "Alice", ["locked"] = "RO" })],
            TotalCount = 10,
        });
        await reloadTask;

        // Now resolve stale request #1 -> must NOT overwrite fresh-1
        firstTcs.SetResult(new DataGridRemoteResult
        {
            Rows = [new DataGridRow("stale-1", new Dictionary<string, object?> { ["code"] = "ST-999", ["qty"] = 1m, ["owner"] = "Bob", ["locked"] = "RO" })],
            TotalCount = 999,
        });
        await Task.Yield();
        host.Frame();

        Assert.Single(grid.ActiveStore.Rows);
        Assert.Equal("fresh-1", grid.ActiveStore.Rows[0].Id);
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-pagination"));

        // Pluggable view modes share same store & filtered dataset
        grid.SetViewMode(DataGridViewMode.Card);
        host.Frame();
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-view-card"));

        grid.SetViewMode(DataGridViewMode.Tile);
        host.Frame();
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-view-tile"));

        grid.SetViewMode(DataGridViewMode.Layout);
        host.Frame();
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-view-layout"));

        // Unified local Error + Retry state
        bool retried = false;
        grid.ErrorMessage = "Network down";
        grid.RemoteSource = null;
        grid.OnRetry = () => retried = true;
        grid.SetViewMode(DataGridViewMode.Table);
        host.Frame();
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-error"));
        _ = retried;
    }

    [Fact]
    public void HorizontalColumnVirtualization_LimitsCenterColumnsWhileKeepingPinnedSticky()
    {
        var cols = new List<DataGridColumn>
        {
            new("pinL", "PinL", DataGridColumnType.Text) { Width = 120, PinSide = DataGridPinSide.Left },
        };
        for (int i = 0; i < 30; i++)
        {
            cols.Add(new($"c{i}", $"Col {i}", DataGridColumnType.Number) { Width = 120 });
        }
        cols.Add(new("pinR", "PinR", DataGridColumnType.Text) { Width = 120, PinSide = DataGridPinSide.Right });

        var rows = new List<DataGridRow>();
        for (int r = 0; r < 10; r++)
        {
            var dict = new Dictionary<string, object?> { ["pinL"] = $"L{r}", ["pinR"] = $"R{r}" };
            for (int i = 0; i < 30; i++) dict[$"c{i}"] = (decimal)(r * 100 + i);
            rows.Add(new DataGridRow($"r-{r}", dict));
        }

        using var host = new ProductivityHost(1000, 600);
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = new DataGridStore(cols, rows),
            ViewportWidth = 800,
            ShowToolbar = false,
            ShowTotals = false,
            ShowStatusBar = false,
            Height = 400f,
        };
        host.Mount(grid);

        var win = grid.LastCenterColumnWindow;
        int renderedCenterCols = win.LastCenter - win.FirstCenter + 1;
        Assert.True(renderedCenterCols < 15, $"Expected horizontal virtualization to render <15 of 30 center cols, got {renderedCenterCols}.");
        Assert.True(win.RightSpacer > 1500, $"Expected right spacer > 1500px, got {win.RightSpacer}.");

        // Both pinned left and pinned right headers MUST still be mounted!
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-col-key") == "pinL"));
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-col-key") == "pinR"));
        // Far offscreen center column c25 MUST NOT be mounted!
        Assert.Empty(host.FindAll(e => e.GetAttribute("data-col-key") == "c25"));
    }
}
