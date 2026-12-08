using System;

namespace AwA.Arc.RichTextEditor;

/// <summary>Supported block kinds in a <see cref="RichTextDocument"/>.</summary>
public enum RichTextBlockKind
{
    Paragraph,
    Heading1,
    Heading2,
    Heading3,
    BlockQuote,
    BulletListItem,
    OrderedListItem,
    TaskListItem,
    CodeBlock,
    HorizontalRule,
    Table,
    Image,
}

/// <summary>Inline formatting flags applied to a <see cref="RichTextRun"/>.</summary>
[Flags]
public enum RichTextMarks
{
    None = 0,
    Bold = 1 << 0,
    Italic = 1 << 1,
    Underline = 1 << 2,
    Strikethrough = 1 << 3,
    InlineCode = 1 << 4,
    Highlight = 1 << 5,
    Superscript = 1 << 6,
    Subscript = 1 << 7,
}

/// <summary>Horizontal text alignment for a <see cref="RichTextBlock"/> or table column.</summary>
public enum RichTextAlignment
{
    Start,
    Center,
    End,
}

/// <summary>A position within a <see cref="RichTextDocument"/> identified by block index and UTF-16 character offset.</summary>
public readonly record struct RichTextPosition(int BlockIndex, int Offset) : IComparable<RichTextPosition>
{
    public int CompareTo(RichTextPosition other)
    {
        int blockCmp = BlockIndex.CompareTo(other.BlockIndex);
        return blockCmp != 0 ? blockCmp : Offset.CompareTo(other.Offset);
    }

    public static bool operator <(RichTextPosition left, RichTextPosition right) => left.CompareTo(right) < 0;
    public static bool operator <=(RichTextPosition left, RichTextPosition right) => left.CompareTo(right) <= 0;
    public static bool operator >(RichTextPosition left, RichTextPosition right) => left.CompareTo(right) > 0;
    public static bool operator >=(RichTextPosition left, RichTextPosition right) => left.CompareTo(right) >= 0;
}

/// <summary>
/// A caret or directional range selection spanning one or more blocks in a <see cref="RichTextDocument"/>.
/// </summary>
public readonly record struct RichTextSelection(RichTextPosition Anchor, RichTextPosition Focus)
{
    /// <summary>True when anchor and focus point to the same position (a caret).</summary>
    public bool IsCollapsed => Anchor == Focus;

    /// <summary>True when focus precedes anchor in document order.</summary>
    public bool IsReversed => Focus < Anchor;

    /// <summary>The earlier endpoint in document order.</summary>
    public RichTextPosition Start => Anchor <= Focus ? Anchor : Focus;

    /// <summary>The later endpoint in document order.</summary>
    public RichTextPosition End => Anchor <= Focus ? Focus : Anchor;

    /// <summary>Creates a collapsed caret selection at the specified block and offset.</summary>
    public static RichTextSelection Caret(int blockIndex, int offset)
    {
        var pos = new RichTextPosition(Math.Max(0, blockIndex), Math.Max(0, offset));
        return new RichTextSelection(pos, pos);
    }

    /// <summary>Creates a collapsed caret selection at <paramref name="position"/>.</summary>
    public static RichTextSelection Caret(RichTextPosition position) => new(position, position);

    /// <summary>Creates a selection within a single block.</summary>
    public static RichTextSelection Range(int blockIndex, int startOffset, int endOffset)
        => new(new RichTextPosition(Math.Max(0, blockIndex), Math.Max(0, startOffset)),
               new RichTextPosition(Math.Max(0, blockIndex), Math.Max(0, endOffset)));

    /// <summary>Creates a directional selection from <paramref name="anchor"/> to <paramref name="focus"/>.</summary>
    public static RichTextSelection Range(RichTextPosition anchor, RichTextPosition focus) => new(anchor, focus);
}

/// <summary>A single text match located by the find engine inside a block.</summary>
public readonly record struct RichTextFindMatch(int BlockIndex, int Start, int Length)
{
    public int End => Start + Length;
}

/// <summary>Event payload raised when the editor document content changes.</summary>
public sealed class RichTextContentChangedEventArgs : EventArgs
{
    public RichTextContentChangedEventArgs(RichTextDocument document)
    {
        Document = document ?? throw new ArgumentNullException(nameof(document));
    }

    public RichTextDocument Document { get; }
    public string PlainText => Document.PlainText;
    public string Markdown => Document.ToMarkdown();
    public string Html => Document.ToHtml();
}
