---
title: "Radial menu"
summary: "Circular pie command menu with self-drawn sector plate and keyboard navigation."
---

<Demo name="Canvas tools" />

## When to use

A radial menu arranges 4 to 8 frequently switched commands in a ring or sector around a central dead-zone hub. Because every slice sits the same short distance from the pointer along a distinct compass angle, repeat users quickly build directional muscle memory—flicking toward a command and releasing without scanning a vertical list.

- **Drawing and design canvases**: switch between Select, Pen, Text, Shape, Image, and Delete right under the cursor without moving across the viewport to a dock or toolbar.
- **Diagram and node editors**: trigger Add node, Connect, Comment, or Duplicate on the element under the pointer, keeping the most common tool at the easiest direction.
- **Marking-gesture workflows**: use `RadialMenuTriggerZone` so a right-press or 400 ms press-and-hold opens the ring at the press point and releasing along a direction invokes the slice immediately.
- **Compact bottom-edge add sectors**: set `StartAngle="-90"` and `SweepAngle="180"` to unfold a half-ring of quick-insert options above a floating button.

## When not to use

- **More than eight commands or grouped command hierarchies**: use [Context menu](/arc/context-menu) or [Dropdown menu](/arc/dropdown-menu). Narrow radial slices are hard to target, and rings do not accommodate separators or shortcut hints.
- **Commands users must discover visually on first visit**: pair gesture-opened menus with a visible toolbar or [Dropdown menu](/arc/dropdown-menu).
- **Selecting a value for a form field**: use [Select](/arc/select), [Radio group](/arc/radio-group), or [Segmented control](/arc/segmented-control).
- **Searching commands by name across a large workspace**: use [Command palette](/arc/command-palette).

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

```xml
@using AwA.Arc

<RadialMenu Label="Canvas tools"
            CenterLabel="Tools"
            Items="@canvasTools"
            OnItemSelected="OnToolSelected" />

@code {
    IReadOnlyList<RadialMenuItem> canvasTools =>
    [
        new("select", "Select", ArcIcons.Move),
        new("pen", "Pen", ArcIcons.Pencil),
        new("text", "Text", ArcIcons.Type),
        new("delete", "Delete", ArcIcons.Trash2, Danger: true),
    ];

    void OnToolSelected(RadialMenuItem item) => Console.WriteLine($"Tool: {item.Label}");
}
```

### C# composition

```csharp
new RadialMenu
{
    Label = "Canvas tools",
    CenterLabel = "Tools",
    InnerRadius = 44,
    OuterRadius = 124,
    SectorGap = 4,
    Items =
    [
        new("select", "Select", ArcIcons.Move),
        new("pen", "Pen", ArcIcons.Pencil),
        new("text", "Text", ArcIcons.Type),
        new("shape", "Shape", ArcIcons.Square),
        new("delete", "Delete", ArcIcons.Trash2, Danger: true),
    ],
    OnItemSelected = item => status = $"Tool: {item.Label}",
};
```

## Examples

### Sector layout

Set `StartAngle="-90"` and `SweepAngle="180"` for a half-ring sector above a bottom action button. In sector mode (`SweepAngle < 360`), `StartAngle` aligns the leading edge of the first slice, and the plate renders a rounded annular band plus a central hub disc.

<Demo name="Sector layout" />

### Marking menus

Wrap a canvas or board inside `RadialMenuTriggerZone` with `Trigger = RadialMenuTrigger.RightPress | RadialMenuTrigger.Hold` and `DrawGestureTrail = true`. Pressing and flicking toward a direction (up Copy, right Redo, down Paste, left Undo) selects even past the ring boundary; returning inside `InnerRadius` cancels.

<Demo name="Marking menus" />

```csharp
new RadialMenuTriggerZone
{
    Label = "Edit",
    CenterLabel = "Edit",
    Trigger = RadialMenuTrigger.RightPress | RadialMenuTrigger.Hold,
    DrawGestureTrail = true,
    Items =
    [
        new("copy", "Copy", ArcIcons.Copy),
        new("redo", "Redo", ArcIcons.Redo2),
        new("paste", "Paste", ArcIcons.ClipboardPaste),
        new("undo", "Undo", ArcIcons.Undo2),
    ],
    OnItemSelected = item => status = item.Label,
    Children = [boardContent],
};
```

### Custom item content

Supply `SwatchColor` on `RadialMenuItem` and set `IsItemLabelVisible="false"` to display color swatches inside each sector while the center hub announces the highlighted swatch name.

<Demo name="Custom item content" />

### Commands and dynamic tools

Update `Items` dynamically—visible items automatically re-divide the sweep (`Visible: false` collapses a slot cleanly), while setting `Disabled: true` keeps the sector slot visible and non-interactive (for example, disabling Delete while a canvas is locked).

<Demo name="Commands and dynamic tools" />

## Anatomy and states

1. **Raised plate** (`data-slot="arc-radial-menu-plate"`): drawn natively on AwAUI's `DrawingSurface` with `PlatePadding` (`6px` default) beyond `OuterRadius` (`124px` default, yielding a `260px` outer diameter).
2. **Annular sectors**: rounded wedges with constant-width parallel gaps (`SectorGap = 4px`). Highlighted sectors step outward (`1.04x` scale) with subtle accent tinting, or danger tinting when `Danger = true`.
3. **Sector content**: `20px` Lucide glyph (or `26px` color swatch when `SwatchColor` is set) and optional `12px` single-line label when `IsItemLabelVisible` is `true`.
4. **Center hub** (`data-slot="arc-radial-menu-hub"`): spans `InnerRadius` (`44px` default), serves as the marking-gesture dead zone, toggles open/closed on click when inline, and cross-fades between `CenterLabel` and the highlighted slice label (`IsCenterLabelVisible`).
5. **Collapsed hub**: when an inline menu closes (`Open = false`) and `ShowCollapsedHub` is `true`, a compact toggle disc remains visible so users can reopen the ring.

### Best practices and content guidelines

- Keep **4 to 8 items** and maintain a **stable item order** across releases so directional muscle memory stays reliable.
- Keep sector labels to **one or two short words** (for example, `"Select"`, `"Duplicate"`); longer labels truncate in narrow wedges while the center hub displays the full text.
- Use sector layouts (`SweepAngle < 360`) or `RadialMenuTriggerZone` (`ViewportMargin = 8`) near viewport edges so the ring shifts inward cleanly.
- Avoid placing destructive commands straight up if users frequently flick upward for primary actions.

### Composition and design tokens

`RadialMenu` renders custom geometry via AwAUI's retained `DrawingSurface` with zero per-frame DOM rebuilds, automatically updating on theme or DPI changes. `Class` merges Tailwind/Arc classes onto the root container and `Rest` forwards unmatched attributes.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-subtle`, `--arc-border`, `--arc-danger`, `--arc-foreground`, `--arc-muted`, `--arc-secondary`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`.

## Motion

- Honors `ArcThemeManager.MotionLevel`:
  - **Full**: opening scales the ring from `0.86` to `1.0` on `ArcSpring.Snappy` with a `160 ms` fade; highlighted sectors step outward (`1.04x`) on the same snappy spring; closing scales to `0.94` over `120 ms`; center labels cross-fade over `140 ms`.
  - **Reduced**: omits spring scaling and step-out motion, keeping fast `120 ms` opacity fades.
  - **Off**: snaps ring scale, sector highlights, and center text immediately.

## Accessibility and keyboard

- **ARIA attributes**: the stage exposes `Role.Menu` with `aria-label` (`Label`), `data-open`, `data-active-index`, and `data-sector`. Each visible slice renders a lightweight semantic overlay (`Role.MenuItem`, `aria-label`, `aria-disabled="true"` when disabled), and the hub exposes `aria-expanded` and `aria-label`.
- **Keyboard navigation**:

| Key | Action |
| --- | --- |
| `ArrowRight` / `ArrowDown` / `Tab` | Moves highlight clockwise to the next enabled sector (wrapping around). |
| `ArrowLeft` / `ArrowUp` / `Shift+Tab` | Moves highlight counter-clockwise to the previous enabled sector. |
| `Home` / `End` | Jumps to the first or last enabled sector. |
| Letter / digit keys | Type-ahead jumps to the next enabled item whose `Label` starts with the character. |
| `Enter` / `Space` | Invokes the highlighted sector, or reopens a closed inline ring and highlights the first enabled item. |
| `Escape` | Closes the ring without invoking an item. |
| `ContextMenu` / `Shift+F10` | Opens a focused `RadialMenuTriggerZone` at its center with the first enabled item highlighted. |

## API reference

Public properties and callbacks on `RadialMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<RadialMenuItem>` | `[]` | Command slices arranged clockwise from `StartAngle`. |
| `Open` / `IsOpen` | `bool?` | `null` | Controlled open state (`null` enables uncontrolled mode with `DefaultOpen`). |
| `DefaultOpen` | `bool` | `true` | Initial open state when uncontrolled. |
| `InnerRadius` | `double` | `44` | Radius of the center dead zone and label hub in logical pixels. |
| `OuterRadius` / `Radius` | `double` / `float` | `124` | Outer radius of the sector band in logical pixels (`260px` total diameter with default plate). |
| `StartAngle` | `double` | `0` | Starting angle in degrees clockwise from 12 o'clock (centered on first item in full circle; leading edge in sector). |
| `SweepAngle` | `double` | `360` | Total angular arc shared across visible items (`360` for full circle, less for a sector). |
| `SectorGap` | `double` | `4` | Constant-width parallel gap between adjacent sectors in logical pixels. |
| `PlatePadding` | `double` | `6` | Distance the raised plate extends past `OuterRadius`. |
| `CenterLabelPadding` | `double` | `10` | Inset padding for the center hub label inside `InnerRadius`. |
| `SelectedId` | `string?` | `null` | Controlled or initial selected/highlighted slice `Id`. |
| `CenterLabel` | `string` | `"Menu"` | Fallback text displayed in the center hub when no slice is highlighted. |
| `IsCenterLabelVisible` | `bool` | `true` | Displays the highlighted slice's label inside the center hub. |
| `IsItemLabelVisible` | `bool` | `true` | Displays each slice's text label below its icon (`false` for icon-only or swatch rings). |
| `CloseOnSelect` | `bool` | `false` | Automatically closes the ring after choosing a slice. |
| `ShowCollapsedHub` | `bool` | `true` | Renders a compact toggle hub disc while an inline menu is closed. |
| `ShowGestureTrail` | `bool` | `false` | Renders an accent polyline trail during press-drag-release marking gestures. |
| `Label` | `string` | `"Radial menu"` | Accessible `aria-label` announced for the menu stage. |
| `OnItemSelected` | `Action<RadialMenuItem>?` | `null` | Raised when an item is invoked via click, marking gesture, or keyboard. |
| `OnSelectionChanged` | `Action<RadialMenuItem?>?` | `null` | Raised whenever the highlighted slice changes (`null` when cleared). |
| `OpenChanged` | `Action<bool>?` | `null` | Raised when the open state changes. |
| `OnOpened` | `Action?` | `null` | Invoked when the menu opens. |
| `OnClosed` | `Action?` | `null` | Invoked when the menu closes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the root element. |

## Supporting types

### `RadialMenuItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Required unique identifier for the command slice. |
| `Label` | `string` | `—` | Required display and accessible label for the slice. |
| `Icon` | `SvgDocument?` | `null` | Optional `20px` Lucide glyph rendered inside the sector. |
| `Disabled` | `bool` | `false` | Keeps the sector visible at reduced opacity (`0.4`) while blocking highlight and activation. |
| `Danger` | `bool` | `false` | Applies danger semantic tinting to the slice icon, label, and highlight. |
| `OnInvoke` | `Action?` | `null` | Optional slice-specific callback invoked when activated. |
| `SwatchColor` | `Color?` | `null` | Optional `Color` rendered as a `26px` swatch disc in place of an icon. |
| `Visible` | `bool` | `true` | When `false`, excludes the item so remaining visible items divide the sweep equally. |

### `RadialMenuTriggerZone` (component) & trigger enums

| Type / Member | Default | Description |
| --- | --- | --- |
| `RadialMenuTrigger` | `RightPress \| Hold` | Flags (`None`, `RightPress`, `Hold`, `Click`) controlling which pointer gestures open a floating `RadialMenuTriggerZone`. |
| `RadialMenuPlacement` | `Center` | Where `Click` or `OpenMenu()` centers the ring (`Center` or `Pointer`). |
| `RadialMenuTriggerZone` | `—` | Interactive container hosting a floating `RadialMenu` with `400 ms` hold detection (`8px` slop), edge-avoidance shifting (`ViewportMargin = 8`), and `DrawGestureTrail`. |

## Related

- [Dropdown menu](/arc/dropdown-menu): Elevated vertical menu behind a visible trigger button.
- [Context menu](/arc/context-menu): Right-click list menu anchored at the pointer with shortcut hints and separators.
- [User menu](/arc/user-menu): Compact avatar trigger with presence dot and account actions.
- [Segmented control](/arc/segmented-control): Always-visible inline option switcher.

## Source

- `src/AwA.Arc.Primitives/Menus/RadialMenu.cs`
- NuGet package: `AwAUI.Arc`
