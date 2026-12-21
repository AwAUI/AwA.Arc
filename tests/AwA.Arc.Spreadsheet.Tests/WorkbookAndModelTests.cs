using AwA.Arc.Spreadsheet;

namespace AwA.Arc.Spreadsheet.Tests;

public sealed class WorkbookAndModelTests
{
    [Fact]
    public void MultiSheetManagement_AddRenameReorderSwitchDelete()
    {
        var wb = new SpreadsheetWorkbook("Data");
        SpreadsheetSheet s2 = wb.AddSheet("Model");
        SpreadsheetSheet s3 = wb.AddSheet("Report");
        Assert.Equal(3, wb.Sheets.Count);
        Assert.Equal("Report", wb.ActiveSheet.Name);

        Assert.True(wb.MoveSheet(2, 0));
        Assert.Equal("Report", wb.Sheets[0].Name);
        Assert.Equal("Data", wb.Sheets[1].Name);
        Assert.Equal("Model", wb.Sheets[2].Name);
        Assert.Equal(0, wb.ActiveSheetIndex);

        Assert.False(wb.RenameSheet(s2, "Bad/Name", out _));
        Assert.False(wb.RenameSheet(s2, "Data", out _));
        Assert.True(wb.RenameSheet(s2, "Forecast", out _));
        Assert.Equal("Forecast", s2.Name);

        Assert.True(wb.SwitchSheet("Data"));
        Assert.Equal("Data", wb.ActiveSheet.Name);

        Assert.True(wb.DeleteSheet(s3));
        Assert.True(wb.DeleteSheet(s2));
        Assert.False(wb.DeleteSheet(wb.ActiveSheet)); // cannot delete last sheet
    }

    [Fact]
    public void MergedCells_AnchorMapping_OverlapRejection_ReadOnly_Unmerge()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        wb.SetCellInput(sh, new SpreadsheetAddress(1, 1), "Header");
        wb.SetCellInput(sh, new SpreadsheetAddress(1, 2), "Covered");

        var mergeRange = new SpreadsheetRange(new SpreadsheetAddress(1, 1), new SpreadsheetAddress(2, 3));
        Assert.True(wb.MergeCells(sh, mergeRange));
        Assert.Single(sh.MergedRanges);

        // Anchor mapping & covered cell cleared
        Assert.Equal(new SpreadsheetAddress(1, 1), sh.ResolveAnchor(2, 3));
        Assert.True(sh.IsCoveredByMerge(1, 2));
        Assert.Equal("Header", sh.GetValue(1, 1).Text);
        Assert.Equal(string.Empty, sh.GetRawInput(1, 2));

        // Overlapping merge rejected
        Assert.False(wb.MergeCells(sh, new SpreadsheetRange(new SpreadsheetAddress(2, 3), new SpreadsheetAddress(4, 4))));

        // Undo restores covered cell and removes merge
        Assert.True(wb.Undo());
        Assert.Empty(sh.MergedRanges);
        Assert.Equal("Covered", sh.GetRawInput(1, 2));

        // Redo re-applies merge
        Assert.True(wb.Redo());
        Assert.Single(sh.MergedRanges);

        // Formula referencing covered cell reads anchor
        wb.SetCellInput(sh, new SpreadsheetAddress(5, 0), "=D3");
        Assert.Equal("Header", sh.GetValue(5, 0).Text);

        // Unmerge
        Assert.Equal(1, wb.UnmergeCells(sh, mergeRange));
        Assert.Empty(sh.MergedRanges);
    }

    [Fact]
    public void ReadOnlyCellsAndSheets_BlockEdits()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        wb.SetCellInput(sh, new SpreadsheetAddress(0, 0), "Locked");
        wb.SetCellReadOnly(sh, new SpreadsheetAddress(0, 0), true);

        Assert.False(wb.SetCellInput(sh, new SpreadsheetAddress(0, 0), "Modified"));
        Assert.Equal("Locked", sh.GetValue(0, 0).Text);

        sh.ReadOnly = true;
        Assert.False(wb.SetCellInput(sh, new SpreadsheetAddress(1, 0), "Blocked"));
        Assert.False(wb.MergeCells(sh, new SpreadsheetRange(new SpreadsheetAddress(0, 1), new SpreadsheetAddress(1, 2))));
    }

    [Fact]
    public void ClipboardAndFill_ShiftRelativeFormulaReferences_PreserveAbsoluteAnchors()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        wb.SetCellInput("A1", "10");
        wb.SetCellInput("B1", "2");
        wb.SetCellInput("C1", "=A1*$B$1+$A1+B$1");
        wb.SetCellInput("A2", "20");
        wb.SetCellInput("B2", "3");
        wb.SetCellInput("A3", "30");
        wb.SetCellInput("B3", "4");

        // Fill down C1:C3
        int filled = wb.FillDown(sh, new SpreadsheetRange(new SpreadsheetAddress(0, 2), new SpreadsheetAddress(2, 2)));
        Assert.Equal(2, filled);
        Assert.Equal("=A2*$B$1+$A2+B$1", sh.GetRawInput(1, 2));
        Assert.Equal("=A3*$B$1+$A3+B$1", sh.GetRawInput(2, 2));
        // A2=20, B1=2, B1=2 => 20*2 + 20 + 2 = 62
        Assert.Equal(62.0, sh.GetValue(1, 2).Number, 9);

        // Copy C1 -> paste at D2 (rowDelta=+1, colDelta=+1)
        SpreadsheetClipboardPayload payload = wb.CopyRange(sh, new SpreadsheetRange(new SpreadsheetAddress(0, 2), new SpreadsheetAddress(0, 2)));
        wb.PastePayload(sh, new SpreadsheetAddress(1, 3), payload);
        Assert.Equal("=B2*$B$1+$A2+C$1", sh.GetRawInput(1, 3));

        // Cut moves without shifting and clears source
        SpreadsheetClipboardPayload cutPayload = wb.CopyRange(sh, new SpreadsheetRange(new SpreadsheetAddress(1, 3), new SpreadsheetAddress(1, 3)), isCut: true);
        wb.PastePayload(sh, new SpreadsheetAddress(4, 3), cutPayload);
        Assert.Equal("=B2*$B$1+$A2+C$1", sh.GetRawInput(4, 3));
        Assert.Equal(string.Empty, sh.GetRawInput(1, 3));

        // Linear numeric series fill
        wb.SetCellInput("F1", "5");
        wb.SetCellInput("F2", "10");
        wb.FillRange(sh,
            new SpreadsheetRange(new SpreadsheetAddress(0, 5), new SpreadsheetAddress(1, 5)),
            new SpreadsheetRange(new SpreadsheetAddress(0, 5), new SpreadsheetAddress(4, 5)));
        Assert.Equal(15.0, wb.GetCellValue("F3").Number, 9);
        Assert.Equal(20.0, wb.GetCellValue("F4").Number, 9);
        Assert.Equal(25.0, wb.GetCellValue("F5").Number, 9);
    }

    [Fact]
    public void FreezePanes_Resize_Style_UndoRedo()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;

        wb.SetFreezePanes(sh, 2, 1);
        Assert.Equal(2, sh.FrozenRows);
        Assert.Equal(1, sh.FrozenColumns);

        wb.SetColumnWidth(sh, 0, 180.0);
        wb.SetRowHeight(sh, 0, 44.0);
        Assert.Equal(180.0, sh.GetColumnWidth(0), 2);
        Assert.Equal(44.0, sh.GetRowHeight(0), 2);

        wb.SetRangeStyle(sh, new SpreadsheetRange(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(0, 0)),
            s => s with { Bold = true, BackgroundColor = "#FEF3C7", HorizontalAlign = SpreadsheetHorizontalAlign.Center });
        Assert.True(sh.GetStyle(0, 0)!.Bold);
        Assert.Equal("#FEF3C7", sh.GetStyle(0, 0)!.BackgroundColor);

        Assert.True(wb.Undo()); // style
        Assert.Null(sh.GetStyle(0, 0));
        Assert.True(wb.Undo()); // row height
        Assert.Equal(SpreadsheetLimits.DefaultRowHeight, sh.GetRowHeight(0), 2);
        Assert.True(wb.Undo()); // col width
        Assert.Equal(SpreadsheetLimits.DefaultColumnWidth, sh.GetColumnWidth(0), 2);
        Assert.True(wb.Undo()); // freeze
        Assert.Equal(0, sh.FrozenRows);
        Assert.Equal(0, sh.FrozenColumns);

        Assert.True(wb.Redo());
        Assert.Equal(2, sh.FrozenRows);
        Assert.Equal(1, sh.FrozenColumns);
    }

    [Fact]
    public void Selection_MergeAwareNavigation()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        wb.MergeCells(sh, new SpreadsheetRange(new SpreadsheetAddress(1, 1), new SpreadsheetAddress(2, 2)));

        var sel = new SpreadsheetSelection();
        sel.SelectCell(sh, 2, 2); // lands on anchor (1,1)
        Assert.Equal(new SpreadsheetAddress(1, 1), sel.ActiveCell);

        sel.Navigate(sh, SpreadsheetNavKey.Right); // jumps past col 2 -> col 3
        Assert.Equal(new SpreadsheetAddress(1, 3), sel.ActiveCell);

        sel.SelectCell(sh, 1, 1);
        sel.Navigate(sh, SpreadsheetNavKey.Down); // jumps past row 2 -> row 3
        Assert.Equal(new SpreadsheetAddress(3, 1), sel.ActiveCell);
    }
}
