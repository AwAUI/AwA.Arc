---
title: "Funnel chart"
summary: "Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout."
---

<Demo name="Signup funnel" />

## When to use

`FunnelChart` — Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.

- Use when you need multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- **Complex relational analysis**: visualize flows, hierarchies, multilateral links, and multi-axis comparisons with interactive isolation.
- **Live operational monitoring**: stream rolling metrics or animate rank changes smoothly with play/pause and scrub controls.
- **High-density tabular analysis**: sort, filter, edit, and export large structured datasets directly inside analytics views.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.AdvancedCharts` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.AdvancedCharts
```

```csharp
ArcTheme.Register();
AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Single series

A single-series funnel with a unit suffix ("chats") and a more compact 160 px band height.

<Demo name="Single series" />

### Vertical orientation

Runs top to bottom with stage labels, counts, retention percentages, and drop-off readouts aligned beside each band row. Auto orientation switches to this layout automatically below 420 px.

<Demo name="Vertical orientation" />

## Anatomy and states

Use FunnelChart to show sequential conversion drop-off from start to finish — such as signup flows, checkout steps, or support outcomes. Keep 3 to 6 ordered steps with stable Keys, add Segments when comparing channels or devices, and let Orientation.Auto switch cleanly to vertical on narrow viewports.

`FunnelChart` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- View shows the total, a gapped split by segment, or one segment rescaled to the full band, and the band morphs between them on a closed-form physical spring.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `group`.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Keep 3 to 6 ordered steps with stable Keys, add Segments when comparing channels or devices, and let Orientation.Auto switch cleanly to vertical on narrow viewports.
- **Performance**: All vector, typography, rolling digits, flow particles, column highlight, and floating tooltip rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `FunnelChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveIndex` | `int?` | `null` | Controlled active step index, or null for uncontrolled hover and keyboard scrubbing. |
| `AnimateReveal` | `bool` | `false` | When true, swells the band out of its centerline on initial mount (0.9 s physical spring). |
| `BandHeight` | `float?` | `null` | Thickness of the band at the first step when running left to right (default 200). |
| `DefaultView` | `string` | `"total"` | Initial uncontrolled view (default `"total"`). |
| `Description` | `string?` | `null` | Optional card subtitle rendered below Title. |
| `DotRadius` | `float` | `2.5` | Radius in pixels of the flowing dots (default 2.5). |
| `EmptyLabel` | `string` | `"No data"` | Message displayed when there are no stages or the first stage count is zero. |
| `Flow` | `bool` | `true` | Legacy alias for IsFlowEnabled (default true). |
| `HeaderGap` | `float` | `10` | Space in pixels between stage labels and the band (default 10). |
| `Height` | `float` | `200` | Legacy band height alias (default 200). |
| `HighlightRadius` | `float` | `12` | Corner radius in pixels of the gliding column highlight (default 12). |
| `IsFlowEnabled` | `bool?` | `null` | Streams dots through the band; they leave at each step with its real drop-off. Off under reduced motion. |
| `Label` | `string?` | `null` | Accessible chart name describing what the funnel measures. |
| `Orientation` | `FunnelOrientation` | `Auto` | Auto (vertical below 420 px), Horizontal (labels above band), or Vertical (labels beside band). |
| `ShowControls` | `bool` | `false` | When true, renders built-in view and flow pill controls above the chart (default false). |
| `ShowLegend` | `bool` | `false` | Shows a segment color legend beneath the funnel when segments are configured (default false). |
| `ShowTooltip` | `bool` | `true` | Shows the floating tabular tooltip when hovering or focusing funnel stages (default true). |
| `SplitGap` | `float` | `6` | Pixel gap separating adjacent segment bands in split view. |
| `Title` | `string?` | `null` | Optional card title rendered above the funnel (legacy convenience property). |
| `Unit` | `string?` | `null` | Optional unit appended after formatted counts (e.g. "chats" or "sessions"). |
| `VerticalRowHeight` | `float` | `100` | Height of each step row in vertical orientation. |
| `View` | `string?` | `"total"` | "total", "split" for gapped segment bands, or a segment key to isolate and rescale that segment. |
| `Width` | `float` | `0` | Optional fixed width in logical pixels; 0 fills the container responsively. |
| `Segments` | `IReadOnlyList<FunnelSegment>?` | `null` | Optional audience parts (e.g. Search, Ads, Friends) that can be split into gapped bands or isolated. |
| `Stages` | `IReadOnlyList<FunnelStage>` | `[]` | Ordered steps from first to last, each with a stable Key/Id, Label, Value, and optional per-segment Values or SegmentValues. |
| `OnActiveIndexChanged` | `Action<FunnelActiveIndexChangedEventArgs>?` | `null` | Invoked when the focused/hovered step changes. |
| `OnStageClick` | `Action<FunnelStage>?` | `null` | Invoked when a stage is clicked or activated via Enter/Space. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Optional custom count formatter overriding grouped en-US formatting. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentActiveIndex` | `int?` | `not extracted` | Read-only current active index state exposed by the component. |
| `FlowSim` | `FunnelFlowSim` | `not extracted` | Read-only flow sim state exposed by the component. |
| `HighlightAt` | `double` | `not extracted` | Read-only highlight at state exposed by the component. |
| `HighlightOpacity` | `double` | `not extracted` | Read-only highlight opacity state exposed by the component. |
| `IsEmptyView` | `bool` | `not extracted` | Read-only is empty view state exposed by the component. |
| `IsFlowRunning` | `bool` | `not extracted` | Read-only is flow running state exposed by the component. |
| `IsHighlightShown` | `bool` | `not extracted` | Read-only is highlight shown state exposed by the component. |
| `IsMorphing` | `bool` | `not extracted` | Read-only is morphing state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | Read-only is tooltip open state exposed by the component. |
| `IsVertical` | `bool` | `not extracted` | Read-only is vertical state exposed by the component. |
| `Model` | `FunnelModel` | `not extracted` | Read-only model state exposed by the component. |
| `Reading` | `string?` | `not extracted` | Read-only reading state exposed by the component. |
| `ResolvedView` | `string` | `not extracted` | Read-only resolved view state exposed by the component. |
| `SplitAmount` | `double` | `not extracted` | Read-only split amount state exposed by the component. |
| `Summary` | `string` | `not extracted` | Accessible summary: every step's count with both retention rates. |
| `TooltipBox` | `Rect?` | `not extracted` | Read-only tooltip box state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | Read-only tooltip presence state exposed by the component. |

## Supporting types

### `FunnelActiveIndexChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int?` | `—` | The focused step, or null when the reading was cleared. |
| `Stage` | `FunnelStage?` | `—` | The focused stage, or null. |
| `Count` | `double` | `—` | The step's count in the current view (0 when cleared). |
| `RetentionFromPrevious` | `double` | `—` | Share of the previous step that reached this one, from 0 to 1 (the first step is 1). |
| `RetentionFromFirst` | `double` | `—` | Share of the first step that reached this one, from 0 to 1. |

### `FunnelDot` (struct)

### `FunnelFlowSim` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Dots` | `ReadOnlySpan<FunnelDot>` | `—` | Structured data supplied by the consuming application. |
| `AliveCount` | `int` | `—` | Numeric value supplied by the consuming application. |

### `FunnelModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Stages` | `IReadOnlyList<FunnelStage>` | `—` | Collection data supplied by the consuming application. |
| `Segments` | `IReadOnlyList<FunnelSegment>` | `—` | Collection data supplied by the consuming application. |
| `StageCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `LayerCount` | `int` | `—` | Bands the geometry holds: one per segment, or one without segments. |
| `SpringLength` | `int` | `—` | Numeric value supplied by the consuming application. |

### `FunnelOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Left to right, and top to bottom when the chart is narrower than 420 pixels. |
| `Horizontal` | `1` | Always left to right, with the stage labels above the band. |
| `Vertical` | `2` | Always top to bottom, with the stage labels to the right of the band. |

### `FunnelSegment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `FunnelStage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `SegmentValues` | `IReadOnlyDictionary<string, double>?` | `—` | Collection data supplied by the consuming application. |
| `Values` | `IReadOnlyList<double>?` | `—` | Collection data supplied by the consuming application. |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Sunburst](/arc/sunburst-chart): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](/arc/sankey-flow): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Radar chart](/arc/radar-chart): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](/arc/realtime-stream): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.
- [Race bar chart](/arc/race-bar-chart): Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

## Source

- `src/AwA.Arc.AdvancedCharts/FunnelChart.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
