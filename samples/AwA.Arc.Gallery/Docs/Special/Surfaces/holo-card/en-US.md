---
title: "Holo card"
summary: "Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter."
---

<Demo name="HoloCard" />

## When to use

`HoloCard` — Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.

- Use when you need pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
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
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`HoloCard` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A holographic collectible 5:7 card (Arc Holo card, design reference) with spring-damped 3D perspective tilt, pointer-tracked rainbow diffraction foil (ColorDodge), parallax glitter constellation (Overlay), radial specular glare (Overlay), 1 px luminous edge rim, leaning floating shadow, and smooth 180° double-sided flip.
- Click left/right half (spins −180° / +180°) or press Enter/Space to turn it over; zero DOM rebuilds during animation.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-pressed`, `aria-roledescription`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |

## Responsive and performance notes

- **Responsive**: Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- **Responsive**: A holographic collectible 5:7 card (Arc Holo card, design reference) with spring-damped 3D perspective tilt, pointer-tracked rainbow diffraction foil (ColorDodge), parallax glitter constellation (Overlay), radial specular glare (Overlay), 1 px luminous edge rim, leaning floating shadow, and smooth 180° double-sided flip.

## API reference

Public properties and callbacks on `HoloCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BackDetail` | `string` | `"Telescope bay 4, Fridays at dusk"` | Text value controlling the component's back detail content. |
| `BackTitle` | `string` | `"Clear skies"` | Text value controlling the component's back title content. |
| `BadgeText` | `string` | `"Patron"` | Text value controlling the component's badge text content. |
| `CornerRadius` | `double` | `22` | Corner radius in px. Default 22. |
| `FrontSubtitle` | `string` | `"Night observer"` | Text value controlling the component's front subtitle content. |
| `FrontTitle` | `string` | `"Mira Okafor"` | Text value controlling the component's front title content. |
| `Intensity` | `double` | `1` | Strength of the foil, glitter, and glare (0..1; 0 leaves the content plain). Default 1. |
| `IsFlipped` | `bool?` | `null` | Controlled flip state. Setting it smoothly turns the card (+180°) without raising flip callbacks. |
| `Label` | `string` | `"Holographic member card"` | Accessible name for the card. |
| `MaxTilt` | `double` | `14` | Maximum tilt angle in degrees at the card's edges (0..60; 0 disables tilt). Default 14. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (Full, Reduced, Off). |
| `ReducedMotion` | `bool?` | `null` | Optional per-instance reduced motion override. |
| `RoleDescription` | `string` | `"flip card"` | Accessible role description when flippable (default `"flip card"`). |
| `SerialNumber` | `string` | `"Pass LX-0417-MO"` | Text value controlling the component's serial number content. |
| `TiltOnly` | `bool` | `false` | When true, disables flipping even when using built-in default faces. |
| `TiltX` | `double?` | `null` | Optional controlled X tilt override in degrees. |
| `TiltY` | `double?` | `null` | Optional controlled Y tilt override in degrees. |
| `Width` | `double?` | `null` | Optional explicit card width in px (5:7 aspect ratio). Defaults to 300 px. |
| `Back` | `Node?` | `null` | Custom back face content. When Front is set and Back is null, the card only tilts. |
| `Front` | `Node?` | `null` | Custom front face content, stretched over the whole 5:7 card and clipped to its corners. |
| `FlippedChanged` | `Action<HoloCardFlippedEventArgs>?` | `null` | Raised with full HoloCardFlippedEventArgs (including flip direction) on user or programmatic flip. |
| `OnFlippedChanged` | `Action<bool>?` | `null` | Raised when a click, tap, keyboard press, or Flip(HoloCardFlipSide) turns the card over. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanFlip` | `bool` | `not extracted` | Read-only can flip state exposed by the component. |
| `CurrentFade` | `double` | `not extracted` | Read-only current fade state exposed by the component. |
| `CurrentFlipAngle` | `double` | `not extracted` | Read-only current flip angle state exposed by the component. |
| `CurrentFlipTarget` | `double` | `not extracted` | Read-only current flip target state exposed by the component. |
| `CurrentHover` | `double` | `not extracted` | Read-only current hover state exposed by the component. |
| `CurrentLightX` | `double` | `not extracted` | Read-only current light x state exposed by the component. |
| `CurrentLightY` | `double` | `not extracted` | Read-only current light y state exposed by the component. |
| `CurrentTiltX` | `double` | `not extracted` | Read-only current tilt x state exposed by the component. |
| `CurrentTiltY` | `double` | `not extracted` | Read-only current tilt y state exposed by the component. |
| `EffectiveIsFlipped` | `bool` | `not extracted` | Read-only effective is flipped state exposed by the component. |
| `IsFlipping` | `bool` | `not extracted` | Read-only is flipping state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `HoloCardFlipSide` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Right` | `0` | A click or tap on the right half: the card spins a further half turn to the right (+180°). |
| `Left` | `1` | A click or tap on the left half: the card spins half a turn back to the left (−180°). |
| `Keyboard` | `2` | Enter or Space: the card spins to the right (+180°). |
| `Programmatic` | `3` | Flip(HoloCardFlipSide) or a controlled IsFlipped update. |

### `HoloCardFlippedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsFlipped` | `bool` | `—` | Whether the back now faces the viewer. |
| `Side` | `HoloCardFlipSide` | `—` | What turned the card over: a click on the left or right half, the keyboard, or code. |

## Related

- [Card mirror form](/arc/card-mirror-form): Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- [Card to article](/arc/card-to-article): Summary card expanding smoothly into a full editorial article.
- [Control center](/arc/control-center): Compact quick-settings tile grid inspired by OS control centers.
- [Link unfurl](/arc/link-unfurl): Rich URL preview unfurl card with metadata and favicon.
- [Sheet stack](/arc/sheet-stack): Layered depth-scaled stacked modal sheets.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/HoloCard.cs`
- NuGet package: `AwAUI.Arc.Special`
