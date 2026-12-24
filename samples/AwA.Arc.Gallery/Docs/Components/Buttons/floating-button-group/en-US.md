---
title: "Floating button group"
summary: "Quiet floating toolbar tray with one P7 morphing highlight gliding between actions and shortcut tooltips."
---

<Demo name="Muted & Floating Trays" />

## When to use

`FloatingButtonGroup` — Quiet floating toolbar tray with one P7 morphing highlight gliding between actions and shortcut tooltips.

- Use when you need quiet floating toolbar tray with one P7 morphing highlight gliding between actions and shortcut tooltips.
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

<FloatingButtonGroup Label="Canvas actions" Items="@_items" />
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

- Quiet floating toolbar tray with one P7 morphing highlight gliding between actions and shortcut tooltips.
- Arc floating toolbar tray with separate soft buttons and one shared P7 gliding highlight (`Morph` spring position & size, `0.965x` deepen on press while buttons stay still), automatic Tooltip hints for icon-only/shortcut items, and horizontal or vertical layout.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-orientation`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Arc floating toolbar tray with separate soft buttons and one shared P7 gliding highlight (`Morph` spring position & size, `0.965x` deepen on press while buttons stay still), automatic Tooltip hints for icon-only/shortcut items, and horizontal or vertical layout.

## API reference

Public properties and callbacks on `FloatingButtonGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `IsIconOnly` | `bool` | `false` | Renders every button as icon-only with automatic Arc Tooltips. |
| `Label` | `string` | `"Actions"` | Visible label text rendered by the control. |
| `Orientation` | `Orientation` | `Horizontal` | Horizontal row or Vertical column layout. |
| `Size` | `ControlSize` | `Medium` | Small (30px) or Medium (36px) button height. |
| `TooltipPlacement` | `Side?` | `null` | Controls the tooltip placement setting. |
| `Variant` | `FloatingButtonGroupVariant` | `Muted` | Muted translucent tray or Floating raised overlay. |
| `Items` | `IReadOnlyList<FloatingButtonItem>` | `[]` | Toolbar action items and separators. |
| `OnAction` | `Action<FloatingButtonItem>?` | `null` | Invoked when the control's primary action is triggered. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `FloatingButtonGroupVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Muted` | `0` | Quiet translucent surface that stays legible on muted backgrounds (default). |
| `Floating` | `1` | Elevated overlay tray with floating shadow and hairline border. |

### `FloatingButtonItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `OnSelect` | `Action?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `IsIconOnly` | `bool?` | `—` | Structured data supplied by the consuming application. |
| `Disabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Pressed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Shortcut` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsSeparator` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Button](/arc/button): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](/arc/action-button): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](/arc/cart-fly): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source

- `src/AwA.Arc.Primitives/Buttons/FloatingButtonGroup.cs`
- NuGet package: `AwAUI.Arc`
