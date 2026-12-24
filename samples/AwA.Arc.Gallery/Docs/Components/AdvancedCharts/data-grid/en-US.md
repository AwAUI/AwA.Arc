---
title: "Data grid"
summary: "Interactive data grid with live filtering, multi-column sorting, column visibility, density and bulk actions."
---

<Demo name="Preview" />

## When to use

`DataGrid` — Interactive data grid with live filtering, multi-column sorting, column visibility, density and bulk actions.

- Use for dense interactive tabular data with filtering, sorting, column visibility, density, or bulk operations.
- **Complex relational analysis**: visualize flows, hierarchies, multilateral links, and multi-axis comparisons with interactive isolation.
- **Live operational monitoring**: stream rolling metrics or animate rank changes smoothly with play/pause and scrub controls.
- **High-density tabular analysis**: sort, filter, edit, and export large structured datasets directly inside analytics views.

## When not to use

- Use table for straightforward static or lightly interactive rows, tree-table for hierarchical rows, and property-grid for editing object properties.

## Usage

Install `AwAUI.Arc.AdvancedCharts` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.AdvancedCharts
```

```csharp
ArcTheme.Register();
AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.AdvancedCharts

<DataGrid Title="Renewals"
          PageSize="0"
          MaxHeight="420"
          ShowReset="true"
          Columns="@_columns"
          Rows="@_rows" />
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- Arc Pro spreadsheet data grid: virtualized scrolling for 10,000+ rows, sticky header & rolling totals, pinned left gutter & columns, drag-resizable column widths, active cell & rectangular range selection, draggable series-extending fill handle, inline typed cell editing (text/number/currency/percent/select), multi-column sorting (Shift-click), column header menu (group by / pin / hide), per-column expression filters, clipboard TSV copy/paste, row deletion with full Undo/Redo, and animated cell flash feedback.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `grid`.
- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Performance**: Arc Pro spreadsheet data grid: virtualized scrolling for 10,000+ rows, sticky header & rolling totals, pinned left gutter & columns, drag-resizable column widths, active cell & rectangular range selection, draggable series-extending fill handle, inline typed cell editing (text/number/currency/percent/select), multi-column sorting (Shift-click), column header menu (group by / pin / hide), per-column expression filters, clipboard TSV copy/paste, row deletion with full Undo/Redo, and animated cell flash feedback.

## API reference

Public properties and callbacks on `DataGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultDensity` | `DataGridDensity` | `DataGridDensity.Standard` | Selects the default density mode or option. |
| `MaxHeight` | `float` | `400` | Controls the max height setting. |
| `PageSize` | `int` | `0` | 0 enables virtualized scrolling; > 0 enables classic pagination. |
| `SearchPlaceholder` | `string` | `"Search"` | Placeholder text displayed in the search input. |
| `Selectable` | `bool` | `true` | Controls the selectable behavior or state. |
| `ShowReset` | `bool` | `false` | Controls whether the reset is visible. |
| `ShowRowNumbers` | `bool` | `true` | Controls whether the row numbers is visible. |
| `ShowSelectionStats` | `bool` | `true` | Controls whether the selection stats is visible. |
| `ShowTotals` | `bool` | `true` | Controls whether the totals is visible. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Columns` | `IReadOnlyList<DataGridColumn>` | `[]` | Collection or structured columns data consumed by the component. |
| `Rows` | `IReadOnlyList<DataGridRow>` | `[]` | Collection or structured rows data consumed by the component. |
| `OnBulkExport` | `Action<IReadOnlyList<DataGridRow>>?` | `null` | Invoked when the bulk export event occurs; inspect the delegate signature for its event payload. |
| `OnRowClick` | `Action<DataGridRow>?` | `null` | Invoked when the row click event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `DataGridAlign` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Left` | `0` |  |
| `Center` | `1` |  |
| `Right` | `2` |  |

### `DataGridColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Header` | `string` | `—` | Text data supplied by the consuming application. |
| `Align` | `DataGridAlign` | `—` | Structured data supplied by the consuming application. |
| `Sortable` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Numeric` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsBadge` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `WidthClass` | `string?` | `—` | Text data supplied by the consuming application. |
| `Editable` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsPercent` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Type` | `DataGridColumnType` | `—` | Structured data supplied by the consuming application. |
| `Width` | `float` | `—` | Numeric value supplied by the consuming application. |
| `MinWidth` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Pinned` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Options` | `IReadOnlyList<string>?` | `—` | Collection data supplied by the consuming application. |

### `DataGridColumnType` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Text` | `0` |  |
| `Number` | `1` |  |
| `Currency` | `2` |  |
| `Percent` | `3` |  |
| `Select` | `4` |  |
| `Date` | `5` |  |

### `DataGridDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Compact` | `0` |  |
| `Standard` | `1` |  |
| `Comfortable` | `2` |  |

### `DataGridRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Cells` | `IReadOnlyDictionary<string, string>` | `—` | Collection data supplied by the consuming application. |

## Related

- [Sunburst](/arc/sunburst-chart): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](/arc/sankey-flow): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](/arc/funnel-chart): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](/arc/radar-chart): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](/arc/realtime-stream): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

## Source

- `src/AwA.Arc.AdvancedCharts/DataGrid.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
