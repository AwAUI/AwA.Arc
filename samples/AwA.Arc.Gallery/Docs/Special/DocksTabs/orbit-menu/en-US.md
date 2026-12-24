---
title: "Orbit menu"
summary: "Radial orbital command wheel with spring-deployed actions."
---

<Demo name="OrbitMenu" />

## When to use

`OrbitMenu` — Radial orbital command wheel with spring-deployed actions.

- Use when you need radial orbital command wheel with spring-deployed actions.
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

`OrbitMenu` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Radial orbital command wheel with spring-deployed actions.
- Features staggered swirling deployment with launch blur, quartic magnetic pull and growth, an arc-gliding selection lens, a 3-line morphing trigger glyph (ellipsis ↔ close ↔ check), and a frosted-glass label pill with springing width and BlurSwap text — all rendered on DrawingSurface with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `menuitem`.
- **ARIA attributes**: `aria-expanded`, `aria-haspopup`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Delete` | Removes the selected item or deletes the following character. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: Quick actions for one object, arrayed on an arc around a round trigger: press and drag in an action's angular sector and release to fire it, or tap to keep the arc open for hover and click.
- **Performance**: Features staggered swirling deployment with launch blur, quartic magnetic pull and growth, an arc-gliding selection lens, a 3-line morphing trigger glyph (ellipsis ↔ close ↔ check), and a frosted-glass label pill with springing width and BlurSwap text — all rendered on DrawingSurface with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `OrbitMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Announces` | `bool` | `true` | Whether confirmations are announced through a polite live region (default true). |
| `CancelText` | `string` | `"Release to cancel"` | Pill hint shown while dragging away from all actions. |
| `CloseOnOutsideClick` | `bool` | `true` | Whether pressing outside an open arc closes it automatically (default true). |
| `DefaultOpen` | `bool` | `false` | Initial open state when IsOpen is uncontrolled. |
| `DirectionDegrees` | `double` | `-90` | Direction the arc faces in degrees clockwise from right (default -90: straight up). |
| `IsDisabled` | `bool` | `false` | Disables the trigger and closes any open arc (opacity 0.45). |
| `IsOpen` | `bool?` | `null` | Controlled open state. Leave null for uncontrolled open/close state. |
| `Label` | `string` | `"Actions"` | Accessible name of the trigger and menu; also shown in the pill when open with no target. |
| `Radius` | `float` | `104` | Distance from trigger center to each action's resting center in px (default 104). |
| `SpreadDegrees` | `double` | `150` | Angular span of the arc in degrees (default 150; 360 spreads evenly round a full ring). |
| `Actions` | `IReadOnlyList<OrbitMenuAction>?` | `null` | Actions arrayed along the orbit arc. |
| `OnActionInvoked` | `Action<OrbitMenuAction, int>?` | `null` | Invoked when an action fires via release, click, or keyboard. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked whenever the arc opens or closes. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `OrbitMenuAction` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Accessible name of the trigger and menu; also shown in the pill when open with no target. |
| `DoneText` | `string?` | `—` | Text data supplied by the consuming application. |
| `Glyph` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Tone` | `OrbitMenuActionTone` | `—` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsVisible` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Command` | `ICommand?` | `—` | Structured data supplied by the consuming application. |
| `CommandParameter` | `object?` | `—` | Structured data supplied by the consuming application. |
| `Tag` | `object?` | `—` | Structured data supplied by the consuming application. |

### `OrbitMenuActionTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Foreground neutral ink and inverted lens. |
| `Danger` | `1` | Danger semantic color and danger-tinted lens for destructive actions. |

## Related

- [Action morph](/arc/action-morph): Morphing toolbar pill expanding from icon into contextual actions.
- [Gooey menu](/arc/gooey-menu): Liquid-fused floating action menu fanning sub-items.
- [Liquid tab bar](/arc/liquid-tab-bar): Fluid spring-interpolated tab bar with gliding indicator.
- [Magnify dock](/arc/magnify-dock): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Morph nav](/arc/morph-nav): Navigation capsule morphing cleanly between active routes.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/OrbitMenu.cs`
- NuGet package: `AwAUI.Arc.Special`
