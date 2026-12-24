---
title: "Countdown"
summary: "Live UIClock-driven countdown display with tabular digit tiles and playback controls."
---

<Demo name="Duration with Pause" />

## When to use

`Countdown` — Live UIClock-driven countdown display with tabular digit tiles and playback controls.

- Use when you need live UIClock-driven countdown display with tabular digit tiles and playback controls.
- **Short and long-running jobs**: communicate upload, import, build, or sync status with deterministic or indeterminate progress.
- **Multi-step workflows**: guide users through onboarding, checkout, or setup sequences with clear completion checkpoints.
- **Quotas and loading placeholders**: show plan usage thresholds or preserve layout geometry with skeletons while data loads.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<Countdown Duration="@TimeSpan.FromMinutes(2.5)"
           AutoStart="true"
           ShowControls="true"
           OnCompleted="OnTimerDone" />
```

## Examples

### Launch Window

Durations of 1 hour or longer automatically include an HRS segment; test a short 5-second timer with Start.

<Demo name="Launch Window" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Live clock-driven countdown timer rendering crisp tabular time cards with optional Start/Pause/Reset controls.

## API reference

Public properties and callbacks on `Countdown`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoStart` | `bool` | `true` | Starts ticking immediately when mounted. |
| `Duration` | `TimeSpan` | `1 minute` | Initial countdown duration; displays HRS automatically when >= 1 hour. |
| `ShowControls` | `bool` | `false` | Renders Start/Pause and Reset pill buttons beneath the digit tiles. |
| `OnCompleted` | `Action?` | `null` | Invoked once when the remaining time reaches zero. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |

## Related

- [Progress](/arc/progress): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](/arc/progress-ring): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Skeleton](/arc/skeleton): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Stepper](/arc/stepper): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Wizard](/arc/wizard): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.

## Source

- `src/AwA.Arc.Primitives/Progress/Countdown.cs`
- NuGet package: `AwAUI.Arc`
