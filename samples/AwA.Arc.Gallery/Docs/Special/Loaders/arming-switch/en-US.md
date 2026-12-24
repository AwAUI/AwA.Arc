---
title: "Arming switch"
summary: "Guarded two-step safety arming switch for critical actions."
---

<Demo name="ArmingSwitch" />

## When to use

`ArmingSwitch` — Guarded two-step safety arming switch for critical actions.

- Use when you need guarded two-step safety arming switch for critical actions.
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

`ArmingSwitch` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Lift or drag the cover, snap the bat toggle up until the over-centre spring throws it and the lamp flickers on, then press and hold the lamp to run ConfirmAction (or OnConfirm).
- Zero DOM rebuilds occur during animation, hover lean, drag, hold, running, or status swaps.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `group`, `switch`.
- **ARIA attributes**: `aria-checked`, `aria-description`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Zero DOM rebuilds occur during animation, hover lean, drag, hold, running, or status swaps.

## API reference

Public properties and callbacks on `ArmingSwitch`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional color for the hold ring; null uses the theme's accent. |
| `ArmLabel` | `string` | `"Arm"` | Text used for the arm label. |
| `ArmedHint` | `string` | `"Press and hold the lamp to run it."` | Text value controlling the component's armed hint content. |
| `ArmedStatusText` | `string` | `"Armed"` | Text value controlling the component's armed status text content. |
| `CoverColor` | `Color?` | `null` | Optional color for the translucent 3D cover and its shadow; null derives from the theme's accent. |
| `Description` | `string` | `""` | Descriptive text explaining the content, state, or purpose of the component. |
| `DoneHint` | `string` | `"Finished. Lift the cover to run it again."` | Text value controlling the component's done hint content. |
| `DoneStatusText` | `string` | `"Done"` | Text value controlling the component's done status text content. |
| `FailedHint` | `string` | `"It did not go through. Hold the lamp to try again."` | Text value controlling the component's failed hint content. |
| `FailedStatusText` | `string` | `"Failed"` | Text value controlling the component's failed status text content. |
| `HoldDuration` | `TimeSpan` | `TimeSpan` | How long the lamp must be held (0.3 to 6 seconds, 1.2 s by default). |
| `HoldDurationMs` | `int` | `1200` | Backwards-compatible millisecond alias for HoldDuration. |
| `HoldLabel` | `string` | `"Hold to release"` | Text used for the hold label. |
| `IsAutoSafeEnabled` | `bool` | `true` | After success, drops the cover after 1.15 s, throwing the switch back to safe. |
| `IsLocked` | `bool` | `false` | Locks cover, switch, and lamp while keeping them focusable: attempts rattle the cover and refuse. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override; null follows ArcThemeManager. |
| `OpenHint` | `string` | `"Flip the switch up to arm it."` | Text value controlling the component's open hint content. |
| `OpenStatusText` | `string` | `"Cover up"` | Text value controlling the component's open status text content. |
| `ReadyLabel` | `string` | `"Ready"` | Text used for the ready label. |
| `RunningHint` | `string` | `"Running the action."` | Text value controlling the component's running hint content. |
| `RunningStatusText` | `string` | `"Running"` | Text value controlling the component's running status text content. |
| `SafeHint` | `string` | `"Lift the cover to start."` | Text value controlling the component's safe hint content. |
| `SafeLabel` | `string` | `"Safe"` | Text used for the safe label. |
| `SafeStatusText` | `string` | `"Safe"` | Text value controlling the component's safe status text content. |
| `Title` | `string` | `"Release to production"` | Primary title displayed by the component. |
| `ConfirmAction` | `Func<Task<bool>>?` | `null` | Async action run when the hold completes. True = Done; false or exception = Failed; null succeeds at once. |
| `OnArmedChanged` | `Action<bool>?` | `null` | Invoked after armed changes; inspect the delegate signature for the updated value or event payload. |
| `OnConfirm` | `Func<bool>?` | `null` | Backwards-compatible synchronous confirmation callback used when ConfirmAction is null. |
| `OnConfirmed` | `Action?` | `null` | Invoked when the confirmed event occurs; inspect the delegate signature for its event payload. |
| `OnCoverOpenChanged` | `Action<bool>?` | `null` | Invoked after cover open changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<ArmingSwitch>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnStatusChanged` | `Action<ArmingSwitchStatus>?` | `null` | Invoked after status changes; inspect the delegate signature for the updated value or event payload. |
| `StatusChanged` | `Action<ArmingSwitchStatusChangedEventArgs>?` | `null` | Invoked after status changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcements` | `IReadOnlyList<string>` | `not extracted` | Read-only announcements state exposed by the component. |
| `CurrentHint` | `string` | `not extracted` | Read-only current hint state exposed by the component. |
| `IsArmed` | `bool` | `not extracted` | Read-only is armed state exposed by the component. |
| `IsCoverOpen` | `bool` | `not extracted` | Read-only is cover open state exposed by the component. |
| `IsRunning` | `bool` | `not extracted` | Read-only is running state exposed by the component. |
| `LastError` | `Exception?` | `not extracted` | Read-only last error state exposed by the component. |
| `Status` | `ArmingSwitchStatus` | `not extracted` | Read-only status state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ArmingSwitchStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Safe` | `0` | The safety cover is down and the switch is safe. |
| `Open` | `1` | The cover is lifted; the switch is still safe. |
| `Armed` | `2` | The switch is thrown up and the lamp is lit: holding the lamp runs the action. |
| `Running` | `3` | The hold completed and ConfirmAction is running. |
| `Done` | `4` | The action succeeded. The lamp stays green until the cover is lifted again. |
| `Failed` | `5` | The action failed. The switch stays armed, so holding the lamp again retries. |

### `ArmingSwitchStatusChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldStatus` | `ArmingSwitchStatus` | `—` | Structured data supplied by the consuming application. |
| `NewStatus` | `ArmingSwitchStatus` | `—` | Structured data supplied by the consuming application. |
| `Error` | `Exception?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Black hole](/arc/black-hole): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](/arc/shatter-button): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Celebrate button](/arc/celebrate-button): Confetti-bursting milestone confirmation button.
- [Charge session](/arc/charge-session): EV/battery charging progress session readout with pulse.
- [Dot matrix loader](/arc/dot-matrix-loader): Animated LED dot-matrix progress pattern loader.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/ArmingSwitch.cs`
- NuGet package: `AwAUI.Arc.Special`
