---
title: "Tool dock"
summary: "Floating studio tool palette with active tool indicator."
---

<Demo name="ToolDock" />

## When to use

`ToolDock` — Floating studio tool palette with active tool indicator.

- Use when you need floating studio tool palette with active tool indicator.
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

`ToolDock` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Floating canvas tool dock with 1:1 fidelity to `AwA.Arc.ToolDock`: a single seamless filleted bar-and-tray surface with 0.5px hairline and raised shadow, spring-gliding accent selection tint with velocity handoff, 90ms press dip & 580ms release spring, dual-layer 2px blur-morph group glyph swaps, rolling tabular odometer danger badges with 2px cutout rings, 5×5px L-shaped group corner marks, floating inverted tooltip pill with shortcut keycaps and 800ms warm window, horizontal/vertical orientation, direct drag-to-reorder with neighbor FLIP springs & Alt+Arrow keyboard reorder, and full Reduced/Off motion compliance — all animated with ZERO per-frame DOM rebuilds via DrawingSurface.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Floating canvas tool dock with 1:1 fidelity to `AwA.Arc.ToolDock`: a single seamless filleted bar-and-tray surface with 0.5px hairline and raised shadow, spring-gliding accent selection tint with velocity handoff, 90ms press dip & 580ms release spring, dual-layer 2px blur-morph group glyph swaps, rolling tabular odometer danger badges with 2px cutout rings, 5×5px L-shaped group corner marks, floating inverted tooltip pill with shortcut keycaps and 800ms warm window, horizontal/vertical orientation, direct drag-to-reorder with neighbor FLIP springs & Alt+Arrow keyboard reorder, and full Reduced/Off motion compliance — all animated with ZERO per-frame DOM rebuilds via DrawingSurface.
- **Semantic roles**: `group`, `toolbar`.
- **ARIA attributes**: `aria-expanded`, `aria-label`, `aria-pressed`.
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

## API reference

Public properties and callbacks on `ToolDock`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CanReorder` | `bool` | `false` | Whether users can reorder slots by dragging along the dock or pressing Alt + Arrow keys. |
| `CloseOnOutsideClick` | `bool` | `true` | Whether clicking outside the dock closes an open group tray (default true). |
| `Label` | `string` | `"Tools"` | Accessible toolbar name for the dock (default "Tools"). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to the active ArcThemeManager motion level). |
| `Orientation` | `ToolDockOrientation` | `ToolDockOrientation.Horizontal` | Bar orientation: Horizontal (official default) or Vertical. |
| `SelectedValue` | `string?` | `null` | Controlled selected tool or group member value. When null, selection is managed internally. |
| `Items` | `IReadOnlyList<ToolDockItem>?` | `null` | Dock entries (single tools and/or expandable groups). Uses the default 6-tool canvas dock when null or empty. |
| `OnReorder` | `Action<int, int>?` | `null` | Raised when a slot moves from `oldIndex` to `newIndex`. |
| `OnReordered` | `Action<ToolDockItem, int, int>?` | `null` | Raised when a slot moves (`item`, `oldIndex`, `newIndex`). |
| `OnSelect` | `Action<ToolDockItem>?` | `null` | Raised when a tool or group member is chosen by pointer or keyboard (even if already selected). |
| `OnSelectionChanged` | `Action<string, string>?` | `null` | Raised when the effective selected value changes (`oldValue`, `newValue`). |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root dock element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `OrderedItems` | `IReadOnlyList<ToolDockItem>` | `not extracted` | Current slot order (reflects any drag or Alt+Arrow reordering). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ToolDockItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Label` | `string` | `—` | Accessible toolbar name for the dock (default "Tools"). |
| `Glyph` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Shortcut` | `string?` | `—` | Text data supplied by the consuming application. |
| `Badge` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Disabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Members` | `IReadOnlyList<ToolDockItem>` | `—` | Collection data supplied by the consuming application. |
| `IsGroup` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `ToolDockOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Horizontal` | `0` | Horizontal bar with group trays and floating labels opening above the dock (official default). |
| `Vertical` | `1` | Vertical bar with group trays and floating labels opening to the right of the dock. |

## Related

- [Action morph](/arc/action-morph): Morphing toolbar pill expanding from icon into contextual actions.
- [Gooey menu](/arc/gooey-menu): Liquid-fused floating action menu fanning sub-items.
- [Liquid tab bar](/arc/liquid-tab-bar): Fluid spring-interpolated tab bar with gliding indicator.
- [Magnify dock](/arc/magnify-dock): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Morph nav](/arc/morph-nav): Navigation capsule morphing cleanly between active routes.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/ToolDock.cs`
- NuGet package: `AwAUI.Arc.Special`
