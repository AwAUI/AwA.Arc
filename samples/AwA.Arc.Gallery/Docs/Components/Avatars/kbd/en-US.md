---
title: "Kbd"
summary: "Keyboard keys and shortcuts drawn as crisp native <kbd> key caps (⌘ on macOS, Ctrl on Windows/Linux), with optional live press-down listening (Listen) and chord triggering (OnTrigger)."
---

<Demo name="Listen for a shortcut" />

## When to use

`Kbd` renders individual keys and multi-key chords inside native `<kbd>` elements resting on a hairline ledge. Setting `Keys="mod+shift+p"` adapts automatically to macOS (`⌘`, `⇧`, `P`) or Windows/Linux (`Ctrl`, `Shift`, `P`), while enabling `Listen="true"` depresses each cap in sync as keys are held anywhere in the window and optionally invokes `OnTrigger`.

- **Menu rows and command palette hints**: display platform-accurate shortcut chords (`"mod+k"`, `"mod+shift+p"`) beside actions without duplicating OS conditional logic.
- **Interactive onboarding and shortcut trainers**: set `Listen="true"` so users see each keycap physically sink onto its ledge as they practice a chord, and run `OnTrigger` when the exact combination matches.
- **Inline prose and hero shortcut callouts**: switch between `ControlSize.Small` (18 px for running text), `ControlSize.Medium` (22 px for menus and lists), and `ControlSize.Large` (28 px for feature callouts).
- **Synced click feedback**: drive `Pressed="true"` briefly after a toolbar button runs by pointer click to reinforce the corresponding keyboard shortcut.

## When not to use

- **Capturing arbitrary user-defined keybindings**: use [Shortcut recorder](/arc/shortcut-recorder) when users must record and persist custom shortcuts.
- **Full interactive visual keyboard layouts**: use [Keycap keyboard](/arc/keycap-keyboard) or [On-screen keyboard](/arc/on-screen-keyboard) for multi-row clickable keyboards.
- **Clickable action triggers**: `Kbd` uses `pointer-events-none` and takes no focus; place it inside a [Button](/arc/button) or menu item rather than using it as a standalone button.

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

### Declarative `.awaui` usage

Use `Keys` with `+`-separated tokens (use `mod` for Command on macOS / Control on PC) or `Text` for a custom verbatim keycap:

```xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-4">
    <Kbd Keys="mod+k" Size="@ControlSize.Medium" />
    <Kbd Keys="shift+k" Listen="true" OnTrigger="@(_ => OpenSearch())" />
    <Kbd Text="Esc" Listen="true" Size="@ControlSize.Small" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var shortcutHint = new Kbd
{
    Keys = "mod+shift+p",
    Platform = KbdPlatform.Auto,
    Size = ControlSize.Medium,
};

var liveChord = new Kbd
{
    Keys = "shift+k",
    Listen = true,
    OnTrigger = _ => TriggerCommandPalette(),
};
```

## Examples

### Platform conventions

Override `Platform` to `KbdPlatform.Mac` or `KbdPlatform.Pc` when documenting platform-specific documentation side by side (`Auto` follows `Shortcuts.UseMacConventions`).

<Demo name="Platform conventions" />

## Anatomy and states

1. **Outer `<kbd>` shell** (`data-platform`, `data-pressed`): single cap for 1-key or `Text` shortcuts, or `inline-flex flex-nowrap items-baseline gap-[3px]` wrapper containing one nested `<kbd>` (`data-slot="arc-kbd-cap"`) per token in a chord.
2. **Visual glyph & spoken label**: each token renders a visible `<span aria-hidden="true">` symbol (such as `⌘`, `⌥`, `⇧`, `↵`, or `Ctrl`) paired with an `sr-only` spoken name (`"Command"`, `"Shift"`, `"Return"`).
3. **Hairline ledge & pressed state**: resting caps cast a `1 px` (`Small`/`Medium`) or `2 px` (`Large`) `--arc-border-strong` bottom ledge; when `Pressed` or held under `Listen`, the cap translates down onto the ledge and darkens its face slightly.

### Variants and sizes

| Size | Cap height / min-width | Radius | Font size | Ledge height |
| --- | --- | --- | --- | --- |
| `ControlSize.Small` | 18 px (`h-[18px] min-w-[18px]`) | `4px` | `10px` | 1 px |
| `ControlSize.Medium` | 22 px (`h-[22px] min-w-[22px]`) | `5px` | `11px` | 1 px |
| `ControlSize.Large` | 28 px (`h-[28px] min-w-[28px]`) | `7px` | `13px` | 2 px |

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc classes onto the outer `<kbd>`, `Style` appends inline styles, `Rest` forwards unmatched attributes, and `Children` accepts custom content when `Keys` and `KeyList` are unset.

### Design tokens

Tokens referenced by this component and its cap styling:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

When pressed (`Pressed="true"` or key held under `Listen="true"`), the cap sinks onto its ledge in `50 ms` (`translateY(ledgePx)` and ledge shadow collapse) and springs back over `260 ms` using `--ease-arc-spring` on release. Honors `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`): **Reduced** preserves color and ledge transitions while omitting vertical travel, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic `<kbd>` markup**: renders native `<kbd>` elements with `aria-hidden="true"` on abbreviated symbols (`⌘`, `⇧`, `↵`) and `sr-only` spans with full spoken words (`"Command"`, `"Shift"`, `"Return"`) so screen readers announce natural names.
- **Safe input scoping**: when `Listen="true"` on a plain key without a command modifier (`Meta`, `Control`, `Alt`), typing inside an `input`, `textarea`, `select`, or `contenteditable` target is ignored so normal text entry is never disrupted.
- **Auto-release safeguard**: because macOS can suppress key-up events during Command chords, held caps release automatically shortly after the last key-down (`170 ms` for chords, `420 ms` for modifier-only holds) or when the window deactivates.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `mod` (`⌘` / `Ctrl`), `alt`, `shift`, `ctrl` | Depresses the matching modifier keycap while held when `Listen="true"`. |
| Any chord key (`Keys`, `KeyList`, or `Text`) | Sinks matching keycaps onto their ledge and invokes `OnTrigger` (suppressing repeat events) when the exact chord matches. |

## Responsive and performance notes

- **Layout stability**: cap transitions animate only `transform`, `box-shadow`, `background-color`, and `border-color` without triggering layout reflows, keeping surrounding menu labels steady.

## API reference

Public properties and callbacks on `Kbd`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Keys` | `string?` | `null` | Shortcut chord separated by `+` (e.g. `"mod+shift+p"`); use `mod` for Command or Control. |
| `Listen` | `bool` | `false` | Depresses caps while matching keys are held anywhere in the window. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `Platform` | `KbdPlatform` | `KbdPlatform.Auto` | Selects `Mac` or `Pc` symbols, or `Auto` to follow system conventions. |
| `Pressed` | `bool` | `false` | Forces every cap into its pressed state (for example briefly after a button click). |
| `Size` | `ControlSize` | `ControlSize.Medium` | Cap height preset: `Small` (18 px), `Medium` (22 px), or `Large` (28 px). |
| `Text` | `string?` | `null` | Verbatim label for a single custom keycap when no `Keys` or `KeyList` is set (also works with `Listen`). |
| `KeyList` | `IReadOnlyList<string>?` | `null` | Shortcut as ordered key names such as `["mod", "enter"]` (takes precedence over `Keys`). |
| `OnTrigger` | `Action<KeyEvent>?` | `null` | Invoked on key-down when the exact chord matches while `Listen` is enabled. |
| `Children` | `NodeList?` | `null` | Custom child content for a single keycap when no `Keys` or `KeyList` is set. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer `<kbd>` element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the outer `<kbd>` element. |
| `Style` | `string?` | `null` | Inline CSS styles appended to the outer `<kbd>` element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring travel, shadow collapse, and color transitions. |
| `Reduced` | `1` | Keeps ledge shadow and color transitions while omitting vertical travel. |
| `Off` | `2` | Disables all transitions and snaps pressed states immediately. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 18 px keycaps suited for inline prose. |
| `Medium` | `1` | Standard 22 px keycaps suited for menus and lists (default). |
| `Large` | `2` | Prominent 28 px keycaps suited for feature callouts and demos. |

### `KbdPlatform` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Apple symbols on macOS, PC key names elsewhere (follows `Shortcuts.UseMacConventions`). |
| `Mac` | `1` | Forces Apple symbols (`⌘`, `⌥`, `⇧`, `⌃`, `↵`). |
| `Pc` | `2` | Forces Windows/Linux labels (`Ctrl`, `Alt`, `Shift`, `Enter`). |

## Related

- [Shortcut recorder](/arc/shortcut-recorder): Interactive input for capturing and persisting custom user keybindings.
- [Keycap keyboard](/arc/keycap-keyboard): Interactive visual multi-key keyboard layout.
- [Command palette](/arc/command-palette): Action launcher that pairs `Kbd` shortcut badges with searchable commands.
- [Button](/arc/button): Action trigger that can host `Kbd` hints as trailing metadata.

## Source

- `src/AwA.Arc.Primitives/Avatars/Kbd.cs`
- NuGet package: `AwAUI.Arc`
