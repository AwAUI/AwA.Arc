---
title: "Line replay"
summary: "Watch a day of data unfold: the line draws itself as a clock runs, events you mark pop up on the chart when it reaches them, and you can pause, drag to any moment or change the speed."
---

<Demo name="Line replay" />

## When to use

`LineReplay` — Watch a day of data unfold: the line draws itself as a clock runs, events you mark pop up on the chart when it reaches them, and you can pause, drag to any moment or change the speed.

- Use when you need watch a day of data unfold: the line draws itself as a clock runs, events you mark pop up on the chart when it reaches them, and you can pause, drag to any moment or change the speed.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`LineReplay` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Steppable and animated day-in-the-life line chart with play/pause, speed selector (1x / 2x / 4x), timeline scrubber, and event milestone callouts that reveal as the playhead reaches them.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `LineReplay`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Subtitle` | `string` | `"Watch 24 hours of live requests unfold. Milestones reveal automatically as the playhead crosses them."` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Launch day traffic replay"` | Primary title displayed by the component. |
| `Milestones` | `IReadOnlyList<ReplayMilestone>` | `4 items` | Collection or structured milestones data consumed by the component. |
| `TimeLabels` | `IReadOnlyList<string>` | `24 items` | Collection or structured time labels data consumed by the component. |
| `Values` | `IReadOnlyList<double>` | `24 items` | Collection or structured values data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BlockStatusTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` |  |
| `Accent` | `1` |  |
| `Success` | `2` |  |
| `Warning` | `3` |  |
| `Danger` | `4` |  |

### `ReplayMilestone` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PointIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `TimeLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Detail` | `string` | `—` | Text data supplied by the consuming application. |
| `Tone` | `BlockStatusTone` | `—` | Structured data supplied by the consuming application. |

## Related

- [Small multiples](/arc/small-multiples): A grid of small line charts, one per group, read as a single picture: one crosshair moves through every panel, the y axes switch between each group's own range and a common one, panels re-sort by value, growth or name, and flat groups can be faded.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/LineCharts/LineReplay.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
