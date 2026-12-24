---
title: "Sunburst"
summary: "Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting."
---

<Demo name="Annual cost breakdown" />

## When to use

`SunburstChart` — Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.

- Use when you need hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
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

### Controlled focus

Official Arc ControlledFocus demo: bind FocusedId and listen to FocusedIdChanged to jump between branches from external buttons while staying synced with segment, centre, breadcrumb, and legend clicks.

<Demo name="Controlled focus" />

### Custom depth, inline nodes & empty state

Official Arc CustomDepth demo: Depth=2 shows two rings at a time and grows them to fill the circle when drilling deeper; IsLegendVisible=false gives full width to the ring. When total is zero, the chart renders a muted empty ring centered on EmptyLabel.

<Demo name="Custom depth, inline nodes & empty state" />

## Anatomy and states

Use SunburstChart when a total divides across 2 to 4 hierarchical levels and both top-level groups and nested sub-parts matter on one circle (budget breakdowns, storage trees, cloud spend). Use DonutChart for a single level, Treemap when many small leaves all need visible labels, and BarChart when close values must be compared precisely.

`SunburstChart` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- Official Arc hierarchical multi-ring radial SunburstChart: exact angular partition tree, OKLab parent-to-child tint ramp, parallel-gapped rounded annular sectors, auto-oriented Tangent/Radial labels hidden cleanly when narrow, hover ancestor-trail spotlighting, click-to-drill-down smooth angular+radial spring zoom on a shared SunburstSpringArray, interactive breadcrumb trail, center zoom-out ring + rolling digits odometer, floating 3-row tooltip, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Official Arc hierarchical multi-ring radial SunburstChart: exact angular partition tree, OKLab parent-to-child tint ramp, parallel-gapped rounded annular sectors, auto-oriented Tangent/Radial labels hidden cleanly when narrow, hover ancestor-trail spotlighting, click-to-drill-down smooth angular+radial spring zoom on a shared SunburstSpringArray, interactive breadcrumb trail, center zoom-out ring + rolling digits odometer, floating 3-row tooltip, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- **Semantic roles**: `img`, `navigation`.
- **ARIA attributes**: `aria-current`, `aria-label`, `aria-roledescription`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: Official Arc hierarchical multi-ring radial SunburstChart: exact angular partition tree, OKLab parent-to-child tint ramp, parallel-gapped rounded annular sectors, auto-oriented Tangent/Radial labels hidden cleanly when narrow, hover ancestor-trail spotlighting, click-to-drill-down smooth angular+radial spring zoom on a shared SunburstSpringArray, interactive breadcrumb trail, center zoom-out ring + rolling digits odometer, floating 3-row tooltip, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- **Performance**: Official Arc hierarchical multi-ring radial SunburstChart: exact angular partition tree, OKLab parent-to-child tint ramp, parallel-gapped rounded annular sectors, auto-oriented Tangent/Radial labels hidden cleanly when narrow, hover ancestor-trail spotlighting, click-to-drill-down smooth angular+radial spring zoom on a shared SunburstSpringArray, interactive breadcrumb trail, center zoom-out ring + rolling digits odometer, floating 3-row tooltip, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `SunburstChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultFocusedId` | `string?` | `null` | Initial focused node id for uncontrolled usage. |
| `Depth` | `int` | `3` | Maximum number of concentric rings visible at once (at least 1). |
| `Description` | `string?` | `null` | Optional subtitle/description rendered below Title. |
| `EmptyLabel` | `string` | `"No data yet"` | Message centered inside the empty ring when the total value is zero. |
| `FocusedId` | `string?` | `null` | Controlled centre node id (null = root; leaf resolves to parent; unknown resolves to root). |
| `Frameless` | `bool` | `false` | When true, omits the default card border/background/shadow so the chart embeds seamlessly. |
| `HoleRatio` | `double` | `0.30` | Centre hole radius as a fraction of the outer ring radius. |
| `IsLegendVisible` | `bool?` | `null` | Official Arc alias for ShowLegend. |
| `Label` | `string?` | `null` | Accessible chart name and first breadcrumb label when using inline Items. |
| `Root` | `SunburstNode?` | `null` | Root of the hierarchy tree; its Label names the first breadcrumb. Wins over Items. |
| `RootLabel` | `string` | `"All teams"` | Fallback root breadcrumb label when Root and Label are not set (default "All teams"). |
| `SegmentCorner` | `double` | `3.0` | Corner fillet radius in pixels for every annular sector. |
| `SegmentGap` | `double` | `2.0` | Parallel pixel gap between neighbouring segments radially and angularly. |
| `ShowLegend` | `bool` | `true` | Whether the synchronized legend of the centre's children is shown (default true). Overridden by IsLegendVisible. |
| `ShowTooltip` | `bool` | `true` | Shows the floating 3-row tooltip when hovering or focusing segments (default true). |
| `Size` | `float` | `340` | Ring diameter in logical pixels (clamped to [120, 640]). |
| `Title` | `string?` | `null` | Optional visible title rendered above the chart. |
| `Unit` | `string?` | `null` | Optional unit label (retained for backwards compatibility). |
| `Items` | `IReadOnlyList<SunburstNode>` | `[]` | Top-level nodes wrapped under a synthetic root named by Label/RootLabel when Root is null. |
| `FocusedIdChanged` | `Action<SunburstFocusedIdChangedEventArgs>?` | `null` | Raised on every centre change with Id, PreviousId, Node, and ChangeSource. |
| `FormatValue` | `Func<double, string>?` | `null` | Formats values in the centre, legend, tooltip, and accessible reading (legacy name). |
| `OnFocusedIdChanged` | `Action<string, SunburstNode>?` | `null` | Convenience callback raised when the centre changes: (focusedIdOrNull, centerNode). |
| `OnNodeClick` | `Action<SunburstNode>?` | `null` | Callback raised when a segment or legend row is clicked. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Official Arc alias for FormatValue. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveNodeId` | `string?` | `not extracted` | Read-only active node id state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CenterPoint` | `Point` | `not extracted` | Read-only center point state exposed by the component. |
| `CurrentCenterNode` | `SunburstNode` | `not extracted` | Read-only current center node state exposed by the component. |
| `CurrentFocusedId` | `string?` | `not extracted` | Read-only current focused id state exposed by the component. |
| `DimValue` | `double` | `not extracted` | Read-only dim value state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | Read-only is tooltip open state exposed by the component. |
| `LabelFadeValue` | `double` | `not extracted` | Read-only label fade value state exposed by the component. |
| `Reading` | `string` | `not extracted` | Read-only reading state exposed by the component. |
| `RingRadius` | `double` | `not extracted` | Read-only ring radius state exposed by the component. |
| `TooltipLines` | `IReadOnlyList<string>` | `not extracted` | Read-only tooltip lines state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | Read-only tooltip presence state exposed by the component. |

## Supporting types

### `SunburstFocusChangeSource` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Code` | `0` | FocusedId was set from code or a binding. |
| `Segment` | `1` | A segment was clicked or tapped, or the keyboard moved through the rings. |
| `Breadcrumb` | `2` | A breadcrumb was chosen. |
| `Legend` | `3` | A legend row was chosen. |
| `Center` | `4` | The centre was clicked or tapped, or Escape or Backspace zoomed out. |

### `SunburstFocusedIdChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Id of the node now at the centre (the root's own id at the root). |
| `PreviousId` | `string` | `—` | Id of the node that was at the centre. |
| `Node` | `SunburstNode` | `—` | The node now at the centre. |
| `ChangeSource` | `SunburstFocusChangeSource` | `—` | What moved the centre. |

### `SunburstNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Id of the node now at the centre (the root's own id at the root). |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Children` | `IReadOnlyList<SunburstNode>?` | `—` | Collection data supplied by the consuming application. |

## Related

- [Sankey flow](/arc/sankey-flow): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](/arc/funnel-chart): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](/arc/radar-chart): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](/arc/realtime-stream): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.
- [Race bar chart](/arc/race-bar-chart): Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

## Source

- `src/AwA.Arc.AdvancedCharts/SunburstChart.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
