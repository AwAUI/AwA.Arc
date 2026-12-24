---
title: "Button group"
summary: "Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight."
---

<Demo name="Document actions" />

## When to use

`ButtonGroup` — Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

- Use when you need joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.
- **Form and dialog commits**: pair a primary action with a secondary cancel action at a consistent height so the footer reads cleanly.
- **Toolbar and row commands**: trigger quick operations inside tables, cards, and headers with compact `Small` sizing and clear labels.
- **Short asynchronous work**: keep user focus anchored while feedback transitions in place without shifting surrounding layout.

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

<ButtonGroup Attached="true">
    <Button Variant="@VariantFor("day")" Size="ControlSize.Small" OnClick="_ => Select("day")">Day</Button>
    <Button Variant="@VariantFor("week")" Size="ControlSize.Small" OnClick="_ => Select("week")">Week</Button>
    <Button Variant="@VariantFor("month")" Size="ControlSize.Small" OnClick="_ => Select("month")">Month</Button>
</ButtonGroup>

@code {
    readonly State<string> _range = new("week");

    ButtonVariant VariantFor(string key) => _range.Value == key ? ButtonVariant.Primary : ButtonVariant.Secondary;
    void Select(string key) => _range.Value = key;
}
```

## Examples

### Vertical & Detached

Switch to vertical stacking or set Attached = false for spaced button clusters.

<Demo name="Vertical & Detached" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.
- Groups adjacent buttons horizontally or vertically with shared borders, inner content press-sink (group frame stays stationary), and a zero-rebuild gliding hover highlight across attached segments.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.
- **Responsive**: Groups adjacent buttons horizontally or vertically with shared borders, inner content press-sink (group frame stays stationary), and a zero-rebuild gliding hover highlight across attached segments.

## API reference

Public properties and callbacks on `ButtonGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Attached` | `bool` | `true` | Merges touching borders and corner radii when true; uses gap-2 when false. |
| `Orientation` | `Orientation` | `Horizontal` | Arranges grouped buttons horizontally or vertically. |
| `Children` | `NodeList?` | `null` | Button elements placed inside the group. |
| `Class` | `string?` | `null` | Additional Tailwind utility classes merged onto the container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Button](/arc/button): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](/arc/action-button): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](/arc/cart-fly): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source

- `src/AwA.Arc.Primitives/Buttons/ButtonGroup.cs`
- NuGet package: `AwAUI.Arc`
