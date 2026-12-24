---
title: "Mobile text fields"
summary: "Five touch-friendly mobile input controls: TextField, TextArea, Searchbar, PinInput, and TextEditMenu."
---

<Demo name="Mobile Text Inputs (5 controls)" />

## When to use

The `Mobile.TextFields` family delivers five `44 px+` touch-sized text entry and editing controls tailored for mobile forms and `390 px` screens: `TextField` (single-line input with leading/trailing slots, clear button, helper, and error alerts), `TextArea` (multi-line editor with optional `MaxLength` clamping and live character count), `Searchbar` (rounded search pill with clear and cancel actions), `PinInput` (`44 × 48` digit cells with multi-digit paste distribution and completion haptics), and `TextEditMenu` (floating Cut / Copy / Paste / Select All callout bar with native platform presenter bridge).

- **Mobile login, profile, and checkout forms**: use `TextField` with `InputType` (`"email"`, `"tel"`, `"password"`), `Clearable = true`, `HelperText`, and `ErrorText` (`role="alert"`).
- **Longer notes, feedback, and release comments**: use `TextArea` with `Rows`, `MaxLength`, and `ShowCount = true` to prevent over-typing and surface `count / max` in `tabular-nums`.
- **Top-of-list mobile filtering**: use `Searchbar` (`ShowCancelButton = true`, `Clearable = true`, `OnSubmit`) inside a `Page` header or `ListGroup` screen.
- **2FA / OTP verification screens**: use `PinInput` (`Length = 6`, optional `Masked = true`, `OnComplete`) for automatic digit focus advance, Backspace retreat, and full-code paste splitting.
- **Floating text selection callouts**: present `TextEditMenu` anchored at `(X, Y)` or plug into native iOS/Android selection menus via `TextEditMenuPresenter.Platform`.

## When not to use

- **Desktop-sized form inputs, multi-line textareas, or search boxes**: use [Input](/arc/input), [Textarea](/arc/textarea), [Search field](/arc/search-field), or [OTP input](/arc/otp-input) from `AwAUI.Arc`.
- **Option pickers or date wheels**: use [Mobile selection](/arc/mobile-selection) (`Picker`, `WheelPicker`, `DateWheelPicker`).

## Usage

Install `AwAUI.Arc.Mobile` and register Arc theme tokens and mobile controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// Optional native edit callout bridge (e.g. UIEditMenuInteraction):
// TextEditMenuPresenter.Platform = myPlatformEditMenu;
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Mobile

<div class="flex flex-col gap-4">
    <Searchbar DefaultValue="Arc mobile" ShowCancelButton="true" OnSubmit="q => Search(q)" />

    <TextField Label="Work Email"
               InputType="email"
               DefaultValue="ada@awaui.com"
               Clearable="true"
               HelperText="Used for workspace security alerts" />

    <TextArea Label="Release Notes"
              Rows="4"
              MaxLength="120"
              ShowCount="true" />

    <PinInput Length="6" OnComplete="code => VerifyCode(code)" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Mobile;
using MobileTextArea = AwA.Arc.Mobile.TextArea;

var email = new TextField
{
    Label = "Work Email",
    InputType = "email",
    Clearable = true,
    HelperText = "Used for workspace security alerts",
    ValueChanged = v => UpdateEmail(v),
};

var notes = new MobileTextArea
{
    Label = "Release Notes",
    Rows = 4,
    MaxLength = 120,
    ShowCount = true,
};

var pin = new PinInput
{
    Length = 6,
    OnComplete = code => VerifyOtp(code),
};

var editMenu = new TextEditMenu
{
    Open = _menuOpen.Value,
    OpenChanged = v => _menuOpen.Value = v,
    X = 28,
    Y = 230,
    OnAction = action => HandleEditAction(action),
};
```

### Anatomy and behavior highlights

- **`TextField`**: wraps a `min-h-[44px]` `UIInput` (`16 px` font size to avoid mobile browser auto-zoom) inside a `rounded-[14px]` box with optional `Leading` / `Trailing` slots, a `44 × 44` `Clearable` button that clears text and refocuses the input, and `HelperText` or `role="alert"` `ErrorText`. Tapping padding inside the box focuses the input automatically.
- **`TextArea`**: sets minimum height from `Math.Max(44, rows * 24 + 20)`, enforces `MaxLength` in `OnInput` as well as via `maxlength`, and renders `count / max` (`text-danger` when reaching limit).
- **`Searchbar`**: renders a `min-h-[44px]` `role="search"` pill with `ArcIcons.Search`, `InputType="search"`, `44 × 44` clear button, `Escape`-to-clear shortcut, and optional `CancelLabel` button (`OnCancel` clears value and fires callback).
- **`PinInput`**: clamps `Length` between `1` and `12`, strips non-ASCII digits (`ExtractDigits`), distributes pasted multi-digit strings across cells starting from `0` (when `>= length`) or current cell, auto-advances focus, retreats on `Backspace`, navigates via `ArrowLeft` / `ArrowRight`, and fires `HapticKind.Success` (or `Error` if `Invalid = true`) + `OnComplete` when filled.
- **`TextEditMenu`**: renders a `role="menu"` floating pill at `(X, Y)` with `44 px+` `role="menuitem"` buttons filtered by `CanCut`, `CanCopy`, `CanPaste`, and `CanSelectAll`. Embedding inside a `MobilePhoneFrame` can override `fixed` via `Class="absolute z-30"`.

## Motion

- **Focus & validation color transitions**: `TextField`, `TextArea`, `Searchbar`, and `PinInput` animate border and fill color smoothly (`transition-colors`) on focus, fill, and validation state changes.
- **Tactile button cues**: clear buttons, `Searchbar` cancel button, and `TextEditMenu` items apply `.arc-mobile-press` scale feedback respecting `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **Error & invalid semantics**: `TextField` and `TextArea` mark invalid inputs with `aria-invalid="true"` and expose `ErrorText` with `role="alert"`; `PinInput` applies `aria-invalid="true"` to cells when `Invalid = true`.
- **Clear & digit labels**: `TextField` clear button sets `aria-label="Clear text"`; `Searchbar` sets `aria-label="Clear search"` and uses `Placeholder` as `aria-label` on the search input; `PinInput` labels its group `"PIN code"` and every cell `"Digit i of N"` with `inputmode="numeric"`.
- **Menu roles**: `TextEditMenu` exposes `role="menu"` with `role="menuitem"` entries and closes on `Escape`.

### Keyboard interaction

| Key | Control | Action |
| --- | --- | --- |
| `Tab` / `Shift+Tab` | All | Moves focus across text fields, clear/cancel buttons, PIN cells, and edit menu items. |
| `Enter` | `TextField`, `Searchbar` | Fires `OnSubmit`. |
| `Escape` | `Searchbar`, `TextEditMenu` | Clears non-empty `Searchbar` text; closes `TextEditMenu`. |
| `Backspace` | `PinInput` | Deletes the current or previous digit and moves focus backward. |
| `ArrowLeft` / `ArrowRight` | `PinInput` | Moves focus to the previous or next PIN digit cell. |

## API reference

### `TextField`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string?` | `null` | Optional field label above the input box. |
| `Value` | `string?` | `null` | Controlled text value. |
| `DefaultValue` | `string` | `""` | Initial text value when uncontrolled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked on text input or clear. |
| `Placeholder` | `string?` | `null` | Placeholder text shown when empty. |
| `HelperText` | `string?` | `null` | Helper caption shown below the box when `ErrorText` is empty. |
| `ErrorText` | `string?` | `null` | Validation message (`role="alert"`) applying danger border styling. |
| `Clearable` | `bool` | `false` | Displays a `44 × 44` clear button while non-empty and editable. |
| `Leading` | `Node?` | `null` | Optional leading icon or prefix inside the input box. |
| `Trailing` | `Node?` | `null` | Optional trailing suffix or badge inside the input box. |
| `InputType` | `string?` | `null` | HTML/platform input type hint (e.g., `"email"`, `"tel"`, `"password"`). |
| `Disabled` | `bool` | `false` | Disables editing, clear button, and focus. |
| `ReadOnly` | `bool` | `false` | Prevents editing and hides the clear button while keeping text selectable. |
| `Id` | `string?` | `null` | Optional ID forwarded to the underlying `<input>` element. |
| `OnSubmit` | `Action<SubmitEvent>?` | `null` | Callback invoked when submitting from the keyboard. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the field wrapper. |
| `Ref` | `Ref<Element>?` | `null` | Element reference exposing the underlying `<input>` element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `AwA.Arc.Mobile.TextArea`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string?` | `null` | Optional label above the text area. |
| `Value` | `string?` | `null` | Controlled multi-line text value. |
| `DefaultValue` | `string` | `""` | Initial text value when uncontrolled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when text changes (clamped to `MaxLength` when set). |
| `Placeholder` | `string?` | `null` | Placeholder text shown when empty. |
| `Rows` | `int` | `4` | Visible row count controlling minimum height (`Max(44, Rows * 24 + 20)` px). |
| `MaxLength` | `int?` | `null` | Optional character limit enforced on input and displayed in `ShowCount`. |
| `ShowCount` | `bool` | `false` | Displays live `length` or `length / MaxLength` counter below the box. |
| `ErrorText` | `string?` | `null` | Validation error message (`role="alert"`) with danger border styling. |
| `Disabled` | `bool` | `false` | Disables editing and applies `50%` opacity. |
| `ReadOnly` | `bool` | `false` | Prevents text modification while remaining readable. |
| `Id` | `string?` | `null` | Optional ID forwarded to the underlying `<textarea>` element. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the wrapper. |
| `Ref` | `Ref<Element>?` | `null` | Element reference exposing the underlying `<textarea>` element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Searchbar`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string?` | `null` | Controlled search query string. |
| `DefaultValue` | `string` | `""` | Initial query string when uncontrolled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked as the user types or clears the query. |
| `OnSubmit` | `Action<string>?` | `null` | Callback invoked with the current query on Enter / submit. |
| `Placeholder` | `string` | `"Search"` | Placeholder and `aria-label` for the search input. |
| `ShowCancelButton` | `bool` | `false` | Displays a `44 px` Cancel button beside the search pill. |
| `CancelLabel` | `string` | `"Cancel"` | Text label for the Cancel button. |
| `OnCancel` | `Action?` | `null` | Callback invoked after clearing the query via the Cancel button. |
| `Clearable` | `bool` | `true` | Shows a `44 × 44` clear button when the query is non-empty. |
| `Disabled` | `bool` | `false` | Disables search input, clear button, and Cancel button. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the searchbar container. |
| `Ref` | `Ref<Element>?` | `null` | Element reference exposing the underlying search `<input>` element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `PinInput`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Length` | `int` | `6` | Number of numeric digit cells (clamped between `1` and `12`). |
| `Value` | `string?` | `null` | Controlled numeric PIN string (sanitized to ASCII digits). |
| `DefaultValue` | `string` | `""` | Initial PIN string when uncontrolled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked as digits are entered, pasted, or deleted. |
| `OnComplete` | `Action<string>?` | `null` | Callback invoked with the full code when `Value.Length == Length`. |
| `Masked` | `bool` | `false` | Uses `InputType="password"` on each digit cell to mask characters. |
| `Disabled` | `bool` | `false` | Disables all digit cells. |
| `Invalid` | `bool` | `false` | Applies danger borders, `aria-invalid="true"`, and `HapticKind.Error` on completion. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the group root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `TextEditMenu`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | Controlled visibility state. |
| `DefaultOpen` | `bool` | `false` | Initial visibility state when uncontrolled. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when visibility changes. |
| `X` | `double` | `0` | Horizontal `left` coordinate in pixels. |
| `Y` | `double` | `0` | Vertical `top` coordinate in pixels. |
| `CanCut` | `bool` | `true` | Includes the `Cut` action item when `true`. |
| `CanCopy` | `bool` | `true` | Includes the `Copy` action item when `true`. |
| `CanPaste` | `bool` | `true` | Includes the `Paste` action item when `true`. |
| `CanSelectAll` | `bool` | `true` | Includes the `Select All` action item when `true`. |
| `OnAction` | `Action<TextEditMenuAction>?` | `null` | Callback invoked with the selected `TextEditMenuAction` before closing. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the menu pill. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TextEditMenuAction` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Cut` | `0` | Cuts the active text selection (`"Cut"`). |
| `Copy` | `1` | Copies the active text selection (`"Copy"`). |
| `Paste` | `2` | Pastes clipboard text at the caret (`"Paste"`). |
| `SelectAll` | `3` | Selects all text inside the active field (`"Select All"`). |

### `ITextEditMenuPlatform` & `TextEditMenuPresenter`

| Member | Type | Description |
| --- | --- | --- |
| `TextEditMenuPresenter.Platform` | `ITextEditMenuPlatform?` | Optional native platform bridge (for example iOS `UIEditMenuInteraction`) checked by `TryShowPlatform` / `HidePlatform`. |
| `ITextEditMenuPlatform.TryShow(Element, double, double)` | `bool` | Attempts to present the native edit menu anchored at `(x, y)` and returns `true` if handled. |
| `ITextEditMenuPlatform.Hide(Element)` | `void` | Hides any native edit menu currently presented for the target element. |

## Related

- [Touch actions](/arc/mobile-actions): `Button` and `IconButton` actions paired with mobile form fields.
- [Selection & wheels](/arc/mobile-selection): `Picker`, `Switch`, `Checkbox`, and `WheelPicker` controls for non-text form inputs.
- [Shell & navigation](/arc/mobile-shell): `Page.KeyboardSource` (`KeyboardInsetSource`) keeps inputs above the soft keyboard.
- [Input](/arc/input) / [OTP input](/arc/otp-input): General `AwAUI.Arc` text and verification code primitives.

## Source

- `src/AwA.Arc.Mobile/TextFields/TextField.cs`
- `src/AwA.Arc.Mobile/TextFields/TextArea.cs`
- `src/AwA.Arc.Mobile/TextFields/Searchbar.cs`
- `src/AwA.Arc.Mobile/TextFields/PinInput.cs`
- `src/AwA.Arc.Mobile/TextFields/TextEditMenu.cs`
- NuGet package: `AwAUI.Arc.Mobile`
