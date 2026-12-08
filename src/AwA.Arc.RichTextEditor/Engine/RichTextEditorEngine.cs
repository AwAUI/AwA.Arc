using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;

namespace AwA.Arc.RichTextEditor;

/// <summary>
/// Headless, UI-independent editing engine for <see cref="RichTextDocument"/> supporting block editing,
/// inline marks, links, colors, lists, tasks, tables, code blocks, images, coalesced undo/redo history,
/// find &amp; replace, and rich clipboard serialization.
/// </summary>
public sealed partial class RichTextEditorEngine
{
    private enum EditGesture
    {
        None,
        Insert,
        DeleteBackward,
        DeleteForward,
    }

    private readonly RichTextHistory _history = new();
    private RichTextDocument _document;
    private RichTextSelection _selection;
    private RichTextMarks? _pendingMarks;
    private string? _pendingLinkUrl;
    private string? _pendingTextColor;
    private string? _pendingBackgroundColor;
    private EditGesture _lastGesture;

    public RichTextEditorEngine(RichTextDocument? initialDocument = null)
    {
        _document = initialDocument ?? new RichTextDocument([RichTextBlock.EmptyParagraph()]);
        _selection = RichTextSelection.Caret(0, 0);
        _history.Reset(_document, _selection);
    }

    /// <summary>Monotonic millisecond clock used for undo coalescing (replaceable in tests).</summary>
    public Func<long> Clock { get; set; } = static () => Environment.TickCount64;

    public RichTextDocument Document => _document;
    public ImmutableArray<RichTextBlock> Blocks => _document.Blocks;
    public RichTextSelection Selection => _selection;
    public RichTextMarks PendingMarks => _pendingMarks ?? GetMarksAtCaret();

    public bool CanUndo => _history.CanUndo;
    public bool CanRedo => _history.CanRedo;
    public int UndoCount => _history.UndoCount;
    public int RedoCount => _history.RedoCount;

    /// <summary>Raised whenever document content or selection changes.</summary>
    public event Action<RichTextContentChangedEventArgs>? DocumentChanged;

    /// <summary>Raised whenever the selection or active formatting changes.</summary>
    public event Action<RichTextSelection>? SelectionChanged;

    /* ----------------------------------------------------------------------------------------------------------
     * Loading & Selection
     * -------------------------------------------------------------------------------------------------------- */

    public void LoadDocument(RichTextDocument document, bool recordHistory = false, bool caretAtEnd = false)
    {
        ArgumentNullException.ThrowIfNull(document);
        var sel = caretAtEnd
            ? RichTextSelection.Caret(document.Blocks.Length - 1, document.Blocks[^1].Length)
            : RichTextSelection.Caret(0, 0);

        _document = document;
        _selection = ClampSelection(document, sel);
        ClearPendingStyle();
        _lastGesture = EditGesture.None;

        if (recordHistory)
        {
            _history.Record(_document, _selection, RichTextHistoryKind.Command, true, Clock());
        }
        else
        {
            _history.Reset(_document, _selection);
        }

        RefreshFindIfActive();
        NotifyChanged(contentChanged: true);
    }

    public void LoadMarkdown(string? markdown, bool recordHistory = false) =>
        LoadDocument(RichTextMarkdownConverter.FromMarkdown(markdown), recordHistory);

    public void LoadHtml(string? html, bool recordHistory = false) =>
        LoadDocument(RichTextHtmlConverter.FromHtml(html), recordHistory);

    public void SetSelection(RichTextSelection selection)
    {
        var clamped = ClampSelection(_document, selection);
        if (clamped == _selection)
        {
            return;
        }
        _selection = clamped;
        ClearPendingStyle();
        _lastGesture = EditGesture.None;
        SelectionChanged?.Invoke(_selection);
    }

    public void SetCaret(int blockIndex, int offset) =>
        SetSelection(RichTextSelection.Caret(blockIndex, offset));

    public void SelectAll()
    {
        int lastIdx = _document.Blocks.Length - 1;
        var all = RichTextSelection.Range(
            new RichTextPosition(0, 0),
            new RichTextPosition(lastIdx, _document.Blocks[lastIdx].Length));
        SetSelection(all);
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Active Formatting Queries
     * -------------------------------------------------------------------------------------------------------- */

    public RichTextBlockKind GetActiveBlockKind()
    {
        int idx = Math.Clamp(_selection.Start.BlockIndex, 0, _document.Blocks.Length - 1);
        return _document.Blocks[idx].Kind;
    }

    public RichTextMarks GetActiveMarks()
    {
        if (_selection.IsCollapsed)
        {
            return _pendingMarks ?? GetMarksAtCaret();
        }

        var start = _selection.Start;
        var end = _selection.End;
        RichTextMarks? common = null;

        for (int b = start.BlockIndex; b <= end.BlockIndex; b++)
        {
            var block = _document.Blocks[b];
            if (!block.IsTextual || block.Kind == RichTextBlockKind.CodeBlock)
            {
                continue;
            }
            int s = b == start.BlockIndex ? start.Offset : 0;
            int e = b == end.BlockIndex ? end.Offset : block.Length;
            if (e <= s) continue;

            var runs = block.SliceRuns(s, e);
            for (int r = 0; r < runs.Length; r++)
            {
                common = common.HasValue ? common.Value & runs[r].Marks : runs[r].Marks;
            }
        }

        return common ?? RichTextMarks.None;
    }

    public string? GetActiveLinkUrl()
    {
        if (_selection.IsCollapsed && _pendingLinkUrl is not null)
        {
            return _pendingLinkUrl;
        }
        int idx = Math.Clamp(_selection.Start.BlockIndex, 0, _document.Blocks.Length - 1);
        var block = _document.Blocks[idx];
        return block.IsTextual ? block.LinkAt(_selection.Start.Offset) : null;
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Text Insertion & Deletion
     * -------------------------------------------------------------------------------------------------------- */

    public void InsertText(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var blocks = _document.Blocks;
        var sel = _selection;

        if (!sel.IsCollapsed)
        {
            (blocks, sel) = DeleteRangeInternal(blocks, sel);
        }

        int blockIdx = Math.Clamp(sel.Start.BlockIndex, 0, blocks.Length - 1);
        var target = blocks[blockIdx];
        int offset = Math.Clamp(sel.Start.Offset, 0, target.Length);

        // If caret is on a non-textual block (HR, Image, Table), insert a new paragraph after it.
        if (!target.IsTextual)
        {
            var para = RichTextBlock.EmptyParagraph();
            blocks = blocks.Insert(blockIdx + 1, para);
            blockIdx++;
            target = para;
            offset = 0;
        }

        if (target.Kind == RichTextBlockKind.CodeBlock || normalized.IndexOf('\n') < 0)
        {
            RichTextRun run = target.Kind == RichTextBlockKind.CodeBlock
                ? new RichTextRun(normalized)
                : CreateStyledRun(normalized, target, offset);
            var updated = target.ReplaceRange(offset, offset, [run]);
            blocks = blocks.SetItem(blockIdx, updated);
            sel = RichTextSelection.Caret(blockIdx, offset + normalized.Length);
        }
        else
        {
            string[] lines = normalized.Split('\n');
            var beforeRuns = target.SliceRuns(0, offset);
            var afterRuns = target.SliceRuns(offset, target.Length);

            var firstRun = CreateStyledRun(lines[0], target, offset);
            var firstCombined = new List<RichTextRun>(beforeRuns.Length + 1);
            firstCombined.AddRange(beforeRuns);
            if (!string.IsNullOrEmpty(lines[0])) firstCombined.Add(firstRun);
            blocks = blocks.SetItem(blockIdx, target.WithRuns(firstCombined));

            int insertAt = blockIdx + 1;
            for (int l = 1; l < lines.Length - 1; l++)
            {
                var lineRun = CreateStyledRun(lines[l], target, offset);
                blocks = blocks.Insert(insertAt++, new RichTextBlock(
                    target.IsListItem ? target.Kind : RichTextBlockKind.Paragraph,
                    string.IsNullOrEmpty(lines[l]) ? null : [lineRun],
                    indentLevel: target.IsListItem ? target.IndentLevel : 0));
            }

            string lastLine = lines[^1];
            var lastRuns = new List<RichTextRun>(afterRuns.Length + 1);
            if (!string.IsNullOrEmpty(lastLine))
            {
                lastRuns.Add(CreateStyledRun(lastLine, target, offset));
            }
            lastRuns.AddRange(afterRuns);
            blocks = blocks.Insert(insertAt, new RichTextBlock(
                target.IsListItem ? target.Kind : RichTextBlockKind.Paragraph,
                lastRuns,
                indentLevel: target.IsListItem ? target.IndentLevel : 0));

            sel = RichTextSelection.Caret(insertAt, lastLine.Length);
        }

        bool boundary = _lastGesture != EditGesture.Insert ||
                        normalized.Contains('\n') ||
                        normalized.Contains(' ') ||
                        normalized.Contains('\t');
        _lastGesture = EditGesture.Insert;
        Commit(new RichTextDocument(blocks), sel, RichTextHistoryKind.Typing, boundary);
    }

    /// <summary>Replaces the plain text of a specific textual block while preserving its single-style marks when applicable.</summary>
    public void SetBlockText(int blockIndex, string? newText)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length)
        {
            return;
        }
        var block = _document.Blocks[blockIndex];
        if (!block.IsTextual)
        {
            return;
        }

        string text = (newText ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        if (string.Equals(block.PlainText, text, StringComparison.Ordinal))
        {
            return;
        }

        RichTextBlock updated;
        if (block.Kind == RichTextBlockKind.CodeBlock)
        {
            updated = block.WithPlainText(text);
        }
        else if (block.Runs.Length == 1)
        {
            var style = block.Runs[0];
            updated = block.WithRuns(string.IsNullOrEmpty(text) ? null : [style with { Text = text }]);
        }
        else if (block.Runs.IsDefaultOrEmpty && _pendingMarks is { } pending && pending != RichTextMarks.None)
        {
            updated = block.WithRuns(string.IsNullOrEmpty(text) ? null : [new RichTextRun(text, pending, _pendingLinkUrl, _pendingTextColor, _pendingBackgroundColor)]);
        }
        else
        {
            updated = ApplyDiffToRuns(block, text);
        }

        var blocks = _document.Blocks.SetItem(blockIndex, updated);
        int caretOffset = Math.Min(
            _selection.Focus.BlockIndex == blockIndex ? text.Length : updated.Length,
            updated.Length);
        bool boundary = _lastGesture != EditGesture.Insert || text.EndsWith(' ') || text.EndsWith('\n');
        _lastGesture = EditGesture.Insert;
        Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIndex, caretOffset), RichTextHistoryKind.Typing, boundary);
    }

    public bool DeleteSelection()
    {
        if (_selection.IsCollapsed)
        {
            return false;
        }

        var (blocks, sel) = DeleteRangeInternal(_document.Blocks, _selection);
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), sel, RichTextHistoryKind.Command, true);
        return true;
    }

    public void Backspace()
    {
        if (!_selection.IsCollapsed)
        {
            DeleteSelection();
            return;
        }

        var blocks = _document.Blocks;
        int blockIdx = Math.Clamp(_selection.Start.BlockIndex, 0, blocks.Length - 1);
        var block = blocks[blockIdx];
        int offset = Math.Clamp(_selection.Start.Offset, 0, block.Length);

        if (!block.IsTextual)
        {
            DeleteBlock(blockIdx);
            return;
        }

        if (offset == 0)
        {
            if (block.IndentLevel > 0)
            {
                blocks = blocks.SetItem(blockIdx, block.WithIndent(block.IndentLevel - 1));
                _lastGesture = EditGesture.None;
                Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIdx, 0), RichTextHistoryKind.Command, true);
                return;
            }
            if (block.Kind != RichTextBlockKind.Paragraph)
            {
                blocks = blocks.SetItem(blockIdx, block.WithKind(RichTextBlockKind.Paragraph));
                _lastGesture = EditGesture.None;
                Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIdx, 0), RichTextHistoryKind.Command, true);
                return;
            }
            if (blockIdx > 0)
            {
                var prev = blocks[blockIdx - 1];
                if (prev.IsAtomic)
                {
                    blocks = blocks.RemoveAt(blockIdx - 1);
                    _lastGesture = EditGesture.None;
                    Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIdx - 1, 0), RichTextHistoryKind.Command, true);
                }
                else if (prev.IsTextual)
                {
                    MergeBlocks(blockIdx - 1);
                }
            }
            return;
        }

        int prevOffset = PreviousGraphemeOffset(block.PlainText, offset);
        var updated = block.ReplaceRange(prevOffset, offset, null);
        blocks = blocks.SetItem(blockIdx, updated);
        bool boundary = _lastGesture != EditGesture.DeleteBackward;
        _lastGesture = EditGesture.DeleteBackward;
        Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIdx, prevOffset), RichTextHistoryKind.Typing, boundary);
    }

    public void DeleteForward()
    {
        if (!_selection.IsCollapsed)
        {
            DeleteSelection();
            return;
        }

        var blocks = _document.Blocks;
        int blockIdx = Math.Clamp(_selection.Start.BlockIndex, 0, blocks.Length - 1);
        var block = blocks[blockIdx];
        int offset = Math.Clamp(_selection.Start.Offset, 0, block.Length);

        if (!block.IsTextual)
        {
            DeleteBlock(blockIdx);
            return;
        }

        if (offset >= block.Length)
        {
            if (blockIdx + 1 < blocks.Length)
            {
                var next = blocks[blockIdx + 1];
                if (next.IsAtomic)
                {
                    blocks = blocks.RemoveAt(blockIdx + 1);
                    _lastGesture = EditGesture.None;
                    Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIdx, offset), RichTextHistoryKind.Command, true);
                }
                else if (next.IsTextual)
                {
                    MergeBlocks(blockIdx);
                }
            }
            return;
        }

        int nextOffset = NextGraphemeOffset(block.PlainText, offset);
        var updated = block.ReplaceRange(offset, nextOffset, null);
        blocks = blocks.SetItem(blockIdx, updated);
        bool boundary = _lastGesture != EditGesture.DeleteForward;
        _lastGesture = EditGesture.DeleteForward;
        Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIdx, offset), RichTextHistoryKind.Typing, boundary);
    }

    public void SplitBlock(bool forceNewBlock = false)
    {
        var blocks = _document.Blocks;
        var sel = _selection;
        if (!sel.IsCollapsed)
        {
            (blocks, sel) = DeleteRangeInternal(blocks, sel);
        }

        int blockIdx = Math.Clamp(sel.Start.BlockIndex, 0, blocks.Length - 1);
        var block = blocks[blockIdx];
        int offset = Math.Clamp(sel.Start.Offset, 0, block.Length);

        if (!block.IsTextual)
        {
            var newPara = RichTextBlock.EmptyParagraph();
            blocks = blocks.Insert(blockIdx + 1, newPara);
            _lastGesture = EditGesture.None;
            Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIdx + 1, 0), RichTextHistoryKind.Command, true);
            return;
        }

        if (block.Kind == RichTextBlockKind.CodeBlock && !forceNewBlock)
        {
            var updated = block.ReplaceRange(offset, offset, [new RichTextRun("\n")]);
            blocks = blocks.SetItem(blockIdx, updated);
            _lastGesture = EditGesture.None;
            Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIdx, offset + 1), RichTextHistoryKind.Command, true);
            return;
        }

        // Pressing Enter on an empty list item or blockquote exits or outdents it.
        if (block.IsEmpty && (block.IsListItem || block.Kind == RichTextBlockKind.BlockQuote) && !forceNewBlock)
        {
            if (block.IndentLevel > 0)
            {
                blocks = blocks.SetItem(blockIdx, block.WithIndent(block.IndentLevel - 1));
            }
            else
            {
                blocks = blocks.SetItem(blockIdx, block.WithKind(RichTextBlockKind.Paragraph));
            }
            _lastGesture = EditGesture.None;
            Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIdx, 0), RichTextHistoryKind.Command, true);
            return;
        }

        var leftRuns = block.SliceRuns(0, offset);
        var rightRuns = block.SliceRuns(offset, block.Length);

        var nextKind = block.Kind switch
        {
            RichTextBlockKind.Heading1 or RichTextBlockKind.Heading2 or RichTextBlockKind.Heading3 when offset >= block.Length
                => RichTextBlockKind.Paragraph,
            RichTextBlockKind.CodeBlock => RichTextBlockKind.Paragraph,
            _ => block.Kind,
        };

        var leftBlock = block.WithRuns(leftRuns);
        var rightBlock = new RichTextBlock(
            nextKind,
            rightRuns,
            isChecked: false,
            indentLevel: nextKind == block.Kind ? block.IndentLevel : 0,
            alignment: block.Alignment);

        blocks = blocks.SetItem(blockIdx, leftBlock).Insert(blockIdx + 1, rightBlock);
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIdx + 1, 0), RichTextHistoryKind.Command, true);
    }

    public bool MergeBlocks(int firstBlockIndex)
    {
        var blocks = _document.Blocks;
        if (firstBlockIndex < 0 || firstBlockIndex + 1 >= blocks.Length)
        {
            return false;
        }

        var first = blocks[firstBlockIndex];
        var second = blocks[firstBlockIndex + 1];
        if (!first.IsTextual || !second.IsTextual)
        {
            return false;
        }

        int joinOffset = first.Length;
        var combined = new List<RichTextRun>(first.Runs.Length + second.Runs.Length);
        combined.AddRange(first.Runs);
        combined.AddRange(second.Runs);

        var merged = first.WithRuns(combined);
        blocks = blocks.SetItem(firstBlockIndex, merged).RemoveAt(firstBlockIndex + 1);
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), RichTextSelection.Caret(firstBlockIndex, joinOffset), RichTextHistoryKind.Command, true);
        return true;
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Inline Formatting, Links & Colors
     * -------------------------------------------------------------------------------------------------------- */

    public void ToggleMark(RichTextMarks mark)
    {
        if (mark == RichTextMarks.None)
        {
            return;
        }

        if (_selection.IsCollapsed)
        {
            var current = _pendingMarks ?? GetMarksAtCaret();
            bool hasAll = (current & mark) == mark;
            if (hasAll)
            {
                current &= ~mark;
            }
            else
            {
                if ((mark & RichTextMarks.Superscript) != 0) current &= ~RichTextMarks.Subscript;
                if ((mark & RichTextMarks.Subscript) != 0) current &= ~RichTextMarks.Superscript;
                current |= mark;
            }
            _pendingMarks = current;
            SelectionChanged?.Invoke(_selection);
            return;
        }

        bool allHaveMark = SelectionHasMark(mark);
        TransformSelectedRuns(run =>
        {
            var updated = run.Marks;
            if (allHaveMark)
            {
                updated &= ~mark;
            }
            else
            {
                if ((mark & RichTextMarks.Superscript) != 0) updated &= ~RichTextMarks.Subscript;
                if ((mark & RichTextMarks.Subscript) != 0) updated &= ~RichTextMarks.Superscript;
                updated |= mark;
            }
            return run with { Marks = updated };
        });
    }

    public void SetLink(string? url)
    {
        string normalized = RichTextMarkdownConverter.NormalizeUrl(url);
        if (string.IsNullOrEmpty(normalized))
        {
            RemoveLink();
            return;
        }

        if (!RichTextHtmlConverter.IsSafeUrl(normalized))
        {
            return;
        }

        if (_selection.IsCollapsed)
        {
            _pendingLinkUrl = normalized;
            InsertText(normalized);
            _pendingLinkUrl = null;
            return;
        }

        TransformSelectedRuns(run => run with { LinkUrl = normalized });
    }

    public void RemoveLink()
    {
        if (_selection.IsCollapsed)
        {
            _pendingLinkUrl = null;
            SelectionChanged?.Invoke(_selection);
            return;
        }

        TransformSelectedRuns(run => run with { LinkUrl = null });
    }

    public void SetTextColor(string? color)
    {
        string? normalized = string.IsNullOrWhiteSpace(color) ? null : color.Trim();
        if (_selection.IsCollapsed)
        {
            _pendingTextColor = normalized;
            SelectionChanged?.Invoke(_selection);
            return;
        }

        TransformSelectedRuns(run => run with { TextColor = normalized });
    }

    public void SetBackgroundColor(string? color)
    {
        string? normalized = string.IsNullOrWhiteSpace(color) ? null : color.Trim();
        if (_selection.IsCollapsed)
        {
            _pendingBackgroundColor = normalized;
            SelectionChanged?.Invoke(_selection);
            return;
        }

        TransformSelectedRuns(run => run with { BackgroundColor = normalized });
    }

    public void ClearFormatting()
    {
        ClearPendingStyle();
        if (_selection.IsCollapsed)
        {
            int idx = Math.Clamp(_selection.Start.BlockIndex, 0, _document.Blocks.Length - 1);
            var block = _document.Blocks[idx];
            if (!block.IsTextual || block.Kind == RichTextBlockKind.CodeBlock)
            {
                return;
            }
            var plain = block.WithPlainText(block.PlainText);
            Commit(new RichTextDocument(_document.Blocks.SetItem(idx, plain)), _selection, RichTextHistoryKind.Command, true);
            return;
        }

        TransformSelectedRuns(run => new RichTextRun(run.Text));
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Block Commands, Lists, Tasks, Indent, Alignment
     * -------------------------------------------------------------------------------------------------------- */

    public void SetBlockKind(RichTextBlockKind kind)
    {
        var blocks = _document.Blocks;
        int startIdx = Math.Clamp(_selection.Start.BlockIndex, 0, blocks.Length - 1);
        int endIdx = Math.Clamp(_selection.End.BlockIndex, startIdx, blocks.Length - 1);

        bool changed = false;
        for (int i = startIdx; i <= endIdx; i++)
        {
            var block = blocks[i];
            if (!block.IsTextual && kind != RichTextBlockKind.Paragraph)
            {
                continue;
            }
            if (block.Kind != kind)
            {
                blocks = blocks.SetItem(i, block.WithKind(kind));
                changed = true;
            }
        }

        if (changed)
        {
            _lastGesture = EditGesture.None;
            Commit(new RichTextDocument(blocks), ClampSelection(new RichTextDocument(blocks), _selection), RichTextHistoryKind.Command, true);
        }
    }

    public void ToggleBlockKind(RichTextBlockKind kind)
    {
        var current = GetActiveBlockKind();
        SetBlockKind(current == kind ? RichTextBlockKind.Paragraph : kind);
    }

    public void SetBlockKindAt(int blockIndex, RichTextBlockKind kind)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length)
        {
            return;
        }
        var blocks = _document.Blocks.SetItem(blockIndex, _document.Blocks[blockIndex].WithKind(kind));
        var doc = new RichTextDocument(blocks);
        _lastGesture = EditGesture.None;
        Commit(doc, ClampSelection(doc, _selection), RichTextHistoryKind.Command, true);
    }

    public void SetAlignment(RichTextAlignment alignment)
    {
        var blocks = _document.Blocks;
        int startIdx = Math.Clamp(_selection.Start.BlockIndex, 0, blocks.Length - 1);
        int endIdx = Math.Clamp(_selection.End.BlockIndex, startIdx, blocks.Length - 1);

        bool changed = false;
        for (int i = startIdx; i <= endIdx; i++)
        {
            if (blocks[i].Alignment != alignment)
            {
                blocks = blocks.SetItem(i, blocks[i].WithAlignment(alignment));
                changed = true;
            }
        }

        if (changed)
        {
            _lastGesture = EditGesture.None;
            Commit(new RichTextDocument(blocks), _selection, RichTextHistoryKind.Command, true);
        }
    }

    public bool ToggleTaskChecked(int blockIndex)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length)
        {
            return false;
        }
        var block = _document.Blocks[blockIndex];
        if (block.Kind != RichTextBlockKind.TaskListItem)
        {
            return false;
        }

        var blocks = _document.Blocks.SetItem(blockIndex, block.WithChecked(!block.IsChecked));
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), _selection, RichTextHistoryKind.Command, true);
        return true;
    }

    public bool ToggleTaskChecked() => ToggleTaskChecked(_selection.Start.BlockIndex);

    public void Indent()
    {
        AdjustIndent(+1);
    }

    public void Outdent()
    {
        AdjustIndent(-1);
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Structural Inserts (HR, CodeBlock, Table, Image) & Block Reordering
     * -------------------------------------------------------------------------------------------------------- */

    public int InsertHorizontalRule()
    {
        return InsertStructuralBlock(RichTextBlock.CreateHorizontalRule(), addTrailingParagraph: true);
    }

    public int InsertCodeBlock(string? language = null, string? code = null)
    {
        var block = RichTextBlock.CreateCodeBlock(language, code);
        int idx = InsertStructuralBlock(block, addTrailingParagraph: false);
        SetCaret(idx, block.Length);
        return idx;
    }

    public bool SetCodeBlockLanguage(int blockIndex, string? language)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length || _document.Blocks[blockIndex].Kind != RichTextBlockKind.CodeBlock)
        {
            return false;
        }
        var updated = _document.Blocks[blockIndex].WithLanguage(language);
        if (updated.ContentEquals(_document.Blocks[blockIndex]))
        {
            return false;
        }
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(_document.Blocks.SetItem(blockIndex, updated)), _selection, RichTextHistoryKind.Command, true);
        return true;
    }

    public int InsertImage(string src, string? alt = null)
    {
        if (string.IsNullOrWhiteSpace(src) || !RichTextHtmlConverter.IsSafeUrl(src))
        {
            return -1;
        }
        return InsertStructuralBlock(RichTextBlock.CreateImage(src, alt), addTrailingParagraph: true);
    }

    public int InsertTable(int rows = 3, int columns = 3)
    {
        return InsertStructuralBlock(RichTextBlock.CreateTable(rows, columns), addTrailingParagraph: true);
    }

    public bool InsertTableRow(int blockIndex, int? afterRowIndex = null)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length)
        {
            return false;
        }
        var block = _document.Blocks[blockIndex];
        if (block.Kind != RichTextBlockKind.Table || block.TableRows.IsDefaultOrEmpty)
        {
            return false;
        }

        int cols = block.TableRows[0].Cells.Length;
        int insertAt = afterRowIndex.HasValue
            ? Math.Clamp(afterRowIndex.Value + 1, 1, block.TableRows.Length)
            : block.TableRows.Length;
        var rows = block.TableRows.Insert(insertAt, RichTextTableRow.CreateEmpty(cols, isHeader: false));
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(_document.Blocks.SetItem(blockIndex, block.WithTableRows(rows))), _selection, RichTextHistoryKind.Command, true);
        return true;
    }

    public bool DeleteTableRow(int blockIndex, int rowIndex)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length)
        {
            return false;
        }
        var block = _document.Blocks[blockIndex];
        if (block.Kind != RichTextBlockKind.Table || block.TableRows.Length <= 1 || rowIndex < 0 || rowIndex >= block.TableRows.Length)
        {
            return false;
        }

        var rows = block.TableRows.RemoveAt(rowIndex);
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(_document.Blocks.SetItem(blockIndex, block.WithTableRows(rows))), _selection, RichTextHistoryKind.Command, true);
        return true;
    }

    public bool InsertTableColumn(int blockIndex, int? afterColumnIndex = null)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length)
        {
            return false;
        }
        var block = _document.Blocks[blockIndex];
        if (block.Kind != RichTextBlockKind.Table || block.TableRows.IsDefaultOrEmpty)
        {
            return false;
        }

        int cols = block.TableRows[0].Cells.Length;
        int insertAt = afterColumnIndex.HasValue
            ? Math.Clamp(afterColumnIndex.Value + 1, 0, cols)
            : cols;

        var builder = ImmutableArray.CreateBuilder<RichTextTableRow>(block.TableRows.Length);
        for (int r = 0; r < block.TableRows.Length; r++)
        {
            var row = block.TableRows[r];
            var newCell = row.IsHeader
                ? RichTextTableCell.FromText($"Column {cols + 1}", isHeader: true)
                : RichTextTableCell.Empty(isHeader: false);
            builder.Add(new RichTextTableRow(row.Cells.Insert(insertAt, newCell), row.IsHeader));
        }

        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(_document.Blocks.SetItem(blockIndex, block.WithTableRows(builder.MoveToImmutable()))), _selection, RichTextHistoryKind.Command, true);
        return true;
    }

    public bool DeleteTableColumn(int blockIndex, int columnIndex)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length)
        {
            return false;
        }
        var block = _document.Blocks[blockIndex];
        if (block.Kind != RichTextBlockKind.Table || block.TableRows.IsDefaultOrEmpty || block.TableRows[0].Cells.Length <= 1)
        {
            return false;
        }

        int cols = block.TableRows[0].Cells.Length;
        if (columnIndex < 0 || columnIndex >= cols)
        {
            return false;
        }

        var builder = ImmutableArray.CreateBuilder<RichTextTableRow>(block.TableRows.Length);
        for (int r = 0; r < block.TableRows.Length; r++)
        {
            var row = block.TableRows[r];
            builder.Add(new RichTextTableRow(row.Cells.RemoveAt(columnIndex), row.IsHeader));
        }

        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(_document.Blocks.SetItem(blockIndex, block.WithTableRows(builder.MoveToImmutable()))), _selection, RichTextHistoryKind.Command, true);
        return true;
    }

    public bool SetTableCellText(int blockIndex, int rowIndex, int columnIndex, string? text)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length)
        {
            return false;
        }
        var block = _document.Blocks[blockIndex];
        if (block.Kind != RichTextBlockKind.Table ||
            rowIndex < 0 || rowIndex >= block.TableRows.Length ||
            columnIndex < 0 || columnIndex >= block.TableRows[rowIndex].Cells.Length)
        {
            return false;
        }

        var row = block.TableRows[rowIndex];
        var cell = row.Cells[columnIndex];
        string value = text ?? string.Empty;
        if (string.Equals(cell.PlainText, value, StringComparison.Ordinal))
        {
            return false;
        }

        var updatedRow = new RichTextTableRow(row.Cells.SetItem(columnIndex, cell.WithText(value)), row.IsHeader);
        var updatedRows = block.TableRows.SetItem(rowIndex, updatedRow);
        bool boundary = _lastGesture != EditGesture.Insert;
        _lastGesture = EditGesture.Insert;
        Commit(new RichTextDocument(_document.Blocks.SetItem(blockIndex, block.WithTableRows(updatedRows))), _selection, RichTextHistoryKind.Typing, boundary);
        return true;
    }

    public bool MoveBlockUp(int blockIndex)
    {
        if (blockIndex <= 0 || blockIndex >= _document.Blocks.Length)
        {
            return false;
        }
        var block = _document.Blocks[blockIndex];
        var blocks = _document.Blocks.RemoveAt(blockIndex).Insert(blockIndex - 1, block);
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIndex - 1, 0), RichTextHistoryKind.Command, true);
        return true;
    }

    public bool MoveBlockDown(int blockIndex)
    {
        if (blockIndex < 0 || blockIndex + 1 >= _document.Blocks.Length)
        {
            return false;
        }
        var block = _document.Blocks[blockIndex];
        var blocks = _document.Blocks.RemoveAt(blockIndex).Insert(blockIndex + 1, block);
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIndex + 1, 0), RichTextHistoryKind.Command, true);
        return true;
    }

    public bool DuplicateBlock(int blockIndex)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length)
        {
            return false;
        }
        var copy = _document.Blocks[blockIndex].WithNewId();
        var blocks = _document.Blocks.Insert(blockIndex + 1, copy);
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), RichTextSelection.Caret(blockIndex + 1, copy.Length), RichTextHistoryKind.Command, true);
        return true;
    }

    public bool DeleteBlock(int blockIndex)
    {
        if (blockIndex < 0 || blockIndex >= _document.Blocks.Length)
        {
            return false;
        }
        var blocks = _document.Blocks.RemoveAt(blockIndex);
        if (blocks.IsDefaultOrEmpty)
        {
            blocks = [RichTextBlock.EmptyParagraph()];
        }
        int nextIdx = Math.Clamp(blockIndex, 0, blocks.Length - 1);
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), RichTextSelection.Caret(nextIdx, 0), RichTextHistoryKind.Command, true);
        return true;
    }

    public int InsertBlockAfter(int blockIndex, RichTextBlock? block = null)
    {
        int insertAt = Math.Clamp(blockIndex + 1, 0, _document.Blocks.Length);
        var toInsert = block ?? RichTextBlock.EmptyParagraph();
        var blocks = _document.Blocks.Insert(insertAt, toInsert);
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), RichTextSelection.Caret(insertAt, 0), RichTextHistoryKind.Command, true);
        return insertAt;
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Undo / Redo
     * -------------------------------------------------------------------------------------------------------- */

    public bool Undo()
    {
        var snap = _history.Undo();
        if (snap is null)
        {
            return false;
        }
        _document = snap.Value.Document;
        _selection = ClampSelection(_document, snap.Value.Selection);
        ClearPendingStyle();
        _lastGesture = EditGesture.None;
        RefreshFindIfActive();
        NotifyChanged(contentChanged: true);
        return true;
    }

    public bool Redo()
    {
        var snap = _history.Redo();
        if (snap is null)
        {
            return false;
        }
        _document = snap.Value.Document;
        _selection = ClampSelection(_document, snap.Value.Selection);
        ClearPendingStyle();
        _lastGesture = EditGesture.None;
        RefreshFindIfActive();
        NotifyChanged(contentChanged: true);
        return true;
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Internal Helpers
     * -------------------------------------------------------------------------------------------------------- */

    private void Commit(RichTextDocument document, RichTextSelection selection, RichTextHistoryKind kind, bool forceBoundary)
    {
        var clamped = ClampSelection(document, selection);
        bool contentChanged = !_document.ContentEquals(document);
        _document = document;
        _selection = clamped;
        if (contentChanged)
        {
            _history.Record(_document, _selection, kind, forceBoundary, Clock());
            RefreshFindIfActive();
        }
        NotifyChanged(contentChanged);
    }

    private void NotifyChanged(bool contentChanged)
    {
        if (contentChanged)
        {
            DocumentChanged?.Invoke(new RichTextContentChangedEventArgs(_document));
        }
        SelectionChanged?.Invoke(_selection);
    }

    private void ClearPendingStyle()
    {
        _pendingMarks = null;
        _pendingLinkUrl = null;
        _pendingTextColor = null;
        _pendingBackgroundColor = null;
    }

    private RichTextMarks GetMarksAtCaret()
    {
        int idx = Math.Clamp(_selection.Start.BlockIndex, 0, _document.Blocks.Length - 1);
        var block = _document.Blocks[idx];
        return block.IsTextual && block.Kind != RichTextBlockKind.CodeBlock
            ? block.MarksAt(_selection.Start.Offset)
            : RichTextMarks.None;
    }

    private RichTextRun CreateStyledRun(string text, RichTextBlock target, int offset)
    {
        var marks = _pendingMarks ?? target.MarksAt(offset);
        string? link = _pendingLinkUrl ?? target.LinkAt(offset);
        string? fg = _pendingTextColor ?? target.TextColorAt(offset);
        string? bg = _pendingBackgroundColor ?? target.BackgroundColorAt(offset);
        return new RichTextRun(text, marks, link, fg, bg);
    }

    private bool SelectionHasMark(RichTextMarks mark)
    {
        var start = _selection.Start;
        var end = _selection.End;
        bool sawAny = false;

        for (int b = start.BlockIndex; b <= end.BlockIndex; b++)
        {
            var block = _document.Blocks[b];
            if (!block.IsTextual || block.Kind == RichTextBlockKind.CodeBlock) continue;
            int s = b == start.BlockIndex ? start.Offset : 0;
            int e = b == end.BlockIndex ? end.Offset : block.Length;
            if (e <= s) continue;

            var runs = block.SliceRuns(s, e);
            for (int r = 0; r < runs.Length; r++)
            {
                sawAny = true;
                if ((runs[r].Marks & mark) != mark)
                {
                    return false;
                }
            }
        }

        return sawAny;
    }

    private void TransformSelectedRuns(Func<RichTextRun, RichTextRun> transform)
    {
        var blocks = _document.Blocks;
        var start = _selection.Start;
        var end = _selection.End;
        bool changed = false;

        for (int b = start.BlockIndex; b <= end.BlockIndex; b++)
        {
            var block = blocks[b];
            if (!block.IsTextual || block.Kind == RichTextBlockKind.CodeBlock) continue;
            int s = b == start.BlockIndex ? start.Offset : 0;
            int e = b == end.BlockIndex ? end.Offset : block.Length;
            if (e <= s) continue;

            var updated = block.TransformRange(s, e, transform);
            if (!updated.ContentEquals(block))
            {
                blocks = blocks.SetItem(b, updated);
                changed = true;
            }
        }

        if (changed)
        {
            _lastGesture = EditGesture.None;
            Commit(new RichTextDocument(blocks), _selection, RichTextHistoryKind.Command, true);
        }
    }

    private void AdjustIndent(int delta)
    {
        var blocks = _document.Blocks;
        int startIdx = Math.Clamp(_selection.Start.BlockIndex, 0, blocks.Length - 1);
        int endIdx = Math.Clamp(_selection.End.BlockIndex, startIdx, blocks.Length - 1);
        bool changed = false;

        for (int i = startIdx; i <= endIdx; i++)
        {
            var block = blocks[i];
            int next = Math.Clamp(block.IndentLevel + delta, 0, RichTextBlock.MaxIndentLevel);
            if (next != block.IndentLevel)
            {
                blocks = blocks.SetItem(i, block.WithIndent(next));
                changed = true;
            }
        }

        if (changed)
        {
            _lastGesture = EditGesture.None;
            Commit(new RichTextDocument(blocks), _selection, RichTextHistoryKind.Command, true);
        }
    }

    private int InsertStructuralBlock(RichTextBlock block, bool addTrailingParagraph)
    {
        var blocks = _document.Blocks;
        int currentIdx = Math.Clamp(_selection.Start.BlockIndex, 0, blocks.Length - 1);
        var current = blocks[currentIdx];

        int insertAt;
        if (current.Kind == RichTextBlockKind.Paragraph && current.IsEmpty)
        {
            blocks = blocks.SetItem(currentIdx, block);
            insertAt = currentIdx;
        }
        else
        {
            insertAt = currentIdx + 1;
            blocks = blocks.Insert(insertAt, block);
        }

        int caretBlock = insertAt;
        if (addTrailingParagraph)
        {
            if (insertAt + 1 >= blocks.Length || !blocks[insertAt + 1].IsTextual)
            {
                blocks = blocks.Insert(insertAt + 1, RichTextBlock.EmptyParagraph());
            }
            caretBlock = insertAt + 1;
        }

        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), RichTextSelection.Caret(caretBlock, 0), RichTextHistoryKind.Command, true);
        return insertAt;
    }

    private static (ImmutableArray<RichTextBlock> Blocks, RichTextSelection Selection) DeleteRangeInternal(
        ImmutableArray<RichTextBlock> blocks,
        RichTextSelection selection)
    {
        var start = selection.Start;
        var end = selection.End;
        int startIdx = Math.Clamp(start.BlockIndex, 0, blocks.Length - 1);
        int endIdx = Math.Clamp(end.BlockIndex, startIdx, blocks.Length - 1);

        if (startIdx == endIdx)
        {
            var block = blocks[startIdx];
            if (!block.IsTextual)
            {
                var removed = blocks.RemoveAt(startIdx);
                if (removed.IsDefaultOrEmpty) removed = [RichTextBlock.EmptyParagraph()];
                int idx = Math.Clamp(startIdx, 0, removed.Length - 1);
                return (removed, RichTextSelection.Caret(idx, 0));
            }

            int s = Math.Clamp(start.Offset, 0, block.Length);
            int e = Math.Clamp(end.Offset, s, block.Length);
            var updated = block.ReplaceRange(s, e, null);
            return (blocks.SetItem(startIdx, updated), RichTextSelection.Caret(startIdx, s));
        }

        var first = blocks[startIdx];
        var last = blocks[endIdx];

        var builder = ImmutableArray.CreateBuilder<RichTextBlock>(blocks.Length - (endIdx - startIdx));
        for (int i = 0; i < startIdx; i++)
        {
            builder.Add(blocks[i]);
        }

        int caretOffset = 0;
        if (first.IsTextual && last.IsTextual)
        {
            int s = Math.Clamp(start.Offset, 0, first.Length);
            int e = Math.Clamp(end.Offset, 0, last.Length);
            var mergedRuns = new List<RichTextRun>();
            mergedRuns.AddRange(first.SliceRuns(0, s));
            mergedRuns.AddRange(last.SliceRuns(e, last.Length));
            builder.Add(first.WithRuns(mergedRuns));
            caretOffset = s;
        }
        else if (first.IsTextual)
        {
            int s = Math.Clamp(start.Offset, 0, first.Length);
            builder.Add(first.WithRuns(first.SliceRuns(0, s)));
            caretOffset = s;
        }
        else if (last.IsTextual)
        {
            int e = Math.Clamp(end.Offset, 0, last.Length);
            builder.Add(last.WithRuns(last.SliceRuns(e, last.Length)));
            caretOffset = 0;
        }
        else
        {
            builder.Add(RichTextBlock.EmptyParagraph());
            caretOffset = 0;
        }

        for (int i = endIdx + 1; i < blocks.Length; i++)
        {
            builder.Add(blocks[i]);
        }

        var resultBlocks = builder.ToImmutable();
        return (resultBlocks, RichTextSelection.Caret(startIdx, caretOffset));
    }

    private static RichTextBlock ApplyDiffToRuns(RichTextBlock block, string newText)
    {
        string oldText = block.PlainText;
        int prefix = 0;
        int minLen = Math.Min(oldText.Length, newText.Length);
        while (prefix < minLen && oldText[prefix] == newText[prefix])
        {
            prefix++;
        }

        int oldSuffix = oldText.Length;
        int newSuffix = newText.Length;
        while (oldSuffix > prefix && newSuffix > prefix && oldText[oldSuffix - 1] == newText[newSuffix - 1])
        {
            oldSuffix--;
            newSuffix--;
        }

        string inserted = newText.Substring(prefix, newSuffix - prefix);
        if (inserted.Length == 0)
        {
            return block.ReplaceRange(prefix, oldSuffix, null);
        }

        var styleRun = block.RunAt(prefix);
        var replacement = styleRun is not null
            ? styleRun with { Text = inserted }
            : new RichTextRun(inserted);
        return block.ReplaceRange(prefix, oldSuffix, [replacement]);
    }

    private static RichTextSelection ClampSelection(RichTextDocument document, RichTextSelection selection)
    {
        int maxBlock = document.Blocks.Length - 1;
        int aBlock = Math.Clamp(selection.Anchor.BlockIndex, 0, maxBlock);
        int fBlock = Math.Clamp(selection.Focus.BlockIndex, 0, maxBlock);
        int aOffset = Math.Clamp(selection.Anchor.Offset, 0, document.Blocks[aBlock].Length);
        int fOffset = Math.Clamp(selection.Focus.Offset, 0, document.Blocks[fBlock].Length);
        return new RichTextSelection(new RichTextPosition(aBlock, aOffset), new RichTextPosition(fBlock, fOffset));
    }

    private static int NextGraphemeOffset(string text, int offset)
    {
        if (offset >= text.Length) return text.Length;
        return Math.Min(text.Length, offset + Math.Max(1, StringInfo.GetNextTextElementLength(text, offset)));
    }

    private static int PreviousGraphemeOffset(string text, int offset)
    {
        if (offset <= 0) return 0;
        if (text[offset - 1] == '\n') return offset - 1;
        int start = offset >= 2 ? text.LastIndexOf('\n', offset - 2) + 1 : 0;
        int i = start;
        int prev = start;
        while (i < offset)
        {
            prev = i;
            i += Math.Max(1, StringInfo.GetNextTextElementLength(text, i));
        }
        return prev;
    }
}
