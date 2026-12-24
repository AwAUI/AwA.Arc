---
title: "Sticker peel"
summary: "Peelable glossy vinyl sticker with curl shadow."
---

<Demo name="StickerPeel" />

## When to use

`StickerPeel` — Peelable glossy vinyl sticker with curl shadow.

- Use when you need peelable glossy vinyl sticker with curl shadow.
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

`StickerPeel` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Hovering lifts the nearest corner (or nearest 8-way rim point on circles) by 10 px; dragging folds the sticker back along the real perpendicular-bisector fold line (clamped to ±35° lean) with a glossy vinyl sheen, soft screen-downward cast shadows, and a matte warm paper/adhesive backing; pulling past the peel-off threshold lifts the sticker by 3% with a 200 ms shadow fade and rubber-band edge resistance; releasing settles it onto the surface via critically damped springs with ZERO per-frame DOM rebuilds.
- Under reduced motion there is no hover lift or fold: pressing picks up and follows the pointer 1:1.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Full keyboard support: Tab to a sticker (keyboard-only focus ring), Enter/Space picks up or sticks down, Arrow keys nudge by 10 px (Shift + Arrow by 40 px), and Escape returns it to where it was picked up.
- **ARIA attributes**: `aria-live`, `aria-pressed`, `aria-roledescription`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: Hovering lifts the nearest corner (or nearest 8-way rim point on circles) by 10 px; dragging folds the sticker back along the real perpendicular-bisector fold line (clamped to ±35° lean) with a glossy vinyl sheen, soft screen-downward cast shadows, and a matte warm paper/adhesive backing; pulling past the peel-off threshold lifts the sticker by 3% with a 200 ms shadow fade and rubber-band edge resistance; releasing settles it onto the surface via critically damped springs with ZERO per-frame DOM rebuilds.
- **Responsive**: Under reduced motion there is no hover lift or fold: pressing picks up and follows the pointer 1:1.

## API reference

Public properties and callbacks on `StickerPeel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Height` | `float?` | `null` | Optional fixed surface height in px (e.g. 340, 300, 260). |
| `Label` | `string` | `"Stickers"` | Accessible name (and headline when Content is omitted). |
| `MinHeight` | `float?` | `null` | Minimum surface height in px (default 280, matching `StickerPeelToken.SurfaceMinHeight`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override for demos/tests. |
| `Positions` | `IReadOnlyDictionary<string, StickerPlacement>?` | `null` | The placement of every sticker, ready to save and pass back as Positions. |
| `Stickers` | `IReadOnlyList<StickerPeelItem>?` | `null` | The stickers on the surface. When omitted, renders the official four Arc Preview stickers. |
| `Child` | `Node?` | `null` | Surface content drawn underneath the stickers (single child). |
| `Content` | `Node?` | `null` | Arbitrary AwAUI node printed inside the white die-cut border. |
| `OnPositionsChanged` | `Action<IReadOnlyDictionary<string, StickerPlacement>>?` | `null` | Raised once a sticker has settled somewhere new, with every placement. |
| `OnReady` | `Action<StickerPeel>?` | `null` | Invoked when the component mounts so callers can retain a handle to call Reset. |
| `PositionsChanged` | `Action<StickerPeelPositionsChangedEventArgs>?` | `null` | Raised once a sticker has settled somewhere new, with the placed sticker id and full placement map. |
| `Children` | `NodeList?` | `null` | Surface content drawn underneath the stickers (multiple children). |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the surface root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentPositions` | `IReadOnlyDictionary<string, StickerPlacement>` | `not extracted` | Read-only current positions state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `StickerPeelItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable id, used as the key in Positions. |
| `Label` | `string` | `—` | Accessible name (and headline when Content is omitted). |
| `Tagline` | `string` | `—` | Optional subtitle rendered when Content is omitted. |
| `Content` | `Node?` | `—` | Arbitrary AwAUI node printed inside the white die-cut border. |
| `Shape` | `StickerPeelShape` | `—` | Outline of the die cut. |
| `InitialX` | `double` | `—` | Starting centre across the surface, from 0 to 1. |
| `InitialY` | `double` | `—` | Starting centre down the surface, from 0 to 1. |
| `InitialAngle` | `double` | `—` | Starting rotation in degrees. |
| `Accent` | `Color?` | `—` | Optional background accent color when Content is omitted. |
| `X` | `double` | `—` | Starting centre across the surface, from 0 to 1 (alias for InitialX). |
| `Y` | `double` | `—` | Starting centre down the surface, from 0 to 1 (alias for InitialY). |
| `Rotate` | `double` | `—` | Starting rotation in degrees (alias for InitialAngle). |

### `StickerPeelPositionsChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable id, used as the key in Positions. |
| `Positions` | `IReadOnlyDictionary<string, StickerPlacement>` | `—` | The placement of every sticker, ready to save and pass back as Positions. |

### `StickerPeelShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Rounded` | `0` | A rectangle with rounded corners (14 px die-cut radius). Peels from a corner along its diagonal. |
| `Badge` | `0` | Alias for Rounded preserved for backwards compatibility. |
| `Pill` | `1` | A pill: a rectangle with fully rounded ends. Peels from a corner along its diagonal. |
| `Circle` | `2` | A circle (the smaller side is its diameter). Peels from the rim point nearest the pointer. |

### `StickerPlacement` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `X` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Y` | `double` | `—` | Numeric value supplied by the consuming application. |
| `AngleDeg` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Rotate` | `double` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Orbit logos](/arc/orbit-logos): Concentric rotating brand emblem rings with interactive detail card.
- [Page curl](/arc/page-curl): Interactive corner-peeling page curl preview card.
- [Prize wheel](/arc/prize-wheel): Spinnable segmented reward wheel with pointer deceleration.
- [Spoiler dust](/arc/spoiler-dust): Particle-masked spoiler reveal clearing on click.
- [Ticket tear](/arc/ticket-tear): Perforated event ticket that tears cleanly along its seam.

## Source

- `src/AwA.Arc.Special.Motion/Playful/StickerPeel.cs`
- NuGet package: `AwAUI.Arc.Special`
