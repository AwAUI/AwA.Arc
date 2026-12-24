---
title: "Cyclic panel"
summary: "Seamless looping panel cycling items end-to-end across fixed viewport slots."
---

<Demo name="Seamless wrap-around spring carousel with swipe" />

## When to use

`CyclicPanel` — Seamless looping panel cycling items end-to-end across fixed viewport slots.

- Use when you need seamless looping panel cycling items end-to-end across fixed viewport slots.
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

### Vertical cyclic slot strip

Switch Orientation = Vertical for endless schedule or notification rollers.

<Demo name="Vertical cyclic slot strip" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Seamless looping panel whose items wrap end-to-end without a seam: after the last item comes the first again, displaying VisibleItemCount equal slots with zero-rebuild spring sliding physics, pointer swipe/drag with momentum snap, optional mouse wheel stepping, and keyboard navigation.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Seamless looping panel whose items wrap end-to-end without a seam: after the last item comes the first again, displaying VisibleItemCount equal slots with zero-rebuild spring sliding physics, pointer swipe/drag with momentum snap, optional mouse wheel stepping, and keyboard navigation.
- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |

## Responsive and performance notes

- **Responsive**: Seamless looping panel cycling items end-to-end across fixed viewport slots.
- **Responsive**: Seamless looping panel whose items wrap end-to-end without a seam: after the last item comes the first again, displaying VisibleItemCount equal slots with zero-rebuild spring sliding physics, pointer swipe/drag with momentum snap, optional mouse wheel stepping, and keyboard navigation.

## API reference

Public properties and callbacks on `CyclicPanel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateTransitions` | `bool` | `true` | Enables smooth spring slide animation on transitions (default true). |
| `DefaultOffset` | `int` | `0` | Initial uncontrolled offset (default 0). |
| `EnableSwipe` | `bool` | `true` | Allows pointer drag/swipe gestures across the track (default true). |
| `EnableWheel` | `bool` | `false` | Allows mouse wheel stepping over the track (default false). |
| `Offset` | `int?` | `null` | Controlled leading item index (automatically wrapped into `[0, Items.Count)`). |
| `Orientation` | `CyclicOrientation` | `Horizontal` | Horizontal or Vertical layout direction. |
| `ShowControls` | `bool` | `true` | Shows previous/next wrap controls. |
| `Spacing` | `float` | `8` | Gap in logical pixels between adjacent slots (default 8). |
| `VisibleItemCount` | `int` | `3` | Number of simultaneously visible slots. |
| `Items` | `IReadOnlyList<Node>` | `[]` | Nodes looped seamlessly without a seam. |
| `OffsetChanged` | `Action<int>?` | `null` | Invoked when the leading item index changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `CyclicOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Horizontal` | `0` |  |
| `Vertical` | `1` |  |

## Related

- [Back to top](/arc/back-to-top): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Full screen panel](/arc/full-screen-panel): Container that expands into a full-viewport portal overlay with Escape exit.
- [Sticky](/arc/sticky): Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.
- [Tile panel](/arc/tile-panel): Bento dashboard grid supporting per-tile column and row spans.
- [Waterfall panel](/arc/waterfall-panel): Multi-column masonry layout placing variable-height items into the shortest column.

## Source

- `src/AwA.Arc.Primitives/Layout/CyclicPanel.cs`
- NuGet package: `AwAUI.Arc`
