---
title: "Drawer"
summary: "Edge-docked sliding modal panel supporting Left, Right, Top, and Bottom viewport edges."
---

<Demo name="Preview" />

## When to use

`Drawer` slides in from any edge of the viewport while keeping part of the underlying page visible behind a light scrim. It works best for secondary workflows tied closely to the active view—such as filtering a table, inspecting a record, or editing item settings—without losing scroll position or page context.

- **List filters in an admin console**: open a `DrawerSide.Right` panel for status, date range, and owner filters while the filtered table remains visible on the left.
- **Record and invoice inspectors**: select an order or invoice row to inspect line items, payment history, and notes in a side drawer, then close it to pick the next row.
- **Contextual item settings**: dock a `DrawerSide.Left` or `DrawerSide.Right` editor beside a canvas or catalog view.
- **Long forms too tall for a dialog**: accommodate multi-section forms or vendor onboarding details that require comfortable vertical scrolling.

## When not to use

- **Short blocking confirmations** (such as deleting a workspace): use [Dialog](/arc/dialog) so the question and decision buttons sit centered in immediate view.
- **Mobile-first sheets with multi-height detents**: use [Bottom sheet](/arc/bottom-sheet), which supports peek stops and rubber-band drag gestures.
- **Small non-modal controls anchored to a button**: use [Popover](/arc/popover) instead of an edge-docked modal panel.
- **Persistent workspace navigation or split views**: use [Tabs](/arc/tabs) or [Resizable panels](/arc/resizable-panels) when both panes should stay permanently visible.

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

<Drawer>
    <DrawerTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">Open Filters</Button>
    </DrawerTrigger>
    <DrawerContent Side="@DrawerSide.Right">
        <DrawerHeader>
            <DrawerTitle>Filters</DrawerTitle>
            <DrawerDescription>Narrow the list without leaving it.</DrawerDescription>
        </DrawerHeader>
        <Switch Label="Only open invoices" DefaultChecked="true" />
        <DrawerFooter>
            <DrawerClose AsChild="true">
                <Button>Apply</Button>
            </DrawerClose>
        </DrawerFooter>
    </DrawerContent>
</Drawer>
```

### C# usage

```csharp
using AwA.Arc;

var drawer = new Drawer
{
    Children =
    [
        new DrawerTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Open Filters"] }],
        },
        new DrawerContent
        {
            Side = DrawerSide.Right,
            Children =
            [
                new DrawerHeader
                {
                    Children =
                    [
                        new DrawerTitle { Children = ["Filters"] },
                        new DrawerDescription { Children = ["Narrow the list without leaving it."] },
                    ],
                },
                new Switch { Label = "Only open invoices", DefaultChecked = true },
                new DrawerFooter
                {
                    Children =
                    [
                        new DrawerClose
                        {
                            AsChild = true,
                            Children = [new Button { Children = ["Apply"] }],
                        },
                    ],
                },
            ],
        },
    ],
};
```

## Examples

### Sides

Dock a `Drawer` along any of the four viewport edges—`Right`, `Left`, `Top`, or `Bottom`—via `DrawerContent.Side`.

<Demo name="Sides" />

## Anatomy and states

1. **`Drawer`**: root disclosure container managing `Open` / `DefaultOpen`, `OpenChanged` / `OnOpenChange`, and `Modal` focus trapping.
2. **`DrawerTrigger` / `DrawerClose`**: opens or closes the enclosing drawer (`AsChild="true"` forwards behavior onto a child `Button`).
3. **`DrawerContent`**: portals the backdrop scrim (`bg-scrim`) and edge-docked panel (`bg-surface-raised`, `p-6`, `shadow-floating`, `22 px` inner corner radius), setting `data-side` (`right`, `left`, `top`, or `bottom`) to orient layout and slide animations. Includes an optional `32 px` circular close button (`ShowCloseButton`, `CloseLabel`).
4. **`DrawerHeader` / `DrawerTitle` / `DrawerDescription`**: header stack with `pr-8` clearance for the close button and accessible heading/description linkage.
5. **`DrawerFooter`**: bottom-pinned (`mt-auto`) action row for reset and apply buttons.

### Side geometry and responsiveness

- **`DrawerSide.Left` / `DrawerSide.Right`**: spans full height (`h-full`), `w-3/4` up to `max-w-[min(480px,calc(100vw-1rem))]`, with `rounded-r-[22px]` or `rounded-l-[22px]` inner corners.
- **`DrawerSide.Top` / `DrawerSide.Bottom`**: spans full viewport width (`w-full`) up to `max-h-[min(512px,85vh)]`, with `rounded-b-[22px]` or `rounded-t-[22px]` inner corners.

### Best practices

- **Keep edge conventions consistent**: use `Right` for detail inspectors and filters, `Left` for secondary trees or pickers, and `Top`/`Bottom` for horizontal command or log strips.
- **Pair `DrawerTitle` and `DrawerDescription`**: keep titles concise (`"Filters"`, `"INV-2041"`) so screen readers announce context immediately.
- **Guard unsaved edits**: use `OnEscapeKeyDown` or `OnPointerDownOutside` on `DrawerContent` to prevent accidental dismissal while a form has pending changes.

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** slides the panel smoothly from the `data-side` edge (`animate-arc-drawer-in` / `animate-arc-drawer-out`) while fading the scrim (`animate-arc-backdrop-in` / `animate-arc-backdrop-out`), **Reduced** uses short opacity fades without directional slides, and **Off** snaps immediately.

## Accessibility and keyboard

- When `Modal` is `true` (default), pointer interaction outside the drawer is blocked and focus is trapped within `DrawerContent`.
- Opening auto-focuses inside the drawer (`OnOpenAutoFocus`); closing restores focus to `DrawerTrigger` (`OnCloseAutoFocus`).
- **ARIA attributes**: modal dialog semantics provided by `AwAUI.Controls.Primitives.Dialog`, linked title/description, and `aria-label` (defaults to `CloseLabel = "Close"`) on the built-in close button.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through controls inside the drawer. |
| `Enter` / `Space` | Activates the focused button, `DrawerTrigger`, or `DrawerClose`. |
| `Escape` | Closes the drawer (unless cancelled via `OnEscapeKeyDown`). |

## API reference

### `Drawer`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Modal` | `bool` | `true` | Locks background pointer events and traps keyboard focus while open. |
| `Open` | `bool?` | `null` | Controlled open state; combine with `OpenChanged` to synchronize state. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked when the open state changes. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when the open state changes. |
| `Children` | `NodeList?` | `null` | Child sub-components (`DrawerTrigger`, `DrawerContent`). |

### `DrawerContent`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Side` | `DrawerSide` | `DrawerSide.Right` | Viewport edge from which the panel slides in (`Right`, `Left`, `Top`, `Bottom`). |
| `ShowCloseButton` | `bool` | `true` | Renders the built-in 32 px close button in the top-right corner. |
| `CloseLabel` | `string` | `"Close"` | Accessible `aria-label` for the built-in close button. |
| `ZOrder` | `int` | `0` | Portal stacking order override. |
| `OnOpenAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | Intercepts or customizes initial focus when opening. |
| `OnCloseAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | Intercepts or customizes focus restoration when closing. |
| `OnEscapeKeyDown` | `Action<DismissableLayerEvent<Element>>?` | `null` | Called when `Escape` is pressed; call `PreventDefault()` to block dismissal. |
| `OnPointerDownOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | Called when a pointer press occurs outside the drawer surface. |
| `OnFocusOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | Called when focus moves outside the drawer surface. |
| `OnInteractOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | Called on any pointer or focus interaction outside the drawer. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the drawer surface. |
| `Children` | `NodeList?` | `null` | Drawer header, body, and footer content. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the content element. |

### `DrawerTrigger`, `DrawerClose`, `DrawerHeader`, `DrawerTitle`, `DrawerDescription`, `DrawerFooter`

| Component | Key properties | Description |
| --- | --- | --- |
| `DrawerTrigger` / `DrawerClose` | `AsChild` (`bool`), `Class`, `Children`, `Rest` | Opens or closes the enclosing `Drawer`; set `AsChild="true"` when wrapping an Arc `Button`. |
| `DrawerHeader` / `DrawerFooter` | `Class`, `Children`, `Rest` | Header stack (with close-button clearance) and bottom-pinned footer action row (`mt-auto`). |
| `DrawerTitle` / `DrawerDescription` | `Class`, `Children`, `Rest` | Accessible heading and secondary description linked to the drawer surface. |

## Supporting types

### `DrawerSide` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Right` | `0` | Slides in from the right edge of the viewport (default). |
| `Left` | `1` | Slides in from the left edge of the viewport. |
| `Top` | `2` | Slides down from the top edge of the viewport. |
| `Bottom` | `3` | Slides up from the bottom edge of the viewport. |

## Related

- [Dialog](/arc/dialog): Centered modal surface with scrim backdrop, Arc surface radius, and spring entrance.
- [Bottom sheet](/arc/bottom-sheet): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](/arc/popover): Anchored floating panel with collision flipping and directional popup animation.
- [Resizable panels](/arc/resizable-panels): Persistent split panes that users resize directly within the page layout.
- [Tabs](/arc/tabs): In-place section switching when content belongs inside the page rather than an overlay.

## Source

- `src/AwA.Arc.Primitives/Overlays/Drawer.cs`
- NuGet package: `AwAUI.Arc`
