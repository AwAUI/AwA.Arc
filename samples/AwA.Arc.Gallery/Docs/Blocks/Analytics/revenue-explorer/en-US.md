---
title: "Revenue explorer"
summary: "Monthly recurring revenue broken into stacked New, Expansion, and Churn layers with three headline KPIs, 3M / 6M / 12M / All range presets, toggleable series pills, a dashed previous-period benchmark overlay, and a monthly crosshair scrubber."
---

<Demo name="Revenue explorer" />

## When to use

`RevenueExplorer` visualizes how recurring revenue grows and contracts month by month across three stacked layers: `New MRR` (`--arc-series-1`) and `Expansion` (`--arc-success`) stacked above the zero baseline, and `Churn` (`--arc-danger`) drawn below it. Three headline KPI tiles summarize net MRR added, expansion share, and gross churn over the active window, while an interactive scrubber reads exact monthly numbers.

- **Subscription revenue reviews**: Inspect net MRR added (`New + Expansion - Churn`), expansion share of gross additions, and gross churn across `3M`, `6M`, `12M`, or `All` presets.
- **Layer isolation and prior-period benchmarking**: Toggle `New MRR`, `Expansion`, or `Churn` pill buttons on and off to rescale the chart around visible layers, and flip `Previous period` to overlay `PriorNetMrr` as a dashed reference line.
- **Monthly crosshair inspection**: Scrub the bottom `Slider` to move the vertical dashed crosshair and inspect any single month's `Net`, `New +`, `Exp +`, and `Churn -` values in tabular currency format.

## When not to use

- **Single-period opening-to-closing revenue bridge**: Use [MRR waterfall](/arc/mrr-waterfall) when explaining how one period's starting MRR became its ending MRR with account-level attribution.
- **Comparing non-revenue telemetry or latency metrics**: Use [Metric explorer](/arc/metric-explorer) or [KPI drilldown](/arc/kpi-drilldown) for general product metrics and dimension breakdowns.
- **3D geographic revenue distribution**: Use [Revenue globe](/arc/revenue-globe) or [Choropleth explorer](/arc/choropleth-explorer) when slicing revenue by region.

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

<RevenueExplorer Title="SaaS MRR movements"
                 Subtitle="Inspect New, Expansion, and Churn layers across 3M–All windows."
                 Data="@_revenueMonths" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var explorer = new RevenueExplorer
{
    Title = "SaaS MRR movements",
    Subtitle = "Inspect New, Expansion, and Churn layers across 3M–All windows.",
    Data =
    [
        new RevenueMonth("Apr 26", 69_800, 41_600, 11_900, 71_000),
        new RevenueMonth("May 26", 73_200, 44_100, 10_600, 74_500),
        new RevenueMonth("Jun 26", 76_400, 46_800, 11_200, 78_200),
        new RevenueMonth("Jul 26", 81_000, 49_500, 10_400, 82_100),
    ],
};
```

## Anatomy and states

### Header presets, KPI strip, and layered chart

1. **Header bar**: Renders `Title`, `Subtitle`, and a `SegmentedControl` switching between `3M` (`3m`), `6M` (`6m`), `12M` (`12m`, default), and `All` (`all`), slicing the trailing months of `Data` and clamping the scrubber index.
2. **Headline KPI row**: Three `KpiTile` cards compute aggregates across the active slice:
   - `Net MRR added (<RANGE>)`: Total `New + Expansion - Churn` with percent delta against `PriorNetMrr`.
   - `Expansion share`: `Expansion / (New + Expansion)` percentage and total expansion dollars.
   - `Gross churn`: Negative formatted churn sum and active month count.
3. **Series chips & benchmark switch**: Three pill buttons (`New MRR`, `Expansion`, `Churn`) toggle layer visibility independently, paired with a `Previous period` `Switch` controlling the dashed `PriorNetMrr` benchmark line.
4. **Retained `DrawingSurface` (`640f × 250f`, `style="width: 100%; height: 250px;"`)**: Automatically positions the zero baseline (`zeroY`) proportional to `maxPos / (maxPos + maxNeg)` when `Churn` is visible (or pins `zeroY` to the bottom when `Churn` is hidden), draws filled area paths + strokes for each visible layer, renders the dashed prior-period line, and marks the scrubbed month with a vertical crosshair and end dot.
5. **Scrubber readout bar**: Shows the active month `Badge`, `Net`, `New +`, `Exp +`, and `Churn -` values in `tabular-nums`, and a `Slider` (`Min = 0`, `Max = slice.Length - 1`, `Step = 1`).

### Empty data fallback

If `Data` is empty, `RevenueExplorer` renders the header bar cleanly inside `BlockParts.Shell` without throwing.

### Composition and shell properties

`RevenueExplorer` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-series-1`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Series toggle pills use `.arc-block-pill` transitions, while `DrawingSurface` repaints stacked polygons, zero baseline, and crosshair position cleanly (`PaintVersion`) whenever layers, ranges, or the scrubber index change.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates pill and switch transitions; **Reduced** limits transitions to short opacity fades; **Off** snaps immediately.

## Accessibility and keyboard

- All three series filter chips (`New MRR`, `Expansion`, `Churn`) render as native `<button type="button">` toggles with `aria-pressed`, and `Previous period` uses a keyboard-accessible `Switch`.
- The header `SegmentedControl` supports left/right arrow selection across `3M`, `6M`, `12M`, and `All`, while the bottom `Slider` lets keyboard users inspect every month in the active slice.
- Every readout separates `New +`, `Exp +`, and `Churn -` with explicit text labels and signs rather than relying on color alone.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces range preset changes.

## API reference

Public properties on `RevenueExplorer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Revenue explorer"` | Primary title displayed in the header bar. |
| `Subtitle` | `string` | `"Monthly recurring revenue broken into New, Expansion, and Churn layers with prior-period benchmark."` | Secondary descriptive text displayed beneath the title. |
| `Data` | `IReadOnlyList<RevenueMonth>` | `18 items` | Chronological list of monthly MRR breakdown records plotted by the chart. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `RevenueMonth` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Month` | `string` | `—` | Month label displayed in the scrubber badge (for example, `"Jul 26"`). |
| `NewMrr` | `double` | `—` | Monthly recurring revenue added from new customers (plotted as the bottom positive stack layer). |
| `ExpansionMrr` | `double` | `—` | Monthly recurring revenue added from existing customer upgrades (stacked above `NewMrr`). |
| `ChurnMrr` | `double` | `—` | Monthly recurring revenue lost to churn as a positive magnitude (plotted downward below the zero baseline). |
| `PriorNetMrr` | `double` | `—` | Comparison-period net MRR benchmark plotted as a dashed line when `Previous period` is enabled. |

## Related

- [MRR waterfall](/arc/mrr-waterfall): Single-period bridge from starting to ending MRR with clickable steps and contributing accounts.
- [Metric explorer](/arc/metric-explorer): Multi-metric KPI strip with range windows and prior-period line overlays.
- [KPI drilldown](/arc/kpi-drilldown): Expandable KPI cards with trend charts and dimension breakdowns.
- [Usage forecast](/arc/usage-forecast): Billing cycle usage and forecast cone against an adjustable budget ceiling.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/RevenueExplorer.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
