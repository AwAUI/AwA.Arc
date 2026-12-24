---
title: "Chord diagram"
summary: "Circular bilateral flow matrix diagram with quadratic-Bézier ribbons, spotlighting and group isolation."
---

<Demo name="Product team handoffs" />

## When to use

`ChordDiagram` maps mutual, two-way relationships inside a single closed set of groups. Each group occupies an outer arc proportional to its total outbound flow, and every connected pair shares one curved quadratic-Bézier ribbon whose width at each end reflects flow in that direction. Because every group sits on one ring, asymmetries and reciprocal loops stand out immediately.

- **Cross-team handoffs and escalations**: Track work passing between Product, Design, Engineering, Platform, and Support across quarters (`Q1 · Redesign` to `Q2 · Launch`) while matching arcs and ribbons morph on a shared spring.
- **Microservice RPC and event traffic**: Inspect bilateral call volume between services (`ChordRibbonColorMode.Gradient` highlights source-to-target blending) to spot tight coupling and dominant callers.
- **Regional trade, migration, or capital flows**: Compare reciprocal exchanges across 4 to 12 regions or currencies where both outbound and inbound magnitudes matter.
- **Tier or plan switching**: Visualize customers moving between plans within one reporting window.

## When not to use

- **One-way progression across distinct stages**, such as acquisition → onboarding → conversion: use [Sankey flow](/arc/sankey-flow).
- **Hierarchical parent-child proportions**: use [Sunburst](/arc/sunburst-chart) or [Treemap](/arc/treemap).
- **More than ~12 to 15 groups**: Thin outer arcs and crowded ribbons become hard to scan; aggregate smaller entities or present the matrix in [Data grid](/arc/data-grid).
- **Exact side-by-side numeric comparison**: Curved arc spans are harder to judge precisely than bars; use [Bar chart](/arc/bar-chart).
- **Continuous trends across many time steps**: use [Line chart](/arc/line-chart) or [Streamgraph](/arc/streamgraph).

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

<ChordDiagram Label="Product team handoffs"
              RingSize="340"
              Categories="@_categories"
              Groups="@_groups"
              Matrix="@_matrix"
              ActiveGroupId="@_selectedGroupId"
              RibbonColorMode="ChordRibbonColorMode.Dominant"
              ShowLegend="true"
              ActiveGroupChanged="@HandleActiveGroupChanged" />
```

### Imperative C# usage

```csharp
var diagram = new ChordDiagram
{
    Label = "Product team handoffs",
    RingSize = 340,
    PadAngle = 0.04,
    RibbonColorMode = ChordRibbonColorMode.Dominant,
    Categories =
    [
        new ChordCategory("product", "Product"),
        new ChordCategory("engineering", "Engineering"),
    ],
    Groups =
    [
        new ChordGroup("design", "Design", "product"),
        new ChordGroup("frontend", "Frontend", "engineering"),
        new ChordGroup("backend", "Backend", "engineering"),
    ],
    Matrix =
    [
        [0, 58, 10],
        [34, 0, 38],
        [6, 44, 0],
    ],
    ValueFormatter = v => $"{v:N0} handoffs",
    ActiveGroupChanged = e => UpdateSelection(e.GroupId, e.ChangeSource),
};
```

## Examples

### Microservice RPC traffic (gradient ribbons)

Enable `ChordRibbonColorMode.Gradient` to smoothly blend each bilateral ribbon from its source service hue to its target service hue, paired with wider `PadAngle` spacing to emphasize cluster separation.

<Demo name="Microservice RPC traffic (gradient ribbons)" />

### Regional trade & empty state

Without `Categories`, groups cycle automatically through `Series1..4` hues. When every entry in `Matrix` is zero (or `Groups` is empty), `ChordDiagram` renders a calm empty ring centered on `EmptyLabel` and hides the legend.

<Demo name="Regional trade & empty state" />

## Anatomy and states

### Anatomy

1. **Outer group arcs**: Rounded ring segments (`ArcThickness`, `ArcCornerRadius`, separated by `PadAngle`) whose spans reflect each group's outbound total.
2. **Bilateral chord ribbons**: Non-crossing reverse-cyclic quadratic Bézier ribbons inset inside the ring (`RibbonInset`), colored by the dominant sender (`ChordRibbonColorMode.Dominant`) or as a source-to-target blend (`ChordRibbonColorMode.Gradient`).
3. **Tangential outer arc labels**: Drawn `LabelGap` pixels outside arcs wide enough to accommodate text cleanly; shorter arcs remain readable in the interactive legend and tooltip.
4. **Gliding in-ring tooltip**: Floats inside the ring on a snappy spring, reporting outbound, inbound, and share for a group, or both directed values and combined total for a ribbon.
5. **Interactive legend (`IsLegendVisible` / `ShowLegend`)**: Lists each group's outbound total (with an optional category strip for up to four `Categories`), synchronized with hover isolation and click locking.

### Isolation, morphing & imperative control

- Hovering an arc, ribbon, or legend row dims unrelated chords; clicking locks isolation in `ActiveGroupId` (or via `SetActiveGroup(id, source)`). Clicking the locked group again or clicking empty interior space clears isolation.
- Give every `ChordGroup` a stable `Id` across periods so changing `Matrix` morphs matching arcs and ribbons on a single velocity-preserving spring.
- Call `PlayReveal(animate)` to replay the two-stage entrance choreography, and read `Model`, `Summary`, `FlowTable`, `CurrentActiveGroupId`, `IsMotionRunning`, `IsMorphing`, `TooltipLines`, and `BuildCount` for inspection or automation.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Keep `Groups` to 4–12 items; when you have more entities, roll long-tail groups into an `"Other"` entry so ribbons remain legible.
- Always supply a square N×N `Matrix` where `Matrix[i][j]` is the flow from `Groups[i]` to `Groups[j]` (diagonal self-flows are ignored).
- Provide `ValueFormatter` (or `FormatValue`) with clear units (for example `"58 handoffs"` or `"48k/min"`), because it drives tooltips, legend totals, `Summary`, and `FlowTable`.
- Use `Frameless = true` when embedding `ChordDiagram` inside an existing dashboard card or analytics panel.

## Motion

- **Two-stage reveal**: Outer arcs sweep clockwise first, followed `140 ms` later by ribbons pouring into the ring.
- **Velocity-preserving morph**: Updating `Matrix` or `Groups` morphs every matching arc and ribbon on a single spring without losing momentum across rapid toggles.
- **Zero per-frame DOM rebuilds**: All geometry, dimming, and gliding tooltips render natively on `DrawingSurface` driven by AwAUI's `UIClock`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays reveal sweeps, morph springs, and tooltip glides; **Reduced** and **Off** settle layout and isolation changes immediately.

## Accessibility and keyboard

- **Semantic roles**: The ring exposes `role="img"` with `aria-label` from `Label` (or `Title`), accompanied by `Summary` and `FlowTable` for screen-reader inspection.
- **Legend controls**: Each legend row is a focusable toggle button exposing `aria-pressed` and formatted outbound volume.
- **Non-color cues**: Isolation pairs opacity dimming with crisp focus rings and tooltip readouts so highlighted flows never rely on hue alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Focuses the diagram ring (highlighting the locked or first active group), then moves through legend rows. |
| `ArrowLeft` / `ArrowRight` | Steps to the previous or next group clockwise around the ring and spotlights its chords. |
| `Home` / `End` | Jumps to the first or last group on the ring. |
| `ArrowUp` / `ArrowDown` | Steps through the focused group's connected ribbons ordered largest total flow first. |
| `Enter` or `Space` | Locks or clears isolation (`ActiveGroupId`) on the focused group or legend row. |
| `Escape` | Steps back from a ribbon to its group, or clears active isolation. |

## API reference

Public properties and callbacks on `ChordDiagram`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveGroupId` | `string?` | `null` | Controlled isolated group id; `null` clears isolation. Uncontrolled when omitted. |
| `ArcCornerRadius` | `double` | `3` | Corner fillet radius of each outer group arc in logical pixels. |
| `ArcThickness` | `double` | `14` | Radial thickness of each outer group arc in logical pixels. |
| `DefaultActiveGroupId` | `string?` | `null` | Initial isolated group id for uncontrolled usage. |
| `Description` | `string?` | `null` | Optional subtitle rendered below `Title`. |
| `EmptyLabel` | `string` | `"No flows yet"` | Message centered inside the muted ring when every flow is zero. |
| `Frameless` | `bool` | `false` | Omits the default card border, background, and shadow for seamless embedding. |
| `IsLegendVisible` | `bool?` | `null` | Official Arc alias for `ShowLegend`. |
| `Label` | `string?` | `null` | Accessible chart name for assistive technology (falls back to `Title` or `"Chord diagram"`). |
| `LabelGap` | `double` | `8` | Radial gap between the outer edge of the ring and tangential arc labels in pixels. |
| `PadAngle` | `double` | `0.04` | Angular gap in radians between neighbouring outer group arcs. |
| `RibbonColorMode` | `ChordRibbonColorMode` | `Dominant` | `Dominant` (sender hue) or `Gradient` (source-to-target linear gradient). |
| `RibbonInset` | `double` | `3` | Radial gap between the inner edge of the outer ring and the chord ribbons. |
| `RingSize` | `double?` | `null` | Official Arc alias for `Size` (ring diameter in logical pixels). |
| `ShowLegend` | `bool` | `true` | Shows the interactive group legend; overridden by `IsLegendVisible` when set. |
| `Size` | `float` | `340` | Ring diameter in logical pixels; overridden by `RingSize` when set. |
| `Title` | `string?` | `null` | Optional visible title rendered above the diagram. |
| `Categories` | `IReadOnlyList<ChordCategory>?` | `null` | Optional categories mapping related groups to shared `Series1..4` hues and rendering a category strip. |
| `Groups` | `IReadOnlyList<ChordGroup>` | `[]` | Groups arranged clockwise around the outer ring. Stable ids preserve spring morphing across datasets. |
| `Matrix` | `IReadOnlyList<IReadOnlyList<double>>` | `[]` | Square N×N matrix where `Matrix[i][j]` is directed flow from `Groups[i]` to `Groups[j]`. Diagonal is ignored. |
| `ActiveGroupChanged` | `Action<ChordActiveGroupChangedEventArgs>?` | `null` | Event callback raised with full `ChordActiveGroupChangedEventArgs` when isolation changes. |
| `FormatValue` | `Func<double, string>?` | `null` | Formats flows and totals in tooltips, legend rows, and accessibility readings. |
| `OnActiveGroupChanged` | `Action<string?, ChordGroup?>?` | `null` | Legacy callback raised with `(groupId, group)` when isolation changes. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Official Arc alias for `FormatValue`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` invocations for diagnostics. |
| `CurrentActiveGroupId` | `string?` | `null` | Read-only id of the currently isolated group, or `null`. |
| `DimValue` | `double` | `0` | Read-only normalized dimming progress (`0..1`) for unrelated chords. |
| `EffectiveHighlightedGroup` | `int` | `-1` | Read-only index of the currently highlighted group (hover, focus, or locked). |
| `EffectiveLockedGroupIndex` | `int` | `-1` | Read-only index of the locked isolated group (`-1` when none). |
| `FlowTable` | `string` | `""` | Read-only tab-separated flow matrix string for assistive inspection. |
| `HoveredGroup` | `int` | `-1` | Read-only index of the currently hovered outer arc (`-1` when none). |
| `HoveredRibbon` | `int` | `-1` | Read-only index of the currently hovered chord ribbon (`-1` when none). |
| `IsMorphing` | `bool` | `false` | Read-only flag indicating whether arc, ribbon, or reveal springs are animating. |
| `IsMotionRunning` | `bool` | `false` | Read-only flag indicating whether the `UIClock` animation loop is active. |
| `IsTooltipOpen` | `bool` | `false` | Read-only flag indicating whether the in-ring tooltip is visible. |
| `KeyGroup` | `int` | `-1` | Read-only keyboard-focused group index. |
| `KeyRibbon` | `int` | `-1` | Read-only keyboard-focused ribbon index. |
| `Model` | `ChordLayoutModel` | `Empty` | Read-only computed geometric layout model for groups and ribbons. |
| `RibbonRevealValue` | `double` | `1` | Read-only normalized ribbon reveal progress (`0..1`). |
| `RingRevealValue` | `double` | `1` | Read-only normalized outer ring reveal progress (`0..1`). |
| `Summary` | `string` | `""` | Read-only accessible summary of groups, ribbons, total volume, and inbound/outbound totals. |
| `TooltipLines` | `IReadOnlyList<string>` | `[]` | Read-only lines currently displayed in the floating tooltip. |
| `TooltipRect` | `Rect` | `default` | Read-only bounding rectangle of the in-ring tooltip. |

## Supporting types

### `ChordActiveGroupChangeSource` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Code` | `0` | `ActiveGroupId` or `SetActiveGroup` changed isolation from code or a binding. |
| `Arc` | `1` | An outer ring arc was clicked or tapped. |
| `Ribbon` | `2` | A chord ribbon was clicked or tapped. |
| `Legend` | `3` | A legend row was clicked, tapped, or activated. |
| `Keyboard` | `4` | Keyboard navigation locked or cleared isolation. |

### `ChordActiveGroupChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `GroupId` | `string?` | `null` | Id of the isolated group, or `null` when isolation was cleared. |
| `PreviousGroupId` | `string?` | `null` | Id of the previously isolated group, or `null`. |
| `Group` | `ChordGroup?` | `null` | The isolated `ChordGroup`, or `null` when cleared or unmatched. |
| `ChangeSource` | `ChordActiveGroupChangeSource` | `Code` | Input source that triggered the isolation change. |

### `ChordCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable category identifier referenced by `ChordGroup.Category`. |
| `Label` | `string` | `—` | Display label shown in the legend category strip. |
| `Color` | `Color?` | `null` | Optional explicit color overriding the default `Series1..4` hue. |

### `ChordGroup` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable group identifier preserving arc morphing across matrix updates. |
| `Label` | `string` | `—` | Display label rendered tangentially along the outer arc and in the legend. |
| `Category` | `string?` | `null` | Optional `ChordCategory.Id` grouping related entities under a shared hue. |
| `Color` | `Color?` | `null` | Optional explicit color override for this group's arc and dominant ribbons. |

### `ChordLayoutModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Groups` | `IReadOnlyList<ChordModelGroup>` | `[]` | Resolved outer arc geometries and inbound/outbound flow totals. |
| `Categories` | `IReadOnlyList<ChordCategory>` | `[]` | Resolved category entries present in the model. |
| `Ribbons` | `IReadOnlyList<ChordModelRibbon>` | `[]` | Resolved bilateral ribbons sorted for non-crossing layout. |
| `Total` | `double` | `0` | Sum of all directed off-diagonal matrix flows. |
| `HasCategories` | `bool` | `false` | `true` when at least one group belongs to a defined category. |
| `IsEmpty` | `bool` | `true` | `true` when there are no groups or all matrix flows are zero. |

### `ChordModelGroup` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `0` | Zero-based clockwise index around the outer ring. |
| `Id` | `string` | `—` | Group identifier matching `ChordGroup.Id`. |
| `Label` | `string` | `—` | Display label matching `ChordGroup.Label`. |
| `Source` | `ChordGroup` | `—` | Original `ChordGroup` record. |
| `CategoryId` | `string?` | `null` | Resolved category identifier, or `null`. |
| `CategoryIndex` | `int` | `-1` | Resolved category index (`-1` when uncategorized). |
| `Sent` | `double` | `0` | Total outbound flow (row sum excluding diagonal). |
| `Received` | `double` | `0` | Total inbound flow (column sum excluding diagonal). |
| `SentShare` | `double` | `0` | Fraction of total flow leaving this group (`0..1`). |
| `ReceivedShare` | `double` | `0` | Fraction of total flow arriving at this group (`0..1`). |
| `StartAngle` | `double` | `0` | Start angle in clockwise radians from 12 o'clock. |
| `EndAngle` | `double` | `0` | End angle in clockwise radians from 12 o'clock. |
| `MidAngle` | `double` | `0` | Midpoint angle of the outer arc in radians. |
| `SweepAngle` | `double` | `0` | Angular span (`EndAngle - StartAngle`) in radians. |
| `RibbonIndices` | `int[]` | `[]` | Connected ribbon indices sorted by largest total flow first. |

### `ChordModelRibbon` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `0` | Zero-based index in `ChordLayoutModel.Ribbons`. |
| `Key` | `string` | `—` | Order-independent canonical pair key used for cross-dataset morphing. |
| `GroupA` | `int` | `0` | Index of the first endpoint group. |
| `GroupB` | `int` | `0` | Index of the second endpoint group. |
| `GroupAId` | `string` | `—` | Identifier of `GroupA`. |
| `GroupBId` | `string` | `—` | Identifier of `GroupB`. |
| `ValueAB` | `double` | `0` | Directed flow from `GroupA` to `GroupB`. |
| `ValueBA` | `double` | `0` | Directed flow from `GroupB` to `GroupA`. |
| `Total` | `double` | `0` | Combined bilateral flow (`ValueAB + ValueBA`). |
| `DominantGroup` | `int` | `0` | Index of the endpoint with larger outbound flow along this ribbon. |
| `SourceStartAngle` | `double` | `0` | Sub-arc start angle on `GroupA` in clockwise radians from 12 o'clock. |
| `SourceEndAngle` | `double` | `0` | Sub-arc end angle on `GroupA` in clockwise radians from 12 o'clock. |
| `TargetStartAngle` | `double` | `0` | Sub-arc start angle on `GroupB` in clockwise radians from 12 o'clock. |
| `TargetEndAngle` | `double` | `0` | Sub-arc end angle on `GroupB` in clockwise radians from 12 o'clock. |

### `ChordRibbonColorMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Dominant` | `0` | Official Arc default: each ribbon takes the hue of its dominant sender. |
| `Gradient` | `1` | Smooth linear gradient interpolating between source and target group hues. |

## Related

- [Sankey flow](/arc/sankey-flow): Directional multi-stage flow ribbons from sources to outcomes.
- [Sunburst](/arc/sunburst-chart): Hierarchical concentric ring chart with drill-down focus.
- [Radar chart](/arc/radar-chart): Multi-axis polygonal spider chart for comparing profiles across dimensions.
- [Data grid](/arc/data-grid): Sortable and filterable table for inspecting exact many-to-many flow matrices.

## Source

- `src/AwA.Arc.AdvancedCharts/ChordDiagram.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
