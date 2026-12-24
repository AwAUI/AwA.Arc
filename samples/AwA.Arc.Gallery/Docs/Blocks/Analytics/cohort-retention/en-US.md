---
title: "Cohort retention"
summary: "Monthly cohort retention as a heatmap triangle that switches to retention curves: segment filter pills across All accounts, Enterprise, Self-serve, and Annual plans, three headline retention tiles, and an interactive cell cursor readout."
---

<Demo name="Cohort retention" />

## When to use

`CohortRetention` shows how many accounts from each signup cohort stayed active in months `M0` through `M7`, and whether newer cohorts are retaining better than older ones. In `Heatmap` mode each cohort row shades its measured months in OKLab steps from `--arc-surface-muted` toward `--arc-series-1`; switching to `Curves` plots all cohorts together on a `LineChart` so you can compare slope and plateau shapes directly.

- **Growth and customer-success reviews**: Track Month 1 average retention, the newest-vs-oldest Month 3 cohort delta, and Month 6 baseline retention in three headline KPI tiles above the matrix.
- **Segment comparison**: Switch between `All accounts`, `Enterprise`, `Self-serve`, and `Annual` filter pills to recalculate every cohort row, headline stat, and retention curve in place.
- **Cell-level account counts**: Click any heatmap cell—or step horizontally with the cursor banner's `←` / `→` buttons—to read the exact percentage and retained account count (`{retained} of {Size} accounts`).

## When not to use

- **A single retention rate over time**: Use [Line chart](/arc/line-chart) or [Metric card](/arc/metric-card) when you do not need cohort-by-month separation.
- **Step-by-step conversion funnels**: Acquisition, activation, and drop-off stages belong in [Journey flow](/arc/journey-flow) or [Funnel chart](/arc/funnel-chart) rather than elapsed months since signup.
- **Large multi-column spreadsheets**: When teams need dozens of editable or sortable columns across hundreds of cohorts, use [Data grid](/arc/data-grid) or [Table](/arc/table).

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

<CohortRetention Title="Workspace retention by signup month"
                 Subtitle="Track active workspace retention across segments and inspect exact retained account counts."
                 Class="w-full" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var retention = new CohortRetention
{
    Title = "Workspace retention by signup month",
    Subtitle = "Track active workspace retention across segments and inspect exact retained account counts.",
    Class = "w-full",
};
```

## Anatomy and states

### Header, segments, and headline KPIs

1. **Header bar**: Renders `Title`, `Subtitle`, and a `SegmentedControl` view switch toggling between `Heatmap` (`"heatmap"`) and `Curves` (`"curves"`).
2. **Segment filter pills**: Four pill buttons (`All accounts`, `Enterprise`, `Self-serve`, `Annual`) built with `BlockParts.PillButton`, updating the active dataset and `aria-pressed` state.
3. **Headline KPI row**: Three responsive KPI tiles computing `Month 1 avg retention` across all cohorts, `Newest vs oldest (M3)` comparing the newest cohort with Month 3 data against `Jan 2026`, and `Month 6 baseline` (marked positive when `>= 62%`).

### Heatmap triangle vs retention curves

- **Heatmap mode**: Renders a horizontally scrollable triangle matrix (`min-w-[560px]`) with columns `Cohort`, `Size`, and `M0`–`M7`. Each measured cell normalizes retention (`(pct - 40) / 60`, clamped `0.05..1.0`) and interpolates its fill in OKLab space (`ArcColor.LerpOklab(tokens.SurfaceMuted, tokens.Series1, norm * 0.78)`), switching text ink to `text-background` when `norm > 0.55` for contrast. Unmeasured future months render as muted placeholder cells, and the selected cell shows a `ring-2 ring-foreground` outline.
- **Curves mode**: Builds a `LineSeries` per cohort using `BlockParts.SeriesColor(i)` and renders an AwA.Arc `LineChart` (`Width = 640f`, `Height = 250f`, `ShowDots = true`, `ShowLegend = true`, `ShowArea = false`) across `M0`–`M7`. Hovering or scrubbing month indices on the chart (`OnActiveIndexChanged`) synchronizes the active month column (clamped to the selected cohort's measured months) with the cursor readout banner below.
- **Cursor readout banner**: Displays `{Cohort} · M{col}` badge, `{pct:0.0}% retained ({retained} of {Size} accounts)`, and `←` / `→` pill buttons to step through measured months within the selected cohort row.

### Composition and shell properties

`CohortRetention` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-series-1`, `--arc-series-2`, `--arc-series-3`, `--arc-series-4`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Heatmap cells use `.arc-analytics-cell` transitions (`background-color`, `transform`, `box-shadow`), while segment pills and cursor step buttons use `.arc-block-pill` transitions.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays cell and curve transitions; **Reduced** collapses `.arc-analytics-cell` transitions to `120ms` opacity fades without transforms; **Off** disables transitions immediately.

## Accessibility and keyboard

- Every measured heatmap cell is a `<button type="button">` with `focus-visible:ring-2 focus-visible:ring-focus-ring`, and each segment filter pill carries `aria-pressed="true"` or `"false"`.
- The header `SegmentedControl` supports left/right arrow selection between `Heatmap` and `Curves`, and the cursor readout banner provides focusable `←` / `→` step buttons to inspect adjacent months without relying on pointer precision.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces view switches, segment changes, and newly clicked cohort cells (`"{Cohort} Month {col}: {pct}% retained."`).

## API reference

Public properties on `CohortRetention`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Cohort retention"` | Primary title displayed in the header bar. |
| `Subtitle` | `string` | `"Percentage of each signup cohort still active by month. Compare segments or switch to retention curves."` | Secondary descriptive text displayed beneath the title. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `CohortRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Cohort` | `string` | `—` | Cohort starting period label (for example, `"Jan 2026"`). |
| `Size` | `int` | `—` | Initial number of accounts or users in the cohort at `M0`. |
| `Retention` | `IReadOnlyList<double>` | `—` | Measured retention percentages (`0–100`) ordered from `M0` through the latest measured month. |

## Related

- [KPI drilldown](/arc/kpi-drilldown): KPI cards with sparklines and period deltas that expand into trend charts and dimension breakdowns.
- [Metric explorer](/arc/metric-explorer): Selectable KPI strip with metric tabs, range presets, and prior-period comparison.
- [Revenue explorer](/arc/revenue-explorer): Monthly recurring revenue stacked across New, Expansion, and Churn layers.
- [MRR waterfall](/arc/mrr-waterfall): Period-to-period recurring revenue bridge with clickable floating bars and account details.
- [Usage forecast](/arc/usage-forecast): Billing cycle usage and forecast cone against an adjustable budget threshold.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/CohortRetention.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
