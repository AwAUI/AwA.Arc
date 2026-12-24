---
title: "Tree table"
summary: "Hierarchical collapsible tree-grid with indent guides, cascading tri-state checkboxes, hierarchy-preserving sort, lazy-loaded children, and viewport virtualization."
---

<Demo name="Hierarchical tree-grid with guides, tri-state selection & search" />

## When to use

`TreeTable` combines structured multi-column records with an expandable hierarchy. Parent rows reveal child rows inside the same column grid, vertical indent guide hairlines highlight the active branch, sorting reorders siblings inside each parent without breaking nesting, and optional `TreeTableAggregateKind` roll-ups summarize child metrics onto parent rows.

- **Cloud spend and quarterly budget rollups**: Organize costs by division, team, and service line with right-aligned tabular numbers, `Compact` density striping, and `Sum` / `Avg` / `Custom` subtree rollups.
- **Repository and artifact browsers**: Display file paths alongside owner, file count, and lines-of-code columns with icons, badges, and ancestor-preserving search (`ShowSearch="true"`).
- **Large hierarchical trees loaded on demand**: Mark unexpanded remote branches with `HasChildren: true` and supply `LoadChildrenAsync` to stream children on expand with built-in loading and error-retry rows.
- **Cascading bulk operations**: Enable `Selectable="true"` with `CascadeSelection="true"` so checking a parent selects every descendant and displays an indeterminate state when only a subset is checked.

## When not to use

- **Navigation hierarchy without extra data columns**: Use [Tree view](/arc/tree-view), which presents a single label/icon column with optional `Draggable` reparenting and context menus.
- **Flat tabular records without nesting**: Use [Table](/arc/table), avoiding unnecessary indent gutters and expand chevrons.
- **Spreadsheet-style cell editing or multi-range formulas**: Use [Data grid](/arc/data-grid) or [Spreadsheet](/arc/spreadsheet).
- **Collapsible prose or settings sections**: Use [Accordion](/arc/accordion).

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and table controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<TreeTable Caption="Cloud spend by team"
           Columns="@_columns"
           Rows="@_rows"
           Selectable="true"
           ShowGuides="true"
           ShowSearch="true"
           DefaultExpandedIds="@(new[] { "platform", "data" })"
           SelectedIds="@_selectedIds.Value"
           SelectedIdsChanged="@(ids => _selectedIds.Value = ids)" />
```

### Programmatic C# usage

```csharp
var treeTable = new TreeTable
{
    Caption = "Repository overview",
    Columns =
    [
        new TreeTableColumn("name", "Path", Sortable: true),
        new TreeTableColumn("owner", "Owner", Sortable: true, Width: "120px"),
        new TreeTableColumn("loc", "LOC", AlignRight: true, Sortable: true, Width: "96px", Aggregate: TreeTableAggregateKind.Sum),
    ],
    Rows = rootRows,
    Selectable = true,
    ShowGuides = true,
    DefaultExpandedIds = ["src"],
    OnRowActivated = row => OpenDetails(row.Id),
};
```

### Anatomy

1. **Optional search bar** (`ShowSearch`, `SearchPlaceholder`, `FilterQuery`): Ancestor-preserving search bar above the sticky header that keeps matching descendants and their ancestor paths visible.
2. **Sticky header**: `40 px` (`Regular`) or `32 px` (`Compact`) header row featuring the header Select-All tri-state checkbox (`Selectable`), Expand-All / Collapse-All toggle, and clickable sortable column headers.
3. **Tree cell & indent guides** (`ShowGuides`): Indented by `20 px` (`Regular`) or `16 px` (`Compact`) per level with 1 px vertical hairlines; hovering or focusing a row highlights its ancestor branch guides (`ActiveBranchId`).
4. **Tri-state checkboxes & lazy status rows**: Optional cascading checkboxes (`CascadeSelection`), plus inline loading spinners and retry actions when `LoadChildrenAsync` fails (`RetryLoadChildrenAsync`).

### 2,000-node virtualized viewport (c5af74c8 windowing)

When `Virtualized="true"` and visible rows exceed `VirtualizationThreshold` (`40` by default, or when `ViewportHeight` is set), `TreeTable` projects a cached flat list and materializes only the rows inside the visible viewport band plus `Overscan` (`4` rows), keeping scrolling smooth with zero tree re-walks on hover, focus, or scroll.

<Demo name="2,000-node virtualized viewport (c5af74c8 windowing)" />

### Striped quarterly budget rollup (Compact density)

Use `Density="TreeTableDensity.Compact"` (`32 px` rows) paired with `Striped="true"` and `TreeTableAggregateKind` (`Sum`, `Avg`, `Min`, `Max`, `Count`, or `Custom` via `AggregateReducer`) for dense financial rollups.

<Demo name="Striped quarterly budget rollup (Compact density)" />

```csharp
new TreeTable
{
    Striped = true,
    Density = TreeTableDensity.Compact,
    Caption = "FY26 Operating Budget by Division ($K)",
    Columns = budgetColumns,
    Rows = budgetRows,
};
```

### Read-only vs. row disabled

- **`ReadOnly="true"`**: Disables checkbox toggles at the control level while keeping expand/collapse, sorting, search, and keyboard navigation active.
- **`TreeTableRow.Disabled="true"`**: Disables interaction on an individual row while keeping sibling rows interactive.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Sort FLIP glides**: When sort state changes under `ArcMotionLevel.Full`, `RowFlipAnimator` glides surviving rows to their new positions within each branch.
- **Accordion expand/collapse**: In non-virtualized trees under `ArcMotionLevel.Full`, expanding a parent animates revealed rows via `RowAccordionAnimator` (`18 ms` stagger, `slideFromX: -4`). When virtualized, accordion animations cancel automatically to preserve O(1) windowing performance.
- Honors `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`): **Full** plays FLIP and accordion springs, **Reduced** falls back to short fades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: Exposes `aria-colcount`, `aria-rowcount`, `aria-readonly`, `aria-label`, and `aria-hidden` on decorative indent guides and icons.
- **Focus & live state**: Tracks `FocusedRowId` and `ActiveBranchId` cleanly across keyboard navigation and expand/collapse changes.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` | Moves focus to the next or previous visible row. |
| `ArrowRight` | Expands a collapsed parent row, or moves focus to its first child when already expanded. |
| `ArrowLeft` | Collapses an expanded parent row, or moves focus to its parent row. |
| `Home` / `End` | Jumps focus to the first or last visible row. |
| `PageDown` / `PageUp` | Advances or rewinds focus by 10 visible rows. |
| `*` | Expands all collapsed sibling rows at the focused row's level. |
| `Enter` | Invokes `OnRowActivated` for the focused row. |
| `Space` | Toggles selection on the focused row (when `Selectable && !ReadOnly && !row.Disabled`). |
| `Ctrl+A` / `Cmd+A` | Toggles Select-All across visible rows (when `Selectable && !ReadOnly`). |

## API reference

Public properties and callbacks on `TreeTable`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Caption` | `string?` | `null` | Optional table caption and `aria-label`. |
| `CascadeSelection` | `bool` | `true` | Cascades parent check state to descendants and computes indeterminate ancestors. |
| `Density` | `TreeTableDensity?` | `null` | `Regular` (`44 px` rows) or `Compact` (`32 px` rows); follows theme density when null. |
| `EmptyMessage` | `string` | `"No rows to display."` | Message shown when `Rows` is empty or no rows match the active filter. |
| `FilterQuery` | `string?` | `null` | Controlled search query preserving matching descendants and their ancestor paths. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides theme motion level (`Full`, `Reduced`, `Off`). |
| `Overscan` | `int` | `4` | Extra rows realized above and below the visible viewport band. |
| `ReadOnly` | `bool` | `false` | Control-level read-only mode disabling check toggles while keeping expand/collapse active. |
| `SearchPlaceholder` | `string` | `"Filter rows..."` | Placeholder text for the built-in search input. |
| `Selectable` | `bool` | `false` | Displays tri-state selection checkboxes in the header and every row. |
| `ShowGuides` | `bool` | `true` | Renders 1 px per-level vertical indent guides with active-branch highlighting. |
| `ShowSearch` | `bool` | `false` | Displays a built-in ancestor-preserving filter bar above the sticky header. |
| `SortDirection` | `TreeTableSortDirection?` | `null` | Controlled active sort direction. |
| `SortKey` | `string?` | `null` | Controlled active sort column key. |
| `Striped` | `bool` | `false` | Alternates OKLCH-mixed subtle row striping. |
| `ViewportHeight` | `double?` | `null` | Explicit scroll viewport height in px (auto `440 px` above `VirtualizationThreshold`). |
| `VirtualizationThreshold` | `int` | `40` | Row count above which virtualization automatically activates when `ViewportHeight` is null. |
| `Virtualized` | `bool` | `true` | Enables viewport row windowing so large trees materialize only visible rows. |
| `Columns` | `IReadOnlyList<TreeTableColumn>` | `[]` | Column definitions with optional sorting, fixed width, right alignment, and subtree aggregation. |
| `DefaultExpandedIds` | `IReadOnlyCollection<string>?` | `null` | Initial expanded row IDs in uncontrolled mode. |
| `ExpandedIds` | `IReadOnlyCollection<string>?` | `null` | Controlled expanded row IDs. When null, expansion state is managed internally. |
| `Rows` | `IReadOnlyList<TreeTableRow>` | `[]` | Hierarchical root rows with optional `Children`, `Icon`, `Badge`, `HasChildren`, and `Disabled`. |
| `SelectedIds` | `IReadOnlyCollection<string>?` | `null` | Controlled selected row IDs. |
| `ExpandedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked when a row is expanded or collapsed. |
| `FilterQueryChanged` | `Action<string>?` | `null` | Invoked when the search query changes. |
| `LoadChildrenAsync` | `Func<TreeTableRow, CancellationToken, Task<IReadOnlyList<TreeTableRow>>>?` | `null` | Async callback invoked when expanding a row whose `HasChildren` is true and children are not yet loaded. |
| `OnReady` | `Action<TreeTable>?` | `null` | Invoked once when mounted for programmatic control or inspection. |
| `OnRowActivated` | `Action<TreeTableRow>?` | `null` | Invoked when a row is clicked or activated via `Enter`. |
| `SelectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked when the selection changes. |
| `SortChanged` | `Action<string?, TreeTableSortDirection>?` | `null` | Invoked when a sortable column header is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveBranchId` | `string?` | `null` | Read-only active branch ID whose vertical indent guides are highlighted. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` executions for performance verification. |
| `FocusedRowId` | `string?` | `null` | Read-only ID of the currently keyboard-focused row. |
| `HasActiveAnimationTimer` | `bool` | `false` | Read-only flag indicating whether a sort FLIP or accordion animation is active. |
| `IsVirtualized` | `bool` | `false` | Read-only flag indicating whether viewport virtualization is active. |
| `ProjectionCount` | `int` | `0` | Read-only count of tree flattening/sorting projections performed. |
| `RealizedFirstIndex` | `int` | `0` | Read-only first realized row index in the current viewport window. |
| `RealizedLastIndex` | `int` | `0` | Read-only last realized row index in the current viewport window. |
| `RealizedRowCount` | `int` | `0` | Read-only count of DOM rows materialized in the most recent build. |
| `TotalVisibleRowCount` | `int` | `0` | Read-only total number of flattened visible rows in the projected tree. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics for sort FLIP glides and expand/collapse accordion rows. |
| `Reduced` | `1` | Reduced motion: quick fades without height or slide springs. |
| `Off` | `2` | Immediate state updates with all animation timers disabled. |

### `TreeTableAggregateKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No automatic subtree aggregation; displays the row's own cell value. |
| `Sum` | `1` | Sums numeric descendant leaf values onto parent rows. |
| `Avg` | `2` | Averages numeric descendant leaf values onto parent rows. |
| `Min` | `3` | Displays the minimum numeric descendant leaf value on parent rows. |
| `Max` | `4` | Displays the maximum numeric descendant leaf value on parent rows. |
| `Count` | `5` | Counts descendant rows beneath each parent row. |
| `Custom` | `6` | Computes parent rollups using `TreeTableColumn.AggregateReducer`. |

### `TreeTableColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Cell dictionary lookup key and sort identifier. |
| `Header` | `string` | `—` | Column header display label. |
| `AlignRight` | `bool` | `false` | Right-aligns header and cell text (ideal for numbers and currencies). |
| `Sortable` | `bool` | `false` | Enables hierarchy-preserving sibling sorting when clicking the header. |
| `Width` | `string?` | `null` | Optional fixed CSS column width (for example `"96px"`). |
| `Aggregate` | `TreeTableAggregateKind` | `TreeTableAggregateKind.None` | Subtree roll-up function computed for parent rows. |
| `AggregateFormat` | `string?` | `null` | Optional numeric format string applied to aggregated parent values. |
| `AggregateReducer` | `Func<IReadOnlyList<TreeTableRow>, string>?` | `null` | Custom reducer invoked when `Aggregate` is `TreeTableAggregateKind.Custom`. |

### `TreeTableDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Regular` | `0` | Standard row geometry (44 px rows, 40 px header, 20 px indent). |
| `Compact` | `1` | High-density row geometry (32 px rows, 32 px header, 16 px indent). |

### `TreeTableRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique row identifier used for expansion, selection, and FLIP motion. |
| `Cells` | `IReadOnlyDictionary<string, string>` | `—` | Map of column `Key` to cell text values. |
| `Children` | `IReadOnlyList<TreeTableRow>?` | `null` | Optional nested child rows. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon rendered beside the primary tree cell label. |
| `Badge` | `string?` | `null` | Optional trailing pill badge displayed inside the primary tree cell. |
| `Disabled` | `bool` | `false` | Disables check toggles and activation for this specific row. |
| `HasChildren` | `bool` | `false` | Indicates lazily loadable children via `LoadChildrenAsync` when `Children` is initially empty. |

### `TreeTableSortDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Unsorted; preserves each parent's original child order. |
| `Ascending` | `1` | Sorts siblings inside each branch in ascending order. |
| `Descending` | `2` | Sorts siblings inside each branch in descending order. |

## Related

- [Table](/arc/table): Sortable flat data table with sticky headers, selection, and 5,000+ row virtualization.
- [Tree view](/arc/tree-view): Single-column hierarchical navigation tree with file tints, drag-and-drop, and context menus.
- [Filter toolbar](/arc/filter-toolbar): Active filter chips paired with a two-step `FilterMenu` and search input.
- [Data grid](/arc/data-grid): Spreadsheet-grade grid with frozen columns and inline cell editing.

## Source

- `src/AwA.Arc.Tables/Tables/TreeTable.cs`
- NuGet package: `AwAUI.Arc`
