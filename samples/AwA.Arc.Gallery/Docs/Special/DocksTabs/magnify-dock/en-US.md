---
title: "Magnify dock"
summary: "macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce."
---

<Demo name="MagnifyDock" />

## When to use

`MagnifyDock` — macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.

- Use when you need macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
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

`MagnifyDock` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A macOS-inspired desktop app dock whose icons swell in a smooth spring-damped raised-cosine bell wave under the pointer or keyboard focus (matching `AwA.Arc.MagnifyDock` and `MagnifyDockModel`), with a dynamically expanding frosted-glass shelf (DrawBackdrop + 1px specular rim), bottom-anchored icon scaling & reflow, spring-animated 3-hop launch bounce, floating tooltip pill, running-app indicator dots, divider separators, and roving-tabindex keyboard navigation — all animated with ZERO per-frame DOM rebuilds via DrawingSurface and imperative SetStyleOverride.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- A macOS-inspired desktop app dock whose icons swell in a smooth spring-damped raised-cosine bell wave under the pointer or keyboard focus (matching `AwA.Arc.MagnifyDock` and `MagnifyDockModel`), with a dynamically expanding frosted-glass shelf (DrawBackdrop + 1px specular rim), bottom-anchored icon scaling & reflow, spring-animated 3-hop launch bounce, floating tooltip pill, running-app indicator dots, divider separators, and roving-tabindex keyboard navigation — all animated with ZERO per-frame DOM rebuilds via DrawingSurface and imperative SetStyleOverride.
- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: A macOS-inspired desktop app dock whose icons swell in a smooth spring-damped raised-cosine bell wave under the pointer or keyboard focus (matching `AwA.Arc.MagnifyDock` and `MagnifyDockModel`), with a dynamically expanding frosted-glass shelf (DrawBackdrop + 1px specular rim), bottom-anchored icon scaling & reflow, spring-animated 3-hop launch bounce, floating tooltip pill, running-app indicator dots, divider separators, and roving-tabindex keyboard navigation — all animated with ZERO per-frame DOM rebuilds via DrawingSurface and imperative SetStyleOverride.

## API reference

Public properties and callbacks on `MagnifyDock`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Gap` | `float` | `8` | Horizontal space between icons, in px (default 8). |
| `ItemSize` | `float` | `48` | Side length of an icon at rest, in px (default 48). |
| `Label` | `string` | `"Dock"` | Accessible toolbar name for the dock (default "Dock"). |
| `Magnification` | `double` | `1.8` | Peak scale directly under the lens (default 1.8; 1 disables magnification). |
| `MarksLaunched` | `bool` | `true` | Whether launching an icon marks it running with a dot beneath it (default true). |
| `NoBackdrop` | `bool` | `false` | When true, disables compositor backdrop blur and paints a translucent fallback shelf. |
| `Reach` | `double` | `150` | Distance from the lens centre over which icons grow, in px (default 150). |
| `ReduceTransparency` | `bool` | `false` | When true, renders an opaque raised shelf with a plain border and no glass sheen. |
| `ShelfPadding` | `float` | `8` | Padding between the frosted shelf edge and the icons, in px (default 8). |
| `Items` | `IReadOnlyList<MagnifyDockItem>?` | `null` | Dock entries (icons and optional divider separators). Uses the 8-app default dock when null or empty. |
| `OnItemLaunched` | `Action<MagnifyDockItem, int>?` | `null` | Raised when an icon is launched by click, tap, Enter, Space, or Launch. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root dock element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `MagnifyDockItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Accessible toolbar name for the dock (default "Dock"). |
| `Glyph` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `AccentColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `ForegroundColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `IsRunning` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsSeparator` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Content` | `Node?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Action morph](/arc/action-morph): Morphing toolbar pill expanding from icon into contextual actions.
- [Gooey menu](/arc/gooey-menu): Liquid-fused floating action menu fanning sub-items.
- [Liquid tab bar](/arc/liquid-tab-bar): Fluid spring-interpolated tab bar with gliding indicator.
- [Morph nav](/arc/morph-nav): Navigation capsule morphing cleanly between active routes.
- [Orbit menu](/arc/orbit-menu): Radial orbital command wheel with spring-deployed actions.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/MagnifyDock.cs`
- NuGet package: `AwAUI.Arc.Special`
