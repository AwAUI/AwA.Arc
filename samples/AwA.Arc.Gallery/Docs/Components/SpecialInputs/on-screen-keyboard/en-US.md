---
title: "On-screen keyboard"
summary: "Touch virtual keyboard with QWERTY, Numeric, SignedNumeric and Digits presets."
---

<Demo name="Interactive touch keyboard & preset switcher" />

## When to use

`OnScreenKeyboard` — Touch virtual keyboard with QWERTY, Numeric, SignedNumeric and Digits presets.

- Use when you need touch virtual keyboard with QWERTY, Numeric, SignedNumeric and Digits presets.
- **Typed domain values**: capture currency amounts, international phone numbers, tags, quantities, and keyboard shortcuts with built-in formatting.
- **Precision adjustments**: let power users scrub values smoothly or step numeric ranges with keyboard arrows.
- **Touch and kiosk entry**: accept structured text and numbers cleanly when no hardware keyboard is available.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Numeric keypad & PIN entry

Pair Digits or SignedNumeric presets with POS kiosks, calculators, or verification code dialogs.

<Demo name="Numeric keypad & PIN entry" />

### Disabled state

Disable key presses while verifying a PIN or awaiting kiosk hardware.

<Demo name="Disabled state" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Touch virtual keyboard with QWERTY, Numeric, SignedNumeric and Digits presets.
- Touch-friendly virtual on-screen keyboard supporting built-in QWERTY, Numeric, SignedNumeric, and Digits presets as well as custom multi-page layouts.
- Never steals keyboard focus from the active input; dispatches text and control keys to the focused element (or Target) and notifies OnKeyInvoked.
- **Semantic roles**: `group`.
- **ARIA attributes**: `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: Touch virtual keyboard with QWERTY, Numeric, SignedNumeric and Digits presets.
- **Responsive**: Touch-friendly virtual on-screen keyboard supporting built-in QWERTY, Numeric, SignedNumeric, and Digits presets as well as custom multi-page layouts.
- **Performance**: Touch virtual keyboard with QWERTY, Numeric, SignedNumeric and Digits presets.
- **Performance**: Touch-friendly virtual on-screen keyboard supporting built-in QWERTY, Numeric, SignedNumeric, and Digits presets as well as custom multi-page layouts.

## API reference

Public properties and callbacks on `OnScreenKeyboard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentPage` | `string?` | `null` | Controlled active page name. |
| `Disabled` | `bool` | `false` | Disables all keys. |
| `Layout` | `OnScreenKeyboardLayout?` | `null` | Custom multi-page key layout overriding Preset. |
| `Preset` | `OnScreenKeyboardPreset` | `Qwerty` | Built-in layout preset: Qwerty, Numeric, SignedNumeric, or Digits. |
| `ShiftState` | `OnScreenKeyboardShiftState?` | `Off` | Off, On (one-shot), or Locked (Caps Lock). |
| `Target` | `Ref<Element>?` | `null` | Optional explicit target element ref receiving synthesized text and key events. |
| `TargetElement` | `Element?` | `null` | Optional explicit target element instance receiving synthesized text and key events. |
| `CurrentPageChanged` | `Action<string>?` | `null` | Callback invoked when active page changes. |
| `OnHideRequested` | `Action?` | `null` | Raised when the dismiss key is pressed. |
| `OnKeyDispatched` | `Action<OnScreenKeyboardKey, string>?` | `null` | Callback invoked immediately after a key event has been dispatched to the target element. |
| `OnKeyInvoked` | `Action<OnScreenKeyboardKey, string>?` | `null` | Callback fired on every key press. |
| `ShiftStateChanged` | `Action<OnScreenKeyboardShiftState>?` | `null` | Callback invoked when Shift state changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the keyboard panel. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `OnScreenKeyboardKey` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `OnScreenKeyboardKeyKind` | `—` | Structured data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Text` | `string?` | `—` | Text data supplied by the consuming application. |
| `ShiftText` | `string?` | `—` | Text data supplied by the consuming application. |
| `TargetPage` | `string?` | `—` | Text data supplied by the consuming application. |
| `Width` | `double` | `—` | Numeric value supplied by the consuming application. |
| `IsAccent` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `OnScreenKeyboardKeyKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Text` | `0` |  |
| `Space` | `1` |  |
| `Backspace` | `2` |  |
| `Enter` | `3` |  |
| `Tab` | `4` |  |
| `Shift` | `5` |  |
| `Left` | `6` |  |
| `Right` | `7` |  |
| `Page` | `8` |  |
| `Hide` | `9` |  |
| `Custom` | `10` |  |
| `Spacer` | `11` |  |

### `OnScreenKeyboardLayout` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Pages` | `IReadOnlyList<OnScreenKeyboardPage>` | `—` | Collection data supplied by the consuming application. |

### `OnScreenKeyboardPage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Rows` | `IReadOnlyList<IReadOnlyList<OnScreenKeyboardKey>>` | `—` | Collection data supplied by the consuming application. |

### `OnScreenKeyboardPreset` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Qwerty` | `0` |  |
| `Numeric` | `1` |  |
| `SignedNumeric` | `2` |  |
| `Digits` | `3` |  |

### `OnScreenKeyboardShiftState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Off` | `0` |  |
| `On` | `1` |  |
| `Locked` | `2` |  |

## Related

- [Number field](/arc/number-field): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](/arc/quantity-morph): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Tag input](/arc/tag-input): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Shortcut recorder](/arc/shortcut-recorder): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Money input](/arc/money-input): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/OnScreenKeyboard.cs`
- NuGet package: `AwAUI.Arc`
