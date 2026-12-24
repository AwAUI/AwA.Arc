---
title: "Black hole"
summary: "Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion."
---

<Demo name="BlackHole" />

## When to use

`BlackHole` — Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.

- Use when you need gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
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

`BlackHole` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Gravitational delete transition matching official Arc `BlackHole` 1:1.
- Calls queue, and reduced motion fades items over 200 ms instead.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Delete` | Removes the selected item or deletes the following character. |

## Responsive and performance notes

- **Performance**: `new BlackHole()`), renders the official Arc interactive Mailbox showcase backed by the same real snapshot + pixel-warp engine.

## API reference

Public properties and callbacks on `BlackHole`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Controls the auto play behavior or state. |
| `Duration` | `TimeSpan?` | `null` | Length of a swallow (default 1.3 s, as measured in official Arc); release runs ReleaseSpeed times as long. |
| `DurationMs` | `int` | `1300` | Length of a swallow in milliseconds when Duration is not set (default 1300 ms). |
| `HoleRadius` | `float` | `5.5` | Resting radius of the black core in DIP (default 5.5; grows +40% to 7.7 while eating). The lens scales with it. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g. for Reduced Motion demos without changing global theme). |
| `ReleaseSpeed` | `double` | `0.92` | Length of a release as a fraction of Duration (default 0.92: reverse runs slightly faster). |
| `ShockwaveRadius` | `double` | `90` | How far the shockwave ring travels after the hole collapses, in DIP (default 90). |
| `Title` | `string` | `"Mailbox"` | Primary title displayed by the component. |
| `UseWorkerThread` | `bool` | `true` | Whether to render frames on a dedicated background worker thread during live playback (default true; synchronous under manual clock). |
| `Items` | `IReadOnlyList<BlackHoleItem>?` | `null` | Items rendered or managed by the component. |
| `Child` | `Node?` | `null` | Single arbitrary AwAUI child node to wrap with the black hole stage. |
| `OnReady` | `Action<BlackHole>?` | `null` | Invoked when the component mounts so callers can retain a reference to call SwallowAsync and ReleaseAsync. |
| `OnRestored` | `Action<IReadOnlyList<BlackHoleItem>>?` | `null` | Invoked when the restored event occurs; inspect the delegate signature for its event payload. |
| `OnSwallowed` | `Action<IReadOnlyList<BlackHoleItem>>?` | `null` | Invoked when the swallowed event occurs; inspect the delegate signature for its event payload. |
| `Children` | `NodeList?` | `null` | Multiple arbitrary AwAUI child nodes to wrap with the black hole stage. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsRunning` | `bool` | `not extracted` | Read-only is running state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `BlackHoleItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Subtitle` | `string` | `—` | Text data supplied by the consuming application. |
| `Meta` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Shatter button](/arc/shatter-button): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](/arc/arming-switch): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](/arc/celebrate-button): Confetti-bursting milestone confirmation button.
- [Charge session](/arc/charge-session): EV/battery charging progress session readout with pulse.
- [Dot matrix loader](/arc/dot-matrix-loader): Animated LED dot-matrix progress pattern loader.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/BlackHole.cs`
- NuGet package: `AwAUI.Arc.Special`
