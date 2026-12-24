---
title: "Horizon chart"
summary: "Compare daily baseline deviations across multiple services folded into compact 36px stacked band rows: toggle 1–4 folding bands, sort rows by Peak, Latest, or Name, and scrub one synchronized vertical crosshair across every service."
---

<Demo name="Horizon chart" />

## When to use

`HorizonChart` packs dense multi-service daily deviation series into stacked `36px`-tall horizon strips so teams can scan dozens of days across many services at once. Positive deviations above baseline layer bottom-up in `--arc-series-1`, negative deviations layer top-down in `--arc-danger`, and a synchronized day crosshair reads every service's signed value simultaneously.

- **Service fleet anomaly detection**: Compare deviations across `Checkout API`, `Auth Edge`, `Search Index`, `Webhook Queue`, `Billing Worker`, and `Realtime Sync` on one compact vertical stack to spot which service spiked or degraded and on which day.
- **Density tuning with band folding**: Fold each row into `1`, `2`, `3`, or `4` bands—more bands amplify subtle baseline swings into saturated darker layers without increasing row height.
- **Correlating shared incidents**: Drag the bottom day `Slider` or step with `←` / `→` to align a single crosshair across all sorted rows and inspect each service's signed badge on the same day.

## When not to use

- **Only two or three series requiring exact Y-axis gridlines**: Use [Line chart](/arc/line-chart) or [Brush chart](/arc/brush-chart) when vertical chart height is plentiful and absolute values matter more than relative baseline deviations.
- **High-frequency live streaming telemetry**: Use [Realtime stream](/arc/realtime-stream) for sub-second rolling buffers rather than static day-indexed deviation arrays.
- **Per-service SLA history with incident timelines**: Use [Uptime status](/arc/uptime-status) when you need 90-day availability bars, p50/p95 latency charts, and incident logs.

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

<HorizonChart Title="Service latency & throughput deviation"
              Subtitle="Daily percentage deviation from 30-day rolling baseline, folded into compact horizon strips."
              Series="@_serviceSeries" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var horizon = new HorizonChart
{
    Title = "Service latency & throughput deviation",
    Subtitle = "Daily percentage deviation from 30-day rolling baseline, folded into compact horizon strips.",
    Series =
    [
        new HorizonSeries("Checkout API", "%", [-4, -2, 3, 8, 12, 19, 24, 15, 7, 2]),
        new HorizonSeries("Auth Edge", "%", [2, 5, 4, 1, -3, -8, -14, -19, -12, -5]),
    ],
};
```

## Anatomy and states

### Band folding, sorting, and crosshair synchronization

1. **Header controls**: Two `SegmentedControl` switches let users pick the folding factor (`1 band`, `2 bands`, `3 bands`, `4 bands`, default `3`) and row sort order (`Peak`, `Latest`, `Name`, default `Peak`).
2. **Horizon row layout**: Each row renders in a responsive 3-column grid (`grid-cols-1 md:grid-cols-[150px_1fr_92px]`) containing:
   - **Service label**: `Name` plus `Peak ±{peakVal}{Unit}` subtitle.
   - **Folded `DrawingSurface` strip** (`420f × 36f`, `style="width: 100%; height: 36px;"`): Computes `bandSize = maxAbs / bands` across all series, draws `bands` overlapping positive polygons from `bounds.Bottom` upward (`--arc-series-1`) and `bands` negative polygons from `bounds.Top` downward (`--arc-danger`) with stepped opacity (`0.22f + 0.22f * b`), and overlays the active day crosshair (`--arc-foreground`, `1.5f`).
   - **Current day `Badge`**: Displays the signed deviation at `_dayIndex`, styled `Secondary` for positive, `Danger` when `< -10`, and `Default` otherwise.
3. **Synchronized day scrubber**: Shows `"Day {dayIdx + 1} of {dayCount}"`, a full-range `Slider`, and `←` / `→` step buttons.

### Composition and shell properties

`HorizonChart` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-border`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-series-1`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Band folding, sort reordering, series changes, and crosshair scrubbing repaint each keyed `DrawingSurface` cleanly (`PaintVersion = HashCode.Combine(s.Name, sortBy, dayIdx, bands, s.Deviations.Count)`), while row containers and pill buttons use `.arc-block-pill` transitions.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates control transitions; **Reduced** simplifies transitions to `120ms` fades; **Off** snaps immediately.

## Accessibility and keyboard

- Both header `SegmentedControl` switches support arrow-key selection across band counts (`1–4`) and sort modes (`Peak`, `Latest`, `Name`).
- The bottom scrubber exposes a keyboard-accessible `Slider` (`Min = 0`, `Max = dayCount - 1`, `Step = 1`) paired with focusable `←` / `→` step buttons.
- Every row pairs color-encoded bands with signed numeric `Badge` values (`+18%`, `-14%`) and peak deviation text so direction never relies on color alone.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces band count changes and row sort changes.

## API reference

Public properties on `HorizonChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Horizon telemetry bands"` | Primary title displayed in the header bar. |
| `Subtitle` | `string` | `"Daily deviation from baseline across services folded into compact stacked bands."` | Secondary descriptive text displayed beneath the title. |
| `Series` | `IReadOnlyList<HorizonSeries>` | `6 items` | Collection of baseline-deviation series rendered as stacked horizon strips. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `HorizonSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Service or series label displayed on the left side of the row. |
| `Unit` | `string` | `—` | Unit suffix appended to peak and crosshair badge values (for example, `"%"` or `" ms"`). |
| `Deviations` | `IReadOnlyList<double>` | `—` | Signed daily values relative to baseline; positive values fold upward and negative values fold downward. |

## Related

- [Metric explorer](/arc/metric-explorer): Multi-metric KPI strip with range windows and prior-period line overlays.
- [Revenue explorer](/arc/revenue-explorer): Stacked MRR area layers with range presets and a synchronized crosshair scrubber.
- [Uptime status](/arc/uptime-status): 90-day service availability strips paired with p50/p95 latency charts and incident history.
- [Cohort retention](/arc/cohort-retention): Dense multi-cohort matrix comparing values across time periods.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/HorizonChart.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
