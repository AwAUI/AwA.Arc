using System;
using System.Collections.Generic;

namespace AwA.Arc.RichTextEditor;

internal enum RichTextHistoryKind
{
    Typing,
    Command,
}

/// <summary>
/// Bounded, coalescing undo/redo history stack storing immutable <see cref="RichTextDocument"/> and
/// <see cref="RichTextSelection"/> snapshots.
/// </summary>
internal sealed class RichTextHistory
{
    public const int MaxSnapshots = 300;
    public const long CoalesceMilliseconds = 1000;

    internal readonly record struct Snapshot(
        RichTextDocument Document,
        RichTextSelection Selection,
        RichTextHistoryKind Kind,
        long TimestampMs);

    private readonly List<Snapshot> _stack = new(32);
    private int _index = -1;

    public bool CanUndo => _index > 0;
    public bool CanRedo => _index >= 0 && _index < _stack.Count - 1;
    public int UndoCount => Math.Max(0, _index);
    public int RedoCount => _index >= 0 ? Math.Max(0, _stack.Count - 1 - _index) : 0;

    public void Reset(RichTextDocument document, RichTextSelection selection)
    {
        _stack.Clear();
        _stack.Add(new Snapshot(document, selection, RichTextHistoryKind.Command, 0));
        _index = 0;
    }

    public void Record(
        RichTextDocument document,
        RichTextSelection selection,
        RichTextHistoryKind kind,
        bool forceBoundary,
        long nowMs)
    {
        if (_index < 0)
        {
            Reset(document, selection);
            return;
        }

        var top = _stack[_index];
        if (top.Document.ContentEquals(document))
        {
            _stack[_index] = top with { Document = document, Selection = selection };
            return;
        }

        if (_index < _stack.Count - 1)
        {
            _stack.RemoveRange(_index + 1, _stack.Count - _index - 1);
        }

        if (kind == RichTextHistoryKind.Typing &&
            top.Kind == RichTextHistoryKind.Typing &&
            _index > 0 &&
            !forceBoundary &&
            nowMs - top.TimestampMs < CoalesceMilliseconds)
        {
            _stack[_index] = new Snapshot(document, selection, kind, top.TimestampMs);
            return;
        }

        _stack.Add(new Snapshot(document, selection, kind, nowMs));
        if (_stack.Count > MaxSnapshots)
        {
            _stack.RemoveAt(0);
        }
        _index = _stack.Count - 1;
    }

    public Snapshot? Undo()
    {
        if (!CanUndo)
        {
            return null;
        }
        _index--;
        return _stack[_index];
    }

    public Snapshot? Redo()
    {
        if (!CanRedo)
        {
            return null;
        }
        _index++;
        return _stack[_index];
    }
}
