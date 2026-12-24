---
title: "Sankey flow"
summary: "Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout."
---

<Demo name="Trial journey" />

## When to use

`SankeyFlow` — Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.

- Use when you need cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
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

### City budget (implicit nodes & formatter)

Official CityBudget demo: omit Nodes entirely and supply only weighted Links — every endpoint automatically becomes a node named after its id, ordered by Sugiyama barycenter sweeps and 8-pass value-weighted relaxation, with custom ValueFormatter currency output.

<Demo name="City budget (implicit nodes & formatter)" />

### Home energy (particles off & explicit columns)

Official ParticlesOff demo: pin explicit column indices so cross-column flows (Rooftop solar → House) span smoothly over intermediate stages (Home battery), with drifting particles and the toggle switch disabled.

<Demo name="Home energy (particles off & explicit columns)" />

### Empty state

When no positive flows are provided, SankeyFlow renders a calm centered EmptyLabel and automatically hides the particle toggle switch.

<Demo name="Empty state" />

## Anatomy and states

Use SankeyFlow to trace how a conserved quantity splits and merges across 2 to 5 ordered stages (acquisition funnels, budgets, energy flows). For two-way bilateral transfers inside a closed group use ChordDiagram; for nested part-to-whole hierarchies use SunburstChart.

`SankeyFlow` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Official Arc Sankey flow diagram: multi-column barycenter/relaxation layout solver, smooth cubic Bézier gradient ribbons, continuous 60fps drifting particles with text keep-out zones, hover & keyboard upstream+downstream proportional flow tracing with progressive accent pour, spring entrance & dataset morphing, responsive upright stacking below 420 px, floating tabular tooltip, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Official Arc Sankey flow diagram: multi-column barycenter/relaxation layout solver, smooth cubic Bézier gradient ribbons, continuous 60fps drifting particles with text keep-out zones, hover & keyboard upstream+downstream proportional flow tracing with progressive accent pour, spring entrance & dataset morphing, responsive upright stacking below 420 px, floating tabular tooltip, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- **Semantic roles**: `img`.
- **ARIA attributes**: `aria-hidden`, `aria-label`.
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

- **Responsive**: Official Arc Sankey flow diagram: multi-column barycenter/relaxation layout solver, smooth cubic Bézier gradient ribbons, continuous 60fps drifting particles with text keep-out zones, hover & keyboard upstream+downstream proportional flow tracing with progressive accent pour, spring entrance & dataset morphing, responsive upright stacking below 420 px, floating tabular tooltip, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- **Performance**: Official Arc Sankey flow diagram: multi-column barycenter/relaxation layout solver, smooth cubic Bézier gradient ribbons, continuous 60fps drifting particles with text keep-out zones, hover & keyboard upstream+downstream proportional flow tracing with progressive accent pour, spring entrance & dataset morphing, responsive upright stacking below 420 px, floating tabular tooltip, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `SankeyFlow`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Description` | `string?` | `null` | Optional subtitle/description rendered below Title. |
| `EmptyLabel` | `string` | `"No flows yet"` | Centered message shown when there are no positive flows. |
| `FigureGap` | `double` | `10` | Gap between headers/plot and plot/toggle in logical pixels (default 10). |
| `Frameless` | `bool` | `false` | When true, omits the outer card border/background/shadow so the diagram embeds cleanly inside custom layouts. |
| `Height` | `float` | `340` | Plot height in logical pixels (default 340). Overridden by PlotHeight when set. |
| `IsParticleToggleVisible` | `bool?` | `null` | Official Arc alias for ShowParticleToggle. Reduced/Off motion hides the switch. |
| `IsParticlesEnabled` | `bool?` | `null` | Official Arc alias for Particles. Reduced/Off motion never draws particles. |
| `Label` | `string?` | `null` | Accessible chart name for assistive technology (falls back to Title or "Flow chart"). |
| `NodeGap` | `double` | `14` | Space between neighbouring nodes in a column in logical pixels (default 14). |
| `NodeRadius` | `double` | `3` | Corner radius of a node bar in logical pixels (default 3). |
| `NodeThickness` | `double` | `12` | Thickness of a node bar along the flow in logical pixels (default 12). |
| `ParticleRadius` | `double` | `1.75` | Radius of each drifting particle in logical pixels (default 1.75). |
| `ParticleToggleLabel` | `string` | `"Particles"` | Accessible label text for the particle switch. |
| `Particles` | `bool` | `true` | Whether particles drift along the ribbons (default true). Overridden by IsParticlesEnabled when set. |
| `PlotHeight` | `double?` | `null` | Official Arc alias for Height (plot height in logical pixels). |
| `ShowLegend` | `bool` | `false` | Shows a compact node legend strip below the flow diagram (default false). |
| `ShowParticleToggle` | `bool` | `true` | Shows the switch that toggles drifting particles (default true). Overridden by IsParticleToggleVisible when set. |
| `ShowTooltip` | `bool` | `true` | Shows the floating tabular tooltip when tracing nodes or ribbons (default true). |
| `Title` | `string?` | `null` | Optional visible title rendered above the diagram. |
| `TotalLabel` | `string` | `"the total"` | Names the whole in tooltip & accessible share readouts (e.g. "42% of all trials"). |
| `Unit` | `string?` | `null` | Suffix appended after formatted values, such as " trials", " kWh", or "k". |
| `Columns` | `IReadOnlyList<string>?` | `null` | Stage headers printed above each column (or above each row in upright layout below 420 px). |
| `Links` | `IReadOnlyList<SankeyLink>?` | `[]` | Directed weighted flows. Unknown endpoints become implicit nodes; duplicate pairs sum; non-positive values and self-loops are ignored. |
| `Nodes` | `IReadOnlyList<SankeyNode>?` | `[]` | Stage nodes with stable Id, Label, optional explicit Column (null = longest-path auto-column), and optional Color. |
| `OnNodeClick` | `Action<SankeyNode>?` | `null` | Raised when a node is clicked or activated via keyboard Enter/Space. |
| `ParticlesChanged` | `Action<SankeyFlowParticlesChangedEventArgs>?` | `null` | Raised when particle flow is toggled on or off. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Custom numeric formatter overriding grouped en-US numbers + Unit. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveTrace` | `SankeyFlowTrace?` | `not extracted` | Read-only active trace state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentParticlesEnabled` | `bool` | `not extracted` | Read-only current particles enabled state exposed by the component. |
| `DimValue` | `double` | `not extracted` | Read-only dim value state exposed by the component. |
| `IsDrawingParticles` | `bool` | `not extracted` | Read-only is drawing particles state exposed by the component. |
| `IsMorphing` | `bool` | `not extracted` | Read-only is morphing state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | Read-only is motion running state exposed by the component. |
| `IsToggleShown` | `bool` | `not extracted` | Read-only is toggle shown state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | Read-only is tooltip open state exposed by the component. |
| `IsUpright` | `bool` | `not extracted` | Read-only is upright state exposed by the component. |
| `KeyNode` | `int` | `not extracted` | Read-only key node state exposed by the component. |
| `Model` | `SankeyFlowModel` | `not extracted` | Read-only model state exposed by the component. |
| `ParticleClock` | `double` | `not extracted` | Read-only particle clock state exposed by the component. |
| `ParticleKeepOutCount` | `int` | `not extracted` | Read-only particle keep out count state exposed by the component. |
| `Placement` | `SankeyFlowPlacement?` | `not extracted` | Read-only placement state exposed by the component. |
| `PourValue` | `double` | `not extracted` | Read-only pour value state exposed by the component. |
| `ProgressValue` | `double` | `not extracted` | Read-only progress value state exposed by the component. |
| `Reading` | `string?` | `not extracted` | Read-only reading state exposed by the component. |
| `Summary` | `string` | `not extracted` | Accessible summary: total flow and every node's value & share, or the empty label. |
| `TooltipLines` | `IReadOnlyList<string>` | `not extracted` | Read-only tooltip lines state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | Read-only tooltip presence state exposed by the component. |
| `TooltipRect` | `Rect` | `not extracted` | Read-only tooltip rect state exposed by the component. |
| `Traced` | `SankeyTraceTarget?` | `not extracted` | Read-only traced state exposed by the component. |

## Supporting types

### `SankeyFlowModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<SankeyFlowModelNode>` | `—` | Collection data supplied by the consuming application. |
| `Links` | `IReadOnlyList<SankeyFlowModelLink>` | `—` | Collection data supplied by the consuming application. |
| `ColumnCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Total` | `double` | `—` | What enters the journey: the outflow of every node that nothing flows into (ignoring back-edges). |
| `Columns` | `int[][]` | `—` | Node indices per column, ordered by initial barycenter seed. |
| `IsEmpty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `SankeyFlowModelLink` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Source` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Target` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `IsBack` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `SankeyFlowModelNode` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `ExplicitColumn` | `int?` | `—` | Structured data supplied by the consuming application. |
| `ExplicitColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `SourceNode` | `SankeyNode?` | `—` | Structured data supplied by the consuming application. |
| `Column` | `int` | `—` | Numeric value supplied by the consuming application. |
| `In` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Out` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Seed` | `double` | `—` | Numeric value supplied by the consuming application. |
| `InLinks` | `List<int>` | `—` | Collection data supplied by the consuming application. |
| `OutLinks` | `List<int>` | `—` | Collection data supplied by the consuming application. |
| `Value` | `double` | `—` | Primary value carried by the model. |

### `SankeyFlowParticlesChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsEnabled` | `bool` | `—` | True when drifting flow particles are enabled. |

### `SankeyFlowPlacement` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Nodes` | `SankeyNodePose[]` | `—` | Collection data supplied by the consuming application. |
| `Links` | `SankeyLinkPose[]` | `—` | Collection data supplied by the consuming application. |
| `Columns` | `int[][]` | `—` | Collection data supplied by the consuming application. |
| `Scale` | `double` | `—` | Numeric value supplied by the consuming application. |

### `SankeyFlowTrace` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Amount` | `double` | `—` | Numeric value supplied by the consuming application. |
| `NodeFlow` | `double[]` | `—` | Collection data supplied by the consuming application. |
| `NodeHop` | `int[]` | `—` | Collection data supplied by the consuming application. |
| `LinkFlow` | `double[]` | `—` | Collection data supplied by the consuming application. |
| `LinkHop` | `int[]` | `—` | Collection data supplied by the consuming application. |
| `LinkUpstream` | `bool[]` | `—` | Collection data supplied by the consuming application. |
| `MaxHop` | `int` | `—` | Numeric value supplied by the consuming application. |

### `SankeyLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SourceId` | `string` | `—` | Text data supplied by the consuming application. |
| `TargetId` | `string` | `—` | Text data supplied by the consuming application. |
| `Value` | `double` | `—` | Primary value carried by the model. |

### `SankeyLinkPose` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Reach` | `double` | `—` | Numeric value supplied by the consuming application. |

### `SankeyNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Column` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `SankeyNodePose` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CrossCenter` | `double` | `—` | Numeric value supplied by the consuming application. |

### `SankeyTraceTarget` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Node` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Link` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsNode` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsLink` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Sunburst](/arc/sunburst-chart): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Funnel chart](/arc/funnel-chart): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](/arc/radar-chart): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](/arc/realtime-stream): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.
- [Race bar chart](/arc/race-bar-chart): Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

## Source

- `src/AwA.Arc.AdvancedCharts/SankeyFlow.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
