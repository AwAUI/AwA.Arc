---
title: "Shortcut recorder"
summary: "Captures keyboard modifier combinations and renders Arc Kbd keycap badges."
---

<Demo name="Interactive ShortcutRecorder" />

## When to use

`ShortcutRecorder` — Captures keyboard modifier combinations and renders Arc Kbd keycap badges.

- Use when you need captures keyboard modifier combinations and renders Arc Kbd keycap badges.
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

### Declarative `.awaui` usage

```xml
<ShortcutRecorder Label="Command palette" DefaultShortcut="mod+k" ResetShortcut="mod+k" />
```

## Examples

### Keybindings settings studio

Multiple coordinated shortcuts sharing a live bindings table. Reassigning one action to another action's shortcut prompts to confirm and automatically unbinds the replaced action via OnValueChanged.Replaced.

<Demo name="Keybindings settings studio" />

### Platform keycap conventions

Compare macOS glyph keycaps (⌃ ⌥ ⇧ ⌘ ↩ ⌫ ⇥) against Windows/Linux text keycaps (Ctrl+Alt+Shift+Win+Enter) side by side.

<Demo name="Platform keycap conventions" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Arc shortcut recorder: interactive click-to-record pill with platform-aware keycaps (macOS `⌃ ⌥ ⇧ ⌘` vs Windows/Linux `Ctrl+Alt+Shift+Win`), live held-modifier preview keycaps lighting up while building a chord, pulsing recording indicator dot, `Escape` cancel, `Backspace`/`Delete` clear, `Tab` exit, reserved/binding conflict validation with refusal shake & inline "Use anyway" / "Cancel" actions, Reset-to-default action, Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.
- All animations (recording dot pulse, refusal shake spring, staggered 35ms keycap pop-in) run imperatively via SetStyleOverride with zero per-frame DOM rebuilds and zero idle timers when not recording, settled, or unmounted.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- **ARIA attributes**: `aria-atomic`, `aria-description`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Performance**: Captures keyboard modifier combinations and renders Arc Kbd keycap badges.

## API reference

Public properties and callbacks on `ShortcutRecorder`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CancelText` | `string` | `"Cancel"` | Conflict action text that keeps the previous shortcut (default `"Cancel"`). |
| `ClearText` | `string` | `"Clear shortcut"` | Accessible name of the clear button (default `"Clear shortcut"`). |
| `DefaultShortcut` | `string` | `""` | Initial shortcut string when uncontrolled. |
| `DefaultValue` | `KeyGesture?` | `null` | Initial typed gesture when uncontrolled. |
| `Description` | `string?` | `null` | Helper copy under the field, shown while no recording hint, nudge, or conflict is active. |
| `Disabled` | `bool` | `false` | Disables interaction and recording. |
| `IsLabelVisible` | `bool` | `true` | When false the label is only read by assistive technology (default true). |
| `IsModifierRequired` | `bool` | `true` | Requires ⌘, Ctrl, or ⌥/Alt (function keys F1–F24 always allowed). |
| `IsReservedWarningEnabled` | `bool` | `true` | Warns on browser/system reserved shortcuts (mod+W, mod+C, mod+V, etc.). |
| `Label` | `string?` | `null` | Optional field label (also prefixes the recorder's accessible name). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides theme motion level (Full, Reduced, Off). |
| `Placeholder` | `string?` | `"Record shortcut"` | Shown while there is no shortcut (default `"Record shortcut"`). |
| `Platform` | `ShortcutPlatform?` | `null` | Overrides keycap conventions (Mac vs Other); null auto-detects. |
| `RecordingHint` | `string` | `"Esc to cancel, Backspace to clear"` | Helper message under the field while recording (default `"Esc to cancel, Backspace to clear"`). |
| `RecordingPlaceholder` | `string` | `"Press keys"` | Shown while recording before a modifier key is held (default `"Press keys"`). |
| `ResetShortcut` | `string?` | `null` | Convenience string counterpart to ResetValue (e.g. `"mod+k"`). |
| `ResetValue` | `KeyGesture?` | `null` | Default gesture restored by the Reset button. |
| `Shortcut` | `string?` | `null` | Backward-compatible controlled shortcut string (e.g. "Cmd+K"). |
| `UseAnywayText` | `string` | `"Use anyway"` | Conflict action text that takes the shortcut (default `"Use anyway"`). |
| `Value` | `KeyGesture?` | `null` | Controlled typed shortcut gesture. |
| `Bindings` | `IReadOnlyList<ShortcutBinding>?` | `null` | Shortcuts already in use; recording one prompts Use anyway / Cancel. |
| `OnReady` | `Action<ShortcutRecorder>?` | `null` | Optional callback invoked once the component instance is mounted and ready. |
| `OnValueChanged` | `Action<ShortcutRecorderValueChange>?` | `null` | Rich change event including OldValue, NewValue, and Replaced binding. |
| `ShortcutChanged` | `Action<string>?` | `null` | Callback invoked with canonical shortcut string (empty when cleared). |
| `ValueChanged` | `Action<KeyGesture?>?` | `null` | Callback invoked when the recorded KeyGesture changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCaps` | `IReadOnlyList<ShortcutKeyCap>` | `not extracted` | Read-only active caps state exposed by the component. |
| `CurrentGesture` | `KeyGesture?` | `not extracted` | Read-only current gesture state exposed by the component. |
| `CurrentShortcut` | `string` | `not extracted` | Read-only current shortcut state exposed by the component. |
| `EffectivePlatform` | `ShortcutPlatform` | `not extracted` | Read-only effective platform state exposed by the component. |
| `FormattedShortcut` | `string` | `not extracted` | Read-only formatted shortcut state exposed by the component. |
| `HasPendingConflict` | `bool` | `not extracted` | Read-only has pending conflict state exposed by the component. |
| `IsBreathing` | `bool` | `not extracted` | Read-only is breathing state exposed by the component. |
| `IsRecording` | `bool` | `not extracted` | Read-only is recording state exposed by the component. |
| `IsSettled` | `bool` | `not extracted` | Read-only is settled state exposed by the component. |
| `IsShaking` | `bool` | `not extracted` | Read-only is shaking state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only last announcement state exposed by the component. |
| `MessageText` | `string?` | `not extracted` | Read-only message text state exposed by the component. |
| `Palette` | `ShortcutRecorderPalette` | `not extracted` | Read-only palette state exposed by the component. |
| `SpokenShortcut` | `string` | `not extracted` | Read-only spoken shortcut state exposed by the component. |
| `SubtreeStats` | `ShortcutRecorderSubtreeStats` | `not extracted` | Read-only subtree stats state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ShortcutBinding` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Gesture` | `KeyGesture?` | `—` | The key combination. |
| `Label` | `string` | `—` | The action it runs, shown in the conflict message ("Already used by Save"). |

### `ShortcutKeyCap` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Spoken` | `string` | `—` | Text data supplied by the consuming application. |

### `ShortcutPlatform` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Mac` | `0` | Apple keyboards: ⌃ ⌥ ⇧ ⌘ glyphs, and "mod" (the command modifier) is Command (Meta). |
| `Other` | `1` | Windows and Linux keyboards: Ctrl Alt Shift Win names, and "mod" is Ctrl (Control). |

### `ShortcutRecorderPalette` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsDark` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Foreground` | `Color` | `—` | Structured data supplied by the consuming application. |
| `TextSecondary` | `Color` | `—` | Structured data supplied by the consuming application. |
| `TextMuted` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Surface` | `Color` | `—` | Structured data supplied by the consuming application. |
| `SurfaceRaised` | `Color` | `—` | Structured data supplied by the consuming application. |
| `SurfaceMuted` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Border` | `Color` | `—` | Structured data supplied by the consuming application. |
| `BorderStrong` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Accent` | `Color` | `—` | Structured data supplied by the consuming application. |
| `AccentSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `AccentStrong` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Warning` | `Color` | `—` | Structured data supplied by the consuming application. |
| `KeyCapEdge` | `Color` | `—` | Structured data supplied by the consuming application. |
| `KeyCapFill` | `Color` | `—` | Structured data supplied by the consuming application. |
| `KeyCapInk` | `Color` | `—` | Structured data supplied by the consuming application. |
| `KeyCapPressedEdge` | `Color` | `—` | Structured data supplied by the consuming application. |
| `KeyCapPressedFill` | `Color` | `—` | Structured data supplied by the consuming application. |
| `KeyCapPressedInk` | `Color` | `—` | Structured data supplied by the consuming application. |
| `KeyCapWarningEdge` | `Color` | `—` | Structured data supplied by the consuming application. |

### `ShortcutRecorderSubtreeStats` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveKeyCaps` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsRecording` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `HasPendingConflict` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ActiveAnimationTimers` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ImperativeFrames` | `int` | `—` | Numeric value supplied by the consuming application. |
| `DomBuilds` | `int` | `—` | Numeric value supplied by the consuming application. |

### `ShortcutRecorderValueChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldValue` | `KeyGesture?` | `—` | Structured data supplied by the consuming application. |
| `NewValue` | `KeyGesture?` | `—` | Structured data supplied by the consuming application. |
| `OldShortcut` | `string` | `—` | Text data supplied by the consuming application. |
| `NewShortcut` | `string` | `—` | Text data supplied by the consuming application. |
| `Replaced` | `ShortcutBinding?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Number field](/arc/number-field): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](/arc/quantity-morph): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Tag input](/arc/tag-input): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Money input](/arc/money-input): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
- [Phone input](/arc/phone-input): International phone input with searchable country picker, national formatting and E.164 output.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/ShortcutRecorder.cs`
- NuGet package: `AwAUI.Arc`
