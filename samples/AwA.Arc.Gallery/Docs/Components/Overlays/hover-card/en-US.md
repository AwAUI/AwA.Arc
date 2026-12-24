---
title: "Hover card"
summary: "Rich preview card triggered on hover/focus with configurable open and close delays."
---

<Demo name="Mention" />

## When to use

`HoverCard` — Rich preview card triggered on hover/focus with configurable open and close delays.

- Use when you need rich preview card triggered on hover/focus with configurable open and close delays.
- **Focused tasks and confirmations**: interrupt the flow only when an action needs explicit input, review, or destructive sign-off.
- **Anchored contextual detail**: display rich previews, forms, or tooltips beside a trigger without navigating away.
- **Multi-column drawers and sheets**: slide secondary editors or mobile-style filters smoothly over the workspace.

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<HoverCard OpenDelayMs="200" CloseDelayMs="150">
    <HoverCardTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Ghost">@@maya</Button>
    </HoverCardTrigger>
    <HoverCardContent class="w-80">
        <div class="flex items-start gap-3">
            <Avatar Name="Maya Chen" Status="@PresenceStatus.Online" />
            <div class="flex flex-col gap-1">
                <text class="text-sm font-semibold">Maya Chen</text>
                <text class="text-xs text-secondary">Product designer, Payments.</text>
            </div>
        </div>
    </HoverCardContent>
</HoverCard>
```

## Anatomy and states

Use HoverCard for read-only supplementary context; use Popover when the user needs to click inputs or submit forms.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Rich preview card triggered on hover/focus with configurable open and close delays.
- Hover- and focus-triggered floating card with configurable open and close delays.
- **ARIA attributes**: `aria-controls`, `aria-expanded`, `aria-haspopup`, `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Rich preview card triggered on hover/focus with configurable open and close delays.
- **Responsive**: Hover- and focus-triggered floating card with configurable open and close delays.
- **Responsive**: Use HoverCard for read-only supplementary context; use Popover when the user needs to click inputs or submit forms.

## API reference

Public properties and callbacks on `HoverCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CloseDelayMs` | `int` | `150` | Grace period in milliseconds before closing after pointer leave. |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `OpenDelayMs` | `int` | `250` | Delay in milliseconds before opening on pointer hover. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |

## Related

- [Dialog](/arc/dialog): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](/arc/drawer): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](/arc/bottom-sheet): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](/arc/popover): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card profile](/arc/hover-card-profile): Rich user profile card with avatar, role badge, bio, stats and follow toggle.

## Source

- `src/AwA.Arc.Primitives/Overlays/HoverCard.cs`
- NuGet package: `AwAUI.Arc`
