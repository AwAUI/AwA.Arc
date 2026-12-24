---
title: "Metric explorer"
summary: "A row of clickable KPI cards paired with metric tabs, 7D / 30D / 90D / 1Y range window presets, a prior-period comparison toggle on LineChart, and a live point scrubber readout."
---

<Demo name="Metric explorer" />

## When to use

`MetricExplorer` places four core product and revenue metrics—`Sessions`, `Signups`, `Revenue`, and `p95 Latency`—above a shared interactive `LineChart` workspace. Clicking any KPI card or metric tab swaps the active chart, changing the range preset (`7D`, `30D`, `90D`, `1Y`) rescales both the KPI strip and the chart window together, and toggling `Compare previous period` overlays the preceding period in `--arc-series-3`.

- **Executive product & telemetry exploration**: Keep traffic (`Sessions`), funnel top (`Signups`), monetization (`Revenue`), and performance (`p95 Latency`, where negative deltas are styled positive) synchronized under one time-range selector.
- **Window-synchronized period comparison**: Switch between `7D`, `30D`, `90D`, and `1Y` in the header `SegmentedControl` to inspect short-term spikes alongside annual growth while comparing each point against its prior-period baseline.
- **Point-by-point inspection**: Drag the `Slider` below the chart—or hover/scrub directly on the `LineChart`—to read exact current and prior values plus percent difference for any day, week, or month label.

## When not to use

- **Single-metric trend with dimension share breakdowns**: Use [KPI drilldown](/arc/kpi-drilldown) when you want a breakdown table by plan, region, or channel alongside each KPI card.
- **Stacked recurring revenue layers (New, Expansion, Churn)**: Use [Revenue explorer](/arc/revenue-explorer) when you need stacked revenue components and net MRR movement over 3M–All windows.
- **Full-width multi-panel dashboard grids**: Use [Metrics dashboard](/arc/metrics-dashboard) when displaying several unrelated charts simultaneously rather than one focused explorer.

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

<MetricExplorer Title="Growth & reliability explorer"
                Subtitle="Select a metric card or switch the range window to compare against the prior period."
                Class="w-full" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var explorer = new MetricExplorer
{
    Title = "Growth & reliability explorer",
    Subtitle = "Select a metric card or switch the range window to compare against the prior period.",
    Class = "w-full",
};
```

## Anatomy and states

### Header range presets, KPI strip, and chart panel

1. **Header bar**: Displays `Title`, `Subtitle`, and a `SegmentedControl` for the four range windows: `7D` (`7d`), `30D` (`30d`), `90D` (`90d`), and `1Y` (`1y`). Changing the range updates all four KPI cards and resets the scrubber index to the final point in the selected window.
2. **Selectable KPI strip**: Four native `<button type="button">` KPI cards (`Sessions`, `Signups`, `Revenue`, `p95 Latency`) summarize each metric across the active range, exposing `aria-pressed` and highlighting the selected card with `border-accent bg-accent-subtle/40`. Notice that `p95 Latency` sets `positiveGood = false`, so lower latency deltas render with positive `--arc-success` styling.
3. **Interactive chart toolbar**: Pairs a metric `SegmentedControl` (synced with the KPI cards) and a `Compare previous period` `Switch` (`_comparePrior`, default `true`).
4. **Trend `LineChart` and scrubber**: Plots `Current` (`--arc-series-1`) and optional `Prior` (`--arc-series-3`) on an AwA.Arc `LineChart` (`640f × 230f`, `ShowArea = true`, `ShowDots = true`, `ShowLegend = true`) whose `OnActiveIndexChanged` callback keeps the scrubber synchronized with direct chart pointer interaction, followed by a scrubber bar showing the active period `Badge`, current value, prior value (`prior {val} ({diff})`), and `Slider`.

### Composition and shell properties

`MetricExplorer` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-series-1`, `--arc-series-3`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- KPI card borders and backgrounds transition smoothly on hover and selection, while `LineChart` updates series paths and area fills across metric and range switches.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates transitions and chart updates; **Reduced** limits transitions to short opacity crossfades without spatial motion; **Off** snaps immediately.

## Accessibility and keyboard

- All four KPI cards render as native `<button type="button">` controls with `aria-pressed="true" | "false"` and `focus-visible:ring-2 focus-visible:ring-focus-ring`, while both `SegmentedControl` bars (range presets and metric tabs) support arrow-key navigation across options and the `Compare previous period` `Switch` toggles via `Space` or `Enter`.
- The scrubber `Slider` (`Min = 0`, `Max = maxIdx`, `Step = 1`) enables keyboard stepping across every point in the active time window.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces range window switches (`"Range window switched to ..."`) and metric changes (`"Switched metric explorer to ..."`).

## API reference

Public properties on `MetricExplorer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Metric explorer"` | Primary title displayed in the header bar. |
| `Subtitle` | `string` | `"Switch metrics, move the range window, and compare against the preceding period."` | Secondary descriptive text displayed beneath the title. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [KPI drilldown](/arc/kpi-drilldown): Selectable KPI cards paired with trend charts and dimension share breakdowns.
- [Revenue explorer](/arc/revenue-explorer): Monthly recurring revenue broken into stacked New, Expansion, and Churn layers.
- [Metrics dashboard](/arc/metrics-dashboard): Multi-panel executive dashboard for displaying broader metric overviews.
- [Cohort retention](/arc/cohort-retention): Cohort heatmap and retention curves with segment filtering.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/MetricExplorer.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
