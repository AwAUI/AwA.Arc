---
title: "Bottom sheet"
summary: "Bottom-docked modal sheet with a drag handle pill and backdrop dismissal."
---

<Demo name="Preview" />

## When to use

`BottomSheet` — Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.

- Use when you need bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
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

<BottomSheet Title="Weekend in Lisbon"
             Description="Drag the handle downward or click the scrim to dismiss."
             Trigger="@openTrigger">
    <Button Variant="@ButtonVariant.Ghost">Copy share link</Button>
    <Button Variant="@ButtonVariant.Ghost">Invite teammates</Button>
</BottomSheet>

@code {
    Node openTrigger => new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["Open bottom sheet"],
    };
}
```

## Anatomy and states

Grab the top pill handle and drag downward to dismiss, or tap outside the sheet on the scrim backdrop.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Bottom-docked Arc modal sheet with multi-detent snapping, upward RubberBand overscroll, MomentumProjector flick physics, continuous scrim opacity, and keyboard-accessible grabber.
- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `BottomSheet`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveDetentIndex` | `int?` | `null` | Controlled active detent index into Detents. |
| `DefaultDetentIndex` | `int` | `0` | Initial detent index when uncontrolled (default 0). |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Description` | `string?` | `null` | Supporting copy rendered beneath the title. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `ShowCloseButton` | `bool` | `false` | Optional 32px circular close button aligned with the header. |
| `Title` | `string?` | `null` | Accessible sheet heading rendered below the drag handle. |
| `Detents` | `double[]?` | `null` | Optional ascending viewport height fractions (e.g. `[0.45, 0.92]`). Omit for intrinsic content height. |
| `Trigger` | `Node?` | `null` | Element that opens the sheet when clicked. |
| `ActiveDetentIndexChanged` | `Action<int>?` | `null` | Raised when the active detent changes via drag or keyboard. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Children` | `NodeList?` | `null` | Scrollable sheet body content. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Dialog](/arc/dialog): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](/arc/drawer): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Popover](/arc/popover): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](/arc/hover-card): Rich preview card triggered on hover/focus with configurable open and close delays.
- [Hover card profile](/arc/hover-card-profile): Rich user profile card with avatar, role badge, bio, stats and follow toggle.

## Source

- `src/AwA.Arc.Primitives/Overlays/BottomSheet.cs`
- NuGet package: `AwAUI.Arc`
