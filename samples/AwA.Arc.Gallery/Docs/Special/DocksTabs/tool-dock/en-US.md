---
title: "Tool dock"
summary: "A floating studio tool dock on a single filleted bar-and-tray surface: the active tool rests on a spring-gliding accent tint, hovering reveals a warm-window tooltip with shortcut keycaps, grouped variants open into an attached tray, and slots support badges and reordering."
---

<Demo name="ToolDock" />

## When to use

`ToolDock` is a floating palette for editor tools and persistent modes — select, pan, shapes, text, sticky notes, comments — where one tool remains selected while the user works. Picking a new tool glides the accent selection tint over on a spring while keeping its shape; hovering or focusing a slot reveals a floating inverted tooltip pill with its `Label` and optional `Shortcut` keycap. Entries with nested `Members` form a tool group (marked by a 5 × 5 px L-shaped corner glyph) that opens a seamless filleted tray above (or beside in `Vertical` orientation) the dock, swaps the slot's glyph with a dual-layer 2 px blur morph, and remembers the last selected member.

- **Canvas and creative editors**: pointer tools, shape palettes, drawing modes, and annotation tools.
- **Persistent mode toolbars**: workflows where one active tool stays selected until replaced.
- **Customizable workspaces**: enable `CanReorder` so users can drag slots along the dock or move them with `Alt + Arrow` keys.

## When not to use

- **Two to four inline view options** inside a card or form header: use [Segmented control](/arc/segmented-control).
- **One-shot commands** that perform an action without staying selected (such as undo or export): use [Button](/arc/button) or [Action button](/arc/action-button).
- **App-level section navigation**: use [Tabs](/arc/tabs) or [Liquid tab bar](/arc/liquid-tab-bar).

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

<ToolDock Label="Canvas tools"
          SelectedValue="select"
          CanReorder="true"
          Orientation="ToolDockOrientation.Horizontal"
          Items="@(new ToolDockItem[]
          {
              new() { Value = "select", Label = "Select", Shortcut = "V", Glyph = ArcIcons.Move },
              new()
              {
                  Value = "shapes",
                  Label = "Shapes",
                  Glyph = ArcIcons.Square,
                  Members =
                  [
                      new() { Value = "rectangle", Label = "Rectangle", Shortcut = "R", Glyph = ArcIcons.Square },
                      new() { Value = "ellipse", Label = "Ellipse", Shortcut = "O", Glyph = ArcIcons.Circle }
                  ]
              },
              new() { Value = "text", Label = "Text", Shortcut = "T", Glyph = ArcIcons.Type },
              new() { Value = "comment", Label = "Comment", Shortcut = "C", Glyph = ArcIcons.MessageCircle, Badge = 2 }
          })" />
```

### C#

```csharp
using AwA.Arc.Special;

var dock = new ToolDock
{
    Label = "Tools",
    SelectedValue = _activeTool,
    CanReorder = true,
    OnSelect = item => Console.WriteLine($"Activated {item.Value}"),
    OnSelectionChanged = (oldVal, newVal) =>
    {
        _activeTool = newVal;
        Console.WriteLine($"Tool changed: {oldVal} -> {newVal}");
    },
    OnReordered = (item, oldIdx, newIdx) => Console.WriteLine($"Moved {item.Value}: {oldIdx} -> {newIdx}"),
};
```

### Groups, reordering, and badges

- **Groups & trays**: populating `ToolDockItem.Members` turns a slot into a group. Clicking the group selects its last active member (or first member) and opens its tray; picking a member from the tray activates it, closes the tray (`CloseTray()` is also public), and morphs the slot's glyph to that member.
- **Reordering**: with `CanReorder="true"`, dragging a slot horizontally (or vertically when `Orientation="ToolDockOrientation.Vertical"`) lifts it to `112%` and slides displaced neighbors out of the way via FLIP springs, updating `OrderedItems` and invoking `OnReorder` / `OnReordered`. `Alt + Arrow` reorders by keyboard.
- **Rolling badges**: setting `Badge > 0` draws a danger pill with a `2 px` cutout ring at the slot corner, rolling digits via tabular odometers on change and popping out at `0`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- One `DrawingSurface` renders the unified filleted bar-and-tray silhouette, hairline border, raised shadow, gliding selection tint (preserving velocity on mid-flight switches), 90 ms press dip / 580 ms release spring, 2 px blur-morph group glyph swaps, rolling odometer badges, and floating tooltip pill with zero per-frame DOM rebuilds.
- Tooltips wait `400 ms` on mouse hover (`200 ms` on keyboard focus) before rising into view, then glide directly between tools during an `800 ms` warm window with quick blur-swapped text.
- Honors `ArcThemeManager.MotionLevel` (or per-instance `MotionLevel`): **Full** enables springs, FLIP reorder slides, blur-morph glyphs, rolling badges, and tooltip glides; **Reduced** crossfades glyphs and tooltips in place while jumping tint and tray state; **Off** snaps immediately.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Selection tint | Slides on a spring with velocity handoff | Jumps to slot | Jumps to slot |
| Floating tooltip | Rises, glides across warm window, blurs text | Fades in place, jumps between tools | Appears immediately |
| Group tray | Grows/sinks smoothly, members stagger `35 ms` | Opens and closes at once | Opens and closes at once |
| Group glyph swap | Dual-layer `2 px` blur-morph | Crossfades | Swaps immediately |
| Press, drag & reorder | 90 ms dip, 112% lift & neighbor FLIP springs | None; neighbors jump | None |
| Badge count | Digits roll, pill pops | Digits jump, pill fades | Changes immediately |

## Accessibility and keyboard

- The root renders as `role="toolbar"` named by `Label` (`"Tools"` by default) with a single roving `tabindex` stop (`"0"` on the active slot, `"-1"` on others).
- Single tools expose `aria-pressed`; group slots expose `aria-expanded` while their tray renders as `role="group"`. Each slot's `aria-label` appends `Shortcut` and `Badge` counts (`"Comment, C, 2"`), or `"{Group}: {Member}, {Shortcut}"` for groups.
- Keyboard focus draws a focus ring only on keyboard navigation; touch never shows hover tooltips.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Enters or leaves the dock at the active slot; closes an open tray when tabbing out. |
| `ArrowLeft` / `ArrowRight` (or `ArrowUp` / `ArrowDown` when `Vertical`) | Steps between slots (wrapping at ends), or steps between members inside an open tray. |
| `Home` / `End` | Jumps to the first or last slot (or tray member). |
| `Enter` / `Space` | Activates the focused tool, toggles a group's tray, or selects a tray member and returns focus to its group. |
| `ArrowUp` (on Horizontal group) / `ArrowRight` (on Vertical group) | Opens the tray and focuses the active member. |
| `ArrowDown` (in Horizontal tray) / `ArrowLeft` (in Vertical tray) | Closes the tray and returns focus to the group slot. |
| `Alt + Arrow` (`CanReorder="true"`) | Moves the focused slot one position backward or forward. |
| `Escape` | Closes the open tray and returns focus to its group slot. |

## Responsive behavior

- Each slot remains a `40 × 40 px` touch-friendly square at every viewport width; the dock measures to the sum of its slots without wrapping or shrinking.
- Keep clearance above horizontal docks (or to the right of vertical docks) so group trays and floating tooltip pills never clip. Vertical touch swipes pass through to scroll the page while horizontal drags reorder when `CanReorder` is enabled.

## API reference

Public properties, callbacks, and methods on `ToolDock`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<ToolDockItem>?` | `null` | Tool slots and expandable groups; defaults to a 6-tool canvas palette when null or empty. |
| `SelectedValue` | `string?` | `null` | Controlled selected tool or group member `Value`; omit for uncontrolled selection. |
| `CanReorder` | `bool` | `false` | Enables drag-to-reorder and `Alt + Arrow` keyboard slot reordering. |
| `Label` | `string` | `"Tools"` | Accessible `toolbar` name for the dock. |
| `Orientation` | `ToolDockOrientation` | `ToolDockOrientation.Horizontal` | Bar orientation (`Horizontal` opens trays upward; `Vertical` opens trays to the right). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `CloseOnOutsideClick` | `bool` | `true` | Whether clicking outside the dock closes an open group tray. |
| `OnSelect` | `Action<ToolDockItem>?` | `null` | Raised whenever a tool or group member is chosen by pointer or keyboard (even if already selected). |
| `OnSelectionChanged` | `Action<string?, string?>?` | `null` | Raised when the effective selected value changes (`oldValue`, `newValue`). |
| `OnReorder` | `Action<int, int>?` | `null` | Raised when a slot moves from `oldIndex` to `newIndex`. |
| `OnReordered` | `Action<ToolDockItem, int, int>?` | `null` | Raised when a slot moves (`item`, `oldIndex`, `newIndex`). |
| `OrderedItems` | `IReadOnlyList<ToolDockItem>` | `—` | Read-only current slot order reflecting any drag or keyboard reordering. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ToolDockItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | Unique value identifier for the tool or group. |
| `Label` | `string` | `""` | Tooltip text and accessible name for the slot or member. |
| `Glyph` | `SvgDocument?` | `null` | 24 × 24 stroked vector icon drawn inside the slot or tray cell. |
| `Shortcut` | `string?` | `null` | Optional keyboard shortcut badge displayed inside the floating tooltip pill. |
| `Badge` | `int` | `0` | Optional numeric counter rendered as a danger badge at the slot corner (`0` hides it). |
| `Disabled` | `bool` | `false` | Disables interaction and dims the slot or tray member. |
| `Members` | `IReadOnlyList<ToolDockItem>` | `[]` | Nested tool variants that turn this entry into an expandable group tray. |
| `IsGroup` | `bool` | `—` | Computed flag returning `true` when `Members.Count > 0`. |

### `ToolDockOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Horizontal` | `0` | Horizontal bar with group trays and floating tooltip pills opening above the dock. |
| `Vertical` | `1` | Vertical bar with group trays and floating tooltip pills opening to the right of the dock. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring tint glide, FLIP reorder, blur-morph glyphs, rolling badges, and warm tooltip glides. |
| `Reduced` | `1` | Reduced motion: quick crossfades for glyphs and tooltips while jumping selection and layout positions. |
| `Off` | `2` | Snaps immediately without springs, blurs, or fades. |

## Related

- [Magnify dock](/arc/magnify-dock): App launcher dock whose icons magnify along a cosine bell under the pointer.
- [Liquid tab bar](/arc/liquid-tab-bar): Primary app section bar with a gliding inverted lens.
- [Segmented control](/arc/segmented-control): Compact inline pill switcher for 2–4 view options.
- [Button](/arc/button): Standard trigger button for one-shot commands.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/ToolDock.cs`
- NuGet package: `AwAUI.Arc.Special`
