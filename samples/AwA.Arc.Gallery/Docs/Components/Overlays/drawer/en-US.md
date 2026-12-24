---
title: "Drawer"
summary: "Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides."
---

<Demo name="Preview" />

## When to use

`Drawer` — Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.

- Use for edge-docked detail, navigation, filters, or secondary workflows that benefit from more vertical space.
- **Focused tasks and confirmations**: interrupt the flow only when an action needs explicit input, review, or destructive sign-off.
- **Anchored contextual detail**: display rich previews, forms, or tooltips beside a trigger without navigating away.
- **Multi-column drawers and sheets**: slide secondary editors or mobile-style filters smoothly over the workspace.

## When not to use

- Use dialog for a centered blocking decision and popover for lightweight non-modal anchored content.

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

## Examples

### Sides

Dock a Drawer along any of the four viewport edges: Right, Left, Top, or Bottom.

<Demo name="Sides" />

## Anatomy and states

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Drawer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Modal` | `bool` | `true` | Locks background pointer events and traps keyboard focus while open. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when open state changes. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |

## Related

- [Dialog](/arc/dialog): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Bottom sheet](/arc/bottom-sheet): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](/arc/popover): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](/arc/hover-card): Rich preview card triggered on hover/focus with configurable open and close delays.
- [Hover card profile](/arc/hover-card-profile): Rich user profile card with avatar, role badge, bio, stats and follow toggle.

## Source

- `src/AwA.Arc.Primitives/Overlays/Drawer.cs`
- NuGet package: `AwAUI.Arc`
