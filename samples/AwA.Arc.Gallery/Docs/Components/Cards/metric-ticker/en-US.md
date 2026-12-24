---
title: "Metric ticker"
summary: "Horizontal KPI telemetry strip with clickable metric cells, colored delta pills, hover pause, and optional UIClock-driven auto-rotation."
---

<Demo name="Interactive KPI telemetry strip" />

## When to use

`MetricTicker` condenses several live KPIs into a single horizontal strip (`Role.Region`) separated by subtle hairlines. Each `MetricTickerItem` renders as an interactive button cell showing the metric label, a `tabular-nums` value, and a directional delta pill whose color and arrow reflect `Change` (or a custom `ChangeText` override). When `AutoRotate` is enabled, `MetricTicker` advances the leading offset on `UIClock` and glides reordered cells into position with zero-rebuild 2D FLIP motion.

- **Page headers and operations bars**: Surface `"ARR"`, `"P99 Latency"`, `"Error Rate"`, `"Active Users"`, and `"Cache Hit"` across a compact top band without pushing primary charts below the fold.
- **Interactive telemetry drilldowns**: Attach `OnItemClick` so clicking or activating any metric cell opens a detail toast, switches a chart series, or selects an inspected metric.
- **Rotating status strips with hover safety**: Turn on `AutoRotate="true"` for wallboards or live monitoring consoles while keeping `PauseOnHover="true"` (default) so moving the pointer over a cell freezes rotation for comfortable reading.
- **Basis-point and custom-unit deltas**: Pass `ChangeText` (such as `"+2 bps"`, `"+22 vs last wk"`, or `"+1.8 pts"`) while keeping numeric `Change` for positive/negative styling.

## When not to use

- **One headline figure with subtext and an inline sparkline**: Use [Metric card](/arc/metric-card), which gives a single KPI prominent display typography and a dedicated footer slot.
- **Historical trend curves over many intervals**: Use [Sparkline](/arc/sparkline) or [Line chart](/arc/line-chart); a ticker shows only the latest reading and delta.
- **Proportional parts of a single total**: Use [Split bar](/arc/split-bar) when segments sum to 100% of a shared budget or capacity.
- **Urgent alerts or blocking notices**: Use [Alert](/arc/alert) or [Toast](/arc/toast) when an anomaly requires immediate user action.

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

<MetricTicker Items="@metrics"
              AutoRotate="true"
              IntervalMs="3000"
              PauseOnHover="true"
              OnItemClick="@InspectMetric" />

@code {
    IReadOnlyList<MetricTickerItem> metrics =>
    [
        new("arr", "ARR", "$4.82M", +12.4),
        new("p99", "P99 Latency", "24ms", -8.1),
        new("err", "Error Rate", "0.02%", -0.4),
        new("dau", "Active Users", "84.2k", +5.7),
    ];

    void InspectMetric(MetricTickerItem item)
    {
        // Open detail drawer or update selected metric
    }
}
```

### C# component usage

```csharp
using AwA.Arc;

var ticker = new MetricTicker
{
    AutoRotate = true,
    IntervalMs = 2800,
    PauseOnHover = true,
    Items =
    [
        new("arr", "ARR", "$4.82M", +12.4),
        new("p99", "P99 Latency", "24ms", -8.1),
        new("err", "Error Rate", "0.02%", -0.4),
        new("dau", "Active Users", "84.2k", +5.7),
        new("hit", "Cache Hit", "96.4%", +1.9),
    ],
    OnItemClick = item => InspectMetric(item),
};
```

### Anatomy

`MetricTicker` renders a horizontally scrollable panel (`flex w-full items-center gap-1 overflow-x-auto rounded-panel border border-border bg-surface px-2 py-1.5 shadow-resting divide-x divide-border-subtle`) with `Role.Region` and `AriaLabel="Metric ticker"`:

1. **Cell button (`data-slot="arc-metric-ticker-cell"`)**: Each `MetricTickerItem` renders as a `<button type="button">` (`data-item-id="{item.Id}"`) with hover background (`hover:bg-surface-muted/70`) and focus-visible ring.
2. **Label**: Compact secondary label (`text-xs font-medium text-secondary`).
3. **Value**: Semibold `tabular-nums` metric figure (`text-sm font-semibold tabular-nums text-foreground`).
4. **Delta pill**: Compact pill (`rounded-pill px-2 py-0.5 text-[11px] font-medium`) rendering `ArcIcons.TrendingUp` when `Change > 0`, `ArcIcons.TrendingDown` when `Change < 0`, or a neutral pill with no icon when `Change == 0`.

### Auto-rotation and `PauseOnHover`

`AutoRotate` defaults to `false` so strips never schedule background timers unexpectedly. When `AutoRotate="true"` and `Items.Count > 1`, `MetricTicker` schedules a `UIClock` timer at `Math.Max(300, IntervalMs)` milliseconds and advances `data-offset` by one item per tick. When `PauseOnHover="true"` (the default), pointer entry sets `data-paused="true"` and cancels the pending timer until the pointer leaves.

## Examples

### Custom delta labels

Override `ChangeText` on `MetricTickerItem` when displaying basis-point, absolute count, or percentage-point deltas while keeping numeric `Change` to drive the pill's success/danger tone and arrow direction.

<Demo name="Custom delta labels" />

```xml
@using AwA.Arc

<MetricTicker Items="@customDeltas" class="w-full max-w-[600px]" />

@code {
    IReadOnlyList<MetricTickerItem> customDeltas =>
    [
        new("uptime", "Global SLO", "99.99%", +0.02, "+2 bps"),
        new("deploys", "Weekly deploys", "148", +18.0, "+22 vs last wk"),
        new("cache", "Edge cache hit", "94.6%", +1.8, "+1.8 pts"),
    ];
}
```

```csharp
var customTicker = new MetricTicker
{
    Class = "w-full max-w-[600px]",
    Items =
    [
        new("uptime", "Global SLO", "99.99%", +0.02, "+2 bps"),
        new("deploys", "Weekly deploys", "148", +18.0, "+22 vs last wk"),
        new("cache", "Edge cache hit", "94.6%", +1.8, "+1.8 pts"),
    ],
};
```

## Design tokens

Tokens referenced by `MetricTicker`:

`--arc-background`, `--arc-surface`, `--arc-surface-muted`, `--arc-foreground`, `--arc-secondary`, `--arc-border`, `--arc-border-subtle`, `--arc-success`, `--arc-success-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-focus-ring`, `--arc-shadow-resting`, `--arc-radius-panel`, `--arc-radius-control`, `--arc-radius-pill`

## Motion

- Uses `LayoutFlipAnimator` (`ArcMotionPresets.Smooth`) so rotating cells glide smoothly to their updated horizontal slot with zero per-frame VDOM rebuilds, keyed by `MetricTickerItem.Id`.
- Drives rotation scheduling through AwAUI's `UIClock`, keeping timers deterministic across desktop, browser, and headless test runs and cleaning up in `OnUnmount`.
- Honors `ArcThemeManager.MotionLevel`: **Full** runs `UIClock` rotation with smooth 2D FLIP gliding; **Reduced** steps rotation without spatial FLIP sliding; **Off** stops `AutoRotate` timers and snaps positions immediately.

## Accessibility and keyboard

- Root container exposes `Role.Region` with a default `AriaLabel` of `"Metric ticker"` (override via `Rest` if multiple tickers appear on one page).
- Each metric cell renders as a native `<button type="button">` with `focus-visible:ring-2 focus-visible:ring-focus-ring`, allowing `Tab` / `Shift+Tab` navigation and `Enter` / `Space` activation of `OnItemClick`.
- Trend arrow SVGs carry `aria-hidden="true"` and `pointer-events-none`, while `Change` / `ChangeText` values retain explicit numeric signs (`"+"` / `"-"`) so direction never depends solely on color.
- Preserves semantic contrast via OKLCH theme tokens across Light, Dark, and High Contrast appearances.

## API reference

Public properties and callbacks on `MetricTicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<MetricTickerItem>` | `[]` | Ordered list of metric entries rendered across the ticker strip. |
| `AutoRotate` | `bool` | `false` | Enables `UIClock`-driven rotation across cells when `Items.Count > 1` and motion is not `Off`. |
| `IntervalMs` | `int` | `3000` | Rotation interval in milliseconds when `AutoRotate` is enabled (clamped to a minimum of `300` ms). |
| `PauseOnHover` | `bool` | `true` | Pauses automatic rotation while the pointer hovers over the ticker strip. |
| `OnItemClick` | `Action<MetricTickerItem>?` | `null` | Callback invoked with the clicked or keyboard-activated `MetricTickerItem`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the ticker container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element (for example custom `aria-label`). |

## Supporting types

### `MetricTickerItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable key used for FLIP layout tracking and the cell's `data-item-id` attribute. |
| `Label` | `string` | `—` | Short metric name displayed at the leading edge of the cell. |
| `Value` | `string` | `—` | Pre-formatted primary figure rendered in `tabular-nums` typography. |
| `Change` | `double` | `0.0` | Numeric delta driving pill color, trend arrow direction, and default percentage formatting when `ChangeText` is `null`. |
| `ChangeText` | `string?` | `null` | Optional custom delta string (such as `"+2 bps"`) overriding the auto-formatted percentage label. |

## Related

- [Metric card](/arc/metric-card): Single KPI showcase tile with display figure, trend delta pill, icon badge, and footer slot.
- [Card](/arc/card): Modular surface container with `CardHeader`, `CardTitle`, `CardDescription`, `CardContent`, and `CardFooter` slots.
- [Sparkline](/arc/sparkline): Compact inline trend line for recent time-series movement.
- [Split bar](/arc/split-bar): Segmented horizontal bar showing proportional parts of a single total.
- [Live visitors](/arc/live-visitors): Real-time active visitor summary card for analytics pages.

## Source

- `src/AwA.Arc.Primitives/Cards/MetricTicker.cs`
- NuGet package: `AwAUI.Arc`
