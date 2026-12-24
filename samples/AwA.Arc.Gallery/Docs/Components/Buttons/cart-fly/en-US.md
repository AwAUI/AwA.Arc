---
title: "Cart fly"
summary: "Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits."
---

<Demo name="Shop grid" />

## When to use

`CartFly` — Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

- Use when you need add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.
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

## Examples

### Dense grid & rapid catch

Quiet Secondary buttons in a dense row feeding an icon-only bag (role="img"). Click rapidly to see consecutive catch impulses stack without restarting, and cross 9 → 10 to see the badge grow a tens column on the morph spring.

<Demo name="Dense grid & rapid catch" />

### Reduced motion

With reduced motion nothing flies: the count updates at once, the badge fades, the bag stays still, and the button confirms with a plain fade.

<Demo name="Reduced motion" />

## Anatomy and states

`CartFly` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Real count and CountChanged update immediately on press, while the visible CartFlyCart counter increments as each copy lands (at 93% flight progress), or immediately under Reduced/Off motion or when either source or cart is off-screen.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `img`.
- **ARIA attributes**: `aria-atomic`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Context root and viewport overlay portal for the Arc UI `CartFly` component family (CartFly, CartFlyCart, CartFlyButton).
- **Responsive**: Holds the cart count and drives all concurrent airborne product copies on a single pointer-transparent viewport DrawingSurface with zero layout thrash.

## API reference

Public properties and callbacks on `CartFly`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Count` | `int?` | `null` | Controlled item count in the cart. Pair with CountChanged or derive from external cart state. |
| `DefaultCount` | `int` | `0` | Initial item count when uncontrolled (default 0). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to MotionLevel). |
| `Announce` | `Func<string, int, string>?` | `null` | Custom polite live-region announcement formatter. Defaults to `"{name} added to cart. {countLabel} in cart."`. |
| `CountChanged` | `Action<int>?` | `null` | Called immediately on press before the flying copy lands. |
| `CountLabel` | `Func<int, string>?` | `null` | Custom spoken count formatter (default: `"empty"`, `"1 item"`, `"{n} items"`). |
| `OnAdd` | `Action<CartFlyAddOptions>?` | `null` | Called once per add with name, image, source element, and quantity. |
| `Children` | `NodeList?` | `null` | Layout children containing one CartFlyCart and any number of CartFlyButton parts. |
| `Class` | `string?` | `null` | Optional Tailwind classes merged onto the wrapper element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS styles applied to the wrapper element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `CartFlyAddOptions` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string?` | `—` | Display or lookup name for the model instance. |
| `Image` | `string?` | `—` | Text data supplied by the consuming application. |
| `Source` | `Element?` | `—` | Structured data supplied by the consuming application. |
| `Quantity` | `int` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Button](/arc/button): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](/arc/action-button): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Button group](/arc/button-group): Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

## Source

- `src/AwA.Arc.Primitives/Buttons/CartFly.cs`
- NuGet package: `AwAUI.Arc`
