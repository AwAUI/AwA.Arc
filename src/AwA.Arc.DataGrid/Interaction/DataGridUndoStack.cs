using System;
using System.Collections.Generic;

namespace AwA.Arc.DataGrid;

/// <summary>Row addition or deletion entry stored inside a <see cref="DataGridCommand"/>.</summary>
public readonly record struct DataGridRowMutation(int Index, DataGridRow Row);

/// <summary>Atomic undoable mutation covering cell edits, bulk paste, fill, clear, and row add/delete.</summary>
public sealed class DataGridCommand
{
    public DataGridCommand(
        string description,
        DataGridChangeReason reason,
        IReadOnlyList<DataGridCellChange>? cellChanges = null,
        IReadOnlyList<DataGridRowMutation>? addedRows = null,
        IReadOnlyList<DataGridRowMutation>? deletedRows = null,
        DataGridCellRange? selectionRange = null)
    {
        Description = description ?? string.Empty;
        Reason = reason;
        CellChanges = cellChanges ?? Array.Empty<DataGridCellChange>();
        AddedRows = addedRows ?? Array.Empty<DataGridRowMutation>();
        DeletedRows = deletedRows ?? Array.Empty<DataGridRowMutation>();
        SelectionRange = selectionRange;
    }

    public string Description { get; }

    public DataGridChangeReason Reason { get; }

    public IReadOnlyList<DataGridCellChange> CellChanges { get; }

    public IReadOnlyList<DataGridRowMutation> AddedRows { get; }

    public IReadOnlyList<DataGridRowMutation> DeletedRows { get; }

    public DataGridCellRange? SelectionRange { get; }

    public bool IsEmpty => CellChanges.Count == 0 && AddedRows.Count == 0 && DeletedRows.Count == 0;
}

/// <summary>Bounded Undo/Redo stack for <see cref="DataGridStore"/> commands.</summary>
public sealed class DataGridUndoStack
{
    private readonly LinkedList<DataGridCommand> _undo = new();
    private readonly Stack<DataGridCommand> _redo = new();
    private int _limit = 100;

    public int Limit
    {
        get => _limit;
        set
        {
            _limit = Math.Max(0, value);
            Trim();
        }
    }

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    public int UndoCount => _undo.Count;

    public int RedoCount => _redo.Count;

    public void Push(DataGridCommand command)
    {
        if (command is null || command.IsEmpty)
        {
            return;
        }
        _redo.Clear();
        if (_limit <= 0)
        {
            _undo.Clear();
            return;
        }
        _undo.AddLast(command);
        Trim();
    }

    public DataGridCommand? PopUndo()
    {
        if (_undo.Last is not { } last)
        {
            return null;
        }
        _undo.RemoveLast();
        _redo.Push(last.Value);
        return last.Value;
    }

    public DataGridCommand? PopRedo()
    {
        if (_redo.Count == 0)
        {
            return null;
        }
        DataGridCommand cmd = _redo.Pop();
        _undo.AddLast(cmd);
        Trim();
        return cmd;
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
    }

    private void Trim()
    {
        while (_undo.Count > _limit)
        {
            _undo.RemoveFirst();
        }
    }
}
