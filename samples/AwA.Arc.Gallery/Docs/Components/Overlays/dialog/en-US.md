---
title: "Dialog"
summary: "Centered modal surface with scrim backdrop, focus trapping, Escape dismissal, and spring entrance."
---

<Demo name="Short Form" />

## When to use

`Dialog` presents a centered modal surface that interrupts the current workflow so the user can make a decision, review consequences, or complete a focused short form before returning to the underlying view. While open in modal mode, it dims the background with a scrim, traps keyboard focus inside the surface, and returns focus to the trigger when dismissed.

- **Destructive confirmations**: warn users before deleting a project, revoking an API key, or cancelling a subscription, pairing a `ButtonVariant.Danger` confirmation button with a safe `ButtonVariant.Secondary` cancel button.
- **Focused short forms**: rename a workspace, invite a member, or enter a payout reference without navigating away from the current screen.
- **Policy or billing acknowledgements**: require explicit review of plan changes or terms before continuing to the next step.
- **Multi-step inline prompts**: update header copy and body steps inside one persistent modal surface instead of stacking multiple dialogs.

## When not to use

- **Long forms, filters, or record details** that benefit from keeping the underlying list visible: use [Drawer](/arc/drawer), which docks to a viewport edge and scrolls long bodies comfortably.
- **Mobile-first sheets that rest at a peek height**: use [Bottom sheet](/arc/bottom-sheet), which supports multi-detent heights and drag-to-dismiss gestures.
- **Lightweight anchored controls** that should not block the page: use [Popover](/arc/popover) without a backdrop scrim.
- **Inline status banners or transient feedback**: use [Alert](/arc/alert) for persistent page messages and [Toast](/arc/toast) for brief auto-dismissing notifications.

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

<Dialog>
    <DialogTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">Rename project</Button>
    </DialogTrigger>
    <DialogContent>
        <DialogHeader>
            <DialogTitle>Rename project</DialogTitle>
            <DialogDescription>Choose a short name your team will recognize.</DialogDescription>
        </DialogHeader>
        <Input @bind-Value="_name" Placeholder="Atlas redesign" />
        <DialogFooter>
            <DialogClose AsChild="true">
                <Button Variant="@ButtonVariant.Secondary">Cancel</Button>
            </DialogClose>
            <Button @onclick="Save">Save</Button>
        </DialogFooter>
    </DialogContent>
</Dialog>
```

### C# usage

```csharp
using AwA.Arc;

var dialog = new Dialog
{
    Children =
    [
        new DialogTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Rename project"] }],
        },
        new DialogContent
        {
            Children =
            [
                new DialogHeader
                {
                    Children =
                    [
                        new DialogTitle { Children = ["Rename project"] },
                        new DialogDescription { Children = ["Choose a short name your team will recognize."] },
                    ],
                },
                new Input { Placeholder = "Atlas redesign" },
                new DialogFooter
                {
                    Children =
                    [
                        new DialogClose
                        {
                            AsChild = true,
                            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Cancel"] }],
                        },
                        new Button { Children = ["Save"], OnClick = _ => Save() },
                    ],
                },
            ],
        },
    ],
};
```

## Examples

### Confirmation

Pair `Dialog` with a `ButtonVariant.Danger` primary action for irreversible operations, keeping the safe cancellation button on the left and the destructive action on the right.

<Demo name="Confirmation" />

## Anatomy and states

`Dialog` is composed of modular sub-components:

1. **`Dialog`**: root state provider supporting controlled (`Open` + `OpenChanged` / `OnOpenChange`) or uncontrolled (`DefaultOpen` + `DialogTrigger`) disclosure and `Modal` focus trapping.
2. **`DialogTrigger`**: wraps or renders the interactive trigger element (`AsChild="true"` merges trigger props directly onto the child `Button`).
3. **`DialogContent`**: portals the backdrop scrim (`bg-scrim`) and centered modal surface (`max-w-[min(440px,calc(100%-2rem))]`, `rounded-surface`, `p-6`, `shadow-floating`), plus an optional `32 px` circular close button (`ShowCloseButton`, `CloseLabel`).
4. **`DialogHeader` / `DialogTitle` / `DialogDescription`**: structured header stack (`pr-8` clearance for the close button) providing accessible heading and description semantics.
5. **`DialogFooter`**: responsive action row (`flex-col-reverse sm:flex-row sm:justify-end`) for cancel and primary buttons.
6. **`DialogClose`**: closes the enclosing dialog on activation.

### Controlled dismissal and outside interaction

In asynchronous flows such as saving a form, bind `Open` to state (`Open="@_open"` / `OpenChanged`) and close the dialog only after the async operation succeeds. To prevent accidental dismissal while saving, intercept `OnEscapeKeyDown`, `OnPointerDownOutside`, or `OnInteractOutside` on `DialogContent` and call `e.PreventDefault()` while busy.

### Best practices

- **Keep titles explicit**: frame confirmation titles as clear questions naming the affected object (e.g., `"Delete Atlas redesign?"`) rather than generic `"Are you sure?"`.
- **Match action verbs to outcomes**: label buttons with the specific action (`"Delete project"`, `"Save name"`) rather than `"OK"` or `"Yes"`.
- **Always include `DialogTitle` and `DialogDescription`**: screen readers rely on these nodes to announce the modal purpose.
- **Avoid dialog stacking**: handle multi-step flows within one `Dialog` surface or move complex workflows to a [Drawer](/arc/drawer).

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays backdrop fade (`animate-arc-backdrop-in` / `animate-arc-backdrop-out`) and spring surface entrance/exit (`animate-arc-dialog-in` / `animate-arc-dialog-out`), **Reduced** degrades to short opacity fades without scale or vertical translation, and **Off** snaps immediately.
- The top-right close button applies `arc-press-96` tactile press feedback when activated.

## Accessibility and keyboard

- When `Modal` is `true` (default), background pointer events are blocked and keyboard focus is trapped inside `DialogContent`.
- Opening auto-focuses the first focusable control (customizable via `OnOpenAutoFocus`); closing restores focus to the `DialogTrigger` (customizable via `OnCloseAutoFocus`).
- **ARIA attributes**: modal `dialog` role semantics wired through `AwAUI.Controls.Primitives.Dialog`, heading/description linkage via `DialogTitle` and `DialogDescription`, and `aria-label` (defaults to `CloseLabel = "Close"`) on the built-in close button.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus forward or backward through controls inside `DialogContent`, wrapping within the modal scope. |
| `Enter` / `Space` | Activates the focused button, `DialogTrigger`, or `DialogClose`. |
| `Escape` | Dismisses the dialog (unless intercepted via `OnEscapeKeyDown`). |

## API reference

### `Dialog`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | Initial open state when uncontrolled. |
| `Modal` | `bool` | `true` | Traps focus and blocks pointer interaction with background elements. |
| `Open` | `bool?` | `null` | Controlled open state; omit for uncontrolled `DialogTrigger` toggling. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked when the open state changes. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the dialog opens or dismisses via backdrop, Escape, or `DialogClose`. |
| `Children` | `NodeList?` | `null` | Child sub-components (`DialogTrigger`, `DialogContent`). |

### `DialogContent`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ShowCloseButton` | `bool` | `true` | Renders the top-right 32 px close icon button inside the modal surface. |
| `CloseLabel` | `string` | `"Close"` | Accessible `aria-label` applied to the built-in close button. |
| `ZOrder` | `int` | `0` | Portal stacking order override. |
| `OnOpenAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | Intercepts or customizes initial focus when opening. |
| `OnCloseAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | Intercepts or customizes focus restoration when closing. |
| `OnEscapeKeyDown` | `Action<DismissableLayerEvent<Element>>?` | `null` | Called when `Escape` is pressed; call `PreventDefault()` to block dismissal. |
| `OnPointerDownOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | Called when a pointer press occurs outside the dialog surface. |
| `OnFocusOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | Called when focus moves outside the dialog surface. |
| `OnInteractOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | Called on any pointer or focus interaction outside the surface. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the modal surface (e.g. `sm:max-w-md`). |
| `Children` | `NodeList?` | `null` | Dialog header, body, and footer content. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the content element. |

### `DialogTrigger`, `DialogClose`, `DialogHeader`, `DialogTitle`, `DialogDescription`, `DialogFooter`

| Component | Key properties | Description |
| --- | --- | --- |
| `DialogTrigger` / `DialogClose` | `AsChild` (`bool`), `Class`, `Children`, `Rest` | Opens or closes the enclosing `Dialog`; set `AsChild="true"` when wrapping an Arc `Button`. |
| `DialogHeader` / `DialogFooter` | `Class`, `Children`, `Rest` | Layout stacks for header copy (with close-button right clearance) and responsive footer actions. |
| `DialogTitle` / `DialogDescription` | `Class`, `Children`, `Rest` | Accessible modal heading and secondary description linked to the dialog surface. |

## Related

- [Drawer](/arc/drawer): Edge-docked sliding modal panel supporting Left, Right, Top, and Bottom sides.
- [Bottom sheet](/arc/bottom-sheet): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](/arc/popover): Anchored floating panel with collision flipping and directional popup animation.
- [Alert](/arc/alert): Inline semantic feedback banner for persistent page messages.
- [Toast](/arc/toast): Transient status notification that dismisses automatically.

## Source

- `src/AwA.Arc.Primitives/Overlays/Dialog.cs`
- NuGet package: `AwAUI.Arc`
