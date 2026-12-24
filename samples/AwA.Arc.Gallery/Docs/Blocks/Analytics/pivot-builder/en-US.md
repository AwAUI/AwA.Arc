---
title: "Pivot builder"
summary: "Interactive pivot matrix builder: assign Region, Plan, Channel, or Quarter to Rows or Columns, swap axes in one click, pick Revenue, Deals, or Margin % with Sum, Avg, Count, or Max aggregation, and inspect live row, column, and grand totals."
---

<Demo name="Pivot builder" />

## When to use

`PivotBuilder` lets users slice and aggregate a list of structured `PivotFactRow` records directly in the UI without writing queries or exporting CSVs. Assigning dimensions to Rows and Columns immediately regroups the matrix, computes every cell under the chosen measure and aggregation (`Sum`, `Avg`, `Count`, `Max`), and appends aligned `Row Total`, `Column Total`, and grand total cells.

- **Ad-hoc revenue and deal slicing**: Group `Revenue`, `Deals`, or `Margin %` across `Region`, `Plan`, `Channel`, and `Quarter` to answer cross-dimensional business questions in seconds.
- **One-click axis swapping**: Click `Swap axes` in the header—or pick a field already assigned to the opposite axis—to transpose Rows and Columns automatically without duplicate-axis collisions.
- **Aggregation comparison**: Switch between `Sum`, `Avg`, `Count`, and `Max` to inspect both total volume and average deal size or peak margin across segments.

## When not to use

- **Static fixed-column tables**: Use [Table](/arc/table) when rows and columns do not change dynamically and users only need sorting, filtering, or row selection.
- **Spreadsheet-style multi-level pivot grids with virtualization**: Use [Pivot grid](/arc/pivot-grid) or [Data grid](/arc/data-grid) for dedicated grid controls with cell editing, column resizing, or large virtualized datasets.
- **Time-series trend exploration**: Use [Metric explorer](/arc/metric-explorer) or [Revenue explorer](/arc/revenue-explorer) when visualizing continuous changes over time.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and register Arc theme tokens and analytics blocks once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<PivotBuilder Title="Pipeline & margin pivot"
              Subtitle="Slice deal facts across Region, Plan, Channel, and Quarter with live totals."
              Facts="@_factRows" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var pivot = new PivotBuilder
{
    Title = "Pipeline & margin pivot",
    Subtitle = "Slice deal facts across Region, Plan, Channel, and Quarter with live totals.",
    Facts =
    [
        new PivotFactRow("Americas", "Enterprise", "Direct", "Q1", 184_000, 12, 81.2),
        new PivotFactRow("Americas", "Business", "Self-Serve", "Q1", 96_000, 38, 84.5),
        new PivotFactRow("EMEA", "Enterprise", "Partner", "Q2", 168_000, 11, 78.2),
        new PivotFactRow("APAC", "Starter", "Self-Serve", "Q2", 24_000, 58, 86.2),
    ],
};
```

## Anatomy and states

### Builder zones and live pivot matrix

1. **Header bar**: Displays `Title`, `Subtitle`, and a `Swap axes` pill button (`ArcIcons.ArrowUpDown`) that swaps `_rowField` and `_colField`.
2. **Configuration zones** (`grid-cols-1 lg:grid-cols-3`):
   - **Rows field**: Pill chips for `Region`, `Plan`, `Channel`, and `Quarter`. Clicking a dimension already assigned to Columns swaps the two axes automatically.
   - **Columns field**: Reciprocal pill chips for `Region`, `Plan`, `Channel`, and `Quarter`.
   - **Values & aggregation**: Two `SegmentedControl` switches selecting Measure (`Revenue`, `Deals`, `Margin %`) and Aggregation (`Sum`, `Avg`, `Count`, `Max`).
3. **Computed pivot matrix**: Renders a horizontally scrollable table (`min-w-[560px]`) with `{RowField} \ {ColField}` in the top-left header, distinct sorted column keys, formatted cell values (`—` when a cell has zero matching `PivotFactRow`s), a `Row Total` column, a `Column Total` footer row, and an accent-highlighted grand total cell (`bg-accent-subtle/40 text-accent`).

### Value formatting rules

- When Aggregation is `Count`, every cell and total renders `{N} rows`.
- Otherwise, `Revenue` formats via `BlockParts.FormatCurrency` (`$184,000`), `Deals` formats as a numeric count, and `Margin %` formats to one decimal place (`81.2%`).

### Composition and shell properties

`PivotBuilder` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-secondary`

## Motion

- Dimension chips and the `Swap axes` button use `.arc-block-pill` transitions for active highlight and hover states.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates pill and control transitions; **Reduced** limits transitions to short opacity fades; **Off** snaps immediately.

## Accessibility and keyboard

- Every `Rows field` and `Columns field` chip plus the `Swap axes` button renders as a native `<button type="button">` with `aria-pressed` and `focus-visible:ring-2 focus-visible:ring-focus-ring`.
- Both `SegmentedControl` switches (`Measure` and `Aggregation`) support left/right arrow navigation across options.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces row/column assignments, measure/aggregation updates, and axis swaps.

## API reference

Public properties on `PivotBuilder`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Interactive pivot builder"` | Primary title displayed in the header bar. |
| `Subtitle` | `string` | `"Assign dimensions to Rows or Columns and choose an aggregation to recompute the matrix live."` | Secondary descriptive text displayed beneath the title. |
| `Facts` | `IReadOnlyList<PivotFactRow>` | `15 items` | Fact records aggregated dynamically across the selected row and column dimensions. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `PivotFactRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Region` | `string` | `—` | Geographic region dimension value (for example, `"Americas"`, `"EMEA"`, `"APAC"`). |
| `Plan` | `string` | `—` | Subscription tier dimension value (for example, `"Enterprise"`, `"Business"`, `"Starter"`). |
| `Channel` | `string` | `—` | Acquisition or sales channel dimension value (for example, `"Direct"`, `"Partner"`, `"Self-Serve"`). |
| `Quarter` | `string` | `—` | Fiscal quarter dimension value (for example, `"Q1"`, `"Q2"`). |
| `Revenue` | `double` | `—` | Revenue amount in USD aggregated by the `Revenue` measure. |
| `Deals` | `int` | `—` | Closed deal count aggregated by the `Deals` measure. |
| `MarginPct` | `double` | `—` | Gross margin percentage aggregated by the `Margin %` measure. |

## Related

- [Pivot grid](/arc/pivot-grid): Dedicated multi-level pivot grid primitive for structured analytical tables.
- [Table](/arc/table): Sortable and filterable data table with row selection and virtualization.
- [Data grid](/arc/data-grid): Spreadsheet-grade editable data grid control.
- [KPI drilldown](/arc/kpi-drilldown): Headline KPI cards paired with trend charts and dimension breakdowns.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/PivotBuilder.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
