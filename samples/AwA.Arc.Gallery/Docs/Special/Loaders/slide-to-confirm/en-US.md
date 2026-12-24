---
title: "Slide to confirm"
summary: "Swipe-across rail trigger preventing accidental confirmation."
---

<Demo name="SlideToConfirm" />

## When to use

`SlideToConfirm` — Swipe-across rail trigger preventing accidental confirmation.

- Use when you need swipe-across rail trigger preventing accidental confirmation.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`SlideToConfirm` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Letting go before Threshold springs the thumb back.
- Letting go past it confirms: the track draws into the thumb, a spinner shows while ConfirmAction runs, and the arrow morphs into a check with ConfirmedLabel beside it.
- Arrow, Page, Home and End keys move the thumb; holding Space or Enter glides it to the end.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-disabled`, `aria-label`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `SlideToConfirm`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | The color of the liquid fill and of the success circle; null uses the theme's `ControlFill`. |
| `ConfirmedLabel` | `string` | `"Confirmed"` | Shown beside the check once the action succeeds. |
| `Disabled` | `bool` | `false` | Disables interaction and renders at 52% opacity. |
| `ErrorLabel` | `string` | `"Didn't go through, slide to retry"` | Replaces the label, in the danger color, after the action fails, until the next slide starts. |
| `IsEnabled` | `bool` | `true` | Enables or disables interaction (Arc `IsEnabled` equivalent; combined with Disabled). |
| `IsHintEnabled` | `bool` | `true` | Nudges the thumb every few seconds while idle and untouched, so people see that it moves. Only with full motion. |
| `Label` | `string` | `"Slide to confirm"` | The instruction drawn in the track and used as the slider's accessible name. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to ArcThemeManager). |
| `PendingLabel` | `string` | `"Processing"` | Shown beside the spinner while ConfirmAction runs. |
| `ResetAfter` | `TimeSpan?` | `null` | How long after success the control expands back to idle; null stays confirmed until Reset. |
| `ResetAfterMs` | `int?` | `null` | Milliseconds version of ResetAfter for backwards compatibility (null or <= 0 disables auto-reset unless ResetAfter is set). |
| `Threshold` | `double` | `0.9` | The fraction of the track the thumb must pass before letting go confirms (0.5 to 1). Below it the thumb springs back. |
| `Width` | `double?` | `null` | Optional fixed track width in logical pixels (minimum 200 px; >= 360 px uses the 64 px tall track). |
| `ConfirmAction` | `Func<Task>?` | `null` | Async work to run once a slide completes. While its task runs the control shows the spinner and PendingLabel; completion shows the check, an exception shows ErrorLabel. |
| `OnConfirm` | `Func<bool>?` | `null` | Synchronous validation callback (returns true for confirmed, false for error). Ignored if ConfirmAction is set. |
| `OnConfirmed` | `Action?` | `null` | Raised once when a slide completes (or when OnConfirm succeeds). |
| `OnReady` | `Action<SlideToConfirm>?` | `null` | Invoked on mount with this instance so parent code can call Confirm or Reset. |
| `OnStateChanged` | `Action<SlideToConfirmState>?` | `null` | Raised whenever State changes. |
| `OnStateTransition` | `Action<SlideToConfirmState, SlideToConfirmState, Exception>?` | `null` | Raised whenever State changes, with old state, new state, and any failure exception. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `LastError` | `Exception?` | `not extracted` | Read-only last error state exposed by the component. |
| `Progress` | `double` | `not extracted` | Read-only progress state exposed by the component. |
| `State` | `SlideToConfirmState` | `not extracted` | Read-only state state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `SlideToConfirmState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | At rest, waiting for a slide (also while the thumb springs back after an early release). |
| `Dragging` | `1` | The thumb is held by the pointer or glides while Space or Enter is held. |
| `Pending` | `2` | The slide completed and the task returned by ConfirmAction is running. |
| `Confirmed` | `3` | The action succeeded: the check and ConfirmedLabel show. |
| `Error` | `4` | The action failed: ErrorLabel replaces the label until the next slide. |

## Related

- [Black hole](/arc/black-hole): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](/arc/shatter-button): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](/arc/arming-switch): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](/arc/celebrate-button): Confetti-bursting milestone confirmation button.
- [Charge session](/arc/charge-session): EV/battery charging progress session readout with pulse.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/SlideToConfirm.cs`
- NuGet package: `AwAUI.Arc.Special`
