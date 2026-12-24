---
title: "Account health"
summary: "One customer account's health: the score with its band and weekly trend, the renewal date and days left, open tickets, usage by metric, the risks, and recommended actions that project the score they win back."
---

<Demo name="Account health" />

## When to use

`AccountHealth` — One customer account's health: the score with its band and weekly trend, the renewal date and days left, open tickets, usage by metric, the risks, and recommended actions that project the score they win back.

- Use when you need one customer account's health: the score with its band and weekly trend, the renewal date and days left, open tickets, usage by metric, the risks, and recommended actions that project the score they win back.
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

- **ARIA attributes**: `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `AccountHealth`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccountName` | `string` | `"Northwind Logistics"` | Text value controlling the component's account name content. |
| `Arr` | `double` | `184000` | Controls the arr setting. |
| `BaseScore` | `int` | `64` | Controls the base score setting. |
| `DaysToRenewal` | `int` | `42` | Controls the days to renewal setting. |
| `OpenTickets` | `int` | `4` | Controls the open tickets setting. |
| `RenewalDate` | `string` | `"Nov 18, 2026"` | Text value controlling the component's renewal date content. |
| `Tier` | `string` | `"Enterprise · Annual"` | Text value controlling the component's tier content. |
| `UrgentTickets` | `int` | `1` | Controls the urgent tickets setting. |
| `Actions` | `IReadOnlyList<AccountRecommendedAction>` | `4 items` | Collection or structured actions data consumed by the component. |
| `Risks` | `IReadOnlyList<AccountRiskFlag>` | `3 items` | Collection or structured risks data consumed by the component. |
| `UsageMetrics` | `IReadOnlyList<AccountUsageMetric>` | `4 items` | Collection or structured usage metrics data consumed by the component. |
| `WeeklyScores` | `IReadOnlyList<double>` | `12 items` | Collection or structured weekly scores data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AccountRecommendedAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Owner` | `string` | `—` | Text data supplied by the consuming application. |
| `ProjectedLift` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Effort` | `string` | `—` | Text data supplied by the consuming application. |

### `AccountRiskFlag` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Detail` | `string` | `—` | Text data supplied by the consuming application. |
| `Severity` | `BlockStatusTone` | `—` | Structured data supplied by the consuming application. |

### `AccountUsageMetric` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Used` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Limit` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Unit` | `string` | `—` | Text data supplied by the consuming application. |
| `DeltaPercent` | `double` | `—` | Numeric value supplied by the consuming application. |

### `BlockStatusTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` |  |
| `Accent` | `1` |  |
| `Success` | `2` |  |
| `Warning` | `3` |  |
| `Danger` | `4` |  |

## Related

- [KPI drilldown](/arc/kpi-drilldown): KPI cards with sparklines and period changes that grow in place into a detail view with a trend chart, a prior-period comparison, a readout you can drive by keyboard and a breakdown by dimension.
- [Metric explorer](/arc/metric-explorer): A row of KPI cards that each open into a chart you can inspect by dragging: the card's surface grows into the panel, the tabs morph the line from metric to metric point by point, the range switch moves a camera window over the daily data, and this period is drawn against the one before it.
- [Revenue explorer](/arc/revenue-explorer): Monthly recurring revenue as stacked new, expansion and churn layers with three headline numbers and an overview strip: drag its window or handles and the paths, axes and numbers slide to the new range, with range presets, series chips, a previous-period comparison and a crosshair readout for the pointer and the keyboard.
- [MRR waterfall](/arc/mrr-waterfall): A recurring-revenue bridge from the start of a period to its end: floating bars for new business, expansion, reactivation, contraction and churn, a side panel that lists the accounts behind any bar, and period and unit switches that move every bar, tick and number on one spring.
- [Cohort retention](/arc/cohort-retention): How many of each starting group stayed, month by month: a heatmap triangle that morphs into retention curves, headline numbers that compare the newest cohorts with the oldest, segments that repaint every cell, and a cell cursor for the pointer and the keyboard.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/AccountHealth.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
