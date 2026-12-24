---
title: "Keycap keyboard"
summary: "Interactive 3D mechanical keycap row highlighting pressed keys."
---

<Demo name="KeycapKeyboard" />

## When to use

`KeycapKeyboard` — Interactive 3D mechanical keycap row highlighting pressed keys.

- Use when you need interactive 3D mechanical keycap row highlighting pressed keys.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`KeycapKeyboard` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `group`, `textbox`.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-readonly`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Enter` | Activates the focused control or confirms the current selection. |

## Responsive and performance notes

- **Responsive**: Layout picks a compact 60% board or letters only, and Rows builds any custom board such as a macro pad.
- **Performance**: Rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `KeycapKeyboard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional accent override for the accent key, glow, press tint, and caret. Defaults to the theme accent. |
| `ActiveModifiers` | `KeyModifiers?` | `null` | Optional controlled active modifiers. When null, modifiers are driven by real keys and clicked sticky modifiers. |
| `IsClickable` | `bool` | `true` | Whether keys can be clicked and focused. Real presses still light them when false. |
| `IsDisabled` | `bool` | `false` | Disables pointer and keyboard interaction and dims the keyboard to 50% opacity. |
| `KeySize` | `double?` | `null` | Largest key unit in px when set; keys shrink below it to fit. When null, keys grow up to 54 px. |
| `Label` | `string` | `"Keyboard"` | Accessible name of the board. |
| `Layout` | `KeycapLayout` | `KeycapLayout.Compact` | The built-in board: a compact 60% board (default) or letters only. Rows replaces it when non-empty. |
| `MaxBoardWidth` | `double` | `760` | Maximum board width in px (defaults to 760 px). |
| `MaxLength` | `int` | `280` | The longest text kept; older characters drop off the start. 0 or less keeps everything. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override (defaults to theme MotionLevel). |
| `Placeholder` | `string` | `"Type something"` | Shown in the text area while the text is empty. |
| `Platform` | `KeycapPlatform` | `KeycapPlatform.Mac` | Which labels the modifier keys of the compact board carry, and in which order they sit. |
| `Shortcut` | `string?` | `null` | The shortcut to light up in the accent, such as "Ctrl+Shift+P" or "⌘K". Null or empty lights up nothing. |
| `ShowsFunctionRow` | `bool` | `false` | Whether the compact board has a row of Esc and F1 to F12 on top. |
| `ShowsText` | `bool` | `true` | Whether the text area above the board is shown. Turn it off when you show Value yourself. |
| `Tracking` | `KeycapTracking` | `KeycapTracking.WhenFocused` | Which real key presses the keyboard hears: none, presses while focused (default), or every press in the window. |
| `Value` | `string?` | `null` | Optional controlled typed text. When null, the keyboard manages its own value starting empty. |
| `Bindings` | `IReadOnlyList<KeycapBinding>?` | `null` | Shortcuts whose labels print small on their keys while their modifiers are held. |
| `Rows` | `IReadOnlyList<KeycapRow>?` | `null` | Custom rows that replace Layout, top first, such as a single row "g o ! backspace" for a macro pad. |
| `ControllerRef` | `Action<KeycapKeyboard>?` | `null` | Optional controller callback invoked with this instance when mounted. |
| `OnActiveModifiersChanged` | `Action<KeyModifiers>?` | `null` | Raised whenever the effective active modifiers change. |
| `OnKeyInvoked` | `Action<string>?` | `null` | Raised with the invoked key name when a non-modifier key is activated. |
| `OnKeyInvokedDetail` | `Action<KeycapKeyInvokedEventArgs>?` | `null` | Raised with detailed key, modifier, and matching binding info when a non-modifier key is activated. |
| `OnValueChanged` | `Action<string>?` | `null` | Raised with the new typed text whenever the value changes. |
| `OnValueChangedDetail` | `Action<KeycapKeyboardValueChangedEventArgs>?` | `null` | Raised with old and new text whenever the value changes. |
| `Class` | `string?` | `null` | Optional CSS classes appended to the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentModifiers` | `KeyModifiers` | `not extracted` | Read-only current modifiers state exposed by the component. |
| `CurrentValue` | `string` | `not extracted` | Read-only current value state exposed by the component. |
| `IsMac` | `bool` | `not extracted` | Read-only is mac state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `KeycapBinding` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Gesture` | `string?` | `—` | The shortcut, such as "Ctrl+S", "Cmd+Shift+P" or "⌘K". A key with no modifiers shows when none are held. |
| `Label` | `string?` | `—` | What the shortcut does, in a word or two, printed small on its key. |
| `Modifiers` | `KeyModifiers` | `—` | The modifiers held with it. |
| `Key` | `PhysicalKey` | `—` | The key, by its place on a US keyboard (Unknown for a custom key with no place on it). |

### `KeycapKeyInvokedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `PhysicalKey` | `—` | The key, by its place on a US keyboard (Unknown for a custom key with no place on it). |
| `KeyName` | `string` | `—` | The key as it is printed or read: "K", "Return", "Space". |
| `Modifiers` | `KeyModifiers` | `—` | The modifiers held with it. |
| `Binding` | `KeycapBinding?` | `—` | The shortcut in Bindings that the key and modifiers make, or null. |

### `KeycapKeyboardValueChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldValue` | `string` | `—` | The text before the change. |
| `NewValue` | `string` | `—` | The text after the change. |

### `KeycapLayout` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Compact` | `0` | A 60% board: numbers, letters, punctuation, Delete, Tab, Caps, Return, both Shifts and the modifiers (default). |
| `Letters` | `1` | Three rows of letters with Shift and Delete, and a space bar. |

### `KeycapPlatform` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Mac labels on macOS and iOS, Windows labels elsewhere. |
| `Windows` | `1` | ctrl, win and alt, in that order from the left. |
| `Mac` | `2` | ctrl, opt and cmd, in that order from the left. |

### `KeycapRow` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Keys` | `string?` | `—` | The keys, left to right, separated by spaces: single characters, or "space", "backspace", "enter", "shift", "tab" and "caps". Unknown words are skipped. |
| `IsEnabled` | `bool` | `—` | Whether the row's keys can be pressed with the pointer or by keyboard focus. Real key presses still light them. |
| `IsVisible` | `bool` | `—` | Whether the row is shown. A hidden row takes no space and its keys do not light up. |

### `KeycapTracking` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | None: the keyboard only reacts to the pointer, to Tab and Enter/Space on a key, and to Shortcut. |
| `WhenFocused` | `1` | Presses while the keyboard or one of its keys has keyboard focus (default). |
| `Window` | `2` | Every press in the window, wherever the focus is. Presses are watched, never taken: a press meant for a text field still lights its key but types nothing, and shortcuts with Ctrl, Alt or the Command key pass through untouched. |

## Related

- [Code magic move](/arc/code-magic-move): Keynote-style Magic Move token diff animator for code slides.
- [Sand text](/arc/sand-text): Particle-dispersing kinetic sand typography canvas.
- [Typewriter terminal](/arc/typewriter-terminal): Scripted streaming typewriter CLI playback block.

## Source

- `src/AwA.Arc.Special.Motion/Type/KeycapKeyboard.cs`
- NuGet package: `AwAUI.Arc.Special`
