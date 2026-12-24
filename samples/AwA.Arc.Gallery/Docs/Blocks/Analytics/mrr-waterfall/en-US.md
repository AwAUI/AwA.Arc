---
title: "MRR waterfall"
summary: "A recurring-revenue bridge from Starting to Ending MRR: seven floating waterfall steps (Starting, New, Expansion, Reactivation, Contraction, Churn, Ending), period and unit ($ USD / % of Start) switches, and a side panel listing the contributing accounts behind any selected bar."
---

<Demo name="MRR waterfall" />

## When to use

`MrrWaterfall` explains exactly how monthly recurring revenue moved from the beginning of a period to the close. The opening and closing bars anchor at zero (`--arc-series-1`), while intermediate movement bars float cumulatively from step to step—rising in `--arc-success` for `New`, `Expansion`, and `Reactivation`, and stepping down in `--arc-danger` for `Contraction` and `Churn`—paired with a live side panel detailing the customer accounts behind whichever bar is selected.

- **Board and finance revenue bridges**: Present `Starting MRR`, `Net movement`, and `Ending MRR` headline tiles above a 7-step bridge that links each dollar movement directly to named customer logos.
- **Period and relative-scale comparisons**: Switch between `Q2 2026`, `Q1 2026`, and `Trailing 12M`, and toggle between `$ USD` and `% of Start` to compare waterfall proportions across periods of different scale.
- **Customer-success & RevOps drilldowns**: Select `Churn` or `Contraction` to inspect why revenue left, or select `Expansion` to review which accounts added seats or upgraded tiers.

## When not to use

- **Multi-month stacked trends over time**: Use [Revenue explorer](/arc/revenue-explorer) when you want to see New, Expansion, and Churn month by month over 3–18 months rather than a single-period bridge.
- **Single-account health and renewal risks**: Use [Account health](/arc/account-health) when inspecting one customer's score trajectory, usage meters, and recovery plan.
- **Custom multi-dimensional cross-tabulation**: Use [Pivot builder](/arc/pivot-builder) when aggregating sales facts by arbitrary row/column dimensions.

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

<MrrWaterfall Title="Quarterly recurring revenue bridge"
              Subtitle="Switch periods or units and click any bridge bar to inspect contributing customer accounts."
              Class="w-full" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var waterfall = new MrrWaterfall
{
    Title = "Quarterly recurring revenue bridge",
    Subtitle = "Switch periods or units and click any bridge bar to inspect contributing customer accounts.",
    Class = "w-full",
};
```

## Anatomy and states

### Period/unit switches, floating bridge, and account panel

1. **Header bar**: Displays `Title`, `Subtitle`, and two `SegmentedControl` switches: Period (`Q2 2026`, `Q1 2026`, `Trailing 12M`) and Unit (`$ USD`, `% of Start`).
2. **Summary KPI strip**: Three `KpiTile` cards display `Starting MRR`, `Net movement` (signed currency plus signed percentage delta), and `Ending MRR`.
3. **Waterfall chart (`DrawingSurface`)** (`540f × 230f`, `style="width: 100%; height: 230px;"`): Computes running cumulative `(Low, High)` intervals across all 7 steps, draws four horizontal guide lines, renders dashed step connectors between consecutive bars, shades total bars in `--arc-series-1`, positive movements in `--arc-success`, and negative movements in `--arc-danger`, and strokes the selected step with `--arc-foreground` (`2px`). Hovering directly over a column on the canvas highlights it (`0.90` vs `0.72` opacity), and clicking any column selects that step and announces it via `BlockAnnouncer`.
4. **Step selector strip**: Seven pill-styled buttons directly beneath the chart (`grid-cols-2 sm:grid-cols-4 xl:grid-cols-7`) display each step's label and `$` or `% of Start` value so any bar can also be selected by keyboard or button click.
5. **Contributing accounts side panel** (`w-full lg:w-[290px]`): Lists every `MrrWaterfallAccount` behind the selected bar, showing account name, plan + note subtitle, and a `Success` or `Danger` delta `Badge`.

### Composition and shell properties

`MrrWaterfall` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-series-1`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Step selector buttons use `.arc-analytics-surface` transitions for border and background feedback, while `DrawingSurface` repaints cleanly whenever the selected step, hovered step, period, or unit changes (`PaintVersion`).
- Honors `ArcThemeManager.MotionLevel`: **Full** animates button and surface state changes; **Reduced** limits transitions to `120ms` opacity fades; **Off** snaps immediately.

## Accessibility and keyboard

- Every step selector button under the waterfall chart is a native `<button type="button">` with `aria-pressed="true"` or `"false"` and `focus-visible:ring-2 focus-visible:ring-focus-ring`.
- Both header `SegmentedControl` switches support left/right arrow navigation across periods and units (`$ USD` / `% of Start`).
- Positive and negative movements pair color with explicit `+`/`-` signs in both the step buttons and account delta badges.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces period changes and newly selected waterfall steps with their formatted values.

## API reference

Public properties on `MrrWaterfall`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"MRR waterfall"` | Primary title displayed in the header bar. |
| `Subtitle` | `string` | `"Bridge from starting MRR to ending MRR. Select any bar to inspect contributing accounts."` | Secondary descriptive text displayed beneath the title. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `MrrWaterfallStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique step key (`"start"`, `"new"`, `"expansion"`, `"reactivation"`, `"contraction"`, `"churn"`, `"end"`). |
| `Label` | `string` | `—` | Step name displayed on the selector button and side panel header. |
| `AmountUsd` | `double` | `—` | Dollar value for the step (positive for inflows/totals, negative for contraction/churn). |
| `IsTotal` | `bool` | `—` | When `true`, anchors the bar at zero (`Starting` and `Ending`) rather than floating from the previous step. |
| `Accounts` | `IReadOnlyList<MrrWaterfallAccount>` | `—` | Contributing account records displayed in the side panel when this step is selected. |

### `MrrWaterfallAccount` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Account` | `string` | `—` | Customer account or cohort summary name. |
| `Plan` | `string` | `—` | Subscription tier or account count subtitle (for example, `"Enterprise"`). |
| `DeltaUsd` | `double` | `—` | Signed MRR change in USD attributed to this account. |
| `Note` | `string` | `—` | Short explanation of the expansion, contraction, or churn event. |

## Related

- [Revenue explorer](/arc/revenue-explorer): Stacked monthly recurring revenue explorer across New, Expansion, and Churn layers.
- [KPI drilldown](/arc/kpi-drilldown): Headline KPI cards with sparklines, trend charts, and dimension breakdowns.
- [Metric explorer](/arc/metric-explorer): Selectable KPI cards paired with range windows and prior-period overlays.
- [Account health](/arc/account-health): Single-customer renewal health card with usage meters, risks, and recovery playbooks.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/MrrWaterfall.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
