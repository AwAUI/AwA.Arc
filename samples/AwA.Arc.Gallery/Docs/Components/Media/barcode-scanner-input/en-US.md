---
title: "Barcode scanner input"
summary: "HID wedge burst scanner input with prefix/suffix stripping, symbology validation, duplicate cooldown, camera provider hook and scan history."
---

<Demo name="HID wedge & validated scanner input" />

## When to use

`BarcodeScannerInput` — HID wedge burst scanner input with prefix/suffix stripping, symbology validation, duplicate cooldown, camera provider hook and scan history.

- Use when you need HID wedge burst scanner input with prefix/suffix stripping, symbology validation, duplicate cooldown, camera provider hook and scan history.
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

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-live`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## API reference

Public properties and callbacks on `BarcodeScannerInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | Accessible label for the scanner input. |
| `BurstThresholdMs` | `double` | `50` | Maximum inter-keystroke delay classified as HID wedge burst. |
| `CameraProvider` | `IBarcodeCameraProvider?` | `null` | Optional platform camera scanner integration. |
| `CameraTimeout` | `TimeSpan` | `TimeSpan` | Timeout for camera scanning sessions (default: 15 seconds). |
| `Disabled` | `bool` | `false` | Disables input and action buttons. |
| `DuplicateCooldown` | `TimeSpan` | `2s` | Suppression window for duplicate accepted values. |
| `ExpectedSymbology` | `BarcodeSymbology?` | `null` | Optional symbology validation via BarcodeEncoder.TryEncode. |
| `MaxHistoryItems` | `int` | `20` | Maximum number of history records retained (default: 20). |
| `MinScanLength` | `int` | `4` | Minimum barcode character count required to classify a rapid burst as Scanner. |
| `Placeholder` | `string` | `"Scan or type barcode..."` | Placeholder text inside the scanner input field. |
| `Prefix` | `string?` | `null` | Optional prefix stripped from raw scanned values (e.g. `"]C1"`). |
| `ShowCameraButton` | `bool` | `true` | Shows the camera scan trigger button (default: true). |
| `ShowHistory` | `bool` | `true` | Shows the interactive scan history panel beneath the input (default: true). |
| `Suffix` | `string?` | `null` | Optional suffix stripped from raw scanned values (e.g. `"\r\n"`). |
| `TrimWhitespace` | `bool` | `true` | Trims leading/trailing whitespace before validation and duplicate detection (default: true). |
| `Value` | `string?` | `null` | Controlled input text value. |
| `Clock` | `Func<DateTimeOffset>?` | `null` | Optional clock delegate used for burst detection, duplicate cooldowns, and history timestamps. |
| `OnDuplicateScan` | `Action<BarcodeScanRecord>?` | `null` | Invoked when an identical accepted value is scanned within DuplicateCooldown. |
| `OnHistorySelect` | `Action<BarcodeScanRecord>?` | `null` | Invoked when the user selects a record from scan history. |
| `OnInvalidScan` | `Action<BarcodeScanRecord>?` | `null` | Invoked when a scan fails validation. |
| `OnReady` | `Action<BarcodeScannerInput>?` | `null` | Invoked once mounted for programmatic access or testing. |
| `OnScan` | `Action<BarcodeScanRecord>?` | `null` | Invoked when a valid non-duplicate scan is accepted. |
| `Validator` | `Func<string, string>?` | `null` | Optional custom validator returning `null`/empty when valid, or an error message when invalid. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked whenever the input value changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CameraState` | `BarcodeCameraState` | `not extracted` | Read-only camera state state exposed by the component. |
| `History` | `IReadOnlyList<BarcodeScanRecord>` | `not extracted` | Read-only history state exposed by the component. |
| `SelectedHistoryId` | `string?` | `not extracted` | Read-only selected history id state exposed by the component. |
| `StatusMessage` | `string?` | `not extracted` | Read-only status message state exposed by the component. |

## Supporting types

### `BarcodeCameraState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` |  |
| `CheckingPermission` | `1` |  |
| `PermissionDenied` | `2` |  |
| `Scanning` | `3` |  |
| `Timeout` | `4` |  |
| `Unsupported` | `5` |  |
| `Error` | `6` |  |

### `BarcodeScanRecord` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Timestamp` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `Source` | `BarcodeScanSource` | `—` | Structured data supplied by the consuming application. |
| `Status` | `BarcodeScanStatus` | `—` | Structured data supplied by the consuming application. |
| `ErrorMessage` | `string?` | `—` | Text data supplied by the consuming application. |
| `Symbology` | `BarcodeSymbology?` | `—` | Structured data supplied by the consuming application. |

### `BarcodeScanSource` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Keyboard` | `0` |  |
| `Scanner` | `1` | Detected via rapid HID wedge scanner keystroke burst. |
| `Camera` | `2` | Captured through IBarcodeCameraProvider. |
| `Manual` | `3` | Submitted programmatically or via explicit submit button. |

### `BarcodeScanStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accepted` | `0` |  |
| `Invalid` | `1` |  |
| `Duplicate` | `2` |  |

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

## Related

- [Carousel](/arc/carousel): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](/arc/image-compare): Interactive draggable before/after split comparison frame.
- [Page viewer](/arc/page-viewer): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](/arc/image-annotator): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](/arc/qr-code): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.

## Source

- `src/AwA.Arc.QrCode/BarcodeScannerInput.cs`
- NuGet package: `AwAUI.Arc.QrCode`
