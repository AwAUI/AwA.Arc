using System;
using System.Globalization;

namespace AwA.Arc.RichTextEditor;

public sealed partial class RichTextEditorEngine
{
    /// <summary>Returns the alignment of the active block.</summary>
    public RichTextAlignment GetActiveAlignment()
    {
        int idx = Math.Clamp(_selection.Start.BlockIndex, 0, _document.Blocks.Length - 1);
        return _document.Blocks[idx].Alignment;
    }

    /// <summary>Returns the text color active at the caret or selection start, if any.</summary>
    public string? GetActiveTextColor()
    {
        if (_selection.IsCollapsed && _pendingTextColor is not null)
        {
            return _pendingTextColor;
        }
        int idx = Math.Clamp(_selection.Start.BlockIndex, 0, _document.Blocks.Length - 1);
        var block = _document.Blocks[idx];
        return block.IsTextual ? block.TextColorAt(_selection.Start.Offset) : null;
    }

    /// <summary>Returns the background color active at the caret or selection start, if any.</summary>
    public string? GetActiveBackgroundColor()
    {
        if (_selection.IsCollapsed && _pendingBackgroundColor is not null)
        {
            return _pendingBackgroundColor;
        }
        int idx = Math.Clamp(_selection.Start.BlockIndex, 0, _document.Blocks.Length - 1);
        var block = _document.Blocks[idx];
        return block.IsTextual ? block.BackgroundColorAt(_selection.Start.Offset) : null;
    }

    /// <summary>Moves the caret left or right across graphemes, words, and block boundaries.</summary>
    public void MoveHorizontal(int direction, bool extendSelection = false, bool byWord = false)
    {
        if (direction == 0) return;

        if (!extendSelection && !_selection.IsCollapsed)
        {
            var edge = direction < 0 ? _selection.Start : _selection.End;
            SetSelection(RichTextSelection.Caret(edge));
            return;
        }

        var focus = _selection.Focus;
        int blockIdx = Math.Clamp(focus.BlockIndex, 0, _document.Blocks.Length - 1);
        var block = _document.Blocks[blockIdx];
        int offset = Math.Clamp(focus.Offset, 0, block.Length);

        RichTextPosition next;
        if (direction < 0)
        {
            if (block.IsTextual && offset > 0)
            {
                int target = byWord
                    ? FindWordBoundaryLeft(block.PlainText, offset)
                    : PreviousGraphemeOffset(block.PlainText, offset);
                next = new RichTextPosition(blockIdx, target);
            }
            else if (blockIdx > 0)
            {
                int prevIdx = blockIdx - 1;
                next = new RichTextPosition(prevIdx, _document.Blocks[prevIdx].Length);
            }
            else
            {
                next = new RichTextPosition(0, 0);
            }
        }
        else
        {
            if (block.IsTextual && offset < block.Length)
            {
                int target = byWord
                    ? FindWordBoundaryRight(block.PlainText, offset)
                    : NextGraphemeOffset(block.PlainText, offset);
                next = new RichTextPosition(blockIdx, target);
            }
            else if (blockIdx + 1 < _document.Blocks.Length)
            {
                next = new RichTextPosition(blockIdx + 1, 0);
            }
            else
            {
                next = new RichTextPosition(blockIdx, block.Length);
            }
        }

        SetSelection(extendSelection
            ? new RichTextSelection(_selection.Anchor, next)
            : RichTextSelection.Caret(next));
    }

    /// <summary>Moves to the start or end of the current block.</summary>
    public void MoveToBlockEdge(bool toEnd, bool extendSelection = false)
    {
        int blockIdx = Math.Clamp(_selection.Focus.BlockIndex, 0, _document.Blocks.Length - 1);
        int offset = toEnd ? _document.Blocks[blockIdx].Length : 0;
        var next = new RichTextPosition(blockIdx, offset);
        SetSelection(extendSelection
            ? new RichTextSelection(_selection.Anchor, next)
            : RichTextSelection.Caret(next));
    }

    /// <summary>Moves to the start or end of the document.</summary>
    public void MoveToDocumentEdge(bool toEnd, bool extendSelection = false)
    {
        var next = toEnd
            ? new RichTextPosition(_document.Blocks.Length - 1, _document.Blocks[^1].Length)
            : new RichTextPosition(0, 0);
        SetSelection(extendSelection
            ? new RichTextSelection(_selection.Anchor, next)
            : RichTextSelection.Caret(next));
    }

    /// <summary>Selects the word surrounding <paramref name="offset"/> inside <paramref name="blockIndex"/>.</summary>
    public void SelectWordAt(int blockIndex, int offset)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length) return;
        var block = _document.Blocks[blockIndex];
        if (!block.IsTextual || block.Length == 0)
        {
            SetCaret(blockIndex, 0);
            return;
        }

        string text = block.PlainText;
        int pos = Math.Clamp(offset, 0, text.Length);
        if (pos == text.Length && pos > 0) pos--;

        int start = pos;
        int end = pos;
        if (IsWordChar(text[pos]))
        {
            while (start > 0 && IsWordChar(text[start - 1])) start--;
            while (end < text.Length && IsWordChar(text[end])) end++;
        }
        else if (char.IsWhiteSpace(text[pos]))
        {
            while (start > 0 && char.IsWhiteSpace(text[start - 1])) start--;
            while (end < text.Length && char.IsWhiteSpace(text[end])) end++;
        }
        else
        {
            end = Math.Min(text.Length, pos + 1);
        }

        SetSelection(RichTextSelection.Range(blockIndex, start, end));
    }

    /// <summary>Selects the entire text of <paramref name="blockIndex"/>.</summary>
    public void SelectBlock(int blockIndex)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length) return;
        SetSelection(RichTextSelection.Range(blockIndex, 0, _document.Blocks[blockIndex].Length));
    }

    /// <summary>Deletes from the previous word boundary to the caret.</summary>
    public void DeleteWordBackward()
    {
        if (!_selection.IsCollapsed)
        {
            DeleteSelection();
            return;
        }
        int blockIdx = Math.Clamp(_selection.Start.BlockIndex, 0, _document.Blocks.Length - 1);
        var block = _document.Blocks[blockIdx];
        int offset = Math.Clamp(_selection.Start.Offset, 0, block.Length);
        if (!block.IsTextual || offset == 0)
        {
            Backspace();
            return;
        }

        int wordStart = FindWordBoundaryLeft(block.PlainText, offset);
        var updated = block.ReplaceRange(wordStart, offset, null);
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(_document.Blocks.SetItem(blockIdx, updated)), RichTextSelection.Caret(blockIdx, wordStart), RichTextHistoryKind.Command, true);
    }

    /// <summary>Deletes from the caret to the next word boundary.</summary>
    public void DeleteWordForward()
    {
        if (!_selection.IsCollapsed)
        {
            DeleteSelection();
            return;
        }
        int blockIdx = Math.Clamp(_selection.Start.BlockIndex, 0, _document.Blocks.Length - 1);
        var block = _document.Blocks[blockIdx];
        int offset = Math.Clamp(_selection.Start.Offset, 0, block.Length);
        if (!block.IsTextual || offset >= block.Length)
        {
            DeleteForward();
            return;
        }

        int wordEnd = FindWordBoundaryRight(block.PlainText, offset);
        var updated = block.ReplaceRange(offset, wordEnd, null);
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(_document.Blocks.SetItem(blockIdx, updated)), RichTextSelection.Caret(blockIdx, offset), RichTextHistoryKind.Command, true);
    }

    /// <summary>
    /// Checks whether typing a space at the current caret completes a Markdown block prefix
    /// (<c>#</c>, <c>##</c>, <c>###</c>, <c>-</c>, <c>*</c>, <c>1.</c>, <c>[]</c>, <c>[x]</c>, <c>&gt;</c>, <c>```</c>, <c>---</c>)
    /// and converts the active paragraph block in place.
    /// </summary>
    public bool TryApplyMarkdownShortcut(string typedText)
    {
        if (typedText != " " || !_selection.IsCollapsed)
        {
            return false;
        }

        int blockIdx = Math.Clamp(_selection.Start.BlockIndex, 0, _document.Blocks.Length - 1);
        var block = _document.Blocks[blockIdx];
        if (block.Kind != RichTextBlockKind.Paragraph)
        {
            return false;
        }

        int offset = Math.Clamp(_selection.Start.Offset, 0, block.Length);
        if (offset == 0 || offset > 12)
        {
            return false;
        }

        string prefix = block.PlainText.Substring(0, offset);
        RichTextBlock? replacement = null;
        bool insertHr = false;

        switch (prefix)
        {
            case "#":
                replacement = StripPrefix(block, offset, RichTextBlockKind.Heading1);
                break;
            case "##":
                replacement = StripPrefix(block, offset, RichTextBlockKind.Heading2);
                break;
            case "###":
                replacement = StripPrefix(block, offset, RichTextBlockKind.Heading3);
                break;
            case "-":
            case "*":
                replacement = StripPrefix(block, offset, RichTextBlockKind.BulletListItem);
                break;
            case "1.":
                replacement = StripPrefix(block, offset, RichTextBlockKind.OrderedListItem);
                break;
            case "[]":
            case "[ ]":
                replacement = StripPrefix(block, offset, RichTextBlockKind.TaskListItem, isChecked: false);
                break;
            case "[x]":
            case "[X]":
                replacement = StripPrefix(block, offset, RichTextBlockKind.TaskListItem, isChecked: true);
                break;
            case ">":
                replacement = StripPrefix(block, offset, RichTextBlockKind.BlockQuote);
                break;
            case "---":
            case "***":
                if (block.Length == offset)
                {
                    insertHr = true;
                }
                break;
            default:
                if (prefix.StartsWith("```", StringComparison.Ordinal))
                {
                    string lang = prefix.Length > 3 ? prefix.Substring(3).Trim() : "csharp";
                    if (string.IsNullOrEmpty(lang)) lang = "csharp";
                    replacement = RichTextBlock.CreateCodeBlock(lang, block.PlainText.Substring(offset)).WithId(block.Id);
                }
                break;
        }

        if (insertHr)
        {
            var blocks = _document.Blocks.SetItem(blockIdx, RichTextBlock.CreateHorizontalRule());
            if (blockIdx + 1 >= blocks.Length || !blocks[blockIdx + 1].IsTextual)
            {
                blocks = blocks.Insert(blockIdx + 1, RichTextBlock.EmptyParagraph());
            }
            _lastGesture = EditGesture.None;
            Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIdx + 1, 0), RichTextHistoryKind.Command, true);
            return true;
        }

        if (replacement is null)
        {
            return false;
        }

        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(_document.Blocks.SetItem(blockIdx, replacement)), RichTextSelection.Caret(blockIdx, 0), RichTextHistoryKind.Command, true);
        return true;
    }

    private static RichTextBlock StripPrefix(RichTextBlock block, int prefixLen, RichTextBlockKind kind, bool isChecked = false)
    {
        var remaining = block.SliceRuns(prefixLen, block.Length);
        return new RichTextBlock(kind, remaining, block.Id, isChecked: isChecked, indentLevel: block.IndentLevel, alignment: block.Alignment);
    }

    internal static int FindWordBoundaryLeft(string text, int offset)
    {
        int i = Math.Clamp(offset, 0, text.Length);
        while (i > 0 && char.IsWhiteSpace(text[i - 1])) i--;
        if (i == 0) return 0;
        bool word = IsWordChar(text[i - 1]);
        while (i > 0 && !char.IsWhiteSpace(text[i - 1]) && IsWordChar(text[i - 1]) == word) i--;
        return i;
    }

    internal static int FindWordBoundaryRight(string text, int offset)
    {
        int i = Math.Clamp(offset, 0, text.Length);
        while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
        if (i >= text.Length) return text.Length;
        bool word = IsWordChar(text[i]);
        while (i < text.Length && !char.IsWhiteSpace(text[i]) && IsWordChar(text[i]) == word) i++;
        return i;
    }

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';
}
