---
title: "Dot matrix loader"
summary: "Six dot-grid loaders that play an animated pattern while waiting, fill in pattern order as progress arrives, and resolve into a dot-drawn check or cross."
---

<Demo name="DotMatrixLoader" />

## When to use

`DotMatrixLoader` renders a square grid of LED dots (`7 × 7` by default, configurable from `5` to `15`) that covers an operation's entire lifecycle in a single fixed footprint. While `Progress` is `null` (indeterminate), it runs one of six continuous patterns (`Wave`, `Spiral`, `Rain`, `Ripple`, `Snake`, or `Scan`) or a `CustomPattern`. Once determinate `Progress` (`0..1`) arrives, the dots hand off smoothly into that exact pattern's fill order—column-by-column for `Wave`, clockwise sweep for `Spiral`, bottom-up tank for `Rain`, growing disc for `Ripple`, outside-in rings for `Snake`, and row-by-row printer for `Scan`. When `Status` transitions to `Success` or `Error`, non-glyph dots fade outward from the center while the remaining dots draw a checkmark or a cross with a damped horizontal shake.

- **Syncing, indexing, uploading, or model-run cards** that start indeterminate, stream real percentage progress, and settle on an outcome.
- **Empty states, splash panes, and status badges** where a textured geometric matrix reads more clearly than a standard spinner.
- **Reusable request indicators** cycling cleanly between `Idle`, `Loading`, `Success`, and `Error` in place without shifting layout.

## When not to use

- **Tiny 14–20 px inline button icons**: individual dots lose crispness below ~28 px; use [Morph loader](/arc/morph-loader) instead.
- **Structured content placeholders for cards or lists**: reserve layout geometry with [Skeleton](/arc/skeleton) or [Skeleton morph](/arc/skeleton-morph).
- **Wide linear progress bars with step labels**: use [Progress](/arc/progress).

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

Choose a `Variant` and drive `Status` and optional `Progress` from your async operation. Leave `Progress` as `null` while total work is unknown; providing `0..1` transitions smoothly into the active variant's fill order without jumping.

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<DotMatrixLoader Variant="DotMatrixLoaderVariant.Spiral"
                 Size="64"
                 ShowLabel="true"
                 Label="Syncing workspace"
                 SuccessLabel="Synced"
                 ErrorLabel="Sync failed"
                 Status="@_status"
                 Progress="@_progress" />
```

### Programmatic C#

```csharp
using AwA.Arc.Special;

var syncLoader = new DotMatrixLoader
{
    Variant = DotMatrixLoaderVariant.Spiral,
    SizePreset = DotMatrixLoaderSize.Large,
    DotShape = DotMatrixDotShape.Circle,
    ShowLabel = true,
    LabelPlacement = DotMatrixLabelPlacement.Right,
    Label = "Syncing workspace",
    SuccessLabel = "Synced",
    ErrorLabel = "Sync failed",
    OnSettled = e =>
    {
        statusText = e.Status == DotMatrixLoaderStatus.Success ? "Up to date" : "Retry sync";
    },
};
```

### Patterns and fill orders

| Variant | Indeterminate motion | Determinate fill order (`Progress` 0 → 1) |
| --- | --- | --- |
| `Wave` | Diagonal swell traveling across the matrix | Column by column, left to right |
| `Spiral` | Two rotating arms turning around the center | Clock hand sweeping clockwise from 12 o'clock |
| `Rain` | Falling trails at independent per-column speeds | Row by row from the bottom up like a tank |
| `Ripple` | Concentric rings radiating from the center | Expanding circular disc from the center outward |
| `Snake` | Nested snakes orbiting concentric rings in alternating directions | Concentric rings from the outside in |
| `Scan` | Horizontal beam sweeping up and down with phosphor afterglow | Row by row from the top down like a printer |

### Sizes, dot shapes, and colors

Use `SizePreset` (`Small` = 32 px, `Medium` = 48 px, `Large` = 64 px, `ExtraLarge` = 96 px) or set `Size` explicitly to override the preset. Customize `GridSize` (`5..15`), `DotShape` (`Circle`, `RoundedSquare`, `Square`), `MinDotRadiusRatio`, `MaxDotRadiusRatio`, and `GlyphDotRadiusRatio`.

Active dots default to the theme's `Accent` token (`AccentColor`), crossfading in OKLab over 240 ms to `Success` (`SuccessColor`) or `Danger` (`ErrorColor`) when resolved. Set `InactiveColor` and `TrackOpacity` to tune the background dot track. Enable `ShowLabel = true` with `LabelPlacement` (`Bottom` or `Right`) and `LabelGap` to render a status text label alongside the square grid.

### Best practices

- Keep one `Variant` consistent across a product so determinate fill directions remain predictable.
- Set `IsDecorative = true` when embedding the loader inside a button or card that already announces its own status.
- Reuse the same instance across retries: switching `Status` back to `Loading` smoothly releases resolved dots back into the active pattern.

## Motion

- Changing `Variant`, handing off from indeterminate to determinate `Progress`, sweeping fill ranks, and entering or leaving `Idle` all run on critically damped springs with zero per-frame allocations or DOM rebuilds.
- On `Success` or `Error`, non-glyph dots fade from the center (130 ms spread) while glyph dots land along their pen stroke (45 ms check stagger, 30 ms cross stagger) with ~8% landing overshoot; `Error` adds a 420 ms damped horizontal shake after 60 ms, and color blends in OKLab over 240 ms.
- Honors `ArcThemeManager.MotionLevel` (or `MotionLevel`): **Full** runs continuous 60 fps pattern springs and resolution choreography; **Reduced** freezes the signature pose and pulses opacity while `Loading`, snapping resolved glyphs without shake; **Off** displays static poses immediately.

## Accessibility and keyboard

- Passive indicator (`IsHitTestVisible` disabled on the `DrawingSurface`); accepts no keyboard focus or input.
- While `Loading` or `Idle`, root exposes `role="progressbar"` with `aria-valuemin="0"`, `aria-valuemax="100"`, `aria-valuenow` / `aria-valuetext` (when `Progress` is set), and `aria-live="off"` so multiple loaders stay quiet.
- On `Success` or `Error`, root switches to `role="img"` with `aria-live="polite"` and announces `SuccessLabel` or `ErrorLabel` while distinguishing outcomes by shape as well as color.
- Setting `IsDecorative = true` sets `role="none"` and `aria-hidden="true"`.

## Responsive and performance notes

- With `ShowLabel = false`, the loader occupies an exact `Size × Size` square and never shifts surrounding layout across variant or status changes.
- The `UIClock` timer stops automatically when `Status` is `Idle`, once a resolution settles, or on unmount.

## API reference

Public properties and callbacks on `DotMatrixLoader`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Variant` | `DotMatrixLoaderVariant` | `DotMatrixLoaderVariant.Wave` | Indeterminate pattern and determinate `Progress` fill order. |
| `Status` | `DotMatrixLoaderStatus` | `DotMatrixLoaderStatus.Loading` | Current lifecycle state (`Loading`, `Success`, `Error`, or `Idle`). |
| `Progress` | `double?` | `null` | Determinate progress (`0..1`); `null` runs indeterminate animation. |
| `Size` | `float` | `48` | Square grid width and height in logical pixels (overrides `SizePreset`). |
| `SizePreset` | `DotMatrixLoaderSize` | `DotMatrixLoaderSize.Medium` | Named size preset (`Small` 32, `Medium` 48, `Large` 64, `ExtraLarge` 96 px). |
| `GridSize` | `int` | `7` | Dots per row and column (`5..15`). |
| `DotShape` | `DotMatrixDotShape` | `DotMatrixDotShape.Circle` | Shape drawn for each matrix cell (`Circle`, `RoundedSquare`, `Square`). |
| `AccentColor` | `Color?` | `null` | Dot color while loading or idle; `null` uses theme `Accent`. |
| `SuccessColor` | `Color?` | `null` | Check glyph color on `Success`; `null` uses theme `Success`. |
| `ErrorColor` | `Color?` | `null` | Cross glyph color on `Error`; `null` uses theme `Danger`. |
| `InactiveColor` | `Color?` | `null` | Optional track dot color; `null` uses active ink at `TrackOpacity`. |
| `TrackOpacity` | `double?` | `null` | Base opacity override for inactive track dots (`0.13` light / `0.16` dark). |
| `MinDotRadiusRatio` | `double` | `0.15` | Inactive dot radius as a fraction of cell pitch. |
| `MaxDotRadiusRatio` | `double` | `0.34` | Active loading dot radius as a fraction of cell pitch. |
| `GlyphDotRadiusRatio` | `double` | `0.36` | Resolved check/cross dot radius as a fraction of cell pitch. |
| `Label` | `string` | `"Loading"` | Accessible name while loading, and visible text when `ShowLabel` is true. |
| `SuccessLabel` | `string` | `"Done"` | Accessible name and visible text when `Status` is `Success`. |
| `ErrorLabel` | `string` | `"Failed"` | Accessible name and visible text when `Status` is `Error`. |
| `IdleLabel` | `string` | `"Idle"` | Accessible name and visible text when `Status` is `Idle`. |
| `ShowLabel` | `bool` | `false` | Renders the active status label beside or below the matrix. |
| `LabelPlacement` | `DotMatrixLabelPlacement` | `DotMatrixLabelPlacement.Bottom` | Placement of the visible status label (`Bottom` or `Right`). |
| `LabelGap` | `float` | `8` | Gap in logical pixels between the dot grid and visible label. |
| `IsDecorative` | `bool` | `false` | Hides the loader from assistive technology (`aria-hidden="true"`). |
| `CustomPattern` | `DotMatrixPatternEvaluator?` | `null` | Optional custom per-dot evaluator replacing built-in pattern math. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `OnStatusChanged` | `Action<DotMatrixLoaderStatus>?` | `null` | Invoked whenever `Status` changes (also exposed via `StatusChanged` event). |
| `OnSettled` | `Action<DotMatrixLoaderSettledEventArgs>?` | `null` | Invoked once a resolved glyph finishes drawing, shaking, and toning (also `Settled` event). |
| `OnReady` | `Action<DotMatrixLoader>?` | `null` | Invoked when the component mounts. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `DotMatrixLoaderVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Wave` | `0` | Diagonal swell across the grid; fills left to right. |
| `Spiral` | `1` | Twin rotating arms; fills clockwise like a clock hand from 12 o'clock. |
| `Rain` | `2` | Per-column falling light trails; fills bottom-up like a tank. |
| `Ripple` | `3` | Concentric center ripples; fills outward as a growing disc. |
| `Snake` | `4` | Alternating nested ring snakes; fills ring-by-ring from the outside in. |
| `Scan` | `5` | Vertical sweeping scanline with afterglow; fills row-by-row from top to bottom. |

### `DotMatrixLoaderStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Loading` | `0` | Active loading state playing the `Variant` pattern or `Progress` fill. |
| `Success` | `1` | Resolved success state drawing a dot checkmark. |
| `Error` | `2` | Resolved error state drawing a dot cross with a damped shake. |
| `Idle` | `3` | Calm uniform matrix at rest without an active frame loop. |

### `DotMatrixLoaderSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 32 px square dot grid. |
| `Medium` | `1` | Default 48 px square dot grid. |
| `Large` | `2` | Large 64 px square dot grid. |
| `ExtraLarge` | `3` | Extra-large 96 px square dot grid. |

### `DotMatrixDotShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Circle` | `0` | Crisp circular LED dots (default). |
| `RoundedSquare` | `1` | Subtly rounded square LED pixels. |
| `Square` | `2` | Sharp square LED pixels. |

### `DotMatrixLabelPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bottom` | `0` | Centers the optional status label below the dot grid. |
| `Right` | `1` | Aligns the optional status label vertically centered to the right of the grid. |

### `DotMatrixLoaderSettledEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Status` | `DotMatrixLoaderStatus` | `—` | The resolved status (`Success` or `Error`) now resting on screen. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Continuous 60 fps pattern animation, spring transitions, and stroke resolution. |
| `Reduced` | `1` | Static pose with smooth opacity pulse while loading and instant glyph swaps. |
| `Off` | `2` | Disables motion and displays static dot patterns and instant glyph transitions. |

## Related

- [Morph loader](/arc/morph-loader): Compact 16–32 px four-stroke inline loader for buttons and table rows.
- [Progress](/arc/progress): Linear progress bar with numeric readout for determinate work.
- [Skeleton](/arc/skeleton): Static or pulsing placeholder bars for layout loading.
- [Skeleton morph](/arc/skeleton-morph): Placeholders that stretch smoothly into loaded content blocks.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/DotMatrixLoader.cs`
- NuGet package: `AwAUI.Arc.Special`
