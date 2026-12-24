---
title: "On-screen keyboard"
summary: "Focus-preserving virtual touch keyboard with QWERTY, Numeric, SignedNumeric, and Digits presets plus custom multi-page layouts."
---

<Demo name="Interactive touch keyboard & preset switcher" />

## When to use

`OnScreenKeyboard` renders a touch-friendly virtual keyboard directly inside your AwAUI interface and dispatches text input and control keys (`Backspace`, `Enter`, `Tab`, `ArrowLeft`, `ArrowRight`) to whichever input is currently focused—or to an explicit `Target` / `TargetElement`—without ever stealing keyboard focus (`TabIndex = -1` and `OnPointerDown = e => e.PreventDefault()`).

- **Self-service kiosks and POS terminals**: capture customer names, emails, or order notes on touchscreen terminals where the OS virtual keyboard is unavailable or suppressed.
- **Industrial HMIs and embedded panels**: enter setpoints, batch numbers, or calibration figures with `Numeric` or `SignedNumeric` keypads.
- **PIN and passcode entry**: use the `Digits` preset and intercept `OnKeyInvoked` to collect verification codes or door PINs into masked dots without exposing plain characters in an input box.
- **Custom multi-page keypads**: supply an `OnScreenKeyboardLayout` for specialized hexadecimal, unit, or localized character layouts with `Page` switching keys.

## When not to use

- **Devices with a reliable hardware or OS virtual keyboard**: on standard desktop workstations or mobile browsers/OSes where the native keyboard handles predictive text and IME composition, rendering a second keyboard wastes screen space.
- **Selecting from a small, known set of values**: use [Select](/arc/select), [Segmented control](/arc/segmented-control), or [Combobox](/arc/combobox) instead of making users tap out known options.
- **Adjusting a continuous value along a range**: use [Slider](/arc/slider) or [Number field](/arc/number-field) steppers when no text entry is needed.
- **Capturing physical keyboard shortcuts**: use [Shortcut recorder](/arc/shortcut-recorder) to record modifier+key combinations from a hardware keyboard.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc

<div class="flex flex-col gap-3 max-w-xl">
    <Input Placeholder="Tap here, then type with the virtual keyboard..." />
    <OnScreenKeyboard Preset="OnScreenKeyboardPreset.Qwerty"
                      OnKeyInvoked="(key, text) => LogKey(key, text)" />
</div>
```

### C# component

```csharp
using AwA.Arc;

var inputRef = new Ref<Element>();

var input = new AwA.Arc.Input
{
    Ref = inputRef,
    Placeholder = "Enter kiosk code",
};

var keyboard = new OnScreenKeyboard
{
    Preset = OnScreenKeyboardPreset.Qwerty,
    Target = inputRef,
    OnKeyInvoked = (key, text) => Console.WriteLine($"{key.Kind}: {text ?? key.Label}"),
    OnHideRequested = () => Console.WriteLine("Dismiss keyboard"),
};
```

### Built-in presets and PIN pads

`Preset` selects one of four built-in layouts via `OnScreenKeyboardLayout.FromPreset`:
- **`Qwerty`**: three-page English layout (`"letters"`, `"symbols"`, `"more"`) with Shift/Caps Lock, Backspace, `123`/`ABC`/`#+=` page switches, space bar, accent `Return`, and `Hide`.
- **`Numeric`**: 3×4 digit keypad with `.`, `Backspace`, `Left`/`Right` caret arrows, and accent `Enter`.
- **`SignedNumeric`**: replaces the bottom-left backspace/dot arrangement with a `-` sign key for signed numbers.
- **`Digits`**: compact 3×4 PIN pad containing digits `0–9`, `Backspace`, and `Enter`.

<Demo name="Numeric keypad & PIN entry" />

### Shift, Caps Lock, and multi-page state

Tapping `Shift` toggles `ShiftState` from `Off` to one-shot `On` (automatically returning to `Off` after the next character or page switch). Double-tapping `Shift` within 450 ms locks capitals (`OnScreenKeyboardShiftState.Locked`) until tapped again. Use `CurrentPage` / `CurrentPageChanged` and `ShiftState` / `ShiftStateChanged` for controlled state.

### Custom layouts and explicit targets

Build custom keypads with `OnScreenKeyboardLayout`, `OnScreenKeyboardPage`, and `OnScreenKeyboardKey` (including `OnScreenKeyboardKeyKind.Spacer` for row alignment and `IsAccent = true` for primary submit keys). Pass `Target` (`Ref<Element>`) or `TargetElement` to route keystrokes directly to a specific control even if focus wandered elsewhere.

### Disabled state

Setting `Disabled="true"` dims all keys to 40% opacity, suppresses pointer clicks, and prevents text or control-key dispatch while verifying a PIN or awaiting kiosk hardware readiness.

<Demo name="Disabled state" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the keyboard tray, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Key press feedback**: keys apply Tailwind press scale (`active:scale-95`) and `transition-colors` on hover and active states with zero per-frame timers.
- **Motion levels**: honors `ArcThemeManager.MotionLevel` for container/theme transitions.

## Accessibility and keyboard

- **Non-focus-stealing design**: every key renders with `TabIndex = -1` and `e.PreventDefault()` on `PointerDown` so tapping keys never blurs the target text field or shifts the caret.
- **Semantic roles & ARIA**: the root tray carries `role="group"` and `aria-label="On-screen keyboard"`, while the `Shift` key exposes `aria-pressed="true" | "false"` and `data-shift`.
- **Event flow**: `OnKeyInvoked` fires on press, followed by `Root.Input.DispatchTextInput` (for `Text` and `Space` keys) or `Root.Input.DispatchKey` (for `Backspace`, `Enter`, `Tab`, `Left`, `Right`), and then `OnKeyDispatched`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Left` / `Right` (virtual key) | Dispatches `ArrowLeft` / `ArrowRight` (with `Shift` when Shift is active) to move the caret or extend selection. |
| `Backspace` (virtual key) | Dispatches a `Backspace` key event to delete the preceding character or selection. |
| `Enter` (virtual key) | Dispatches an `Enter` key event to insert a newline or submit single-line fields. |
| `Tab` (virtual key) | Dispatches a `Tab` key event (with `Shift` when active) to advance focus to the next control. |
| `Tab` / `Shift+Tab` (hardware) | Moves focus across surrounding form controls while skipping the non-focusable virtual keys. |

## API reference

Public properties and callbacks on `OnScreenKeyboard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentPage` | `string?` | `null` | Controlled active page name (e.g. `"letters"`, `"symbols"`, `"more"`). |
| `Disabled` | `bool` | `false` | Disables all virtual keys and dims contrast. |
| `Layout` | `OnScreenKeyboardLayout?` | `null` | Custom multi-page key layout overriding `Preset`. |
| `Preset` | `OnScreenKeyboardPreset` | `Qwerty` | Built-in layout preset (`Qwerty`, `Numeric`, `SignedNumeric`, or `Digits`). |
| `ShiftState` | `OnScreenKeyboardShiftState?` | `Off` | Controlled Shift state (`Off`, `On`, or `Locked`). |
| `Target` | `Ref<Element>?` | `null` | Optional explicit target element ref receiving synthesized text and key events. |
| `TargetElement` | `Element?` | `null` | Optional explicit target element instance receiving synthesized text and key events. |
| `CurrentPageChanged` | `Action<string>?` | `null` | Callback invoked when the active page changes. |
| `OnHideRequested` | `Action?` | `null` | Raised when a `Hide` key is pressed. |
| `OnKeyDispatched` | `Action<OnScreenKeyboardKey, string?>?` | `null` | Callback invoked immediately after a key event is dispatched to the target element. |
| `OnKeyInvoked` | `Action<OnScreenKeyboardKey, string?>?` | `null` | Callback fired on every virtual key press with resolved output text (if any). |
| `ShiftStateChanged` | `Action<OnScreenKeyboardShiftState>?` | `null` | Callback invoked when `ShiftState` changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the keyboard tray. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `OnScreenKeyboardKey` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `OnScreenKeyboardKeyKind` | `—` | Action behavior performed when the key is pressed. |
| `Label` | `string` | `—` | Visible text label rendered inside the keycap. |
| `Text` | `string?` | `null` | Character or string dispatched for `Text` or `Space` keys when unshifted. |
| `ShiftText` | `string?` | `null` | Alternate character dispatched and displayed when Shift is active. |
| `TargetPage` | `string?` | `null` | Destination page name switched to by `Page` keys. |
| `Width` | `double` | `1.0` | Relative flex width weight within its row. |
| `IsAccent` | `bool` | `false` | Highlights the key with primary accent styling (e.g. `Return`/`Enter`). |

### `OnScreenKeyboardKeyKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Text` | `0` | Dispatches character text (`Text` or `ShiftText` / uppercased character). |
| `Space` | `1` | Dispatches a single space character (`" "`). |
| `Backspace` | `2` | Dispatches a `Backspace` key event to delete backward. |
| `Enter` | `3` | Dispatches an `Enter` key event to submit or insert a newline. |
| `Tab` | `4` | Dispatches a `Tab` (or `Shift+Tab`) key event to advance focus. |
| `Shift` | `5` | Toggles one-shot Shift or double-tap Caps Lock (`Locked`). |
| `Left` | `6` | Dispatches an `ArrowLeft` key event to move the caret left. |
| `Right` | `7` | Dispatches an `ArrowRight` key event to move the caret right. |
| `Page` | `8` | Switches the keyboard to the page specified by `TargetPage`. |
| `Hide` | `9` | Fires `OnHideRequested` to let the host dismiss the keyboard. |
| `Custom` | `10` | Fires `OnKeyInvoked` without dispatching text or control keys. |
| `Spacer` | `11` | Renders an empty flexible gap of width `Width` without a button. |

### `OnScreenKeyboardLayout` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Pages` | `IReadOnlyList<OnScreenKeyboardPage>` | `—` | Ordered list of keyboard pages; the first page is shown by default. |

### `OnScreenKeyboardPage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Unique page identifier targeted by `Page` keys and `CurrentPage`. |
| `Rows` | `IReadOnlyList<IReadOnlyList<OnScreenKeyboardKey>>` | `—` | Rows of keys rendered top-to-bottom on this page. |

### `OnScreenKeyboardPreset` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Qwerty` | `0` | Full English QWERTY layout with `"letters"`, `"symbols"`, and `"more"` pages. |
| `Numeric` | `1` | 4-row numeric keypad with decimal point, `Backspace`, caret arrows, and `Enter`. |
| `SignedNumeric` | `2` | Numeric keypad variant with a `-` sign key for negative numbers. |
| `Digits` | `3` | Compact 3×4 PIN pad with digits `0–9`, `Backspace`, and `Enter`. |

### `OnScreenKeyboardShiftState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Off` | `0` | Lowercase / unshifted input state. |
| `On` | `1` | One-shot Shift active for the next key press or page. |
| `Locked` | `2` | Caps Lock active until Shift is tapped again. |

## Related

- [Number field](/arc/number-field): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [OTP input](/arc/otp-input): Segmented verification code input ideal for pairing with the `Digits` preset.
- [Shortcut recorder](/arc/shortcut-recorder): Captures hardware keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Input](/arc/input): Standard single-line text input that receives virtual keyboard dispatch.
- [Select](/arc/select): Option picker when users choose from known items rather than typing.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/OnScreenKeyboard.cs`
- NuGet package: `AwAUI.Arc`
