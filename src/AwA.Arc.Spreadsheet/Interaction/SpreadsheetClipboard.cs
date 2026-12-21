using System;
using System.Collections.Generic;

namespace AwA.Arc.Spreadsheet;

/// <summary>Structured internal clipboard snapshot enabling relative formula shifting on paste.</summary>
public sealed class SpreadsheetClipboardPayload
{
    public string SourceSheetId { get; }
    public SpreadsheetRange SourceRange { get; }
    public IReadOnlyList<(int RowOffset, int ColOffset, SpreadsheetCellSnapshot Snapshot)> Cells { get; }
    public bool IsCut { get; }
    public string Text { get; }

    public SpreadsheetClipboardPayload(
        string sourceSheetId,
        SpreadsheetRange sourceRange,
        IReadOnlyList<(int RowOffset, int ColOffset, SpreadsheetCellSnapshot Snapshot)> cells,
        bool isCut,
        string text)
    {
        SourceSheetId = sourceSheetId;
        SourceRange = sourceRange;
        Cells = cells;
        IsCut = isCut;
        Text = text;
    }

    /// <summary>Builds a fill-style axis-locked destination range from a source selection and drag target cell.</summary>
    public static SpreadsheetRange ComputeFillBounds(SpreadsheetRange source, SpreadsheetAddress target)
    {
        SpreadsheetRange src = source.Normalize();
        int dRow = target.Row > src.MaxRow ? target.Row - src.MaxRow : (target.Row < src.MinRow ? src.MinRow - target.Row : 0);
        int dCol = target.Column > src.MaxColumn ? target.Column - src.MaxColumn : (target.Column < src.MinColumn ? src.MinColumn - target.Column : 0);
        if (dRow == 0 && dCol == 0) return src;
        if (dRow >= dCol)
        {
            return new SpreadsheetRange(
                new SpreadsheetAddress(Math.Min(src.MinRow, target.Row), src.MinColumn),
                new SpreadsheetAddress(Math.Max(src.MaxRow, target.Row), src.MaxColumn));
        }
        return new SpreadsheetRange(
            new SpreadsheetAddress(src.MinRow, Math.Min(src.MinColumn, target.Column)),
            new SpreadsheetAddress(src.MaxRow, Math.Max(src.MaxColumn, target.Column)));
    }
}
