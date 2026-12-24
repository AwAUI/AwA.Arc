---
title: "Back to top"
summary: "Floating return-to-top trigger that appears once scroll offset passes a threshold."
---

<Demo name="Live scroll feed, progress ring & spring return" />

## When to use

`BackToTop` — Floating return-to-top trigger that appears once scroll offset passes a threshold.

- Use when you need floating return-to-top trigger that appears once scroll offset passes a threshold.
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

### Corner placements & sizes

Anchor to BottomRight, BottomLeft, or TopRight and choose icon-only or labeled pills.

<Demo name="Corner placements & sizes" />

## Anatomy and states

`BackToTop` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Floating action button that appears once scroll offset passes Threshold and smoothly springs back to top when clicked.
- Supports direct ScrollController attachment (zero parent rebuilds while scrolling), optional circular scroll-progress ring, and smooth interruptible spring return.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `BackToTop`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Fixed` | `bool` | `false` | Uses viewport-fixed positioning when true; container-absolute positioning when false (default false). |
| `Label` | `string?` | `null` | Optional short label rendered next to the upward arrow (turns the circle into a pill). |
| `Placement` | `BackToTopPlacement` | `BottomRight` | Corner anchor: BottomRight, BottomLeft, TopRight, TopLeft. |
| `ScrollController` | `ScrollController?` | `null` | Direct scroll controller observed with zero parent rebuilds and spring return. |
| `ScrollOffset` | `double` | `0` | Manual vertical scroll position when ScrollController is null. |
| `ShowProgress` | `bool` | `false` | Displays a subtle circular accent scroll-progress ring around icon-only buttons when bound to ScrollController (default false). |
| `Size` | `ControlSize` | `ControlSize.Medium` | Control size scale (default Medium). |
| `SmoothScroll` | `bool` | `true` | Uses smooth spring physics when scrolling ScrollController back to top (default true). |
| `Threshold` | `double` | `200` | Offset above which the trigger appears. |
| `Visible` | `bool?` | `null` | Optional explicit visibility override. When null, computed from scroll offset vs Threshold. |
| `OnScrollToTop` | `Action?` | `null` | Callback invoked when activated. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the button. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BackToTopPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `BottomRight` | `0` |  |
| `BottomLeft` | `1` |  |
| `TopRight` | `2` |  |
| `TopLeft` | `3` |  |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

## Related

- [Cyclic panel](/arc/cyclic-panel): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Full screen panel](/arc/full-screen-panel): Container that expands into a full-viewport portal overlay with Escape exit.
- [Sticky](/arc/sticky): Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.
- [Tile panel](/arc/tile-panel): Bento dashboard grid supporting per-tile column and row spans.
- [Waterfall panel](/arc/waterfall-panel): Multi-column masonry layout placing variable-height items into the shortest column.

## Source

- `src/AwA.Arc.Primitives/Layout/BackToTop.cs`
- NuGet package: `AwAUI.Arc`
