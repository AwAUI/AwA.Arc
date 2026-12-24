---
title: "Image compare"
summary: "Interactive draggable before/after split comparison frame."
---

<Demo name="Before and after" />

## When to use

`ImageCompare` — Interactive draggable before/after split comparison frame.

- Use when you need interactive draggable before/after split comparison frame.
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

<ImageCompare BeforeLabel="Wireframe"
              AfterLabel="Arc Surface"
              InitialPosition="0.52"
              Height="260"
              Before="@_wireframeNode"
              After="@_styledNode" />
```

## Examples

### Light vs Dark contrast check

Compare fixed light and dark theme planes side-by-side in one split frame.

<Demo name="Light vs Dark contrast check" />

## Anatomy and states

Give both Before and After identical framing and dimensions so dragging the divider reveals pixel-aligned differences.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Interactive split-view comparator for two visual panels with percentage clipping, zero-rebuild pointer-captured drag divider, tactile handle grip, and keyboard arrow adjustments.
- **ARIA attributes**: `aria-label`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Interactive split-view comparator for two visual panels with percentage clipping, zero-rebuild pointer-captured drag divider, tactile handle grip, and keyboard arrow adjustments.

## API reference

Public properties and callbacks on `ImageCompare`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AfterLabel` | `string` | `"After"` | Corner pill badge text for the After layer. |
| `BeforeLabel` | `string` | `"Before"` | Corner pill badge text for the Before layer. |
| `Height` | `float` | `240` | Fixed frame height in logical pixels. |
| `InitialPosition` | `double` | `0.5` | Starting split ratio between 0.0 and 1.0. |
| `After` | `Node?` | `null` | Full-frame underlying right-side content node. |
| `Before` | `Node?` | `null` | Left-side clipped content node. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Carousel](/arc/carousel): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Page viewer](/arc/page-viewer): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](/arc/image-annotator): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](/arc/qr-code): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.
- [Barcode](/arc/barcode): Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

## Source

- `src/AwA.Arc.Extras/Media/ImageCompare.cs`
- NuGet package: `AwAUI.Arc`
