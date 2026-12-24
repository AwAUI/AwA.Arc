---
title: "Copy button"
summary: "Copies text to the clipboard and morphs its glyph into a check confirmation."
---

<Demo name="Outline" />

## When to use

`CopyButton` — Copies text to the clipboard and morphs its glyph into a check confirmation.

- Use when you need copies text to the clipboard and morphs its glyph into a check confirmation.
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

<div class="flex flex-wrap items-center gap-3">
    <CopyButton Text="dotnet add package AwAUI.Arc" Label="Copy" CopiedLabel="Copied" Size="ControlSize.Medium" />
    <CopyButton Text="sk_live_51H..." Label="Copy key" CopiedLabel="Key copied" Size="ControlSize.Medium" />
    <CopyButton Text="https://arc.awaui.dev" Size="ControlSize.Medium" />
</div>
```

## Examples

### Plain

Use Ghost chrome for compact inline color tokens, code lines, and table cells.

<Demo name="Plain" />

## Anatomy and states

### Variants and sizes

- **`ButtonVariant`**: `Primary`, `Secondary`, `Ghost`, `Danger`, `Text`
- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Copies text to the clipboard and morphs its glyph into a check confirmation.
- Arc copy button: copies Text to the clipboard with in-place P15 ArcStrokeDraw check, P2 Pop icon swap, P4 TextMorph label morph, and reserved max-label width so layout never shifts.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Arc copy button: copies Text to the clipboard with in-place P15 ArcStrokeDraw check, P2 Pop icon swap, P4 TextMorph label morph, and reserved max-label width so layout never shifts.

## API reference

Public properties and callbacks on `CopyButton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CopiedLabel` | `string?` | `null` | Optional label shown during the confirmation window. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Label` | `string?` | `null` | Optional idle label; omit for a square icon-only button. |
| `ResetDelayMs` | `int` | `1800` | Duration in milliseconds before reverting back to the copy icon. |
| `Size` | `ControlSize` | `ControlSize.Small` | Selects the component size and spacing scale. |
| `Text` | `string` | `""` | String payload written to the clipboard on click. |
| `Variant` | `ButtonVariant` | `Secondary` | Underlying Arc Button visual variant. |
| `OnCopy` | `Action<string>?` | `null` | Callback invoked with the copied string. |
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

- [Button](/arc/button): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](/arc/action-button): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](/arc/cart-fly): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source

- `src/AwA.Arc.Primitives/Buttons/CopyButton.cs`
- NuGet package: `AwAUI.Arc`
