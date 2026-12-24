---
title: "Celebrate button"
summary: "Confetti-bursting milestone confirmation button."
---

<Demo name="CelebrateButton" />

## When to use

`CelebrateButton` — Confetti-bursting milestone confirmation button.

- Use when you need confetti-bursting milestone confirmation button.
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

`CelebrateButton` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Celebratory milestone action button achieving 1:1 fidelity with official Arc `CelebrateButton`: a 40 px accent capsule with 20 px side padding and a 13 px medium label; pressing scales to 0.96 over 100 ms ease-out and runs Action while showing a 14 px spinning ring and PendingLabel; on success, 44 multi-shape confetti pieces (ribbons, squares, circles, triangles) launch from the capsule outline with ballistic gravity, air drag, sideways flutter, and 3D cosine tumble on an overflowing DrawingSurface (`ClipToBounds = false`), the capsule kicks to 1.07× and settles back, the label morphs with a 2 px blur and 4 px vertical drift into a 16 px check + SuccessLabel while the capsule width springs to fit, and after ResetAfter (2.4 s) the button returns to rest.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-disabled`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `CelebrateButton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Cooldown` | `TimeSpan` | `TimeSpan` | Shortest time between two confetti bursts (default 1.2 s). |
| `Disabled` | `bool` | `false` | Disables interaction and dims the capsule to 0.52 opacity. |
| `ErrorLabel` | `string` | `"Try again"` | Shown after a failure, and announced politely. A press then retries Action. |
| `Label` | `string` | `"Ship release"` | Resting button label text when Content is not supplied. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to theme MotionLevel). |
| `ParticleCount` | `int` | `44` | Pieces per burst (default 44; clamped to 0..180). |
| `PendingLabel` | `string?` | `null` | Shown beside the spinner while Action runs. Null (default) repeats Label. |
| `ResetAfter` | `TimeSpan?` | `null` | Optional reset delay override. Zero or less stays in Success/Error until Reset is called. |
| `ResetAfterMs` | `int` | `2400` | How long the success or error state stays before returning to rest in milliseconds (default 2400). Zero or less stays. |
| `Seed` | `int?` | `null` | Optional PRNG seed for deterministic confetti emission. |
| `Status` | `CelebrateButtonStatus?` | `null` | Optional externally controlled status. Moving it to Success plays a burst. |
| `SuccessLabel` | `string` | `"Done"` | Shown beside the check after a success, and announced politely. |
| `ConfettiColors` | `IReadOnlyList<Color>?` | `null` | Optional custom confetti colors (picked evenly). Null uses the theme's weighted five-tone palette. |
| `Content` | `Node?` | `null` | Optional custom resting content node; falls back to Label. |
| `Action` | `Func<Task>?` | `null` | The asynchronous work a press runs. While running, Pending shows; on completion, Success bursts confetti; on exception, Error shows without confetti. When null, a press transitions straight to success. |
| `OnReady` | `Action<CelebrateButton>?` | `null` | Optional callback invoked once mounted with this instance so callers can call Celebrate or Reset. |
| `OnStatusChange` | `Action<CelebrateButtonStatusChangedEventArgs>?` | `null` | Invoked on every status change with old status, new status, and any failure exception. |
| `OnStatusChanged` | `Action<CelebrateButtonStatus>?` | `null` | Invoked on every status change with the new status. |
| `OnTrigger` | `Action?` | `null` | Invoked first on every accepted press (before Action runs). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentStatus` | `CelebrateButtonStatus` | `not extracted` | Read-only current status state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `CelebrateButtonStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | At rest, showing the button's content. A press runs the action. |
| `Pending` | `1` | The task returned by Action is running: a spinner and PendingLabel show and presses are ignored. |
| `Success` | `2` | The action succeeded: confetti bursts from the button's edges and the check with SuccessLabel shows. Presses are ignored. |
| `Error` | `3` | The exception thrown by Action when transitioning to Error; null otherwise. |

### `CelebrateButtonStatusChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldStatus` | `CelebrateButtonStatus` | `—` | The status before the change. |
| `NewStatus` | `CelebrateButtonStatus` | `—` | The status after the change. |
| `Error` | `Exception?` | `—` | The exception thrown by Action when transitioning to Error; null otherwise. |

## Related

- [Black hole](/arc/black-hole): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](/arc/shatter-button): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](/arc/arming-switch): Guarded two-step safety arming switch for critical actions.
- [Charge session](/arc/charge-session): EV/battery charging progress session readout with pulse.
- [Dot matrix loader](/arc/dot-matrix-loader): Animated LED dot-matrix progress pattern loader.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/CelebrateButton.cs`
- NuGet package: `AwAUI.Arc.Special`
