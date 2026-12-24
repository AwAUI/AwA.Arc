---
title: "Data Matrix"
summary: "ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode generator with vector DrawingSurface rendering, quiet zone, SVG and PNG export."
---

<Demo name="ECC 200 Data Matrix" />

## When to use

`DataMatrix` — ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode generator with vector DrawingSurface rendering, quiet zone, SVG and PNG export.

- Use when you need ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode generator with vector DrawingSurface rendering, quiet zone, SVG and PNG export.
- **Asset inspection and comparison**: browse slide decks, multi-page documents, before/after renders, or annotated scans.
- **Codes and scanning workflows**: render crisp QR codes, linear barcodes, Data Matrix symbols, or capture HID scanner bursts.
- **Visual surfaces and branding**: layer subtle linear-light mesh gradients behind hero headers and showcase cards.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.QrCode` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.QrCode
```

```csharp
ArcTheme.Register();
AwA.Arc.QrCode.ArcQrCodeControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`DataMatrix` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode generator with vector DrawingSurface rendering, quiet zone, SVG and PNG export.
- **Performance**: Generates and renders a scannable ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode using AwAUI's retained vector DrawingSurface, supporting sizing, quiet zone, optional caption, error state overlays, SVG export, and pure-.NET zero-dependency PNG export.

## API reference

Public properties and callbacks on `DataMatrix`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | Text used for the accessible label. |
| `BackgroundColor` | `Color?` | `null` | Controls the background color setting. |
| `Caption` | `string?` | `null` | Optional human-readable label beneath the symbol. |
| `CaptionAlignment` | `BarcodeTextAlignment` | `BarcodeTextAlignment.Center` | Selects the caption alignment mode or option. |
| `CaptionScale` | `float` | `1` | Controls the caption scale setting. |
| `ColorScheme` | `QrColorScheme` | `Scannable` | High-contrast Scannable or theme-reactive Adaptive palette. |
| `ErrorMessage` | `string?` | `null` | Text value controlling the component's error message content. |
| `ForegroundColor` | `Color?` | `null` | Controls the foreground color setting. |
| `QuietZoneModules` | `int` | `2` | Quiet zone border thickness measured in modules. |
| `Size` | `float` | `160` | Square symbol dimension in logical pixels. |
| `Status` | `QrCodeStatus` | `QrCodeStatus.Active` | Selects the status mode or option. |
| `Value` | `string?` | `null` | Text payload encoded into the ECC 200 symbol. |
| `Variant` | `QrCodeVariant` | `QrCodeVariant.Bordered` | Selects the visual or behavioral variant exposed by the component. |
| `OnRefresh` | `Action?` | `null` | Invoked when the refresh event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BarcodeTextAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Left` | `0` |  |
| `Center` | `1` |  |
| `Right` | `2` |  |

### `QrCodeStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Active` | `0` |  |
| `Loading` | `1` |  |
| `Expired` | `2` |  |
| `Scanned` | `3` |  |
| `Error` | `4` |  |

### `QrCodeVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bordered` | `0` |  |
| `Borderless` | `1` |  |

### `QrColorScheme` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Scannable` | `0` | High-contrast dark modules on a white surface in both light and dark themes. |
| `Adaptive` | `1` | Follows active theme Foreground and Surface tokens. |

## Related

- [Carousel](/arc/carousel): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](/arc/image-compare): Interactive draggable before/after split comparison frame.
- [Page viewer](/arc/page-viewer): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](/arc/image-annotator): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](/arc/qr-code): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.

## Source

- `src/AwA.Arc.QrCode/DataMatrix.cs`
- NuGet package: `AwAUI.Arc.QrCode`
