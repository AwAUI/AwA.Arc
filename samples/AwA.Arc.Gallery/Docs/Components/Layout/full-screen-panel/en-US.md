---
title: "Full screen panel"
summary: "Container that expands into a full-viewport portal overlay with Escape exit."
---

<Demo name="FLIP morph expandable analytics stage" />

## When to use

`FullScreenPanel` — Container that expands into a full-viewport portal overlay with Escape exit.

- Use when you need container that expands into a full-viewport portal overlay with Escape exit.
- **Dashboard and gallery grids**: organize heterogeneous cards into balanced bento tiles or variable-height masonry columns.
- **Long-scroll navigation helpers**: pin contextual headers or offer quick return-to-top actions on tall pages.
- **Immersive focus views**: expand complex charts, code, or previews into full-viewport overlays with Escape dismissal.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Viewport mode container

Use FullScreenMode.Viewport to expand inside a framed viewport overlay with blurred backdrop scrim.

<Demo name="Viewport mode container" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Container panel that expands its content seamlessly into a full-viewport overlay portal with a built-in toggle button, footprint-preserving placeholder, smooth zero-rebuild FLIP spring expansion from the inline card geometry, and global Escape key exit.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Container that expands into a full-viewport portal overlay with Escape exit.
- **Responsive**: Container panel that expands its content seamlessly into a full-viewport overlay portal with a built-in toggle button, footprint-preserving placeholder, smooth zero-rebuild FLIP spring expansion from the inline card geometry, and global Escape key exit.

## API reference

Public properties and callbacks on `FullScreenPanel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultFullScreen` | `bool` | `false` | Initial uncontrolled full-screen state. |
| `ExitOnEscape` | `bool` | `true` | Restores inline layout when pressing Escape. |
| `FullScreenClass` | `string?` | `null` | Optional Tailwind classes merged onto the expanded full-screen surface. |
| `IsFullScreen` | `bool?` | `null` | Controlled full-screen state. |
| `Mode` | `FullScreenMode` | `Overlay` | Overlay or Viewport presentation mode. |
| `ShowEscapeHint` | `bool` | `true` | Shows an `Esc` shortcut hint beside the exit button while expanded (default true). |
| `ShowToggleButton` | `bool` | `true` | Shows the built-in Enter/Exit full-screen toggle button (default true). |
| `Title` | `string?` | `null` | Header label shown beside the full-screen toggle. |
| `HeaderActions` | `NodeList?` | `null` | Optional extra action nodes rendered beside the toggle button in the header bar. |
| `FullScreenChanged` | `Action<bool>?` | `null` | Invoked when full-screen mode changes. |
| `Children` | `NodeList?` | `null` | Content rendered inside the panel. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the inline panel container (and its placeholder when expanded). |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `FullScreenMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Overlay` | `0` |  |
| `Viewport` | `1` |  |

## Related

- [Back to top](/arc/back-to-top): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Cyclic panel](/arc/cyclic-panel): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Sticky](/arc/sticky): Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.
- [Tile panel](/arc/tile-panel): Bento dashboard grid supporting per-tile column and row spans.
- [Waterfall panel](/arc/waterfall-panel): Multi-column masonry layout placing variable-height items into the shortest column.

## Source

- `src/AwA.Arc.Primitives/Layout/FullScreenPanel.cs`
- NuGet package: `AwAUI.Arc`
