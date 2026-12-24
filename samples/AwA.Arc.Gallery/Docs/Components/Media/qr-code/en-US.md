---
title: "QR code"
summary: "Zero-dependency ISO/IEC 18004 QR Code (Versions 1–40) renderer with custom module/finder shapes, center logo excavation, status overlays, payload builders, and SVG/PNG export."
---

<Demo name="Playground" />

## When to use

`QrCode` encodes and renders scannable ISO/IEC 18004 Model 2 QR codes (Versions 1–40) on AwAUI's retained vector `DrawingSurface` with zero external or native dependencies. It automatically picks optimal Numeric, Alphanumeric, or UTF-8 Byte segments, boosts error correction when capacity permits, supports styled module and finder geometry, safely excavates space for centered logos, and exports vector SVG or pure-.NET PNG bytes.

- **Sign-in handoff and device pairing**: display session login tokens paired with `Status` (`Loading`, `Expired`, `Scanned`, `Error`) and `OnRefresh` so users can refresh expired codes in place.
- **Two-factor authentication (`otpauth://`) and Wi-Fi onboarding**: generate structured `QrPayload.Totp` or `QrPayload.WiFi` URIs using the built-in `AwA.Arc.Qr` helpers.
- **Branded tickets, badges, and share sheets**: customize `ModuleShape` (`Square`, `Rounded`, `Dots`), `FinderShape`, `FinderColor`, and `CenterContent` while keeping `BoostErrorCorrection="true"` so codes remain scannable.
- **Offline export pipelines**: call `ToSvg()` or `ToPng()` directly on the component or via `QrMatrix` with zero native codec dependencies.

## When not to use

- **Copyable secrets or commands on the same device**: use [Copy button](/arc/copy-button) or [Code block](/arc/code-block) when the user will paste the text locally instead of scanning with a camera.
- **1D retail or shipping barcodes (Code 128, EAN-13, UPC-A)**: use [Barcode](/arc/barcode).
- **Ultra-compact square 2D labels for PCBs or pharmaceuticals**: use [Data Matrix](/arc/data-matrix).
- **Links clicked directly inside the app**: use [Button](/arc/button) rather than forcing a secondary device scan.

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
@using AwA.Arc.Qr
@using AwA.Arc.QrCode

<QrCode Value="https://awaui.com/docs"
        Size="188"
        ModuleShape="QrModuleShape.Rounded"
        FinderShape="QrFinderShape.Rounded"
        AccessibleLabel="AwAUI documentation QR code" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Qr;
using AwA.Arc.QrCode;

var qr = new QrCode
{
    Value = "https://awaui.com/docs",
    Size = 188f,
    ModuleShape = QrModuleShape.Rounded,
    FinderShape = QrFinderShape.Rounded,
    ErrorCorrectionLevel = QrErrorCorrectionLevel.Medium,
    AccessibleLabel = "AwAUI documentation QR code",
};

string? svg = qr.ToSvg();
byte[]? png = qr.ToPng();
```

## Examples

### Interactive Payload Builder, Center Icon & SVG Export

Use `QrPayload` (`WiFi`, `Totp`, `MailTo`, `Phone`, `Sms`, `Geo`, `VCard`) from `AwA.Arc.Qr` to construct valid structured payloads, overlay a centered icon via `CenterContent`, and export crisp SVG markup with `ToSvg()`.

<Demo name="Interactive Payload Builder, Center Icon & SVG Export" />

```csharp
using AwA.Arc.Qr;

string wifi = QrPayload.WiFi("AwA-Studio", "arc-design-2026");
QrMatrix matrix = QrEncoder.Encode(wifi, QrErrorCorrectionLevel.High);
string svg = matrix.ToSvg(new QrSvgOptions { ModuleShape = QrModuleShape.Rounded });
```

### Shapes, custom finder tint & lifecycle status overlays

Customize data modules (`Square`, `Rounded`, `Dots`), highlight the three 7×7 corner eyes independently with `FinderShape` and `FinderColor`, or drive sign-in lifecycles with `Status` and `OnRefresh`.

<Demo name="Shapes, custom finder tint & lifecycle status overlays" />

### Anatomy and variants

- **Framing (`Variant`)**: `Bordered` (default) wraps the QR code in a rounded Arc card (`rounded-panel`, `border-border`, `bg-surface`, `p-3`, `shadow-resting`); `Borderless` omits the outer card chrome.
- **Color scheme (`ColorScheme`)**: `Scannable` (default) locks `#0F172A` dark modules on `#FFFFFF` across both light and dark themes so phone cameras read reliably; `Adaptive` follows active theme `Foreground` and `Surface` tokens, or custom `ForegroundColor` / `BackgroundColor` / `FinderColor`.
- **Center icon excavation (`CenterContent` & `IconScale`)**: when `CenterContent` is provided and `BoostErrorCorrection` is `true` (default), `QrCode` automatically upgrades the error-correction floor to `QrErrorCorrectionLevel.High` (`~30%` recovery) and excavates whole modules behind the centered badge (`IconScale` clamped to `0.10–0.30`, default `0.22`) without touching finder, timing, or format patterns.
- **Lifecycle states (`Status`)**: `Active` renders the clean code; `Loading`, `Scanned`, `Expired`, and `Error` render a scrim overlay (`bg-surface/92`). `Expired` and `Error` include a **Refresh** / **Retry** button whenever `OnRefresh` is supplied, and exceeding `MaxVersion` automatically transitions an active code to `Error`.

### Composition and shell properties

`QrCode` merges `Class` onto the root element via `TailwindMerge.Cn` and forwards unmatched attributes through `Rest`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`QrCode` paints static vector geometry onto a retained `DrawingSurface` without continuous animation loops. Module geometry, finder styles, and status overlays update immediately when props or theme tokens change under all `ArcThemeManager.MotionLevel` settings.

## Accessibility and keyboard

- **Privacy-conscious labeling**: `QrCode` never automatically dumps `Value` into `aria-label` so 2FA secrets (`otpauth://`) or login tokens are not spoken aloud by screen readers. Always set `AccessibleLabel` to describe the destination or purpose.
- **Keyboard refresh**: in `Active` mode the symbol takes no tab focus; when `Expired` or `Error` displays the **Refresh** / **Retry** `<button type="button">`, it joins the tab order and activates on `Enter` or `Space`.

## Responsive and performance notes

- **Cached matrix & zero-seam pixels**: encoded `QrMatrix` instances and paint signatures are cached across builds; `Square` modules render with slight sub-pixel overlap (`+0.25`) to prevent hairline gaps on fractional DPI scales.
- **Clamped bounds**: `Size` is clamped between `64` and `640` logical pixels and `QuietZoneModules` between `0` and `8`.

## API reference

Public properties and callbacks on `QrCode`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | Accessible description exposed via `aria-label` (never auto-exposes raw `Value`). |
| `BackgroundColor` | `Color?` | `null` | Custom background color behind modules and center badge, overriding `ColorScheme`. |
| `BoostErrorCorrection` | `bool` | `true` | Upgrades ECC when capacity permits and enforces `High` ECC when `CenterContent` is set. |
| `Caption` | `string?` | `null` | Optional monospace caption rendered beneath the QR code. |
| `CaptionAlignment` | `BarcodeTextAlignment` | `BarcodeTextAlignment.Center` | Horizontal alignment of `Caption`. |
| `CaptionScale` | `float` | `1` | Font scale multiplier for `Caption` (clamped `0.6–2.0`). |
| `ColorScheme` | `QrColorScheme` | `QrColorScheme.Scannable` | High-contrast `Scannable` (`#0F172A` on white) or theme-reactive `Adaptive` palette. |
| `ErrorCorrectionLevel` | `QrErrorCorrectionLevel` | `QrErrorCorrectionLevel.Medium` | ISO/IEC 18004 error correction level (`Low`, `Medium`, `Quartile`, `High`). |
| `FinderColor` | `Color?` | `null` | Custom color applied specifically to the three 7×7 corner finder patterns. |
| `FinderShape` | `QrFinderShape` | `QrFinderShape.Auto` | Geometry of the three corner finder eyes (`Auto`, `Square`, `Rounded`, `Circle`). |
| `ForegroundColor` | `Color?` | `null` | Custom foreground color for data modules (and finders unless `FinderColor` is set). |
| `IconScale` | `double` | `0.22` | Relative size of the centered `CenterContent` badge (clamped `0.10–0.30`). |
| `MaxVersion` | `int` | `40` | Maximum ISO/IEC 18004 QR version allowed (`1–40`). |
| `MinVersion` | `int` | `1` | Minimum ISO/IEC 18004 QR version forced (`1–40`). |
| `ModuleShape` | `QrModuleShape` | `QrModuleShape.Square` | Visual shape of data modules (`Square`, `Rounded`, `Dots`). |
| `QuietZoneModules` | `int` | `4` | Quiet zone padding around the matrix in module units (clamped `0–8`). |
| `Size` | `float` | `180` | Square symbol size in device-independent units (clamped `64–640`). |
| `Status` | `QrCodeStatus` | `QrCodeStatus.Active` | Lifecycle status controlling normal display or scrim overlay (`Loading`, `Expired`, `Scanned`, `Error`). |
| `Value` | `string?` | `null` | Text, URI, or structured `QrPayload` string encoded into the QR matrix. |
| `Variant` | `QrCodeVariant` | `QrCodeVariant.Bordered` | Container framing style (`Bordered` card or `Borderless`). |
| `CenterContent` | `Node?` | `null` | Optional badge or icon `Node` centered over the excavated middle area when `Status` is `Active`. |
| `OnRefresh` | `Action?` | `null` | Callback invoked when the user clicks **Refresh** or **Retry** on an `Expired` or `Error` overlay. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

Public methods on `QrCode`:

| Method | Return | Description |
| --- | --- | --- |
| `EncodeCurrent()` | `QrEncodeResult` | Encodes `Value` with effective ECC and version bounds and returns the resulting matrix or error. |
| `ToSvg()` | `string?` | Exports the current QR symbol (including module/finder shapes and colors) as an SVG string, or `null` if invalid. |
| `ToPng(QrPngOptions? options = null)` | `byte[]?` | Exports the current QR symbol as pure-.NET PNG bytes, or `null` if invalid. |

## Supporting types

### `BarcodeTextAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Left` | `0` | Aligns `Caption` to the left edge of the QR code stage. |
| `Center` | `1` | Centers `Caption` beneath the QR code stage (default). |
| `Right` | `2` | Aligns `Caption` to the right edge of the QR code stage. |

### `QrCodeStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Active` | `0` | Renders the scannable QR symbol with no status overlay. |
| `Loading` | `1` | Covers the stage with a loading overlay while the token is being generated. |
| `Expired` | `2` | Indicates the session QR has expired and displays an optional **Refresh** button. |
| `Scanned` | `3` | Displays a confirmation overlay indicating the QR code was scanned. |
| `Error` | `4` | Indicates encoding failure or invalid state and displays an optional **Retry** button. |

### `QrCodeVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bordered` | `0` | Wraps the QR code in a padded Arc surface card with border and resting shadow. |
| `Borderless` | `1` | Renders only the QR code surface and optional caption without outer card chrome. |

### `QrColorScheme` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Scannable` | `0` | High-contrast dark modules on a white surface in both light and dark themes. |
| `Adaptive` | `1` | Follows active theme `Foreground` and `Surface` tokens. |

### `QrErrorCorrectionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Low` | `0` | Recovers approximately 7% of codewords. |
| `Medium` | `1` | Recovers approximately 15% of codewords (default). |
| `Quartile` | `2` | Recovers approximately 25% of codewords. |
| `High` | `3` | Recovers approximately 30% of codewords; automatically enforced when `CenterContent` is present and `BoostErrorCorrection` is `true`. |

### `QrFinderShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Automatically matches the geometry of `ModuleShape`. |
| `Square` | `1` | Sharp right-angled 7×7 corner finder patterns. |
| `Rounded` | `2` | Softly rounded concentric corner finder patterns. |
| `Circle` | `3` | Concentric circular ring corner finder patterns. |

### `QrModuleShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Square` | `0` | Crisp square modules snapped to eliminate hairline seams on high-DPI displays (default). |
| `Rounded` | `1` | Individually rounded rectangular modules. |
| `Dots` | `2` | Circular dot modules sized to preserve optical contrast. |

## Related

- [Barcode](/arc/barcode): Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar).
- [Data Matrix](/arc/data-matrix): Compact ISO/IEC 16022 ECC 200 2D barcode generator.
- [Barcode scanner input](/arc/barcode-scanner-input): HID wedge burst scanner input with validation and scan history.
- [Copy button](/arc/copy-button): Same-device clipboard copy action for tokens and URLs.
- [Code block](/arc/code-block): Readable syntax-highlighted snippets and secrets.

## Source

- `src/AwA.Arc.QrCode/QrCode.cs`
- NuGet package: `AwAUI.Arc.QrCode`
