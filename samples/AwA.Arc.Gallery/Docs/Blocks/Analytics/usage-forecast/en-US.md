---
title: "Usage forecast"
summary: "Billing-cycle usage vs forecast cone with an adjustable budget ceiling: switch between Compute hrs, AI tokens (M), and Egress GB, drag the budget Slider or step by ±5% while projected overage cost, crossing day, red overage zone, and 75% / 90% / 100% alert chips react live."
---

<Demo name="Usage forecast" />

## When to use

`UsageForecast` helps billing owners and engineering teams answer whether current-cycle consumption will stay inside budget—and on which day it will cross the ceiling if nothing changes. Measured cycle usage draws as a solid filled area up to Today (`Day 18/30`), followed by a dashed forecast line inside a widening confidence cone (`--arc-series-2`), a dashed budget ceiling line, and reactive alert threshold badges.

- **Billing and quota planning**: Adjust the `Cycle budget` `Slider` or `−5%` / `+5%` step buttons to test how different spend caps affect projected overage (`+$cost`), crossing day, and remaining headroom.
- **Multi-meter consumption monitoring**: Switch between `Compute hrs`, `AI tokens (M)`, and `Egress GB` in the header `SegmentedControl` to inspect each meter with its own scale, unit, and per-unit overage cost.
- **Threshold alert evaluation**: Review `75%`, `90%`, and `100%` budget alert badges that dynamically transition between `Safe` (`Success`), `Will trigger` (`Warning`), and `Triggered` (`Danger`) as the budget ceiling moves.

## When not to use

- **Historical spend or MRR without a forecast cone**: Use [Metric explorer](/arc/metric-explorer) or [Revenue explorer](/arc/revenue-explorer) when inspecting historical trends and prior-period benchmarks.
- **Single progress gauge without time-series projection**: Use [Gauge](/arc/gauge) or [Usage meter](/arc/usage-meter) for compact quota meters inside sidebars or cards.
- **Fleet-wide daily service deviation**: Use [Horizon chart](/arc/horizon-chart) when comparing baseline deviations across many services at once.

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

<UsageForecast Title="Monthly infrastructure & token forecast"
               Subtitle="Drag the budget slider or step by ±5% to test projected overage and alert thresholds."
               Class="w-full" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var forecast = new UsageForecast
{
    Title = "Monthly infrastructure & token forecast",
    Subtitle = "Drag the budget slider or step by ±5% to test projected overage and alert thresholds.",
    Class = "w-full",
};
```

## Anatomy and states

### Meter switcher, forecast canvas, and budget controls

1. **Header bar**: Renders `Title`, `Subtitle`, and a `SegmentedControl` switching between `Compute hrs` (`compute`), `AI tokens (M)` (`tokens`), and `Egress GB` (`egress`).
2. **Headline KPI row**: Three `KpiTile` cards compute live metrics against the active budget ceiling:
   - `Measured (Day 18/30)`: Latest measured usage and percent of budget consumed (`utilPct < 85` marks positive).
   - `Projected cycle end`: Forecasted cycle-end total plus `"Crosses budget on Day N"` or `"Stays within budget"`.
   - `Projected overage`: Projected dollar overage (`overage * costPerUnit`) and units above cap, or remaining headroom when within budget.
3. **Alert chips & retained `DrawingSurface` (`640f × 240f`, `style="width: 100%; height: 240px;"`)**:
   - **Alert threshold badges**: Evaluate `75%`, `90%`, and `100%` of `budget` against both `currentUsage` (`Triggered`) and `projectedEnd` (`Will trigger` vs `Safe`).
   - **Plot layers**: Draws horizontal gridlines, a red overage zone (`--arc-danger` at `0.09` opacity) above the budget line whenever `overage > 0`, the forecast confidence band (`--arc-series-2` at `0.18` opacity), measured area + solid line (`--arc-series-1`), dashed forecast line (turning `--arc-danger` on overage), vertical `"Today"` divider + dot, and dashed horizontal budget threshold line.
4. **Budget control bar**: Pairs `−5%` and `+5%` pill buttons (`ArcTheme`-styled via `BlockParts.PillButton`) with a `0–100` `Slider` scaling across `0.45×` to `1.15×` of the meter's default ceiling, plus a live `Badge` displaying `{budget:N0} {unit}`.

### Composition and shell properties

`UsageForecast` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-series-1`, `--arc-series-2`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-secondary`, `--arc-warning`

## Motion

- Pill buttons and budget tiles transition smoothly on interaction, while `DrawingSurface` updates the forecast line color, red overage zone, and horizontal budget threshold immediately via `PaintVersion` (`HashCode.Combine(budget, overage > 0, totalDays, maxY)`).
- Honors `ArcThemeManager.MotionLevel`: **Full** animates button and tile transitions; **Reduced** limits transitions to short opacity fades; **Off** snaps immediately.

## Accessibility and keyboard

- The header `SegmentedControl` supports left/right arrow navigation between `Compute hrs`, `AI tokens (M)`, and `Egress GB`.
- The `−5%` and `+5%` step buttons and `0–100` budget `Slider` provide complete keyboard control over the budget threshold.
- Overage status and alert states never rely on color alone: tiles explicitly state `"Crosses budget on Day {N}"` or `"Stays within budget"`, and alert badges append `"Triggered"`, `"Will trigger"`, or `"Safe"`.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces metric switches and budget threshold steps.

## API reference

Public properties on `UsageForecast`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Usage & budget forecast"` | Primary title displayed in the header bar. |
| `Subtitle` | `string` | `"Measured cycle usage plus dashed forecast band. Adjust the budget ceiling to test overage alerts."` | Secondary descriptive text displayed beneath the title. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Usage meter](/arc/usage-meter): Compact single-meter quota progress bar and threshold badge for billing cards.
- [Revenue explorer](/arc/revenue-explorer): Stacked monthly recurring revenue layers with range presets and a crosshair scrubber.
- [Metric explorer](/arc/metric-explorer): Selectable KPI cards paired with range windows and prior-period overlays.
- [KPI drilldown](/arc/kpi-drilldown): Expandable KPI cards with trend charts and dimension breakdowns.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/UsageForecast.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
