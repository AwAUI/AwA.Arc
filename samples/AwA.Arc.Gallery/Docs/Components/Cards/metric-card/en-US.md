---
title: "Metric card"
summary: "KPI showcase tile with bold tabular numerals, a directional trend delta pill, an optional corner icon badge, and a divider-separated footer slot."
---

<Demo name="Default" />

## When to use

`MetricCard` is the KPI summary tile for dashboards and operational overview pages. It pairs a muted metric label and optional corner icon badge at the top with a bold `tabular-nums` display figure, a color-coded trend delta pill, explanatory comparison subtext, and an optional hairline-separated `Footer` slot (such as a [Sparkline](/arc/sparkline)). Arranging three to four `MetricCard` tiles in a responsive grid gives teams an immediate snapshot before drilling into charts or tables.

- **SaaS and revenue overview rows**: Display headline figures such as `"$48,210"`, `"1,204"`, or `"99.98%"` with period context (`"vs last month"`, `"Last 30 days"`) in `Subtext`.
- **Service health and latency monitoring**: Pair uptime or `p95 latency` readouts with directional `Delta` pills and `ArcIcons.Activity` or `ArcIcons.Clock` corner badges.
- **Inline trend context with `Footer`**: Embed a compact [Sparkline](/arc/sparkline) beneath the main figure to show recent directional movement without dedicating a full chart card.
- **Usage and billing snapshots**: Surface month-to-date consumption, active seats, or conversion rates across uniform grid columns.

## When not to use

- **The full time-series shape matters more than the latest figure**: Use [Sparkline](/arc/sparkline) or [Line chart](/arc/line-chart) when axes, multi-series comparisons, or detailed point tooltips are the primary goal.
- **A bare animated figure inside running copy**: Use [Animated counter](/arc/animated-counter) when you need a standalone rolling number without card framing.
- **Progress against a hard quota or limit**: Use [Usage meter](/arc/usage-meter) to visualize consumed vs. remaining capacity on a progress track.
- **Live rotating horizontal telemetry strips**: Use [Metric ticker](/arc/metric-ticker) when several compact KPIs belong in a single horizontal strip with clickable cells and optional auto-rotation.
- **General content cards with headers, copy, and action footers**: Use [Card](/arc/card), or [Table](/arc/table) when comparing many records across aligned columns.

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

<div class="grid w-full grid-cols-1 gap-4 md:grid-cols-3">
    <MetricCard Label="Uptime"
                Value="99.98%"
                Delta="+0.02%"
                DeltaPositive="true"
                Subtext="Last 30 days"
                Icon="@ArcIcons.Activity" />
    <MetricCard Label="Orders"
                Value="1,204"
                Delta="+12%"
                DeltaPositive="true"
                Subtext="vs last week"
                Icon="@ArcIcons.DollarSign"
                Footer="@ordersSparkline" />
    <MetricCard Label="p95 latency"
                Value="182 ms"
                Delta="-8%"
                DeltaPositive="false"
                Subtext="vs yesterday"
                Icon="@ArcIcons.Clock" />
</div>

@code {
    Node ordersSparkline => new Sparkline
    {
        Values = [820, 910, 870, 990, 1040, 1010, 1204],
        Width = 180f,
        Height = 30f,
    };
}
```

### C# component usage

```csharp
using AwA.Arc;

var ordersCard = new MetricCard
{
    Label = "Orders",
    Value = "1,204",
    Delta = "+12%",
    DeltaPositive = true,
    Subtext = "vs last week",
    Icon = ArcIcons.DollarSign,
    Footer = new Sparkline
    {
        Values = [820, 910, 870, 990, 1040, 1010, 1204],
        Width = 180f,
        Height = 30f,
    },
};
```

### Anatomy

`MetricCard` renders a rounded surface container (`flex flex-col gap-3 rounded-panel border border-border bg-surface p-5 shadow-resting`) with `data-slot="arc-metric-card"`:

1. **Header row (`Label` and `Icon`)**: `Label` renders at `text-sm font-medium text-secondary`; an optional `Icon` sits inside a `size-9` (`36 px`) `bg-surface-muted` corner badge aligned to the trailing edge.
2. **Value row (`Value` and `Delta`)**: `Value` renders in `text-3xl font-bold leading-none tracking-tight text-foreground tabular-nums`, aligned on baseline with the `Delta` pill (`data-slot="arc-metric-delta"`).
3. **Delta pill (`Delta` and `DeltaPositive`)**: Pill badge (`rounded-pill px-2.5 py-0.5 text-xs font-semibold`) displaying an optional trend glyph (`ArcIcons.TrendingUp` or `ArcIcons.TrendingDown`) and `tabular-nums` delta text.
4. **Subtext (`Subtext`)**: Optional comparison line (`text-xs leading-relaxed text-muted`) beneath the value row.
5. **Footer (`Footer`)**: Optional slot (`mt-1 border-t border-border-subtle pt-3 text-xs text-secondary`) separated by a subtle top border, commonly hosting a [Sparkline](/arc/sparkline) or status summary.

### Delta semantics (`DeltaPositive`)

`DeltaPositive` controls both the color token and directional icon of the delta pill independently of the raw `Delta` string:

| `DeltaPositive` | Pill style | Trend icon | Typical meaning |
| --- | --- | --- | --- |
| `true` | `bg-success-subtle text-success` | `ArcIcons.TrendingUp` | Positive movement (e.g., `+12%` revenue or uptime) |
| `false` | `bg-danger-subtle text-danger` | `ArcIcons.TrendingDown` | Downward or adverse change (e.g., `-8%`) |
| `null` | `bg-surface-muted text-secondary` | None | Neutral context or informational delta (`"0.0%"`, `"Stable"`) |

Because `Value` and `Delta` are pre-formatted strings, you control currency symbols, units (`" ms"`, `"%"`), decimal precision, and sign prefixes directly in your formatting layer.

### Content guidelines

- **Label**: Keep labels short and noun-based (`"Uptime"`, `"Orders"`, `"p95 latency"`), and avoid repeating the unit in `Label` when `Value` already displays it.
- **Subtext**: Always state the comparison window (`"Last 30 days"`, `"vs last week"`) so figures are never read out of context.
- **Row consistency**: Keep three to four cards per grid row with consistent decimal precision across sibling tiles.

## Design tokens

Tokens referenced by `MetricCard`:

`--arc-background`, `--arc-surface`, `--arc-surface-muted`, `--arc-foreground`, `--arc-secondary`, `--arc-muted`, `--arc-border`, `--arc-border-subtle`, `--arc-success`, `--arc-success-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-shadow-resting`, `--arc-radius-panel`, `--arc-radius-control`, `--arc-radius-pill`

## Motion

- `MetricCard` itself renders a stationary surface layout so KPI rows stay aligned and scannable as data updates.
- When you place an animated visual inside `Footer` (such as [Sparkline](/arc/sparkline)) or [Animated counter](/arc/animated-counter), that child component honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, or `Off`) independently.

## Accessibility and keyboard

- `MetricCard` is a non-interactive display container and takes no keyboard focus, so `Tab` moves cleanly past KPI rows to interactive filters, buttons, or tables.
- Both the optional `Icon` badge and the `Delta` trend arrow (`ArcIcons.TrendingUp` / `ArcIcons.TrendingDown`) carry `aria-hidden="true"` and `pointer-events-none`. Include explicit signs (`"+"` / `"-"`) in `Delta` text so direction never relies on color or icon shape alone.
- Uses `tabular-nums` on `Value` and `Delta` for steady column alignment and clear OKLCH contrast across Light, Dark, and High Contrast appearances.

## API reference

Public properties on `MetricCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string?` | `null` | Metric title displayed at the top of the card in muted secondary typography. |
| `Value` | `string?` | `null` | Primary pre-formatted metric figure rendered in bold `tabular-nums` display type. |
| `Delta` | `string?` | `null` | Optional trend delta text (for example `"+12%"` or `"-8%"`) rendered inside a rounded pill next to `Value`. |
| `DeltaPositive` | `bool?` | `null` | Controls delta pill tone and icon: `true` for success + `TrendingUp`, `false` for danger + `TrendingDown`, `null` for neutral without icon. |
| `Subtext` | `string?` | `null` | Optional explanatory comparison text rendered beneath the value row. |
| `Icon` | `SvgDocument?` | `null` | Optional Lucide SVG glyph displayed inside a `36 px` muted badge in the top-right corner. |
| `Footer` | `Node?` | `null` | Optional bottom slot separated by a subtle hairline top border (such as a `Sparkline`). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root card container. |

## Related

- [Card](/arc/card): Modular surface container with `CardHeader`, `CardTitle`, `CardDescription`, `CardContent`, and `CardFooter` slots.
- [Metric ticker](/arc/metric-ticker): Horizontal KPI telemetry strip with clickable cells and optional `UIClock` auto-rotation.
- [Sparkline](/arc/sparkline): Compact inline trend chart often placed in `MetricCard.Footer`.
- [Animated counter](/arc/animated-counter): Standalone rolling numeric counter without card chrome.
- [Metrics dashboard](/arc/metrics-dashboard): Complete dashboard layout combining KPI rows with charts and filters.

## Source

- `src/AwA.Arc.Primitives/Cards/MetricCard.cs`
- NuGet package: `AwAUI.Arc`
