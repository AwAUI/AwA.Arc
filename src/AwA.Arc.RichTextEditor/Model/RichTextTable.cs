using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace AwA.Arc.RichTextEditor;

/// <summary>An immutable cell inside a <see cref="RichTextTableRow"/>.</summary>
public sealed record RichTextTableCell
{
    public RichTextTableCell(
        ImmutableArray<RichTextRun> runs,
        bool isHeader = false,
        RichTextAlignment alignment = RichTextAlignment.Start)
    {
        Runs = RichTextRun.Normalize(runs);
        IsHeader = isHeader;
        Alignment = alignment;
    }

    public ImmutableArray<RichTextRun> Runs { get; }
    public bool IsHeader { get; }
    public RichTextAlignment Alignment { get; }

    public string PlainText => RichTextRun.GetPlainText(Runs);

    public static RichTextTableCell Empty(bool isHeader = false, RichTextAlignment alignment = RichTextAlignment.Start) =>
        new(ImmutableArray<RichTextRun>.Empty, isHeader, alignment);

    public static RichTextTableCell FromText(string? text, bool isHeader = false, RichTextAlignment alignment = RichTextAlignment.Start) =>
        new(string.IsNullOrEmpty(text) ? ImmutableArray<RichTextRun>.Empty : [new RichTextRun(text)], isHeader, alignment);

    public RichTextTableCell WithText(string? text) =>
        new(string.IsNullOrEmpty(text) ? ImmutableArray<RichTextRun>.Empty : [new RichTextRun(text)], IsHeader, Alignment);

    public RichTextTableCell WithRuns(IEnumerable<RichTextRun> runs) =>
        new(RichTextRun.Normalize(runs), IsHeader, Alignment);

    public bool ContentEquals(RichTextTableCell? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (IsHeader != other.IsHeader || Alignment != other.Alignment || Runs.Length != other.Runs.Length)
        {
            return false;
        }
        for (int i = 0; i < Runs.Length; i++)
        {
            if (Runs[i] != other.Runs[i]) return false;
        }
        return true;
    }
}

/// <summary>An immutable row inside a <see cref="RichTextBlockKind.Table"/> block.</summary>
public sealed record RichTextTableRow
{
    public RichTextTableRow(ImmutableArray<RichTextTableCell> cells, bool isHeader = false)
    {
        Cells = cells.IsDefault ? ImmutableArray<RichTextTableCell>.Empty : cells;
        IsHeader = isHeader;
    }

    public ImmutableArray<RichTextTableCell> Cells { get; }
    public bool IsHeader { get; }

    public static RichTextTableRow Create(bool isHeader, params string[] cellTexts)
    {
        var builder = ImmutableArray.CreateBuilder<RichTextTableCell>(cellTexts.Length);
        for (int i = 0; i < cellTexts.Length; i++)
        {
            builder.Add(RichTextTableCell.FromText(cellTexts[i], isHeader));
        }
        return new RichTextTableRow(builder.MoveToImmutable(), isHeader);
    }

    public static RichTextTableRow CreateEmpty(int columns, bool isHeader = false)
    {
        int count = Math.Max(1, columns);
        var builder = ImmutableArray.CreateBuilder<RichTextTableCell>(count);
        for (int i = 0; i < count; i++)
        {
            builder.Add(RichTextTableCell.Empty(isHeader));
        }
        return new RichTextTableRow(builder.MoveToImmutable(), isHeader);
    }

    public bool ContentEquals(RichTextTableRow? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (IsHeader != other.IsHeader || Cells.Length != other.Cells.Length) return false;
        for (int i = 0; i < Cells.Length; i++)
        {
            if (!Cells[i].ContentEquals(other.Cells[i])) return false;
        }
        return true;
    }
}
