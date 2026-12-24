---
title: "Expanding button group"
summary: "Compact icon pill where the hovered or focused action expands its label on a morph spring and confirms in place."
---

<Demo name="Message & File Actions" />

## When to use

`ExpandingButtonGroup` — Compact icon pill where the hovered or focused action expands its label on a morph spring and confirms in place.

- Use when you need compact icon pill where the hovered or focused action expands its label on a morph spring and confirms in place.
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

<ExpandingButtonGroup Label="Message actions"
                      DefaultExpandedId="reply"
                      Items="@_items" />
```

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Compact icon pill where the hovered or focused action expands its label on a morph spring and confirms in place.
- Arc compact pill of icon actions where the pointed or focused item expands smoothly on a P5 Morph width spring to reveal its label while neighbors glide aside, and actions confirm in place with a P15 ArcStrokeDraw check and past-tense DoneLabel.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Compact icon pill where the hovered or focused action expands its label on a morph spring and confirms in place.
- Arc compact pill of icon actions where the pointed or focused item expands smoothly on a P5 Morph width spring to reveal its label while neighbors glide aside, and actions confirm in place with a P15 ArcStrokeDraw check and past-tense DoneLabel.
- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Compact icon pill where the hovered or focused action expands its label on a morph spring and confirms in place.

## API reference

Public properties and callbacks on `ExpandingButtonGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ConfirmDurationMs` | `int` | `1400` | Milliseconds the in-place check + DoneLabel stay visible. |
| `DefaultExpandedId` | `string?` | `null` | Item id expanded at rest; defaults to first enabled item. |
| `Label` | `string` | `"Actions"` | Visible label text rendered by the control. |
| `Size` | `ControlSize` | `Medium` | Small (28px) or Medium (36px) pill height. |
| `Items` | `IReadOnlyList<ExpandingButtonItem>` | `[]` | Icon actions with optional DoneLabel and async handlers. |
| `OnAction` | `Action<ExpandingButtonItem>?` | `null` | Callback raised when an item is activated. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `ExpandingButtonItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Icon` | `SvgDocument` | `—` | Structured data supplied by the consuming application. |
| `OnSelect` | `Action?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `OnSelectAsync` | `Func<Task<bool>>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DoneLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsDanger` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Disabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Button](/arc/button): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](/arc/action-button): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](/arc/cart-fly): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source

- `src/AwA.Arc.Primitives/Buttons/ExpandingButtonGroup.cs`
- NuGet package: `AwAUI.Arc`
