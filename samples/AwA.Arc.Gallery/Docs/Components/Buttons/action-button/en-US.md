---
title: "Action button"
summary: "Stateful action trigger that transitions smoothly through idle, loading, success and error feedback."
---

<Demo name="Default" />

## When to use

`ActionButton` — Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.

- Use for a single async commit such as Save, Publish, or Submit when pending and success feedback belongs on the button.
- Use when the button should reset itself after the success acknowledgement.
- **Form and dialog commits**: pair a primary action with a secondary cancel action at a consistent height so the footer reads cleanly.
- **Toolbar and row commands**: trigger quick operations inside tables, cards, and headers with compact `Small` sizing and clear labels.

## When not to use

- Use button with IsLoading for plain submits that do not need a success state.
- Use action-swap when the control remains in a persistent alternate state.
- Use hold-to-confirm when the operation is destructive.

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

<ActionButton Label="Deploy release"
              LoadingLabel="Deploying..."
              SuccessLabel="Deployed"
              Icon="ArcIcons.Send"
              OnActionAsync="() => Task.Delay(850)" />
```

## Examples

### Labels & Sizes

Custom pending and success labels across Small, Medium, and Large heights.

<Demo name="Labels & Sizes" />

### Disabled

Prevents triggering the async lifecycle while disabled.

<Demo name="Disabled" />

## Anatomy and states

### Variants and sizes

- **`ButtonVariant`**: `Primary`, `Secondary`, `Ghost`, `Danger`, `Text`
- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Stateful lifecycle** (`State` / `DefaultState`): transitions cleanly through its typed state enum.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- Arc asynchronous action button with P4 per-character TextMorph, P5 ArcSpringWidth morphing, directional arrow/glyph swap (ArcBlurSwap), and P15 ArcStrokeDraw check.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-busy`, `aria-disabled`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `ActionButton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultState` | `ActionButtonState` | `ActionButtonState.Idle` | Selects the default state mode or option. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `ErrorLabel` | `string?` | `null` | Text paired with an alert glyph when the action throws. |
| `FeedbackDurationMs` | `int` | `1600` | Milliseconds to show success/error feedback before resetting to Idle. |
| `Icon` | `SvgDocument?` | `null` | Optional icon rendered by the control. |
| `Label` | `string?` | `null` | Idle label displayed before activation. |
| `LoadingLabel` | `string?` | `null` | Text displayed while OnActionAsync is awaiting completion. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Selects the component size and spacing scale. |
| `State` | `ActionButtonState?` | `null` | Controls the state setting. |
| `SuccessLabel` | `string?` | `null` | Text paired with a check glyph after completion. |
| `Variant` | `ButtonVariant` | `ButtonVariant.Primary` | Selects the visual or behavioral variant exposed by the component. |
| `OnAction` | `Action?` | `null` | Invoked when the control's primary action is triggered. |
| `OnActionAsync` | `Func<Task>?` | `null` | Asynchronous action driving loading -> success/error transitions. |
| `StateChanged` | `Action<ActionButtonState>?` | `null` | Invoked after state changes; inspect the delegate signature for the updated value or event payload. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ActionButtonState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` |  |
| `Loading` | `1` |  |
| `Success` | `2` |  |
| `Error` | `3` |  |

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

- [Button](/arc/button): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](/arc/cart-fly): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.
- [Button group](/arc/button-group): Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

## Source

- `src/AwA.Arc.Primitives/Buttons/ActionButton.cs`
- NuGet package: `AwAUI.Arc`
