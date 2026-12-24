---
title: "Action swap"
summary: "Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold."
---

<Demo name="Follow & Send Cycles" />

## When to use

`ActionSwap` — Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.

- Use when one control cycles through related persistent states such as Follow/Following or Send/Sent.
- **Form and dialog commits**: pair a primary action with a secondary cancel action at a consistent height so the footer reads cleanly.
- **Toolbar and row commands**: trigger quick operations inside tables, cards, and headers with compact `Small` sizing and clear labels.
- **Short asynchronous work**: keep user focus anchored while feedback transitions in place without shifting surrounding layout.

## When not to use

- Use action-button for a one-shot commit, button for an unchanging label, and theme-switcher only for appearance switching.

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

<ActionSwap States="@_states" OnActionAsync="HandleSwapAsync" />
```

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- Arc multi-state morphing action button (e.g.
- Follow ↔ Following, Send → Sending → Sent): cycles through ordered States on press with P5 ArcSpringWidth, P4 TextMorph, P2 ArcBlurSwap icon transitions, P15 ArcStrokeDraw check, 450ms minimum async working phase (folding into a circular spinner when no PendingLabel is set), auto-advancing HoldForMs, and 1.8s failure feedback.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-busy`, `aria-disabled`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `ActionSwap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string?` | `null` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `FailureLabel` | `string` | `"Try again"` | Label shown for 1.8s when OnActionAsync throws. |
| `Size` | `ControlSize` | `Medium` | Control height preset: Small, Medium, or Large. |
| `Value` | `string?` | `null` | Controlled active state Id. |
| `States` | `IReadOnlyList<ActionSwapItem>` | `[]` | Ordered list of states cycled on press. |
| `OnActionAsync` | `Func<ActionSwapItem, ActionSwapItem, Task>?` | `null` | Optional async handler; returns Task to show 450ms+ working phase. |
| `ValueChanged` | `Action<string, ActionSwapItem>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ActionSwapItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Tone` | `ActionSwapTone` | `—` | Structured data supplied by the consuming application. |
| `PendingLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `HoldForMs` | `int` | `—` | Numeric value supplied by the consuming application. |

### `ActionSwapTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Foreground fill with background text (default primary pill). |
| `Accent` | `1` | Accent fill with accent-foreground text. |
| `Success` | `2` | Success-tinted surface with success ink and optional stroke-draw check. |
| `Warning` | `3` | Warning-tinted surface with warning ink. |
| `Quiet` | `4` | Quiet bordered surface, typically for the already-active side of a toggle. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

## Related

- [Button](/arc/button): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](/arc/action-button): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](/arc/cart-fly): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.
- [Button group](/arc/button-group): Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

## Source

- `src/AwA.Arc.Primitives/Buttons/ActionSwap.cs`
- NuGet package: `AwAUI.Arc`
