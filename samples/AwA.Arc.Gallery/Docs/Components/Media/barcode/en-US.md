---
title: "Barcode"
summary: "Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with vector DrawingSurface output, SVG export, and PNG export."
---

<Demo name="Linear barcode symbologies" />

## When to use

`Barcode` encodes and renders scannable 1D linear barcodes on AwAUI's retained vector `DrawingSurface` with zero native or third-party codec dependencies. It supports automatic Code 128 B/C switching, check-digit generation and validation for retail symbologies, optional human-readable text, lifecycle status overlays, and pure-.NET SVG and PNG export.

- **Warehouse, receiving, and shipping labels**: print or preview SKU, pallet, and tracking barcodes in `Code128` or `Itf` and export crisp vector SVGs or bitmaps directly from .NET.
- **Retail POS and inventory lookup screens**: render `Ean13`, `Ean8`, or `UpcA` product codes with automatic check-digit calculation when the trailing digit is omitted.
- **Healthcare, library, and specimen tags**: generate `Codabar` or `Code39` identifiers alongside aligned human-readable serial text.
- **Ticket and pass issuance**: pair `Status` (`Loading`, `Expired`, `Scanned`, `Error`) with `OnRefresh` when a barcode token is fetched or refreshed asynchronously.

## When not to use

- **High-capacity URLs, Wi-Fi payloads, or 2FA secrets**: use [QR code](/arc/qr-code), which stores multi-kilobyte UTF-8 payloads in a 2D ISO/IEC 18004 matrix with error correction.
- **Compact square 2D part markings for electronics or pharmaceuticals**: use [Data Matrix](/arc/data-matrix) for ISO/IEC 16022 ECC 200 symbols in tight label footprints.
- **Capturing physical scanner input or keyboard wedge bursts**: use [Barcode scanner input](/arc/barcode-scanner-input) to ingest, validate, and deduplicate scans.
- **Copyable serial strings on the same device**: use [Copy button](/arc/copy-button) when the user will paste the code rather than scan it optically.

## Usage

Install `AwAUI.Arc.QrCode` and register Arc theme tokens and QR/barcode controls once during application startup:

```bash
dotnet add package AwAUI.Arc.QrCode
```

```csharp
ArcTheme.Register();
AwA.Arc.QrCode.ArcQrCodeControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Barcode
@using AwA.Arc.QrCode

<div class="flex flex-wrap items-center gap-6">
    <Barcode Value="AWA-ARC-2026"
             Symbology="BarcodeSymbology.Code128"
             Width="240"
             Height="82"
             AccessibleLabel="Shipment barcode AWA-ARC-2026" />

    <Barcode Value="400638133393"
             Symbology="BarcodeSymbology.Ean13"
             Width="220"
             Height="82"
             TextAlignment="BarcodeTextAlignment.Center" />
</div>
```

### Programmatic C# and export

Call `EncodeCurrent()` to inspect encoding diagnostics, `ToSvg()` for resolution-independent vector output, or `ToPng()` for pure-.NET PNG bytes suitable for thermal printers, PDFs, or file downloads:

```csharp
using AwA.Arc.Barcode;
using AwA.Arc.QrCode;

var barcode = new Barcode
{
    Value = "AWA-ARC-2026",
    Symbology = BarcodeSymbology.Code128,
    Width = 260f,
    Height = 84f,
    ShowText = true,
    TextAlignment = BarcodeTextAlignment.Center,
    TextScale = 1.0f,
};

BarcodeEncodeResult result = barcode.EncodeCurrent();
string? svg = barcode.ToSvg();
byte[]? png = barcode.ToPng();
```

### Anatomy and variants

- **Retained bar stage**: a `DrawingSurface` clamped to `96–960` logical px wide and `32–360` logical px tall, padded on both sides by `QuietZoneModules` (`0–64`, default `10`) so optical scanners detect leading and trailing quiet zones reliably.
- **Human-readable text**: rendered beneath the bars when `ShowText` is `true` and `Status` is `Active`. Set `Text` to override the formatted `DisplayText`, `TextAlignment` (`Left`, `Center`, `Right`) to align it, and `TextScale` (`0.6–2.0`) to tune legibility.
- **Framing (`Variant`)**: `Bordered` (default) wraps the stage in a rounded Arc card (`bg-surface`, `border-border`, `shadow-resting`); `Borderless` renders only the bars and optional caption.
- **Palette (`ColorScheme`)**: `Scannable` (default) locks dark `#0F172A` bars on a `#FFFFFF` background across both light and dark themes so physical scanners never fail due to inverted contrast; `Adaptive` follows active theme `Foreground` and `Surface` tokens (or custom `ForegroundColor` / `BackgroundColor`).

### Lifecycle states

When `Value` fails symbology validation (for example, non-numeric input for `Ean13` or an invalid check digit), `Barcode` automatically enters `QrCodeStatus.Error` and displays `encoded.ErrorMessage` unless overridden by `ErrorMessage`. Setting `Status` to `Loading`, `Scanned`, `Expired`, or `Error` renders a high-contrast scrim overlay over the bars, with a **Retry** button whenever `OnRefresh` is supplied.

### Composition and shell properties

`Barcode` supports AwAUI composition attributes: `Class` merges Tailwind/Arc utility classes onto the root container via `TailwindMerge.Cn`, and `Rest` forwards unmatched attributes to the root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`Barcode` paints crisp static bar geometry without continuous frame loops. Bar widths and quiet zones recalculate and repaint immediately when `Value`, `Symbology`, dimensions, or theme tokens change, regardless of `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **Descriptive labeling**: `Barcode` sets `aria-label` on the root element from `AccessibleLabel`, falling back to `"{Symbology} barcode {labelText}"` so screen readers announce the code meaning instead of an unnamed graphic.
- **Focusable retry action**: in the `Active` state the barcode surface is non-interactive and stays out of the tab order; when `Status` displays an error/expired overlay with `OnRefresh`, the **Retry** button is a native focusable `<button type="button">` activated with `Enter` or `Space`.

## Responsive and performance notes

- **Zero per-frame overhead**: encoded module arrays and paint signatures are cached across builds, and `PaintBarcode` coalesces adjacent dark modules into spans drawn via `DrawingContext.FillRects` using a `[ThreadStatic]` scratch buffer.
- **Clamped bounds**: `Width` is clamped to `96–960` px and `Height` to `32–360` px to preserve minimum bar thickness and optical scannability.

## API reference

Public properties and callbacks on `Barcode`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | Accessible label announced to assistive technology; defaults to `"{Symbology} barcode {labelText}"`. |
| `BackgroundColor` | `Color?` | `null` | Custom background fill behind the bars, overriding `ColorScheme`. |
| `ColorScheme` | `QrColorScheme` | `QrColorScheme.Scannable` | Selects high-contrast `Scannable` (`#0F172A` on white) or theme-reactive `Adaptive` colors. |
| `ErrorMessage` | `string?` | `null` | Custom message shown inside the error overlay when `Status` is `Error` or encoding fails. |
| `ForegroundColor` | `Color?` | `null` | Custom bar color, overriding `ColorScheme`. |
| `Height` | `float` | `84` | Surface height in device-independent units (clamped `32–360`). |
| `QuietZoneModules` | `int` | `10` | Leading and trailing quiet-zone padding in module widths (clamped `0–64`). |
| `ShowText` | `bool` | `true` | Displays human-readable text beneath the bars when active. |
| `Status` | `QrCodeStatus` | `QrCodeStatus.Active` | Lifecycle state controlling whether the barcode or a status overlay is displayed. |
| `Symbology` | `BarcodeSymbology` | `BarcodeSymbology.Code128` | Linear symbology used to encode `Value`. |
| `Text` | `string?` | `null` | Optional text override beneath the bars; defaults to `BarcodeData.DisplayText`. |
| `TextAlignment` | `BarcodeTextAlignment` | `BarcodeTextAlignment.Center` | Horizontal alignment of human-readable text beneath the bars. |
| `TextScale` | `float` | `1` | Font scale multiplier for human-readable text (clamped `0.6–2.0`). |
| `Value` | `string?` | `null` | Payload encoded into bars (auto-computes check digits for EAN/UPC when omitted). |
| `Variant` | `QrCodeVariant` | `QrCodeVariant.Bordered` | Framing style (`Bordered` card container or `Borderless` bare symbol). |
| `Width` | `float` | `260` | Surface width in device-independent units (clamped `96–960`). |
| `OnRefresh` | `Action?` | `null` | Callback invoked when the user clicks the **Retry** button on an error/expired overlay. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

Public methods on `Barcode`:

| Method | Return | Description |
| --- | --- | --- |
| `EncodeCurrent()` | `BarcodeEncodeResult` | Encodes `Value` with `Symbology` and returns the bar data or validation error. |
| `ToSvg(BarcodeSvgOptions? options = null)` | `string?` | Exports the rendered barcode as an SVG string, or `null` when empty or invalid. |
| `ToPng(BarcodePngOptions? options = null)` | `byte[]?` | Exports the rendered barcode as pure-.NET PNG bytes, or `null` when empty or invalid. |

## Supporting types

### `BarcodeSymbology` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Code128` | `0` | Code 128 automatic switching between Code Set B and Code Set C (ISO/IEC 15417). |
| `Code128B` | `1` | Code 128 Code Set B (ASCII 32–127). |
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
| `Left` | `0` | Aligns the human-readable text to the left edge of the barcode surface. |
| `Center` | `1` | Centers the human-readable text beneath the barcode surface (default). |
| `Right` | `2` | Aligns the human-readable text to the right edge of the barcode surface. |

### `QrCodeStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Active` | `0` | Renders the scannable barcode with no overlay. |
| `Loading` | `1` | Displays a loading overlay while the barcode payload is being fetched. |
| `Expired` | `2` | Indicates the code has expired and offers an optional refresh trigger. |
| `Scanned` | `3` | Displays a confirmation overlay indicating the code has been scanned. |
| `Error` | `4` | Displays validation or encoding failure feedback with an optional retry button. |

### `QrCodeVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bordered` | `0` | Wraps the barcode in a padded Arc surface card with border and resting shadow. |
| `Borderless` | `1` | Renders only the barcode surface and optional text with no outer card chrome. |

### `QrColorScheme` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Scannable` | `0` | High-contrast dark bars on a white surface in both light and dark themes. |
| `Adaptive` | `1` | Follows active theme `Foreground` and `Surface` tokens. |

## Related

- [Barcode scanner input](/arc/barcode-scanner-input): HID wedge burst scanner input with prefix/suffix stripping, validation, duplicate cooldown, camera hook, and scan history.
- [QR code](/arc/qr-code): Zero-dependency ISO/IEC 18004 QR Code (Versions 1–40) with custom shapes, center icon excavation, and SVG/PNG export.
- [Data Matrix](/arc/data-matrix): Compact ISO/IEC 16022 ECC 200 2D barcode generator for small labels and part marking.
- [Copy button](/arc/copy-button): One-click clipboard copy trigger for same-device tokens and IDs.

## Source

- `src/AwA.Arc.QrCode/Barcode.cs`
- NuGet package: `AwAUI.Arc.QrCode`
