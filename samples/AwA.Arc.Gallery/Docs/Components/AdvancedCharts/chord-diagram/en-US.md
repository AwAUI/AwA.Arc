---
title: "Chord diagram"
summary: "Circular bilateral flow matrix diagram with quadratic-Bézier ribbons, spotlighting and group isolation."
---

<Demo name="Product team handoffs" />

## When to use

`ChordDiagram` — Circular bilateral flow matrix diagram with quadratic-Bézier ribbons, spotlighting and group isolation.

- Use when you need circular bilateral flow matrix diagram with quadratic-Bézier ribbons, spotlighting and group isolation.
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

### Microservice RPC traffic (gradient ribbons)

Enable ChordRibbonColorMode.Gradient to smoothly blend each bilateral ribbon from its source service hue to its target service hue, with wider arc padding to emphasize cluster separation.

<Demo name="Microservice RPC traffic (gradient ribbons)" />

### Regional trade & empty state

Without categories, groups cycle through Series1..4 hues automatically. When every flow is zero, ChordDiagram renders a calm empty ring centered on EmptyLabel and hides the legend.

<Demo name="Regional trade & empty state" />

## Anatomy and states

Use ChordDiagram to map mutual, two-way flows inside a closed set of 4 to 12 groups (team handoffs, microservice RPC traffic, regional trade, account switching). For one-way progression across stages use SankeyFlow; for nested hierarchies use SunburstChart.

`ChordDiagram` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Official Arc circular Chord Diagram: visualizes bilateral matrix flows around a rounded segmented ring with non-crossing reverse-cyclic quadratic Bézier ribbons, tangential outer arc labels, velocity-preserving dataset morphing, hover/keyboard spotlighting, gliding in-ring tooltip, and synchronized interactive legend — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Official Arc circular Chord Diagram: visualizes bilateral matrix flows around a rounded segmented ring with non-crossing reverse-cyclic quadratic Bézier ribbons, tangential outer arc labels, velocity-preserving dataset morphing, hover/keyboard spotlighting, gliding in-ring tooltip, and synchronized interactive legend — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- **Semantic roles**: `img`.
- **ARIA attributes**: `aria-label`, `aria-pressed`.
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
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: Official Arc circular Chord Diagram: visualizes bilateral matrix flows around a rounded segmented ring with non-crossing reverse-cyclic quadratic Bézier ribbons, tangential outer arc labels, velocity-preserving dataset morphing, hover/keyboard spotlighting, gliding in-ring tooltip, and synchronized interactive legend — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- **Performance**: Official Arc circular Chord Diagram: visualizes bilateral matrix flows around a rounded segmented ring with non-crossing reverse-cyclic quadratic Bézier ribbons, tangential outer arc labels, velocity-preserving dataset morphing, hover/keyboard spotlighting, gliding in-ring tooltip, and synchronized interactive legend — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `ChordDiagram`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveGroupId` | `string?` | `null` | Controlled isolated group id; null clears isolation. Uncontrolled when omitted. |
| `ArcCornerRadius` | `double` | `3` | Corner fillet radius of each outer group arc in logical pixels. |
| `ArcThickness` | `double` | `14` | Radial thickness of each outer group arc in logical pixels. |
| `DefaultActiveGroupId` | `string?` | `null` | Initial isolated group id for uncontrolled usage. |
| `Description` | `string?` | `null` | Optional subtitle/description rendered below Title. |
| `EmptyLabel` | `string` | `"No flows yet"` | Message centered inside the muted ring when every flow is zero. |
| `Frameless` | `bool` | `false` | When true, omits the default card border/background/shadow so the diagram embeds seamlessly inside custom layouts. |
| `IsLegendVisible` | `bool?` | `null` | Official Arc alias for ShowLegend. |
| `Label` | `string?` | `null` | Accessible chart name for assistive technology (falls back to Title or "Chord diagram"). |
| `LabelGap` | `double` | `8` | Radial gap between the outer edge of the ring and tangential arc labels in pixels (default 8). |
| `PadAngle` | `double` | `0.04` | Angular gap in radians between neighbouring outer group arcs. |
| `RibbonColorMode` | `ChordRibbonColorMode` | `Dominant` | Dominant (official Arc sender hue) or Gradient (smooth source-to-target linear gradient). |
| `RibbonInset` | `double` | `3` | Radial gap between the inner edge of the outer ring and the chord ribbons. |
| `RingSize` | `double?` | `null` | Official Arc alias for Size (ring diameter in logical pixels). |
| `ShowLegend` | `bool` | `true` | Shows the interactive group legend (default true). Overridden by IsLegendVisible when set. |
| `Size` | `float` | `340` | Ring diameter in logical pixels (default 340). Overridden by RingSize when set. |
| `Title` | `string?` | `null` | Optional visible title rendered above the diagram. |
| `Categories` | `IReadOnlyList<ChordCategory>?` | `null` | Optional categories mapping related groups to shared Series1..4 hues and rendering a category strip. |
| `Groups` | `IReadOnlyList<ChordGroup>` | `[]` | Groups arranged clockwise around the outer ring. Stable Ids preserve spring morphing across datasets. |
| `Matrix` | `IReadOnlyList<IReadOnlyList<double>>` | `[]` | Square N×N matrix where Matrix[i][j] is directed flow from Groups[i] to Groups[j]. Diagonal is ignored. |
| `ActiveGroupChanged` | `Action<ChordActiveGroupChangedEventArgs>?` | `null` | Official Arc event callback raised with full ChordActiveGroupChangedEventArgs. |
| `FormatValue` | `Func<double, string>?` | `null` | Formats flows and totals in tooltips, legend rows, and accessibility readings. |
| `OnActiveGroupChanged` | `Action<string, ChordGroup>?` | `null` | Raised when isolation changes (legacy callback signature). |
| `ValueFormatter` | `Func<double, string>?` | `null` | Official Arc alias for FormatValue. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentActiveGroupId` | `string?` | `not extracted` | Read-only current active group id state exposed by the component. |
| `DimValue` | `double` | `not extracted` | Read-only dim value state exposed by the component. |
| `EffectiveHighlightedGroup` | `int` | `not extracted` | Read-only effective highlighted group state exposed by the component. |
| `EffectiveLockedGroupIndex` | `int` | `not extracted` | Read-only effective locked group index state exposed by the component. |
| `FlowTable` | `string` | `not extracted` | Read-only flow table state exposed by the component. |
| `HoveredGroup` | `int` | `not extracted` | Read-only hovered group state exposed by the component. |
| `HoveredRibbon` | `int` | `not extracted` | Read-only hovered ribbon state exposed by the component. |
| `IsMorphing` | `bool` | `not extracted` | Read-only is morphing state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | Read-only is motion running state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | Read-only is tooltip open state exposed by the component. |
| `KeyGroup` | `int` | `not extracted` | Read-only key group state exposed by the component. |
| `KeyRibbon` | `int` | `not extracted` | Read-only key ribbon state exposed by the component. |
| `Model` | `ChordLayoutModel` | `not extracted` | Read-only model state exposed by the component. |
| `RibbonRevealValue` | `double` | `not extracted` | Read-only ribbon reveal value state exposed by the component. |
| `RingRevealValue` | `double` | `not extracted` | Read-only ring reveal value state exposed by the component. |
| `Summary` | `string` | `not extracted` | Accessible summary of groups, ribbons, total volume, and inbound/outbound totals. |
| `TooltipLines` | `IReadOnlyList<string>` | `not extracted` | Read-only tooltip lines state exposed by the component. |
| `TooltipRect` | `Rect` | `not extracted` | Read-only tooltip rect state exposed by the component. |

## Supporting types

### `ChordActiveGroupChangeSource` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Code` | `0` | ActiveGroupId was set from code or a binding. |
| `Arc` | `1` | An outer ring arc was clicked or tapped. |
| `Ribbon` | `2` | A chord ribbon was clicked or tapped. |
| `Legend` | `3` | A legend row was clicked, tapped, or invoked. |
| `Keyboard` | `4` | The keyboard locked or released isolation. |

### `ChordActiveGroupChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `GroupId` | `string?` | `—` | Id of the isolated group, or null when isolation was cleared. |
| `PreviousGroupId` | `string?` | `—` | Id of the previously isolated group, or null. |
| `Group` | `ChordGroup?` | `—` | The isolated group, or null when isolation was cleared or the id does not match a group. |
| `ChangeSource` | `ChordActiveGroupChangeSource` | `—` | What changed the isolated group. |

### `ChordCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `ChordGroup` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Category` | `string?` | `—` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `ChordLayoutModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Groups` | `IReadOnlyList<ChordModelGroup>` | `—` | Collection data supplied by the consuming application. |
| `Categories` | `IReadOnlyList<ChordCategory>` | `—` | Collection data supplied by the consuming application. |
| `Ribbons` | `IReadOnlyList<ChordModelRibbon>` | `—` | Collection data supplied by the consuming application. |
| `Total` | `double` | `—` | Numeric value supplied by the consuming application. |
| `HasCategories` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsEmpty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `ChordModelGroup` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Source` | `ChordGroup` | `—` | Structured data supplied by the consuming application. |
| `CategoryId` | `string?` | `—` | Text data supplied by the consuming application. |
| `CategoryIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Sent` | `double` | `—` | Total outbound flow (row sum of the matrix, excluding the diagonal). |
| `Received` | `double` | `—` | Total inbound flow (column sum of the matrix, excluding the diagonal). |
| `SentShare` | `double` | `—` | Share of all flows that leave this group (0 to 1). |
| `ReceivedShare` | `double` | `—` | Share of all flows that arrive at this group (0 to 1). |
| `StartAngle` | `double` | `—` | Start angle in clockwise radians from 12 o'clock. |
| `EndAngle` | `double` | `—` | End angle in clockwise radians from 12 o'clock. |
| `MidAngle` | `double` | `—` | Numeric value supplied by the consuming application. |
| `SweepAngle` | `double` | `—` | Numeric value supplied by the consuming application. |
| `RibbonIndices` | `int[]` | `—` | Connected ribbon indices ordered largest total flow first, then outbound descending, then partner index. |

### `ChordModelRibbon` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Key` | `string` | `—` | Order-independent canonical pair key for matching across datasets. |
| `GroupA` | `int` | `—` | Numeric value supplied by the consuming application. |
| `GroupB` | `int` | `—` | Numeric value supplied by the consuming application. |
| `GroupAId` | `string` | `—` | Text data supplied by the consuming application. |
| `GroupBId` | `string` | `—` | Text data supplied by the consuming application. |
| `ValueAB` | `double` | `—` | Directed flow from GroupA to GroupB. |
| `ValueBA` | `double` | `—` | Directed flow from GroupB to GroupA. |
| `Total` | `double` | `—` | Numeric value supplied by the consuming application. |
| `DominantGroup` | `int` | `—` | Numeric value supplied by the consuming application. |
| `SourceStartAngle` | `double` | `—` | Sub-arc start on GroupA in clockwise radians from 12 o'clock. |
| `SourceEndAngle` | `double` | `—` | Sub-arc end on GroupA in clockwise radians from 12 o'clock. |
| `TargetStartAngle` | `double` | `—` | Sub-arc start on GroupB in clockwise radians from 12 o'clock. |
| `TargetEndAngle` | `double` | `—` | Sub-arc end on GroupB in clockwise radians from 12 o'clock. |

### `ChordRibbonColorMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Dominant` | `0` | Official Arc default: each ribbon takes the hue of its dominant sender. |
| `Gradient` | `1` | Smooth linear gradient interpolating between source and target group hues. |

## Related

- [Sunburst](/arc/sunburst-chart): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](/arc/sankey-flow): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](/arc/funnel-chart): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](/arc/radar-chart): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](/arc/realtime-stream): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

## Source

- `src/AwA.Arc.AdvancedCharts/ChordDiagram.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
