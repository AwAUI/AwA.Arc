---
title: "Carousel"
summary: "Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators."
---

<Demo name="Slides" />

## When to use

`Carousel` — Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.

- Use when you need slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- **Asset inspection and comparison**: browse slide decks, multi-page documents, before/after renders, or annotated scans.
- **Codes and scanning workflows**: render crisp QR codes, linear barcodes, Data Matrix symbols, or capture HID scanner bursts.
- **Visual surfaces and branding**: layer subtle linear-light mesh gradients behind hero headers and showcase cards.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<Carousel ShowArrows="true"
          ShowDots="true"
          CurrentIndex="@_index.Value"
          CurrentIndexChanged="@(i => _index.Value = i)"
          Slides="@_slides" />

@code {
    readonly State<int> _index = new(0);
}
```

## Examples

### Dot-only slide switcher

Set ShowArrows = false for a cleaner card deck navigated via dots or keyboard arrows.

<Demo name="Dot-only slide switcher" />

## Anatomy and states

Keep Carousel slides self-contained and focusable so Left/Right arrow navigation works smoothly without stealing scroll.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Interactive Arc slide carousel with a continuous horizontal spring track (Smooth), zero-rebuild imperative `translate3d` glides, pointer drag-to-swipe with RubberBand edge overscroll, circular previous/next navigation arrows, keyboard arrow support, and morphing pill dot indicators.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- Interactive Arc slide carousel with a continuous horizontal spring track (Smooth), zero-rebuild imperative `translate3d` glides, pointer drag-to-swipe with RubberBand edge overscroll, circular previous/next navigation arrows, keyboard arrow support, and morphing pill dot indicators.
- Keep Carousel slides self-contained and focusable so Left/Right arrow navigation works smoothly without stealing scroll.
- **ARIA attributes**: `aria-current`, `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |

## Responsive and performance notes

- **Responsive**: Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- **Responsive**: Interactive Arc slide carousel with a continuous horizontal spring track (Smooth), zero-rebuild imperative `translate3d` glides, pointer drag-to-swipe with RubberBand edge overscroll, circular previous/next navigation arrows, keyboard arrow support, and morphing pill dot indicators.

## API reference

Public properties and callbacks on `Carousel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentIndex` | `int?` | `null` | Controlled active slide index. Leave null for uncontrolled mode. |
| `DefaultIndex` | `int` | `0` | Initial slide index when uncontrolled. |
| `ShowArrows` | `bool` | `true` | Displays floating previous/next circular chevron controls. |
| `ShowDots` | `bool` | `true` | Displays pill progress indicators beneath the viewport. |
| `Slides` | `NodeList?` | `null` | Collection of slide Nodes displayed one at a time. |
| `CurrentIndexChanged` | `Action<int>?` | `null` | Callback fired whenever the slide changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Image compare](/arc/image-compare): Interactive draggable before/after split comparison frame.
- [Page viewer](/arc/page-viewer): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](/arc/image-annotator): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](/arc/qr-code): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.
- [Barcode](/arc/barcode): Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

## Source

- `src/AwA.Arc.Extras/Media/Carousel.cs`
- NuGet package: `AwAUI.Arc`
