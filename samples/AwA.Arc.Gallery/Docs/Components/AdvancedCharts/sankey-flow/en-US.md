---
title: "Sankey flow"
summary: "Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout."
---

<Demo name="Trial journey" />

## When to use

`SankeyFlow` traces how a conserved quantity splits and merges across ordered stages—such as acquisition channels through onboarding to subscription outcomes, revenue sources through departments to spending categories, or energy supply through storage to household demand. Hovering or focusing any node or ribbon lights up its proportional upstream and downstream journey in accent color while dimming unrelated paths.

- **Product and conversion journeys**: Follow signups from acquisition channel (`Search ads`, `Community forum`, `Newsletter`) through onboarding milestones to final plans (`Starter`, `Pro`, `Team`, or `Lapsed`).
- **Budget and cost allocation**: Supply only weighted `Links` (omitting `Nodes` altogether) so endpoints become implicit nodes ordered automatically by Sugiyama barycenter sweeps and value-weighted relaxation.
- **Energy, supply chain, or material balance**: Pin explicit `Column` indices on `SankeyNode` items when long-span flows jump cleanly over intermediate stages (such as `Rooftop solar → House` spanning past `Home battery`).
- **Support routing and ticket escalation**: Trace how incoming channels distribute across specialist teams and resolution outcomes.

## When not to use

- **A single linear funnel with no branching or merging**: use [Funnel chart](/arc/funnel-chart) or [Bar chart](/arc/bar-chart).
- **Bilateral two-way flows inside one closed group of peers**: use [Chord diagram](/arc/chord-diagram).
- **Hierarchical parent-child shares without cross-stage merges**: use [Sunburst](/arc/sunburst-chart) or [Treemap](/arc/treemap).
- **Continuous trends over time**: use [Line chart](/arc/line-chart) or [Streamgraph](/arc/streamgraph).
- **Process topology without numeric quantities**: use [Workflow canvas](/arc/workflow-canvas).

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

<SankeyFlow Label="Trial journey"
            Unit=" trials"
            TotalLabel="all trials"
            Columns="@_columns"
            Nodes="@_nodes"
            Links="@_links"
            IsParticlesEnabled="@_particlesEnabled"
            ShowParticleToggle="true"
            OnNodeClick="@HandleNodeClick" />
```

### Imperative C# usage

```csharp
var flow = new SankeyFlow
{
    Label = "Trial journey",
    Unit = " trials",
    TotalLabel = "all trials",
    Columns = ["Channel", "Onboarding", "Outcome"],
    Nodes =
    [
        new SankeyNode("search", "Search ads"),
        new SankeyNode("setup", "Finished setup"),
        new SankeyNode("pro", "Pro plan"),
        new SankeyNode("lapsed", "Lapsed"),
    ],
    Links =
    [
        new SankeyLink("search", "setup", 610),
        new SankeyLink("setup", "pro", 360),
        new SankeyLink("setup", "lapsed", 450),
    ],
    IsParticlesEnabled = true,
    OnNodeClick = node => InspectStage(node),
};
```

## Examples

### City budget (implicit nodes & formatter)

Omit `Nodes` entirely and supply only weighted `Links`—every endpoint automatically becomes a node named after its id, ordered by barycenter sweeps and relaxation, paired with a custom `ValueFormatter`.

<Demo name="City budget (implicit nodes & formatter)" />

### Home energy (particles off & explicit columns)

Pin explicit `Column` indices on `SankeyNode` so cross-column flows span smoothly over intermediate stages, and disable drifting particles and the toggle switch with `IsParticlesEnabled = false` and `IsParticleToggleVisible = false`.

<Demo name="Home energy (particles off & explicit columns)" />

### Empty state

When no positive flows are provided, `SankeyFlow` centers `EmptyLabel` (`"No flows yet"`) calmly and hides the particle toggle switch.

<Demo name="Empty state" />

## Anatomy and states

### Anatomy

1. **Stage headers (`Columns`)**: Rendered above each column in horizontal mode, or above each row in upright layout below `420 px`.
2. **Nodes**: Vertical bars (`NodeThickness = 12 px`, `NodeRadius = 3 px`) sized to the larger of total inflow or outflow on a single shared scale across the entire diagram.
3. **Cubic Bézier ribbons**: Smooth gradient ribbons spanning from source stage hue to target stage hue with thickness proportional to link `Value`. Duplicate links between the same pair sum automatically; self-loops and non-positive values are ignored.
4. **Drifting flow particles (`Particles` / `IsParticlesEnabled`)**: Continuous 60 fps particles drifting along each ribbon in proportion to volume (with automatic text keep-out zones so labels stay legible), toggled by a switch (`ShowParticleToggle` / `IsParticleToggleVisible`).
5. **Interactive upstream + downstream tracing & tooltip (`ShowTooltip`)**: Hovering, tapping, or focusing a node or ribbon pours accent highlighting through proportional upstream and downstream flows while dimming unrelated paths and opening a floating tabular tooltip.

### Imperative inspection & dataset morphing

- Keep `SankeyNode.Id` values stable across periods so replacing `Links` morphs node heights, positions, and ribbon paths smoothly on a shared spring.
- Read `Model`, `Placement`, `ActiveTrace`, `Traced`, `Summary`, `Reading`, `IsUpright`, `IsDrawingParticles`, and `BuildCount` for diagnostics or testing.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Keep flow conservation balanced at intermediate nodes (inflow ≈ outflow) except where drop-off or net gain is intentional, so share percentages stay intuitive.
- Aggregate very small links into an `"Other"` node once ribbons become thinner than 1–2 px.
- Limit columns to 2–5 stages; below `420 px`, `SankeyFlow` automatically switches to an upright stacked layout (`IsUpright`).

## Motion

- **Column-by-column reveal & dataset morphing**: Nodes and ribbons grow in across columns on mount and morph on a shared spring when `Links` or `Nodes` update.
- **Proportional accent pour & drifting particles**: Tracing pours accent illumination progressively outward along connected ribbons, while `UIClock` drives drifting particles directly on `DrawingSurface` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays reveal, morphs, pour tracing, and particles; **Reduced** and **Off** settle immediately and hide drifting particles and the particle toggle switch.

## Accessibility and keyboard

- **Semantic roles**: The diagram surface exposes `role="img"` with `aria-label` combining `Label` (or `Title`) and active trace readings (`Reading` / `Summary`), while hiding decorative geometry from screen readers (`aria-hidden`).
- **Non-color tracing**: Tracing combines progressive accent highlighting, opacity dimming, focus outlines, and tooltip share readouts (`TotalLabel`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Focuses the diagram and traces the first node (skipped when empty), then moves to the particle toggle switch when visible. |
| `ArrowUp` / `ArrowDown` | Steps to the previous or next node in the current column (or previous/next row in upright layout). |
| `ArrowLeft` / `ArrowRight` | Steps to the nearest node in the previous or next column (or previous/next node in the row when upright). |
| `Home` / `End` | Jumps to the first node of the first or last column. |
| `Enter` or `Space` | Invokes `OnNodeClick` on the focused node, or toggles the particle switch when focused. |
| `Escape` | Clears the active trace highlight and tooltip. |

## API reference

Public properties and callbacks on `SankeyFlow`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Description` | `string?` | `null` | Optional subtitle rendered below `Title`. |
| `EmptyLabel` | `string` | `"No flows yet"` | Centered message shown when there are no positive flows. |
| `FigureGap` | `double` | `10` | Gap between headers/plot and plot/toggle in logical pixels. |
| `Frameless` | `bool` | `false` | Omits outer card border, background, and shadow for seamless embedding. |
| `Height` | `float` | `340` | Plot height in logical pixels (overridden by `PlotHeight` when set). |
| `IsParticleToggleVisible` | `bool?` | `null` | Official Arc alias for `ShowParticleToggle` (hidden under reduced/off motion). |
| `IsParticlesEnabled` | `bool?` | `null` | Official Arc alias for `Particles` (disabled under reduced/off motion). |
| `Label` | `string?` | `null` | Accessible chart name for assistive technology (falls back to `Title` or `"Flow chart"`). |
| `NodeGap` | `double` | `14` | Vertical space between neighbouring nodes in a column in logical pixels. |
| `NodeRadius` | `double` | `3` | Corner radius of a node bar in logical pixels. |
| `NodeThickness` | `double` | `12` | Thickness of a node bar along the flow direction in logical pixels. |
| `ParticleRadius` | `double` | `1.75` | Radius of each drifting particle in logical pixels. |
| `ParticleToggleLabel` | `string` | `"Particles"` | Accessible and visible label for the particle switch. |
| `Particles` | `bool` | `true` | Enables particles drifting along ribbons (overridden by `IsParticlesEnabled`). |
| `PlotHeight` | `double?` | `null` | Official Arc alias for `Height` (plot height in logical pixels). |
| `ShowLegend` | `bool` | `false` | Shows a compact node legend strip below the flow diagram. |
| `ShowParticleToggle` | `bool` | `true` | Shows the switch that toggles drifting particles (overridden by `IsParticleToggleVisible`). |
| `ShowTooltip` | `bool` | `true` | Shows the floating tabular tooltip when tracing nodes or ribbons. |
| `Title` | `string?` | `null` | Optional visible title rendered above the diagram. |
| `TotalLabel` | `string` | `"the total"` | Names the whole in tooltip and accessible share readouts (e.g. `"all trials"`). |
| `Unit` | `string?` | `null` | Suffix appended after formatted values, such as `" trials"`, `" kWh"`, or `"k"`. |
| `Columns` | `IReadOnlyList<string>?` | `null` | Stage headers printed above each column (or above each row below `420 px`). |
| `Links` | `IReadOnlyList<SankeyLink>?` | `[]` | Directed weighted flows; unknown endpoints become implicit nodes named after their id. |
| `Nodes` | `IReadOnlyList<SankeyNode>?` | `[]` | Stage nodes with stable `Id`, `Label`, optional explicit `Column`, and optional `Color`. |
| `OnNodeClick` | `Action<SankeyNode>?` | `null` | Raised when a node is clicked or activated via keyboard `Enter` / `Space`. |
| `ParticlesChanged` | `Action<SankeyFlowParticlesChangedEventArgs>?` | `null` | Raised when particle flow is toggled on or off. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Custom numeric formatter overriding grouped `en-US` numbers + `Unit`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveTrace` | `SankeyFlowTrace?` | `null` | Read-only proportional upstream/downstream flow trace currently active. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` invocations for diagnostics. |
| `CurrentParticlesEnabled` | `bool` | `true` | Read-only effective particle stream state. |
| `DimValue` | `double` | `0` | Read-only normalized dimming progress (`0..1`) for untraced paths. |
| `IsDrawingParticles` | `bool` | `false` | Read-only flag indicating whether drifting particles are currently rendering. |
| `IsMorphing` | `bool` | `false` | Read-only flag indicating whether node/ribbon springs are animating. |
| `IsMotionRunning` | `bool` | `false` | Read-only flag indicating whether the `UIClock` animation loop is active. |
| `IsToggleShown` | `bool` | `false` | Read-only flag indicating whether the particle toggle switch is visible. |
| `IsTooltipOpen` | `bool` | `false` | Read-only flag indicating whether the floating tooltip is open. |
| `IsUpright` | `bool` | `false` | Read-only flag indicating whether upright compact layout (`<420 px`) is active. |
| `KeyNode` | `int` | `-1` | Read-only index of the currently keyboard-focused node (`-1` when none). |
| `Model` | `SankeyFlowModel` | `—` | Read-only resolved graph model of nodes, links, columns, and total inflow. |
| `ParticleClock` | `double` | `0` | Read-only elapsed simulation clock driving drifting particle positions. |
| `ParticleKeepOutCount` | `int` | `0` | Read-only count of label keep-out zones protecting text from particle overlap. |
| `Placement` | `SankeyFlowPlacement?` | `null` | Read-only computed node and ribbon pose layout. |
| `PourValue` | `double` | `0` | Read-only normalized accent pour progress (`0..1`) along traced ribbons. |
| `ProgressValue` | `double` | `1` | Read-only normalized initial reveal progress (`0..1`). |
| `Reading` | `string?` | `null` | Read-only accessible readout for the currently traced node or ribbon. |
| `Summary` | `string` | `""` | Read-only accessible summary of total flow and every node's value and share. |
| `TooltipLines` | `IReadOnlyList<string>` | `[]` | Read-only lines currently displayed in the floating tooltip. |
| `TooltipPresence` | `double` | `0` | Read-only normalized tooltip fade/presence progress (`0..1`). |
| `TooltipRect` | `Rect` | `default` | Read-only bounding rectangle of the floating tooltip. |
| `Traced` | `SankeyTraceTarget?` | `null` | Read-only currently traced node or link target. |

## Supporting types

### `SankeyFlowModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<SankeyFlowModelNode>` | `[]` | Resolved node models with column assignment and inflow/outflow totals. |
| `Links` | `IReadOnlyList<SankeyFlowModelLink>` | `[]` | Resolved directed links after deduplicating parallel edges. |
| `ColumnCount` | `int` | `0` | Total number of layout columns. |
| `Total` | `double` | `0` | Total entering flow (outflow sum of source nodes with zero non-back inflow). |
| `Columns` | `int[][]` | `[]` | Node indices per column ordered by Sugiyama barycenter sweeps. |
| `IsEmpty` | `bool` | `true` | `true` when there are no positive links. |

### `SankeyFlowModelLink` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `0` | Zero-based link index in `SankeyFlowModel.Links`. |
| `Source` | `int` | `0` | Zero-based source node index. |
| `Target` | `int` | `0` | Zero-based target node index. |
| `Key` | `string` | `—` | Canonical pair key identifying `(SourceId, TargetId)` across datasets. |
| `Value` | `double` | `0` | Summed positive flow value along this ribbon. |
| `IsBack` | `bool` | `false` | `true` when the link flows backward across columns or closes a cycle. |

### `SankeyFlowModelNode` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `0` | Zero-based node index in `SankeyFlowModel.Nodes`. |
| `Id` | `string` | `—` | Stable node identifier. |
| `Label` | `string` | `—` | Display label shown beside the node bar. |
| `ExplicitColumn` | `int?` | `null` | User-specified column index, or `null` for automatic longest-path placement. |
| `ExplicitColor` | `Color?` | `null` | Optional explicit node color override. |
| `SourceNode` | `SankeyNode?` | `null` | Original `SankeyNode` record (`null` for implicit nodes derived from links). |
| `Column` | `int` | `0` | Resolved zero-based column index. |
| `In` | `double` | `0` | Total inbound flow entering this node. |
| `Out` | `double` | `0` | Total outbound flow leaving this node. |
| `Seed` | `double` | `0` | Initial barycenter ordering seed value. |
| `InLinks` | `List<int>` | `[]` | Indices of incoming links. |
| `OutLinks` | `List<int>` | `[]` | Indices of outgoing links. |
| `Value` | `double` | `0` | Effective node magnitude (`max(In, Out)`). |

### `SankeyFlowParticlesChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsEnabled` | `bool` | `false` | `true` when drifting flow particles are enabled; `false` when disabled. |

### `SankeyFlowPlacement` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Nodes` | `SankeyNodePose[]` | `[]` | Computed layout poses for all nodes. |
| `Links` | `SankeyLinkPose[]` | `[]` | Computed layout poses for all ribbons. |
| `Columns` | `int[][]` | `[]` | Ordered node index arrays per column. |
| `Scale` | `double` | `1` | Shared pixels-per-unit scale factor across all columns. |

### `SankeyFlowTrace` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Amount` | `double` | `0` | Total flow amount carried by the traced node or ribbon. |
| `NodeFlow` | `double[]` | `[]` | Proportional traced flow passing through each node. |
| `NodeHop` | `int[]` | `[]` | Graph hop distance from the traced origin for each node. |
| `LinkFlow` | `double[]` | `[]` | Proportional traced flow passing through each ribbon. |
| `LinkHop` | `int[]` | `[]` | Graph hop distance from the traced origin for each ribbon. |
| `LinkUpstream` | `bool[]` | `[]` | `true` for ribbons upstream of the traced target; `false` for downstream. |
| `MaxHop` | `int` | `0` | Maximum hop distance reached by the trace. |

### `SankeyLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SourceId` | `string` | `—` | Identifier of the source node. |
| `TargetId` | `string` | `—` | Identifier of the target node. |
| `Value` | `double` | `0` | Directed positive flow quantity from source to target. |

### `SankeyLinkPose` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Reach` | `double` | `0` | Normalized ribbon path span factor. |

### `SankeyNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique node identifier matched by `SankeyLink.SourceId` and `TargetId`. |
| `Label` | `string` | `—` | Display label printed beside the node bar. |
| `Column` | `int?` | `null` | Optional explicit zero-based column index (`null` uses automatic longest-path placement). |
| `Color` | `Color?` | `null` | Optional explicit color overriding the default stage palette hue. |

### `SankeyNodePose` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CrossCenter` | `double` | `0` | Center coordinate along the cross-flow axis in logical pixels. |

### `SankeyTraceTarget` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Node` | `int` | `-1` | Index of the traced node (`-1` when tracing a link or none). |
| `Link` | `int` | `-1` | Index of the traced link (`-1` when tracing a node or none). |
| `IsNode` | `bool` | `false` | `true` when a node is the active trace target. |
| `IsLink` | `bool` | `false` | `true` when a link ribbon is the active trace target. |

## Related

- [Chord diagram](/arc/chord-diagram): Bilateral two-way matrix flows around a circular ring.
- [Funnel chart](/arc/funnel-chart): Linear stage-by-stage drop-off funnel without cross-stage merges.
- [Sunburst](/arc/sunburst-chart): Concentric multi-ring part-to-whole hierarchy.
- [Treemap](/arc/treemap): Space-filling nested rectangles for hierarchical proportions.
- [Workflow canvas](/arc/workflow-canvas): Directed node-graph editor for non-quantitative process topology.

## Source

- `src/AwA.Arc.AdvancedCharts/SankeyFlow.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
