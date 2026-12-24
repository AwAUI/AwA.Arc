---
title: "Tree table"
summary: "Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation."
---

<Demo name="Hierarchical tree-grid with guides, tri-state selection & search" />

## When to use

`TreeTable` — Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.

- Use when you need hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- **Structured record browsers**: present logs, invoices, users, or hierarchical trees with sortable columns and row selection.
- **Filtered exploration bars**: combine search inputs with typed text/numeric operator pills and removable filter chips.
- **Developer and inspector views**: display formatted code blocks, collapsible JSON payloads, or reorderable priority lists.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### 2,000-node virtualized viewport (c5af74c8 windowing)

Expands all 2,000 nodes across 3 levels while materializing only the visible viewport band (~16 DOM rows) with cached flat projection and zero tree re-walks during scrolling.

<Demo name="2,000-node virtualized viewport (c5af74c8 windowing)" />

### Striped quarterly budget rollup (Compact density)

OKLCH 2% stripe tint with right-aligned tabular numerals, Compact 32 px row geometry, and numeric-aware comma-formatted sorting.

<Demo name="Striped quarterly budget rollup (Compact density)" />

## Anatomy and states

### Interaction states

- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- High-performance 1:1 Arc hierarchical tree-grid combining sticky sortable column headers, crisp per-level vertical indent guide hairlines with active-branch highlighting, rotating chevrons, Expand All / Collapse All, cascading tri-state checkboxes, ancestor-preserving search filtering, full treegrid keyboard navigation, Light/Dark OKLCH palette, and viewport row virtualization.
- **ARIA attributes**: `aria-colcount`, `aria-hidden`, `aria-label`, `aria-readonly`, `aria-rowcount`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: High-performance 1:1 Arc hierarchical tree-grid combining sticky sortable column headers, crisp per-level vertical indent guide hairlines with active-branch highlighting, rotating chevrons, Expand All / Collapse All, cascading tri-state checkboxes, ancestor-preserving search filtering, full treegrid keyboard navigation, Light/Dark OKLCH palette, and viewport row virtualization.
- **Performance**: High-performance 1:1 Arc hierarchical tree-grid combining sticky sortable column headers, crisp per-level vertical indent guide hairlines with active-branch highlighting, rotating chevrons, Expand All / Collapse All, cascading tri-state checkboxes, ancestor-preserving search filtering, full treegrid keyboard navigation, Light/Dark OKLCH palette, and viewport row virtualization.

## API reference

Public properties and callbacks on `TreeTable`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Caption` | `string?` | `null` | Optional table caption/aria-label. |
| `CascadeSelection` | `bool` | `true` | Cascades parent check state to descendants and computes indeterminate ancestors. |
| `Density` | `TreeTableDensity?` | `null` | Regular (44 px rows) or Compact (32 px rows); defaults to theme density. |
| `EmptyMessage` | `string` | `"No rows to display."` | Message shown when Rows is empty or no rows match the active filter. |
| `FilterQuery` | `string?` | `null` | Controlled search query preserving matching descendants and their ancestor paths. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides theme motion level (Full, Reduced, Off). |
| `Overscan` | `int` | `4` | Extra rows realized above and below the visible viewport band. |
| `ReadOnly` | `bool` | `false` | Control-level read-only mode (distinct from per-row Disabled). Disables check toggles while keeping expand/collapse and keyboard navigation active. |
| `SearchPlaceholder` | `string` | `"Filter rows..."` | Placeholder text for the built-in search input. |
| `Selectable` | `bool` | `false` | Displays tri-state selection checkboxes in the header and every row. |
| `ShowGuides` | `bool` | `true` | Renders 1 px per-level vertical indent guides with active-branch highlighting. |
| `ShowSearch` | `bool` | `false` | Displays a built-in ancestor-preserving filter bar above the sticky header. |
| `SortDirection` | `TreeTableSortDirection?` | `null` | Controlled active sort direction. |
| `SortKey` | `string?` | `null` | Controlled active sort column key. |
| `Striped` | `bool` | `false` | Alternates OKLCH-mixed subtle row striping. |
| `ViewportHeight` | `double?` | `null` | Explicit scroll viewport height in px (auto 440 px above VirtualizationThreshold). |
| `VirtualizationThreshold` | `int` | `40` | Row count above which virtualization automatically activates when ViewportHeight is null. |
| `Virtualized` | `bool` | `true` | Enables viewport row windowing so large trees materialize only visible rows. |
| `Columns` | `IReadOnlyList<TreeTableColumn>` | `[]` | Column definitions with optional sorting, fixed width, and right alignment. |
| `DefaultExpandedIds` | `IReadOnlyCollection<string>?` | `null` | Initial expanded row IDs in uncontrolled mode. |
| `ExpandedIds` | `IReadOnlyCollection<string>?` | `null` | Controlled expanded row IDs. When null, expansion state is managed internally. |
| `Rows` | `IReadOnlyList<TreeTableRow>` | `[]` | Hierarchical root rows with optional Children, Icon, Badge, and Disabled. |
| `SelectedIds` | `IReadOnlyCollection<string>?` | `null` | Controlled selected row IDs. |
| `ExpandedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked when a row is expanded or collapsed. |
| `FilterQueryChanged` | `Action<string>?` | `null` | Invoked when the search query changes. |
| `LoadChildrenAsync` | `Func<TreeTableRow, CancellationToken, Task<IReadOnlyList<TreeTableRow>>>?` | `null` | Async callback invoked when expanding a row whose HasChildren is true and children are not yet loaded. |
| `OnReady` | `Action<TreeTable>?` | `null` | Invoked once when the component is mounted for programmatic control or test inspection. |
| `OnRowActivated` | `Action<TreeTableRow>?` | `null` | Invoked when a row is clicked or activated via Enter. |
| `SelectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked when the selection changes. |
| `SortChanged` | `Action<string, TreeTableSortDirection>?` | `null` | Invoked when a sortable column header is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveBranchId` | `string?` | `not extracted` | Read-only active branch id state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Number of Build executions for performance verification. |
| `FocusedRowId` | `string?` | `not extracted` | Read-only focused row id state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | Read-only has active animation timer state exposed by the component. |
| `IsVirtualized` | `bool` | `not extracted` | Read-only is virtualized state exposed by the component. |
| `ProjectionCount` | `int` | `not extracted` | Read-only projection count state exposed by the component. |
| `RealizedFirstIndex` | `int` | `not extracted` | Read-only realized first index state exposed by the component. |
| `RealizedLastIndex` | `int` | `not extracted` | Read-only realized last index state exposed by the component. |
| `RealizedRowCount` | `int` | `not extracted` | Read-only realized row count state exposed by the component. |
| `TotalVisibleRowCount` | `int` | `not extracted` | Read-only total visible row count state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `TreeTableAggregateKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Sum` | `1` |  |
| `Avg` | `2` |  |
| `Min` | `3` |  |
| `Max` | `4` |  |
| `Count` | `5` |  |
| `Custom` | `6` |  |

### `TreeTableColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Header` | `string` | `—` | Text data supplied by the consuming application. |
| `AlignRight` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Sortable` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Width` | `string?` | `—` | Text data supplied by the consuming application. |
| `Aggregate` | `TreeTableAggregateKind` | `—` | Structured data supplied by the consuming application. |
| `AggregateFormat` | `string?` | `—` | Text data supplied by the consuming application. |
| `AggregateReducer` | `Func<IReadOnlyList<TreeTableRow>, string>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `TreeTableDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Regular` | `0` |  |
| `Compact` | `1` |  |

### `TreeTableRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Cells` | `IReadOnlyDictionary<string, string>` | `—` | Collection data supplied by the consuming application. |
| `Children` | `IReadOnlyList<TreeTableRow>?` | `—` | Collection data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `Disabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `HasChildren` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `TreeTableSortDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Ascending` | `1` |  |
| `Descending` | `2` |  |

## Related

- [Table](/arc/table): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Reorderable list](/arc/reorderable-list): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](/arc/filter-toolbar): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](/arc/text-filter-box): Compact text filter input with cycling string comparison operator pill.
- [Number filter box](/arc/number-filter-box): Numeric comparison filter supporting single values and Between (a..b) ranges.

## Source

- `src/AwA.Arc.Tables/Tables/TreeTable.cs`
- NuGet package: `AwAUI.Arc`
