---
title: "Sunburst"
summary: "Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting."
---

<Demo name="Annual cost breakdown" />

## When to use

`SunburstChart` divides a total across 2 to 4 hierarchical levels simultaneously. Each concentric ring represents one depth level of the tree, and each annular sector's angular span is its share of the node at the center. Readers can inspect both top-level branches and nested sub-parts on one circle, spotlight ancestor trails on hover, and click any branch or legend row to drill down smoothly on a shared spring with a breadcrumb trail back out.

- **Annual budget and cost breakdowns**: Place departments on the inner ring, cost categories on the second ring, and line items or vendors on the third (`Annual cost breakdown`).
- **Storage and quota trees**: Show folders within folders where the center odometer rolls to the focused directory's total (`Custom depth, inline nodes & empty state`).
- **Library loans, inventory, or ticket taxonomies**: Pair `FocusedId` and `FocusedIdChanged` with external branch buttons (`Controlled focus`) so navigation stays synchronized across breadcrumbs, segments, center ring, and legend.
- **Cloud spend by account, service, and region**: Highlight multi-level shares while keeping exact totals accessible in the interactive legend.

## When not to use

- **Exact comparison of close numeric values**: Viewers judge linear bar lengths more accurately than angles; use [Bar chart](/arc/bar-chart).
- **A single level of parts**: When there is no nested hierarchy to drill into, use [Donut chart](/arc/donut-chart).
- **Many small leaf nodes that all require visible labels**: Rectangles accommodate text better than thin arcs; use [Treemap](/arc/treemap).
- **Changes over continuous time**: use [Line chart](/arc/line-chart) or [Streamgraph](/arc/streamgraph).
- **Line-by-line exploration of a deep tree**: use [Tree view](/arc/tree-view) or [Data grid](/arc/data-grid).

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

<SunburstChart Label="Annual costs"
               Root="@_costRoot"
               FocusedId="@_focusedId"
               Depth="3"
               HoleRatio="0.30"
               ShowLegend="true"
               ShowTooltip="true"
               FocusedIdChanged="@HandleFocusChanged" />
```

### Imperative C# usage

```csharp
var chart = new SunburstChart
{
    Label = "Annual costs",
    Depth = 3,
    ValueFormatter = v => $"${v:#,0}K",
    Root = new SunburstNode("all", "All costs", children:
    [
        new SunburstNode("people", "People", children:
        [
            new SunburstNode("crew", "Crew", 2060),
            new SunburstNode("shore", "Shore staff", 430),
        ]),
        new SunburstNode("fleet", "Fleet", 2975),
    ]),
    FocusedIdChanged = e => UpdateBreadcrumbStatus(e.Id, e.ChangeSource),
};
```

## Examples

### Controlled focus

Bind `FocusedId` and listen to `FocusedIdChanged` to jump between branches from external buttons while staying synchronized with segment, center-ring, breadcrumb, and legend interactions (`SunburstFocusChangeSource`).

<Demo name="Controlled focus" />

### Custom depth, inline nodes & empty state

Set `Depth = 2` to display two concentric rings at a time (expanding them to fill the circle as you drill deeper), use `Items` with `Label` for flat inline trees without an explicit `Root`, and hide the legend with `IsLegendVisible = false`. When the total value is zero, `SunburstChart` renders a calm empty ring centered on `EmptyLabel`.

<Demo name="Custom depth, inline nodes & empty state" />

## Anatomy and states

### Anatomy

1. **Interactive breadcrumb (`role="navigation"`)**: Displays the path from `Root` (or `RootLabel`) down to the current center node (`aria-current` on the active crumb); clicking any earlier crumb zooms smoothly back out.
2. **Concentric annular rings (`Depth`, `SegmentGap`, `SegmentCorner`)**: Up to `Depth` levels below the center node, tinted sequentially in OKLab lightness steps from each top-level branch's series hue.
3. **Center zoom-out disc (`HoleRatio`)**: Displays the current center node's label and rolling-digit total (`ValueFormatter`); clicking or tapping zooms out one level toward the root.
4. **Auto-oriented arc labels**: Tangent or radial labels drawn inside segments wide enough to fit cleanly; smaller slices stay accessible in the tooltip and legend.
5. **Synchronized child legend (`ShowLegend` / `IsLegendVisible`)**: Lists the direct children of the current center node with formatted values and percentage shares, supporting hover spotlighting and click drill-down.
6. **Floating 3-row tooltip (`ShowTooltip`)**: Displays the hovered or focused segment's path, formatted value, and share of its parent.

### Controlled focus & data rules

- Setting `FocusedId` to `null` targets the root; targeting a leaf node focuses its parent (since leaves have no children to expand); unknown ids fall back to the root.
- Give every `SunburstNode` a unique, stable `Id` so replacing `Root` morphs surviving nodes smoothly to their new angles. Negative or non-finite leaf values count as `0`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Keep visible `Depth` to 2–4 rings so radial segments stay wide enough to click and label cleanly.
- Provide `ValueFormatter` (or `FormatValue`) with explicit units—digits inside the formatted string roll smoothly in the center odometer while surrounding text stays stationary.
- Leave `ShowLegend = true` when branches have many narrow leaves whose arc labels hide automatically.

## Motion

- **Angular + radial spring zoom**: Every annular sector interpolates angles and ring radii on a shared spring array (`0.62 s` zoom, `0.9 s` initial clockwise reveal), preserving velocity if a drill-down is interrupted mid-flight.
- **Rolling odometer & ancestor spotlighting**: Center totals roll digits while hovering fades non-ancestor branches smoothly on `UIClock`-driven `DrawingSurface` paints with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring sweeps, zooms, and rolling totals; **Reduced** jumps arcs with quick label crossfades; **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: The ring canvas uses `role="img"` with `aria-label` and `aria-roledescription` backed by live `Reading` announcements (`"People, Crew, $2,060K, 82.7% of People"`); the breadcrumb bar uses `role="navigation"` with `aria-current` on the active node.
- **Non-color cues**: Arc labels, center totals, breadcrumbs, and legend rows convey the exact same hierarchy and percentages without relying on hue alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves focus between breadcrumb links, the sunburst rings (focusing the first segment), and legend rows. |
| `ArrowLeft` / `ArrowRight` | Steps to the previous or next sibling segment (wrapping around the ring). |
| `Home` / `End` | Jumps to the first or last sibling segment in the current ring. |
| `ArrowDown` | Moves inward to the first child segment (drilling down if deeper than `Depth`). |
| `ArrowUp` | Moves outward to the parent segment, or zooms out one level from the innermost ring. |
| `Enter` or `Space` | Drills into the focused branch segment (focusing its first child), or activates a breadcrumb/legend item. |
| `Escape` or `Backspace` | Zooms out one level toward the root; at the root, clears the active segment highlight. |

## API reference

Public properties and callbacks on `SunburstChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultFocusedId` | `string?` | `null` | Initial focused node id for uncontrolled usage. |
| `Depth` | `int` | `3` | Maximum number of concentric rings visible at once (minimum `1`). |
| `Description` | `string?` | `null` | Optional subtitle rendered below `Title`. |
| `EmptyLabel` | `string` | `"No data yet"` | Message centered inside the empty ring when total value is zero. |
| `FocusedId` | `string?` | `null` | Controlled center node id (`null` = root; leaf resolves to parent; unknown resolves to root). |
| `Frameless` | `bool` | `false` | Omits the default card border, background, and shadow for seamless embedding. |
| `HoleRatio` | `double` | `0.30` | Center hole radius as a fraction of the outer ring radius. |
| `IsLegendVisible` | `bool?` | `null` | Official Arc alias for `ShowLegend`. |
| `Label` | `string?` | `null` | Accessible chart name and first breadcrumb label when using inline `Items`. |
| `Root` | `SunburstNode?` | `null` | Root of the hierarchy tree; its `Label` names the first breadcrumb (wins over `Items`). |
| `RootLabel` | `string` | `"All teams"` | Fallback root breadcrumb label when `Root` and `Label` are not set. |
| `SegmentCorner` | `double` | `3.0` | Corner fillet radius in pixels for every annular sector. |
| `SegmentGap` | `double` | `2.0` | Parallel pixel gap separating neighbouring segments radially and angularly. |
| `ShowLegend` | `bool` | `true` | Shows the synchronized legend of the center node's children (overridden by `IsLegendVisible`). |
| `ShowTooltip` | `bool` | `true` | Shows the floating 3-row tooltip when hovering or focusing segments. |
| `Size` | `float` | `340` | Ring diameter in logical pixels (clamped to `[120, 640]`). |
| `Title` | `string?` | `null` | Optional visible title rendered above the chart. |
| `Unit` | `string?` | `null` | Optional unit label retained for compatibility. |
| `Items` | `IReadOnlyList<SunburstNode>` | `[]` | Top-level nodes wrapped under a synthetic root named by `Label`/`RootLabel` when `Root` is `null`. |
| `FocusedIdChanged` | `Action<SunburstFocusedIdChangedEventArgs>?` | `null` | Raised on every center change with `Id`, `PreviousId`, `Node`, and `ChangeSource`. |
| `FormatValue` | `Func<double, string>?` | `null` | Legacy value formatter for center, legend, tooltip, and reading. |
| `OnFocusedIdChanged` | `Action<string?, SunburstNode>?` | `null` | Convenience callback raised with `(focusedIdOrNull, centerNode)` on focus change. |
| `OnNodeClick` | `Action<SunburstNode>?` | `null` | Raised when a segment or legend row is clicked. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Official Arc alias for `FormatValue`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveNodeId` | `string?` | `null` | Read-only id of the currently hovered or keyboard-focused segment. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` invocations for diagnostics. |
| `CenterPoint` | `Point` | `default` | Read-only center coordinate of the sunburst rings in logical pixels. |
| `CurrentCenterNode` | `SunburstNode` | `—` | Read-only `SunburstNode` currently anchored at the center. |
| `CurrentFocusedId` | `string?` | `null` | Read-only id of the currently focused center node (`null` at root). |
| `DimValue` | `double` | `0` | Read-only normalized dimming progress (`0..1`) for spotlighting ancestor chains. |
| `IsAnimating` | `bool` | `false` | Read-only flag indicating whether reveal, zoom, or tooltip springs are running. |
| `IsTooltipOpen` | `bool` | `false` | Read-only flag indicating whether the floating tooltip is open. |
| `LabelFadeValue` | `double` | `1` | Read-only normalized arc label opacity during zoom transitions. |
| `Reading` | `string` | `""` | Read-only accessible readout string for the active segment or center node. |
| `RingRadius` | `double` | `0` | Read-only computed outer ring radius in logical pixels. |
| `TooltipLines` | `IReadOnlyList<string>` | `[]` | Read-only text lines currently displayed in the floating tooltip. |
| `TooltipPresence` | `double` | `0` | Read-only normalized tooltip fade/presence progress (`0..1`). |

## Supporting types

### `SunburstFocusChangeSource` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Code` | `0` | `FocusedId` was updated from code or a declarative binding. |
| `Segment` | `1` | A branch segment was clicked, tapped, or navigated via keyboard. |
| `Breadcrumb` | `2` | A breadcrumb item was clicked or activated. |
| `Legend` | `3` | A child legend row was clicked or activated. |
| `Center` | `4` | The center ring was clicked/tapped, or `Escape`/`Backspace` zoomed out. |

### `SunburstFocusedIdChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Identifier of the node now at the center (the root's own id when at root). |
| `PreviousId` | `string` | `—` | Identifier of the node previously at the center. |
| `Node` | `SunburstNode` | `—` | The `SunburstNode` instance now at the center. |
| `ChangeSource` | `SunburstFocusChangeSource` | `Code` | Input source that triggered the center change. |

### `SunburstNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique node identifier used for spring morphing and `FocusedId`. |
| `Label` | `string` | `—` | Display label shown in arc labels, breadcrumbs, legend, and tooltip. |
| `Value` | `double` | `0` | Leaf value (branch totals are automatically summed from `Children`). |
| `Color` | `Color?` | `null` | Optional explicit color overriding automatic branch tinting. |
| `Children` | `IReadOnlyList<SunburstNode>?` | `null` | Nested child nodes; leaves omit `Children` or pass `null`. |

## Related

- [Treemap](/arc/treemap): Space-filling nested rectangles when many small leaves need visible labels.
- [Donut chart](/arc/donut-chart): Single-level circular part-to-whole breakdown.
- [Sankey flow](/arc/sankey-flow): Multi-stage flow diagram with branching and merging paths.
- [Tree view](/arc/tree-view): Expandable hierarchical list for browsing deep node trees item by item.
- [Data grid](/arc/data-grid): Tabular inspection of every hierarchical record and exact value.

## Source

- `src/AwA.Arc.AdvancedCharts/SunburstChart.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
