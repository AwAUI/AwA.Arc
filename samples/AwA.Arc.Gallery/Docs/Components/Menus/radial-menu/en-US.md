---
title: "Radial menu"
summary: "Circular pie command menu with self-drawn sector plate and keyboard navigation."
---

<Demo name="Canvas tools" />

## When to use

`RadialMenu` — Circular pie command menu with self-drawn sector plate and keyboard navigation.

- Use when you need circular pie command menu with self-drawn sector plate and keyboard navigation.
- **Overflow row actions**: keep data tables and cards calm by tucking secondary commands (duplicate, export, delete) into a menu.
- **Right-click workspace commands**: provide cursor-anchored contextual actions inside lists, canvases, and editors.
- **Account and workspace controls**: surface profile metadata, theme preferences, and sign-out actions behind a compact avatar trigger.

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

### Sector layout

Set StartAngle = -90 and SweepAngle = 180 for a half-ring sector above a bottom action button. The plate becomes a rounded annular band with a drop shadow plus a small centre disc.

<Demo name="Sector layout" />

### Marking menus

Right-press or press and hold anywhere on the board, flick toward a compass direction (up Copy, right Redo, down Paste, left Undo) and let go. Direction chooses even past the ring; returning to the centre cancels.

<Demo name="Marking menus" />

### Custom item content

Use SwatchColor with IsItemLabelVisible = false to display color swatches inside each sector while the centre hub announces the highlighted swatch name.

<Demo name="Custom item content" />

### Commands and dynamic tools

Dynamically add or remove tools while the ring re-divides its sectors automatically, or lock the canvas to disable the Delete command sector.

<Demo name="Commands and dynamic tools" />

## Anatomy and states

Use RadialMenu for 4 to 8 frequently switched commands (drawing tools, canvas edits, quick insert arcs) where directional muscle memory speeds up selection. Keep item order stable so marking gestures stay predictable, and use Sector layouts (SweepAngle < 360) near screen edges.

`RadialMenu` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Native AwA.Arc `RadialMenu`: exact rounded annular sector geometry with constant-width parallel gaps, polar angle hit-testing, press-drag-release marking gestures, click-to-select & hub toggle, full keyboard navigation (Arrows, Tab, Home/End, type-ahead, Enter/Space, Escape), and snappy spring motion rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Circular pie command menu with self-drawn sector plate and keyboard navigation.
- Native AwA.Arc `RadialMenu`: exact rounded annular sector geometry with constant-width parallel gaps, polar angle hit-testing, press-drag-release marking gestures, click-to-select & hub toggle, full keyboard navigation (Arrows, Tab, Home/End, type-ahead, Enter/Space, Escape), and snappy spring motion rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- **ARIA attributes**: `aria-disabled`, `aria-expanded`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: Keep item order stable so marking gestures stay predictable, and use Sector layouts (SweepAngle < 360) near screen edges.
- **Performance**: Native AwA.Arc `RadialMenu`: exact rounded annular sector geometry with constant-width parallel gaps, polar angle hit-testing, press-drag-release marking gestures, click-to-select & hub toggle, full keyboard navigation (Arrows, Tab, Home/End, type-ahead, Enter/Space, Escape), and snappy spring motion rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- **Performance**: Use RadialMenu for 4 to 8 frequently switched commands (drawing tools, canvas edits, quick insert arcs) where directional muscle memory speeds up selection.

## API reference

Public properties and callbacks on `RadialMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CenterLabel` | `string` | `"Menu"` | Fallback text shown in the centre while no item is highlighted. |
| `CenterLabelPadding` | `double` | `10` | Distance between the centre label and the edge of the centre dead zone (default 10 px). |
| `CloseOnSelect` | `bool` | `false` | Automatically closes the ring after choosing a slice. |
| `DefaultOpen` | `bool` | `true` | Initial uncontrolled open state. |
| `InnerRadius` | `double` | `44` | Radius of the centre dead zone and label area in logical px. |
| `IsCenterLabelVisible` | `bool` | `true` | Shows the highlighted item's full label in the centre dead zone. |
| `IsItemLabelVisible` | `bool` | `true` | Shows each sector's text label below its icon; disable for icon-only or swatch rings. |
| `IsOpen` | `bool?` | `null` | Alias for Open matching AwA.Arc `IsOpen`. |
| `Label` | `string` | `"Radial menu"` | Accessible name for the radial menu (default "Radial menu"). |
| `Open` | `bool?` | `null` | Controlled open state of the radial ring (null = uncontrolled). |
| `OuterRadius` | `double` | `124` | Radius of the sectors' outer edge (default 124 px, matching AwA.Arc). |
| `PlatePadding` | `double` | `6` | Distance the raised plate extends past the sector band. |
| `Radius` | `float` | `124` | Outer radius of the radial ring in logical pixels (backwards-compatible alias for OuterRadius; defaults to AwA.Arc's 124 px). |
| `SectorGap` | `double` | `4` | Constant-width parallel gap between neighbouring sectors in logical px. |
| `SelectedId` | `string?` | `null` | Controlled or initial selected/highlighted item ID. |
| `ShowCollapsedHub` | `bool` | `true` | Displays a compact toggle hub disc when an inline menu is closed. |
| `ShowGestureTrail` | `bool` | `false` | Renders an accent trail during press-drag-release marking gestures. |
| `StartAngle` | `double` | `0` | Where items start in degrees clockwise from 12 o'clock (centred on first item in full circle, leading edge in sector). |
| `SweepAngle` | `double` | `360` | Angular arc shared by items in degrees: 360 for a full circle, less for a sector. |
| `Items` | `IReadOnlyList<RadialMenuItem>` | `[]` | Command slices with Id, Label, Icon, Disabled, Danger, OnInvoke, SwatchColor, and Visible. |
| `OnClosed` | `Action?` | `null` | Invoked when the menu finishes closing. |
| `OnItemSelected` | `Action<RadialMenuItem>?` | `null` | Raised when an item is chosen via click, marking gesture, or keyboard. |
| `OnOpened` | `Action?` | `null` | Invoked when the menu opens. |
| `OnSelectionChanged` | `Action<RadialMenuItem>?` | `null` | Raised whenever the highlighted item changes. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when open state changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `RadialMenuItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Disabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Danger` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `OnInvoke` | `Action?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SwatchColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Visible` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Dropdown menu](/arc/dropdown-menu): Elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions.
- [Context menu](/arc/context-menu): Right-click contextual action surface anchored cleanly to the pointer position.
- [User menu](/arc/user-menu): Compact avatar trigger with presence dot, account header block and profile actions.

## Source

- `src/AwA.Arc.Primitives/Menus/RadialMenu.cs`
- NuGet package: `AwAUI.Arc`
