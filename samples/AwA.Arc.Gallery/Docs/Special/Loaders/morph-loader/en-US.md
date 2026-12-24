---
title: "Morph loader"
summary: "A tiny loader whose four strokes morph smoothly between hopping dots, breathing bars, a turning ring, and a tumbling square, then fold into a check or a cross when work finishes."
---

<Demo name="MorphLoader" />

## When to use

`MorphLoader` is a compact loading indicator drawn from only four continuous strokes on a 24-unit vector grid. While work is running, it loops in one of four variants (`Dots`, `Bars`, `Ring`, or `Square`); when `Status` transitions to `Success` or `Error`, the exact same four strokes fold in place into a checkmark or a cross with a 1.14× pop and 35 ms per-stroke stagger. Switching `Status` back to `Loading` gathers the strokes back into the active shape so a single instance can serve consecutive requests without layout shifts.

- **Inline progress where the outcome belongs in the same spot**: inside a button, table row, field suffix, or toolbar beside the item being saved.
- **Short operations with a clear binary result**: saving, publishing, uploading, sending, or syncing.
- **Crisp vector indicators at icon scale**: inherits text color (`Foreground`) or theme tokens cleanly across 16–48 px footprints.

## When not to use

- **Determinate work with a known percentage**: use [Progress](/arc/progress) or [Dot matrix loader](/arc/dot-matrix-loader) with `Progress`.
- **Content loading into structured cards or rows**: reserve space with [Skeleton](/arc/skeleton) or [Skeleton morph](/arc/skeleton-morph).
- **Buttons whose entire label should swap and celebrate**: use [Celebrate button](/arc/celebrate-button) or [Button](/arc/button) with its loading state, or embed a decorative `MorphLoader` inside your own button.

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

Bind `Status` to your request lifecycle and keep `Variant` consistent across your product. By default, `MorphLoader` renders a 24 px square of three hopping dots (with the fourth stroke hidden at the center until needed by `Bars`, `Ring`, `Square`, or a resolved glyph).

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<MorphLoader Variant="MorphLoaderVariant.Ring"
             Size="20"
             StrokeWidth="2.5f"
             Status="@_saveStatus"
             OnSettled="@HandleLoaderSettled" />
```

### Programmatic C#

```csharp
using AwA.Arc.Special;

var loader = new MorphLoader
{
    Variant = MorphLoaderVariant.Ring,
    Size = 20f,
    StrokeWidth = 2.5f,
    Status = MorphLoaderStatus.Loading,
    OnSettled = e =>
    {
        // Fires after the check/cross finishes folding, popping, and taking its tone.
        if (e.Status is MorphLoaderStatus.Success or MorphLoaderStatus.Error)
        {
            ScheduleReset();
        }
    },
};
```

### Variants, sizes, and tones

| Variant | Motion while `Loading` |
| --- | --- |
| `Dots` (default) | Three dots hop 3.2 grid units in a wave and grow slightly at the peak; the fourth stroke rests hidden at center |
| `Bars` | Four vertical bars grow and shrink in turn from left to right (4.5 to 12 units) |
| `Ring` | Four ring arcs rotate clockwise at 330°/s while breathing longer and shorter |
| `Square` | A square rests, then tumbles a quarter turn as its corners open and close |

| Status | Result |
| --- | --- |
| `Loading` | Loops the active `Variant` |
| `Success` | Folds strokes into a checkmark in `SuccessColor` (theme `Success` when `Tone` is true) |
| `Error` | Folds strokes into a cross in `DangerColor` (theme `Danger` when `Tone` is true) |

The drawing scales a 24-unit grid to `Size` × `Size` (`24` px default) so the footprint never shifts when resolving. Use `16–32 px` for inline controls (at `16 px`, increase `StrokeWidth` to `3` to match adjacent icon strokes) and `48 px+` for empty states. Set `Tone = false` to keep `Foreground` on resolved glyphs, or enable `ShowLabel = true` to display the status label below the square.

### Decorative loaders inside buttons

When embedding `MorphLoader` inside a [Button](/arc/button) or row that already announces its own status, set `IsDecorative = true` so screen readers do not announce the status twice, and subscribe to `Settled` / `OnSettled` to reset the button after the pop finishes.

### Best practices

- Pick one `Variant` per product for predictable loading choreography.
- Reuse the same `MorphLoader` across retries by resetting `Status` back to `MorphLoaderStatus.Loading`—every stroke spring inherits its current velocity and morphs cleanly back into the loop.
- Supply contextual `Labels` (`"Saving"`, `"Saved"`, `"Couldn't save"`) or `Label` whenever the loader stands alone as a status region.

## Motion

- Every stroke parameter (center, length, direction, bend, width, opacity) is driven by critically damped springs with zero per-frame DOM rebuilds or allocations; changing `Variant` mid-loop preserves momentum and settles in ~0.46 s.
- Entering `Success` or `Error` freezes the resting loop for one frame, folds the four strokes 35 ms apart (~0.52 s visual duration), rotates upright (~0.6 s), pops `1 → 1.14 → 1` over 420 ms, and blends color in OKLab over 240 ms.
- Honors `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`): **Full** runs full springs and OKLab color eases; **Reduced** freezes static shapes, breathes opacity (`1 ↔ 0.45` over `1.8 s`) while `Loading`, and swaps results immediately; **Off** renders static shapes at full opacity with no breathing.

## Accessibility and keyboard

- Non-focusable, non-hit-testable indicator (`pointer-events: none`); accepts no keyboard input.
- By default exposes `role="status"` and `aria-live="polite"` with `aria-label` resolved from `Label` or `Labels` (`"Loading"`, `"Done"`, `"Failed"`), distinguishing outcomes by shape (check vs. cross) as well as color.
- Setting `IsDecorative = true` omits `role` and `aria-live` and adds `aria-hidden="true"`.

## Responsive and performance notes

- Always measures as an exact `Size × Size` square (plus optional vertical label when `ShowLabel = true`) and never stretches.
- The `UIClock` loop runs only while `Loading` (under `Full` or `Reduced` motion) or settling, stopping automatically on rest or unmount.

## API reference

Public properties, callbacks, and events on `MorphLoader`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Variant` | `MorphLoaderVariant` | `MorphLoaderVariant.Dots` | Active loading shape (`Dots`, `Bars`, `Ring`, or `Square`). |
| `Status` | `MorphLoaderStatus` | `MorphLoaderStatus.Loading` | Current lifecycle state (`Loading`, `Success`, or `Error`). |
| `Size` | `float` | `24` | Square footprint side length in logical pixels (24-unit grid scaled to fit). |
| `StrokeWidth` | `float` | `2.5` | Stroke thickness for `Ring`, `Square`, check, and cross in 24-unit grid units. |
| `Tone` | `bool` | `true` | Applies theme `Success`/`Danger` ink to resolved states; `false` keeps `Foreground`. |
| `IsDecorative` | `bool` | `false` | Sets `aria-hidden="true"` and suppresses live-region announcements. |
| `Label` | `string?` | `null` | Single-string accessible (and optional visible) label override. |
| `Labels` | `MorphLoaderLabels?` | `null` | Per-status accessible label bundle; `null` resolves from active localization catalogs. |
| `ShowLabel` | `bool` | `false` | Renders the active status label beneath the loader square when `true`. |
| `Foreground` | `Color?` | `null` | Stroke color while loading; falls back to `Color`, then theme `Foreground`. |
| `Color` | `Color?` | `null` | Backwards-compatible alias for `Foreground`. |
| `SuccessColor` | `Color?` | `null` | Optional override for the `Success` checkmark color (defaults to theme `Success`). |
| `DangerColor` | `Color?` | `null` | Optional override for the `Error` cross color (defaults to theme `Danger`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `OnStatusChanged` | `Action<MorphLoaderStatus>?` | `null` | Invoked when `Status` changes. |
| `OnSettled` | `Action<MorphLoaderSettledEventArgs>?` | `null` | Callback invoked once a resolved glyph finishes folding, popping, and toning. |
| `Settled` | `event EventHandler<MorphLoaderSettledEventArgs>?` | `—` | Event raised alongside `OnSettled` once a resolved state settles. |
| `OnReady` | `Action<MorphLoader>?` | `null` | Invoked on mount with this component instance. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `MorphLoaderVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Dots` | `0` | Three dots that hop in a wave. |
| `Bars` | `1` | Four bars that grow and shrink one after another. |
| `Ring` | `2` | Four arcs of a ring that turns while the arcs breathe. |
| `Square` | `3` | A square that tumbles a quarter turn at a time while its corners open. |

### `MorphLoaderStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Loading` | `0` | Active loading state looping the configured `Variant`. |
| `Success` | `1` | Resolved success state folding the four strokes into a checkmark. |
| `Error` | `2` | Resolved error state folding the four strokes into a cross. |

### `MorphLoaderLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Loading` | `string` | `"Loading"` | Accessible name while `Status` is `Loading`. |
| `Success` | `string` | `"Done"` | Accessible name once `Status` is `Success`. |
| `Error` | `string` | `"Failed"` | Accessible name once `Status` is `Error`. |

### `MorphLoaderSettledEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Status` | `MorphLoaderStatus` | `—` | The settled result status (`Success` or `Error`). |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring stroke morphing, rotation, pop, and 240 ms OKLab tone easing. |
| `Reduced` | `1` | Reduced motion: static shapes with 1.8 s opacity breathing while `Loading` and instant result swaps. |
| `Off` | `2` | Disables motion and displays static poses at full opacity without breathing. |

## Related

- [Dot matrix loader](/arc/dot-matrix-loader): Multi-pattern LED dot grid supporting indeterminate patterns and determinate `Progress`.
- [Progress](/arc/progress): Linear determinate progress bar for operations with known completion.
- [Skeleton](/arc/skeleton): Static or pulsing placeholder blocks for initial content loading.
- [Skeleton morph](/arc/skeleton-morph): Placeholders that stretch smoothly into loaded layout blocks.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/MorphLoader.cs`
- NuGet package: `AwAUI.Arc.Special`
