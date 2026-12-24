---
title: "Metric card"
summary: "KPI showcase tile with display metric, trend delta pill and optional sparkline footer."
---

<Demo name="Default" />

## When to use

`MetricCard` — KPI showcase tile with display metric, trend delta pill and optional sparkline footer.

- Use when you need KPI showcase tile with display metric, trend delta pill and optional sparkline footer.
- **Structured content grouping**: frame settings sections, summaries, and entity previews with consistent padding and elevation.
- **KPI and telemetry rows**: surface headline metrics, trend deltas, and live strips at the top of dashboards.
- **Helpful zero-data states**: turn empty tables or search misses into clear next steps with a focused call to action.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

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
    <MetricCard Label="Uptime" Value="99.98%" Delta="+0.02%" DeltaPositive="true" Subtext="Last 30 days" Icon="@ArcIcons.Activity" />
    <MetricCard Label="Orders" Value="1,204" Delta="+12%" DeltaPositive="true" Subtext="vs last week" Icon="@ArcIcons.DollarSign" Footer="@ordersSparkline" />
    <MetricCard Label="p95 latency" Value="182 ms" Delta="-8%" DeltaPositive="false" Subtext="vs yesterday" Icon="@ArcIcons.Clock" />
</div>

@code {
    Node ordersSparkline => new Sparkline { Values = [820, 910, 870, 990, 1040, 1010, 1204], Width = 180f, Height = 30f };
}
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `MetricCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Delta` | `string?` | `null` | Trend delta label rendered inside a rounded pill next to Value. |
| `DeltaPositive` | `bool?` | `null` | true = success pill + TrendingUp, false = danger + TrendingDown, null = neutral. |
| `Icon` | `SvgDocument?` | `null` | Optional top-right Lucide icon badge. |
| `Label` | `string?` | `null` | Metric title rendered in muted secondary typography. |
| `Subtext` | `string?` | `null` | Optional explanatory subtext beneath the figure. |
| `Value` | `string?` | `null` | Primary formatted figure rendered in bold tabular numerals. |
| `Footer` | `Node?` | `null` | Optional bottom slot separated by a subtle hairline divider (e.g. Sparkline). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root card. |

## Related

- [Card](/arc/card): Modular Arc surface container with Header, Title, Description, Content and Footer slots.
- [Metric ticker](/arc/metric-ticker): Horizontal KPI telemetry strip with colored delta pills and optional auto-rotation.
- [Empty state](/arc/empty-state): Centered zero-data placeholder with muted icon badge, guidance and primary CTA.

## Source

- `src/AwA.Arc.Primitives/Cards/MetricCard.cs`
- NuGet package: `AwAUI.Arc`
