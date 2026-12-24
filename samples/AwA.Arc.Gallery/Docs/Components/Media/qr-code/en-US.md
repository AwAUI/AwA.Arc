---
title: "QR code"
summary: "Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export."
---

<Demo name="Playground" />

## When to use

`QrCode` — Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.

- Use when you need zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.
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

## Examples

### Interactive Payload Builder, Center Icon & SVG Export

Switch between URL, Wi-Fi, TOTP 2FA, vCard, and Geo payloads, toggle a branded center icon (ECC High), and generate pure SVG markup.

<Demo name="Interactive Payload Builder, Center Icon & SVG Export" />

### Shapes, custom finder tint & lifecycle status overlays

Brand corner finder patterns with FinderColor or display Expired / Scanned overlays during sign-in flows.

<Demo name="Shapes, custom finder tint & lifecycle status overlays" />

## Anatomy and states

`QrCode` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Generates and renders a scannable ISO/IEC 18004 QR Code using AwAUI's retained vector DrawingSurface, supporting Square/Rounded/Dots modules, custom finder eye geometry, centered logo excavation, lifecycle status overlays (Loading/Expired/Scanned/Error), and vector SVG export.

## API reference

Public properties and callbacks on `QrCode`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | Text used for the accessible label. |
| `BackgroundColor` | `Color?` | `null` | Controls the background color setting. |
| `BoostErrorCorrection` | `bool` | `true` | Controls the boost error correction behavior or state. |
| `Caption` | `string?` | `null` | Optional human-readable caption rendered beneath the QR code. |
| `CaptionAlignment` | `BarcodeTextAlignment` | `BarcodeTextAlignment.Center` | Horizontal alignment of Caption. |
| `CaptionScale` | `float` | `1` | Font scale multiplier for Caption (clamped 0.6..2.0). |
| `ColorScheme` | `QrColorScheme` | `QrColorScheme.Scannable` | Selects the color scheme mode or option. |
| `ErrorCorrectionLevel` | `QrErrorCorrectionLevel` | `Medium` | ISO/IEC 18004 ECC level (Low, Medium, Quartile, High). |
| `FinderColor` | `Color?` | `null` | Controls the finder color setting. |
| `FinderShape` | `QrFinderShape` | `QrFinderShape.Auto` | Selects the finder shape mode or option. |
| `ForegroundColor` | `Color?` | `null` | Controls the foreground color setting. |
| `IconScale` | `double` | `0.22` | Controls the icon scale setting. |
| `MaxVersion` | `int` | `40` | Controls the max version setting. |
| `MinVersion` | `int` | `1` | Controls the min version setting. |
| `ModuleShape` | `QrModuleShape` | `QrModuleShape.Square` | Selects the module shape mode or option. |
| `QuietZoneModules` | `int` | `4` | Controls the quiet zone modules setting. |
| `Size` | `float` | `180` | Selects the component size and spacing scale. |
| `Status` | `QrCodeStatus` | `QrCodeStatus.Active` | Selects the status mode or option. |
| `Value` | `string?` | `null` | Text, URI, or structured QrPayload string to encode. |
| `Variant` | `QrCodeVariant` | `QrCodeVariant.Bordered` | Selects the visual or behavioral variant exposed by the component. |
| `CenterContent` | `Node?` | `null` | Content slot for center content. |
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

### `QrErrorCorrectionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Low` | `0` | Recovers approximately 7% of codewords. |
| `Medium` | `1` | Recovers approximately 15% of codewords (default). |
| `Quartile` | `2` | Recovers approximately 25% of codewords. |
| `High` | `3` | Recovers approximately 30% of codewords; recommended with centered icons. |

### `QrFinderShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` |  |
| `Square` | `1` |  |
| `Rounded` | `2` |  |
| `Circle` | `3` |  |

### `QrModuleShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Square` | `0` |  |
| `Rounded` | `1` |  |
| `Dots` | `2` |  |

## Related

- [Carousel](/arc/carousel): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](/arc/image-compare): Interactive draggable before/after split comparison frame.
- [Page viewer](/arc/page-viewer): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](/arc/image-annotator): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [Barcode](/arc/barcode): Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

## Source

- `src/AwA.Arc.QrCode/QrCode.cs`
- NuGet package: `AwAUI.Arc.QrCode`
