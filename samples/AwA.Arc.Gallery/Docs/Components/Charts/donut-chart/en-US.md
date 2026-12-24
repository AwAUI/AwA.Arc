---
title: "Donut chart"
summary: "Segmented circular ring chart with centered metric summary and legend."
---

<Demo name="Visits by source" />

## When to use

`DonutChart` — Segmented circular ring chart with centered metric summary and legend.

- Use when you need segmented circular ring chart with centered metric summary and legend.
- **Executive and product dashboards**: track trends, category comparisons, and composition cleanly with theme-reactive series palettes.
- **Compact inline telemetry**: embed sparklines, animated counters, or gauges directly inside KPI cards and table cells.
- **Distribution and cohort exploration**: inspect densities, period-over-period shifts, and calendar activity interactively.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<DonutChart Label="Visits by source"
            TotalLabel="Total"
            Unit="visits"
            Data="@_sources" />
```

## Examples

### Select mode (pinned slice)

Set LegendAction to Select so clicking a legend row or ring segment pins ActiveKey while hovering other rows previews them smoothly without clearing the pin.

<Demo name="Select mode (pinned slice)" />

### Ring only

Hide the legend and override CenterValue / CenterLabel for compact quota gauges; the ring remains directly keyboard-navigable with arrow keys, Enter, and Escape.

<Demo name="Ring only" />

### Empty state

When no positive values are present, DonutChart displays a calm muted track ring with the customizable EmptyLabel centered inside.

<Demo name="Empty state" />

## Anatomy and states

Use DonutChart for 2–6 parts of a single whole where share comparisons and interactive slice filtering matter. Small parts below GroupBelow automatically fold into Other when two or more qualify.

`DonutChart` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Features exact parallel-gapped annular sectors with rounded fillets, staggered spring sweep reveal, radial pop-out (+4px lift & +2px growth) with sibling dimming on hover/focus, rolling-drum centered live metric readout (Total ↔ active slice value, share & label), automatic "Other" grouping of small parts, synchronized retained DonutChartLegend with toggle/select modes and last-visible-slice protection, polar annulus hit testing, keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Features exact parallel-gapped annular sectors with rounded fillets, staggered spring sweep reveal, radial pop-out (+4px lift & +2px growth) with sibling dimming on hover/focus, rolling-drum centered live metric readout (Total ↔ active slice value, share & label), automatic "Other" grouping of small parts, synchronized retained DonutChartLegend with toggle/select modes and last-visible-slice protection, polar annulus hit testing, keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.
- **Semantic roles**: `group`.
- **ARIA attributes**: `aria-label`, `aria-roledescription`.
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

- **Responsive**: Features exact parallel-gapped annular sectors with rounded fillets, staggered spring sweep reveal, radial pop-out (+4px lift & +2px growth) with sibling dimming on hover/focus, rolling-drum centered live metric readout (Total ↔ active slice value, share & label), automatic "Other" grouping of small parts, synchronized retained DonutChartLegend with toggle/select modes and last-visible-slice protection, polar annulus hit testing, keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.
- **Performance**: Features exact parallel-gapped annular sectors with rounded fillets, staggered spring sweep reveal, radial pop-out (+4px lift & +2px growth) with sibling dimming on hover/focus, rolling-drum centered live metric readout (Total ↔ active slice value, share & label), automatic "Other" grouping of small parts, synchronized retained DonutChartLegend with toggle/select modes and last-visible-slice protection, polar annulus hit testing, keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `DonutChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveKey` | `string?` | `null` | Controlled/initial pinned segment key. |
| `AnimateOnMount` | `bool` | `true` | Plays the staggered spring sweep entrance animation on mount under Full motion. |
| `CenterLabel` | `string?` | `null` | Center label at rest (overrides TotalLabel when non-null). |
| `CenterValue` | `string?` | `null` | Optional override for the centered figure when no segment is active. |
| `Diameter` | `double` | `208` | Alias for Size matching official AwA.Arc `DonutChart.Diameter`. |
| `EmptyLabel` | `string` | `"No data yet"` | Center label shown when the chart has no positive values (default "No data yet"). |
| `Frameless` | `bool` | `false` | When true, omits the default card border/background/shadow so the chart embeds seamlessly. |
| `GroupBelow` | `double` | `0.04` | Segments below this share fold into "Other" when at least two qualify. |
| `Label` | `string?` | `null` | Accessible chart name used in ARIA labels and Summary. |
| `LegendAction` | `DonutLegendAction` | `Toggle` | Clicking a legend row toggles visibility (Toggle) or pins selection (Select). |
| `MaxSegments` | `int` | `6` | Maximum number of drawn segments, counting "Other". |
| `OtherLabel` | `string` | `"Other"` | Label for the grouped small-parts segment. |
| `RingThickness` | `double` | `24` | Alias for Thickness matching official AwA.Arc `DonutChart.RingThickness`. |
| `ShowLegend` | `bool` | `true` | Displays the synchronized interactive DonutChartLegend. |
| `ShowTooltip` | `bool` | `true` | Shows the live hover readout tooltip preview in the ring center when hovering slices (default true). |
| `Size` | `float` | `208` | Outer ring diameter in logical pixels (default 208, matching AwA.Arc's Diameter). |
| `Thickness` | `float` | `24` | Ring stroke band thickness in logical pixels (default 24). |
| `TotalLabel` | `string` | `"Total"` | Center label at rest above the total (default "Total"). |
| `Unit` | `string?` | `null` | Unit word shown beneath the resting total and in screen-reader announcements. |
| `Data` | `IReadOnlyList<ChartDatum>` | `Empty` | Ring segments with labels, numeric values, and optional color overrides. |
| `HiddenKeys` | `IReadOnlyList<string>?` | `null` | Controlled/initial hidden segment keys. |
| `OnActiveKeyChanged` | `Action<string>?` | `null` | Raised when the pinned active segment key changes. |
| `OnHiddenKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | Raised when legend toggles show or hide a segment. |
| `OnSliceClick` | `Action<DonutChartSlice>?` | `null` | Raised when a slice is clicked on the ring. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Custom formatter for center and legend values (defaults to en-US grouped). |
| `Class` | `string?` | `null` | Additional Tailwind CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `not extracted` | Read-only announcement state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Number of times Build executed (constant across reveal, hover, pop-out, and toggle reflow). |
| `CenterLabelText` | `string` | `not extracted` | Read-only center label text state exposed by the component. |
| `CenterMetaText` | `string` | `not extracted` | Read-only center meta text state exposed by the component. |
| `CenterValueText` | `string` | `not extracted` | Read-only center value text state exposed by the component. |
| `CurrentActiveKey` | `string?` | `not extracted` | Read-only current active key state exposed by the component. |
| `CurrentHiddenKeys` | `IReadOnlyList<string>` | `not extracted` | Read-only current hidden keys state exposed by the component. |
| `CurrentKey` | `string?` | `not extracted` | Read-only current key state exposed by the component. |
| `DataTableText` | `string` | `not extracted` | Read-only data table text state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `LegendBuildCount` | `int` | `not extracted` | Read-only legend build count state exposed by the component. |
| `LegendPaintCount` | `int` | `not extracted` | Read-only legend paint count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | Number of times the ring DrawingSurface painted. |
| `Slices` | `IReadOnlyList<DonutChartSlice>` | `not extracted` | Read-only slices state exposed by the component. |
| `Summary` | `string` | `not extracted` | Read-only summary state exposed by the component. |
| `Total` | `double` | `not extracted` | Read-only total state exposed by the component. |

## Supporting types

### `ChartDatum` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Accessible chart name (e.g. "Active minutes"). |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `DonutChartSlice` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `DataIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Members` | `IReadOnlyList<DonutSliceMember>?` | `—` | Collection data supplied by the consuming application. |

### `DonutLegendAction` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Toggle` | `0` | Shows or hides the segment; the rest of the ring redistributes smoothly. |
| `Select` | `1` | Pins or unpins the segment as the selected one (ActiveKey). |

### `DonutSliceMember` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `double` | `—` | Primary value carried by the model. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Gauge](/arc/gauge): 220-degree radial arc gauge with smooth track and centered value readout.

## Source

- `src/AwA.Arc.Charts/Charts/DonutChart.cs`
- NuGet package: `AwAUI.Arc`
