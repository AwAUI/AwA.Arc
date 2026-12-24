---
title: "Data Matrix"
summary: "ISO/IEC 16022 Data Matrix (ECC 200) 2D barcode generator with retained vector DrawingSurface rendering, quiet zone, captions, SVG export, and PNG export."
---

<Demo name="ECC 200 Data Matrix" />

## When to use

`DataMatrix` encodes and renders ISO/IEC 16022 ECC 200 2D matrix symbols using AwAUI's retained vector `DrawingSurface`. With built-in Reed–Solomon error correction and a compact L-shaped finder pattern, it stays reliably readable even at small physical sizes and prints cleanly via zero-dependency SVG and PNG export.

- **Electronics, PCB, and component traceability labels**: encode serial numbers and lot codes (`LOT-2026-12-A09`) in a compact square footprint that fits small hardware tags.
- **Pharmaceutical serialization and medical UDI tags**: produce standards-compliant ECC 200 symbols with a configurable quiet zone (`QuietZoneModules`) and optional human-readable `Caption`.
- **Logistics, parcel sorting, and postal marks**: render high-contrast scannable symbols on dark or light UI surfaces using `QrColorScheme.Scannable` or theme-matched `Adaptive` palettes.
- **Document and label export pipelines**: call `ToSvg()` or `ToPng()` directly from pure .NET with no native image library dependencies.

## When not to use

- **Consumer-facing mobile camera links with center logos or rounded dots**: use [QR code](/arc/qr-code), which supports `ModuleShape`, `FinderShape`, `CenterContent` excavation, and structured `QrPayload` builders.
- **1D retail or warehouse picket-fence barcodes (EAN-13, UPC-A, Code 128)**: use [Barcode](/arc/barcode).
- **Capturing physical scanner bursts or validating scanned payloads**: use [Barcode scanner input](/arc/barcode-scanner-input).

## Usage

Install `AwAUI.Arc.QrCode` and register Arc theme tokens and controls once during application startup:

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
    <DataMatrix Value="LOT-2026-12-A09"
                Size="136"
                QuietZoneModules="2"
                Caption="LOT-2026-12-A09"
                AccessibleLabel="Lot number Data Matrix LOT-2026-12-A09" />

    <DataMatrix Value="https://awaui.com/arc"
                Size="136"
                ColorScheme="QrColorScheme.Adaptive"
                Caption="Adaptive theme"
                CaptionAlignment="BarcodeTextAlignment.Center" />
</div>
```

### Programmatic C# and export

Call `EncodeCurrent()` to inspect the generated `DataMatrixSymbol`, or export directly via `ToSvg()` and `ToPng()`:

```csharp
using AwA.Arc.QrCode;

var matrix = new DataMatrix
{
    Value = "LOT-2026-12-A09",
    Size = 160f,
    QuietZoneModules = 2,
    Caption = "LOT-2026-12-A09",
};

var encoded = matrix.EncodeCurrent();
string? svg = matrix.ToSvg();
byte[]? png = matrix.ToPng();
```

### Anatomy and variants

- **Square matrix stage**: a retained `DrawingSurface` sized by `Size` (clamped `64–640` logical px) with `QuietZoneModules` (`0–16`, default `2`) border modules around the L-shaped solid/clocking finder edges.
- **Framing (`Variant`)**: `Bordered` (default) wraps the symbol in a rounded Arc card (`bg-surface`, `border-border`, `shadow-resting`); `Borderless` renders only the symbol and optional caption.
- **Color scheme (`ColorScheme`)**: `Scannable` (default) fixes dark `#0F172A` modules on a `#FFFFFF` surface in both light and dark themes; `Adaptive` follows active theme `Foreground` and `Surface` tokens, or custom `ForegroundColor` / `BackgroundColor`.
- **Caption**: renders `Caption` in monospace beneath the symbol, controlled by `CaptionAlignment` (`Left`, `Center`, `Right`) and `CaptionScale` (`0.6–2.0`).

### Lifecycle states

When `Value` cannot be encoded or `Status` is set to `Loading`, `Expired`, `Scanned`, or `Error`, `DataMatrix` renders a full-stage overlay scrim with an optional **Retry** action when `OnRefresh` is assigned.

### Composition and shell properties

`DataMatrix` merges `Class` onto the root container with `TailwindMerge.Cn` and forwards unmatched attributes through `Rest`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`DataMatrix` draws static crisp vector modules without continuous timers. Symbol updates repaint immediately when `Value`, `Size`, `QuietZoneModules`, or theme tokens change, independent of `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **ARIA attributes**: `AccessibleLabel` populates `aria-label` on the root element so assistive technologies describe the encoded lot, serial, or asset identifier rather than treating the canvas as unlabeled.
- **Focusable retry trigger**: in `Active` mode the control stays out of the tab order; when `Status` displays an error/expired overlay with `OnRefresh`, the **Retry** `<button type="button">` accepts keyboard focus and activates with `Enter` or `Space`.

## Responsive and performance notes

- **Pixel-aligned vector drawing**: encoded `DataMatrixSymbol` matrices and paint signatures are cached across builds, and `Size` is clamped to `64–640` px to guarantee minimum module contrast and scanner readability.
- **Pure-.NET export**: `ToSvg()` and `ToPng()` run offline with zero native dependencies.

## API reference

Public properties and callbacks on `DataMatrix`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | Accessible label exposed via `aria-label` on the root element. |
| `BackgroundColor` | `Color?` | `null` | Custom background color behind the symbol modules, overriding `ColorScheme`. |
| `Caption` | `string?` | `null` | Optional human-readable label rendered beneath the symbol. |
| `CaptionAlignment` | `BarcodeTextAlignment` | `BarcodeTextAlignment.Center` | Horizontal alignment of `Caption` beneath the symbol. |
| `CaptionScale` | `float` | `1` | Font scale multiplier for `Caption` (clamped `0.6–2.0`). |
| `ColorScheme` | `QrColorScheme` | `QrColorScheme.Scannable` | High-contrast `Scannable` (`#0F172A` on white) or theme-reactive `Adaptive` palette. |
| `ErrorMessage` | `string?` | `null` | Custom error text shown inside the overlay when `Status` is `Error` or encoding fails. |
| `ForegroundColor` | `Color?` | `null` | Custom foreground module color, overriding `ColorScheme`. |
| `QuietZoneModules` | `int` | `2` | Quiet zone border thickness measured in modules (clamped `0–16`). |
| `Size` | `float` | `160` | Square symbol dimension in device-independent units (clamped `64–640`). |
| `Status` | `QrCodeStatus` | `QrCodeStatus.Active` | Lifecycle status controlling normal symbol rendering vs status overlay. |
| `Value` | `string?` | `null` | Text payload encoded into the ECC 200 Data Matrix symbol. |
| `Variant` | `QrCodeVariant` | `QrCodeVariant.Bordered` | Container framing style (`Bordered` card or `Borderless`). |
| `OnRefresh` | `Action?` | `null` | Callback invoked when clicking **Retry** inside an error or expired overlay. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

Public methods on `DataMatrix`:

| Method | Return | Description |
| --- | --- | --- |
| `EncodeCurrent()` | `DataMatrixEncodeResult` | Encodes `Value` into an ECC 200 `DataMatrixSymbol` or returns an error result. |
| `ToSvg(DataMatrixSvgOptions? options = null)` | `string?` | Exports the rendered symbol as an SVG document string, or `null` when empty/invalid. |
| `ToPng(DataMatrixPngOptions? options = null)` | `byte[]?` | Exports the rendered symbol as pure-.NET PNG bytes, or `null` when empty/invalid. |

## Supporting types

### `BarcodeTextAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Left` | `0` | Aligns the caption text to the left edge of the symbol. |
| `Center` | `1` | Centers the caption text beneath the symbol (default). |
| `Right` | `2` | Aligns the caption text to the right edge of the symbol. |

### `QrCodeStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Active` | `0` | Displays the scannable Data Matrix symbol with no overlay. |
| `Loading` | `1` | Displays a loading overlay while data is being prepared. |
| `Expired` | `2` | Displays an expiration overlay with an optional refresh button. |
| `Scanned` | `3` | Displays a confirmation overlay indicating the symbol was scanned. |
| `Error` | `4` | Displays encoding or validation error feedback with an optional retry button. |

### `QrCodeVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bordered` | `0` | Wraps the symbol in a padded Arc card with border and resting shadow. |
| `Borderless` | `1` | Renders only the symbol surface and optional caption without outer card chrome. |

### `QrColorScheme` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Scannable` | `0` | High-contrast dark modules on a white surface in both light and dark themes. |
| `Adaptive` | `1` | Follows active theme `Foreground` and `Surface` tokens. |

## Related

- [QR code](/arc/qr-code): ISO/IEC 18004 QR code renderer with custom shapes, center icons, and structured payload builders.
- [Barcode](/arc/barcode): 1D linear barcode renderer supporting Code 128, Code 39, EAN-13/8, UPC-A, ITF, and Codabar.
- [Barcode scanner input](/arc/barcode-scanner-input): HID wedge scanner input with symbology validation and scan history.
- [Image annotator](/arc/image-annotator): Document and image annotation workspace with OCR synchronization.

## Source

- `src/AwA.Arc.QrCode/DataMatrix.cs`
- NuGet package: `AwAUI.Arc.QrCode`
