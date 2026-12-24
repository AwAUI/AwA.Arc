---
title: "Split bar"
summary: "44px proportional split bar with tinted segments, 3px solid caps, hover widening and synchronized legend."
---

<Demo name="Traffic by source" />

## When to use

`SplitBar` — 44px proportional split bar with tinted segments, 3px solid caps, hover widening and synchronized legend.

- Use when you need 44px proportional split bar with tinted segments, 3px solid caps, hover widening and synchronized legend.
- **Executive and product dashboards**: track trends, category comparisons, and composition cleanly with theme-reactive series palettes.
- **Compact inline telemetry**: embed sparklines, animated counters, or gauges directly inside KPI cards and table cells.
- **Distribution and cohort exploration**: inspect densities, period-over-period shifts, and calendar activity interactively.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Pro` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Pro

<SplitBar Title="Traffic by source"
          Description="Sessions on northwind.shop"
          Unit="sessions"
          Segments="@_segments" />
```

## Examples

### Capacity quota & remainder

Set Total larger than the sum of parts to leave the unused portion of the track open as a hollow remainder entry, and toggle ShowsPercent to switch legend readouts between percentages and formatted values.

<Demo name="Capacity quota & remainder" />

### Outside label lane & S-curve leaders

Shares too narrow to hold an inside label glide into the collision-avoided lane below the bar with cubic Bezier S-curve leader lines. Hovering any narrow sliver widens it just enough to reveal its label cleanly inside the track.

<Demo name="Outside label lane & S-curve leaders" />

## Anatomy and states

`SplitBar` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Arc Pro 100% proportional split bar matching official `AwA.Arc.SplitBar` 1:1: OKLab-mixed translucent segment fills (42% resting / 62% highlighted) with 3px solid trailing caps, 2px inner gaps and rounded outer track ends, damped-harmonic hover widening (+4.5% min boost or label fit with proportional sibling give-way), inside-bar crossfading labels, collision-avoided outside label lane with cubic Bezier S-curve leader lines, 3-line blur-crossfading odometer readout, interactive toggleable legend with last-visible refusal shake, full keyboard navigation, and Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Arc Pro 100% proportional split bar matching official `AwA.Arc.SplitBar` 1:1: OKLab-mixed translucent segment fills (42% resting / 62% highlighted) with 3px solid trailing caps, 2px inner gaps and rounded outer track ends, damped-harmonic hover widening (+4.5% min boost or label fit with proportional sibling give-way), inside-bar crossfading labels, collision-avoided outside label lane with cubic Bezier S-curve leader lines, 3-line blur-crossfading odometer readout, interactive toggleable legend with last-visible refusal shake, full keyboard navigation, and Reduced/Off motion compliance.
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

- **Responsive**: 44px proportional split bar with tinted segments, 3px solid caps, hover widening and synchronized legend.
- **Responsive**: Arc Pro 100% proportional split bar matching official `AwA.Arc.SplitBar` 1:1: OKLab-mixed translucent segment fills (42% resting / 62% highlighted) with 3px solid trailing caps, 2px inner gaps and rounded outer track ends, damped-harmonic hover widening (+4.5% min boost or label fit with proportional sibling give-way), inside-bar crossfading labels, collision-avoided outside label lane with cubic Bezier S-curve leader lines, 3-line blur-crossfading odometer readout, interactive toggleable legend with last-visible refusal shake, full keyboard navigation, and Reduced/Off motion compliance.

## API reference

Public properties and callbacks on `SplitBar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Description` | `string?` | `null` | Subtitle line under Title; null omits it. |
| `Frameless` | `bool` | `false` | When true, omits the default card border/background/padding container for seamless embedding. |
| `HighlightedIndex` | `int?` | `null` | Optional controlled highlighted segment index (-1 for none). |
| `RemainderLabel` | `string?` | `"Remaining"` | Legend label for the empty remainder when Total exceeds the visible sum; null omits it. |
| `ShowLegend` | `bool` | `true` | Shows the interactive toggleable legend below the bar. |
| `ShowReadout` | `bool` | `true` | Shows the rolling odometer readout beside the heading. |
| `ShowsPercent` | `bool` | `true` | Displays share percentages in the legend; false shows formatted values instead. |
| `Title` | `string?` | `null` | Heading above the bar (also the accessible name); null omits the heading. |
| `Total` | `double` | `NaN` | Optional capacity larger than the sum of visible parts; leaves the remainder empty on the track. |
| `TotalLabel` | `string` | `"Total"` | Readout label shown when no segment is highlighted. |
| `Unit` | `string?` | `null` | Unit word appended after values in the readout and screen-reader announcements. |
| `ValueDecimals` | `int` | `0` | Decimal digits for formatted values (0..6, default 0). Shares always show 1 decimal. |
| `ValuePrefix` | `string?` | `null` | Optional prefix before every formatted value (e.g. "$"). |
| `ValueSuffix` | `string?` | `null` | Optional suffix after every formatted value (e.g. " GB"). |
| `Width` | `float` | `0` | Optional fixed track width in logical pixels; 0 fills the container responsively. |
| `Segments` | `IReadOnlyList<SplitBarSegment>` | `[]` | Proportional shares matched by stable Id for smooth spring reflow across updates. |
| `FormatValueFunc` | `Func<double, string>?` | `null` | Custom formatter overriding built-in prefix/decimals/suffix formatting. |
| `OnHiddenChanged` | `Action<SplitBarSegment, bool>?` | `null` | Raised when a segment is hidden or restored. |
| `OnHighlightedIndexChanged` | `Action<int>?` | `null` | Raised when the highlighted segment index changes (-1 when cleared). |
| `OnSegmentClick` | `Action<SplitBarSegment>?` | `null` | Raised when a segment or legend entry is clicked. |
| `OnSegmentInvoked` | `Action<SplitBarSegmentInvokeEventArgs>?` | `null` | Raised on bar click or Enter/Space; set Handled = true to prevent keyboard toggle. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSlotCount` | `int` | `not extracted` | Read-only active slot count state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Number of times Build has executed (remains constant across hover/animation ticks). |
| `CurrentHighlightedIndex` | `int` | `not extracted` | Read-only current highlighted index state exposed by the component. |
| `CurrentShares` | `IReadOnlyList<double>` | `not extracted` | Read-only current shares state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `LaneHeight` | `double` | `not extracted` | Read-only lane height state exposed by the component. |
| `LastAnnouncement` | `string?` | `not extracted` | Read-only last announcement state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | Number of times the track DrawingSurface has painted. |
| `ReadoutLine` | `int` | `not extracted` | Read-only readout line state exposed by the component. |
| `ReadoutText` | `string` | `not extracted` | Read-only readout text state exposed by the component. |
| `RemainderShare` | `double` | `not extracted` | Read-only remainder share state exposed by the component. |
| `Shares` | `IReadOnlyList<double>` | `not extracted` | Read-only shares state exposed by the component. |
| `TrackAccessibleName` | `string` | `not extracted` | Read-only track accessible name state exposed by the component. |
| `VisibleSum` | `double` | `not extracted` | Read-only visible sum state exposed by the component. |

## Supporting types

### `SplitBarSegment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `IsHidden` | `bool` | `—` | When true, the segment starts switched off (takes no room in the bar and reads "Off" in the legend). |

### `SplitBarSegmentInvokeEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Segment` | `SplitBarSegment` | `—` | The segment that was clicked or chosen with Enter/Space. |
| `Index` | `int` | `—` | Its zero-based index among non-leaving segments. |
| `Share` | `double` | `—` | Its base share of the bar (0..1). |
| `Handled` | `bool` | `—` | Set to true to prevent Enter/Space on the track from toggling the segment off. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.

## Source

- `src/AwA.Arc.Pro/Charts/SplitBar.cs`
- NuGet package: `AwAUI.Arc.Pro`
