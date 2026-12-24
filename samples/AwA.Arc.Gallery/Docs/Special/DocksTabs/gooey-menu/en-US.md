---
title: "Gooey menu"
summary: "A floating action button whose action bubbles bud off along a line with tangent-continuous metaball necks that stretch and pinch off cleanly, then merge back into the trigger on close."
---

<Demo name="GooeyMenu" />

## When to use

`GooeyMenu` tucks three to six high-frequency actions behind a single circular trigger (`56 px` default). Opening buds each action bubble (`80%` of trigger size) outward along `Direction` while drawing analytical cubic-Bezier metaball necks that stretch, thin, and snap off cleanly at surface-tension pinch-off; closing pulls the droplets back in reverse order so they coalesce into the trigger in one fluid motion. Vertical menus (`Up`, `Down`) fade floating label pills beside every bubble, whereas horizontal menus (`Left`, `Right`) reveal the label pill above the hovered or keyboard-focused bubble.

- **Corner create buttons** in canvas editors, notes, or dashboards offering three to five creation types.
- **Tight layout budgets** where only the trigger's `TriggerSize × TriggerSize` footprint can be reserved in document flow.
- **Shortcut-driven floating palettes** where users open the button and tap a single key (`N`, `U`, `S`, `D`) to fire an action immediately.

## When not to use

- **Long menus, nested submenus, or multi-line descriptions**: use [Dropdown menu](/arc/dropdown-menu) or [Context menu](/arc/context-menu).
- **A single primary action**: render a plain [Button](/arc/button) instead of requiring an extra click.
- **Persistent tool or mode switches**: use [Tool dock](/arc/tool-dock) or [Segmented control](/arc/segmented-control) when options must stay visible while working.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Surfaces controls once at startup:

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

<GooeyMenu Label="Create"
           Direction="GooeyMenuDirection.Up"
           LabelSide="GooeyMenuLabelSide.Start"
           Items="@(new GooeyMenuItem[]
           {
               new() { Id = "note", Label = "New note", Glyph = ArcIcons.FilePlus, Shortcut = "N" },
               new() { Id = "upload", Label = "Upload file", Glyph = ArcIcons.Upload, Shortcut = "U" },
               new() { Id = "share", Label = "Share link", Glyph = ArcIcons.Share2, Shortcut = "S" },
               new() { Id = "delete", Label = "Delete draft", Glyph = ArcIcons.Trash2, Shortcut = "D", IsDanger = true }
           })" />
```

### C#

```csharp
using AwA.Arc.Special;

var menu = new GooeyMenu
{
    Label = "Create",
    Direction = GooeyMenuDirection.Right,
    Gap = 14f,
    OnItemInvoked = (item, index) => Console.WriteLine($"Invoked {item.Id} at index {index}"),
    OnOpenChange = open => Console.WriteLine($"Menu open: {open}"),
};
```

### Direction, label placement, and colors

- **Footprint and direction**: `GooeyMenu` measures strictly to `TriggerSize × TriggerSize` (`Size` acts as an alias) and paints action bubbles, metaball bridges, and label pills unclipped beyond it. Point `Direction` (`Up`, `Down`, `Left`, `Right`) toward open space, and set `LabelSide` (`Start` or `End`; automatically mirrored when `IsRtl` is true) on vertical menus so label pills stay inside the viewport.
- **Colors and trigger glyph**: `LiquidColor`, `LiquidHoverColor`, and `LiquidForeground` customize the liquid fill and icon strokes (defaulting to theme `Accent`, `AccentStrong`, and `AccentForeground`), while `DangerColor` and `DangerForeground` theme items with `IsDanger="true"`. `TriggerGlyph` defaults to `ArcIcons.Plus` and rotates 45 degrees when open.
- **Controlled / uncontrolled open state**: pass `IsOpen` + `OnOpenChange` for controlled state, `DefaultOpen` for uncontrolled initial state, or call `Open()`, `Close()`, and `Toggle()` imperatively.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Closed-form springs run on `DrawingSurface` with zero per-frame DOM rebuilds: opening buds bubbles outward (`40 ms` stagger) while analytical metaball bridges stretch and pinch off cleanly; closing retracts bubbles in reverse order (`25 ms` stagger) on a critically damped spring so they coalesce seamlessly.
- Hovering a bubble swells it by 12% so it bulges organically toward neighbors; pressing dips to 91%; the trigger glyph rotates 45 degrees on a spring.
- Honors `ArcThemeManager.MotionLevel`: **Full** runs staggered springs, metaball necks, hover swell, and rotation; **Reduced** fades bubbles in place (`160 ms`) without spatial travel or metaball bridges; **Off** appears and disappears immediately.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Open / close bubbles | Staggered springs with analytical metaball bridges | `160 ms` opacity fade in place, no bridges | Instant show / hide |
| Trigger icon | 45° spring rotation | Jumps to 45° / 0° | Jumps immediately |
| Hover swell & press dip | Swells 12% / dips to 91% | None | None |
| Label pills | `150 ms` fade in / `110 ms` fade out | Fade in / out | Instant |

## Accessibility and keyboard

- The trigger button exposes `aria-label` (`Label`), `aria-haspopup="menu"`, and `aria-expanded`; each visible item renders as a `role="menuitem"` button with `aria-label` and `aria-keyshortcuts` when `Shortcut` is set (disabled items set `Disabled`).
- On vertical menus, clicking a floating label pill invokes its paired item just like clicking the bubble itself.
- Keyboard focus draws a focus ring around the trigger or active bubble; pointer interaction suppresses it.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` (closed) | Opens the menu and focuses the first enabled item. |
| `ArrowUp` / `ArrowDown` (or `ArrowLeft` / `ArrowRight` when horizontal) while closed | Opens the menu and focuses the first enabled item. |
| Arrow keys (open) | Moves focus between enabled items, wrapping at both ends. |
| `Home` / `End` (open) | Jumps to the first or last enabled item. |
| Item `Shortcut` key (open) | Invokes the matching enabled item immediately. |
| `Enter` / `Space` (open) | Invokes the focused item (or closes if none is focused). |
| `Escape` | Closes the menu and returns focus to the trigger. |
| `Tab` / `Shift+Tab` | Closes the menu and lets focus move to the next or previous control. |

## Responsive behavior

- Both the `56 px` trigger and action bubbles (`44.8 px` visual size with a minimum `44 px` touch hit target) stay comfortably tappable across desktop and mobile viewports.
- Because bubbles and pills draw outside the layout box without automatic viewport flipping, orient `Direction` and `LabelSide` inward from nearby screen edges.

## API reference

Public properties, callbacks, and methods on `GooeyMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<GooeyMenuItem>?` | `null` | Action items rendered as budding bubbles (first item sits nearest the trigger). |
| `IsOpen` | `bool?` | `null` | Controlled open state; leave `null` for uncontrolled disclosure. |
| `DefaultOpen` | `bool` | `false` | Initial open state when `IsOpen` is `null`. |
| `Direction` | `GooeyMenuDirection` | `GooeyMenuDirection.Right` | Direction in which action bubbles bud out from the trigger. |
| `LabelSide` | `GooeyMenuLabelSide` | `GooeyMenuLabelSide.End` | Side on which floating labels appear for `Up` and `Down` menus. |
| `Label` | `string` | `"Quick actions"` | Accessible name of the trigger button and menu. |
| `TriggerGlyph` | `SvgDocument?` | `null` | Optional 24 × 24 stroked trigger glyph; defaults to `ArcIcons.Plus` and rotates 45° when open. |
| `TriggerSize` | `float` | `56` | Diameter of the round trigger button in logical pixels (action bubbles are 80% of this size). |
| `Size` | `float?` | `null` | Optional alias overriding `TriggerSize`. |
| `Gap` | `float` | `14` | Edge-to-edge gap between resting bubbles in logical pixels. |
| `CloseOnOutsideClick` | `bool` | `true` | Whether clicking outside an open menu closes it automatically. |
| `CloseOnInvoke` | `bool` | `true` | Whether invoking an action closes the menu automatically. |
| `IsDisabled` | `bool` | `false` | Disables the trigger and all action bubbles. |
| `IsRtl` | `bool` | `false` | Right-to-left reading direction override (flips `LabelSide` `Start` / `End`). |
| `LiquidColor` | `Color?` | `null` | Optional fill override for the trigger, action bubbles, and metaball bridges (defaults to theme `Accent`). |
| `LiquidHoverColor` | `Color?` | `null` | Optional fill override for the closed trigger on pointer hover (defaults to theme `AccentStrong`). |
| `LiquidForeground` | `Color?` | `null` | Optional stroke override for glyphs inside normal bubbles (defaults to theme `AccentForeground`). |
| `DangerColor` | `Color?` | `null` | Optional fill override for danger-marked bubbles (defaults to theme `Danger`). |
| `DangerForeground` | `Color?` | `null` | Optional stroke override for glyphs inside danger bubbles (defaults to theme `Background`). |
| `OnItemInvoked` | `Action<GooeyMenuItem, int>?` | `null` | Invoked when an action bubble is activated by pointer, label click, keyboard, or shortcut. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked whenever the menu opens or closes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `GooeyMenuItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Stable application identifier for the item. |
| `Label` | `string` | `""` | Label pill text and accessible `menuitem` name. |
| `Glyph` | `SvgDocument?` | `null` | Optional 24 × 24 stroked icon drawn inside the bubble. |
| `Shortcut` | `string?` | `null` | Optional single-character shortcut badge and keyboard accelerator. |
| `IsDanger` | `bool` | `false` | Applies danger semantic fill and foreground tokens to the emerged bubble. |
| `IsEnabled` | `bool` | `true` | Controls whether the action bubble can be focused or invoked. |
| `IsVisible` | `bool` | `true` | Controls whether the action bubble is included in the open menu. |
| `Command` | `ICommand?` | `null` | Optional `ICommand` executed when the item is invoked. |
| `CommandParameter` | `object?` | `null` | Parameter passed to `Command.CanExecute` and `Command.Execute`. |
| `Tag` | `object?` | `null` | Arbitrary user payload attached to the item. |

### `GooeyMenuDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Up` | `0` | Bubbles bud upward from the trigger (first item sits just above it). |
| `Down` | `1` | Bubbles bud downward from the trigger (first item sits just below it). |
| `Left` | `2` | Bubbles bud to the left of the trigger (first item sits just to its left). |
| `Right` | `3` | Bubbles bud to the right of the trigger (first item sits just to its right). |

### `GooeyMenuLabelSide` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | Places vertical menu label pills before the bubbles in reading direction (left in LTR). |
| `End` | `1` | Places vertical menu label pills after the bubbles in reading direction (right in LTR). |

## Related

- [Orbit menu](/arc/orbit-menu): Fans actions along a curved arc with press-drag-release aiming.
- [Action morph](/arc/action-morph): Expands a corner trigger into a menu and inline composer form.
- [Dropdown menu](/arc/dropdown-menu): Labeled command list with grouping and submenus.
- [Tool dock](/arc/tool-dock): Persistent floating toolbar for active canvas tools.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/GooeyMenu.cs`
- NuGet package: `AwAUI.Arc.Special`
