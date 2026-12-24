---
title: "Barcode"
summary: "Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export."
---

<Demo name="Linear barcode symbologies" />

## When to use

`Barcode` — Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

- Use when you need zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.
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

`Barcode` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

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

- **Performance**: Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.
- **Performance**: Renders a scannable 1D linear barcode (Code 128 Auto/B/C, Code 39, EAN-13, EAN-8, UPC-A, ITF, Codabar) using AwAUI's retained vector DrawingSurface, with configurable human-readable text, font scaling, alignment, error state overlay, SVG export, and pure-.NET zero-dependency PNG export.

## API reference

Public properties and callbacks on `Barcode`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | Text used for the accessible label. |
| `BackgroundColor` | `Color?` | `null` | Controls the background color setting. |
| `ColorScheme` | `QrColorScheme` | `QrColorScheme.Scannable` | Selects the color scheme mode or option. |
| `ErrorMessage` | `string?` | `null` | Text value controlling the component's error message content. |
| `ForegroundColor` | `Color?` | `null` | Controls the foreground color setting. |
| `Height` | `float` | `84` | Height of the component or drawing surface, in device-independent units. |
| `QuietZoneModules` | `int` | `10` | Controls the quiet zone modules setting. |
| `ShowText` | `bool` | `true` | Displays human-readable text beneath the bars. |
| `Status` | `QrCodeStatus` | `QrCodeStatus.Active` | Selects the status mode or option. |
| `Symbology` | `BarcodeSymbology` | `Code128` | Code128, Code128B, Code128C, Code39, Ean13, Ean8, UpcA, Itf, or Codabar. |
| `Text` | `string?` | `null` | Optional text override beneath the bars. Defaults to DisplayText. |
| `TextAlignment` | `BarcodeTextAlignment` | `BarcodeTextAlignment.Center` | Horizontal alignment of human-readable text beneath the bars. |
| `TextScale` | `float` | `1` | Font scale multiplier for the human-readable text (clamped 0.6..2.0). |
| `Value` | `string?` | `null` | Payload encoded into bars (auto-computes check digits for EAN/UPC when omitted). |
| `Variant` | `QrCodeVariant` | `QrCodeVariant.Bordered` | Selects the visual or behavioral variant exposed by the component. |
| `Width` | `float` | `260` | Width of the component or drawing surface, in device-independent units. |
| `OnRefresh` | `Action?` | `null` | Invoked when the refresh event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BarcodeSymbology` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Code128` | `0` | Code 128 automatic switching between Code Set B and Code Set C (ISO/IEC 15417). |
| `Code128B` | `1` | Code 128 Code Set B (ASCII 32..127). |
| `Code128C` | `2` | Code 128 Code Set C (even-length numeric digit pairs). |
| `Code39` | `3` | Code 39 alphanumeric (ISO/IEC 16388). |
| `Ean13` | `4` | EAN-13 retail barcode (12 digits auto-check or 13 digits validated). |
| `Ean8` | `5` | EAN-8 compact retail barcode (7 digits auto-check or 8 digits validated). |
| `UpcA` | `6` | UPC-A North American retail barcode (11 digits auto-check or 12 digits validated). |
| `Itf` | `7` | Interleaved 2 of 5 (even-length numeric digits, ISO/IEC 16390). |
| `Codabar` | `8` | Codabar (digits and `- $ : / . +`, optional A–D start/stop delimiters). |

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

- `src/AwA.Arc.QrCode/Barcode.cs`
- NuGet package: `AwAUI.Arc.QrCode`
