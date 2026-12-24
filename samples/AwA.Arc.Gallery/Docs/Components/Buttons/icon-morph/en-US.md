---
title: "Icon morph"
summary: "Morphs vector contours smoothly between two Lucide icons on a spring—such as Menu to Close or Play to Pause—with optional interactive button framing."
---

<Demo name="Eight pairs" />

## When to use

`IconMorph` interpolates aligned vector contours (`ArcPathMorph`) smoothly between `Icon` and `SecondaryIcon` on `ArcSpring.Morph` whenever `IsToggled` changes—for example Menu ↔ Close, Play ↔ Pause, Plus ↔ Check, or Chevron orientation flips—without rebuilding the DOM during the animation. When `OnClick` is supplied, it wraps the morphing surface inside a square accessible button (`arc-press-96` and `aria-pressed`); when `OnClick` is omitted, it renders a standalone glyph container you can embed inside any custom [Button](/arc/button) or row.

- **Live-stream Play / Pause controls**: toggle a metrics feed or media preview while morphing cleanly between `ArcIcons.Play` and `ArcIcons.Pause`.
- **Navigation drawer triggers**: morph `ArcIcons.Menu` into `ArcIcons.X` as a sidebar opens and closes in compact headers.
- **Disclosure and accordion indicators**: rotate or morph a chevron (`ChevronDown` ↔ `ChevronUp` or `Plus` ↔ `Minus`) inside expandable panels without layout shift.
- **Mute, bookmark, or filter toggles**: give icon-only toolbar actions continuous geometric feedback across `Small` (`16px`), `Medium` (`20px`), and `Large` (`24px`) icon scales.

## When not to use

- **Copying text with inline confirmation**: use [Copy button](/arc/copy-button), which handles clipboard writes, self-drawing checkmarks, and auto-reset timers.
- **Toggling light and dark application appearance**: use [Theme switcher](/arc/theme-switcher), which binds directly to `ArcThemeManager` and plays full-viewport transitions.
- **An icon that never changes state**: render a plain `ArcParts.Glyph` or `Svg` inside [Button](/arc/button) rather than adding path-morph overhead.
- **A menu of several commands behind one icon**: use [Dropdown menu](/arc/dropdown-menu).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<IconMorph Icon="ArcIcons.Play"
           SecondaryIcon="ArcIcons.Pause"
           IsToggled="@_playing.Value"
           Size="ControlSize.Medium"
           AriaLabel="@(_playing.Value ? "Pause live updates" : "Play live updates")"
           OnClick="_ => _playing.Value = !_playing.Peek()" />

@code {
    readonly State<bool> _playing = new(false);
}
```

### Programmatic C# usage

```csharp
var menuToggle = new IconMorph
{
    Icon = ArcIcons.Menu,
    SecondaryIcon = ArcIcons.X,
    IsToggled = isDrawerOpen,
    Size = ControlSize.Medium,
    AriaLabel = isDrawerOpen ? "Close navigation" : "Open navigation",
    OnClick = _ => ToggleDrawer(),
};
```

## Examples

### Sizes

`Small` (`16px` icon in a `36px` button), `Medium` (`20px` icon in a `44px` button), and `Large` (`24px` icon in a `50px` button).

<Demo name="Sizes" />

## Anatomy and states

### Anatomy

1. **Path-morph drawing surface (`DrawingSurface`)**: when both `Icon` and `SecondaryIcon` are built-in `ArcIcons` glyphs with extractable path data (`ArcIcons.GetPathData`), `IconMorph` parses, resamples, and aligns their vector contours once, then strokes the interpolated `VectorPath` (`1.75px` scaled to `Size / 24f`) directly on a retained `DrawingSurface` with cached start/end `DisplayList`s.
2. **Blur-scale fallback**: if custom `SvgDocument` instances without raw path data are supplied, `IconMorph` gracefully crossfades and counter-rotates (`-45deg` / `+45deg`) two glyph layers with a `2px` blur swap.
3. **Optional button wrapper**: providing `OnClick` wraps the glyph inside a square `<button type="button">` (`--arc-control-sm` / `--arc-control-md` / `--arc-control-lg`) with hover fill, `arc-press-96`, `aria-pressed`, and keyboard focus ring; omitting `OnClick` renders a compact `div` container sized to the icon box.

### Sizes and disabled state

- **`ControlSize`**: `Small` (`16px` glyph / `--arc-control-sm` button), `Medium` (`20px` glyph / `--arc-control-md` button), and `Large` (`24px` glyph / `--arc-control-lg` button).
- **Disabled (`Disabled`)**: applies native disabled semantics and dims the button to `45%` opacity when `OnClick` is set.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Interruptible contour spring**: toggling `IsToggled` mid-flight preserves the live `SpringSolver` position and velocity (`ArcMotionPresets.Morph`) so rapid clicks reverse smoothly from the current intermediate contour without snapping.
- **Zero-DOM-rebuild rendering**: spring frames invalidate only the `DrawingSurface` paint version (`InvalidateSurfacePaint`) via `UIClock.ScheduleFrame` without calling `Build()`.
- Honors `ArcThemeManager.MotionLevel`: **Full** interpolates vector contours frame by frame; **Reduced** and **Off** jump immediately to `0` or `1` without intermediate frames.

## Accessibility and keyboard

- Always update `AriaLabel` to reflect the action the next press will perform (for example `"Pause live updates"` when toggled, `"Play live updates"` when idle).
- When `OnClick` is provided, renders a focusable `<button type="button">` with `aria-pressed` (`"true"` / `"false"`), `data-toggled`, `Tab` focus support, and `Enter` / `Space` activation.
- Inner `DrawingSurface` and glyph nodes carry `aria-hidden="true"` so assistive technology reads only the button's `aria-label`.

## API reference

Public properties and callbacks on `IconMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | Accessible name assigned to `aria-label` (update as `IsToggled` changes). |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard activation and dims contrast when rendered as a button. |
| `Icon` | `SvgDocument?` | `null` | Primary vector glyph displayed when `IsToggled` is `false`. |
| `IsToggled` | `bool` | `false` | Controls the active state (`false` = `Icon`, `true` = `SecondaryIcon`) and drives P16 path morphing. |
| `SecondaryIcon` | `SvgDocument?` | `null` | Target vector glyph displayed when `IsToggled` is `true`. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Icon dimension (`16px` / `20px` / `24px`) and outer button box scale (`Small`, `Medium`, `Large`). |
| `OnClick` | `Action<PointerEvent>?` | `null` | Optional click handler; when non-null, wraps the morphing glyph in a square accessible button. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root button or container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | `16px` morphing glyph inside a `36px` (`--arc-control-sm`) square button when interactive. |
| `Medium` | `1` | `20px` morphing glyph inside a `44px` (`--arc-control-md`) square button when interactive. |
| `Large` | `2` | `24px` morphing glyph inside a `50px` (`--arc-control-lg`) square button when interactive. |

## Related

- [Button](/arc/button): General-purpose trigger for hosting static icons or labelled actions.
- [Copy button](/arc/copy-button): Copies text to the clipboard and morphs its copy glyph into a check confirmation.
- [Theme switcher](/arc/theme-switcher): Dedicated light/dark appearance toggle with animated sun/moon icon and viewport transition.
- [Expanding button group](/arc/expanding-button-group): Compact icon pill that reveals labels on hover or focus.
- [Dropdown menu](/arc/dropdown-menu): Menu overlay opened by a trigger button rather than toggling a single icon state.

## Source

- `src/AwA.Arc.Primitives/Buttons/IconMorph.cs`
- NuGet package: `AwAUI.Arc`
