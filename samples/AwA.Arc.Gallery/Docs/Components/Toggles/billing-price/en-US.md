---
title: "Billing price"
summary: "Rolling price display with struck-through previous amount and period swap."
---

<Demo name="Pricing cards with BillingToggle" />

## When to use

`BillingPrice` — Rolling price display with struck-through previous amount and period swap.

- Use when you need rolling price display with struck-through previous amount and period swap.
- **Instant settings switches**: toggle preferences, feature flags, and view modes where the change takes effect immediately.
- **Mutually exclusive choices**: pick one billing cycle, plan tier, or layout mode with clear visual selection state.
- **Compact ratings and filters**: capture quick qualitative feedback or enum bitmask flags with minimal vertical space.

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

### Sizes, currencies & decimals

Supports Small, Medium, and Large typography scales, custom currency prefixes, and fractional cents via Decimals.

<Demo name="Sizes, currencies & decimals" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Companion price display for BillingToggle: rolls digits smoothly via AnimatedCounter, reveals a struck-through WasAmount when discounted, and swaps Period copy in place.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `BillingPrice`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Amount` | `decimal` | `0` | Current displayed price. |
| `Currency` | `string` | `"$"` | Prefix currency sign or code. |
| `Decimals` | `int` | `0` | Number of fractional digits displayed. |
| `Period` | `string?` | `null` | Trailing billing cadence label. |
| `Size` | `ControlSize` | `Medium` | Typography scale (Small, Medium, Large). |
| `WasAmount` | `decimal?` | `null` | Previous price shown struck through when greater than Amount. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

## Related

- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.

## Source

- `src/AwA.Arc.Primitives/Toggles/BillingPrice.cs`
- NuGet package: `AwAUI.Arc`
