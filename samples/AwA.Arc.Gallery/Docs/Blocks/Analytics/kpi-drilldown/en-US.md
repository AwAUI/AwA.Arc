---
title: "KPI drilldown"
summary: "KPI cards with sparklines and period changes that grow in place into a detail view with a trend chart, a prior-period comparison, a readout you can drive by keyboard and a breakdown by dimension."
---

<Demo name="KPI drilldown" />

## When to use

`KpiDrilldown` — KPI cards with sparklines and period changes that grow in place into a detail view with a trend chart, a prior-period comparison, a readout you can drive by keyboard and a breakdown by dimension.

- Use when you need KPI cards with sparklines and period changes that grow in place into a detail view with a trend chart, a prior-period comparison, a readout you can drive by keyboard and a breakdown by dimension.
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

- KPI cards with sparklines and period changes that grow in place into a detail view with a trend chart, a prior-period comparison, a readout you can drive by keyboard and a breakdown by dimension.
- **ARIA attributes**: `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `KpiDrilldown`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Subtitle` | `string` | `"Select any headline KPI to inspect its trend, prior-period overlay, and dimension breakdown."` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"KPI drilldown"` | Primary title displayed by the component. |
| `Metrics` | `IReadOnlyList<KpiDrilldownMetric>` | `4 items` | Collection or structured metrics data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `KpiDimensionItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `ShareFraction` | `double` | `—` | Fraction of the total represented by this item, normally in the range 0 to 1. |
| `DeltaPct` | `double` | `—` | Percentage change relative to the comparison period, expressed as a signed percent value. |

### `KpiDrilldownMetric` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `FormattedValue` | `string` | `—` | Display-ready formatted value shown in the UI. |
| `DeltaPct` | `double` | `—` | Percentage change relative to the comparison period, expressed as a signed percent value. |
| `UnitPrefix` | `string` | `—` | Text rendered before formatted numeric values. |
| `UnitSuffix` | `string` | `—` | Text rendered after formatted numeric values. |
| `PeriodLabels` | `IReadOnlyList<string>` | `—` | Labels corresponding to positions in the time-series data. |
| `CurrentSeries` | `IReadOnlyList<double>` | `—` | Values for the current period or primary series. |
| `PriorSeries` | `IReadOnlyList<double>` | `—` | Values for the comparison or prior-period series. |
| `Breakdown` | `IReadOnlyList<KpiDimensionItem>` | `—` | Dimension breakdown values associated with the parent model. |

## Related

- [Metric explorer](/arc/metric-explorer): A row of KPI cards that each open into a chart you can inspect by dragging: the card's surface grows into the panel, the tabs morph the line from metric to metric point by point, the range switch moves a camera window over the daily data, and this period is drawn against the one before it.
- [Revenue explorer](/arc/revenue-explorer): Monthly recurring revenue as stacked new, expansion and churn layers with three headline numbers and an overview strip: drag its window or handles and the paths, axes and numbers slide to the new range, with range presets, series chips, a previous-period comparison and a crosshair readout for the pointer and the keyboard.
- [MRR waterfall](/arc/mrr-waterfall): A recurring-revenue bridge from the start of a period to its end: floating bars for new business, expansion, reactivation, contraction and churn, a side panel that lists the accounts behind any bar, and period and unit switches that move every bar, tick and number on one spring.
- [Cohort retention](/arc/cohort-retention): How many of each starting group stayed, month by month: a heatmap triangle that morphs into retention curves, headline numbers that compare the newest cohorts with the oldest, segments that repaint every cell, and a cell cursor for the pointer and the keyboard.
- [Usage forecast](/arc/usage-forecast): A billing cycle against a budget: measured usage and a dashed forecast with its likely range, a budget line you drag or step with the keys while the headline, tiles, red overage and alert chips react, and a metric switch that morphs every path.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/KpiDrilldown.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
