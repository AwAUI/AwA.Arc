---
title: "Sand text"
summary: "Large display letters built from cellular grains of sand that pour in from above, scatter where the pointer digs, and heal back automatically."
---

<Demo name="SandText" />

## When to use

`SandText` samples real OpenType and TrueType glyph outlines at `4×4` supersampling into a cellular grid of square sand grains. When mounted, grains pour down from above and pack into each letter from the bottom up. Sweeping a mouse, pen, or dragging finger through the word carves channels and flings grains along the pointer's velocity; the grains tumble, slide off one another into `45°` dunes below the baseline, and then heal back into solid letters once digging pauses for ~`0.68 s` while spilled sand fades out. Changing `Text` collapses the existing word into falling dunes as the new word pours in.

- **Playful hero headlines and section titles** that invite immediate tactile pointer interaction without cluttering the layout.
- **Short dynamic display words** reacting to a sibling picker—such as a theme, tier, or product name pouring into place as choices change.
- **Dramatic dissolve/restore transitions** driven from code (`Dissolve()`, `Gather()`, `Toggle()`) for onboarding moments or deleted-state reveals.

## When not to use

- **Multi-line headings or body copy**: keep `Text` to one short line; use [Text reveal](/arc/text-reveal) when a headline should simply animate into view and remain static.
- **Short labels that morph cleanly in place**: use [Text morph](/arc/text-morph) when text changes frequently without breaking apart into particles.
- **Critical UI labels or values**: pointer motion scatters grains temporarily, so never rely on `SandText` for form labels, buttons, or live readouts.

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

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<SandText Text="Mirage"
          FontSize="72"
          DigRadius="14" />
```

### C#

```csharp
using AwA.Arc.Special;
using AwAUI.Graphics;

SandText? sand = null;

var headline = new SandText
{
    Text = "Mirage",
    FontSizeRatio = 0.18,
    GrainSize = 2.0,
    Palette =
    [
        Color.Parse("#E8B04B"),
        Color.Parse("#D9893A"),
        Color.Parse("#F2D49B"),
    ],
    OnReady = instance => sand = instance,
    OnDissolved = () => Console.WriteLine("Sand cleared"),
    OnGathered = () => Console.WriteLine("Letters formed"),
};

// Imperative control via OnReady handle:
sand?.Dissolve();
sand?.Gather();
sand?.Toggle();
```

### Sizing, grains, and palettes

`SandText` fills its available width and sizes its box to `1.55 em` tall so spilled dunes have room beneath the alphabetic baseline (`0.515 em` above the bottom). Text wider than `94%` of the available width automatically scales down to fit on narrow viewports.

- **Fixed vs. fluid sizing**: Set `FontSize` (default `52 px`) for a fixed em height, or set `FontSizeRatio` (for example `0.18`) to size letters proportionally to the control width.
- **Grain granularity & digging**: `GrainSize` controls each square grain's logical pixel size (`2 px` by default; keep letters at least `40 px` tall so shapes stay crisp). `DigRadius` (`14 px` default) sets the carve radius, and `IsDigEnabled="false"` disables pointer carving.
- **Color shading**: Without `Palette`, grains use `Foreground` (falling back to the active Arc `Accent` color). When `Palette` is provided (up to `51` colors), each grain picks an entry and applies one of five luminance steps (`±18`, `±36`).

### Controlled and imperative dissolve

Bind `IsDissolved` (`true` lets every grain fall and disappear; `false` pours the word back in) or leave it `null` for uncontrolled operation driven by `Dissolve()`, `Gather()`, and `Toggle()`. `OnDissolvedChanged` fires on programmatic state changes, `OnDissolved` / `Dissolved` fire once the last falling grain clears, and `OnGathered` / `Gathered` fire when the final poured grain lands in its letter cell. `Progress` reports missing letter coverage from `0` (whole) to `1` (empty).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Initial pour and word transitions**: First mount pours grains over `54` frames (~`0.9 s` at `60 Hz`) from top to bottom, filling lowest rows first. Changing `Text` drops old letters as tumbling `45°` dunes while pouring the new word over `45` frames (~`0.75 s`); grains already inside matching new glyph cells stay put.
- **Pointer digging and automatic healing**: Moving a mouse, pen, or dragging touch pointer flings carved grains with `20%` of pointer velocity under gravity. After `41` frames (~`0.68 s`) without digging, missing letter cells automatically heal by pouring back in while loose outside grains fade away over `0.3–1.9 s`.
- **`MotionLevel` support**: Honors `MotionLevelOverride` or `ArcThemeManager.MotionLevel`: **Full** runs fixed `60 Hz` cellular physics; **Reduced** and **Off** disable pointer digging, render letters immediately formed, and snap `Text` and `IsDissolved` changes instantaneously.

## Accessibility and keyboard

- **Semantic heading or text**: The root exposes `aria-label="{Text}"` and `role="heading"` with `aria-level="{HeadingLevel}"` (`2` by default; setting `HeadingLevel="0"` switches to `role="text"`). Screen readers always read the intact word regardless of particle scatter or dissolve state.
- **Decorative canvas & focus**: Sand grains are purely visual and never alter the accessible name. `SandText` is a non-focusable display element with no keyboard interaction.

## Responsive and performance notes

- **Fluid fit & resize stability**: When the container resizes, the cellular grid rebuilds to match the new pixel dimensions and displays the letters immediately formed without replaying the intro pour. Touch dragging carves grains while taps are ignored.
- **Single-bitmap `60 Hz` blitting**: All simulation buffers are preallocated per grid size and rendered into a single reused `Rgba8888` `Bitmap` blitted via `DrawingSurface` (`ImageSampling.Nearest`) with zero per-frame allocations or DOM rebuilds.

## API reference

Public properties, callbacks, events, and methods on `SandText` (inherits `AwAUI.UI.Component`):

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DigRadius` | `double` | `14` | Pointer carve radius in logical px. |
| `Distance` | `double` | `110` | Retained for backwards compatibility; thrown grains fly with pointer velocity. |
| `Drift` | `SandTextDrift` | `SandTextDrift.Right` | Retained for backwards compatibility; grains now fall under gravity. |
| `Duration` | `TimeSpan` | `1.6 s` | Retained for backwards compatibility; pour and fall follow fixed `60 Hz` physics. |
| `FontFamily` | `string?` | `null` | Optional comma-separated font family list for glyph shaping (`null` uses text engine default). |
| `FontSize` | `double` | `52` | Base letter size in logical px when `FontSizeRatio` is `0`. |
| `FontSizeRatio` | `double` | `0` | Letter size as a share of control width (for example `0.18`); `0` uses `FontSize`. |
| `FontStyle` | `FontStyle` | `FontStyle.Normal` | Font style used for glyph outline sampling. |
| `FontWeight` | `FontWeight` | `FontWeight.Medium` | Font weight used for glyph outline sampling. |
| `Foreground` | `Color?` | `null` | Single grain base color when `Palette` is `null` or empty (defaults to Arc `Accent`). |
| `GrainSize` | `double` | `2` | Side length of one square sand grain in logical px. |
| `HeadingLevel` | `int` | `2` | Accessible heading level (`1`–`9`); `0` exposes `role="text"` instead of `role="heading"`. |
| `IsDigEnabled` | `bool` | `true` | Enables pointer carving through the letters. |
| `IsDissolved` | `bool?` | `null` | Controlled dissolved state (`true` drops all sand; `false` pours back). Leave `null` for uncontrolled mode. |
| `MaxGrains` | `int` | `4000` | Retained for backwards compatibility; one grain exists per `GrainSize` grid cell. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to theme `MotionLevel`). |
| `Text` | `string` | `"Mirage"` | Single-line display text formed by the grains. |
| `Trigger` | `SandTextTrigger?` | `null` | Retained for backwards compatibility; setting `SandTextTrigger.None` disables digging. |
| `Palette` | `IReadOnlyList<Color>?` | `null` | Up to `51` grain base colors; each grain picks one and varies shade in 5 steps (`±18, ±36`). |
| `OnDissolved` | `Action?` | `null` | Callback invoked when dissolved and the final grain clears. |
| `OnDissolvedChanged` | `Action<bool>?` | `null` | Raised when the dissolved state changes via `Dissolve`, `Gather`, or `Toggle`. |
| `OnGathered` | `Action?` | `null` | Callback invoked when the final poured grain lands back in its letter cell. |
| `OnReady` | `Action<SandText>?` | `null` | Invoked on mount with the component instance for imperative control. |
| `Dissolved` | `event EventHandler?` | `—` | CLR event raised when the last grain finishes dissolving. |
| `Gathered` | `event EventHandler?` | `—` | CLR event raised when the last grain of a pour lands. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveIsDissolved` | `bool` | `false` | Read-only effective dissolved state (`IsDissolved ?? _uncontrolledDissolved`). |
| `Progress` | `double` | `0` | Read-only missing letter share from `0` (formed) to `1` (dissolved). |
| `Dissolve()` | `void` | `—` | Drops all letter grains until the canvas clears. |
| `Gather()` | `void` | `—` | Pours all grains back into the target word. |
| `Toggle()` | `void` | `—` | Toggles between dissolved and gathered states. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full `60 Hz` cellular physics, pointer digging, and dune healing. |
| `Reduced` | `1` | Disables digging and renders letters and dissolve changes immediately. |
| `Off` | `2` | Disables motion and snaps every state transition immediately. |

### `SandTextDrift` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Right` | `0` | Legacy wind direction to the right (retained for compatibility). |
| `Left` | `1` | Legacy wind direction to the left (retained for compatibility). |
| `Up` | `2` | Legacy upward dispersion (retained for compatibility). |
| `Radial` | `3` | Legacy radial dispersion (retained for compatibility). |

### `SandTextTrigger` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Disables pointer digging; only code methods move the sand. |
| `Click` | `1` | Legacy click mode; mapped to active pointer digging. |
| `Hover` | `2` | Legacy hover mode; mapped to active pointer digging. |

## Related

- [Text reveal](/arc/text-reveal): Scroll- and mount-triggered headline reveal without particle dispersion.
- [Text morph](/arc/text-morph): Smooth in-place label transition for dynamic UI counters and statuses.
- [Code magic move](/arc/code-magic-move): Keynote-style Magic Move token diff animator for code slides.
- [Keycap keyboard](/arc/keycap-keyboard): Interactive 3D mechanical keycap row highlighting pressed keys.
- [Typewriter terminal](/arc/typewriter-terminal): Scripted streaming typewriter CLI playback block.

## Source

- `src/AwA.Arc.Special.Motion/Type/SandText.cs`
- NuGet package: `AwAUI.Arc.Special`
