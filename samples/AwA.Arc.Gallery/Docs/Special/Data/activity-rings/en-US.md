---
title: "Activity rings"
summary: "Concentric rings for daily goals. Each ring fills clockwise on a spring, closes at its goal and keeps wrapping past it up to four laps, with hover inspection and a rolling legend."
---

<Demo name="ActivityRings" />

## When to use

`ActivityRings` displays a small set of daily goals as concentric rings, outer ring first. Each ring fills clockwise from 12 o'clock on a spring and closes when its value reaches its goal; beyond 100%, it keeps wrapping up to four full laps with a curved drop shadow under its leading cap so overachievement is visible at a glance. Changes spring smoothly from the current position, and hovering or focusing a ring or legend row highlights that ring, softly dims siblings, and reveals a live centered metric readout.

- **Daily health and fitness targets**: active calories, exercise minutes, stand hours, step goals, or hydration.
- **Habit and streak summaries**: render compact legend-free rings (`IsLegendVisible="false"`) side by side to summarize a full week.
- **Stretch-goal quotas**: sales, study, or utilization targets where exceeding 100% matters visually.

## When not to use

- **Exact side-by-side numeric comparisons**: rings communicate proportion by feel; use a bar chart or [Metric card](/arc/metric-card) when readers must compare exact values.
- **More than four goals**: inner rings shrink too much to distinguish reliably; use a list of progress bars or [Usage meter](/arc/usage-meter).
- **A single scalar value or hard limit**: a [Gauge](/arc/gauge), [Progress ring](/arc/progress-ring), or [Donut chart](/arc/donut-chart) is simpler.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Visuals controls once at startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<ActivityRings Label="Today's goals"
               Rings="@(new ActivityRing[]
               {
                   new("Move", 380, 520, "kcal"),
                   new("Exercise", 22, 30, "min"),
                   new("Stand", 9, 12, "hr")
               })" />
```

### C#

```csharp
using AwA.Arc.Special;

var rings = new ActivityRings
{
    Label = "Today's goals",
    Rings =
    [
        new ActivityRing("Move", 380, 520, "kcal"),
        new ActivityRing("Exercise", 22, 30, "min"),
        new ActivityRing("Stand", 9, 12, "hr"),
    ],
    OnGoalReached = ring => Console.WriteLine($"{ring.Label} completed!"),
};
```

Each `ActivityRing` compares `Value` against `Goal` (`Progress = Value / Goal`, clamped to `[0, 4]`). When `Color` is omitted, rings take the active theme's series palette in order; `EndColor` optionally overrides the sweep-gradient leading edge (otherwise a luminous OKLCH highlight is derived automatically).

### Multi-lap overflow and replay

A ring wraps past 100% up to four laps (`ActivityRings.MaxProgress`). Each overlapping lap renders above the previous one with a curved leading-cap drop shadow constrained to the ring track. When a ring transitions from below its goal to at or above 100% after mount, `OnGoalReached` fires and `Announcement` updates politely. Call `Replay()` imperatively or increment `ReplayToken` declaratively to refill the rings from zero.

### Compact rings without a legend

Set `IsLegendVisible="false"` and reduce `Diameter` (for example `48`), `RingThickness` (`5`), and `RingGap` (`1.5`) for compact multi-day strips or dashboard tiles. Directional start-cap arrows (`ShowStartArrows`) automatically hide when `RingThickness < 10`.

### Composition and shell properties

`ActivityRings` supports AwAUI shell hooks: `Class` merges Tailwind/Arc utility classes onto the root container, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- On first view or `Replay()`, rings fill clockwise outer-to-inner with `RingStagger` (90 ms apart) on a spring (`FillDuration` 900 ms, `FillBounce` 0.18) while legend digits roll up simultaneously.
- Subsequent value updates spring from the current arc position and preserve velocity if interrupted mid-flight.
- All ring arcs, start-cap arrows, hover luminosity boosts, and mini legend rings render on `DrawingSurface` via `InvalidatePaint()` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** runs spring fill, staggered reveal, and rolling digits; **Reduced** and **Off** snap rings and legend numbers directly to their target values.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| First view / `Replay()` | Rings fill sequentially on springs | Values appear immediately | Values appear immediately |
| Value change | Springs smoothly from current angle | Jumps to new value | Jumps to new value |
| Legend numbers | Digits roll | Snaps immediately | Snaps immediately |

## Accessibility and keyboard

- The root element has `role="image"`, `aria-label` set from `Label`, and `aria-description` generated by `Describe()` (for example `"Move: 380 of 520 kcal, 73 percent."`).
- A hidden live region (`role="status"`, `aria-live="polite"`) announces goal completions using `{ring.Label} {GoalReachedText}`.
- When `IsLegendVisible` is true, each legend row is keyboard-focusable (`Tab` / `Shift+Tab`, `tabindex="0"`); focusing or hovering a row or ring updates `FocusedIndex` / `HoveredIndex`, triggers `OnHoveredIndexChanged`, highlights that ring, and reveals its centered metric readout.

## Responsive behavior

- Rings render at `Diameter` (168 px default, clamped to `[20, 512]`) and shrink to fit tighter containers while maintaining layout clarity.
- Because the root uses a wrapping flex layout (`inline-flex flex-wrap items-center justify-center`), the legend automatically wraps beneath the rings when horizontal room runs out; long ring names truncate with an ellipsis.

## API reference

Public properties and callbacks on `ActivityRings`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Rings` | `IReadOnlyList<ActivityRing>?` | `null` | Concentric rings ordered outer-to-inner; defaults to Move, Exercise, and Stand when null or empty. |
| `Label` | `string` | `"Activity"` | Accessible name of the activity rings group. |
| `IsLegendVisible` | `bool` | `true` | Whether the legend with each goal's name and rolling value is shown beside the rings. |
| `Diameter` | `float` | `168` | Outer diameter of the rings in logical pixels (clamped to `[20, 512]`). |
| `RingThickness` | `float` | `15` | Stroke thickness of each ring in logical pixels (clamped to `[1.5, 48]`). |
| `RingGap` | `float` | `3` | Radial spacing between adjacent rings in logical pixels (clamped to `[0, 24]`). |
| `LegendSpacing` | `float` | `24` | Spacing between the rings canvas and legend in logical pixels (clamped to `[4, 64]`). |
| `ShowStartArrows` | `bool` | `true` | Whether to render directional arrow glyphs inside the 12 o'clock start caps when `RingThickness >= 10`. |
| `FillDuration` | `TimeSpan` | `900 ms` | Visual fill duration of the ring spring. |
| `FillBounce` | `double` | `0.18` | Spring bounce factor in `[0, 0.9]`. |
| `RingStagger` | `TimeSpan` | `90 ms` | Stagger delay between rings on first view or `Replay()`. |
| `GoalReachedText` | `string` | `"goal reached"` | Suffix announced after a goal's name when its ring closes. |
| `ReplayToken` | `int` | `0` | Incrementing this token declaratively invokes `Replay()` without needing a component ref. |
| `OnGoalReached` | `Action<ActivityRing>?` | `null` | Invoked when a ring transitions from below its goal to at or above 100% after mount. |
| `OnHoveredIndexChanged` | `Action<int?>?` | `null` | Invoked whenever the active hovered or focused ring index changes (`null` when cleared). |
| `HoveredIndex` | `int?` | `—` | Read-only index of the currently hovered ring (`null` when none). |
| `FocusedIndex` | `int?` | `—` | Read-only index of the currently keyboard-focused ring (`null` when none). |
| `Announcement` | `string?` | `—` | Read-only latest polite live announcement emitted when a ring closes its goal. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ActivityRing` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Short goal name shown in the legend and screen-reader description. |
| `Value` | `double` | `—` | Current completed amount toward the goal. |
| `Goal` | `double` | `100.0` | Target value representing 100% (one full lap). |
| `Unit` | `string?` | `null` | Optional unit suffix such as `"kcal"`, `"min"`, or `"hr"`. |
| `Color` | `Color?` | `null` | Optional base stroke color; defaults to the theme series color for that ring index. |
| `EndColor` | `Color?` | `null` | Optional sweep-gradient endpoint color for the leading edge; derived automatically in OKLCH when null. |
| `Progress` | `double` | `—` | Computed normalized progress (`Value / Goal`), clamped to `[0, ActivityRings.MaxProgress]`. |

## Related

- [Booking pill](/arc/booking-pill): Compact interactive reservation pill with place, date range, and guest pickers.
- [Date reel](/arc/date-reel): Tactile cylindrical three-wheel date picker.
- [Gauge](/arc/gauge): Single-value radial gauge on a numeric scale.
- [Usage meter](/arc/usage-meter): Linear quota bar with a hard limit.

## Source

- `src/AwA.Arc.Special.Visuals/Data/ActivityRings.cs`
- NuGet package: `AwAUI.Arc.Special`
