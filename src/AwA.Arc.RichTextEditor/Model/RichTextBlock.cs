using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;

namespace AwA.Arc.RichTextEditor;

/// <summary>
/// An immutable block within a <see cref="RichTextDocument"/>: paragraph, heading, quote, list item,
/// task item, fenced code block, horizontal rule, table, or image.
/// </summary>
public sealed class RichTextBlock
{
    public const int MaxIndentLevel = 6;

    public RichTextBlock(
        RichTextBlockKind kind = RichTextBlockKind.Paragraph,
        IEnumerable<RichTextRun>? runs = null,
        string? id = null,
        string? language = null,
        bool isChecked = false,
        int indentLevel = 0,
        RichTextAlignment alignment = RichTextAlignment.Start,
        IEnumerable<RichTextTableRow>? tableRows = null,
        string? imageSrc = null,
        string? imageAlt = null)
    {
        Id = string.IsNullOrWhiteSpace(id) ? ArcRichTextParts.NextId("blk") : id;
        Kind = kind;
        IndentLevel = kind is RichTextBlockKind.BulletListItem
            or RichTextBlockKind.OrderedListItem
            or RichTextBlockKind.TaskListItem
            or RichTextBlockKind.BlockQuote
            or RichTextBlockKind.Paragraph
            ? Math.Clamp(indentLevel, 0, MaxIndentLevel)
            : 0;
        Alignment = kind is RichTextBlockKind.HorizontalRule or RichTextBlockKind.CodeBlock
            ? RichTextAlignment.Start
            : alignment;
        IsChecked = kind == RichTextBlockKind.TaskListItem && isChecked;
        Language = kind == RichTextBlockKind.CodeBlock && !string.IsNullOrWhiteSpace(language)
            ? language.Trim()
            : null;
        ImageSrc = kind == RichTextBlockKind.Image && !string.IsNullOrWhiteSpace(imageSrc)
            ? imageSrc.Trim()
            : null;
        ImageAlt = kind == RichTextBlockKind.Image ? imageAlt ?? string.Empty : null;

        if (kind is RichTextBlockKind.HorizontalRule or RichTextBlockKind.Image or RichTextBlockKind.Table)
        {
            Runs = ImmutableArray<RichTextRun>.Empty;
        }
        else if (kind == RichTextBlockKind.CodeBlock)
        {
            string plain = runs is null ? string.Empty : RichTextRun.GetPlainText(RichTextRun.Normalize(runs));
            Runs = string.IsNullOrEmpty(plain)
                ? ImmutableArray<RichTextRun>.Empty
                : [new RichTextRun(plain)];
        }
        else
        {
            Runs = RichTextRun.Normalize(runs);
        }

        if (kind == RichTextBlockKind.Table)
        {
            var rows = tableRows is null
                ? ImmutableArray<RichTextTableRow>.Empty
                : [.. tableRows];
            TableRows = rows.Length == 0
                ? [RichTextTableRow.Create(true, "Column 1", "Column 2"), RichTextTableRow.Create(false, "", "")]
                : NormalizeTableRows(rows);
        }
        else
        {
            TableRows = ImmutableArray<RichTextTableRow>.Empty;
        }
    }

    public string Id { get; }
    public RichTextBlockKind Kind { get; }
    public ImmutableArray<RichTextRun> Runs { get; }
    public string? Language { get; }
    public bool IsChecked { get; }
    public int IndentLevel { get; }
    public RichTextAlignment Alignment { get; }
    public ImmutableArray<RichTextTableRow> TableRows { get; }
    public string? ImageSrc { get; }
    public string? ImageAlt { get; }

    /// <summary>Plain text content of the block.</summary>
    public string PlainText
    {
        get
        {
            if (Kind == RichTextBlockKind.Table)
            {
                var sb = new StringBuilder();
                for (int r = 0; r < TableRows.Length; r++)
                {
                    if (r > 0) sb.Append('\n');
                    var row = TableRows[r];
                    for (int c = 0; c < row.Cells.Length; c++)
                    {
                        if (c > 0) sb.Append('\t');
                        sb.Append(row.Cells[c].PlainText);
                    }
                }
                return sb.ToString();
            }
            return RichTextRun.GetPlainText(Runs);
        }
    }

    /// <summary>UTF-16 length of the block's inline text runs (0 for atomic/table blocks).</summary>
    public int Length
    {
        get
        {
            int len = 0;
            for (int i = 0; i < Runs.Length; i++)
            {
                len += Runs[i].Text.Length;
            }
            return len;
        }
    }

    public bool IsListItem => Kind is RichTextBlockKind.BulletListItem or RichTextBlockKind.OrderedListItem or RichTextBlockKind.TaskListItem;
    public bool IsHeading => Kind is RichTextBlockKind.Heading1 or RichTextBlockKind.Heading2 or RichTextBlockKind.Heading3;
    public bool IsAtomic => Kind is RichTextBlockKind.HorizontalRule or RichTextBlockKind.Image;
    public bool IsTextual => Kind is not (RichTextBlockKind.HorizontalRule or RichTextBlockKind.Image or RichTextBlockKind.Table);
    public bool IsEmpty => Kind switch
    {
        RichTextBlockKind.HorizontalRule => false,
        RichTextBlockKind.Image => string.IsNullOrEmpty(ImageSrc),
        RichTextBlockKind.Table => TableRows.IsDefaultOrEmpty,
        _ => Length == 0,
    };

    public static RichTextBlock EmptyParagraph() => new(RichTextBlockKind.Paragraph);

    public static RichTextBlock CreateParagraph(string? text = null, RichTextMarks marks = RichTextMarks.None, RichTextAlignment alignment = RichTextAlignment.Start) =>
        new(RichTextBlockKind.Paragraph, string.IsNullOrEmpty(text) ? null : [new RichTextRun(text, marks)], alignment: alignment);

    public static RichTextBlock CreateHeading(int level, string? text = null)
    {
        var kind = level switch
        {
            <= 1 => RichTextBlockKind.Heading1,
            2 => RichTextBlockKind.Heading2,
            _ => RichTextBlockKind.Heading3,
        };
        return new RichTextBlock(kind, string.IsNullOrEmpty(text) ? null : [new RichTextRun(text)]);
    }

    public static RichTextBlock CreateBlockQuote(string? text = null, int indentLevel = 0) =>
        new(RichTextBlockKind.BlockQuote, string.IsNullOrEmpty(text) ? null : [new RichTextRun(text)], indentLevel: indentLevel);

    public static RichTextBlock CreateListItem(RichTextBlockKind listKind, string? text = null, int indentLevel = 0, bool isChecked = false) =>
        new(listKind, string.IsNullOrEmpty(text) ? null : [new RichTextRun(text)], isChecked: isChecked, indentLevel: indentLevel);

    public static RichTextBlock CreateCodeBlock(string? language = null, string? code = null) =>
        new(RichTextBlockKind.CodeBlock, string.IsNullOrEmpty(code) ? null : [new RichTextRun(code)], language: language);

    public static RichTextBlock CreateHorizontalRule() =>
        new(RichTextBlockKind.HorizontalRule);

    public static RichTextBlock CreateImage(string src, string? alt = null) =>
        new(RichTextBlockKind.Image, imageSrc: src, imageAlt: alt);

    public static RichTextBlock CreateTable(int rows = 3, int columns = 3)
    {
        int rCount = Math.Max(1, rows);
        int cCount = Math.Max(1, columns);
        var list = ImmutableArray.CreateBuilder<RichTextTableRow>(rCount);
        for (int r = 0; r < rCount; r++)
        {
            if (r == 0)
            {
                var headers = new string[cCount];
                for (int c = 0; c < cCount; c++)
                {
                    headers[c] = $"Column {c + 1}";
                }
                list.Add(RichTextTableRow.Create(true, headers));
            }
            else
            {
                list.Add(RichTextTableRow.CreateEmpty(cCount, false));
            }
        }
        return new RichTextBlock(RichTextBlockKind.Table, tableRows: list.MoveToImmutable());
    }

    public RichTextBlock WithId(string id) =>
        new(Kind, Runs, id, Language, IsChecked, IndentLevel, Alignment, TableRows, ImageSrc, ImageAlt);

    public RichTextBlock WithNewId() =>
        new(Kind, Runs, null, Language, IsChecked, IndentLevel, Alignment, TableRows, ImageSrc, ImageAlt);

    public RichTextBlock WithKind(RichTextBlockKind kind) =>
        new(kind, Runs, Id, Language, IsChecked, IndentLevel, Alignment, TableRows, ImageSrc, ImageAlt);

    public RichTextBlock WithRuns(IEnumerable<RichTextRun>? runs) =>
        new(Kind, runs, Id, Language, IsChecked, IndentLevel, Alignment, TableRows, ImageSrc, ImageAlt);

    public RichTextBlock WithPlainText(string? text) =>
        new(Kind, string.IsNullOrEmpty(text) ? null : [new RichTextRun(text)], Id, Language, IsChecked, IndentLevel, Alignment, TableRows, ImageSrc, ImageAlt);

    public RichTextBlock WithLanguage(string? language) =>
        new(Kind, Runs, Id, language, IsChecked, IndentLevel, Alignment, TableRows, ImageSrc, ImageAlt);

    public RichTextBlock WithChecked(bool isChecked) =>
        new(Kind, Runs, Id, Language, isChecked, IndentLevel, Alignment, TableRows, ImageSrc, ImageAlt);

    public RichTextBlock WithIndent(int indentLevel) =>
        new(Kind, Runs, Id, Language, IsChecked, indentLevel, Alignment, TableRows, ImageSrc, ImageAlt);

    public RichTextBlock WithAlignment(RichTextAlignment alignment) =>
        new(Kind, Runs, Id, Language, IsChecked, IndentLevel, alignment, TableRows, ImageSrc, ImageAlt);

    public RichTextBlock WithTableRows(IEnumerable<RichTextTableRow> rows) =>
        new(RichTextBlockKind.Table, null, Id, null, false, 0, Alignment, rows, null, null);

    public RichTextBlock WithImage(string src, string? alt = null) =>
        new(RichTextBlockKind.Image, null, Id, null, false, 0, Alignment, null, src, alt);

    public ImmutableArray<RichTextRun> SliceRuns(int start, int end) =>
        RichTextRun.Slice(Runs, Math.Clamp(start, 0, Length), Math.Clamp(end, 0, Length));

    public RichTextBlock ReplaceRange(int start, int end, IEnumerable<RichTextRun>? replacement) =>
        WithRuns(RichTextRun.ReplaceRange(Runs, start, end, replacement));

    public RichTextBlock TransformRange(int start, int end, Func<RichTextRun, RichTextRun> transform) =>
        WithRuns(RichTextRun.TransformRange(Runs, start, end, transform));

    /// <summary>Returns the inline marks active at <paramref name="offset"/> (looking left when at end of a run).</summary>
    public RichTextMarks MarksAt(int offset) => RunAt(offset)?.Marks ?? RichTextMarks.None;

    /// <summary>Returns the link URL active at <paramref name="offset"/>, if any.</summary>
    public string? LinkAt(int offset) => RunAt(offset)?.LinkUrl;

    /// <summary>Returns the text color active at <paramref name="offset"/>, if any.</summary>
    public string? TextColorAt(int offset) => RunAt(offset)?.TextColor;

    /// <summary>Returns the background color active at <paramref name="offset"/>, if any.</summary>
    public string? BackgroundColorAt(int offset) => RunAt(offset)?.BackgroundColor;

    /// <summary>Returns the run covering <paramref name="offset"/> (preferring the character immediately preceding the caret).</summary>
    public RichTextRun? RunAt(int offset)
    {
        if (Runs.IsDefaultOrEmpty)
        {
            return null;
        }

        int probe = offset > 0 ? Math.Min(offset - 1, Length - 1) : 0;
        int cursor = 0;
        for (int i = 0; i < Runs.Length; i++)
        {
            int next = cursor + Runs[i].Text.Length;
            if (probe >= cursor && probe < next)
            {
                return Runs[i];
            }
            cursor = next;
        }
        return Runs[^1];
    }

    /// <summary>Compares semantic block content (ignoring <see cref="Id"/>).</summary>
    public bool ContentEquals(RichTextBlock? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (Kind != other.Kind ||
            IsChecked != other.IsChecked ||
            IndentLevel != other.IndentLevel ||
            Alignment != other.Alignment ||
            !string.Equals(Language, other.Language, StringComparison.Ordinal) ||
            !string.Equals(ImageSrc, other.ImageSrc, StringComparison.Ordinal) ||
            !string.Equals(ImageAlt, other.ImageAlt, StringComparison.Ordinal) ||
            Runs.Length != other.Runs.Length ||
            TableRows.Length != other.TableRows.Length)
        {
            return false;
        }

        for (int i = 0; i < Runs.Length; i++)
        {
            if (Runs[i] != other.Runs[i]) return false;
        }

        for (int i = 0; i < TableRows.Length; i++)
        {
            if (!TableRows[i].ContentEquals(other.TableRows[i])) return false;
        }

        return true;
    }

    private static ImmutableArray<RichTextTableRow> NormalizeTableRows(ImmutableArray<RichTextTableRow> rows)
    {
        int maxCols = 1;
        for (int r = 0; r < rows.Length; r++)
        {
            if (rows[r].Cells.Length > maxCols)
            {
                maxCols = rows[r].Cells.Length;
            }
        }

        bool needsPad = false;
        for (int r = 0; r < rows.Length; r++)
        {
            if (rows[r].Cells.Length != maxCols)
            {
                needsPad = true;
                break;
            }
        }
        if (!needsPad)
        {
            return rows;
        }

        var builder = ImmutableArray.CreateBuilder<RichTextTableRow>(rows.Length);
        for (int r = 0; r < rows.Length; r++)
        {
            var row = rows[r];
            if (row.Cells.Length == maxCols)
            {
                builder.Add(row);
            }
            else
            {
                var cellBuilder = ImmutableArray.CreateBuilder<RichTextTableCell>(maxCols);
                cellBuilder.AddRange(row.Cells);
                while (cellBuilder.Count < maxCols)
                {
                    cellBuilder.Add(RichTextTableCell.Empty(row.IsHeader));
                }
                builder.Add(new RichTextTableRow(cellBuilder.MoveToImmutable(), row.IsHeader));
            }
        }
        return builder.MoveToImmutable();
    }
}
