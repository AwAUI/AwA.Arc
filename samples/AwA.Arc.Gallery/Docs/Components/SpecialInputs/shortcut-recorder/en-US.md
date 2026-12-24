---
title: "Shortcut recorder"
summary: "Click-to-record keyboard shortcut pill with platform-aware keycap badges, live held-modifier preview, conflict resolution, and reserved-key warnings."
---

<Demo name="Interactive ShortcutRecorder" />

## When to use

`ShortcutRecorder` lets users assign a keyboard shortcut by pressing the physical key combination rather than typing shortcut strings manually. It renders live platform-specific keycaps (macOS glyphs `⌃ ⌥ ⇧ ⌘` or Windows/Linux labels `Ctrl Alt Shift Win`), validates modifier requirements, checks against existing `Bindings` and OS/browser reserved shortcuts, and offers inline `"Use anyway"` / `"Cancel"` resolution plus a `"Reset"` button to restore `ResetValue` / `ResetShortcut`.

- **Application keybinding preferences**: let users remap `"Command palette"` or `"Open file"` in settings pages while detecting collisions with other commands via `Bindings` and unbinding replaced actions via `OnValueChanged.Replaced`.
- **Developer tools, IDEs, and query consoles**: capture physical chords (`KeyGesture`) consistently across keyboard layouts (for example `⌥K` records `Alt+K` via `PhysicalKey`) and match events at runtime with `ShortcutFormatter.Matches`.
- **Live cheatsheets and help dialogs**: display stored `Value` gestures with `FormattedShortcut` (`"⌘⇧K"` / `"Ctrl+Shift+K"`) or `SpokenShortcut` (`"Command Shift K"`).
- **Restore-to-default workflows**: supply `ResetValue` or `ResetShortcut` so customized bindings show a one-click reset action when they diverge from the default.

## When not to use

- **Read-only shortcut badges in menus or tooltips**: use [Kbd](/arc/kbd) to display static keycap hints that users cannot edit.
- **Executing commands by name**: use [Command palette](/arc/command-palette) when users search and trigger actions without rebinding keys.
- **Touch-only interfaces**: physical modifier chords cannot be pressed on touch-only screens; provide buttons or [Select](/arc/select) instead.
- **Plain text labels or macro names**: use [Input](/arc/input) or [Search field](/arc/search-field) for free-form text entry.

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

<ShortcutRecorder Label="Command palette"
                  DefaultShortcut="mod+k"
                  ResetShortcut="mod+k"
                  Description="Opens the command palette from any screen." />
```

### C# component

```csharp
using AwA.Arc;

var platform = ShortcutFormatter.CurrentPlatform;

var recorder = new ShortcutRecorder
{
    Label = "Global search",
    Value = ShortcutFormatter.Parse("mod+shift+f", platform),
    ResetValue = ShortcutFormatter.Parse("mod+shift+f", platform),
    Bindings =
    [
        new ShortcutBinding("mod+k", "Command palette", platform),
        new ShortcutBinding("mod+s", "Save", platform),
    ],
    OnValueChanged = change =>
    {
        if (change.Replaced is { } replaced)
        {
            Console.WriteLine($"Reassigned from {replaced.Label} to {change.NewShortcut}");
        }
    },
};
```

### Anatomy

1. **Field label** (`data-slot="arc-shortcut-label"`): optional visible label above the frame; set `IsLabelVisible="false"` to keep it exclusively for screen readers.
2. **Recorder frame** (`data-slot="arc-shortcut-recorder"`): rounded field shell highlighting with an accent focus ring while recording and a warning border during pending conflicts.
3. **Recording pill & live keycaps**: focusable button surface displaying the pulsing recording indicator dot + `RecordingPlaceholder` (`"Press keys"`), live held-modifier keycaps while building a chord, committed platform keycaps, or `Placeholder` (`"Record shortcut"`).
4. **Reset & Clear actions**: trailing icon buttons (`data-slot="arc-shortcut-reset"` and `data-slot="arc-shortcut-clear"`) shown when not recording and when the value differs from `ResetValue` or is non-null.
5. **Message row** (`data-slot="arc-shortcut-message"`): single-slot status row beneath the frame prioritized in order: pending conflict (with warning dot, `UseAnywayText`, and `CancelText` buttons), modifier nudge, `RecordingHint`, or `Description`.

### Coordinated keybindings & conflict resolution

Pass active app shortcuts in `Bindings`. When a user records a chord already claimed by another command—or a browser/OS reserved chord like `mod+W`, `mod+C`, or `mod+V` when `IsReservedWarningEnabled="true"`—the recorder enters a pending conflict state, shakes the frame, and renders inline `"Use anyway"` and `"Cancel"` buttons. Confirming `"Use anyway"` commits the gesture and passes the displaced `ShortcutBinding` in `OnValueChanged.Replaced` so your settings store can clear the old binding.

<Demo name="Keybindings settings studio" />

### Platform keycap conventions & modifier rules

`Platform` controls keycap formatting and how `"mod"` resolves (`ShortcutPlatform.Mac` renders `⌃ ⌥ ⇧ ⌘` glyphs and maps `mod` to `Meta`/Command; `ShortcutPlatform.Other` renders `Ctrl Alt Shift Win` labels and maps `mod` to `Control`). Leaving `Platform` as `null` auto-detects the host OS via `ShortcutFormatter.CurrentPlatform`. Set `IsModifierRequired="false"` when single-key shortcuts are permitted (function keys `F1–F24` are always allowed).

<Demo name="Platform keycap conventions" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root wrapper, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `OnReady` provides the mounted `ShortcutRecorder` instance for programmatic calls (`StartRecording()`, `StopRecording()`, `Clear()`, `Reset()`, `ConfirmConflict()`, `CancelConflict()`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Recording dot pulse, staggered pop-in & refusal shake**: driven imperatively via `ShortcutRecorderAnimator` and `SetStyleOverride` / `SetVisualOverride` with zero per-frame DOM rebuilds and zero idle timers when settled or unmounted.
- **Settle hold**: after committing a shortcut, `IsSettled` stays active for 700 ms (`SettleHoldMs`) in `Full` and `Reduced` motion before settling cleanly.
- **Motion levels**: honors `MotionLevel` override or `ArcThemeManager.MotionLevel`: **Full** plays the breathing dot pulse, 35 ms staggered keycap pop-in, and spring refusal shake; **Reduced** omits spatial shakes/stagger and uses subtle fades; **Off** snaps immediately with zero timers.

## Accessibility and keyboard

- **ARIA attributes & live announcements**: exposes `aria-pressed` while recording, `aria-label` combining `Label` and `SpokenShortcut`, `aria-description` for the active message row, and a visually hidden `aria-live="polite"` (`aria-atomic="true"`) live region (`data-slot="arc-shortcut-live"`) announcing recording start/cancel, assigned shortcuts, modifier nudges, and conflicts.
- **Hidden label support**: set `IsLabelVisible="false"` when a table column or heading already labels the action visually while preserving the accessible name.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` (idle) | Focuses and starts recording a new key combination. |
| Modifier + key (recording) | Records the chord by `PhysicalKey`, resolves conflicts/reserved warnings, and commits or prompts. |
| `Escape` (recording) | Cancels recording and keeps the previous shortcut. |
| `Backspace` / `Delete` | Clears the current shortcut (both while recording and when focused while idle). |
| `Tab` / `Shift+Tab` | Stops recording without capturing `Tab` and moves focus to the next control (or into conflict action buttons). |

## API reference

Public properties, callbacks, and inspection members on `ShortcutRecorder`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CancelText` | `string` | `"Cancel"` | Conflict action label that keeps the previous shortcut. |
| `ClearText` | `string` | `"Clear shortcut"` | Accessible name of the clear icon button. |
| `DefaultShortcut` | `string` | `""` | Initial shortcut string when uncontrolled. |
| `DefaultValue` | `KeyGesture?` | `null` | Initial typed `KeyGesture` when uncontrolled. |
| `Description` | `string?` | `null` | Helper copy under the field shown when no recording hint, nudge, or conflict is active. |
| `Disabled` | `bool` | `false` | Disables interaction and recording. |
| `IsLabelVisible` | `bool` | `true` | When false, hides the visible label while keeping it for assistive technology. |
| `IsModifierRequired` | `bool` | `true` | Requires `⌘`, `Ctrl`, or `⌥`/`Alt` (`F1–F24` are always allowed). |
| `IsReservedWarningEnabled` | `bool` | `true` | Warns on browser/system reserved shortcuts (`mod+W`, `mod+C`, `mod+V`, etc.). |
| `Label` | `string?` | `null` | Optional field label and accessible name prefix. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion override (`Full`, `Reduced`, `Off`). |
| `Placeholder` | `string?` | `"Record shortcut"` | Prompt shown while no shortcut is assigned. |
| `Platform` | `ShortcutPlatform?` | `null` | Overrides keycap conventions (`Mac` vs `Other`); `null` auto-detects host OS. |
| `RecordingHint` | `string` | `"Esc to cancel, Backspace to clear"` | Helper message shown under the field while recording. |
| `RecordingPlaceholder` | `string` | `"Press keys"` | Prompt shown while recording before a modifier key is pressed. |
| `ResetShortcut` | `string?` | `null` | Convenience string counterpart to `ResetValue` (e.g. `"mod+k"`). |
| `ResetValue` | `KeyGesture?` | `null` | Default gesture restored by the Reset button. |
| `Shortcut` | `string?` | `null` | Backward-compatible controlled shortcut string (e.g. `"Cmd+K"`). |
| `UseAnywayText` | `string` | `"Use anyway"` | Conflict action label that accepts the conflicting shortcut. |
| `Value` | `KeyGesture?` | `null` | Controlled typed shortcut gesture. |
| `Bindings` | `IReadOnlyList<ShortcutBinding>?` | `null` | Shortcuts already in use; recording one prompts `Use anyway` / `Cancel`. |
| `OnReady` | `Action<ShortcutRecorder>?` | `null` | Optional callback invoked once the component instance is mounted and ready. |
| `OnValueChanged` | `Action<ShortcutRecorderValueChange>?` | `null` | Rich change callback providing `OldValue`, `NewValue`, canonical strings, and `Replaced` binding. |
| `ShortcutChanged` | `Action<string>?` | `null` | Callback invoked with canonical shortcut string (`""` when cleared). |
| `ValueChanged` | `Action<KeyGesture?>?` | `null` | Callback invoked when the recorded `KeyGesture` changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCaps` | `IReadOnlyList<ShortcutKeyCap>` | `not extracted` | Read-only keycaps currently displayed (live modifiers, pending conflict, or current value). |
| `CurrentGesture` | `KeyGesture?` | `not extracted` | Read-only currently recorded `KeyGesture`. |
| `CurrentShortcut` | `string` | `not extracted` | Read-only canonical shortcut string (empty when cleared). |
| `EffectivePlatform` | `ShortcutPlatform` | `not extracted` | Read-only active `ShortcutPlatform` (`Platform` or detected host). |
| `FormattedShortcut` | `string` | `not extracted` | Read-only platform-formatted display string (e.g. `"⌘⇧K"` or `"Ctrl+Shift+K"`). |
| `HasPendingConflict` | `bool` | `not extracted` | Read-only flag indicating whether a conflict awaits `Use anyway` or `Cancel`. |
| `IsBreathing` | `bool` | `not extracted` | Read-only flag indicating whether the recording indicator dot is pulsing. |
| `IsRecording` | `bool` | `not extracted` | Read-only flag indicating whether the recorder is actively listening for keys. |
| `IsSettled` | `bool` | `not extracted` | Read-only flag true during the 700 ms post-commit hold. |
| `IsShaking` | `bool` | `not extracted` | Read-only flag indicating whether a refusal shake spring is running. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only most recent live-region announcement text. |
| `MessageText` | `string?` | `not extracted` | Read-only active message text displayed beneath the frame. |
| `Palette` | `ShortcutRecorderPalette` | `not extracted` | Read-only resolved Light/Dark OKLCH palette. |
| `SpokenShortcut` | `string` | `not extracted` | Read-only spoken accessibility string (e.g. `"Command Shift K"`). |
| `SubtreeStats` | `ShortcutRecorderSubtreeStats` | `not extracted` | Read-only performance and animation telemetry snapshot. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, breathing indicator dot, and staggered keycap pop-in. |
| `Reduced` | `1` | Reduced motion: quick fades without spatial shakes or staggered pop-in. |
| `Off` | `2` | Motion disabled: immediate state transitions with zero animation timers. |

### `ShortcutBinding` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Gesture` | `KeyGesture?` | `null` | The bound key combination. |
| `Label` | `string` | `""` | Action name shown in conflict messages (e.g. `"Already used by Save"`). |

### `ShortcutKeyCap` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Visible glyph or key name rendered on the cap (`"⌘"`, `"Ctrl"`, `"K"`). |
| `Id` | `string` | `—` | Stable physical key identifier (`"meta"`, `"ctrl"`, `"k"`, `"enter"`). |
| `Spoken` | `string` | `—` | Spoken key name read by assistive technology (`"Command"`, `"Control"`, `"K"`). |

### `ShortcutPlatform` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Mac` | `0` | Apple keyboards: `⌃ ⌥ ⇧ ⌘` glyphs, with `"mod"` mapped to Command (`Meta`). |
| `Other` | `1` | Windows/Linux keyboards: `Ctrl Alt Shift Win` labels, with `"mod"` mapped to `Control`. |

### `ShortcutRecorderPalette` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsDark` | `bool` | `—` | Indicates whether the resolved theme palette is dark mode. |
| `Foreground` | `Color` | `—` | Primary text and focus outline color. |
| `TextSecondary` | `Color` | `—` | Secondary label and action icon color. |
| `TextMuted` | `Color` | `—` | Muted placeholder and helper hint color. |
| `Surface` | `Color` | `—` | Resting recorder frame background color. |
| `SurfaceRaised` | `Color` | `—` | Elevated surface color. |
| `SurfaceMuted` | `Color` | `—` | Muted surface used for disabled states. |
| `Border` | `Color` | `—` | Resting frame border color. |
| `BorderStrong` | `Color` | `—` | Hovered or active frame border color. |
| `Accent` | `Color` | `—` | Accent color for recording focus rings and indicator dot. |
| `AccentSubtle` | `Color` | `—` | Subtle accent tint applied to the recording surface. |
| `AccentStrong` | `Color` | `—` | High-contrast accent color. |
| `Warning` | `Color` | `—` | Semantic warning color used for conflicts and nudges. |
| `KeyCapEdge` | `Color` | `—` | Resting border edge color of keycaps. |
| `KeyCapFill` | `Color` | `—` | Resting background fill of keycaps. |
| `KeyCapInk` | `Color` | `—` | Resting text/glyph color of keycaps. |
| `KeyCapPressedEdge` | `Color` | `—` | Active/pressed keycap border color during live modifier preview. |
| `KeyCapPressedFill` | `Color` | `—` | Active/pressed keycap background fill during live preview. |
| `KeyCapPressedInk` | `Color` | `—` | Active/pressed keycap text/glyph color. |
| `KeyCapWarningEdge` | `Color` | `—` | Keycap border color highlighted during a pending conflict. |

### `ShortcutRecorderSubtreeStats` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveKeyCaps` | `int` | `—` | Number of keycap badges currently displayed. |
| `IsRecording` | `bool` | `—` | Whether the recorder is actively listening for key combinations. |
| `HasPendingConflict` | `bool` | `—` | Whether a binding or reserved-key conflict awaits user confirmation. |
| `ActiveAnimationTimers` | `int` | `—` | Number of active frame or settle timers currently scheduled. |
| `ImperativeFrames` | `int` | `—` | Cumulative imperative animation frames executed without DOM rebuilds. |
| `DomBuilds` | `int` | `—` | Total `Build()` passes executed by the component instance. |

### `ShortcutRecorderValueChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldValue` | `KeyGesture?` | `—` | Previous `KeyGesture`, or `null` if previously unset. |
| `NewValue` | `KeyGesture?` | `—` | Newly committed `KeyGesture`, or `null` if cleared. |
| `OldShortcut` | `string` | `—` | Canonical string representation of `OldValue`. |
| `NewShortcut` | `string` | `—` | Canonical string representation of `NewValue`. |
| `Replaced` | `ShortcutBinding?` | `—` | Existing binding displaced via `"Use anyway"`, or `null` otherwise. |

## Related

- [Kbd](/arc/kbd): Static keyboard keycap badge for displaying non-editable shortcut hints in menus and tooltips.
- [Command palette](/arc/command-palette): Searchable action launcher triggered by keyboard shortcuts.
- [Input](/arc/input): Single-line text field for non-shortcut string settings such as macro names.
- [On-screen keyboard](/arc/on-screen-keyboard): Virtual touch keyboard for kiosks and panels without physical keyboards.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/ShortcutRecorder.cs`
- NuGet package: `AwAUI.Arc`
