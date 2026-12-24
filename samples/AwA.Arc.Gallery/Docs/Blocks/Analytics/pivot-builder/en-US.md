---
title: "Pivot builder"
summary: "Build a pivot table by dragging fields into rows, columns and values, or with each chip's keyboard menu; pick each value's aggregation and the table regroups at once with row, column and grand totals."
---

<Demo name="Pivot builder" />

## When to use

`PivotBuilder` — Build a pivot table by dragging fields into rows, columns and values, or with each chip's keyboard menu; pick each value's aggregation and the table regroups at once with row, column and grand totals.

- Use when you need build a pivot table by dragging fields into rows, columns and values, or with each chip's keyboard menu; pick each value's aggregation and the table regroups at once with row, column and grand totals.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Build a pivot table by dragging fields into rows, columns and values, or with each chip's keyboard menu; pick each value's aggregation and the table regroups at once with row, column and grand totals.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `PivotBuilder`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Subtitle` | `string` | `"Assign dimensions to Rows or Columns and choose an aggregation to recompute the matrix live."` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Interactive pivot builder"` | Primary title displayed by the component. |
| `Facts` | `IReadOnlyList<PivotFactRow>` | `15 items` | Collection or structured facts data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `PivotFactRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Region` | `string` | `—` | Text data supplied by the consuming application. |
| `Plan` | `string` | `—` | Text data supplied by the consuming application. |
| `Channel` | `string` | `—` | Text data supplied by the consuming application. |
| `Quarter` | `string` | `—` | Text data supplied by the consuming application. |
| `Revenue` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Deals` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MarginPct` | `double` | `—` | Numeric value supplied by the consuming application. |

## Related

- [KPI drilldown](/arc/kpi-drilldown): KPI cards with sparklines and period changes that grow in place into a detail view with a trend chart, a prior-period comparison, a readout you can drive by keyboard and a breakdown by dimension.
- [Metric explorer](/arc/metric-explorer): A row of KPI cards that each open into a chart you can inspect by dragging: the card's surface grows into the panel, the tabs morph the line from metric to metric point by point, the range switch moves a camera window over the daily data, and this period is drawn against the one before it.
- [Revenue explorer](/arc/revenue-explorer): Monthly recurring revenue as stacked new, expansion and churn layers with three headline numbers and an overview strip: drag its window or handles and the paths, axes and numbers slide to the new range, with range presets, series chips, a previous-period comparison and a crosshair readout for the pointer and the keyboard.
- [MRR waterfall](/arc/mrr-waterfall): A recurring-revenue bridge from the start of a period to its end: floating bars for new business, expansion, reactivation, contraction and churn, a side panel that lists the accounts behind any bar, and period and unit switches that move every bar, tick and number on one spring.
- [Cohort retention](/arc/cohort-retention): How many of each starting group stayed, month by month: a heatmap triangle that morphs into retention curves, headline numbers that compare the newest cohorts with the oldest, segments that repaint every cell, and a cell cursor for the pointer and the keyboard.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/PivotBuilder.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
