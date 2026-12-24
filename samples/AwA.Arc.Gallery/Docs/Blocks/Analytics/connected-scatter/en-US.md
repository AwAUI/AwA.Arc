---
title: "Connected scatter"
summary: "Two coupled metrics plotted across 12 months as one connected path: scrub or play through the months, track synchronized X/Y readouts and healthy target thresholds, and switch between trajectory series."
---

<Demo name="Connected scatter" />

## When to use

`ConnectedScatter` plots how two coupled metrics evolve together month by month. Instead of separating X and Y into two independent time-series lines, each month becomes a point `(XValue, YValue)` linked sequentially along a time-ordered path with a progressive active trail, a highlighted head point, and a shaded healthy zone above `TargetY`.

- **Rule of 40 and SaaS efficiency**: Track `YoY ARR Growth (%)` on the X-axis against `FCF Margin (%)` on the Y-axis with an `18%` healthy threshold to see when growth-efficiency trade-offs cross into target territory.
- **Unit economics and payback tracking**: Switch to `Unit Economics` (`CAC Payback` vs `Net Retention`) to trace how payback compression pairs with net dollar retention across a 12-month window.
- **Guided monthly storytelling**: Press `Play` to advance the head point every `420 ms`, or scrub with the `Slider` and `←` / `→` step buttons while all three KPI tiles recalculate in lockstep.

## When not to use

- **Single-metric trends over time**: Use [Line chart](/arc/line-chart), [Metric explorer](/arc/metric-explorer), or [Revenue explorer](/arc/revenue-explorer) when the horizontal axis is time rather than a second metric.
- **Step-by-step animated line playback**: Use [Line replay](/arc/line-replay) when presenting a single-variable chronological replay without X/Y coupling.
- **Unordered categorical relationships**: Use [Bar chart](/arc/bar-chart) or [Beeswarm](/arc/beeswarm) when points do not follow a chronological sequence.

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

<ConnectedScatter Title="Efficiency vs growth trajectory"
                  Subtitle="Scrub or play across 12 months to see when FCF margin and ARR growth enter the healthy zone."
                  Class="w-full" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var trajectory = new ConnectedScatter
{
    Title = "Efficiency vs growth trajectory",
    Subtitle = "Scrub or play across 12 months to see when FCF margin and ARR growth enter the healthy zone.",
    Class = "w-full",
};
```

## Anatomy and states

### Header switch, readout tiles, and plot layers

1. **Header bar**: Displays `Title`, `Subtitle`, and a `SegmentedControl` switching between `"Rule of 40"` (`saas`) and `"Unit Economics"` (`cac`). Switching series stops active playback and resets the head point to the final month.
2. **Synchronized readout tiles**: Three `KpiTile` cards display the current month's `XLabel` value with delta vs month 0, `YLabel` value with delta vs month 0, and `Target zone` status (`"Healthy"` when `YValue >= TargetY`, otherwise `"Below target"`).
3. **Retained trajectory `DrawingSurface`** (`580f × 270f`, `style="width: 100%; height: 270px;"`):
   - **Healthy zone**: Tinted `--arc-success` rectangle above `TargetY` (`0.10` opacity) paired with a dashed threshold line.
   - **Ghost path**: Full 12-month trajectory drawn in muted border ink (`0.7` opacity) so future months remain visible as context while scrubbing.
   - **Active trail & nodes**: Connected segments up to `headIdx` ramp opacity from `0.35` to `1.0` in `--arc-series-1`, with hollow historical rings and a haloed head marker colored `--arc-success` when in the healthy zone.
4. **Playback & scrubber bar**: Combines a `Play` / `Pause` pill button (restarting from month 0 if already at the last month), `←` / `→` month step buttons, a full-range `Slider`, and an outline month `Badge`.

### Playback timer lifecycle

Playback schedules `420 ms` ticks on `Root.Clock` via `UseEffect` and automatically disposes the active timer in `OnUnmount()` or whenever playback is paused, scrubbed manually, or switched to another series.

### Composition and shell properties

`ConnectedScatter` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-series-1`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Playback steps cleanly at `420 ms` per month along the retained `DrawingSurface` (`PaintVersion` keyed on `headIdx` and active series), while pill buttons and tiles use `.arc-block-pill` and `.arc-analytics-surface` transitions.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates button and surface state changes; **Reduced** limits CSS transitions to `120ms` fades; **Off** snaps immediately.

## Accessibility and keyboard

- The `Play` / `Pause` toggle, `←` / `→` step buttons, header `SegmentedControl`, and `Slider` are all keyboard-focusable with `focus-visible:ring-2 focus-visible:ring-focus-ring`.
- Target compliance is always communicated with explicit status text (`"Healthy"` / `"Below target"`) and signed deltas in the readout tiles, never by color alone.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces trajectory switches.

## API reference

Public properties on `ConnectedScatter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Connected scatter trajectory"` | Primary title displayed in the header bar. |
| `Subtitle` | `string` | `"Track two coupled metrics across 12 months. Scrub or play to trace how efficiency and growth move together."` | Secondary descriptive text displayed beneath the title. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ConnectedScatterSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique trajectory identifier matched by the header `SegmentedControl`. |
| `Name` | `string` | `—` | Display label shown in the series switcher. |
| `XLabel` | `string` | `—` | Horizontal axis metric name displayed on the first KPI readout tile and bottom axis label. |
| `YLabel` | `string` | `—` | Vertical axis metric name displayed on the second KPI readout tile and top axis label. |
| `XUnit` | `string` | `—` | Unit suffix appended to X values (for example, `"%"` or `" mo"`). |
| `YUnit` | `string` | `—` | Unit suffix appended to Y values (for example, `"%"`). |
| `TargetY` | `double` | `—` | Horizontal threshold dividing the healthy zone above from the below-target region. |
| `Points` | `IReadOnlyList<ConnectedScatterPoint>` | `—` | Chronological list of monthly `(XValue, YValue)` coordinates. |

### `ConnectedScatterPoint` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Month` | `string` | `—` | Short month label (for example, `"Aug 25"` or `"Jul 26"`). |
| `XValue` | `double` | `—` | Metric value plotted along the horizontal axis. |
| `YValue` | `double` | `—` | Metric value plotted along the vertical axis. |

## Related

- [Line replay](/arc/line-replay): Chronological single-series line chart with play/pause and timeline scrubbing.
- [Metric explorer](/arc/metric-explorer): Selectable KPI cards paired with range windows and prior-period line overlays.
- [Revenue explorer](/arc/revenue-explorer): Monthly recurring revenue layers with range presets and crosshair scrubbers.
- [KPI drilldown](/arc/kpi-drilldown): Headline KPI cards that expand into trend charts and dimension breakdowns.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/ConnectedScatter.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
