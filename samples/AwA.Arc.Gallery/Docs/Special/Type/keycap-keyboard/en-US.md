---
title: "Keycap keyboard"
summary: "Sculpted mechanical keycaps that sink and glow as you type or click, with an optional live text display and shortcut overlays."
---

<Demo name="KeycapKeyboard" />

## When to use

`KeycapKeyboard` renders an interactive board of sculpted 3D mechanical keycaps with an optional live typed-text display above it. Physical keyboard presses and pointer or keyboard activations press each matching keycap into its housing, illuminate a soft under-key glow on the plate, and append characters to `Value`. Out of the box it provides a compact 60% US layout or a letters-only board, and also accepts custom `Rows` for specialized macro pads and shortcut cheat sheets.

- **Interactive hero sections and empty states** for keyboard-first productivity tools, IDEs, and command launchers.
- **Shortcut onboarding and command discovery** that highlights a target combination (`Shortcut`) and shows contextual action labels (`Bindings`) on keys as modifiers are held.
- **Compact macro pads** built from a single or multi-row `Rows` definition with custom labels and external state binding.

## When not to use

- **Real form or password text input**: `KeycapKeyboard` is a visual showcase and teaching control rather than a general editor; use [Input](/arc/input) for actual user entry and never enable window-wide tracking alongside sensitive fields.
- **Interactive shortcut capture**: use [Shortcut recorder](/arc/shortcut-recorder) when users need to record and save custom key combinations.
- **Scripted CLI demonstrations**: use [Typewriter terminal](/arc/typewriter-terminal) when playing back commands and terminal output without user typing.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<KeycapKeyboard Tracking="KeycapTracking.Window"
                Placeholder="Press any key to try it"
                MaxBoardWidth="760" />
```

### C#

```csharp
using AwA.Arc.Special;

var keyboard = new KeycapKeyboard
{
    Layout = KeycapLayout.Compact,
    Tracking = KeycapTracking.Window,
    Placeholder = "Press any key to try it",
    Shortcut = "Ctrl+Shift+P",
    Bindings =
    [
        new("Ctrl+C", "Copy"),
        new("Ctrl+V", "Paste"),
        new("Ctrl+S", "Save"),
    ],
    OnKeyInvokedDetail = args => Console.WriteLine($"{args.KeyName} ({args.Modifiers})"),
    OnValueChanged = text => Console.WriteLine($"Typed: {text}"),
};
```

### Layouts and custom rows

- **Compact 60% (`KeycapLayout.Compact`)**: Default layout including numbers, letters, punctuation, Delete, Tab, Caps, Return (accent key), both Shifts, and modifier keys. Set `ShowsFunctionRow="true"` to add `Esc` and `F1`–`F12` across the top, and `Platform` (`Mac`, `Windows`, or `Auto`) to choose modifier order and legends (`ctrl/opt/cmd` vs `ctrl/win/alt`).
- **Letters (`KeycapLayout.Letters`)**: Three rows of letters with Shift, Delete, and an accented Space bar.
- **Custom macro rows (`Rows`)**: Providing a non-empty `IReadOnlyList<KeycapRow>` replaces `Layout`. Write space-separated tokens per row—single characters or `"space"`, `"backspace"`, `"enter"`, `"shift"`, `"tab"`, and `"caps"`. Set `ShowsText="false"` when displaying `CurrentValue` elsewhere in your own UI.

### Tracking, shortcuts, and bindings

- **Key tracking (`Tracking`)**: `WhenFocused` (default) listens while the text area or any keycap has focus; `Window` watches `PreviewKeyDown` across the `UIRoot` while skipping text input fields (`InputElement`) and passing through `Ctrl`/`Alt`/`Meta` shortcuts untouched; `None` limits activation to pointer clicks, `Tab` + `Enter`/`Space`, and `Shortcut` highlighting.
- **Shortcuts and contextual bindings**: `Shortcut` highlights a combination (for example `"Ctrl+Shift+P"` or `"⌘K"`) in the accent color. `Bindings` maps `KeycapBinding(gesture, label)` entries onto keycaps whenever the currently held `ActiveModifiers` match; when bindings are present, clicking a modifier latches it until the next key press.
- **Controlled and imperative API**: Bind `Value` and `ActiveModifiers` for controlled state, or use `Invoke(PhysicalKey)` and `Clear()` imperatively. Caps match physical US key positions (`PhysicalKey`) so any OS layout lights the matching physical cap while typing the system character.

### Anatomy and states

1. **Text display overlay (`arc-keycap-keyboard-text`)**: Optional read-only two-line text area (`ShowsText`) with wheel scrolling, blinking idle caret, and placeholder text.
2. **Board plate and keycaps (`arc-keycap-keyboard-surface`)**: `DrawingSurface` painting the recessed plate, housing shadows, sculpted keycap walls/faces, corner/center legends, under-key glows, and binding subtitles.
3. **Hit-target overlay (`arc-keycap-keyboard-key`)**: Transparent positioned `<button>` overlays matching each keycap rectangle for pointer capture, hover, and keyboard focus.
4. **Disabled & non-clickable states**: `IsDisabled="true"` suppresses pointer and keyboard activation and dims the board to 50% opacity; `IsClickable="false"` disables clicking and focusing individual keys while real presses still illuminate them.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Keycap travel and glow**: Pressing a keycap sinks it `92%` of its travel distance (`50%` when latched as a sticky modifier) in `35 ms` and rebounds in `200 ms`. A soft under-key plate glow illuminates immediately and fades over `700 ms`, while the press tint fades over `600 ms` and the legend highlight over `400 ms`.
- **Typing display**: Newly typed characters appear with a `150 ms` blur-fade arrival (`2 px` initial blur). The caret remains solid while typing and resumes blinking (`530 ms` half-period) after `600 ms` idle.
- **Board morphing**: Switching between `Layout` options or `Rows` morphs the plate dimensions on a critically damped spring (`440 ms`) while new key rows crossfade in over `200 ms`.
- **`MotionLevel` support**: Honors `MotionLevel` or `ArcThemeManager.MotionLevel`: **Full** plays all travel, glow, arrival, and plate morph animations; **Reduced** removes physical key travel and morphs while updating glow, tint, and legends immediately; **Off** snaps all key and layout changes instantaneously.

## Accessibility and keyboard

- **Semantic roles**: The root element exposes `role="group"` with `aria-label` set to `Label` (`"Keyboard"` by default). The text display overlay exposes `role="textbox"`, `aria-readonly="true"`, and `aria-label="Text typed so far"`, while the visual `DrawingSurface` is marked `aria-hidden="true"`.
- **Focusable keycaps**: Every enabled keycap renders a native `<button>` with `aria-label` set to its accessible name (e.g. `"Space"`, `"Delete"`, `"Return"`, `"Shift"`, or character legend). Keyboard focus draws a `2 px` focus ring around the focused cap or text area; pointer focus draws none.

### Keyboard interaction

| Key | Action |
| --- | --- |
| Printable keys | Appends the character to `Value` (applying latched `Shift` if active) and depresses the matching physical keycap while held. |
| `Backspace` | Deletes the trailing character or surrogate pair from `Value`. |
| `Enter` | Inserts a newline into `Value` when focused on the board or text display. |
| `Tab` | Moves keyboard focus through the text overlay and clickable keycaps (still lights the `Tab` cap). |
| `Enter` / `Space` (on focused keycap) | Activates the focused keycap button, including latching sticky modifiers. |

## Responsive and performance notes

- **Proportional unit scaling**: Every dimension (gaps, travel, corner radii, and legend sizes) derives from one computed key unit that grows up to `54 px` (or `KeySize` if lower) within `MaxBoardWidth` (`760 px` default) so the widest row always fits cleanly.
- **Zero-rebuild frame loop**: Keycap travel, glow decay, text arrival fades, and plate morphs run inside an imperative `UIClock` frame loop calling `InvalidatePaint` without rebuilding component nodes.

## API reference

Public properties, callbacks, and methods on `KeycapKeyboard` (inherits `AwAUI.UI.Component`):

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional accent override for the accent key, glow, press tint, and caret. |
| `ActiveModifiers` | `KeyModifiers?` | `null` | Optional controlled active modifiers. When `null`, driven by physical keys and latched clicks. |
| `IsClickable` | `bool` | `true` | Whether keys can be clicked and focused. Real presses still light them when `false`. |
| `IsDisabled` | `bool` | `false` | Disables pointer and keyboard interaction and dims the keyboard to 50% opacity. |
| `KeySize` | `double?` | `null` | Maximum key unit in logical px; keys shrink below it to fit (defaults up to `54 px`). |
| `Label` | `string` | `"Keyboard"` | Accessible name of the board. |
| `Layout` | `KeycapLayout` | `KeycapLayout.Compact` | Built-in board layout (`Compact` 60% or `Letters`). Overridden when `Rows` is non-empty. |
| `MaxBoardWidth` | `double` | `760` | Maximum board width in logical px. |
| `MaxLength` | `int` | `280` | Maximum typed text length kept; older characters drop off the start (`<= 0` keeps all). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion override (defaults to theme `MotionLevel`). |
| `Placeholder` | `string` | `"Type something"` | Shown in the text display while `CurrentValue` is empty. |
| `Platform` | `KeycapPlatform` | `KeycapPlatform.Mac` | Modifier key labels and ordering (`Mac`, `Windows`, or `Auto`). |
| `Shortcut` | `string?` | `null` | Shortcut combination to highlight in the accent color (e.g. `"Ctrl+Shift+P"` or `"⌘K"`). |
| `ShowsFunctionRow` | `bool` | `false` | Prepends `Esc` and `F1`–`F12` above the compact board. |
| `ShowsText` | `bool` | `true` | Shows the read-only typed text area above the board. |
| `Tracking` | `KeycapTracking` | `KeycapTracking.WhenFocused` | Real keyboard listening scope (`None`, `WhenFocused`, or `Window`). |
| `Value` | `string?` | `null` | Optional controlled typed text. When `null`, the keyboard manages its own value. |
| `Bindings` | `IReadOnlyList<KeycapBinding>?` | `null` | Shortcuts whose labels print small on matching keys while their modifiers are held. |
| `Rows` | `IReadOnlyList<KeycapRow>?` | `null` | Custom space-delimited key rows replacing `Layout`. |
| `ControllerRef` | `Action<KeycapKeyboard>?` | `null` | Optional callback invoked with this instance on mount. |
| `OnActiveModifiersChanged` | `Action<KeyModifiers>?` | `null` | Raised whenever the effective active modifiers change. |
| `OnKeyInvoked` | `Action<string>?` | `null` | Raised with the invoked key name when a non-modifier key is activated. |
| `OnKeyInvokedDetail` | `Action<KeycapKeyInvokedEventArgs>?` | `null` | Raised with physical key, modifiers, and matching `KeycapBinding` when activated. |
| `OnValueChanged` | `Action<string>?` | `null` | Raised with the new typed text whenever the value changes. |
| `OnValueChangedDetail` | `Action<KeycapKeyboardValueChangedEventArgs>?` | `null` | Raised with `OldValue` and `NewValue` whenever the value changes. |
| `Class` | `string?` | `null` | Optional CSS classes appended to the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentModifiers` | `KeyModifiers` | `KeyModifiers.None` | Read-only effective active modifiers (`ActiveModifiers ?? (_sticky \| _physical)`). |
| `CurrentValue` | `string` | `""` | Read-only coerced typed text currently displayed. |
| `IsMac` | `bool` | `true` | Read-only indicator of whether Mac modifier labels (`ctrl`, `opt`, `cmd`) are active. |
| `Invoke(PhysicalKey key)` | `void` | `—` | Programmatically presses a key as a click would (latches modifiers or types/invokes). |
| `Clear()` | `void` | `—` | Clears the typed text and raises change callbacks. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring travel, glow decay, text arrival blurs, and plate morphing. |
| `Reduced` | `1` | Suppresses physical key travel and plate morphing while keeping instant visual feedback. |
| `Off` | `2` | Disables motion and snaps every state transition immediately. |

### `KeycapBinding` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Gesture` | `string?` | `null` | Shortcut string such as `"Ctrl+S"`, `"Cmd+Shift+P"`, or `"⌘K"`. |
| `Label` | `string?` | `null` | Short action label printed small on the target key while its modifiers are active. |
| `Modifiers` | `KeyModifiers` | `KeyModifiers.None` | Parsed modifier flags required by `Gesture`. |
| `Key` | `PhysicalKey` | `PhysicalKey.Unknown` | Parsed US physical key position of `Gesture`. |

### `KeycapKeyInvokedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `PhysicalKey` | `—` | Physical key position on a US keyboard (`PhysicalKey.Unknown` for unmapped custom keys). |
| `KeyName` | `string` | `—` | Display name of the invoked key (for example `"K"`, `"Return"`, `"Space"`). |
| `Modifiers` | `KeyModifiers` | `—` | Modifiers active when the key was invoked. |
| `Binding` | `KeycapBinding?` | `null` | Matching entry from `Bindings` for `Key` and `Modifiers`, if any. |

### `KeycapKeyboardValueChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldValue` | `string` | `—` | Typed text prior to the change. |
| `NewValue` | `string` | `—` | Typed text after the change and `MaxLength` coercion. |

### `KeycapLayout` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Compact` | `0` | 60% US layout with numbers, letters, punctuation, Delete, Tab, Caps, Return, Shifts, and modifiers. |
| `Letters` | `1` | Three rows of letters with Shift, Delete, and an accented Space bar. |

### `KeycapPlatform` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Uses Mac labels on macOS/iOS and Windows labels elsewhere. |
| `Windows` | `1` | Renders `ctrl`, `win`, and `alt` from left to right. |
| `Mac` | `2` | Renders `ctrl`, `opt`, and `cmd` from left to right. |

### `KeycapRow` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Keys` | `string?` | `null` | Space-separated key tokens: single characters or `"space"`, `"backspace"`, `"enter"`, `"shift"`, `"tab"`, `"caps"`. |
| `IsEnabled` | `bool` | `true` | Whether keys in this row can be clicked or keyboard-focused (physical presses still light them). |
| `IsVisible` | `bool` | `true` | Whether the row is laid out and illuminated. |

### `KeycapTracking` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Only responds to pointer clicks, `Tab` + `Enter`/`Space`, and `Shortcut` highlighting. |
| `WhenFocused` | `1` | Mirrors real key presses while the text display or any keycap has keyboard focus. |
| `Window` | `2` | Mirrors every key press in the window except inside text inputs (`InputElement`) and system shortcuts. |

## Related

- [Code magic move](/arc/code-magic-move): Keynote-style Magic Move token diff animator for code slides.
- [Shortcut recorder](/arc/shortcut-recorder): Dedicated control for capturing and saving user-defined keyboard shortcuts.
- [Kbd](/arc/kbd): Inline static keyboard keycap badge for documentation and menus.
- [Sand text](/arc/sand-text): Particle-dispersing kinetic sand typography canvas.
- [Typewriter terminal](/arc/typewriter-terminal): Scripted streaming typewriter CLI playback block.

## Source

- `src/AwA.Arc.Special.Motion/Type/KeycapKeyboard.cs`
- NuGet package: `AwAUI.Arc.Special`
