---
title: "AI insight card"
summary: "A dashboard card where an assistant explains why a metric moved: KPI headline with Sparkline and LineChart, impact-weighted likely drivers you can select, and a tailored suggested next step."
---

<Demo name="AI insight card" />

## When to use

`AiInsightCard` sits inside analytics dashboards alongside headline metrics to explain why a number moved and what action to take next. It combines a rolling metric summary card with an embedded `Sparkline`, a full-width `LineChart`, selectable likely-driver cards with percentage impact bars, and a **Suggested next step** action banner whose recommendation and trigger update dynamically based on the chosen driver.

- **Anomaly investigation on dashboards**: turn a sudden MRR acceleration or active-user drop into an immediate visual explanation instead of raw chart guesswork.
- **Executive and weekly metric reviews**: pair the 10-day trend curve with ranked, evidence-backed drivers (`+48%`, `+34%`, `+18%` of lift).
- **Human-in-the-loop remediation**: let operators click a driver to inspect its specific evidence and trigger or queue the corresponding follow-up action (`Send expansion check-in`, `Pin annual banner in billing`, `Schedule QBR prep`).

## When not to use

- **Plain KPI tiles without narrative explanation**: use [Metric card](/arc/metric-card) or [Sparkline](/arc/sparkline) when numbers speak for themselves.
- **Multi-chart metric drilldowns across dimensions**: use [KPI drilldown](/arc/kpi-drilldown) or [Metrics dashboard](/arc/metrics-dashboard).
- **Interactive multi-question Q&A about data**: use [Ask your data](/arc/ask-your-data) or [AI chat](/arc/ai-chat).

## Usage

Install `AwAUI.Arc.Blocks.Ai` and register Arc theme tokens and AI block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<div class="mx-auto max-w-3xl">
    <AiInsightCard Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var insightCard = new AiInsightCard
{
    Class = "max-w-3xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("AiInsightCard");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: displays the trending-up glyph, `"AI insight · Net new MRR"` title, anomaly summary subtitle, and a success `Badge` (`"+36.3% anomaly"`).
- **KPI and trend summary**: shows the rolling 10-day MRR figure (`"$289,000"`), period delta (`"+$77K vs prior window"`), highlighted stretch caption, and an inline `Sparkline` (`180x48`, area + end dot).
- **Full `LineChart`**: renders the 10-day `Net MRR ($K)` series (`Mon` through `Today`) with area fill and point dots across the card width.
- **Likely drivers list**: renders three selectable driver cards (`Self-serve team upgrades`, `Annual billing toggle adoption`, `Enterprise renewal expansion`), each showing its title, tabular percentage impact, `BlockParts.ProgressBar` meter, and supporting evidence; clicking a card updates the active driver and resets the next-step button state.
- **Suggested next step banner**: displays the active driver's `NextStepDetail` and action button (`Send expansion check-in`, etc.), which switches from **Primary** to **Secondary** (`"Queued"`) upon activation.

### Composition and shell properties

`AiInsightCard` wraps `BlockParts.Shell("arc-block-ai-insight-card", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Driver cards use `.arc-ai-card` (`160ms` border, background, and shadow transitions); impact progress bars use `.arc-block-bar` (`320ms` smooth width transitions).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** falls back to `120ms` opacity fades without spatial transforms, and **Off** disables transitions immediately.

## Accessibility and keyboard

- **Live status announcements**: uses `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce queued next-step actions (`"Triggered action: ..."`).
- **Focus rings & button semantics**: each likely driver renders as a native `<button type="button">` with `focus-visible:ring-2 focus-visible:ring-focus-ring`; numeric figures use `tabular-nums` for stable layout.
- **Keyboard flow**: `Tab` moves across driver cards and the **Suggested next step** action button; `Enter` or `Space` selects a driver or queues its suggested action.

## Responsive behavior

- The KPI summary header and **Suggested next step** banner use `flex-wrap` so the `Sparkline` and action button wrap cleanly beneath the text on compact viewports.
- The `LineChart` applies `Class = "w-full"` to scale cleanly across narrow cards and wide dashboard columns.

## API reference

Public properties and callbacks on `AiInsightCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [KPI drilldown](/arc/kpi-drilldown): Interactive KPI tiles that expand into multi-dimension breakdown charts.
- [Metrics dashboard](/arc/metrics-dashboard): Full analytics workspace screen combining multiple KPI cards and charts.
- [Metric card](/arc/metric-card): Compact single-metric KPI tile without AI narrative drivers.
- [Line chart](/arc/line-chart): Standalone time-series line and area chart primitive.
- [Ask your data](/arc/ask-your-data): Natural-language query interface for exploring dataset tables and charts.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiInsightCard.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
