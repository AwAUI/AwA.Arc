---
title: "Slope chart"
summary: "Two-period before/after slopegraph with collision-relaxed labels, directional delta tinting and isolation."
---

<Demo name="Conversion rate by channel" />

## When to use

`SlopeChart` — Two-period before/after slopegraph with collision-relaxed labels, directional delta tinting and isolation.

- Use when you need two-period before/after slopegraph with collision-relaxed labels, directional delta tinting and isolation.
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

## Examples

### Directional delta coloring & click pinning

Without a HighlightKey, SlopeChart colors upward slopes in semantic Success, downward slopes in Danger, and flat items in neutral ink. Click any line or label to pin its spotlight and inline delta pill.

<Demo name="Directional delta coloring & click pinning" />

### Cluster-centered collision relaxation & elbow leaders

Even when five series start or finish within a few pixels of each other, cluster-centered SlopeLabelLayout.Relax keeps every label separated and draws crisp 3-segment elbow connectors back to each endpoint.

<Demo name="Cluster-centered collision relaxation & elbow leaders" />

## Anatomy and states

Use SlopeChart to compare 3 to 10 items across exactly two periods when both magnitude and rank changes matter. Keep item Keys stable across period toggles so lines, dots, leaders, and rolling rank numbers morph smoothly. For three or more periods, use LineChart.

`SlopeChart` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Two-period before/after slopegraph faithfully ported 1:1 from AwA.Arc (`SlopeChart.cs`): vertical period rails, directional or highlight-focused semantic coloring, cluster-centered collision-relaxed side labels with crisp elbow connectors, rolling rank movement badges, staggered spring reveal entrance, 4D morph-spring dataset transitions, hover/click spotlight isolation with inline delta pill and spring-gliding tooltip, and full keyboard navigation — all rendered on a retained DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Keep item Keys stable across period toggles so lines, dots, leaders, and rolling rank numbers morph smoothly.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Two-period before/after slopegraph faithfully ported 1:1 from AwA.Arc (`SlopeChart.cs`): vertical period rails, directional or highlight-focused semantic coloring, cluster-centered collision-relaxed side labels with crisp elbow connectors, rolling rank movement badges, staggered spring reveal entrance, 4D morph-spring dataset transitions, hover/click spotlight isolation with inline delta pill and spring-gliding tooltip, and full keyboard navigation — all rendered on a retained DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- **Semantic roles**: `img`.
- **ARIA attributes**: `aria-description`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Two-period before/after slopegraph faithfully ported 1:1 from AwA.Arc (`SlopeChart.cs`): vertical period rails, directional or highlight-focused semantic coloring, cluster-centered collision-relaxed side labels with crisp elbow connectors, rolling rank movement badges, staggered spring reveal entrance, 4D morph-spring dataset transitions, hover/click spotlight isolation with inline delta pill and spring-gliding tooltip, and full keyboard navigation — all rendered on a retained DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- **Performance**: Two-period before/after slopegraph faithfully ported 1:1 from AwA.Arc (`SlopeChart.cs`): vertical period rails, directional or highlight-focused semantic coloring, cluster-centered collision-relaxed side labels with crisp elbow connectors, rolling rank movement badges, staggered spring reveal entrance, 4D morph-spring dataset transitions, hover/click spotlight isolation with inline delta pill and spring-gliding tooltip, and full keyboard navigation — all rendered on a retained DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `SlopeChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveKey` | `string?` | `null` | Optional controlled active/spotlighted item key. |
| `AnimateReveal` | `bool` | `true` | Plays the staggered left-to-right spring reveal entrance on mount under Full motion. |
| `ColorMode` | `SlopeColorMode` | `Auto` | Coloring mode: Auto (Directional by default, Neutral when HighlightKey is set), Directional (Success/Danger/Neutral), or Neutral. |
| `Description` | `string?` | `null` | Optional subtitle displayed beneath Title. |
| `EmptyLabel` | `string` | `"No data"` | Message shown when there are no items (default "No data"). |
| `EndLabel` | `string` | `"After"` | Heading of the second period column (default "After"). |
| `Height` | `float` | `160` | Optional explicit chart height in logical pixels. When unset, auto-sizes from PlotHeight or item count. |
| `HighlightKey` | `string?` | `null` | Draws a story item in Series1 accent; in Auto color mode, softens peer lines into calm AwA.Arc neutral ink. |
| `IsRankVisible` | `bool` | `true` | Displays up/down rank arrows and rolling rank deltas beside each end value. |
| `Label` | `string?` | `null` | Accessible name describing what is measured (e.g. "Conversion rate by channel"). Falls back to Title. |
| `LabelGap` | `double` | `20` | Minimum vertical gap in px between collision-relaxed labels in each column. |
| `NarrowBreakpoint` | `double` | `440` | Width below which label typography steps down to TypeXS and side columns narrow. |
| `PlotHeight` | `double` | `NaN (auto)` | Explicit plot height in px; NaN computes max(200, Items.Count * RowPitch). |
| `RowPitch` | `double` | `44` | Vertical pixels allocated per item when PlotHeight is auto. |
| `ShowCard` | `bool` | `false` | Wraps the chart in an Arc panel surface even when Title and Description are empty. |
| `ShowDeltaPill` | `bool` | `true` | Renders a compact inline delta pill at the midpoint of the spotlighted slope line. |
| `StartLabel` | `string` | `"Before"` | Heading of the first period column (default "Before"). |
| `Title` | `string?` | `null` | Optional card header title. When set (or ShowCard is true), wraps in an Arc panel card. |
| `Width` | `float` | `560` | Optional explicit chart width in logical pixels. When unset, fills container width (560 px unconstrained fallback). |
| `Items` | `IReadOnlyList<SlopeItem>` | `[]` | Before/after comparison items (Key, Label, Start, End, optional Color). Stable Keys morph seamlessly across dataset updates. |
| `ChangeFormatter` | `Func<double, SlopeItem, string>?` | `null` | Formats the before→after delta in tooltips, pills, and accessible announcements. |
| `FormatValue` | `Func<double, string>?` | `null` | Legacy alias for ValueFormatter. |
| `OnActiveChanged` | `Action<string, SlopeItem>?` | `null` | Raised when pointer hover, click pin, or keyboard navigation changes the active item. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats values in columns, tooltips, and announcements (takes precedence over FormatValue). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentActiveKey` | `string?` | `not extracted` | Read-only current active key state exposed by the component. |
| `Data` | `IReadOnlyList<SlopeItem>` | `not extracted` | Read-only data state exposed by the component. |
| `PinnedKey` | `string?` | `not extracted` | Read-only pinned key state exposed by the component. |
| `PlotHeightResolved` | `double` | `not extracted` | Resolved plot height in logical pixels (excluding the 28 px column header band). |
| `Reading` | `string?` | `not extracted` | Live accessible reading for the active item (matches AwA.Arc 1:1). |
| `Summary` | `string` | `not extracted` | Accessible chart summary in descending end-value order (matches AwA.Arc 1:1). |

## Supporting types

### `SlopeColorMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Uses directional semantic colors (Success up / Danger down / Neutral flat) by default, and switches automatically to AwA.Arc's calm neutral-plus-Series1 palette when HighlightKey is set. |
| `Directional` | `1` | Colors lines semantically by before→after direction (Success up, Danger down, Neutral flat). |
| `Neutral` | `2` | Draws non-highlighted lines in calm neutral ink brightening to Foreground on spotlight (official AwA.Arc monochrome style). |

### `SlopeItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Accessible name describing what is measured (e.g. "Conversion rate by channel"). Falls back to Title. |
| `Start` | `double` | `—` | Numeric value supplied by the consuming application. |
| `End` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.

## Source

- `src/AwA.Arc.Charts/Charts/SlopeChart.cs`
- NuGet package: `AwAUI.Arc`
