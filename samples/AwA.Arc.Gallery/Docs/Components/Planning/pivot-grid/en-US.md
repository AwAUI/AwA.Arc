---
title: "Pivot grid"
summary: "Reflection-free multidimensional pivot table featuring an interactive field zone configurator, nested row/column subtotals and grand totals, Top N filtering, drill-down callbacks, and async remote OLAP queries."
---

<Demo name="Multi-dimension pivot table" />

## When to use

`PivotGrid` aggregates typed records (`PivotField.Dimension<TRow>` / `PivotField.Measure<TRow>`) or dictionary rows (`IDictionary<string, object?>`) across nested Row, Column, Value, and Filter zones without runtime reflection—making it 100% NativeAOT-safe. Analysts can drag or step field chips across zones in the built-in configurator (`ShowConfigurator`), collapse or expand hierarchical subtrees, apply `TopN` ranking filters, inspect underlying source records via `OnDrillDown`, or delegate aggregation to a remote OLAP backend via `IPivotRemoteSource` with cancellation, loading indicators, and Retry recovery.

- **Revenue & margin cross-tabulation**: slice regional sales by `Region` -> `Country` rows and `Quarter` columns with `Sum`, `Average`, `Count`, `Min`, `Max`, or `DistinctCount` measures and custom `NumberFormat` strings.
- **Self-service BI field pivoting**: display `ShowConfigurator = true` so users can drag dimension chips between `Unused`, `Rows`, `Columns`, `Values`, and `Filters` or cycle measures and sort directions programmatically.
- **Drill-to-detail auditing**: handle `OnDrillDown` on any data, subtotal, or grand-total cell to open the exact matching fact rows (`PivotDrillDownArgs.MatchingRows`) in a drawer or detail table.
- **Server-side OLAP & large warehouses**: attach an `IPivotRemoteSource` implementation so `PivotGrid` dispatches `PivotRemoteRequest` queries asynchronously, cancels superseded requests automatically, and renders a built-in loading status and error Retry banner.

## When not to use

- **Pre-composed interactive pivot studio block**: use [Pivot builder](/arc/pivot-builder) when you want a packaged self-service analytics block with preset datasets rather than a controlled `AwAUI.Arc.Planning` primitive.
- **Flat record browsing, editing, and column sorting**: use [Data grid](/arc/data-grid) when rows represent individual records rather than cross-tabulated aggregates.
- **Static hierarchy without cross-column measure aggregation**: use [Tree table](/arc/tree-table) for pre-aggregated parent/child rows.

## Usage

Install `AwAUI.Arc.Planning` and register Arc theme tokens and planning controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Planning
```

```csharp
ArcTheme.Register();
AwA.Arc.Planning.ArcPlanningControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Planning

<PivotGrid Fields="@_fields"
           Rows="@_sales"
           ShowConfigurator="true"
           OnDrillDown="@HandleDrillDown"
           OnFieldsChange="@HandleFieldsChange" />

@code {
    sealed record SaleRow(string Region, string Country, string Quarter, double Revenue);

    readonly SaleRow[] _sales =
    [
        new("Americas", "US", "Q1", 120_000),
        new("Americas", "US", "Q2", 155_000),
        new("EMEA", "UK", "Q1", 95_000),
        new("APAC", "Japan", "Q1", 68_000),
    ];

    readonly PivotField[] _fields =
    [
        PivotField.Dimension<SaleRow>("region", "Region", r => r.Region, PivotZone.Rows),
        PivotField.Dimension<SaleRow>("country", "Country", r => r.Country, PivotZone.Rows),
        PivotField.Dimension<SaleRow>("quarter", "Quarter", r => r.Quarter, PivotZone.Columns),
        PivotField.Measure<SaleRow>("revenue", "Revenue", r => r.Revenue, PivotAggregate.Sum, "N0"),
    ];

    void HandleDrillDown(PivotDrillDownArgs args) { }
    void HandleFieldsChange(IReadOnlyList<PivotField> updated) { }
}
```

### Programmatic C# usage

```csharp
using AwA.Arc.Planning;

var pivot = new PivotGrid
{
    Fields = fields,
    Rows = salesRows,
    TopN = new PivotTopNFilter("country", "revenue", Count: 5, Ascending: false),
    ShowConfigurator = true,
    OnDrillDown = args =>
    {
        Console.WriteLine($"[{string.Join(" / ", args.RowPath)}] x [{string.Join(" / ", args.ColumnPath)}] = {args.Value} ({args.MatchingRows.Count} rows)");
    },
};
```

## Anatomy and states

`PivotGrid` renders an optional field zone configurator above an accessible matrix table inside an `arc-pivot-grid` container:

1. **Field zone configurator (`ShowConfigurator`)**: five drop boxes (`[data-slot="arc-pivot-zone"]`) corresponding to `Unused`, `Rows`, `Columns`, `Values`, and `Filters`. Each field chip (`[data-slot="arc-pivot-field-chip"]`) supports pointer drag-and-drop plus an accessible `→` button to step the field to the next zone; measure chips in `Values` append their active `PivotAggregate` function.
2. **Matrix grid (`role="grid"`)**: renders multi-level column headers with collapse/expand toggles (`+`/`−`), indented row headers (`10 + Depth * 14` px) with collapse/expand toggles, subtotal rows/columns, accented grand totals (`bg-accent-subtle`), and tabular-numeric drill-down buttons (`role="gridcell"`) for every matrix cell.

### Interaction states

- **Loading (`IsLoading`)**: when `RemoteSource` is querying, displays a centered spinner (`[data-slot="arc-pivot-loading"]`, `role="status"`) with `"Loading pivot data..."`; rapid zone or filter changes automatically cancel superseded in-flight requests.
- **Error (`ErrorMessage`)**: when a remote query throws (excluding cancellation), renders an inline `role="alert"` banner (`[data-slot="arc-pivot-error"]`) with a **Retry** button (`[data-slot="arc-pivot-retry"]`) wired to `RefreshRemoteAsync()`.
- **Collapsed dimension paths**: toggling row or column path keys hides child members while retaining parent subtotal values.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by `PivotGrid` and `AwAUI.Arc.Planning`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- Toolbar buttons, zone chips, and drill-down buttons follow `ArcThemeManager.MotionLevel` via `arc-planning.css`, disabling CSS transitions under **Reduced** and **Off**.
- State swaps between matrix results, loading status, and error alerts happen directly on `PivotResult` completion.

## Accessibility and keyboard

- **Semantic roles**: the outer wrapper exposes `role="region"` (`aria-label` from `AriaLabel`), the matrix exposes `role="grid"` with `role="row"` rows and `role="gridcell"` buttons, loading indicators expose `role="status"`, and remote errors expose `role="alert"`.
- **Live announcements**: field zone moves, remote data loads, and remote errors announce concise messages through `[data-slot="arc-planning-announcer"]` (`role="status"`, `aria-live="polite"`).
- **Accessible triggers**: zone-step buttons carry `"Move {Label} to next zone"` `aria-label` attributes, and row/column collapse toggles carry `"Expand {Label}"` / `"Collapse {Label}"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Navigates through configurator zone-move buttons, row/column collapse toggles, and matrix `gridcell` buttons. |
| `Enter` / `Space` | Moves a field chip to the next zone, toggles a row/column subtree, invokes `OnDrillDown` on the focused `gridcell`, or triggers **Retry** on remote errors. |

## Responsive and performance notes

- **Responsive**: the configurator wraps five flexible zone boxes (`min-w-[120px] flex-1 flex-wrap`) and the matrix sits inside an `overflow-x-auto` container with `min-w-[92px]` value columns so wide multi-measure pivots scroll cleanly without truncating numbers.
- **Performance**: `PivotField.Dimension<TRow>` and `PivotField.Measure<TRow>` compile typed delegate getters with zero runtime reflection; `PlanningJsonContext` provides AOT-safe serialization for `PivotConfigurationSnapshot`; remote queries use monotonically incremented sequence IDs and `CancellationTokenSource` to drop stale responses.

## API reference

Public properties, read-only state, and callbacks on `PivotGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Fields` | `IReadOnlyList<PivotField>?` | `null` | Dimension and measure descriptors assigned across `Rows`, `Columns`, `Values`, `Filters`, and `Unused`. |
| `Rows` | `IReadOnlyList<object>?` | `null` | Typed record instances or `IDictionary<string, object?>` rows aggregated locally without reflection. |
| `TopN` | `PivotTopNFilter?` | `null` | Optional Top N / Bottom N ranking filter applied to a dimension by a measure. |
| `RemoteSource` | `IPivotRemoteSource?` | `null` | Optional async remote OLAP source supporting cancellation, loading UI, and Retry. |
| `ShowConfigurator` | `bool` | `true` | Shows or hides the interactive five-zone field configurator above the grid. |
| `AriaLabel` | `string` | `"Pivot grid"` | Accessible name exposed on the root `region`. |
| `OnDrillDown` | `Action<PivotDrillDownArgs>?` | `null` | Raised when a data, subtotal, or grand-total cell is clicked (`MatchingRows` populated in local mode). |
| `OnFieldsChange` | `Action<IReadOnlyList<PivotField>>?` | `null` | Raised when a field moves between zones, changes sort direction, or cycles its aggregate function. |
| `OnTopNChange` | `Action<PivotTopNFilter?>?` | `null` | Raised when `SetTopN()` updates or clears the active Top N filter. |
| `CurrentResult` | `PivotResult?` | `—` | Read-only latest computed local or remote `PivotResult` matrix. |
| `IsLoading` | `bool` | `false` | Read-only indicator that a `RemoteSource` query is in flight. |
| `ErrorMessage` | `string?` | `null` | Read-only error message from the most recent failed remote query, if any. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `PivotAggregate` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sum` | `0` | Sums numeric values across matching source rows. |
| `Average` | `1` | Computes the arithmetic mean of non-null numeric values. |
| `Count` | `2` | Counts matching source rows in the cell slice. |
| `Min` | `3` | Returns the minimum numeric value in the cell slice. |
| `Max` | `4` | Returns the maximum numeric value in the cell slice. |
| `DistinctCount` | `5` | Counts unique formatted values in the cell slice. |

### `PivotZone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Unused` | `0` | Available field parked outside active pivoting calculations. |
| `Rows` | `1` | Groups and nests field members along the vertical row axis. |
| `Columns` | `2` | Groups and nests field members across the horizontal column axis. |
| `Values` | `3` | Aggregates field values as numeric measure columns in each cell. |
| `Filters` | `4` | Restricts source rows by `IncludedMembers` or `MinValue` / `MaxValue` without adding axis headers. |

### `PivotSortDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Preserves natural encounter order of dimension members. |
| `Ascending` | `1` | Sorts dimension members alphabetically/numerically ascending (`A–Z`). |
| `Descending` | `2` | Sorts dimension members descending (`Z–A`). |

### `PivotField` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Field key (also used for dictionary lookup when `Getter` is `null`). |
| `Label` | `string` | `—` | Display name shown in the configurator and measure headers. |
| `Zone` | `PivotZone` | `PivotZone.Unused` | Assigned pivot zone (`Unused`, `Rows`, `Columns`, `Values`, `Filters`). |
| `Aggregate` | `PivotAggregate` | `PivotAggregate.Sum` | Aggregation function applied when in `PivotZone.Values`. |
| `NumberFormat` | `string?` | `null` | Standard .NET numeric format string (e.g. `"N0"`, `"C2"`). |
| `Getter` | `Func<object, object?>?` | `null` | Reflection-free accessor returning raw dimension or measure values. |
| `NumericGetter` | `Func<object, double?>?` | `null` | Fast typed numeric accessor for `Values` measures. |
| `SortDirection` | `PivotSortDirection` | `PivotSortDirection.None` | Sort order applied to dimension axis headers. |
| `IncludedMembers` | `IReadOnlySet<string>?` | `null` | Optional whitelist of dimension labels retained during filtering. |
| `MinValue` | `double?` | `null` | Optional inclusive lower bound filter for numeric fields. |
| `MaxValue` | `double?` | `null` | Optional inclusive upper bound filter for numeric fields. |

### `PivotTopNFilter` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DimensionKey` | `string` | `—` | Dimension `PivotField.Key` to rank. |
| `MeasureKey` | `string` | `—` | Measure `PivotField.Key` used for ranking. |
| `Count` | `int` | `—` | Number of top (or bottom) dimension members to keep. |
| `Ascending` | `bool` | `false` | `false` keeps highest values (Top N); `true` keeps lowest values (Bottom N). |

### `PivotAxisNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PathKey` | `string` | `—` | Canonical serialized path key used for collapse state tracking. |
| `Label` | `string` | `—` | Display label for this member, subtotal, or grand total node. |
| `Path` | `IReadOnlyList<string>` | `—` | Dimension member path segments from root to this node. |
| `Depth` | `int` | `—` | Zero-based indentation depth in the axis hierarchy. |
| `IsSubtotal` | `bool` | `—` | `true` for parent subtotal nodes. |
| `IsGrandTotal` | `bool` | `—` | `true` for the overall grand-total node. |
| `HasChildren` | `bool` | `—` | Whether this axis node has nested child members. |
| `IsCollapsed` | `bool` | `—` | Whether this node's child members are currently collapsed. |

### `PivotResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Rows` | `IReadOnlyList<PivotAxisNode>` | `—` | Ordered row axis nodes including subtotals and grand total. |
| `Columns` | `IReadOnlyList<PivotAxisNode>` | `—` | Ordered column axis nodes including subtotals and grand total. |
| `MeasureFields` | `IReadOnlyList<PivotField>` | `—` | Active fields in `PivotZone.Values`. |
| `Values` | `double?[,]` | `—` | 2D matrix of raw aggregated values indexed `[rowIndex, colIndex * measureCount + measureIndex]`. |
| `FormattedValues` | `string?[,]` | `—` | 2D matrix of formatted cell display strings matching `Values` dimensions. |
| `FilteredRowCount` | `int` | `—` | Number of source rows remaining after Filters and Top N. |
| `TotalRowCount` | `int` | `—` | Total source rows prior to filtering. |

### `PivotDrillDownArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowPath` | `IReadOnlyList<string>` | `—` | Dimension member path of the clicked row (`[]` for grand total). |
| `ColumnPath` | `IReadOnlyList<string>` | `—` | Dimension member path of the clicked column (`[]` for grand total). |
| `MeasureKey` | `string` | `—` | Measure field key (or `"__count__"` when no `Values` fields are assigned). |
| `Value` | `double?` | `—` | Raw aggregated numeric value of the clicked cell. |
| `MatchingRows` | `IReadOnlyList<object>` | `—` | Underlying source rows contributing to this cell (empty in remote mode). |

## Related

- [Pivot builder](/arc/pivot-builder): Packaged self-service pivot studio block with preset analytics workflows.
- [Data grid](/arc/data-grid): High-performance flat tabular grid for record-level sorting, filtering, and editing.
- [Tree table](/arc/tree-table): Hierarchical table for pre-aggregated parent/child rows.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable dashboard container with shared filter bus.

## Source

- `src/AwA.Arc.Planning/Pivot/PivotGrid.cs`
- `src/AwA.Arc.Planning/Pivot/PivotModels.cs`
- `src/AwA.Arc.Planning/Pivot/PivotEngine.cs`
- NuGet package: `AwAUI.Arc.Planning`
