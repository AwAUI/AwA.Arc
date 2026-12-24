---
title: "Dot matrix loader"
summary: "Animated LED dot-matrix progress pattern loader."
---

<Demo name="DotMatrixLoader" />

## When to use

`DotMatrixLoader` — Animated LED dot-matrix progress pattern loader.

- Use when you need animated LED dot-matrix progress pattern loader.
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

`DotMatrixLoader` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Animated LED dot-matrix progress pattern loader.
- A dot-grid loader (7 by 7 by default) that plays one of six animated patterns while work is indeterminate, fills strictly along the active pattern's order as determinate Progress arrives, and resolves into a check (Success) or cross (Error) drawn in dots (1:1 port of official Arc `DotMatrixLoader`, rendered natively on DrawingSurface with zero per-frame DOM rebuilds).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-live`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: A dot-grid loader (7 by 7 by default) that plays one of six animated patterns while work is indeterminate, fills strictly along the active pattern's order as determinate Progress arrives, and resolves into a check (Success) or cross (Error) drawn in dots (1:1 port of official Arc `DotMatrixLoader`, rendered natively on DrawingSurface with zero per-frame DOM rebuilds).

## API reference

Public properties and callbacks on `DotMatrixLoader`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Color of the dots while loading and idle. Defaults to the theme's `Accent` design token. |
| `DotShape` | `DotMatrixDotShape` | `DotMatrixDotShape.Circle` | Dot shape rendered in each matrix cell (defaults to Circle). |
| `ErrorColor` | `Color?` | `null` | Color of the cross glyph when Status is Error. Defaults to `Danger` token. |
| `ErrorLabel` | `string` | `"Failed"` | Accessible name and visible text when Status is Error ("Failed" by default). |
| `GlyphDotRadiusRatio` | `double` | `0.36` | Resting dot radius of a resolved check or cross glyph dot as a fraction of one cell pitch (0.36 by default). |
| `GridSize` | `int` | `7` | Number of dots per row and column (7 by default for a 7 by 7 = 49 dot grid; clamped to 5..15). |
| `IdleLabel` | `string` | `"Idle"` | Accessible name and visible text when Status is Idle ("Idle" by default). |
| `InactiveColor` | `Color?` | `null` | Optional color for inactive track dots behind the active pattern. When `null` (the default), inactive dots use the active ink at subtle track opacity so the matrix stays cohesive. |
| `IsDecorative` | `bool` | `false` | Hides the loader from assistive technology for decorative loaders inside a button or labeled panel. |
| `Label` | `string` | `"Loading"` | Accessible name while loading ("Loading" by default), and visible text when ShowLabel is true. |
| `LabelGap` | `float` | `8` | Gap in logical pixels between the dot grid and the optional visible label (8 px by default). |
| `LabelPlacement` | `DotMatrixLabelPlacement` | `DotMatrixLabelPlacement.Bottom` | Where the optional visible status label sits when ShowLabel is true. |
| `MaxDotRadiusRatio` | `double` | `0.34` | Maximum (full active loading) dot radius as a fraction of one cell pitch (0.34 by default). |
| `MinDotRadiusRatio` | `double` | `0.15` | Minimum (inactive track) dot radius as a fraction of one cell pitch (0.15 by default). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to MotionLevel). |
| `Progress` | `double?` | `null` | Determinate progress from 0 to 1. Leave `null` (the default) while the total amount of work is unknown; once provided, dots hand off smoothly into the active Variant's fill order. |
| `ShowLabel` | `bool` | `false` | When true, renders the current status label according to LabelPlacement. False by default so the loader stays a pure fixed-size square. |
| `Size` | `float` | `48` | Rendered width and height of the square dot grid in logical pixels (48 by default via SizePreset). Setting this explicitly overrides SizePreset. |
| `SizePreset` | `DotMatrixLoaderSize` | `DotMatrixLoaderSize.Medium` | Named size preset (Medium = 48 px by default). Overridden whenever Size is set explicitly. |
| `Status` | `DotMatrixLoaderStatus` | `DotMatrixLoaderStatus.Loading` | Current state of the loader: Loading (default) plays the pattern or progress fill, Success draws a dot check, Error draws a dot cross with a damped shake, and Idle rests quietly. |
| `SuccessColor` | `Color?` | `null` | Color of the check glyph when Status is Success. Defaults to `Success` token. |
| `SuccessLabel` | `string` | `"Done"` | Accessible name and visible text when Status is Success ("Done" by default). |
| `TrackOpacity` | `double?` | `null` | Optional override for subtle base opacity of inactive loading dots (defaults to 0.13 light / 0.16 dark). |
| `Variant` | `DotMatrixLoaderVariant` | `DotMatrixLoaderVariant.Wave` | Pattern played while indeterminate and the fill order used once Progress arrives (Wave by default). Changing it while loading blends smoothly from the current dots. |
| `CustomPattern` | `DotMatrixPatternEvaluator?` | `null` | Optional custom per-dot pattern evaluator overriding the built-in indeterminate pattern math. |
| `OnReady` | `Action<DotMatrixLoader>?` | `null` | Callback invoked when the component mounts. |
| `OnSettled` | `Action<DotMatrixLoaderSettledEventArgs>?` | `null` | Callback invoked once a resolved state finishes drawing its glyph, shaking and taking its tone. |
| `OnStatusChanged` | `Action<DotMatrixLoaderStatus>?` | `null` | Callback invoked whenever Status changes (backwards-compatible shorthand). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `DotMatrixDotShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Circle` | `0` | Crisp circular LED dots (official Arc default). |
| `RoundedSquare` | `1` | Subtly rounded square LED pixels. |
| `Square` | `2` | Sharp square LED pixels. |

### `DotMatrixLabelPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bottom` | `0` | Centers the label below the dot grid. |
| `Right` | `1` | Places the label vertically centered to the right of the dot grid. |

### `DotMatrixLoaderSettledEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Status` | `DotMatrixLoaderStatus` | `—` | The resolved status the loader now shows at rest. |

### `DotMatrixLoaderSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 32 px square dot grid. |
| `Medium` | `1` | Default 48 px square dot grid. |
| `Large` | `2` | Large 64 px square dot grid. |
| `ExtraLarge` | `3` | Extra-large 96 px square dot grid. |

### `DotMatrixLoaderStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Loading` | `0` | Work is running: plays the Variant pattern or fills along its order as progress arrives. |
| `Success` | `1` | Work succeeded: fades non-glyph dots out from the center and draws a check in dots along its stroke. |
| `Error` | `2` | Work failed: draws a cross in dots and gives the grid a short damped horizontal shake. |
| `Idle` | `3` | Resting idle state: shows a calm, uniform dot matrix without running the animation loop. |

### `DotMatrixLoaderVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Wave` | `0` | Sends a diagonal swell across the grid and fills left to right. |
| `Spiral` | `1` | Turns two arms around the center and fills like a clock hand sweeping from twelve. |
| `Rain` | `2` | Drops a column of light down each column at its own pace and fills from the bottom like a tank. |
| `Ripple` | `3` | Sends concentric rings out from the center and fills as a growing disc. |
| `Snake` | `4` | Runs nested snakes around the concentric rings in alternating directions and fills ring by ring from the outside in. |
| `Scan` | `5` | Sweeps a horizontal line up and down with a phosphor afterglow and fills like a printer, row by row. |

## Related

- [Black hole](/arc/black-hole): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](/arc/shatter-button): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](/arc/arming-switch): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](/arc/celebrate-button): Confetti-bursting milestone confirmation button.
- [Charge session](/arc/charge-session): EV/battery charging progress session readout with pulse.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/DotMatrixLoader.cs`
- NuGet package: `AwAUI.Arc.Special`
