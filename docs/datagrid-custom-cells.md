# DataGrid Custom Cell Rendering and Editing Hooks

`AwA.Arc.DataGrid` exposes two AOT-safe, zero-reflection hooks on `DataGridColumn` so applications can customize cell presentation and inline editing without forking `DataGrid`:

- `DataGridColumn.CellTemplate` (`Func<DataGridCellRenderContext, Node?>?`)
- `DataGridColumn.CellEditorTemplate` (`Func<DataGridCellEditorContext, Node?>?`)

When either hook is `null` — or returns `null` for a specific cell — `DataGrid` automatically falls back to its built-in typed renderer or inline editor for that cell.

## 1. Custom Cell Rendering (`CellTemplate`)

```csharp
var statusCol = new DataGridColumn("status", "Status", DataGridColumnType.Text)
{
    Width = 170,
    CellTemplate = ctx => new Div
    {
        Class = "flex w-full items-center justify-between gap-2",
        Children =
        [
            new Span(ctx.FormattedValue)
            {
                Class = ctx.Value as string == "Approved"
                    ? "rounded-pill bg-success-subtle px-2 py-0.5 text-[11px] font-medium text-success"
                    : "rounded-pill bg-warning-subtle px-2 py-0.5 text-[11px] font-medium text-warning",
            },
            new Button("Edit")
            {
                Class = "text-[11px] text-accent cursor-pointer",
                OnPointerDown = e => e.StopPropagation(),
                OnClick = e => { e.StopPropagation(); ctx.BeginEdit(); },
            },
        ],
    },
};
```

`DataGridCellRenderContext` supplies:

- `Row`, `Column`, `Store`, `DisplayRowIndex`, `VisibleColumnIndex`, `Culture`
- `Value` (raw store value) and `FormattedValue` (string from `DataGridValueFormat`)
- `IsSelected`, `IsActive`, `IsEditing`, `HasError`, `ErrorMessage`
- `BeginEdit()` to enter inline edit mode for the cell
- `SetValue(object?)` to validate and write a value directly through `DataGridStore` (with undo/redo and `OnCellsChanged`)

> Note: Inline action buttons inside `CellTemplate` should call `e.StopPropagation()` on `OnPointerDown` / `OnClick` when they do not want to trigger cell selection or row click handlers.

## 2. Custom Cell Editing (`CellEditorTemplate`)

```csharp
var scoreCol = new DataGridColumn("score", "Score", DataGridColumnType.Number)
{
    Width = 140,
    Validator = v => v is decimal d && d is >= 0m and <= 100m
        ? DataGridValidationResult.Ok
        : DataGridValidationResult.Error("Score must be 0..100"),
    CellEditorTemplate = ctx =>
    {
        var input = new Input
        {
            Ref = ctx.EditorRef,
            Value = ctx.DraftText,
            Class = "h-7 w-full rounded-[4px] border border-accent bg-surface px-1.5 text-xs text-foreground outline-none",
            OnInput = e => ctx.UpdateDraft(e.Value),
            OnSubmit = _ => ctx.Commit(DataGridNavigationKey.Enter),
            OnKeyDown = ctx.HandleKeyDown,
        };
        input.Attributes["aria-label"] = "Custom Edit " + ctx.Column.Header;
        return input;
    },
};
```

### Editor Lifecycle

1. **Start**: Triggered by double-click, `F2`, `Enter`, direct printable-key typing (`ctx.InitialTypedText` is non-null), or `ctx.BeginEdit()`. `DataGrid` mounts the editor and automatically focuses `ctx.EditorRef` after layout (selecting text or placing the caret at the end when `EditorRef` is an `InputElement`).
2. **Draft updates**:
   - Text-based editors call `ctx.UpdateDraft(string)` (parsed through `DataGridValueParser` on `Commit`).
   - Structured/typed editors call `ctx.UpdateDraftValue(object?)` to keep a strongly typed draft in `DataGridEditSession` without text-parsing roundtrips.
3. **Validation & Commit**:
   - `ctx.Commit(move)` validates and writes the current draft (`DraftValue` when `HasDraftValue` is true, else parsed `DraftText`) through `DataGridStore.SetCellValue(..., DataGridChangeReason.Edit)`.
   - `ctx.CommitValue(value, move)` validates and writes an explicit typed value directly.
   - If validation fails, the store is **not** mutated, the editor remains open, `ctx.Validation` / `ctx.ErrorMessage` are populated, and the grid wraps the editor with its standard validation error tooltip.
   - On success, `DataGrid` records an undo/redo entry, raises `OnCellsChanged`, optionally moves the active cell (`Enter`, `Tab`, `ShiftTab`), and restores keyboard focus to the grid viewport.
4. **Cancel**: `ctx.Cancel()` (or `Escape` via `ctx.HandleKeyDown`) discards the draft without mutating the store and restores focus to the grid viewport.

## 3. Interaction & Compatibility Boundaries

| Feature | Behavior with `CellTemplate` / `CellEditorTemplate` |
| --- | --- |
| **Vertical & horizontal virtualization** | `DataGridEditSession` owns draft and validation state outside recycled cell elements. Scrolling an edited row or column out of the viewport and back in preserves `DraftText`, `DraftValue`, and `Validation` with no duplicate writes. |
| **Pinned columns (Left / Right)** | Fully supported; both `CellTemplate` and `CellEditorTemplate` render inside pinned bands identically to center columns. |
| **Keyboard navigation & range selection** | Fully supported. Clicking inside the currently edited cell does not restart the draft; clicking another cell commits the active draft first (blocking navigation if validation fails). |
| **Undo / Redo** | Fully supported. All commits via `ctx.Commit`, `ctx.CommitValue`, and `ctx.SetValue` flow through `DataGridStore` history. |
| **Search / Quick filter / Sorting / Grouping** | Operate on the underlying store value and `DataGridValueFormat.Format(...)`, **not** on arbitrary DOM text rendered inside `CellTemplate`. Store a meaningful value (or implement `ToString()` on custom value records) so search, filtering, and sorting stay deterministic. |
| **TSV/CSV Copy-Paste & Range Fill** | Copy serializes `DataGridValueFormat.Format(...)`. Paste and range fill parse pasted text through `DataGridValueParser.TryParse(...)` and column validators. Columns storing custom non-primitive objects that cannot be parsed from plain text should mark `Editable = false` if paste/fill should skip them, or store primitive/formatted values (string/decimal/DateOnly/bool) backed by a custom editor. |
| **CSV / TSV / JSON / XLSX / HTML / PDF Export** | Export serializes underlying store values and formatted text; visual-only widgets inside `CellTemplate` (progress bars, icons, buttons) are not rasterized into tabular exports. |
| **Merged cells (`MergeSameValue`)** | Hidden continuation cells suppress `CellTemplate` when not editing, matching built-in column behavior. |
