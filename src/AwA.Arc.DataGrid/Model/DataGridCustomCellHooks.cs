using System;
using System.Globalization;
using AwAUI.UI;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Read-only context supplied to <see cref="DataGridColumn.CellTemplate"/> when rendering a custom cell.
/// </summary>
public sealed class DataGridCellRenderContext
{
    /// <summary>The row currently being rendered.</summary>
    public required DataGridRow Row { get; init; }

    /// <summary>The column definition for this cell.</summary>
    public required DataGridColumn Column { get; init; }

    /// <summary>The backing <see cref="DataGridStore"/>.</summary>
    public required DataGridStore Store { get; init; }

    /// <summary>Zero-based row index in the current display view.</summary>
    public required int DisplayRowIndex { get; init; }

    /// <summary>Zero-based column index in the current visible column list.</summary>
    public required int VisibleColumnIndex { get; init; }

    /// <summary>Current raw value stored for this cell.</summary>
    public object? Value { get; init; }

    /// <summary>Formatted display string produced by <see cref="DataGridValueFormat"/>.</summary>
    public required string FormattedValue { get; init; }

    /// <summary>True when this cell is part of the current selection.</summary>
    public required bool IsSelected { get; init; }

    /// <summary>True when this cell is the active focus cell.</summary>
    public required bool IsActive { get; init; }

    /// <summary>True when this cell is currently in inline edit mode.</summary>
    public required bool IsEditing { get; init; }

    /// <summary>True when this cell has a validation error in the current validation snapshot.</summary>
    public required bool HasError { get; init; }

    /// <summary>Validation error message when <see cref="HasError"/> is true.</summary>
    public string? ErrorMessage { get; init; }

    /// <summary>Effective formatting/parsing culture of the grid.</summary>
    public required CultureInfo Culture { get; init; }

    /// <summary>Starts inline editing on this cell (no-op if the column is not editable).</summary>
    public required Action BeginEdit { get; init; }

    /// <summary>
    /// Validates and writes a new value for this cell directly through <see cref="DataGridStore"/>,
    /// recording undo/redo history and raising cell-change notifications.
    /// </summary>
    public required Func<object?, DataGridValidationResult> SetValue { get; init; }
}

/// <summary>
/// Active inline-editing lifecycle context supplied to <see cref="DataGridColumn.CellEditorTemplate"/>.
/// <para>
/// Custom editors share the grid's <see cref="DataGridEditSession"/>, validation, undo/redo stack,
/// change events, and viewport focus restoration. Attach <see cref="EditorRef"/> to the editor's
/// primary focusable element so the grid focuses it automatically after layout.
/// </para>
/// </summary>
public sealed class DataGridCellEditorContext
{
    /// <summary>The row currently being edited.</summary>
    public required DataGridRow Row { get; init; }

    /// <summary>The column definition for this cell.</summary>
    public required DataGridColumn Column { get; init; }

    /// <summary>The backing <see cref="DataGridStore"/>.</summary>
    public required DataGridStore Store { get; init; }

    /// <summary>Zero-based row index in the current display view.</summary>
    public required int DisplayRowIndex { get; init; }

    /// <summary>Zero-based column index in the current visible column list.</summary>
    public required int VisibleColumnIndex { get; init; }

    /// <summary>The original cell value captured when editing began.</summary>
    public object? OriginalValue { get; init; }

    /// <summary>
    /// Current typed draft value. Returns the latest value passed to <see cref="UpdateDraftValue"/>
    /// when <see cref="HasDraftValue"/> is true, or <see cref="OriginalValue"/> otherwise.
    /// </summary>
    public object? DraftValue { get; init; }

    /// <summary>True when the active edit session holds a structured/typed draft set via <see cref="UpdateDraftValue"/>.</summary>
    public required bool HasDraftValue { get; init; }

    /// <summary>Current text draft managed by <see cref="DataGridEditSession"/>.</summary>
    public required string DraftText { get; init; }

    /// <summary>
    /// Non-null when editing started by typing a printable character directly on the focused grid;
    /// null when started via double-click, F2, Enter, or <see cref="DataGridCellRenderContext.BeginEdit"/>.
    /// </summary>
    public string? InitialTypedText { get; init; }

    /// <summary>Current validation state of the edit session.</summary>
    public required DataGridValidationResult Validation { get; init; }

    /// <summary>True when <see cref="Validation"/> succeeded.</summary>
    public bool IsValid => Validation.IsValid;

    /// <summary>Validation error message when <see cref="IsValid"/> is false.</summary>
    public string? ErrorMessage => Validation.ErrorMessage;

    /// <summary>Effective formatting/parsing culture of the grid.</summary>
    public required CultureInfo Culture { get; init; }

    /// <summary>
    /// Element ref managed by the grid for automatic post-layout focus. Assign this to the primary
    /// focusable node returned by the custom editor (for example <c>new Input { Ref = ctx.EditorRef, ... }</c>).
    /// </summary>
    public required Ref<Element> EditorRef { get; init; }

    /// <summary>Updates the session's text draft and clears any previous structured draft and validation error.</summary>
    public required Action<string> UpdateDraft { get; init; }

    /// <summary>Updates the session's structured/typed draft value without text-parsing roundtrips.</summary>
    public required Action<object?> UpdateDraftValue { get; init; }

    /// <summary>
    /// Validates and commits the current draft (<see cref="DraftValue"/> if <see cref="HasDraftValue"/> is true,
    /// otherwise <see cref="DraftText"/> parsed for the column type). Optionally moves the active cell
    /// (<see cref="DataGridNavigationKey.Enter"/>, <see cref="DataGridNavigationKey.Tab"/>, or
    /// <see cref="DataGridNavigationKey.ShiftTab"/>) and restores focus to the grid viewport on success.
    /// On validation failure, keeps the editor open and does not mutate the store.
    /// </summary>
    public required Func<DataGridNavigationKey?, DataGridValidationResult> Commit { get; init; }

    /// <summary>
    /// Validates and commits an explicit typed value directly through <see cref="DataGridStore"/>,
    /// optionally moving the active cell and restoring focus to the grid viewport on success.
    /// </summary>
    public required Func<object?, DataGridNavigationKey?, DataGridValidationResult> CommitValue { get; init; }

    /// <summary>Cancels the active edit session without modifying the store and restores focus to the grid viewport.</summary>
    public required Action Cancel { get; init; }

    /// <summary>
    /// Default inline-editor key handler supporting <c>Escape</c> (cancel + restore focus) and
    /// <c>Tab</c>/<c>Shift+Tab</c> (commit + move horizontally). Custom editors may attach this to <c>OnKeyDown</c>.
    /// </summary>
    public required Action<KeyEvent> HandleKeyDown { get; init; }
}
