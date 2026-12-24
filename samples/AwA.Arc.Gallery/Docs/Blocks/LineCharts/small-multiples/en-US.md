---
title: "Small multiples"
summary: "A grid of small line charts, one per group, read as a single picture: one crosshair moves through every panel, Y axes switch between each group's own range and a shared scale, panels re-sort by value, growth, or name, and flat groups can be faded."
---

<Demo name="Small multiples" />

## When to use

`SmallMultiples` answers how multiple cohorts, markets, or product lines compare across the same timeline without tangling eight crossing lines on a single canvas. Each `SmallMultipleGroup` receives its own compact panel with identical time steps and a synchronized crosshair `Slider` so readers can inspect the whole grid at once.

- **One metric tracked across many segments**: Compare regional MRR (`North America`, `DACH & Nordics`, `United Kingdom`, `Asia-Pacific`, `France & Benelux`, `Latin America`), signups by plan, or latency by edge region.
- **Surfacing outliers and flatlines**: Sort panels by `Value`, `Growth`, or `Name`, and toggle `"Fade flat groups (< 8%)"` to dim low-variance cohorts (`opacity-40`) so fast growers stand out immediately.
- **Switching between shape and magnitude**: Toggle `Independent Y` to compare each group's relative trajectory or `Shared Y` to compare absolute scale across panels.

## When not to use

- **Two or three series best compared directly on shared axes**: Use [Line chart](/arc/line-chart) when overlapping curves remain legible on one plot.
- **Replaying one time series chronologically with event callouts**: Use [Line replay](/arc/line-replay).
- **A compact sparkline embedded inside a table cell**: Use [Sparkline](/arc/sparkline).
- **Exact numeric lookup across dozens of columns**: Use [Table](/arc/table) or [Data grid](/arc/data-grid) when tabular precision matters more than trajectory shape.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and register Arc theme tokens and analytics block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<SmallMultiples Title="Regional MRR small multiples"
                Subtitle="Compare growth trajectories side-by-side with a single synchronized crosshair across every panel."
                Groups="@_regionalGroups" />
```

### Imperative C# usage

```csharp
var grid = new SmallMultiples
{
    Title = "Weekly active teams by plan",
    Subtitle = "Synchronized 12-period trajectories across customer tiers.",
    Groups =
    [
        new SmallMultipleGroup("Enterprise", "Annual contracts", [42, 46, 51, 55, 62, 68], UnitPrefix: "", UnitSuffix: "k"),
        new SmallMultipleGroup("Pro", "Self-serve teams", [118, 121, 124, 126, 127, 129], UnitPrefix: "", UnitSuffix: "k"),
        new SmallMultipleGroup("Starter", "Free trials", [210, 198, 205, 214, 222, 238], UnitPrefix: "", UnitSuffix: "k"),
    ],
};
```

## Anatomy and states

### Anatomy

1. **Header bar (`BlockParts.HeaderBar`)**: Displays `Title`, `Subtitle`, and two `SegmentedControl` switches—Y-axis scale (`"Shared Y"` / `"Independent Y"`) and sort order (`"Value"` / `"Growth"` / `"Name"`).
2. **Crosshair & filter toolbar**: Contains the `"Crosshair: {period}"` badge, a synchronized `Slider` spanning `0` to `maxPoints - 1`, and the `"Fade flat groups (< 8%)"` `Switch`.
3. **Panel grid (`grid-cols-1 sm:grid-cols-2 lg:grid-cols-3`)**: Each `SmallMultipleGroup` panel displays:
   - `Name`, `Subtitle`, and a signed growth `Badge` (`Success` for `>= +15%`, `Danger` for `< 0%`, `Default` otherwise).
   - A `92 px`-tall `DrawingSurface` mini-plot with midline guide, translucent area fill, `2 px` rounded stroke, dashed vertical crosshair hairline, and active cursor dot.
   - Footer readout showing the active month label (`Aug`–`Jul` or `M{n}`) and formatted value (`{UnitPrefix}{value:0.#}{UnitSuffix}`).

### Scale modes, sorting, and flat dimming

- **Scale modes**: `"shared"` computes global min (`× 0.85`) and global max (`× 1.06`) across all `Groups`; `"independent"` scales each panel to `0.9 × min` through `1.06 × max` of its own `Values`.
- **Sorting**: `"value"` orders descending by latest value (`Values[^1]`), `"growth"` orders descending by percentage change from `Values[0]` to `Values[^1]`, and `"name"` sorts alphabetically (`StringComparer.Ordinal`).
- **Fade flat groups**: Groups where `|growth| < 8%` dim to `opacity-40` when the switch is enabled while keeping their grid card and signed percentage badge legible.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `BlockParts.Shell` container (`arc-block-small-multiples`), and `Rest` forwards unmatched attributes to the rendered root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Synchronized canvas repaint**: Moving the crosshair `Slider` or toggling `"Shared Y"` / `"Independent Y"` updates `PaintVersion` across every panel `DrawingSurface` in lockstep, redrawing dashed crosshair lines and cursor dots immediately.
- **Instant sort & filter feedback**: Switching sort mode or `"Fade flat groups (< 8%)"` reorders panels and applies `opacity-40` dimming without layout jitter.

## Accessibility and keyboard

- **Live region announcements**: A `BlockAnnouncer` announces Y-axis scale switches (`"Switched Y-axis scale to independent"`) and panel re-sorts (`"Sorted panels by growth"`).
- **Redundant encoding**: Growth direction and flat dimming are paired with explicit signed percentage badges (`+163.0%`, `-3.4%`) and formatted numeric readouts at the bottom of every panel, so meaning never depends solely on color or opacity.
- **Touch-friendly crosshair**: The synchronized `Slider` exposes every time step via drag or keyboard arrows without requiring pointer hover over small charts.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the Y-axis `SegmentedControl`, sort `SegmentedControl`, crosshair `Slider`, and `"Fade flat groups (< 8%)"` `Switch`. |
| `Left` / `Right` | Moves the synchronized crosshair across time periods on the `Slider`, or switches options inside a focused `SegmentedControl`. |
| `Enter` / `Space` | Toggles `"Fade flat groups (< 8%)"` when focused on the `Switch`. |

## API reference

Public properties on `SmallMultiples`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Regional MRR small multiples"` | Primary heading displayed in the block header bar. |
| `Subtitle` | `string` | `"Compare growth trajectories side-by-side with a single synchronized crosshair across every panel."` | Secondary descriptive copy displayed beneath `Title`. |
| `Groups` | `IReadOnlyList<SmallMultipleGroup>` | `DefaultGroups` (6 items) | Series groups rendered as individual chart panels inside the grid. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SmallMultipleGroup` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Primary panel heading (e.g. region or segment name). |
| `Subtitle` | `string` | `—` | Secondary descriptor displayed beneath `Name` in muted text. |
| `Values` | `IReadOnlyList<double>` | `—` | Ordered numeric observations plotted as an area-and-line mini chart. |
| `UnitPrefix` | `string` | `"$"` | Currency or unit prefix prepended to formatted crosshair readouts. |
| `UnitSuffix` | `string` | `"K"` | Unit suffix appended to formatted crosshair readouts (e.g. `"K"`, `"M"`, `"%"`). |

## Related

- [Line replay](/arc/line-replay): Chronological line chart replay with play/pause transport, speed controls, and milestone callouts.
- [Line chart](/arc/line-chart): Multi-series line chart primitive for direct curve comparison on shared axes.
- [Sparkline](/arc/sparkline): Compact inline trend chart for KPI cards and table rows.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/LineCharts/SmallMultiples.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
