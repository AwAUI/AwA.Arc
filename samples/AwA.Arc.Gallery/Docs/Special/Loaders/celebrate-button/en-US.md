---
title: "Celebrate button"
summary: "A milestone action button whose work completion launches multi-shape confetti from its capsule outline, kicks the button, and morphs the label into a check."
---

<Demo name="CelebrateButton" />

## When to use

`CelebrateButton` is a 40 px accent capsule that marks a moment worth celebrating. Pressing it runs your async `Action` while displaying a 14 px spinning ring and `PendingLabel`. When the task succeeds, 44 multi-shape confetti pieces (ribbons, squares, circles, and triangles) launch from around the capsule's outline with ballistic gravity, air drag, sideways flutter, and 3D cosine tumble on an overflowing `DrawingSurface` (`ClipToBounds = false`), the capsule kicks to 1.07× and settles back, and the label crossfades through a 2 px blur into a 16 px check plus `SuccessLabel` while the width springs to fit. On failure, `ErrorLabel` appears without confetti so another press retries. After `ResetAfter` (2.4 s), the button returns to `Idle`.

- **Completing a real milestone**: publishing a site, shipping a release, finishing workspace onboarding, or sending a first invoice.
- **Onboarding checkpoints** where a brief reward builds momentum toward the next step.
- **Product demos** where the moment of completion is the centerpiece.

## When not to use

- **Routine saves and ordinary form submits**: use [Button](/arc/button) with its built-in loading state.
- **Destructive or irreversible confirmations**: use [Hold to confirm](/arc/hold-to-confirm), [Confirm morph](/arc/confirm-morph), or [Arming switch](/arc/arming-switch).
- **Dense toolbars or table rows**: confetti trajectories reach beyond the button bounds and would clutter tight layouts.
- **More than one per view**: celebration loses its impact when triggered everywhere.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Set the resting `Label` (or custom `Content`), optional `PendingLabel` and `SuccessLabel`, and `Action` (`Func<Task>?`). While `Action` runs, the button enters `Pending`; completion bursts confetti and enters `Success`; throwing an exception enters `Error` without confetti and lets the next press retry. Without an `Action`, a press transitions straight to `Success`.

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<CelebrateButton Label="Ship release"
                 PendingLabel="Shipping"
                 SuccessLabel="Shipped"
                 ErrorLabel="Try again"
                 Action="@ShipReleaseAsync" />
```

### Programmatic C#

```csharp
using AwA.Arc.Special;

var shipButton = new CelebrateButton
{
    Label = "Ship release",
    PendingLabel = "Shipping",
    SuccessLabel = "Shipped",
    Action = () => releases.ShipAsync(build),
    OnStatusChange = e =>
    {
        if (e.NewStatus == CelebrateButtonStatus.Error && e.Error is not null)
        {
            log.Warn(e.Error);
        }
    },
};
```

### States and controlled usage

| Status | What shows | Presses |
| --- | --- | --- |
| `Idle` | Resting `Content` or `Label` | Accepted; invokes `OnTrigger` and runs `Action` |
| `Pending` | 14 px spinner and `PendingLabel` (falls back to `Label`) | Ignored (`aria-disabled="true"`) |
| `Success` | 16 px check and `SuccessLabel` (`"Done"`), after confetti burst | Ignored until `ResetAfter` or `Reset()` |
| `Error` | `ErrorLabel` (`"Try again"`), no burst | Accepted; retries `Action` |

Set `Status` when external state drives the lifecycle (for example, form submission elsewhere): transitioning `Status` to `CelebrateButtonStatus.Success` plays the confetti burst. `OnStatusChanged` and `OnStatusChange` report every state change, including automatic reset after `ResetAfter` (`2400 ms` by default; `<= 0` keeps the resolved state until `Reset()` is called). Call `Celebrate()` via `OnReady` to trigger a burst manually without changing status.

### Confetti palette and reach

Each burst emits `ParticleCount` pieces (`44` by default, clamped to `0..180` live pieces) and respects `Cooldown` (`1.2 s` minimum between bursts). By default, particles sample a weighted five-tone palette derived from the active theme's accent, sunny yellow, and foreground ink; pass `ConfettiColors` to substitute an even custom palette, or set `Seed` for deterministic emission in tests. Pieces travel up to 190 px above, 150 px beside, and 110 px below the capsule, so leave clear space around the button or let an ancestor clip them.

### Content guidelines

- **Label / Content**: concise verb phrase naming the milestone — `"Ship release"`, `"Launch beta"`, `"Finish setup"`.
- **PendingLabel**: present participle matching the verb — `"Shipping"`, `"Publishing"`.
- **SuccessLabel**: one- or two-word outcome — `"Shipped"`, `"Published"`, `"All set"`.
- **ErrorLabel**: brief retry invitation — `"Try again"`, `"Retry upload"`.

### Best practices

- Return the real async `Task` from `Action` so `Pending` and `Error` stay accurate.
- Keep `Label`, `PendingLabel`, and `SuccessLabel` similar in length so capsule width transitions remain subtle.
- Reserve `CelebrateButton` for genuine milestones rather than everyday saves.

## Motion

- Pressing scales the capsule to `0.96` over 100 ms ease-out; releasing returns it to `1.0`.
- Status swaps crossfade labels through a 2 px blur and 4 px vertical drift while the capsule width follows on a critically damped spring.
- On `Success`, the capsule kicks to `1.07×` over 130 ms and settles back over 330 ms as 44 confetti pieces launch at 260–600 px/s, tumble in 3D, flutter, and fade over the final 350 ms of their 1.1–1.45 s lifespan.
- Honors `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`): **Full** plays press scale, blur swaps, width springs, kick, and confetti; **Reduced** crossfades labels in 100 ms and pulses the pending spinner opacity without confetti or kick; **Off** snaps immediately.

## Accessibility and keyboard

- The trigger renders as a native `<button type="button">` reachable via `Tab` and activated with `Enter` or `Space`. Its `aria-label` reflects the active label (`Label`, `PendingLabel`, `SuccessLabel`, or `ErrorLabel`) unless overridden via `Rest["aria-label"]`.
- While `Disabled` or `Pending`, `aria-disabled="true"` is set and clicks are ignored.
- A hidden `aria-live="polite"` announcer communicates `SuccessLabel` and `ErrorLabel` without relying on color or confetti alone—the check glyph and text replace the label.
- The confetti `DrawingSurface` has `aria-hidden="true"` and `pointer-events: none`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves focus to or from the button trigger. |
| `Enter` / `Space` | Runs `Action` (or retries from `Error`; ignored while `Pending`, `Success`, or `Disabled`). |

## Responsive and performance notes

- Fixed 40 px capsule height with 20 px horizontal padding; width adapts dynamically to the active label.
- Confetti and spinner rendering execute directly on `DrawingSurface` via `UIClock` with zero per-frame DOM rebuilds, stopping the frame loop as soon as all particles fade.

## API reference

Public properties, callbacks, and read-only state on `CelebrateButton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `"Ship release"` | Resting button label text when `Content` is not supplied. |
| `Content` | `Node?` | `null` | Optional custom resting content node; falls back to `Label`. |
| `PendingLabel` | `string?` | `null` | Shown beside the spinner while `Action` runs. `null` repeats `Label`. |
| `SuccessLabel` | `string` | `"Done"` | Shown beside the check after success and announced politely. |
| `ErrorLabel` | `string` | `"Try again"` | Shown after failure and announced politely; pressing again retries `Action`. |
| `Action` | `Func<Task>?` | `null` | Async work run on press. `null` transitions straight to `Success`. |
| `Status` | `CelebrateButtonStatus?` | `null` | Optional controlled status. Moving it to `Success` plays a burst. |
| `ParticleCount` | `int` | `44` | Confetti pieces emitted per burst (clamped to `0..180`). |
| `ResetAfter` | `TimeSpan?` | `null` | Optional reset delay override (`<= 0` stays in `Success`/`Error` until `Reset()`). |
| `ResetAfterMs` | `int` | `2400` | Milliseconds before `Success`/`Error` returns to `Idle` when `ResetAfter` is `null`. |
| `Cooldown` | `TimeSpan` | `1200 ms` | Minimum time between two confetti bursts. |
| `ConfettiColors` | `IReadOnlyList<Color>?` | `null` | Optional custom confetti colors; `null` uses the theme's weighted five-tone palette. |
| `Disabled` | `bool` | `false` | Disables interaction and dims the capsule to `0.52` opacity. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `Seed` | `int?` | `null` | Optional PRNG seed for deterministic confetti emission. |
| `OnTrigger` | `Action?` | `null` | Invoked first on every accepted press before `Action` runs. |
| `OnStatusChanged` | `Action<CelebrateButtonStatus>?` | `null` | Invoked on every status change with the new status. |
| `OnStatusChange` | `Action<CelebrateButtonStatusChangedEventArgs>?` | `null` | Invoked on every status change with old status, new status, and any exception. |
| `OnReady` | `Action<CelebrateButton>?` | `null` | Invoked once mounted so callers can call `Celebrate()` or `Reset()`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentStatus` | `CelebrateButtonStatus` | `Idle` | Read-only effective status (`Status ?? internalStatus`). |

## Supporting types

### `CelebrateButtonStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | At rest, showing `Content` or `Label`. Pressing runs `Action`. |
| `Pending` | `1` | `Action` is running; spinner and `PendingLabel` show and presses are ignored. |
| `Success` | `2` | Action succeeded; confetti bursts and the check with `SuccessLabel` shows. |
| `Error` | `3` | Action failed; `ErrorLabel` shows without confetti and pressing retries. |

### `CelebrateButtonStatusChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldStatus` | `CelebrateButtonStatus` | `—` | Status before the transition. |
| `NewStatus` | `CelebrateButtonStatus` | `—` | Status after the transition. |
| `Error` | `Exception?` | `—` | Exception thrown by `Action` when transitioning to `Error`; `null` otherwise. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full press scale, blur morphs, width spring, kick, and confetti physics. |
| `Reduced` | `1` | Reduced motion: 100 ms label crossfades and breathing spinner without confetti or kick. |
| `Off` | `2` | Disables motion and swaps states immediately without confetti. |

## Related

- [Button](/arc/button): Standard action button with loading state for routine saves and submits.
- [Confirm morph](/arc/confirm-morph): Destructive button that morphs into an inline confirmation step.
- [Slide to confirm](/arc/slide-to-confirm): Deliberate horizontal swipe confirmation for payments and transfers.
- [Feedback morph](/arc/feedback-morph): Trigger pill that springs into an inline mood rating form and thank-you pill.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/CelebrateButton.cs`
- NuGet package: `AwAUI.Arc.Special`
