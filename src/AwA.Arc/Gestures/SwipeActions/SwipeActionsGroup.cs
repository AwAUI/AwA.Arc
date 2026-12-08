using System;
using System.Collections.Generic;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Coordinated group managing a set of <see cref="SwipeActionsRow"/> instances so at most one row stays open at a time.
/// Starting a swipe, opening a row, or opening its More actions menu automatically closes any sibling open row.
/// </summary>
public sealed class SwipeActionsGroup
{
    private readonly List<SwipeActionsRow> _rows = new();
    private SwipeActionsRow? _openRow;

    /// <summary>The row currently open (or opening), or null.</summary>
    public SwipeActionsRow? OpenRow => _openRow;

    /// <summary>Identifier (<see cref="SwipeActionsRow.RowId"/> or <see cref="SwipeActionsRow.Label"/>) of the open row, or null.</summary>
    public string? OpenRowId => _openRow?.EffectiveRowId;

    /// <summary>Raised whenever the open row changes.</summary>
    public event Action<SwipeActionsRow?>? OpenRowChanged;

    /// <summary>Raised whenever any registered row enters or exits the leaving/collapsing state.</summary>
    public event Action? LeavingChanged;

    /// <summary>True when at least one row is registered and every registered row is currently leaving.</summary>
    public bool AreAllRowsLeaving
    {
        get
        {
            if (_rows.Count == 0)
            {
                return false;
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                if (!_rows[i].IsLeaving)
                {
                    return false;
                }
            }
            return true;
        }
    }

    /// <summary>Closes the currently open row, if any.</summary>
    public void CloseRows() => _openRow?.Close();

    internal void Register(SwipeActionsRow row)
    {
        if (!_rows.Contains(row))
        {
            _rows.Add(row);
        }
    }

    internal void Unregister(SwipeActionsRow row)
    {
        _rows.Remove(row);
        if (ReferenceEquals(_openRow, row))
        {
            _openRow = null;
            OpenRowChanged?.Invoke(null);
        }
        LeavingChanged?.Invoke();
    }

    /// <summary>Enforces single-open row coordination: puts the previously open sibling away.</summary>
    internal void NotifyRowOpened(SwipeActionsRow row)
    {
        if (ReferenceEquals(_openRow, row))
        {
            return;
        }
        var previous = _openRow;
        _openRow = row;
        previous?.CloseForOthers();
        OpenRowChanged?.Invoke(row);
    }

    internal void NotifyRowClosed(SwipeActionsRow row)
    {
        if (ReferenceEquals(_openRow, row))
        {
            _openRow = null;
            OpenRowChanged?.Invoke(null);
        }
    }

    internal void NotifyRowLeavingChanged() => LeavingChanged?.Invoke();

    /// <summary>
    /// Focus target when a row is removed from its menu: next staying row's More button, else previous one's, else null.
    /// </summary>
    internal Element? NeighbourFocusTarget(SwipeActionsRow row)
    {
        int index = _rows.IndexOf(row);
        if (index < 0)
        {
            return null;
        }
        for (int i = index + 1; i < _rows.Count; i++)
        {
            if (!_rows[i].IsLeaving && _rows[i].MoreButtonElement is { IsAttached: true } nextMore)
            {
                return nextMore;
            }
        }
        for (int i = index - 1; i >= 0; i--)
        {
            if (!_rows[i].IsLeaving && _rows[i].MoreButtonElement is { IsAttached: true } prevMore)
            {
                return prevMore;
            }
        }
        return null;
    }
}
