---
title: "Billing price"
summary: "Rolling price display with struck-through previous amount and period swap."
---

<Demo name="Pricing cards with BillingToggle" />

## When to use

`BillingPrice` displays a subscription or unit price that transitions smoothly when billing cadence, currency, or seat tier changes. It rolls numeric amounts with `AnimatedCounter`, reveals a struck-through `WasAmount` when discounted, and swaps the `Period` label in place via `ArcBlurSwap`, keeping pricing cards legible without layout jumps.

- **Pricing comparison cards**: Pair `BillingPrice` with [Billing toggle](/arc/billing-toggle) across Starter, Pro, and Team tiers so switching between monthly and annual cadence rolls every card's price and reveals the pre-discount amount simultaneously.
- **Seat and usage estimators**: Update `Amount` dynamically as a user adjusts seat counts or compute quotas with a [Slider](/arc/slider) or [Number field](/arc/number-field).
- **Multi-currency storefronts**: Render localized currency prefixes (`$`, `€`, `£`, `¥`) and fractional cents via `Decimals` while preserving `tabular-nums` alignment across rows.
- **Checkout and upgrade summaries**: Highlight promotional discounts cleanly by passing the list price to `WasAmount` and the billed price to `Amount`.

## When not to use

- **General numeric KPIs without pricing semantics**: Use [Animated counter](/arc/animated-counter) or [Metric card](/arc/metric-card) when displaying counts, latencies, or revenue totals rather than unit prices with cadence suffixes.
- **Switching between billing periods**: Use [Billing toggle](/arc/billing-toggle) to let users pick Monthly vs. Annual cadence; `BillingPrice` is the display companion rather than an interactive input.
- **Editable monetary inputs**: Use [Money input](/arc/money-input) when users need to type or adjust a currency amount directly.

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

<div class="flex flex-col items-start gap-4">
    <BillingToggle Period="@_period.Value"
                   PeriodChanged="p => _period.Value = p"
                   SavingsBadge="Save 20%" />
    <BillingPrice Amount="@(_period.Value == BillingPeriod.Annual ? 19m : 24m)"
                  WasAmount="@(_period.Value == BillingPeriod.Annual ? 24m : null)"
                  Currency="$"
                  Period="@(_period.Value == BillingPeriod.Annual ? "per seat / mo, billed annually" : "per seat / month")" />
</div>

@code {
    readonly State<BillingPeriod> _period = new(BillingPeriod.Annual);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var isAnnual = period == BillingPeriod.Annual;

new BillingPrice
{
    Amount = isAnnual ? 19m : 24m,
    WasAmount = isAnnual ? 24m : null,
    Currency = "$",
    Decimals = 0,
    Period = isAnnual ? "per seat / mo, billed annually" : "per seat / month",
    Size = ControlSize.Medium,
};
```

## Examples

### Sizes, currencies & decimals

Supports `ControlSize.Small`, `ControlSize.Medium`, and `ControlSize.Large` typography scales, custom currency prefixes, and fractional cents via `Decimals`.

<Demo name="Sizes, currencies & decimals" />

## Anatomy and states

### Anatomy

1. **Previous price (`WasAmount`)**: Optional struck-through amount (`line-through tabular-nums text-muted`) rendered before the active amount only when `WasAmount` is strictly greater than `Amount`.
2. **Active amount (`Amount` + `Currency`)**: Rendered via `AnimatedCounter` with `tabular-nums` alignment and `en-US` number formatting (`N{Decimals}`).
3. **Billing period (`Period`)**: Optional trailing cadence label wrapped in `ArcBlurSwap` (`ArcSwapMode.BlurSwap`) so copy changes crossfade smoothly in place.

### Variants and sizes

- **`ControlSize.Small`**: `text-2xl` amount paired with `text-xs` metadata for compact summaries and dense cards.
- **`ControlSize.Medium`** (default): `text-4xl` amount paired with `text-sm` metadata for standard pricing cards.
- **`ControlSize.Large`**: `text-5xl` amount paired with `text-base` metadata for hero pricing sections.

### Discounts and decimals

- `WasAmount` is only displayed when `WasAmount > Amount`. Setting `WasAmount` to `null` or a value less than or equal to `Amount` hides the struck-through price without changing the rest of the layout.
- `Decimals` clamps negative values to `0` and formats both `Amount` and `WasAmount` consistently.

### Composition and shell properties

`BillingPrice` supports `Class` (merged onto the `inline-flex flex-wrap items-baseline gap-2` root container) and `Rest` (forwarding unmatched attributes to the root `Div`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-foreground`, `--arc-muted`, `--arc-surface`, `--arc-background`, `--arc-border`

## Motion

- **Rolling digits**: `Amount` updates animate numerically through `AnimatedCounter` instead of snapping abruptly, preserving `tabular-nums` width during transitions.
- **Period crossfade**: Changing `Period` triggers `ArcBlurSwap` in `BlurSwap` mode so `"per seat / month"` and `"per seat / mo, billed annually"` swap cleanly in place.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel`: **Full** plays full digit rolling and blur swaps, **Reduced** softens transitions without spatial drift, and **Off** snaps immediately.

## Accessibility and keyboard

- **Computed `aria-label`**: `BillingPrice` builds a complete screen-reader phrase automatically from `Currency`, `Amount`, `WasAmount` (when discounted, e.g., `", was $24"`), and `Period`, and applies it to the root element via `aria-label`.
- **Non-interactive display**: `BillingPrice` is a display primitive (`select-none`) and does not take keyboard focus; place interactive triggers such as [Billing toggle](/arc/billing-toggle) or action [Buttons](/arc/button) alongside it.
- **Overriding announcements**: Pass a custom `aria-label` through `Rest` if your locale or pricing structure requires specialized phrasing.

## API reference

Public properties and callbacks on `BillingPrice`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Amount` | `decimal` | `0` | Current displayed price. |
| `Currency` | `string` | `"$"` | Prefix currency sign or code. |
| `Decimals` | `int` | `0` | Number of fractional digits displayed (negative values clamp to `0`). |
| `Period` | `string?` | `null` | Trailing billing cadence label (e.g. `"per month"` or `"/ mo"`). |
| `Size` | `ControlSize` | `Medium` | Typography scale (`Small`, `Medium`, `Large`). |
| `WasAmount` | `decimal?` | `null` | Previous price shown struck through when strictly greater than `Amount`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact scale (`text-2xl` amount, `text-xs` period and struck-through price). |
| `Medium` | `1` | Default scale (`text-4xl` amount, `text-sm` period and struck-through price). |
| `Large` | `2` | Display scale (`text-5xl` amount, `text-base` period and struck-through price). |

## Related

- [Billing toggle](/arc/billing-toggle): Monthly vs. annual pricing switcher with an inline savings badge.
- [Animated counter](/arc/animated-counter): Smooth rolling numeric display used internally for price amounts.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.
- [Money input](/arc/money-input): Editable currency input for user-entered monetary values.

## Source

- `src/AwA.Arc.Primitives/Toggles/BillingPrice.cs`
- NuGet package: `AwAUI.Arc`
