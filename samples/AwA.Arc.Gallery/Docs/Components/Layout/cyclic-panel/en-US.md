---
title: "Cyclic panel"
summary: "Seamless looping panel cycling items end-to-end across fixed viewport slots."
---

<Demo name="Seamless wrap-around spring carousel with swipe" />

## When to use

`CyclicPanel` renders a fixed number of equal viewport slots (`VisibleItemCount`) and loops its `Items` seamlessly end-to-end—wrapping past the last item straight back to the first in either direction without duplicating data. It includes off-edge wrap buffer slots so spring transitions and pointer drags never expose empty edge gaps, plus built-in arrow controls, swipe momentum snapping, optional mouse-wheel stepping, and keyboard navigation.

- **Rotating feature strips and shortcut rails**: cycle highlight cards, quick actions, or media tiles smoothly in a compact horizontal strip.
- **Endless schedule or notification rollers**: switch `Orientation="CyclicOrientation.Vertical"` for compact agenda, shift, or slot strips that wrap continuously.
- **Looping day, hour, or category selectors**: present bounded cyclic options where wrapping from the last entry back to the first feels natural.

## When not to use

- **Linear lists with a real beginning and end**: use [Scroll area](/arc/scroll-area) when users should stop at the top or bottom without wrapping.
- **Paged marketing slides with dot indicators and autoplay**: use [Carousel](/arc/carousel) for discrete hero slides with pagination dots.
- **Large datasets of hundreds or thousands of rows**: `CyclicPanel` builds all items in `Items`; use [Table](/arc/table) or [Data grid](/arc/data-grid) for large tabular collections.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and primitive controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Provide at least `VisibleItemCount + 1` nodes in `Items` so off-edge leading and trailing buffer slots stay populated during spring glides. Use uncontrolled `DefaultOffset` or controlled `Offset` + `OffsetChanged`.

```xml
@using AwA.Arc

<CyclicPanel VisibleItemCount="3"
             Spacing="8"
             EnableSwipe="true"
             AnimateTransitions="true"
             ShowControls="true"
             Items="_featureTiles" />
```

```csharp
int offset = 0;

var panel = new CyclicPanel
{
    VisibleItemCount = 3,
    Spacing = 8f,
    EnableSwipe = true,
    EnableWheel = false,
    AnimateTransitions = true,
    Offset = offset,
    OffsetChanged = next => offset = next,
    Items =
    [
        MakeCard("01 · Tokens", "OKLCH perceptual ramps"),
        MakeCard("02 · Springs", "RK4 damped motion"),
        MakeCard("03 · NativeAOT", "Zero reflection runtime"),
        MakeCard("04 · Retained", "2-layer DrawingSurface"),
    ],
};
```

### Vertical cyclic slot strip

Set `Orientation="CyclicOrientation.Vertical"` to stack the equal slots vertically with Up/Down chevron buttons and vertical pointer swipe.

<Demo name="Vertical cyclic slot strip" />

### Swipe, wheel, and wrap indexing

- **Pointer swipe (`EnableSwipe="true"`)**: dragging across the viewport translates the track imperatively (`SetVisualOverride`) with zero DOM rebuilds, clamping drag to `1.15×` slot pitch and snapping to the next/previous item when release displacement exceeds `24%` of slot pitch (or `300 px/s` flick velocity).
- **Mouse wheel (`EnableWheel="true"`)**: steps forward or backward on wheel ticks (`DeltaX` or `DeltaY` for horizontal tracks, `DeltaY` for vertical tracks).
- **Index wrapping**: `CyclicPanel.WrapIndex(index, count)` normalizes any negative or out-of-range index cleanly into `[0, count)`.

### Composition and shell properties

`CyclicPanel` supports `Class` (merged onto the root container), `Rest` (forwarded unmatched attributes), and `Ref`.

### Design tokens

Tokens referenced by this component:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Zero-rebuild spring glide**: changing `Offset` computes the shortest wrap direction around the loop and drives a single `MotionValue` (`ArcSpring.Smooth`) on the track's `TranslateX` / `TranslateY` visual override while off-edge buffer slots (`buf-lead-*`, `buf-trail-*`) fill the incoming and outgoing edges.
- **Swipe release carry-over**: pointer release velocity feeds straight into `AnimateTo(..., initialVelocity: carryVel)` for continuous momentum.
- **Reduced / Off (or `AnimateTransitions="false"`)**: transitions snap immediately to `0` track offset without spatial sliding.

## Accessibility and keyboard

- Root container sets `role="region"`, `tabindex="0"`, `aria-label="Cyclic panel"`, and `data-offset` / `data-orientation` attributes.
- Previous and next wrap buttons include explicit `"Previous item"` and `"Next item"` `aria-label` attributes, while off-edge buffer slots are marked `aria-hidden="true"` so screen readers do not announce duplicate buffer nodes.
- **Keyboard interaction**:

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the panel region and its previous/next controls. |
| `ArrowRight` / `ArrowLeft` | Steps forward or backward when `Orientation` is `Horizontal`. |
| `ArrowDown` / `ArrowUp` | Steps forward or backward when `Orientation` is `Vertical`. |

## API reference

Public properties and static helpers on `CyclicPanel`:

| Property / Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<Node>` | `[]` | Child nodes cycled seamlessly across the visible slots. |
| `Orientation` | `CyclicOrientation` | `Horizontal` | Layout and scroll axis (`Horizontal` or `Vertical`). |
| `VisibleItemCount` | `int` | `3` | Number of equal-sized slots shown simultaneously (`>= 1`). |
| `Spacing` | `float` | `8` | Gap in logical pixels between adjacent slots (`>= 0`). |
| `Offset` | `int?` | `null` | Controlled leading item index (automatically wrapped into `[0, Items.Count)`). |
| `DefaultOffset` | `int` | `0` | Initial uncontrolled leading item index. |
| `OffsetChanged` | `Action<int>?` | `null` | Invoked when the wrapped leading item index changes. |
| `ShowControls` | `bool` | `true` | Displays previous/next wrap buttons beside the viewport when `Items.Count > 1`. |
| `EnableSwipe` | `bool` | `true` | Enables zero-rebuild pointer drag/swipe gestures with momentum snap. |
| `EnableWheel` | `bool` | `false` | Enables mouse-wheel stepping over the track viewport. |
| `AnimateTransitions` | `bool` | `true` | Enables `ArcSpring.Smooth` slide animations when `ArcThemeManager.MotionLevel == Full`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `WrapIndex(int index, int count)` | `static int` | `—` | Wraps any integer index safely into `[0, count)`. |

## Supporting types

### `CyclicOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Horizontal` | `0` | Arranges visible slots left-to-right with Left/Right controls and horizontal swipe. |
| `Vertical` | `1` | Stacks visible slots top-to-bottom with Up/Down controls and vertical swipe. |

## Related

- [Back to top](/arc/back-to-top): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Full screen panel](/arc/full-screen-panel): Container that expands into a full-viewport portal overlay with Escape exit.
- [Sticky](/arc/sticky): Sticky edge-pinning wrapper with configurable offset, z-index, and stuck elevation.
- [Tile panel](/arc/tile-panel): Bento dashboard grid supporting per-tile column and row spans.
- [Waterfall panel](/arc/waterfall-panel): Multi-column masonry layout placing variable-height items into the shortest column.

## Source

- `src/AwA.Arc.Primitives/Layout/CyclicPanel.cs`
- NuGet package: `AwAUI.Arc`
