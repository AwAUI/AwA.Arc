---
title: "KPI drilldown"
summary: "Selectable KPI cards with inline sparklines and period delta badges that expand a live detail panel with a trend LineChart, toggleable prior-period overlay, steppable cursor readout, and dimension breakdown bars."
---

<Demo name="KPI drilldown" />

## When to use

`KpiDrilldown` pairs a scannable row of executive KPI cards with an immediately synchronized drilldown workspace below. Each card displays a formatted headline value, a signed period delta badge, and an inline `Sparkline`; clicking any card switches the detail panel to that metric's 12-period `LineChart`, optional prior-period overlay, cursor scrubber, and dimension share breakdown.

- **Finance and growth executive overviews**: Keep `Net MRR`, `Weekly Active Teams`, `Trial → Paid`, and `Gross Churn` visible on top while inspecting one metric's trend and segment contribution in detail.
- **Point-and-click or scrubbed trend inspection**: Hovering or clicking points on the `LineChart`, toggling the `Prior period` `Switch`, or stepping the `Cursor` `Slider` or `←` / `→` buttons updates exact point-in-time deltas (`{Period}: {Value} ({Delta} vs prior)`).
- **Dimension attribution**: Review how `Enterprise`, `Mid-Market`, `Self-Serve Pro`, or geographic regions contribute to the selected KPI with proportional `ProgressBar` rows and YoY deltas.

## When not to use

- **Time-window camera switching across 7D / 30D / 90D / 1Y presets**: Use [Metric explorer](/arc/metric-explorer) when users need to change the date range window and scrub daily series across metrics.
- **Static KPI summary tiles without drilldown**: Use [Metric card](/arc/metric-card) or [Metrics dashboard](/arc/metrics-dashboard) when no interactive chart or breakdown panel is needed.
- **Ad-hoc multi-axis pivoting across dimensions**: Use [Pivot builder](/arc/pivot-builder) when users need to drag or reassign Rows, Columns, and aggregation functions dynamically.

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

<KpiDrilldown Title="Executive KPIs"
              Subtitle="Select a headline metric to inspect its 6-month trend and segment breakdown."
              Metrics="@_customMetrics" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var drilldown = new KpiDrilldown
{
    Title = "Executive KPIs",
    Subtitle = "Select a headline metric to inspect its 6-month trend and segment breakdown.",
    Metrics =
    [
        new KpiDrilldownMetric(
            Id: "nrr",
            Label: "Net Dollar Retention",
            FormattedValue: "118.4%",
            DeltaPct: 4.2,
            UnitPrefix: "",
            UnitSuffix: "%",
            PeriodLabels: ["Feb", "Mar", "Apr", "May", "Jun", "Jul"],
            CurrentSeries: [113.8, 114.6, 115.9, 116.8, 117.6, 118.4],
            PriorSeries: [110.2, 110.8, 111.5, 112.1, 113.0, 113.6],
            Breakdown:
            [
                new KpiDimensionItem("Enterprise", 124.2, 0.56, 5.4),
                new KpiDimensionItem("Mid-Market", 114.8, 0.31, 3.1),
                new KpiDimensionItem("Self-Serve", 104.5, 0.13, 1.2),
            ]),
    ],
};
```

## Anatomy and states

### KPI card strip and detail panel

1. **KPI card grid**: Renders up to 4 columns (`grid-cols-1 sm:grid-cols-2 lg:grid-cols-4`) of clickable card buttons. Each card shows `Label`, a `Success` or `Danger` `Badge`, `FormattedValue`, and a `92f × 30f` `Sparkline` with area fill and end dot. For most metrics, `DeltaPct >= 0` is styled `Success` (`--arc-series-1` sparkline stroke); for churn metrics (`Id == "churn"` or `"churn"` in `Label`), lower values are better so `DeltaPct <= 0` renders as `Success`. Clicking a card selects it (`border-accent bg-accent-subtle/35 shadow-resting`) and resets the cursor to the latest period.
2. **Trend chart pane**: Displays `{Label} trend`, the active cursor readout (`{Period}: {UnitPrefix}{Value}{UnitSuffix} ({Diff} vs prior)`), a `Prior period` `Switch` controlling whether `PriorSeries` is plotted in `--arc-text-muted`, an AwA.Arc `LineChart` (`480f × 200f`) whose `OnActiveIndexChanged` updates the cursor live as you inspect points on the chart, and a `Cursor` `Slider` paired with `←` / `→` pill buttons.
3. **Dimension breakdown pane**: Lists every `KpiDimensionItem` with its label, formatted value (`UnitPrefix + Compact(Value) + UnitSuffix`), signed delta (likewise treating negative deltas as `text-success` for churn metrics), and a proportional `ProgressBar` driven by `ShareFraction`.

### Empty metrics fallback

If `Metrics` is empty, `KpiDrilldown` renders the header bar safely inside `BlockParts.Shell` without throwing or leaving broken chart regions.

### Composition and shell properties

`KpiDrilldown` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-series-1`, `--arc-series-2`, `--arc-shadow-resting`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- KPI card buttons use `.arc-analytics-surface` transitions for border, background, and elevation feedback when hovered or selected, while `LineChart` and `Sparkline` smoothly render updated series.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays card surface and chart transitions; **Reduced** limits CSS transitions to `120ms` opacity fades; **Off** snaps immediately.

## Accessibility and keyboard

- Each KPI card renders as a native `<button type="button">` with `aria-pressed="true"` or `"false"` and `focus-visible:ring-2 focus-visible:ring-focus-ring`.
- The `Prior period` `Switch`, `Cursor` `Slider`, and `←` / `→` step buttons are all keyboard-operable so cursor inspection never requires pointer precision.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces when a new KPI card is expanded (`"Expanded {Label} drilldown."`).

## API reference

Public properties on `KpiDrilldown`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"KPI drilldown"` | Primary title displayed in the header bar. |
| `Subtitle` | `string` | `"Select any headline KPI to inspect its trend, prior-period overlay, and dimension breakdown."` | Secondary descriptive text displayed beneath the title. |
| `Metrics` | `IReadOnlyList<KpiDrilldownMetric>` | `4 items` | Collection of KPI card definitions with current/prior time series and dimension breakdown items. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `KpiDrilldownMetric` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier used to track the selected KPI card. |
| `Label` | `string` | `—` | Metric title displayed on the KPI card and detail panel heading. |
| `FormattedValue` | `string` | `—` | Pre-formatted headline figure shown on the KPI card (for example, `"$418.2K"`). |
| `DeltaPct` | `double` | `—` | Signed headline period-over-period change percentage shown in the card badge. |
| `UnitPrefix` | `string` | `—` | Currency or unit prefix prepended to cursor and breakdown values (for example, `"$"`). |
| `UnitSuffix` | `string` | `—` | Unit suffix appended to cursor and breakdown values (for example, `"K"` or `"%"`). |
| `PeriodLabels` | `IReadOnlyList<string>` | `—` | X-axis labels corresponding to each point in `CurrentSeries` and `PriorSeries`. |
| `CurrentSeries` | `IReadOnlyList<double>` | `—` | Current-period series values plotted in the sparkline and primary trend line. |
| `PriorSeries` | `IReadOnlyList<double>` | `—` | Optional comparison-period series overlaid when `Prior period` is enabled. |
| `Breakdown` | `IReadOnlyList<KpiDimensionItem>` | `—` | Dimension share rows rendered in the right-hand breakdown panel. |

### `KpiDimensionItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Dimension segment name (for example, `"Enterprise"` or `"North America"`). |
| `Value` | `double` | `—` | Segment metric value formatted with the parent metric's `UnitPrefix` and `UnitSuffix`. |
| `ShareFraction` | `double` | `—` | Normalized share (`0–1`) driving the proportional `ProgressBar` width. |
| `DeltaPct` | `double` | `—` | Signed period-over-period change percentage for this segment. |

## Related

- [Metric explorer](/arc/metric-explorer): Selectable KPI cards paired with 7D/30D/90D/1Y range switching and day scrubbing.
- [Metrics dashboard](/arc/metrics-dashboard): Multi-panel executive dashboard layout for broader metric overviews.
- [Revenue explorer](/arc/revenue-explorer): Monthly recurring revenue broken into stacked New, Expansion, and Churn layers.
- [Account health](/arc/account-health): Single-account health card with radial gauge, risk flags, and recovery actions.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/KpiDrilldown.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
