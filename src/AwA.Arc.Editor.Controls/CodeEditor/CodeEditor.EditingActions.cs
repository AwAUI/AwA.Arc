namespace AwA.Arc;

public sealed partial class CodeEditor
{
    // ---- Code Folding ----

    /// <summary>Folds the innermost foldable region containing the primary cursor.</summary>
    public void FoldAtCursor()
    {
        if (Model.IsDisposed() || ViewModel is null) return;
        GetContribution<FoldingController>(FoldingController.Id)?.FoldAtCursor();
    }

    /// <summary>Unfolds the innermost collapsed region containing the primary cursor.</summary>
    public void UnfoldAtCursor()
    {
        if (Model.IsDisposed() || ViewModel is null) return;
        GetContribution<FoldingController>(FoldingController.Id)?.UnfoldAtCursor();
    }

    /// <summary>Toggles the fold state of the region starting at or enclosing the primary cursor.</summary>
    public void ToggleFoldAtCursor()
    {
        if (Model.IsDisposed() || ViewModel is null) return;
        GetContribution<FoldingController>(FoldingController.Id)?.ToggleFoldAtCursor();
    }

    /// <summary>Collapses all foldable regions in the document.</summary>
    public void FoldAll()
    {
        if (Model.IsDisposed() || ViewModel is null) return;
        GetContribution<FoldingController>(FoldingController.Id)?.SetAllCollapsed(true);
    }

    /// <summary>Expands all collapsed regions in the document.</summary>
    public void UnfoldAll()
    {
        if (Model.IsDisposed() || ViewModel is null) return;
        GetContribution<FoldingController>(FoldingController.Id)?.SetAllCollapsed(false);
    }

    /// <summary>Collapses all foldable regions at nesting <paramref name="level"/> (clamped to <c>1..7</c>).</summary>
    public void FoldLevel(int level)
    {
        if (Model.IsDisposed() || ViewModel is null) return;
        GetContribution<FoldingController>(FoldingController.Id)?.FoldLevel(level);
    }

    /// <summary>Returns all currently collapsed fold ranges sorted by start line.</summary>
    public IReadOnlyList<CodeEditorFoldRange> GetCollapsedFoldRanges()
    {
        if (Model.IsDisposed() || ViewModel is null) return [];
        return GetContribution<FoldingController>(FoldingController.Id)?.GetCollapsedFoldRanges() ?? [];
    }

    // ---- Multi-Cursor ----

    /// <summary>Number of active cursors / selections currently in this editor view.</summary>
    public int CursorCount => ViewModel?.GetSelections().Count ?? 0;

    /// <summary>Selects the word under the primary caret, or adds a secondary selection on the next match (<c>Cmd/Ctrl+D</c>).</summary>
    public void AddSelectionToNextFindMatch()
    {
        if (Model.IsDisposed() || ViewModel is null) return;
        GetContribution<MultiCursorController>(MultiCursorController.Id)?.AddNextMatch();
    }

    /// <summary>Selects all occurrences of the current selection or word under the primary caret (<c>Cmd/Ctrl+Shift+L</c>).</summary>
    public void SelectAllOccurrences()
    {
        if (Model.IsDisposed() || ViewModel is null) return;
        GetContribution<MultiCursorController>(MultiCursorController.Id)?.SelectAllMatches();
    }

    /// <summary>Adds a secondary cursor on the line above the topmost cursor (<c>Alt+Cmd+Up</c> / <c>Ctrl+Alt+Up</c>).</summary>
    public void AddCursorAbove()
    {
        if (Model.IsDisposed() || ViewModel is null) return;
        GetContribution<MultiCursorController>(MultiCursorController.Id)?.InsertCursor(-1);
    }

    /// <summary>Adds a secondary cursor on the line below the bottommost cursor (<c>Alt+Cmd+Down</c> / <c>Ctrl+Alt+Down</c>).</summary>
    public void AddCursorBelow()
    {
        if (Model.IsDisposed() || ViewModel is null) return;
        GetContribution<MultiCursorController>(MultiCursorController.Id)?.InsertCursor(1);
    }

    /// <summary>Restores the previous cursor / multi-selection state (<c>Cmd/Ctrl+U</c>).</summary>
    public void UndoCursorSelection()
    {
        if (Model.IsDisposed() || ViewModel is null) return;
        GetContribution<CursorUndoRedoController>(CursorUndoRedoController.Id)?.UndoCursor();
    }

    // ---- Pro Line & Comment Editing ----

    /// <summary>Toggles line comments on all selected lines (<c>Cmd/Ctrl+/</c>).</summary>
    public void ToggleLineComment() => CoreEditingActions.ToggleLineComment(this);

    /// <summary>Toggles block comments around all active selections (<c>Shift+Alt+A</c>).</summary>
    public void ToggleBlockComment() => CoreEditingActions.ToggleBlockComment(this);

    /// <summary>Moves all selected lines up by one line (<c>Alt+Up</c>).</summary>
    public void MoveLinesUp() => CoreEditingActions.MoveLines(this, down: false);

    /// <summary>Moves all selected lines down by one line (<c>Alt+Down</c>).</summary>
    public void MoveLinesDown() => CoreEditingActions.MoveLines(this, down: true);

    /// <summary>Duplicates all selected lines above their current positions (<c>Shift+Alt+Up</c>).</summary>
    public void CopyLinesUp() => CoreEditingActions.CopyLines(this, down: false);

    /// <summary>Duplicates all selected lines below their current positions (<c>Shift+Alt+Down</c>).</summary>
    public void CopyLinesDown() => CoreEditingActions.CopyLines(this, down: true);

    /// <summary>Deletes all lines touched by the current selections (<c>Cmd/Ctrl+Shift+K</c>).</summary>
    public void DeleteLines() => CoreEditingActions.DeleteLines(this);

    /// <summary>Inserts a new line below each active cursor (<c>Cmd/Ctrl+Enter</c>).</summary>
    public void InsertLineBelow() => CoreEditingActions.InsertLineBelow(this);

    /// <summary>Inserts a new line above each active cursor (<c>Cmd/Ctrl+Shift+Enter</c>).</summary>
    public void InsertLineAbove() => CoreEditingActions.InsertLineAbove(this);

    /// <summary>Indents all lines touched by the current selections (<c>Cmd/Ctrl+]</c>).</summary>
    public void IndentLines() => CoreEditingActions.IndentLines(this);

    /// <summary>Outdents all lines touched by the current selections (<c>Cmd/Ctrl+[</c>).</summary>
    public void OutdentLines() => CoreEditingActions.OutdentLines(this);

    /// <summary>Sorts selected lines (or the whole document for a single-line selection) in ascending order.</summary>
    public void SortLinesAscending() => CoreEditingActions.SortLinesAscending(this);

    /// <summary>Removes trailing whitespace from every line in the document (<c>Cmd/Ctrl+K Cmd/Ctrl+X</c>).</summary>
    public void TrimTrailingWhitespace() => CoreEditingActions.TrimTrailingWhitespace(this);
}
