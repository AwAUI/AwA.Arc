---
title: "Billing toggle"
summary: "Monthly vs. annual pricing switcher with an inline savings badge."
---

<Demo name="Preview" />

## When to use

`BillingToggle` is a segmented pill switcher dedicated to choosing between monthly and annual billing cadences, usually placed above pricing cards or inside a workspace billing panel. Pair it with [Billing price](/arc/billing-price) so every plan card rolls smoothly to the new amount and reveals the pre-discount rate when annual billing is selected.

- **Pricing page cadence header**: Let prospective customers toggle between monthly and annual billing while highlighting the annual discount with an inline `"Save 20%"` pill.
- **Workspace plan upgrade or renewal**: Give account admins an immediate preview of monthly vs. annual billing totals before confirming a subscription change.
- **Checkout term summary**: Allow buyers to compare recurring monthly charges against annual savings right inside a checkout review card.

## When not to use

- **Switching non-pricing views or filters**: Use [Segmented control](/arc/segmented-control) for view modes, time ranges, or status tabs that have no billing or discount semantics.
- **More than two choices or options needing descriptions**: Use [Radio group](/arc/radio-group) or [Radio cards](/arc/radio-cards) when options require multi-line explanations or more than two billing tiers.
- **A single boolean setting**: Use [Switch](/arc/switch) for immediate on/off toggles such as `"Auto-renew subscription"`.
- **Long lists of currencies or billing intervals**: Use [Select](/arc/select) or [Combobox](/arc/combobox) when users choose from many items.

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
               MonthlyLabel="Monthly"
               AnnualLabel="Annual"
               SavingsBadge="Save 20%" />

@code {
    readonly State<BillingPeriod> _period = new(BillingPeriod.Annual);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var period = new State<BillingPeriod>(BillingPeriod.Annual);

new BillingToggle
{
    Period = period.Value,
    PeriodChanged = p => period.Value = p,
    MonthlyLabel = "Monthly",
    AnnualLabel = "Annual",
    SavingsBadge = "Save 20%",
};
```

### Pairing with `BillingPrice`

Update `BillingPrice` inside the same `PeriodChanged` callback (or derive both from the same `State<BillingPeriod>`) so the amount, `WasAmount`, and `Period` suffix always update in lockstep.

### Content guidelines

- **Keep cadence labels concise**: Use single words like `"Monthly"` and `"Annual"` (or localized equivalents) rather than full phrases like `"Pay per month"` so the pill stays balanced.
- **Make savings concrete**: Use short badges such as `"Save 20%"` or `"2 months free"`; set `SavingsBadge` to `null` or `""` when no annual discount applies.

## Anatomy and states

### Anatomy

1. **Pill track**: `rounded-pill` container (`border-border bg-surface-muted p-[3px]`) holding the two option buttons in a single inline row.
2. **Sliding thumb (`arc-billing-thumb`)**: Elevated pill (`bg-surface-raised border-border-subtle/80 shadow-thumb`) positioned via `ArcLayoutWatch` measurements beneath the active option.
3. **Cadence options (`arc-billing-option`)**: Two `Role.Radio` buttons (`min-h-[34px] px-3.5`) displaying `MonthlyLabel` and `AnnualLabel`.
4. **Savings badge (`arc-billing-savings`)**: Optional pill chip rendered beside `AnnualLabel`; shifts from muted (`bg-foreground/[0.06] text-secondary`) to accent success (`bg-success-subtle text-success`) when `BillingPeriod.Annual` is active.

### Controlled and uncontrolled state

- Pass `Period` + `PeriodChanged` to own the `BillingPeriod` externally.
- Omit `Period` and set `DefaultPeriod` (defaults to `BillingPeriod.Monthly`) for self-managed state.

### Interaction states

- **Disabled** (`Disabled`): Sets `Disabled` on both underlying radio buttons, dims opacity (`disabled:opacity-45`), and ignores pointer/keyboard activation.
- **Focus visible**: Displays a `2px` focus ring (`focus-visible:ring-2 focus-visible:ring-focus-ring`) around the focused option button.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, and `Rest` forwards unmatched attributes (including a custom `aria-label`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-surface-muted`, `--arc-surface-raised`, `--arc-surface`, `--arc-border`, `--arc-border-subtle`, `--arc-foreground`, `--arc-secondary`, `--arc-muted`, `--arc-success`, `--arc-success-subtle`, `--arc-focus-ring`

## Motion

- **Measured thumb glide**: `BillingToggle` measures the active option bounds on layout and slides the raised `arc-billing-thumb` horizontally across the pill track.
- **Badge color transition**: Selecting `BillingPeriod.Annual` smoothly transitions the savings pill background and text over `240ms` into the theme's success tint.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel`: **Full** plays smooth thumb and color transitions, **Reduced** minimizes motion, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: Root exposes `role="radiogroup"` with default `aria-label="Billing period"` (override via `Rest`), and each option button renders with `Role.Radio`.
- **ARIA attributes**: Options maintain `aria-checked="true"|"false"` and `data-state="active"|"inactive"`, while the decorative sliding thumb carries `aria-hidden="true"`.
- **Keyboard interaction**: Use `Tab` / `Shift+Tab` to move focus between the Monthly and Annual radio buttons and `Space` or `Enter` to activate the focused option.

## API reference

Public properties and callbacks on `BillingToggle`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnnualLabel` | `string` | `"Annual"` | Label text for the annual option. |
| `DefaultPeriod` | `BillingPeriod` | `Monthly` | Initial billing cadence when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables user interaction and dims both options. |
| `MonthlyLabel` | `string` | `"Monthly"` | Label text for the monthly option. |
| `Period` | `BillingPeriod?` | `null` | Controlled cadence (`BillingPeriod.Monthly` or `BillingPeriod.Annual`). |
| `SavingsBadge` | `string?` | `"Save 20%"` | Optional green pill rendered next to the annual label; omit or set to `null` to hide. |
| `PeriodChanged` | `Action<BillingPeriod>?` | `null` | Callback invoked when the user switches billing cadence. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BillingPeriod` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Monthly` | `0` | Standard month-to-month billing cadence. |
| `Annual` | `1` | Yearly billing cadence, highlighting `SavingsBadge` when present. |

## Related

- [Billing price](/arc/billing-price): Rolling price display with struck-through previous amount and period swap.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.

## Source

- `src/AwA.Arc.Primitives/Toggles/BillingToggle.cs`
- NuGet package: `AwAUI.Arc`
