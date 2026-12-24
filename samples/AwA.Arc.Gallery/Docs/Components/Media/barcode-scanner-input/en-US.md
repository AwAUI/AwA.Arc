---
title: "Barcode scanner input"
summary: "HID wedge burst scanner input with prefix/suffix stripping, symbology validation, duplicate cooldown, camera provider hook, and interactive scan history."
---

<Demo name="HID wedge & validated scanner input" />

## When to use

`BarcodeScannerInput` captures barcode payloads from USB/Bluetooth HID keyboard-wedge scanners, manual typing, programmatic submission, or an optional platform camera scanner (`IBarcodeCameraProvider`). It distinguishes rapid scanner bursts from human typing, strips control prefixes/suffixes, validates symbology check digits and custom rules, suppresses accidental double-scans within a cooldown window, and tracks an interactive scan history.

- **Warehouse pick/pack and inventory stations**: plug in a hardware HID barcode gun that types characters faster than `BurstThresholdMs` (default `50 ms`) followed by `Enter` or `Tab`, and automatically tag each entry as `BarcodeScanSource.Scanner`.
- **Retail checkout and ticket validation**: block malformed codes with `ExpectedSymbology` (validated via `BarcodeEncoder.TryEncode`) or custom `Validator` delegates, while preventing double-billing with `DuplicateCooldown`.
- **Mobile or tablet receiving workflows**: attach a platform `IBarcodeCameraProvider` to expose the built-in camera scan trigger with automatic permission checks, timeouts, and graceful unsupported fallbacks.
- **Audit and QA benches**: inspect, re-select, or delete recent scans from the collapsible scan history panel without leaving the input field.

## When not to use

- **Rendering a scannable barcode or QR image on screen**: use [Barcode](/arc/barcode), [QR code](/arc/qr-code), or [Data Matrix](/arc/data-matrix).
- **General text search or filtering**: use [Search box](/arc/search-box) or [Input](/arc/input), which do not apply HID burst detection or duplicate scan suppression.
- **Fixed-length 2FA or verification digit boxes**: use [OTP input](/arc/otp-input).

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

<BarcodeScannerInput Class="w-full max-w-lg"
                     ExpectedSymbology="BarcodeSymbology.Code128"
                     Prefix="]C1"
                     TrimWhitespace="true"
                     ShowCameraButton="true"
                     ShowHistory="true"
                     Placeholder="Scan or type Code 128 and press Enter..."
                     OnScan="@HandleAcceptedScan"
                     OnDuplicateScan="@HandleDuplicate"
                     OnInvalidScan="@HandleInvalid" />
```

### Programmatic C# usage

Use `OnReady` to access imperative methods such as `SubmitScan`, `ProcessKey`, `TriggerCameraScanAsync`, `CancelCameraScan`, `SelectHistoryItem`, `RemoveHistoryItem`, and `ClearHistory`:

```csharp
using AwA.Arc.Barcode;
using AwA.Arc.QrCode;

var scanner = new BarcodeScannerInput
{
    ExpectedSymbology = BarcodeSymbology.Ean13,
    DuplicateCooldown = TimeSpan.FromSeconds(2),
    Validator = code => code.StartsWith("400", StringComparison.Ordinal) ? null : "Expected prefix 400.",
    OnScan = record => AcceptItem(record.Value, record.Source),
    OnDuplicateScan = record => WarnDuplicate(record.Value),
    OnInvalidScan = record => ShowError(record.ErrorMessage),
    OnReady = ctrl => _scanner = ctrl,
};
```

### Burst detection and normalization

1. **Prefix / suffix stripping**: `Prefix` (for example `"]C1"` GS1-128 AIM identifier) and `Suffix` (such as `"\r\n"`) are stripped first, followed by whitespace trimming when `TrimWhitespace` is `true`.
2. **HID wedge classification**: `ProcessKey` tracks inter-keystroke intervals. When at least `MinScanLength` (`4` by default) characters arrive with intervals at or below `BurstThresholdMs` (`50 ms`) before `Enter` or `Tab`, the record is tagged `BarcodeScanSource.Scanner`; slower typing is tagged `Keyboard`.
3. **Validation pipeline**: empty payloads, `ExpectedSymbology` encoding/check-digit failures, and non-empty `Validator` error strings record `BarcodeScanStatus.Invalid` and invoke `OnInvalidScan`.
4. **Duplicate cooldown**: an identical accepted value scanned within `DuplicateCooldown` (default `2s`; `TimeSpan.Zero` disables) records `BarcodeScanStatus.Duplicate` and invokes `OnDuplicateScan`.

### Camera provider integration

When `ShowCameraButton` is `true`, clicking the camera trigger calls `TriggerCameraScanAsync()`. If `CameraProvider` is `null` or `IsSupported` is `false`, `CameraState` transitions cleanly to `BarcodeCameraState.Unsupported` with an informative status message. Otherwise it requests camera permission, scans up to `CameraTimeout` (`15s`), and feeds any scanned string through `SubmitScan(..., BarcodeScanSource.Camera)`.

### States

- **Disabled (`Disabled`)**: blocks text entry, manual submission, camera trigger, and history interactions.
- **Status feedback**: a live status banner (`role="status"`, `aria-live="polite"`) displays accepted, duplicate, invalid, or camera permission/timeout messages without shifting outer layout.

### Composition and shell properties

`BarcodeScannerInput` supports `Class` (merged onto the root via `TailwindMerge.Cn`), `Rest` (forwarded to the root element), `Value` / `ValueChanged` for controlled or uncontrolled input text, and `Clock` for deterministic timestamp testing.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

State transitions between accepted, duplicate, and invalid status banners update immediately without spatial bounce, keeping rapid warehouse or checkout scanning responsive under all `ArcThemeManager.MotionLevel` settings.

## Accessibility and keyboard

- **Semantic live announcements**: the status readout uses `role="status"` and `aria-live="polite"` so screen readers announce scan acceptance, duplicate suppression, validation errors, and camera permission states.
- **ARIA attributes**: `AriaLabel` sets `aria-label` on the text input; history rows expose `aria-selected`, and decorative icons are marked `aria-hidden`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Tab` | Completes an HID scanner burst or submits the current input buffer for validation. |
| `Backspace` | Deletes the preceding character during manual entry or burst capture. |
| `Tab` / `Shift+Tab` | Moves keyboard focus between the input field, submit/camera buttons, and history items. |

## API reference

Public properties and callbacks on `BarcodeScannerInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | Accessible label for the scanner input field. |
| `BurstThresholdMs` | `double` | `50` | Maximum inter-keystroke interval (ms) classified as an HID wedge scanner burst. |
| `CameraProvider` | `IBarcodeCameraProvider?` | `null` | Optional platform camera scanner provider. |
| `CameraTimeout` | `TimeSpan` | `15s` | Maximum wait duration for a camera scan session. |
| `Disabled` | `bool` | `false` | Disables the input field, camera trigger, and history actions. |
| `DuplicateCooldown` | `TimeSpan` | `2s` | Suppression window for identical consecutive accepted scans (`TimeSpan.Zero` disables). |
| `ExpectedSymbology` | `BarcodeSymbology?` | `null` | Optional symbology validated via `BarcodeEncoder.TryEncode`. |
| `MaxHistoryItems` | `int` | `20` | Maximum number of scan records retained in `History`. |
| `MinScanLength` | `int` | `4` | Minimum character count required to classify a rapid keystroke burst as `Scanner`. |
| `Placeholder` | `string` | `"Scan or type barcode..."` | Placeholder text inside the scanner input field. |
| `Prefix` | `string?` | `null` | Optional prefix stripped from raw scanned values (e.g. `"]C1"`). |
| `ShowCameraButton` | `bool` | `true` | Shows the camera scan trigger button next to the input. |
| `ShowHistory` | `bool` | `true` | Shows the interactive scan history list beneath the input. |
| `Suffix` | `string?` | `null` | Optional suffix stripped from raw scanned values (e.g. `"\r\n"`). |
| `TrimWhitespace` | `bool` | `true` | Trims leading and trailing whitespace before validation and deduplication. |
| `Value` | `string?` | `null` | Controlled input text value; leave `null` for uncontrolled internal state. |
| `Clock` | `Func<DateTimeOffset>?` | `null` | Optional clock delegate for burst timing, cooldown windows, and history timestamps. |
| `OnDuplicateScan` | `Action<BarcodeScanRecord>?` | `null` | Invoked when an identical accepted value is scanned within `DuplicateCooldown`. |
| `OnHistorySelect` | `Action<BarcodeScanRecord>?` | `null` | Invoked when the user selects a record from the scan history panel. |
| `OnInvalidScan` | `Action<BarcodeScanRecord>?` | `null` | Invoked when a scan fails symbology or custom `Validator` checks. |
| `OnReady` | `Action<BarcodeScannerInput>?` | `null` | Invoked once on mount for imperative method access or testing. |
| `OnScan` | `Action<BarcodeScanRecord>?` | `null` | Invoked when a valid, non-duplicate scan is accepted. |
| `Validator` | `Func<string, string?>?` | `null` | Optional custom validator returning `null`/empty when valid or an error message when invalid. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked whenever the input text changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CameraState` | `BarcodeCameraState` | `Idle` | Read-only current camera lifecycle state. |
| `History` | `IReadOnlyList<BarcodeScanRecord>` | `[]` | Read-only scan history list ordered newest first. |
| `SelectedHistoryId` | `string?` | `null` | Read-only ID of the currently selected history record. |
| `StatusMessage` | `string?` | `null` | Read-only latest user-facing status or error message. |

## Supporting types

### `BarcodeCameraState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Camera scanner is idle and ready to start a session. |
| `CheckingPermission` | `1` | Requesting or verifying OS camera permission before scanning. |
| `PermissionDenied` | `2` | User or system policy denied camera access. |
| `Scanning` | `3` | Camera preview and frame decoder are actively scanning for a barcode. |
| `Timeout` | `4` | Camera session exceeded `CameraTimeout` without decoding a barcode. |
| `Unsupported` | `5` | No `CameraProvider` is configured or the current platform does not support camera scanning. |
| `Error` | `6` | Camera hardware or provider encountered an unexpected failure. |

### `BarcodeScanRecord` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier assigned to the scan record. |
| `Value` | `string` | `—` | Normalized barcode payload after prefix/suffix stripping and trimming. |
| `Timestamp` | `DateTimeOffset` | `—` | Timestamp when the scan was processed. |
| `Source` | `BarcodeScanSource` | `—` | Input origin (`Keyboard`, `Scanner`, `Camera`, or `Manual`). |
| `Status` | `BarcodeScanStatus` | `—` | Outcome classification (`Accepted`, `Invalid`, or `Duplicate`). |
| `ErrorMessage` | `string?` | `—` | Validation or duplicate message when `Status` is not `Accepted`. |
| `Symbology` | `BarcodeSymbology?` | `—` | Expected symbology configured on the input at scan time. |

### `BarcodeScanSource` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Keyboard` | `0` | Entered manually via standard-speed keyboard typing. |
| `Scanner` | `1` | Detected via rapid HID wedge scanner keystroke burst. |
| `Camera` | `2` | Captured through `IBarcodeCameraProvider`. |
| `Manual` | `3` | Submitted programmatically via `SubmitScan` or explicit submit button. |

### `BarcodeScanStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accepted` | `0` | Payload passed validation and duplicate cooldown checks. |
| `Invalid` | `1` | Payload was empty or failed symbology or custom validation. |
| `Duplicate` | `2` | Identical payload arrived again within `DuplicateCooldown`. |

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

## Related

- [Barcode](/arc/barcode): Render 1D linear barcodes on screen or export them as SVG/PNG.
- [QR code](/arc/qr-code): Render ISO/IEC 18004 QR codes for screen-to-phone handoff.
- [Data Matrix](/arc/data-matrix): Render ECC 200 Data Matrix 2D symbols for compact labels.
- [Search box](/arc/search-box): Standard text search field without HID scanner burst classification.

## Source

- `src/AwA.Arc.QrCode/BarcodeScannerInput.cs`
- NuGet package: `AwAUI.Arc.QrCode`
