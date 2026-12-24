---
title: "Countdown"
summary: "Live UIClock-driven countdown display with tabular digit tiles and optional playback controls."
---

<Demo name="Duration with Pause" />

## When to use

`Countdown` displays the time remaining across a fixed `Duration` as crisp tabular `HRS`, `MIN`, and `SEC` digit tiles driven by AwAUI's `UIClock`. Use it when remaining time is a primary signal on the screen and users benefit from seeing seconds tick down smoothly—or controlling the timer directly with optional `Start`, `Pause`, and `Reset` buttons.

- **Checkout holds and ticket reservations**: hold a seat, cart, or rate lock for a fixed window (such as 15 minutes) with `ShowControls` disabled and `OnCompleted` releasing or refreshing the reservation when the clock hits zero.
- **Session timers and focus intervals**: build Pomodoro timers, assessment countdowns, or lab timeouts where users can pause, resume, and reset the timer in place via `ShowControls="true"`.
- **Launch windows and scheduled cutoffs**: display remaining time to an upcoming release window or maintenance cutoff; durations of one hour or more automatically reveal the `HRS` segment alongside `MIN` and `SEC`.
- **Deterministic headless and browser playback**: because scheduling runs through `Root?.Clock`, countdown progression stays consistent across desktop windows, browser frames, and automated UI tests.

## When not to use

- **Site-wide promotional banners with a message and CTA**: use [Announcement bar](/arc/announcement-bar) when the timer needs to sit inside a dismissible top strip alongside marketing copy and action links.
- **Measurable task completion**: use [Progress](/arc/progress) or [Progress ring](/arc/progress-ring) for uploads, imports, or builds where a percentage reflects finished work rather than elapsed time.
- **Consumption against a quota or cap**: use [Usage meter](/arc/usage-meter) for storage, seat, or API allowances measured against a threshold.
- **Data-driven totals that change with events**: use [Animated counter](/arc/animated-counter) for metrics such as active users or revenue that animate toward incoming values rather than ticking down to zero.
- **Urgent deadline alerts that must interrupt**: `Countdown` uses `role="status"` on the timer row without aggressive alerts; pair zero-completion with [Alert](/arc/alert) or [Toast](/arc/toast) when users must notice an expired deadline immediately.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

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

<div class="flex flex-col items-start gap-3">
    <span class="text-xs font-medium text-secondary">Reservation hold expires in</span>
    <Countdown Duration="@TimeSpan.FromMinutes(2.5)"
               AutoStart="true"
               ShowControls="true"
               OnCompleted="OnTimerDone" />
</div>
```

### Programmatic C# usage

```csharp
using System;
using AwA.Arc;

var timer = new Countdown
{
    Duration = TimeSpan.FromMinutes(2.5),
    AutoStart = true,
    ShowControls = true,
    OnCompleted = () => toasts.Show("Timer complete", "Countdown reached 00:00.", ToastTone.Success),
};
```

### Launch Window

Durations of 1 hour or longer automatically include an `HRS` segment alongside `MIN` and `SEC`. Setting `AutoStart="false"` with `ShowControls="true"` lets users start the timer on demand—useful for short interactive checks or user-initiated timers.

<Demo name="Launch Window" />

### Anatomy and states

1. **Digit segments** (`arc-countdown-segment`): rounded surface tiles (`min-w-[60px]`, `border-border`, `bg-surface`, `shadow-resting`) displaying two-digit tabular numerals (`00`) above uppercase unit labels (`HRS`, `MIN`, `SEC`).
2. **Separators**: colon glyphs (`:`) centered between active time segments. The `HRS` segment appears automatically whenever `Duration.TotalHours >= 1` or remaining hours exceed zero.
3. **Playback controls** (`ShowControls`): when enabled, renders a pill-shaped `Start` / `Pause` primary accent button (with Play/Pause Lucide icon) and a secondary `Reset` pill button beneath the tiles. Pressing `Start` after reaching `00:00` automatically reloads `Duration` and restarts the timer.
4. **Root state attribute**: the outer container exposes `data-slot="arc-countdown"` and `data-running="true"|"false"` for styling or test assertions.

### Composition and design tokens

`Countdown` accepts `Class` to merge custom Tailwind/Arc utility classes onto the root flex column. Internally it composes `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-surface`, `--arc-surface-muted`, `--arc-border`, `--arc-foreground`, `--arc-muted`, and `--arc-focus-ring`.

### Best practices

- **Provide surrounding context**: `Countdown` renders digit tiles and unit captions without a visible heading, so place a concise label above or beside the timer explaining what happens at zero.
- **Trigger completion side effects in `OnCompleted`**: `OnCompleted` fires once when remaining time reaches `0`, right as `_running` flips to `false`. Resetting or changing `Duration` clears the completed guard so a restarted timer can fire `OnCompleted` again.
- **Use `ShowControls` only when user control makes sense**: keep `ShowControls="false"` for read-only launch or hold windows so users are not misled into thinking they can pause a server-side deadline.

## Motion

- **Digit transitions**: under `ArcMotionLevel.Full`, visible digits animate smoothly via `ArcRollingDigits` while an `sr-only` span holds the plain text digits. Under `Reduced` or `Off` motion levels, digits render as static `Text` nodes without rolling transitions.
- **Clock scheduling**: ticks are scheduled on AwAUI's `UIClock` (clamped between 50 ms and 1000 ms) using elapsed clock delta rather than unthrottled frame loops, and all pending handles are cancelled cleanly on unmount.
- **Theme integration**: honors `ArcThemeManager.MotionLevel` automatically without per-instance configuration.

## Accessibility and keyboard

- **Status semantics**: the segment row carries `role="status"` (`Role.Status`) and exposes crisp tabular text; when `ArcRollingDigits` is active, the visual rolling element is marked `aria-hidden="true"` while an `sr-only` span exposes the current two-digit text cleanly.
- **Keyboard support**: the digit tiles themselves are non-interactive and do not enter the tab order. When `ShowControls="true"`, the `Start`/`Pause` and `Reset` `<button type="button">` elements participate in standard `Tab` navigation and activate with `Enter` or `Space`, displaying a `focus-visible:ring-2 focus-visible:ring-focus-ring` indicator.

## API reference

Public properties and callbacks on `Countdown`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Duration` | `TimeSpan` | `1 minute` | Initial countdown duration; automatically displays an `HRS` tile when `Duration.TotalHours >= 1` (or remaining hours > 0). |
| `AutoStart` | `bool` | `true` | Starts ticking immediately when mounted or when `Duration` changes. |
| `ShowControls` | `bool` | `false` | Renders `Start`/`Pause` and `Reset` pill buttons beneath the digit tiles. |
| `OnCompleted` | `Action?` | `null` | Invoked once when remaining time reaches zero. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root container. |

## Related

- [Announcement bar](/arc/announcement-bar): Dismissible banner strip for site-wide notices, countdowns, and calls to action.
- [Progress](/arc/progress): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](/arc/progress-ring): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Usage meter](/arc/usage-meter): Quota utilization bar that shifts automatically across normal, warning, and danger thresholds.
- [Animated counter](/arc/animated-counter): Spring-animated numeric counter for live data-driven metrics.

## Source

- `src/AwA.Arc.Primitives/Progress/Countdown.cs`
- NuGet package: `AwAUI.Arc`
