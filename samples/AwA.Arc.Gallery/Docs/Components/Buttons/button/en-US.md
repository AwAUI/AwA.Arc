---
title: "Button"
summary: "Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state."
---

<Demo name="Playground" />

## When to use

`Button` — Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.

- Use for one clear action in a page, toolbar, form, card, or dialog.
- Use when a short async operation can be represented with IsLoading without moving feedback elsewhere.
- Use Variant to communicate hierarchy instead of inventing raw colors or custom button markup.
- **Form and dialog commits**: pair a primary action with a secondary cancel action at a consistent height so the footer reads cleanly.

## When not to use

- Use action-button when the button itself should complete through pending and success states.
- Use action-swap when the control toggles between lasting states such as Follow and Following.
- Use hold-to-confirm or confirm-morph for destructive actions that need deliberate confirmation.
- Use split-button when one primary action has closely related alternate commands.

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

<Button Variant="ButtonVariant.Primary">Save changes</Button>
```

## Examples

### Variants

Five visual weights: Primary for the single main action, Secondary beside it, Ghost for low-emphasis toolbars, Danger for destructive commands, and Text for inline links.

<Demo name="Variants" />

### Sizes

Three control heights: Small (36px), Medium (44px, default), and Large (50px).

<Demo name="Sizes" />

### Loading morph

Click Save to morph into the centered loading spinner while keeping the label's exact width, then settle on Saved and return to idle.

<Demo name="Loading morph" />

### Disabled

Disabled state dims opacity and prevents pointer activation across Primary, Secondary, Ghost, and Danger weights.

<Demo name="Disabled" />

## Anatomy and states

Use a single Primary button per section for the main call to action, pairing it with Secondary or Ghost buttons for supporting actions.

### Variants and sizes

- **`ButtonVariant`**: `Primary`, `Secondary`, `Ghost`, `Danger`, `Text`
- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-btn-px-lg`, `--arc-btn-px-md`, `--arc-btn-px-sm`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-danger-disabled`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- Arc tactile button with asymmetric P1 press/release spring scale (120ms standard down, Snappy/CSS spring release), P2 BlurSwap + P5 SpringWidth label morphing, width-preserving loading spinner, and `AsChild` slot support.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-busy`, `aria-disabled`, `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Button`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables interaction and reduces button opacity. |
| `IsLoading` | `bool` | `false` | Shows a centered spinner while keeping the label's width and swallowing clicks. |
| `IsPressScaleEnabled` | `bool` | `true` | Enables Arc's tactile spring press-scale animation. |
| `Size` | `ControlSize` | `Medium` | Control height and padding scale: Small, Medium, or Large. |
| `Variant` | `ButtonVariant` | `Primary` | Visual hierarchy: Primary, Secondary, Ghost, Danger, or Text. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Click handler invoked on pointer activation. |
| `AsChild` | `bool` | `false` | Uses the child element as the interactive root instead of rendering an additional wrapper. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Primary` | `0` |  |
| `Secondary` | `1` |  |
| `Ghost` | `2` |  |
| `Danger` | `3` |  |
| `Text` | `4` |  |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

## Related

- [Action button](/arc/action-button): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](/arc/cart-fly): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.
- [Button group](/arc/button-group): Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

## Source

- `src/AwA.Arc.Primitives/Buttons/Button.cs`
- NuGet package: `AwAUI.Arc`
