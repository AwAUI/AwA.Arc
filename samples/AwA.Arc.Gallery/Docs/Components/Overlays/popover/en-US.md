---
title: "Popover"
summary: "Anchored floating panel with collision flipping and directional popup animation."
---

<Demo name="Small Form" />

## When to use

`Popover` — Anchored floating panel with collision flipping and directional popup animation.

- Use for lightweight anchored content or actions that should not block the underlying page.
- **Focused tasks and confirmations**: interrupt the flow only when an action needs explicit input, review, or destructive sign-off.
- **Anchored contextual detail**: display rich previews, forms, or tooltips beside a trigger without navigating away.
- **Multi-column drawers and sheets**: slide secondary editors or mobile-style filters smoothly over the workspace.

## When not to use

- Use tooltip for a short non-interactive hint and dialog/drawer when focus must be trapped in a modal workflow.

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

## Examples

### Sides

Popovers automatically flip on viewport collisions while honoring your preferred Side.

<Demo name="Sides" />

## Anatomy and states

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Anchored floating panel with collision flipping and directional popup animation.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Popover`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Modal` | `bool` | `false` | When true, traps focus and blocks outside pointer events. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |

## Related

- [Dialog](/arc/dialog): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](/arc/drawer): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](/arc/bottom-sheet): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Hover card](/arc/hover-card): Rich preview card triggered on hover/focus with configurable open and close delays.
- [Hover card profile](/arc/hover-card-profile): Rich user profile card with avatar, role badge, bio, stats and follow toggle.

## Source

- `src/AwA.Arc.Primitives/Overlays/Popover.cs`
- NuGet package: `AwAUI.Arc`
