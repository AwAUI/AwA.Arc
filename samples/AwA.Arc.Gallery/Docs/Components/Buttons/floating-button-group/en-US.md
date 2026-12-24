---
title: "Floating button group"
summary: "A quiet or elevated floating toolbar tray with separate soft buttons, one shared gliding highlight, optional pressed toggle items, and automatic shortcut tooltips."
---

<Demo name="Muted & Floating Trays" />

## When to use

`FloatingButtonGroup` organizes floating actions over a canvas, document, chart, or map into one compact tray (`Muted` translucent surface or `Floating` elevated overlay). Each `FloatingButtonItem` keeps its own button footprint while one shared highlight (`data-slot="arc-floating-highlight"`) glides smoothly behind the hovered or focused button and contracts (`0.965x`) on press. Icon-only items and items with a `Shortcut` automatically wrap themselves in an Arc [Tooltip](/arc/tooltip).

- **Whiteboard and design-tool canvas bars**: float Undo, Redo, separator, and Share controls above the board with `IsIconOnly="true"` and `Shortcut` hints (`"⌘Z"`, `"⇧⌘Z"`) to keep the bar compact.
- **Floating selection toolbars over documents**: switch `Variant="FloatingButtonGroupVariant.Floating"` for a raised surface with `shadow-floating` above selected text (`Bold`, `Italic`, `Link`, separator, `Comment`).
- **Vertical side tool rails**: set `Orientation="Orientation.Vertical"` beside a diagram or map; tooltips automatically flip to `Side.Right` by default unless overridden via `TooltipPlacement`.
- **Mode buttons in an active view**: set `Pressed="true"` on a `FloatingButtonItem` (such as "Present" or "Grid") to render a quiet `bg-control-on-subtle` tint and `aria-pressed="true"`.

## When not to use

- **Mutually exclusive selections such as view modes or text alignment**: use [Segmented control](/arc/segmented-control), which clearly marks one active choice.
- **More than six or seven actions in one tray**: move overflow commands into a [Dropdown menu](/arc/dropdown-menu) so the tray never crowds narrow viewports.
- **Related actions joined inside a page header or footer with shared borders**: use [Button group](/arc/button-group), which joins buttons along a seam instead of floating separate buttons in a tray.
- **Compact icon actions whose labels should expand inline on hover or focus**: use [Expanding button group](/arc/expanding-button-group).
- **A single standalone action**: use [Button](/arc/button).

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

<FloatingButtonGroup Label="Canvas actions"
                     Variant="FloatingButtonGroupVariant.Floating"
                     Size="ControlSize.Medium"
                     Orientation="Orientation.Horizontal"
                     Items="@_items"
                     OnAction="item => HandleTool(item)" />

@code {
    readonly FloatingButtonItem[] _items =
    [
        new("undo", "Undo", ArcIcons.Undo2, IsIconOnly: true, Shortcut: "⌘Z"),
        new("redo", "Redo", ArcIcons.Redo2, IsIconOnly: true, Shortcut: "⇧⌘Z"),
        FloatingButtonItem.Separator("sep-1"),
        new("present", "Present", ArcIcons.Monitor, Pressed: true),
    ];

    void HandleTool(FloatingButtonItem item) { }
}
```

### Programmatic C# usage

```csharp
var rail = new FloatingButtonGroup
{
    Label = "Map tools",
    Variant = FloatingButtonGroupVariant.Muted,
    Size = ControlSize.Small,
    Orientation = Orientation.Vertical,
    IsIconOnly = true,
    TooltipPlacement = Side.Right,
    Items =
    [
        new FloatingButtonItem("select", "Select", ArcIcons.MousePointer, Shortcut: "V"),
        new FloatingButtonItem("zoom-in", "Zoom in", ArcIcons.Plus, Shortcut: "+"),
        FloatingButtonItem.Separator(),
        new FloatingButtonItem("share", "Share", ArcIcons.Share2, IsIconOnly: false),
    ],
};
```

## Anatomy and states

### Anatomy

1. **Tray container (`role="toolbar"`)**: rounded tray (`rounded-[16px] p-1 gap-0.5`) styled either as `Muted` (`bg-foreground/[0.045]`) or `Floating` (`border border-border bg-surface-raised shadow-floating`).
2. **Shared gliding highlight (`data-slot="arc-floating-highlight"`)**: a single pointer-transparent `Span` (`rounded-[12px]`) behind the items that updates `transform`, `width`, `height`, and `opacity` imperatively without rebuilding the component.
3. **Toolbar buttons (`data-slot="arc-floating-item"`)**: `36px` tall (`30px` when `Size == ControlSize.Small`); square when `iconOnly` is resolved (`FloatingButtonItem.IsIconOnly ?? group.IsIconOnly`), or padded text+icon pills otherwise.
4. **Separators (`role="separator"`)**: created via `FloatingButtonItem.Separator()` (or `IsSeparator: true`), rendering a `1px` vertical hairline in horizontal trays and a `1px` horizontal rule in vertical rails.
5. **Automatic [Tooltip](/arc/tooltip) hints**: any item with `iconOnly == true` or a non-empty `Shortcut` automatically wraps in a `Tooltip` showing `"{Label}  {Shortcut}"` (or `Label`).

### Variants, sizes, and states

- **`FloatingButtonGroupVariant`**: `Muted` (default translucent tint for trays beside content) and `Floating` (raised surface with `shadow-floating` for trays hovering over content).
- **`ControlSize`**: `Small` (`30px` height, `14px` icons) and `Medium` (`36px` height, `16px` icons; `Large` shares `Medium` tray proportions).
- **Pressed toggles & disabled items**: `Pressed="true"` adds `bg-control-on-subtle text-foreground`, `aria-pressed="true"`, and `data-pressed="true"`; `Disabled="true"` dims opacity to `40%` and suppresses hover highlight and click handling.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Imperative gliding highlight**: moving between enabled items transitions the shared highlight's position and dimensions cleanly via `ApplyHighlightImperatively()` without triggering `Build()` rebuilds (`data-glide="true"` after the first target).
- **Press contraction**: holding pointer down on an item scales the highlight behind it to `0.965x` (`data-pressing="true"`) while the button glyphs themselves stay stationary.
- **Reveal & hide**: entering the tray brings the highlight in from `0.94x` to `1.0x`; leaving the tray or moving focus outside fades its `opacity` back to `0`.

## Accessibility and keyboard

- Container sets `role="toolbar"`, `aria-label` (from `Label`), and `aria-orientation` (`horizontal` or `vertical`).
- Every item renders as `<button type="button">` with `aria-label` set to `item.Label` (essential for icon-only items), `aria-pressed="true"` when `Pressed` is `true`, and standard `focus-visible:ring-2` styling.
- Keyboard shortcuts in `FloatingButtonItem.Shortcut` are tooltip/display hints only; bind actual global key handlers in your view or window when shortcuts should trigger while the tray lacks focus.

## API reference

Public properties and callbacks on `FloatingButtonGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `IsIconOnly` | `bool` | `false` | Default icon-only display mode for items that do not override `FloatingButtonItem.IsIconOnly`. |
| `Items` | `IReadOnlyList<FloatingButtonItem>` | `[]` | Action buttons and separators (`FloatingButtonItem.Separator()`) rendered inside the tray. |
| `Label` | `string` | `"Actions"` | Accessible toolbar name assigned to `aria-label`. |
| `Orientation` | `Orientation` | `Orientation.Horizontal` | Arranges items in a horizontal row (`Horizontal`) or vertical column (`Vertical`). |
| `Size` | `ControlSize` | `ControlSize.Medium` | Button height scale (`Small` = `30px`, `Medium` = `36px`; `Large` uses `Medium` sizing). |
| `TooltipPlacement` | `Side?` | `null` | Overrides tooltip placement (`Top` for horizontal and `Right` for vertical when `null`). |
| `Variant` | `FloatingButtonGroupVariant` | `FloatingButtonGroupVariant.Muted` | Tray surface style (`Muted` translucent tint or `Floating` raised overlay). |
| `OnAction` | `Action<FloatingButtonItem>?` | `null` | Invoked whenever any enabled item is clicked (after `item.OnSelect`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the tray root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `FloatingButtonItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable key used for element tracking and focus/hover highlight mapping. |
| `Label` | `string` | `—` | Visible button text (when not icon-only), tooltip title, and `aria-label`. |
| `Icon` | `SvgDocument?` | `null` | Optional icon rendered at `16px` (`Medium`) or `14px` (`Small`). |
| `OnSelect` | `Action?` | `null` | Per-item click callback invoked before `FloatingButtonGroup.OnAction`. |
| `IsIconOnly` | `bool?` | `null` | Per-item icon-only override (`null` inherits `FloatingButtonGroup.IsIconOnly`). |
| `Disabled` | `bool` | `false` | Disables clicking, dims opacity, and skips hover highlight targeting. |
| `Pressed` | `bool` | `false` | Marks the item as an active toggle (`aria-pressed="true"` and subtle active fill). |
| `Shortcut` | `string?` | `null` | Optional keyboard shortcut hint appended to the automatic [Tooltip](/arc/tooltip). |
| `IsSeparator` | `bool` | `false` | Renders a `role="separator"` hairline instead of a button (convenient via `FloatingButtonItem.Separator()`). |

### `FloatingButtonGroupVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Muted` | `0` | Quiet translucent surface (`bg-foreground/[0.045]`) for toolbars beside content. |
| `Floating` | `1` | Elevated overlay tray (`bg-surface-raised` with border and `shadow-floating`) for floating over content. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact `30px` button height and `14px` icon size. |
| `Medium` | `1` | Standard `36px` button height and `16px` icon size. |
| `Large` | `2` | Uses the `36px` tray proportions of `Medium`. |

### `Orientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Horizontal` | `0` | Lays buttons out in a horizontal row with vertical separators and `Top` default tooltips. |
| `Vertical` | `1` | Stacks buttons in a vertical column with horizontal separators and `Right` default tooltips. |

### `Side` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Top` | `0` | Places automatic item tooltips above the tray. |
| `Right` | `1` | Places automatic item tooltips to the right of the tray. |
| `Bottom` | `2` | Places automatic item tooltips below the tray. |
| `Left` | `3` | Places automatic item tooltips to the left of the tray. |

## Related

- [Button group](/arc/button-group): Joins related buttons into one shared bordered surface with merged seams.
- [Expanding button group](/arc/expanding-button-group): Compact icon pill where hovered or focused items expand their labels inline.
- [Segmented control](/arc/segmented-control): Mutually exclusive option selector with an active sliding pill.
- [Tooltip](/arc/tooltip): Floating label popup automatically wired for icon-only and shortcut items.
- [Dropdown menu](/arc/dropdown-menu): Overflow command list when a toolbar exceeds six or seven actions.

## Source

- `src/AwA.Arc.Primitives/Buttons/FloatingButtonGroup.cs`
- NuGet package: `AwAUI.Arc`
