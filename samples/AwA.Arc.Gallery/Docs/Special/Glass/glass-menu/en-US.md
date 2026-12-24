---
title: "Glass menu"
summary: "Frosted-glass command menu with a spring-gliding highlight pill, pointer-tracked row glow, keyboard typeahead, and inline or anchored popup modes."
---

<Demo name="GlassMenu" />

## When to use

`GlassMenu` presents a list of commands on a frosted glass pane that blurs and tints whatever sits behind it, floating cleanly over photography, canvases, or vibrant headers without obscuring the scene. A brighter glass highlight pill glides on a snappy spring from row to row under the pointer or keyboard focus, carrying a soft horizontal glow that tracks pointer position along the active row. It works both inline on the page (`IsInline = true`) and as an anchored popup opened from a trigger button (`IsInline = false`).

- **Canvas and photo editors**: quick arrange, duplicate, group, or lock actions floating directly above artwork.
- **Media overlays**: save, share, or delete controls on top of video players or image galleries.
- **Compact glass toolbars**: a concise "more actions" popup triggered from a glass header or card.

## When not to use

- **Deep nested submenus or checkable lists**: frosted glass works best for short command lists; use [Dropdown menu](/arc/dropdown-menu) for multi-level submenus or checkable options.
- **Context right-click menus**: use [Context menu](/arc/context-menu) when binding to secondary-click triggers across arbitrary regions.
- **Form value selection**: menus run commands; use [Select](/arc/select) when picking a form field value.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special surfaces controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<GlassMenu IsInline="false"
           TriggerLabel="Arrange"
           Placement="GlassMenuPlacement.BottomCenter"
           Items="@arrangeItems"
           OnItemInvoked="HandleCommand" />
```

### C#

```csharp
using AwA.Arc;
using AwA.Arc.Special;

var items = new[]
{
    GlassMenuItem.Header("Workspace"),
    new GlassMenuItem { Id = "duplicate", Label = "Duplicate", Icon = ArcIcons.Copy, Shortcut = "Ctrl+D" },
    new GlassMenuItem { Id = "share", Label = "Share", Icon = ArcIcons.Share },
    GlassMenuItem.Separator(),
    new GlassMenuItem { Id = "trash", Label = "Move to trash", Icon = ArcIcons.Trash2, IsDestructive = true },
};

var menu = new GlassMenu
{
    IsInline = true,
    MinWidth = 220f,
    Items = items,
    OnItemInvoked = item => Console.WriteLine($"Executed: {item.Label}"),
};
```

### Inline, popup, and data-driven modes

- **Inline vs. Popup**: `IsInline = true` (default) mounts the glass pane directly in layout; setting `IsInline = false` renders a `Button` (`TriggerLabel`, `TriggerVariant`) that opens the floating glass menu at `Placement` with `AnchorGap` (`8` px). Control popup visibility via `IsOpen` / `DefaultOpen` / `OnOpenChanged`, or call `OpenPopup()`, `ClosePopup()`, and `TogglePopup()`.
- **Separators, headers, and shortcuts**: Use `GlassMenuItem.Separator()` between groups, `GlassMenuItem.Header("...")` for non-interactive section titles, `IsDestructive = true` for danger rows, and `Shortcut` to render translucent keycap badges (`ShowShortcutKeycaps = true`).
- **String items**: Pass `ItemsSource` (`IEnumerable<string>`) when `Items` is omitted to generate simple text rows automatically.
- **Optical modes**: Set `NoBackdrop = true` to paint a sharp higher-opacity translucent tint without blur, or `ReduceTransparency = true` for an opaque raised surface with a plain 1px border.

### Best practices

- Start command labels with short verbs (`Duplicate`, `Move to trash`) and keep lists compact.
- Use icons consistently across all rows or omit them across all rows so label text stays vertically aligned.
- Group destructive actions at the bottom after a separator and mark them with `IsDestructive = true`.
- Remember that `Shortcut` renders a visual keycap hint only; wire actual global key bindings separately.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-btn-px-md`, `--arc-control-md`, `--arc-control-on`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Spring-gliding highlight**: Moving the pointer or keyboard focus glides a brighter glass highlight pill between rows on a snappy spring (`~0.26 s`) while an inner horizontal glow smoothly tracks pointer X position along the active row.
- **Popup entrance**: Anchored popups rise `4 px` and scale from `97%` while fading in over `160 ms`; zero DOM rebuilds occur during hover, spring glide, or sheen motion.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel` — **Full** enables gliding highlight, inner row glow, and surface sheen; **Reduced** crossfades highlights and moves immediately; **Off** snaps immediately with no glow or sheen.

## Accessibility and keyboard

- The menu pane exposes `role="menu"`, command rows expose `role="menuitem"`, separators use `role="separator"`, and section headers use `role="presentation"`.
- In popup mode, the trigger button exposes `aria-haspopup="menu"` and `aria-expanded`, while the optional light-dismiss layer is `aria-hidden="true"`.
- Disabled rows (`IsEnabled = false`) and headers are skipped during keyboard navigation, and typing any letter jumps to the next matching command (`typeahead`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` | Moves highlight to the next or previous enabled row (wrapping); `ArrowDown` on a closed trigger opens the popup and focuses the first item. |
| `Home` / `End` | Jumps to the first or last enabled command row. |
| `Enter` / `Space` | Invokes the highlighted command (or opens the popup when on the trigger button). |
| `A`–`Z` / `0`–`9` | Typeahead jumps to the next enabled command starting with the typed letter. |
| `Escape` | Closes an open popup menu and returns focus to the trigger button. |
| `Tab` / `Shift+Tab` | Moves focus into or out of the menu. |

## API reference

Public properties, methods, and callbacks on `GlassMenu`:

| Property / Method | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<GlassMenuItem>?` | `null` | Command rows, section headers, and separators; defaults to 6 built-in sample commands when null. |
| `ItemsSource` | `IEnumerable<string>?` | `null` | Convenience string items converted into command rows when `Items` is null. |
| `IsInline` | `bool` | `true` | `true` renders inline on the page; `false` renders a trigger button with a floating popup menu. |
| `IsOpen` | `bool?` | `null` | Controlled open state when `IsInline` is `false`. |
| `DefaultOpen` | `bool` | `false` | Initial open state when uncontrolled and `IsInline` is `false`. |
| `TriggerLabel` | `string` | `"Actions"` | Text displayed on the popup trigger button. |
| `TriggerVariant` | `ButtonVariant` | `Secondary` | Visual variant of the popup trigger button. |
| `Placement` | `GlassMenuPlacement` | `BottomStart` | Where the floating popup opens relative to its trigger button. |
| `AnchorGap` | `double` | `8` | Vertical gap in px between trigger button and floating popup. |
| `LightDismiss` | `bool` | `true` | Dismisses an open popup when clicking outside the menu. |
| `MinWidth` | `float` | `220` | Minimum width of the menu surface in px. |
| `Width` | `float?` | `null` | Optional fixed width of the menu surface in px. |
| `CornerRadius` | `double?` | `null` | Optional outer corner radius override in px (defaults to `20 px` scaled by theme). |
| `BlurRadius` | `double` | `22` | Compositor backdrop blur radius in px. |
| `SheenIntensity` | `double` | `1` | Strength of pointer sheen and edge glow (`0..1`). |
| `NoBackdrop` | `bool` | `false` | Disables backdrop blur and renders a higher-opacity translucent fallback tint. |
| `ReduceTransparency` | `bool` | `false` | Renders an opaque raised surface with plain 1px border, solid highlight, and no blur or sheen. |
| `ShowShortcutKeycaps` | `bool` | `true` | Renders translucent keycap badges for `Shortcut` strings. |
| `DefaultHighlightedIndex` | `int?` | `null` | Optional initial highlighted row index. |
| `OnItemInvoked` | `Action<GlassMenuItem>?` | `null` | Invoked when a command row is activated. |
| `OnOpenChanged` | `Action<bool>?` | `null` | Invoked when popup open state changes. |
| `HighlightedIndex` / `HighlightedItem` | `int` / `GlassMenuItem?` | `-1` / `null` | Read-only current highlighted row index and item. |
| `IsMenuOpen` / `IsFrosted` / `IsSolid` | `bool` | `—` | Read-only states for popup visibility and optical rendering mode. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `OpenPopup(focusFirstItem)` / `ClosePopup(returnFocus)` / `TogglePopup(focusFirstItem)` | `void` | `—` | Imperatively open, close, or toggle the popup menu when `IsInline` is `false`. |

## Supporting types

### `GlassMenuItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Stable identifier for the command row. |
| `Label` | `string` | `""` | Visible command label or header text. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon vector document (such as `ArcIcons.Copy`). |
| `Shortcut` | `string?` | `null` | Optional shortcut hint rendered as translucent keycaps (such as `"Ctrl+D"`). |
| `IsDestructive` | `bool` | `false` | Styles the row with danger foreground and hover tint for destructive actions. |
| `IsSeparator` | `bool` | `false` | Renders the entry as a horizontal divider (`GlassMenuItem.Separator()`). |
| `IsHeader` | `bool` | `false` | Renders the entry as a non-interactive section heading (`GlassMenuItem.Header(label)`). |
| `IsEnabled` | `bool` | `true` | Whether the command row can be highlighted and invoked. |
| `Data` | `object?` | `null` | Arbitrary data payload associated with the row (populated automatically for `ItemsSource`). |
| `OnClick` | `Action?` | `null` | Per-item callback invoked when this command row is activated. |

### `GlassMenuPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `BottomStart` | `0` | Opens below the trigger button, aligned to its leading start edge (default). |
| `BottomCenter` | `1` | Opens below the trigger button, horizontally centered. |
| `BottomEnd` | `2` | Opens below the trigger button, aligned to its trailing end edge. |
| `TopStart` | `3` | Opens above the trigger button, aligned to its leading start edge. |
| `TopCenter` | `4` | Opens above the trigger button, horizontally centered. |
| `TopEnd` | `5` | Opens above the trigger button, aligned to its trailing end edge. |

### `ButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Primary` | `0` | High-emphasis solid accent button used for primary trigger actions. |
| `Secondary` | `1` | Subtle surface-filled trigger button with a hairline border (default for `TriggerVariant`). |
| `Ghost` | `2` | Transparent trigger button that reveals a muted hover background on interaction. |
| `Danger` | `3` | High-emphasis destructive trigger styling using danger tokens. |
| `Text` | `4` | Minimal borderless text-only trigger style. |

## Related

- [Dropdown menu](/arc/dropdown-menu): Full-featured dropdown menu supporting nested submenus and checkable items.
- [Context menu](/arc/context-menu): Right-click contextual command menu for arbitrary surfaces.
- [Glass card](/arc/glass-card): Frosted-glass content card with 1px specular rim and pointer tilt.
- [Glass segmented](/arc/glass-segmented): Frosted-glass segmented switcher with stretching liquid lens.
- [Glass tab bar](/arc/glass-tab-bar): Floating frosted-glass bottom navigation bar.

## Source

- `src/AwA.Arc.Special.Surfaces/Glass/GlassMenu.cs`
- NuGet package: `AwAUI.Arc.Special`
