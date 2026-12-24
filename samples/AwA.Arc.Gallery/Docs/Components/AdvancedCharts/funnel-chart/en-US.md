---
title: "Funnel chart"
summary: "Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout."
---

<Demo name="Signup funnel" />

## When to use

`FunnelChart` shows how a cohort shrinks across ordered stages—and exactly where the largest drop-off occurs. Each stage displays its count, step-to-step retention, overall conversion from the first stage, and exit count, while optional flowing dots stream through the band and leave at each stage's real drop-off rate.

- **Signup and onboarding funnels**: Pinpoint which step—landing, account creation, email verification, or first action—loses the most new users.
- **Checkout and payment flows**: Track progression from cart to address to payment, and compare acquisition channels (`Search`, `Ads`, `Friends`) via `View` (`"total"`, `"split"`, or an isolated segment key).
- **Sales pipelines**: Follow deal counts from qualified lead to proposal to closed-won inside a reporting period.
- **Course completion and support workflows**: Measure stage-by-stage retention from enrollment to certificate or from chat open to resolved rating.

## When not to use

- **Unordered categories or non-sequential entries**: use [Bar chart](/arc/bar-chart).
- **Parts of one whole at a single point in time**: use [Donut chart](/arc/donut-chart) or [Treemap](/arc/treemap).
- **Conversion trends over continuous time**: use [Line chart](/arc/line-chart).
- **Exact lookups across many segments and dimensions**: use [Data grid](/arc/data-grid).
- **Metrics that grow from stage to stage** (such as cumulative revenue): `FunnelChart` caps each stage at the previous stage's value so retention never exceeds 100%; use [Bar chart](/arc/bar-chart) instead.

## Usage

Install `AwAUI.Arc.AdvancedCharts` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.AdvancedCharts
```

```csharp
ArcTheme.Register();
AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.AdvancedCharts

<FunnelChart Label="Quillpad signups this quarter"
             View="@_view"
             Orientation="FunnelOrientation.Auto"
             ShowControls="true"
             ShowLegend="true"
             Segments="@_segments"
             Stages="@_stages"
             OnActiveIndexChanged="@HandleActiveStageChanged"
             OnStageClick="@HandleStageClicked" />
```

### Imperative C# usage

```csharp
var chart = new FunnelChart
{
    Label = "Quillpad signups this quarter",
    View = "total",
    Segments =
    [
        new FunnelSegment("search", "Search"),
        new FunnelSegment("ads", "Ads"),
        new FunnelSegment("friends", "Friends"),
    ],
    Stages =
    [
        new FunnelStage("landing", "Opened the landing page", 5200, 3100, 1540),
        new FunnelStage("account", "Created an account", 3120, 1420, 1110),
        new FunnelStage("verified", "Verified their email", 1690, 640, 790),
        new FunnelStage("notebook", "Wrote a first note", 860, 260, 520),
        new FunnelStage("invite", "Invited a teammate", 410, 96, 332),
    ],
    ValueFormatter = v => v >= 1000 ? $"{v / 1000:0.#}k" : $"{v:0}",
    OnActiveIndexChanged = e => UpdateStageReadout(e),
};
```

## Examples

### Single series

When `Segments` is omitted, `FunnelChart` draws a single tapered band with optional `Unit` suffix (`"chats"`) and customizable `BandHeight` (such as `160 px`).

<Demo name="Single series" />

### Vertical orientation

Runs top to bottom with stage labels, counts, retention percentages, and drop-off readouts aligned beside each band row. `FunnelOrientation.Auto` switches to vertical automatically below `420 px`.

<Demo name="Vertical orientation" />

## Anatomy and states

### Anatomy

1. **Optional built-in controls (`ShowControls`)**: Renders view (`Total` / `Split` / segment keys) and flow toggle pills above the chart.
2. **Tapered conversion band**: Smoothly narrows between ordered `Stages`. When `Segments` are provided, `View = "split"` separates them with `SplitGap`, while setting `View` to a segment key rescales that segment to fill the band.
3. **Particle drop-off stream (`IsFlowEnabled` / `Flow`)**: Simulates up to 40 pooled `FunnelDot` particles (`FunnelFlowSim`) flowing through the band and exiting at each step according to its real drop-off proportion.
4. **Stage labels, retention & drop-off readouts**: Displays each stage's `Label`, formatted count, retention percentage from the previous stage, and drop-off delta with a downward arrow.
5. **Gliding highlight & tooltip (`ShowTooltip`)**: Hovering or focusing a stage glides a rounded highlight (`HighlightRadius`) and floating tabular tooltip showing count, step-to-step retention, overall retention from stage 0, and drop-off (plus per-segment breakdown in split view).

### Data rules, empty state & formatting

- A step cannot exceed the step before it: larger values are clamped to the previous step (per segment when `Segments` is configured), and negative or non-finite values count as `0`.
- When `Stages` is empty or the first stage of the active view is `0`, `FunnelChart` centers `EmptyLabel` (`"No data"`) and skips keyboard focus.
- Provide `ValueFormatter` to customize all numeric formatting; `Unit` appends after formatted counts when using the default formatter.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Keep stages to 3–6 clearly ordered steps with stable `Key` / `Id` values so view transitions morph cleanly.
- Limit `Segments` to 4 or fewer series so palette hues stay distinct and readable in split view.
- Leave `Orientation` at `FunnelOrientation.Auto` so narrow sidebars and mobile viewports switch smoothly to vertical layout below `420 px`.

## Motion

- **Band morphing & reveal**: Switching `View` or updating `Stages` morphs the band and `SplitGap` on a closed-form physical spring while numeric readouts roll in the direction of change; set `AnimateReveal = true` to swell the band out of its centerline on mount (`0.9 s`).
- **Dot stream & gliding highlight**: `FunnelFlowSim` advances pooled particles, the active column highlight, and the floating tooltip directly on `DrawingSurface` via `UIClock` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates band morphs, rolling numbers, and flowing dots; **Reduced** disables the particle stream and spatial movement; **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: The chart surface exposes `role="group"` with `aria-label` (combining `Label` and the active step readout) and `aria-live="polite"` updates for `Summary` and `Reading`.
- **Non-color cues**: Drop-off uses an explicit downward arrow with numeric count and retention uses percentages, so conversion insights never depend solely on segment color.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Focuses the funnel chart and selects the first stage (skipped when empty). |
| `ArrowRight` / `ArrowDown` | Moves focus to the next funnel stage and updates `Reading`. |
| `ArrowLeft` / `ArrowUp` | Moves focus to the previous funnel stage. |
| `Home` / `End` | Jumps to the first or last funnel stage. |
| `Enter` or `Space` | Invokes `OnStageClick` for the focused stage. |
| `Escape` | Clears the active stage highlight and tooltip. |

## API reference

Public properties and callbacks on `FunnelChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveIndex` | `int?` | `null` | Controlled active step index, or `null` for uncontrolled hover and keyboard scrubbing. |
| `AnimateReveal` | `bool` | `false` | Swells the band out of its centerline on initial mount (`0.9 s` physical spring). |
| `BandHeight` | `float?` | `null` | Thickness of the band at the first step in horizontal mode (defaults to `200`). |
| `DefaultView` | `string` | `"total"` | Initial uncontrolled view (`"total"`, `"split"`, or a segment key). |
| `Description` | `string?` | `null` | Optional card subtitle rendered below `Title`. |
| `DotRadius` | `float` | `2.5` | Radius in pixels of flowing drop-off particles. |
| `EmptyLabel` | `string` | `"No data"` | Message displayed when there are no stages or the first stage count is zero. |
| `Flow` | `bool` | `true` | Legacy alias for `IsFlowEnabled`. |
| `HeaderGap` | `float` | `10` | Space in pixels between stage labels and the band. |
| `Height` | `float` | `200` | Legacy band height alias. |
| `HighlightRadius` | `float` | `12` | Corner radius in pixels of the gliding column highlight. |
| `IsFlowEnabled` | `bool?` | `null` | Streams particles through the band exiting at each step's real drop-off rate (disabled under reduced motion). |
| `Label` | `string?` | `null` | Accessible chart name describing what the funnel measures. |
| `Orientation` | `FunnelOrientation` | `Auto` | `Auto` (vertical below `420 px`), `Horizontal`, or `Vertical`. |
| `ShowControls` | `bool` | `false` | Renders built-in view and flow pill controls above the chart. |
| `ShowLegend` | `bool` | `false` | Shows a segment color legend beneath the funnel when `Segments` are configured. |
| `ShowTooltip` | `bool` | `true` | Shows the floating tabular tooltip when hovering or focusing funnel stages. |
| `SplitGap` | `float` | `6` | Pixel gap separating adjacent segment bands in `"split"` view. |
| `Title` | `string?` | `null` | Optional card title rendered above the funnel. |
| `Unit` | `string?` | `null` | Optional unit appended after formatted counts (e.g. `"chats"` or `"sessions"`). |
| `VerticalRowHeight` | `float` | `100` | Height in pixels of each step row in vertical orientation. |
| `View` | `string?` | `"total"` | `"total"`, `"split"` for gapped segment bands, or a segment key to isolate and rescale that segment. |
| `Width` | `float` | `0` | Optional fixed width in logical pixels (`0` fills the container responsively). |
| `Segments` | `IReadOnlyList<FunnelSegment>?` | `null` | Optional audience segments (e.g. Search, Ads, Friends) that can be split or isolated. |
| `Stages` | `IReadOnlyList<FunnelStage>` | `[]` | Ordered steps from first to last with `Key`/`Id`, `Label`, `Value`, and optional per-segment values. |
| `OnActiveIndexChanged` | `Action<FunnelActiveIndexChangedEventArgs>?` | `null` | Invoked when the focused or hovered step changes. |
| `OnStageClick` | `Action<FunnelStage>?` | `null` | Invoked when a stage is clicked or activated via `Enter` / `Space`. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Optional custom count formatter overriding grouped `en-US` formatting. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` invocations for diagnostics. |
| `CurrentActiveIndex` | `int?` | `null` | Read-only currently active stage index, or `null`. |
| `FlowSim` | `FunnelFlowSim` | `—` | Read-only pooled particle simulator instance driving the dot stream. |
| `HighlightAt` | `double` | `0` | Read-only interpolated horizontal/vertical position of the active highlight. |
| `HighlightOpacity` | `double` | `0` | Read-only opacity (`0..1`) of the active column highlight. |
| `IsEmptyView` | `bool` | `true` | Read-only flag indicating whether the active view has zero stages or zero starting volume. |
| `IsFlowRunning` | `bool` | `false` | Read-only flag indicating whether the particle stream loop is ticking. |
| `IsHighlightShown` | `bool` | `false` | Read-only flag indicating whether a stage highlight is visible. |
| `IsMorphing` | `bool` | `false` | Read-only flag indicating whether band or split springs are actively morphing. |
| `IsTooltipOpen` | `bool` | `false` | Read-only flag indicating whether the floating tooltip is open. |
| `IsVertical` | `bool` | `false` | Read-only resolved orientation flag (`true` when vertical layout is active). |
| `Model` | `FunnelModel` | `—` | Read-only resolved funnel geometry and stage/segment model. |
| `Reading` | `string?` | `null` | Read-only formatted accessibility readout for the active stage, or `null`. |
| `ResolvedView` | `string` | `"total"` | Read-only effective view string (`"total"`, `"split"`, or matched segment key). |
| `SplitAmount` | `double` | `0` | Read-only normalized spring progress (`0..1`) between total and split band layout. |
| `Summary` | `string` | `""` | Read-only accessible summary describing every step's count and both retention rates. |
| `TooltipBox` | `Rect?` | `null` | Read-only bounding box of the floating tooltip when open. |
| `TooltipPresence` | `double` | `0` | Read-only normalized tooltip fade/presence progress (`0..1`). |

## Supporting types

### `FunnelActiveIndexChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int?` | `null` | Zero-based index of the focused stage, or `null` when cleared. |
| `Stage` | `FunnelStage?` | `null` | The focused `FunnelStage`, or `null` when cleared. |
| `Count` | `double` | `0` | Stage count in the current `ResolvedView` (`0` when cleared). |
| `RetentionFromPrevious` | `double` | `0` | Share of the previous stage that reached this stage (`0..1`; `1` for stage 0). |
| `RetentionFromFirst` | `double` | `0` | Share of the first stage that reached this stage (`0..1`). |

### `FunnelDot` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsAlive` | `bool` | `false` | `true` while this pooled particle slot is active in the funnel stream. |
| `Layer` | `int` | `0` | Zero-based segment layer index the particle belongs to. |
| `ExitAt` | `int` | `0` | Stage index at which this particle exits to represent drop-off. |
| `Along` | `double` | `0` | Continuous progress along the funnel stages (`0..StageCount`). |
| `Lane` | `double` | `0` | Normalized cross-band lane position (`0..1`) within its layer. |
| `Speed` | `double` | `0` | Per-particle normalized traversal speed. |
| `Leaving` | `double` | `-1` | Seconds elapsed since exiting the band (`< 0` while still inside). |

### `FunnelFlowSim` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Dots` | `ReadOnlySpan<FunnelDot>` | `—` | Fixed-capacity pool of 40 simulated drop-off particles. |
| `AliveCount` | `int` | `0` | Number of currently active particles in the pool. |

### `FunnelModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Stages` | `IReadOnlyList<FunnelStage>` | `[]` | Ordered stages stored in the model. |
| `Segments` | `IReadOnlyList<FunnelSegment>` | `[]` | Audience segments stored in the model. |
| `StageCount` | `int` | `0` | Total number of funnel stages. |
| `LayerCount` | `int` | `1` | Number of band layers rendered (one per segment, or `1` without segments). |
| `SpringLength` | `int` | `0` | Total scalar slots tracked by the band morph spring array. |

### `FunnelOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Horizontal left-to-right above `420 px`, switching automatically to vertical below `420 px`. |
| `Horizontal` | `1` | Always runs left-to-right with stage labels positioned above the band. |
| `Vertical` | `2` | Always runs top-to-bottom with stage labels aligned beside each row. |

### `FunnelSegment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Unique segment identifier matched by `View` and `FunnelStage.SegmentValues`. |
| `Label` | `string` | `—` | Display name shown in the legend, controls, and split-view tooltip. |
| `Color` | `Color?` | `null` | Optional explicit color overriding the default `Series1..4` palette. |

### `FunnelStage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable stage identifier used for spring matching across updates. |
| `Label` | `string` | `—` | Stage name shown on the chart and in tooltips. |
| `Value` | `double` | `0` | Total stage count when `Segments` is not used. |
| `Color` | `Color?` | `null` | Optional explicit color override for this stage. |
| `SegmentValues` | `IReadOnlyDictionary<string, double>?` | `null` | Optional per-segment counts keyed by `FunnelSegment.Key`. |
| `Values` | `IReadOnlyList<double>?` | `null` | Optional per-segment counts ordered to match `Segments` (also constructible via `params double[]`). |
| `Key` | `string` | `—` | Canonical key matching `Id` for stage lookup. |

## Related

- [Bar chart](/arc/bar-chart): Categorical comparison when stages have no fixed sequential order.
- [Donut chart](/arc/donut-chart): Part-to-whole breakdown at a single point in time.
- [Sankey flow](/arc/sankey-flow): Multi-branch path flows across stages with splitting and merging.
- [Line chart](/arc/line-chart): Conversion rate or funnel metrics tracked over continuous time.
- [Data grid](/arc/data-grid): Tabular inspection of exact segment and stage figures.

## Source

- `src/AwA.Arc.AdvancedCharts/FunnelChart.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
