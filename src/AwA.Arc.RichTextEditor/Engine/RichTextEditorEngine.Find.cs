using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace AwA.Arc.RichTextEditor;

public sealed partial class RichTextEditorEngine
{
    private readonly List<RichTextFindMatch> _findMatches = [];
    private string _findQuery = string.Empty;
    private bool _findMatchCase;
    private int _activeMatchIndex = -1;

    public IReadOnlyList<RichTextFindMatch> FindMatches => _findMatches;
    public int ActiveMatchIndex => _activeMatchIndex;
    public string FindQuery => _findQuery;
    public bool FindMatchCase => _findMatchCase;

    /// <summary>
    /// Searches all textual blocks for <paramref name="query"/>, updates <see cref="FindMatches"/> and
    /// <see cref="ActiveMatchIndex"/>, and selects the first match at or after the current caret.
    /// </summary>
    public IReadOnlyList<RichTextFindMatch> Find(string? query, bool matchCase = false)
    {
        _findQuery = query ?? string.Empty;
        _findMatchCase = matchCase;
        _findMatches.Clear();
        _activeMatchIndex = -1;

        if (string.IsNullOrEmpty(_findQuery))
        {
            SelectionChanged?.Invoke(_selection);
            return _findMatches;
        }

        ComputeMatches(_document, _findQuery, _findMatchCase, _findMatches);

        if (_findMatches.Count > 0)
        {
            var from = _selection.Start;
            int idx = _findMatches.FindIndex(m => new RichTextPosition(m.BlockIndex, m.Start) >= from);
            _activeMatchIndex = idx >= 0 ? idx : 0;
            var active = _findMatches[_activeMatchIndex];
            _selection = RichTextSelection.Range(active.BlockIndex, active.Start, active.End);
        }

        SelectionChanged?.Invoke(_selection);
        return _findMatches;
    }

    /// <summary>Advances to the next match (wrapping around) and selects it.</summary>
    public RichTextFindMatch? NextMatch()
    {
        if (_findMatches.Count == 0)
        {
            return null;
        }

        _activeMatchIndex = (_activeMatchIndex + 1) % _findMatches.Count;
        var match = _findMatches[_activeMatchIndex];
        _selection = RichTextSelection.Range(match.BlockIndex, match.Start, match.End);
        SelectionChanged?.Invoke(_selection);
        return match;
    }

    /// <summary>Moves to the previous match (wrapping around) and selects it.</summary>
    public RichTextFindMatch? PreviousMatch()
    {
        if (_findMatches.Count == 0)
        {
            return null;
        }

        _activeMatchIndex = _activeMatchIndex <= 0 ? _findMatches.Count - 1 : _activeMatchIndex - 1;
        var match = _findMatches[_activeMatchIndex];
        _selection = RichTextSelection.Range(match.BlockIndex, match.Start, match.End);
        SelectionChanged?.Invoke(_selection);
        return match;
    }

    /// <summary>Replaces the currently active find match with <paramref name="replacement"/> as a single undoable step.</summary>
    public bool ReplaceCurrent(string? replacement)
    {
        if (_findMatches.Count == 0 || _activeMatchIndex < 0 || _activeMatchIndex >= _findMatches.Count)
        {
            return false;
        }

        var match = _findMatches[_activeMatchIndex];
        if (!StillMatches(match, _findQuery, _findMatchCase))
        {
            Find(_findQuery, _findMatchCase);
            if (_findMatches.Count == 0 || _activeMatchIndex < 0)
            {
                return false;
            }
            match = _findMatches[_activeMatchIndex];
        }

        string rep = replacement ?? string.Empty;
        var block = _document.Blocks[match.BlockIndex];
        var updatedBlock = ReplaceMatchInBlock(block, match, rep);
        var blocks = _document.Blocks.SetItem(match.BlockIndex, updatedBlock);
        var nextSel = RichTextSelection.Range(match.BlockIndex, match.Start, match.Start + rep.Length);
        int previousIndex = _activeMatchIndex;

        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), nextSel, RichTextHistoryKind.Command, true);

        if (_findMatches.Count > 0)
        {
            _activeMatchIndex = Math.Min(previousIndex, _findMatches.Count - 1);
        }
        return true;
    }

    /// <summary>Replaces all current find matches with <paramref name="replacement"/> in a single undo step.</summary>
    public int ReplaceAll(string? replacement) =>
        ReplaceAll(_findQuery, replacement ?? string.Empty, _findMatchCase);

    /// <summary>Finds and replaces every occurrence of <paramref name="query"/> with <paramref name="replacement"/> in a single undo step.</summary>
    public int ReplaceAll(string? query, string? replacement, bool matchCase = false)
    {
        string q = query ?? string.Empty;
        if (string.IsNullOrEmpty(q))
        {
            return 0;
        }

        var matches = new List<RichTextFindMatch>();
        ComputeMatches(_document, q, matchCase, matches);
        if (matches.Count == 0)
        {
            return 0;
        }

        string rep = replacement ?? string.Empty;
        var blocks = _document.Blocks;
        // Iterate back-to-front so earlier offsets inside the same block remain valid.
        for (int i = matches.Count - 1; i >= 0; i--)
        {
            var match = matches[i];
            blocks = blocks.SetItem(match.BlockIndex, ReplaceMatchInBlock(blocks[match.BlockIndex], match, rep));
        }

        var last = matches[^1];
        int caretOffset = Math.Min(blocks[last.BlockIndex].Length, last.Start + rep.Length);
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), RichTextSelection.Caret(last.BlockIndex, caretOffset), RichTextHistoryKind.Command, true);
        return matches.Count;
    }

    /// <summary>Clears the active find query and match highlights.</summary>
    public void ClearFind()
    {
        _findQuery = string.Empty;
        _findMatches.Clear();
        _activeMatchIndex = -1;
        SelectionChanged?.Invoke(_selection);
    }

    private void RefreshFindIfActive()
    {
        if (string.IsNullOrEmpty(_findQuery))
        {
            _findMatches.Clear();
            _activeMatchIndex = -1;
            return;
        }

        _findMatches.Clear();
        ComputeMatches(_document, _findQuery, _findMatchCase, _findMatches);
        if (_findMatches.Count == 0)
        {
            _activeMatchIndex = -1;
        }
        else if (_activeMatchIndex < 0 || _activeMatchIndex >= _findMatches.Count)
        {
            _activeMatchIndex = 0;
        }
    }

    private bool StillMatches(RichTextFindMatch match, string query, bool matchCase)
    {
        if (match.BlockIndex < 0 || match.BlockIndex >= _document.Blocks.Length)
        {
            return false;
        }
        var block = _document.Blocks[match.BlockIndex];
        if (!block.IsTextual || match.End > block.Length || match.Length != query.Length)
        {
            return false;
        }
        return string.Compare(
            block.PlainText,
            match.Start,
            query,
            0,
            query.Length,
            matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase) == 0;
    }

    private static void ComputeMatches(RichTextDocument document, string query, bool matchCase, List<RichTextFindMatch> output)
    {
        var comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        for (int i = 0; i < document.Blocks.Length; i++)
        {
            var block = document.Blocks[i];
            if (!block.IsTextual || block.Length < query.Length)
            {
                continue;
            }
            string text = block.PlainText;
            int at = text.IndexOf(query, comparison);
            while (at >= 0)
            {
                output.Add(new RichTextFindMatch(i, at, query.Length));
                int nextStart = at + query.Length;
                at = nextStart <= text.Length ? text.IndexOf(query, nextStart, comparison) : -1;
            }
        }
    }

    private static RichTextBlock ReplaceMatchInBlock(RichTextBlock block, RichTextFindMatch match, string replacement)
    {
        string normalized = replacement.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        if (block.Kind == RichTextBlockKind.CodeBlock)
        {
            return block.ReplaceRange(match.Start, match.End, normalized.Length == 0 ? null : [new RichTextRun(normalized)]);
        }

        string singleLine = normalized.Replace('\n', ' ');
        if (singleLine.Length == 0)
        {
            return block.ReplaceRange(match.Start, match.End, null);
        }

        var style = block.RunAt(match.Start + 1);
        var run = style is not null ? style with { Text = singleLine } : new RichTextRun(singleLine);
        return block.ReplaceRange(match.Start, match.End, [run]);
    }
}
