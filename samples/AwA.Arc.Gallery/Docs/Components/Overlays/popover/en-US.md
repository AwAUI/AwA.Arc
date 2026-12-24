---
title: "Popover"
summary: "Anchored non-modal floating panel with collision flipping, cross-axis alignment, and directional popup animation."
---

<Demo name="Small Form" />

## When to use

`Popover` displays a compact interactive panel anchored to a trigger control without blocking the underlying page by default. Because it stays aligned to the trigger and flips automatically when space is tight, it lets users adjust filters, edit inline settings, or pick options without losing their place in a table or canvas.

- **List toolbar filters**: open a compact status or date filter panel from a toolbar button so the table behind it updates in place.
- **Share and quick settings**: expose link permissions or display toggles next to a document header button without navigating to a settings screen.
- **Column visibility or view options**: let users toggle table columns or density presets directly above a data grid.
- **Compact inline editors**: open a small form or color/tag picker beside a canvas selection or property row.

## When not to use

- **One-line read-only hints on hover or focus**: use [Tooltip](/arc/tooltip), which requires no click and carries no interactive controls.
- **Read-only person or link previews on hover**: use [Hover card](/arc/hover-card), which opens on hover delay and keeps focus on the trigger.
- **Critical confirmations or destructive actions**: use [Dialog](/arc/dialog) so clicking outside does not silently discard the decision.
- **Action command lists with menu semantics**: use [Dropdown menu](/arc/dropdown-menu) or [Context menu](/arc/context-menu).
- **Long multi-section forms**: use [Drawer](/arc/drawer) or a dedicated page when content needs vertical scrolling beside the workspace.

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

<Popover>
    <PopoverTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">Filter</Button>
    </PopoverTrigger>
    <PopoverContent Side="@Side.Bottom" Align="@PopperAlign.Center" class="w-72">
        <text class="text-sm font-semibold">Status</text>
        <Input Size="@ControlSize.Small" Placeholder="Any" />
        <Button Size="@ControlSize.Small" class="w-full">Apply</Button>
    </PopoverContent>
</Popover>
```

### C# usage

```csharp
using AwA.Arc;

var popover = new Popover
{
    Children =
    [
        new PopoverTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Filter"] }],
        },
        new PopoverContent
        {
            Side = Side.Bottom,
            Align = PopperAlign.Center,
            SideOffset = 6f,
            Class = "w-72",
            Children =
            [
                new Input { Size = ControlSize.Small, Placeholder = "Any" },
                new Button { Size = ControlSize.Small, Class = "w-full", Children = ["Apply"] },
            ],
        },
    ],
};
```

## Examples

### Sides

`PopoverContent` positions along your preferred `Side` (`Top`, `Bottom`, `Left`, or `Right`) and automatically flips or shifts when `AvoidCollisions` is enabled.

<Demo name="Sides" />

## Anatomy and states

1. **`Popover`**: root controller managing `Open` / `DefaultOpen`, `OpenChanged` / `OnOpenChange`, and optional `Modal` behavior (`false` by default).
2. **`PopoverTrigger`**: toggles the popover on click or keyboard activation (`AsChild="true"` merges trigger semantics onto a child `Button`).
3. **`PopoverContent`**: portals an elevated `PopperContent` surface (`min-w-[12rem]`, `max-w-[min(22rem,calc(100vw-20px))]`, `w-72`, `rounded-panel`, `p-4`, `shadow-floating`) with collision awareness and dismiss hooks.

### Placement, alignment, and modal mode

- Use `Side` (`Side.Bottom` by default) and `Align` (`PopperAlign.Start`, `Center`, `End`) to keep the floating panel inside the viewport—for instance, `Align = PopperAlign.End` for triggers near the right edge of a toolbar.
- Adjust `SideOffset` (default `6f`) and `CollisionPadding` (default `8f`) to control spacing from the trigger and viewport edges.
- Set `Modal="true"` when pointer events outside the popover must be swallowed until the user dismisses it.

### Best practices

- **Keep forms compact**: limit popovers to a few fields and a clear primary action button; move multi-step or scrollable editors into a [Drawer](/arc/drawer).
- **Use specific trigger labels**: prefer `"Filter orders"` or `"Columns"` over vague `"More"` buttons.
- **Close after completion**: in controlled mode (`Open` + `OpenChanged`), set `Open` to `false` once the filter or setting applies so the user sees the updated page.
- **Provide accessible labels for icon triggers**: pass `aria-label` via `Rest` when the trigger shows only an icon.

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Animates from `--aw-popper-transform-origin` using `animate-arc-menu-in` and `animate-arc-menu-out` so the panel scales and settles toward its resolved placement edge.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays directional scale/translation motion, **Reduced** degrades to short opacity fades, and **Off** snaps immediately.

## Accessibility and keyboard

- Opening moves focus into `PopoverContent` (customizable via `OnOpenAutoFocus`); dismissing via `Escape` or outside interaction restores focus to `PopoverTrigger` (customizable via `OnCloseAutoFocus`).
- When `Modal` is `false` (default), the rest of the page stays accessible; when `Modal` is `true`, outside pointer interactions are blocked and focus stays trapped.
- Use `OnEscapeKeyDown`, `OnPointerDownOutside`, `OnFocusOutside`, and `OnInteractOutside` on `PopoverContent` to intercept or cancel dismissal when needed.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` on trigger | Toggles the popover open or closed and moves focus into the panel on open. |
| `Tab` / `Shift+Tab` | Navigates through interactive controls inside `PopoverContent`. |
| `Escape` | Closes the popover and returns focus to `PopoverTrigger`. |

## API reference

### `Popover`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Modal` | `bool` | `false` | When `true`, traps focus and blocks outside pointer events. |
| `Open` | `bool?` | `null` | Controlled open state; pair with `OpenChanged` to keep state synchronized. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked when the open state changes. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes. |
| `Children` | `NodeList?` | `null` | Child sub-components (`PopoverTrigger`, `PopoverContent`). |

### `PopoverTrigger`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AsChild` | `bool` | `false` | Merges trigger attributes and click/keyboard handlers directly onto the child element. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the trigger. |
| `Children` | `NodeList?` | `null` | Trigger label or wrapped child element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the trigger element. |

### `PopoverContent`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Side` | `Side` | `Side.Bottom` | Preferred placement side relative to `PopoverTrigger` (`Top`, `Right`, `Bottom`, `Left`). |
| `SideOffset` | `float` | `6f` | Distance in pixels between trigger and popover surface. |
| `Align` | `PopperAlign` | `PopperAlign.Center` | Alignment along the cross-axis (`Start`, `Center`, `End`). |
| `AlignOffset` | `float` | `0f` | Cross-axis pixel offset along the trigger edge. |
| `AvoidCollisions` | `bool` | `true` | Flips and shifts the popover to stay inside viewport bounds. |
| `CollisionPadding` | `float` | `8f` | Minimum viewport margin in pixels when resolving collisions. |
| `Sticky` | `PopperSticky` | `PopperSticky.Partial` | Controls how the popover sticks to its trigger during scroll. |
| `HideWhenDetached` | `bool` | `false` | Hides the popover when its anchor scrolls completely out of view. |
| `ZOrder` | `int` | `0` | Portal stacking order override. |
| `OnOpenAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | Intercepts or customizes initial focus when opening. |
| `OnCloseAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | Intercepts or customizes focus restoration when closing. |
| `OnEscapeKeyDown` | `Action<DismissableLayerEvent<Element>>?` | `null` | Called when `Escape` is pressed; call `PreventDefault()` to block dismissal. |
| `OnPointerDownOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | Called when a pointer press occurs outside the popover surface. |
| `OnFocusOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | Called when focus moves outside the popover surface. |
| `OnInteractOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | Called on any pointer or focus interaction outside the surface. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the popover surface (default `w-72`). |
| `Children` | `NodeList?` | `null` | Interactive controls rendered inside the popover. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the surface element. |

## Related

- [Dialog](/arc/dialog): Centered modal surface with scrim backdrop, Arc surface radius, and spring entrance.
- [Drawer](/arc/drawer): Edge-docked sliding modal panel supporting Left, Right, Top, and Bottom sides.
- [Bottom sheet](/arc/bottom-sheet): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Hover card](/arc/hover-card): Rich preview card triggered on hover/focus with configurable open and close delays.
- [Tooltip](/arc/tooltip): High-contrast pill hint displayed on pointer hover or keyboard focus.
- [Dropdown menu](/arc/dropdown-menu): Arrow-key navigable action list anchored to a trigger.

## Source

- `src/AwA.Arc.Primitives/Overlays/Popover.cs`
- NuGet package: `AwAUI.Arc`
