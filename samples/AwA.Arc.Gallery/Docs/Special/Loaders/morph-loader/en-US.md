---
title: "Morph loader"
summary: "Geometric shape-shifting spring loading indicator."
---

<Demo name="MorphLoader" />

## When to use

`MorphLoader` — Geometric shape-shifting spring loading indicator.

- Use when you need geometric shape-shifting spring loading indicator.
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

`MorphLoader` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Geometric shape-shifting spring loading indicator.
- A tiny loader drawn from four continuous strokes that morph between hopping Dots, breathing Bars, a turning Ring, and a tumbling Square while loading, then fold into a check (Success) or cross (Error) with a 1.14× pop and 35 ms per-stroke stagger — matching official `AwA.Arc` 1:1.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `MorphLoader`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Color` | `Color?` | `null` | Backwards-compatible alias for Foreground. |
| `DangerColor` | `Color?` | `null` | Optional override for the error cross color (defaults to theme `Danger`). |
| `Foreground` | `Color?` | `null` | Stroke color while loading (defaults to Color if set, else theme `Foreground`). |
| `IsDecorative` | `bool` | `false` | Drops the status announcement and hides the loader from assistive technology, for loaders inside a control that announces its own state (such as a button). |
| `Label` | `string?` | `null` | Optional single-string accessible (and optional visible) label override. |
| `Labels` | `MorphLoaderLabels?` | `null` | Optional accessible label override; when null, defaults resolve from the active localization catalogs. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to active MotionLevel). |
| `ShowLabel` | `bool` | `false` | When true, displays the status label text below the loader square (defaults to false for a pure square footprint). |
| `Size` | `float` | `24` | The rendered square side in logical px (24 by default). The drawing uses a 24-unit grid scaled to this size. |
| `Status` | `MorphLoaderStatus` | `MorphLoaderStatus.Loading` | Loading loops the variant; Success folds the strokes into a check; Error folds them into a cross. |
| `StrokeWidth` | `float` | `2.5` | The stroke thickness of the ring, square, check, and cross in 24-unit grid units (2.5 by default). |
| `SuccessColor` | `Color?` | `null` | Optional override for the success check color (defaults to theme `Success`). |
| `Tone` | `bool` | `true` | Colors the check with the success tone and the cross with the danger tone. Off keeps the foreground. |
| `Variant` | `MorphLoaderVariant` | `MorphLoaderVariant.Dots` | The loading shape. Changing it while loading morphs the strokes smoothly into the new shape. |
| `OnReady` | `Action<MorphLoader>?` | `null` | Invoked on mount with this component instance. |
| `OnSettled` | `Action<MorphLoaderSettledEventArgs>?` | `null` | Callback invoked alongside Settled once a result has settled. |
| `OnStatusChanged` | `Action<MorphLoaderStatus>?` | `null` | Invoked when Status transitions to a new value. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `MorphLoaderLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Loading` | `string` | `—` | The accessible name while loading. |
| `Success` | `string` | `—` | The accessible name once the work succeeded. |
| `Error` | `string` | `—` | The accessible name once the work failed. |

### `MorphLoaderSettledEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Status` | `MorphLoaderStatus` | `—` | The result the loader now shows at rest (Success or Error). |

### `MorphLoaderStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Loading` | `0` | The accessible name while loading. |
| `Success` | `1` | The accessible name once the work succeeded. |
| `Error` | `2` | The accessible name once the work failed. |

### `MorphLoaderVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Dots` | `0` | Three dots that hop in a wave. |
| `Bars` | `1` | Four bars that grow and shrink one after another. |
| `Ring` | `2` | Four arcs of a ring that turns while the arcs breathe. |
| `Square` | `3` | A square that tumbles a quarter turn at a time while its corners open. |

## Related

- [Black hole](/arc/black-hole): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](/arc/shatter-button): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](/arc/arming-switch): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](/arc/celebrate-button): Confetti-bursting milestone confirmation button.
- [Charge session](/arc/charge-session): EV/battery charging progress session readout with pulse.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/MorphLoader.cs`
- NuGet package: `AwAUI.Arc.Special`
