---
title: "Kbd"
summary: "Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used."
---

<Demo name="Listen for a shortcut" />

## When to use

`Kbd` — Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.

- Use when you need keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.
- **Identity and presence**: represent people, teams, and agents consistently with deterministic initials, photos, and live status dots.
- **Compact metadata tags**: highlight workflow states, plans, or counts inside rows and cards without heavy chrome.
- **Keyboard discoverability**: show platform-aware shortcut hints cleanly inside command bars and toolbars.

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

### Platform conventions

The same command on macOS and Windows or Linux.

<Demo name="Platform conventions" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- Each cap rests on a hairline ledge; with Listen a cap sinks onto it while its key is held anywhere in the window and springs back on release.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.
- Keyboard keys and shortcuts drawn as crisp key caps (native `<kbd>`), `⌘` or `Ctrl` by platform.
- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## API reference

Public properties and callbacks on `Kbd`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Keys` | `string?` | `null` | Shortcut separated by +. Use mod for Command or Control. |
| `Listen` | `bool` | `false` | Depress the caps while the shortcut is held. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to the theme's motion level). |
| `Platform` | `KbdPlatform` | `Auto` | Select Mac or Pc to override the system convention. |
| `Pressed` | `bool` | `false` | Press every cap, for example for 150ms after the same action runs from a click. Default false. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Cap height: Small 18px (running text), Medium 22px (menus, lists), Large 28px (hero hints). Default Medium. |
| `Text` | `string?` | `null` | One custom cap drawn verbatim when no keys are set, e.g. `"Esc"`. Also works with Listen. |
| `KeyList` | `IReadOnlyList<string>?` | `null` | The shortcut as ordered key names such as `["mod", "enter"]` (wins over Keys). |
| `OnTrigger` | `Action<KeyEvent>?` | `null` | Called when the chord matches. |
| `Children` | `NodeList?` | `null` | Custom content for one cap when no keys are set. |
| `Class` | `string?` | `null` | Classes merged onto the outer `<kbd>` element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Inline styles on the outer `<kbd>` element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `KbdPlatform` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Apple symbols on macOS, PC key names elsewhere (follows UseMacConventions). |
| `Mac` | `1` | Apple symbols (`⌘`, `⌥`, `⇧`, `⌃`, `↵`). |
| `Pc` | `2` | Windows/Linux labels (`Ctrl`, `Alt`, `Shift`, `Enter`). |

## Related

- [Avatar](/arc/avatar): Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.
- [Avatar group](/arc/avatar-group): Overlapping bordered avatar stack with automatic +N overflow indicator.
- [Badge](/arc/badge): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Status dot](/arc/status-dot): Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- [Presence stack](/arc/presence-stack): Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

## Source

- `src/AwA.Arc.Primitives/Avatars/Kbd.cs`
- NuGet package: `AwAUI.Arc`
