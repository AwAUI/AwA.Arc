---
title: "Tooltip"
summary: "High-contrast floating pill hint displayed on pointer hover or keyboard focus."
---

<Demo name="Preview" />

## When to use

`Tooltip` wraps a trigger control to display a brief, high-contrast label when the user hovers with a pointer or moves keyboard focus onto it. It helps clarify controls that do not carry full inline labels—such as icon-only toolbar buttons, keyboard shortcuts, or truncated table values—and automatically dismisses when the pointer leaves, focus moves away, or the trigger is pressed.

- **Icon-only toolbar actions**: label compact formatting, print, or archive buttons (for example `"Bold (⌘B)"`) so users understand each action before clicking.
- **Truncated text in tables or cards**: reveal the full customer note or long identifier on hover when cell width forces an ellipsis.
- **Short rule hints beside controls**: explain a constraint in one brief phrase without crowding the surrounding form layout.

## When not to use

- **Interactive buttons, links, or form inputs**: use [Popover](/arc/popover), since `Tooltip` uses `pointer-events-none` and is never focusable.
- **Multi-row person or link previews**: use [Hover card](/arc/hover-card) with [Hover card profile](/arc/hover-card-profile) for structured rich cards.
- **Critical instructions that touch users must read**: place essential copy directly on the page or in helper text, because hover tooltips are not shown on touch input.
- **Field validation errors**: use the inline error message on [Input](/arc/input) rather than a transient hint that disappears on click.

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

<Tooltip Content="Copy link" Side="@Side.Top" DelayMs="150">
    <Button Variant="@ButtonVariant.Secondary">Hover or focus me</Button>
</Tooltip>
```

### C# usage

```csharp
using AwA.Arc;

var tooltip = new Tooltip
{
    Content = "Copy link",
    Side = Side.Top,
    SideOffset = 8f,
    DelayMs = 150,
    CloseDelayMs = 100,
    Children =
    [
        new Button
        {
            Variant = ButtonVariant.Secondary,
            Children = ["Hover or focus me"],
        },
    ],
};
```

## Examples

### Sides

Set `Side` to `Top`, `Bottom`, `Left`, or `Right` relative to the trigger; `Tooltip` enables `AvoidCollisions` automatically so hints flip if they would overflow the viewport.

<Demo name="Sides" />

### Icon Toolbar

Pair concise keyboard-shortcut tooltips (`"Bold (⌘B)"`, `"Italic (⌘I)"`, `"Underline (⌘U)"`) with compact `ButtonVariant.Ghost` icon buttons.

<Demo name="Icon Toolbar" />

## Anatomy and states

1. **Trigger wrapper (`data-slot="arc-tooltip-trigger"`)**: inline container wrapping `Children`, tracking pointer hover, keyboard focus (`FocusOrigin != Pointer`), and pointer press dismissal (`OnPointerDown` closes immediately so the tooltip does not linger over menus or dialogs).
2. **Tooltip pill (`data-slot="arc-tooltip-content"`)**: non-interactive high-contrast inverted pill (`max-w-[15rem]` / `240 px`, `bg-foreground text-background`, `border-background/15`, `rounded-control`, `px-3.5 py-2`, `shadow-raised`, `pointer-events-none select-none`).
3. **Timing coordinator (`ArcHoverInteraction`)**: waits `DelayMs` (`250 ms` default) on non-touch pointer enter, opens immediately on non-pointer keyboard focus, and waits `CloseDelayMs` (`100 ms` default) before hiding on pointer leave.

When `Content` is `null` or empty, the tooltip remains hidden even if hovered or focused.

### Best practices

- **Keep copy to a short phrase**: the pill caps at `240 px` (`max-w-[15rem]`), so aim for 1–5 words or a concise shortcut label.
- **Avoid duplicating visible button text**: reserve tooltips for icon buttons, shortcuts, or truncated text rather than repeating a button's own label.
- **Use consistent sides per toolbar**: pick `Top` or `Bottom` consistently across a horizontal bar, and `Left` or `Right` along vertical rails.
- **Always pair icon-only triggers with `aria-label`**: a tooltip (`aria-describedby`) supplements a control's accessible name rather than replacing it.

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Schedules show and hide delays via AwAUI's `UIClock`, keeping hover timing deterministic across desktop, browser, and headless tests.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates pill entrance and exit via `animate-arc-tooltip-in` and `animate-arc-tooltip-out`, **Reduced** falls back to short opacity fades without spatial lift, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic role**: renders the pill with `Role.Tooltip` inside a `PopperContent` portal (`CollisionPadding = 8f`).
- **ARIA attributes**: sets `aria-describedby` on the trigger wrapper pointing to the tooltip's `ContentId` while open, and `aria-hidden="true"` on the tooltip element when closed.
- Touch pointer enter/leave events are ignored (`PointerType.Touch`), and pressing the trigger dismisses any open tooltip immediately.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` onto trigger | Opens the tooltip immediately when focus arrives from keyboard navigation (`FocusOrigin != Pointer`). |
| `Tab` away from trigger | Closes the tooltip when focus leaves the trigger subtree. |
| `Escape` | Dismisses an open tooltip via `DismissableLayer`. |

## API reference

Public properties on `Tooltip`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CloseDelayMs` | `int` | `100` | Delay in milliseconds before hiding after pointer leave. |
| `DelayMs` | `int` | `250` | Hover delay in milliseconds before showing the tooltip. |
| `Side` | `Side` | `Side.Top` | Preferred placement edge relative to the wrapped trigger (`Top`, `Right`, `Bottom`, `Left`). |
| `SideOffset` | `float` | `8f` | Distance in pixels between trigger and tooltip pill. |
| `Content` | `string?` | `null` | Short plain-text hint displayed inside the high-contrast pill; empty hides the tooltip. |
| `Children` | `NodeList?` | `null` | Trigger element(s) wrapped by the tooltip. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the tooltip pill surface. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered tooltip pill element. |

## Related

- [Popover](/arc/popover): Anchored floating panel for interactive controls, buttons, and small forms.
- [Hover card](/arc/hover-card): Rich preview card triggered on hover/focus with configurable open and close delays.
- [Button](/arc/button): Primary trigger control frequently paired with `Tooltip` in compact toolbars.
- [Input](/arc/input): Text field with inline helper and validation error rows for persistent field feedback.

## Source

- `src/AwA.Arc.Primitives/Overlays/Tooltip.cs`
- NuGet package: `AwAUI.Arc`
