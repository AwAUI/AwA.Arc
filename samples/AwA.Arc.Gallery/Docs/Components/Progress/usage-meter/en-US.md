---
title: "Usage meter"
summary: "Quota utilization bar that shifts automatically across accent, warning, and danger thresholds with compact or byte-formatted readouts."
---

<Demo name="Storage" />

## When to use

`UsageMeter` displays current consumption against a fixed capacity (`Used` vs. `Total`) and shifts its semantic tone automatically when utilization crosses `WarningThreshold` (default `0.75`) and `DangerThreshold` (default `0.90`). It composes a header row (`Label`, formatted `Used / Total` summary, and rolling percentage via `ArcRollingDigits`) above a medium [Progress](/arc/progress) track.

- **Cloud storage and artifact caches**: enable `FormatBytes="true"` so `Used` and `Total` automatically format through `ArcFormatting.Bytes` (`KB`, `MB`, `GB`, `TB`).
- **API request and compute-minute quotas**: pass a short `Unit` suffix such as `"req"` or `"min"` so values format cleanly via `ArcFormatting.Compact` (for example `420K / 1M req`).
- **Billing and tenant plan pages**: stack multiple `UsageMeter` rows so workspace owners can spot healthy (`Accent`), nearly full (`Warning`), and critical (`Danger`) quotas at a glance.
- **Custom alert thresholds**: lower `WarningThreshold` (such as `0.60`) for slow-to-provision resources that require earlier upgrade warnings.

## When not to use

- **Tasks moving toward completion**: use [Progress](/arc/progress) for uploads, imports, or builds where `100%` means finished rather than an exhausted allowance.
- **Comparing categories with no upper limit**: use [Bar chart](/arc/bar-chart) or [Donut chart](/arc/donut-chart) when comparing shares or totals without a hard cap.
- **Single headline dashboard KPIs**: use [Gauge](/arc/gauge) or [Metric card](/arc/metric-card) for scorecards, uptime, or trend deltas.
- **Dozens of cost centers or breakdowns**: use [Treemap](/arc/treemap) or a sortable [Table](/arc/table) when users need to inspect many individual line items.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<UsageMeter Label="Cloud storage"
            Used="@(62L * 1024 * 1024 * 1024)"
            Total="@(100L * 1024 * 1024 * 1024)"
            FormatBytes="true" />
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var apiQuota = new UsageMeter
{
    Label = "API Requests",
    Used = 810_000,
    Total = 1_000_000,
    Unit = "req",
    WarningThreshold = 0.75,
    DangerThreshold = 0.90,
};
```

### Threshold Tiers

At rest (`ratio < WarningThreshold`), the bar and percentage badge render in the default `Accent` / secondary styling. Once `used / total >= WarningThreshold` (default `75%`), the tone transitions to `ProgressTone.Warning` (`text-warning`); at `>= DangerThreshold` (default `90%`), it transitions to `ProgressTone.Danger` (`text-danger`).

<Demo name="Threshold Tiers" />

### Anatomy and formatting

1. **Header row**: places `Label` on the left (`text-sm font-medium text-foreground`) and a right-aligned `tabular-nums` cluster showing the formatted `Used / Total` summary beside an `ArcRollingDigits` percentage readout (`{0:0}%`).
2. **Formatting modes**:
   - `FormatBytes="true"`: rounds `Used` and `Total` to `long` bytes and formats via `ArcFormatting.Bytes`.
   - `FormatBytes="false"` (default): formats via `ArcFormatting.Compact` and appends `Unit` when non-empty.
3. **Progress bar**: delegates rendering to `Progress` (`Max = 100`, `Size = ControlSize.Medium`, `Tone = resolvedTone`), inheriting smooth `width` and `background-color` transitions.
4. **Root attributes**: sets `data-slot="arc-usage-meter"` and `data-tone="accent"|"warning"|"danger"` on the outer flex column (`Class` merges onto the root).

### Best practices

- **Keep `Used` and `Total` in the same unit**: pass both values in bytes when `FormatBytes="true"`, or both in the unit specified by `Unit`.
- **Use a short `Unit` noun**: concise suffixes like `"req"`, `"min"`, or `"seats"` prevent header crowding on narrower cards.
- **Pair danger tiers with an action**: when a meter crosses `DangerThreshold`, place an adjacent action button (such as `Upgrade plan` or `Manage cache`) below or beside the meter.

## Motion

- **Percentage digit roll**: `ArcRollingDigits` animates percentage readout updates smoothly when `Used` or `Total` changes, respecting `ArcThemeManager.MotionLevel`.
- **Track fill and tone transition**: the underlying `Progress` fill transitions `width` and semantic `background-color` over `717 ms` (`--ease-arc-smooth`) as utilization crosses `WarningThreshold` or `DangerThreshold`.

## Accessibility and keyboard

- **Progressbar semantics**: the underlying `Progress` track exposes `role="progressbar"` with `aria-valuemin="0"`, `aria-valuemax="100"`, and `aria-valuenow` set to the computed utilization percentage.
- **Non-color cues**: threshold transitions are reinforced by both the numerical `Used / Total` summary and percentage readout (`text-warning`, `text-danger`, `data-tone`) rather than relying on bar color alone.
- **Read-only meter**: `UsageMeter` is non-focusable and takes no keyboard input; keep plan management or upgrade buttons in the surrounding card's `Tab` order.

## API reference

Public properties on `UsageMeter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string?` | `null` | Resource name displayed at the top-left of the header row. |
| `Used` | `double` | `0` | Current consumed quantity (clamped at `>= 0`; `NaN` treated as `0`). |
| `Total` | `double` | `100` | Total available capacity (falls back to `1` when non-positive). |
| `Unit` | `string?` | `null` | Optional unit suffix appended when `FormatBytes` is `false` (for example `"req"`, `"min"`). |
| `FormatBytes` | `bool` | `false` | When `true`, formats `Used` and `Total` with `ArcFormatting.Bytes` (`KB`, `MB`, `GB`). |
| `WarningThreshold` | `double` | `0.75` | Utilization ratio (`0..1`) at or above which the meter switches to `Warning` tone. |
| `DangerThreshold` | `double` | `0.9` | Utilization ratio (`0..1`) at or above which the meter switches to `Danger` tone. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root container. |

## Related

- [Progress](/arc/progress): Linear determinate and indeterminate progress bar for bounded tasks.
- [Progress ring](/arc/progress-ring): Circular progress indicator for compact slots.
- [Gauge](/arc/gauge): 270-degree KPI dial with custom threshold bands.
- [Metric card](/arc/metric-card): Headline metric card with delta and trend indicator.
- [Bar chart](/arc/bar-chart): Compare uncapped categories side by side.

## Source

- `src/AwA.Arc.Primitives/Progress/UsageMeter.cs`
- NuGet package: `AwAUI.Arc`
