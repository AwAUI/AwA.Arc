---
title: "Billing toggle"
summary: "Monthly vs. annual pricing switcher with an inline savings badge."
---

<Demo name="Preview" />

## When to use

`BillingToggle` — Monthly vs. annual pricing switcher with an inline savings badge.

- Use when you need monthly vs. annual pricing switcher with an inline savings badge.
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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<BillingToggle Period="@_period.Value"
               PeriodChanged="p => _period.Value = p"
               SavingsBadge="Save 20%" />

@code {
    readonly State<BillingPeriod> _period = new(BillingPeriod.Annual);
}
```

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `radiogroup`.
- **ARIA attributes**: `aria-checked`, `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `BillingToggle`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnnualLabel` | `string` | `"Annual"` | Label text for the annual option. |
| `DefaultPeriod` | `BillingPeriod` | `Monthly` | Initial billing cadence when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `MonthlyLabel` | `string` | `"Monthly"` | Label text for the monthly option. |
| `Period` | `BillingPeriod?` | `null` | Controlled cadence (BillingPeriod.Monthly or BillingPeriod.Annual). |
| `SavingsBadge` | `string?` | `"Save 20%"` | Optional green pill rendered next to the annual label. |
| `PeriodChanged` | `Action<BillingPeriod>?` | `null` | Callback invoked when the user switches billing cadence. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BillingPeriod` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Monthly` | `0` |  |
| `Annual` | `1` |  |

## Related

- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.

## Source

- `src/AwA.Arc.Primitives/Toggles/BillingToggle.cs`
- NuGet package: `AwAUI.Arc`
