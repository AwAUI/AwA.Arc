---
title: "Tooltip"
summary: "High-contrast pill hint displayed on pointer hover or keyboard focus."
---

<Demo name="Preview" />

## When to use

`Tooltip` — High-contrast pill hint displayed on pointer hover or keyboard focus.

- Use for a short label or clarification attached to a control.
- **Focused tasks and confirmations**: interrupt the flow only when an action needs explicit input, review, or destructive sign-off.
- **Anchored contextual detail**: display rich previews, forms, or tooltips beside a trigger without navigating away.
- **Multi-column drawers and sheets**: slide secondary editors or mobile-style filters smoothly over the workspace.

## When not to use

- Do not place essential interactive controls inside a tooltip; use popover or hover-card instead.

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

<Tooltip Content="Copy link" Side="@Side.Top" DelayMs="150">
    <Button Variant="@ButtonVariant.Secondary">Hover or focus me</Button>
</Tooltip>
```

## Examples

### Sides

Anchor hints to any edge; tooltips automatically flip if they would overflow the viewport.

<Demo name="Sides" />

### Icon Toolbar

Pair concise keyboard-shortcut tooltips with icon-only buttons for accessible compact toolbars.

<Demo name="Icon Toolbar" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- High-contrast pill hint displayed on pointer hover or keyboard focus.
- Ergonomic hover/focus tooltip built on PopoverPrimitive with high-contrast Arc pill styling.
- **ARIA attributes**: `aria-describedby`, `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: High-contrast pill hint displayed on pointer hover or keyboard focus.
- **Responsive**: Ergonomic hover/focus tooltip built on PopoverPrimitive with high-contrast Arc pill styling.

## API reference

Public properties and callbacks on `Tooltip`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CloseDelayMs` | `int` | `100` | Delay in milliseconds before hiding after pointer leave. |
| `DelayMs` | `int` | `300` | Hover delay in milliseconds before showing the tooltip. |
| `Side` | `Side` | `Side.Top` | Preferred edge relative to the wrapped trigger. |
| `SideOffset` | `float` | `6f` | Distance in pixels between trigger and tooltip pill. |
| `Content` | `string?` | `null` | Short plain-text hint displayed inside the high-contrast pill. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Dialog](/arc/dialog): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](/arc/drawer): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](/arc/bottom-sheet): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](/arc/popover): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](/arc/hover-card): Rich preview card triggered on hover/focus with configurable open and close delays.

## Source

- `src/AwA.Arc.Primitives/Overlays/Tooltip.cs`
- NuGet package: `AwAUI.Arc`
