using AwA.Arc.Spreadsheet;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Spreadsheet.Tests;

[Collection("SpreadsheetTheme")]
public sealed class SpreadsheetUiTests
{
    private static SpreadsheetWorkbook CreateDemoWorkbook()
    {
        var wb = new SpreadsheetWorkbook("Q4 Budget");
        SpreadsheetSheet sh = wb.ActiveSheet;
        sh.SetFreezePanes(1, 1);
        wb.SetCellInput("A1", "Category");
        wb.SetCellInput("B1", "Planned");
        wb.SetCellInput("C1", "Actual");
        wb.SetCellInput("D1", "Variance");
        wb.SetCellInput("A2", "R&D");
        wb.SetCellInput("B2", "12000");
        wb.SetCellInput("C2", "11400");
        wb.SetCellInput("D2", "=C2-B2");
        wb.SetCellInput("A3", "Marketing");
        wb.SetCellInput("B3", "8000");
        wb.SetCellInput("C3", "8500");
        wb.SetCellInput("D3", "=C3-B3");
        wb.SetCellInput("A4", "Total");
        wb.SetCellInput("B4", "=SUM(B2:B3)");
        wb.SetCellInput("C4", "=SUM(C2:C3)");
        wb.SetCellInput("D4", "=SUM(D2:D3)");
        wb.MergeCells(sh, new SpreadsheetRange(new SpreadsheetAddress(5, 0), new SpreadsheetAddress(6, 2)));
        wb.SetCellInput("A6", "Merged Note");
        wb.AddSheet("Assumptions", switchTo: false);
        return wb;
    }

    [Fact]
    public void Spreadsheet_MountsWithZeroDiagnostics_AndRendersNonBlankBitmap()
    {
        using var host = new SpreadsheetTestHost(1280, 720);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var sheetControl = new Spreadsheet
        {
            Workbook = CreateDemoWorkbook(),
            ViewportWidth = 1200,
            Height = 520f,
        };
        host.Mount(sheetControl);

        Assert.Empty(diagnostics);
        Assert.NotNull(host.FindBySlot("arc-spreadsheet"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-toolbar"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-formulabar"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-namebox"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-formula-input"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-grid"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-frozen-rows"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-sheettabs"));
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-statusbar"));

        // Verify merged cell ARIA attributes
        Element? mergedCell = host.FindAllBySlot("arc-spreadsheet-cell")
            .FirstOrDefault(e => e.GetAttribute("data-address") == "A6");
        Assert.NotNull(mergedCell);
        Assert.Equal("2", mergedCell!.GetAttribute("aria-rowspan"));
        Assert.Equal("3", mergedCell.GetAttribute("aria-colspan"));

        // Verify sheet tabs ARIA
        List<Element> tabs = host.FindAll(e => e.GetAttribute("role") == "tab");
        Assert.Equal(2, tabs.Count);
        Assert.Equal("true", tabs[0].GetAttribute("aria-selected"));
        Assert.Equal("false", tabs[1].GetAttribute("aria-selected"));

        using Bitmap bmp = host.RenderBitmap(Color.White);
        int nonWhite = SpreadsheetTestHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(nonWhite > 5000, $"Expected rich rendered spreadsheet pixels, got {nonWhite}.");
    }

    [Fact]
    public void Spreadsheet_KeyboardNavigation_Editing_CopyPaste_FillDown_UndoRedo()
    {
        using var host = new SpreadsheetTestHost(1280, 720);
        var wb = new SpreadsheetWorkbook();
        wb.SetCellInput("A1", "10");
        wb.SetCellInput("B1", "=A1*3");
        wb.SetCellInput("A2", "20");

        var ctrl = new Spreadsheet
        {
            Workbook = wb,
            ViewportWidth = 1000,
            Height = 480f,
        };
        host.Mount(ctrl);

        SpreadsheetSheet sh = wb.ActiveSheet;
        Element? grid = host.FindBySlot("arc-spreadsheet-grid");
        Assert.NotNull(grid);
        grid!.Focus();
        host.Frame();

        host.PressKey(PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(new SpreadsheetAddress(0, 1), ctrl.Selection.ActiveCell);

        // Select B1:B2 via Shift+ArrowDown and Fill Down (Ctrl+D)
        host.PressKey(PhysicalKey.ArrowDown, "ArrowDown", KeyModifiers.Shift);
        Assert.Equal(new SpreadsheetRange(new SpreadsheetAddress(0, 1), new SpreadsheetAddress(1, 1)), ctrl.Selection.Range);

        host.PressKey(PhysicalKey.KeyD, "d", KeyModifiers.Control);
        Assert.Equal("=A2*3", sh.GetRawInput(1, 1));
        Assert.Equal(60.0, sh.GetValue(1, 1).Number, 9);

        // Undo Ctrl+Z
        host.PressKey(PhysicalKey.KeyZ, "z", KeyModifiers.Control);
        Assert.Equal(string.Empty, sh.GetRawInput(1, 1));

        // Redo Ctrl+Y
        host.PressKey(PhysicalKey.KeyY, "y", KeyModifiers.Control);
        Assert.Equal(60.0, sh.GetValue(1, 1).Number, 9);

        // F2 inline edit
        host.PressKey(PhysicalKey.F2, "F2");
        Assert.True(ctrl.IsEditing);
        ctrl.CancelEdit();
        Assert.False(ctrl.IsEditing);

        // Copy & Paste shifts formula references
        ctrl.Selection.SelectCell(sh, 0, 1);
        ctrl.Copy();
        ctrl.Selection.SelectCell(sh, 1, 2);
        ctrl.Paste();
        Assert.Equal("=B2*3", sh.GetRawInput(1, 2));
        Assert.Equal(180.0, sh.GetValue(1, 2).Number, 9);

        // Toggle Freeze via imperative action & verify frozen quadrant mounts
        ctrl.Selection.SelectCell(sh, 2, 1);
        ctrl.ToggleFreezeAtActive();
        host.Frame();
        Assert.Equal(2, sh.FrozenRows);
        Assert.Equal(1, sh.FrozenColumns);
        Assert.NotNull(host.FindBySlot("arc-spreadsheet-frozen-rows"));
    }

    [Fact]
    public void Spreadsheet_ClickingSheetTabSwitchesSheet_AndExportHooksFire()
    {
        using var host = new SpreadsheetTestHost(1280, 720);
        var wb = CreateDemoWorkbook();
        byte[]? exportedXlsx = null;
        string? exportedCsv = null;
        var ctrl = new Spreadsheet
        {
            Workbook = wb,
            ViewportWidth = 1000,
            OnExportXlsx = b => exportedXlsx = b,
            OnExportCsv = c => exportedCsv = c,
        };
        host.Mount(ctrl);

        List<Element> tabs = host.FindAll(e => e.GetAttribute("role") == "tab");
        Assert.Equal(2, tabs.Count);
        host.Click(tabs[1]);
        Assert.Equal(1, wb.ActiveSheetIndex);
        Assert.Equal("Assumptions", wb.ActiveSheet.Name);

        byte[] xlsx = ctrl.ExportXlsxBytes();
        Assert.NotNull(exportedXlsx);
        Assert.Equal(xlsx.Length, exportedXlsx!.Length);

        string csv = ctrl.ExportCsv();
        Assert.NotNull(exportedCsv);
        Assert.Equal(csv, exportedCsv);
    }
}
