---
title: "Slope chart"
summary: "Two-period before/after slopegraph with cluster-centered collision-relaxed labels, elbow leaders, directional delta tinting, and rank deltas."
---

<Demo name="Conversion rate by channel" />

## When to use

`SlopeChart` compares 3 to 10 items across exactly two moments (`StartLabel` and `EndLabel`) on a shared vertical scale. Each item draws as a line connecting its start value to its end value, paired with collision-relaxed side labels, optional rank movement badges (`IsRankVisible`), and inline midpoint delta pills so readers see magnitude changes and rank crossings at a glance.

- **Conversion rate by acquisition channel (`Q1` vs. `Q2`)**: spotlight a focal channel with `HighlightKey="search"` while peer channels step back into calm neutral ink and rank badges report `"up 2 to rank 1"`.
- **Package adoption or before/after rollouts**: omit `HighlightKey` in `SlopeColorMode.Auto` (or force `Directional`) to color gains in semantic `Success`, losses in `Danger`, and flat items neutral, clicking any line to pin its spotlight.
- **Clustered endpoints with tight labels**: rely on cluster-centered `SlopeLabelLayout.Relax` and 3-segment elbow leaders whenever several series start or finish within pixels of one another.
- **Two-quarter competitive or team reviews**: track both value deltas (`ChangeFormatter`) and rank reversals across period toggles by keeping each `SlopeItem.Key` stable.

## When not to use

- **Three or more time periods**: use [Line chart](/arc/line-chart) when a continuous time axis spans multiple intervals.
- **Single-period values without a before/after pairing**: use [Bar chart](/arc/bar-chart) for ranked single-moment comparisons or lists longer than ~10 items.
- **Parts of a single whole**: use [Donut chart](/arc/donut-chart) or [Split bar](/arc/split-bar).
- **Full observation distributions per group**: use [Ridgeline](/arc/ridgeline) when spread and skew matter more than two aggregate points.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and chart controls once during application startup:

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

<SlopeChart Label="Conversion rate by channel"
            StartLabel="Q1"
            EndLabel="Q2"
            HighlightKey="search"
            ValueFormatter="@(v => $"{v:0.0}%")"
            ChangeFormatter="@((d, _) => $"{(d >= 0 ? "+" : "−")}{Math.Abs(d):0.0} pts")"
            Items="@_channels"
            ActiveKey="@_activeKey.Value"
            OnActiveChanged="@((key, _) => _activeKey.Value = key)" />

@code {
    readonly SlopeItem[] _channels = SlopeChartDemo.ChannelQ1Q2;
    readonly State<string?> _activeKey = new(null);
}
```

### Programmatic C# usage

```csharp
var chart = new SlopeChart
{
    Title = "Quarterly package adoption (%)",
    Description = "Hover to preview · click or press Enter to pin",
    StartLabel = "Q1 2026",
    EndLabel = "Q4 2026",
    ColorMode = SlopeColorMode.Directional,
    ValueFormatter = v => $"{v:0}%",
    Items = SlopeChartDemo.PackageAdoption,
    OnActiveChanged = (key, item) => Console.WriteLine($"{key}: {item.Start} -> {item.End}"),
};
```

## Examples

### Directional delta coloring & click pinning

Without `HighlightKey`, `SlopeChart` in `Auto` mode colors upward slopes in semantic `Success`, downward slopes in `Danger`, and flat items in neutral ink. Click any line or label (or press `Enter`/`Space`) to pin its spotlight and inline delta pill.

<Demo name="Directional delta coloring & click pinning" />

### Cluster-centered collision relaxation & elbow leaders

Even when five series start or finish within a few pixels of each other, cluster-centered `SlopeLabelLayout.Relax` keeps every label separated (`LabelGap` 20 px) and draws crisp 3-segment elbow connectors back to each endpoint dot.

<Demo name="Cluster-centered collision relaxation & elbow leaders" />

## Anatomy and states

`SlopeChart` renders onto a retained `DrawingSurface` with zero per-frame DOM rebuilds:

1. **Column headers** (`StartLabel`, `EndLabel`): headings centered above the two 1 px vertical value rails.
2. **Slope lines & dots**: 2 px round-capped lines with surface-outlined 4 px endpoint dots (`ColorMode`: `Auto`, `Directional`, or `Neutral`; `HighlightKey` spotlights one story item in `Series1`).
3. **Collision-relaxed side labels & elbow leaders** (`LabelGap` 20 px): start column renders `Label` + formatted `Start` value; end column renders formatted `End` value + optional rank movement badge (`IsRankVisible`).
4. **Inline delta pill & tooltip** (`ShowDeltaPill`): spotlighting an item reveals a compact midpoint delta pill on the slope line and a spring-gliding tooltip card showing start, end, delta, and rank change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **First view**: when `AnimateReveal = true`, lines draw from start to end with a short stagger while endpoint dots and labels land into place.
- **Dataset switching**: keeping `SlopeItem.Key` stable transitions lines, dots, labels, and elbow leaders smoothly on a shared 4D morph spring while rank numbers roll in the direction of movement.
- **Spotlight & tooltip**: hovering, pinning, or keyboard-selecting brings the active line forward, dims peers, and glides the tooltip smoothly to the midpoint.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays staggered reveals, 4D morph springs, and rolling ranks; **Reduced** and **Off** snap immediately to final endpoints and labels. All timing runs on `UIClock`.

## Accessibility and keyboard

- The chart surface exposes `role="img"`, `aria-label` (from `Label` or `Title`), and `aria-description` bound to `Summary` (items ordered descending by `End` value).
- `Reading` announces both values, the formatted delta, and the rank movement (e.g. `"up 1 to rank 1"`) so rank changes never rely on color or arrows alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus onto or out of the chart (reading the highest end-value item first). |
| `ArrowDown` / `ArrowRight` | Moves focus to the next item in descending end-value order. |
| `ArrowUp` / `ArrowLeft` | Moves focus to the previous item in descending end-value order. |
| `Home` / `End` | Jumps to the highest or lowest end-value item. |
| `Enter` / `Space` | Pins or unpins the spotlight on the focused item. |
| `Escape` | Clears any pinned spotlight and active reading. |

## Responsive and performance notes

- **Responsive**: below `NarrowBreakpoint` (440 px by default), side label columns narrow and typography steps down cleanly while full names stay visible in the tooltip and `Summary`; when `PlotHeight` is `NaN`, height auto-computes `max(200, Items.Count * RowPitch)`.
- **Performance**: cluster-centered collision relaxation and 4D morph interpolation run directly inside `DrawingSurface.PaintSurface` with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `SlopeChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveKey` | `string?` | `null` | Optional controlled active/spotlighted item key. |
| `AnimateReveal` | `bool` | `true` | Plays the staggered left-to-right spring reveal entrance on mount under `Full` motion. |
| `ColorMode` | `SlopeColorMode` | `Auto` | Coloring mode: `Auto` (`Directional` by default, `Neutral` when `HighlightKey` is set), `Directional`, or `Neutral`. |
| `Description` | `string?` | `null` | Optional subtitle displayed beneath `Title`. |
| `EmptyLabel` | `string` | `"No data"` | Message shown when there are no items. |
| `EndLabel` | `string` | `"After"` | Heading of the second period column. |
| `Height` | `float` | `160` | Optional explicit chart height in logical pixels (auto-sizes from `PlotHeight` or item count when unset). |
| `HighlightKey` | `string?` | `null` | Draws a focal story item in `Series1` accent; in `Auto` color mode, softens peer lines into neutral ink. |
| `IsRankVisible` | `bool` | `true` | Displays up/down rank arrows and rolling rank deltas beside each end value. |
| `Label` | `string?` | `null` | Accessible name describing what is measured (e.g. `"Conversion rate by channel"`). Falls back to `Title`. |
| `LabelGap` | `double` | `20` | Minimum vertical gap in logical pixels between collision-relaxed labels in each column. |
| `NarrowBreakpoint` | `double` | `440` | Width below which label typography steps down and side columns narrow. |
| `PlotHeight` | `double` | `NaN (auto)` | Explicit plot height in logical pixels (`NaN` computes `max(200, Items.Count * RowPitch)`). |
| `RowPitch` | `double` | `44` | Vertical pixels allocated per item when `PlotHeight` is `NaN`. |
| `ShowCard` | `bool` | `false` | Wraps the chart in an Arc panel surface even when `Title` and `Description` are empty. |
| `ShowDeltaPill` | `bool` | `true` | Renders a compact inline delta pill at the midpoint of the spotlighted slope line. |
| `StartLabel` | `string` | `"Before"` | Heading of the first period column. |
| `Title` | `string?` | `null` | Optional card header title (wraps in an Arc panel card when set). |
| `Width` | `float` | `560` | Optional explicit chart width in logical pixels (fills container width when unconstrained). |
| `Items` | `IReadOnlyList<SlopeItem>` | `[]` | Before/after comparison items (`Key`, `Label`, `Start`, `End`, optional `Color`). |
| `ChangeFormatter` | `Func<double, SlopeItem, string>?` | `null` | Formats the before-to-after delta in tooltips, pills, and accessible announcements. |
| `FormatValue` | `Func<double, string>?` | `null` | Backwards-compatible alias for `ValueFormatter`. |
| `OnActiveChanged` | `Action<string, SlopeItem>?` | `null` | Raised when pointer hover, click pin, or keyboard navigation changes the active item. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats values in columns, tooltips, and announcements (takes precedence over `FormatValue`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentActiveKey` | `string?` | `—` | Read-only key of the currently spotlighted item, or null. |
| `Data` | `IReadOnlyList<SlopeItem>` | `—` | Read-only normalized list of items currently plotted. |
| `PinnedKey` | `string?` | `—` | Read-only key of the click/Enter-pinned item, or null. |
| `PlotHeightResolved` | `double` | `—` | Read-only resolved plot height in logical pixels (excluding the 28 px column header band). |
| `Reading` | `string?` | `—` | Read-only accessible reading describing the active item's values, delta, and rank. |
| `Summary` | `string` | `—` | Read-only accessible summary enumerating items in descending `End` order. |

## Supporting types

### `SlopeColorMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Uses `Directional` colors (`Success`/`Danger`/`Neutral`) by default, switching to neutral-plus-`Series1` when `HighlightKey` is set. |
| `Directional` | `1` | Colors lines semantically by change direction (`Success` up, `Danger` down, `Neutral` flat). |
| `Neutral` | `2` | Draws non-highlighted lines in calm neutral ink brightening to `Foreground` on spotlight. |

### `SlopeItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Stable identifier preserving line identity across dataset transitions. |
| `Label` | `string` | `—` | Item name rendered in the start column, tooltip, and summary. |
| `Start` | `double` | `—` | Numeric value plotted on the first (`StartLabel`) rail. |
| `End` | `double` | `—` | Numeric value plotted on the second (`EndLabel`) rail. |
| `Color` | `Color?` | `—` | Optional explicit line and dot color overriding `ColorMode`. |

## Related

- [Line chart](/arc/line-chart): Compare three or more time points along a continuous axis.
- [Bar chart](/arc/bar-chart): Compare single-period values or lists exceeding ten items.
- [Ridgeline](/arc/ridgeline): Compare full observation distributions rather than paired endpoints.
- [Donut chart](/arc/donut-chart): Show proportional parts of a single whole.

## Source

- `src/AwA.Arc.Charts/Charts/SlopeChart.cs`
- NuGet package: `AwAUI.Arc`
