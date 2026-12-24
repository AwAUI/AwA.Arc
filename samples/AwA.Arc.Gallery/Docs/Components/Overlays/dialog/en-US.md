---
title: "Dialog"
summary: "Centered modal surface with scrim backdrop, Arc surface radius and spring entrance."
---

<Demo name="Short Form" />

## When to use

`Dialog` — Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.

- Use for a focused modal task that must interrupt the current flow, such as confirmation or a short form.
- **Focused tasks and confirmations**: interrupt the flow only when an action needs explicit input, review, or destructive sign-off.
- **Anchored contextual detail**: display rich previews, forms, or tooltips beside a trigger without navigating away.
- **Multi-column drawers and sheets**: slide secondary editors or mobile-style filters smoothly over the workspace.

## When not to use

- Use drawer for side-panel detail or navigation, bottom-sheet for mobile-first contextual actions, popover for non-modal anchored content, and toast for transient status.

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

## Examples

### Confirmation

Pair Dialog with a Danger primary action for irreversible operations.

<Demo name="Confirmation" />

## Anatomy and states

Always provide DialogTitle and DialogDescription inside DialogHeader so screen readers announce the modal context.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.

## Accessibility and keyboard

- Always provide DialogTitle and DialogDescription inside DialogHeader so screen readers announce the modal context.
- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Dialog`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | Initial open state when uncontrolled. |
| `Modal` | `bool` | `true` | Traps focus and blocks pointer interaction with background elements. |
| `Open` | `bool?` | `null` | Controlled open state; omit for uncontrolled DialogTrigger toggling. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the dialog opens or dismisses via backdrop, Escape, or DialogClose. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |

## Related

- [Drawer](/arc/drawer): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](/arc/bottom-sheet): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](/arc/popover): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](/arc/hover-card): Rich preview card triggered on hover/focus with configurable open and close delays.
- [Hover card profile](/arc/hover-card-profile): Rich user profile card with avatar, role badge, bio, stats and follow toggle.

## Source

- `src/AwA.Arc.Primitives/Overlays/Dialog.cs`
- NuGet package: `AwAUI.Arc`
