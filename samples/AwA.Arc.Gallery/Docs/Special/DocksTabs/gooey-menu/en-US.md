---
title: "Gooey menu"
summary: "Liquid-fused floating action menu fanning sub-items."
---

<Demo name="GooeyMenu" />

## When to use

`GooeyMenu` — Liquid-fused floating action menu fanning sub-items.

- Use when you need liquid-fused floating action menu fanning sub-items.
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

`GooeyMenu` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Labels fade in beside vertical menus and appear above the hovered or focused bubble on horizontal menus.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Labels fade in beside vertical menus and appear above the hovered or focused bubble on horizontal menus.
- **Semantic roles**: `menuitem`.
- **ARIA attributes**: `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-keyshortcuts`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: Labels fade in beside vertical menus and appear above the hovered or focused bubble on horizontal menus.

## API reference

Public properties and callbacks on `GooeyMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CloseOnInvoke` | `bool` | `true` | Whether invoking an action closes the menu automatically (default true). |
| `CloseOnOutsideClick` | `bool` | `true` | Whether clicking outside an open menu closes it automatically (default true). |
| `DangerColor` | `Color?` | `null` | Optional fill override for danger-marked action bubbles (defaults to theme Danger). |
| `DangerForeground` | `Color?` | `null` | Optional stroke override for glyphs inside danger bubbles (defaults to theme Background). |
| `DefaultOpen` | `bool` | `false` | Initial open state when IsOpen is uncontrolled. |
| `Direction` | `GooeyMenuDirection` | `GooeyMenuDirection.Right` | Direction in which action bubbles bud out from the trigger. |
| `Gap` | `float` | `14` | Edge-to-edge gap between resting bubbles in px (default 14). |
| `IsDisabled` | `bool` | `false` | Disables the trigger and all action bubbles. |
| `IsOpen` | `bool?` | `null` | Controlled open state. Leave null for uncontrolled open/close state. |
| `IsRtl` | `bool` | `false` | Right-to-left reading direction override (flips LabelSide Start / End). |
| `Label` | `string` | `"Quick actions"` | Accessible name of the trigger button and menu. |
| `LabelSide` | `GooeyMenuLabelSide` | `GooeyMenuLabelSide.End` | Side on which floating labels appear for vertical menus (Up or Down). |
| `LiquidColor` | `Color?` | `null` | Optional fill override for the liquid trigger, action bubbles, and metaball bridges (defaults to theme Accent). |
| `LiquidForeground` | `Color?` | `null` | Optional stroke override for glyphs inside normal liquid bubbles (defaults to theme AccentForeground). |
| `LiquidHoverColor` | `Color?` | `null` | Optional fill override for the closed trigger on pointer hover (defaults to theme AccentStrong). |
| `Size` | `float?` | `null` | Optional alias for TriggerSize matching official Arc's `Size` property. |
| `TriggerGlyph` | `SvgDocument?` | `null` | Optional 24x24 stroked trigger glyph; defaults to Plus and rotates 45 degrees when open. |
| `TriggerSize` | `float` | `56` | Diameter of the round trigger button in px (default 56). Action bubbles are 80% of this size. |
| `Items` | `IReadOnlyList<GooeyMenuItem>?` | `null` | Actions displayed as budding bubbles (first item sits nearest the trigger). |
| `OnItemInvoked` | `Action<GooeyMenuItem, int>?` | `null` | Invoked when an action bubble is activated by click, tap, label click, keyboard, or shortcut. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked whenever the menu opens or closes. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `GooeyMenuDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Up` | `0` | Bubbles bud upward from the trigger (the first sits just above it). |
| `Down` | `1` | Bubbles bud downward from the trigger (the first sits just below it). |
| `Left` | `2` | Bubbles bud to the left of the trigger (the first sits just to its left). |
| `Right` | `3` | Bubbles bud to the right of the trigger (the first sits just to its right). |

### `GooeyMenuItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Accessible name of the trigger button and menu. |
| `Glyph` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Shortcut` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsDanger` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsVisible` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Command` | `ICommand?` | `—` | Structured data supplied by the consuming application. |
| `CommandParameter` | `object?` | `—` | Structured data supplied by the consuming application. |
| `Tag` | `object?` | `—` | Structured data supplied by the consuming application. |

### `GooeyMenuLabelSide` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | Before the bubbles in reading direction (left in left-to-right layouts). |
| `End` | `1` | After the bubbles in reading direction (right in left-to-right layouts). |

## Related

- [Action morph](/arc/action-morph): Morphing toolbar pill expanding from icon into contextual actions.
- [Liquid tab bar](/arc/liquid-tab-bar): Fluid spring-interpolated tab bar with gliding indicator.
- [Magnify dock](/arc/magnify-dock): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Morph nav](/arc/morph-nav): Navigation capsule morphing cleanly between active routes.
- [Orbit menu](/arc/orbit-menu): Radial orbital command wheel with spring-deployed actions.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/GooeyMenu.cs`
- NuGet package: `AwAUI.Arc.Special`
