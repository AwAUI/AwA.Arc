---
title: "Cart drawer"
summary: "Product catalog grid with an openable side cart panel, rolling item and subtotal counters, per-line quantity steppers, a free-shipping progress bar, and instant checkout confirmation."
---

<Demo name="Cart drawer" />

## When to use

`CartDrawer` pairs a responsive product grid with a collapsible cart panel inside a single storefront block. Adding items from the catalog opens the cart drawer automatically, increments the header cart badge and `AnimatedCounter` item count, updates the free-shipping threshold bar (`BlockParts.ProgressBar`), and recalculates the rolling subtotal before transitioning into an order-placed confirmation state.

- **Multi-item storefront listings**: let shoppers browse a `Catalog` of `CartCatalogItem` cards, add multiple quantities, and review line subtotals side by side.
- **Free-shipping threshold incentives**: when `FreeShippingThreshold` is positive, the cart panel displays how much remains to unlock free express shipping—turning the bar and status text green (`--arc-success`) once `subtotal >= FreeShippingThreshold`.
- **In-page cart drawer without full-page navigation**: toggle the right-hand cart panel open or closed via the header `"Open cart"` / `"Hide cart"` button while keeping the catalog visible on large screens (`lg:flex-row`).

## When not to use

- **Single subscription or license summary with promo codes**: use [Checkout summary](/arc/checkout-summary) when quantities are fixed and you need promo code validation and tax breakdown.
- **Full subscription sign-up with plan, billing period, and add-ons**: use [Live checkout](/arc/checkout-live) for SaaS plan selection and customer details.
- **General-purpose window overlay panel**: use [Drawer](/arc/drawer) when you need a standalone slide-over panel for arbitrary non-commerce content.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<CartDrawer FreeShippingThreshold="150"
            Catalog="@_storeItems"
            Class="max-w-5xl mx-auto" />
```

### C# composition

```csharp
using AwA.Arc.Blocks;

var store = new CartDrawer
{
    FreeShippingThreshold = 200.0,
    Catalog =
    [
        new("k1", "Arc Mechanical Keycap Set", "Hardware", 68, "Bestseller"),
        new("k2", "Studio Desk Mat", "Workspace", 42, "In stock"),
        new("k3", "CNC Aluminum Rotary Dial", "Hardware", 125, "Limited"),
        new("k4", "Typography Specimen Book", "Print", 34, "New"),
    ],
};
```

### Anatomy

- **Header bar**: package icon, `"Arc Studio Store"` title, subtitle, and a cart toggle `Button` showing `"Hide cart"` or `"Open cart"` along with an accent `Badge` holding the total item count.
- **Catalog grid**: a `grid-cols-1 sm:grid-cols-2` grid of `.arc-mkt-card` product tiles. Each card displays category and status badges, product name, tabular price, and a full-width action button (`"Add to cart"`, or `"Add another (N)"` once in the cart).
- **Cart panel (`w-full lg:w-80`)**: stacks below the catalog on narrow screens and docks beside it at `lg` and above. Contains the `"Your cart"` header with an `AnimatedCounter` (`Suffix = " items"`), the free-shipping progress card, per-item rows with `-` / `+` quantity steppers, a rolling subtotal `AnimatedCounter`, and the `"Checkout now"` button (disabled when empty) or `"Order placed! Receipt emailed."` confirmation banner.

### Composition and shell properties

`CartDrawer` renders inside the shared `arc-block-card` shell. Pass `Class` to constrain layout width or spacing, and `Rest` to forward `id` or `aria-*` attributes to the root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Rolling counters and shipping meter**: item count and subtotal `AnimatedCounter` readouts roll smoothly on updates, while `.arc-block-bar` transitions the free-shipping meter width over 320 ms (`--ease-arc-smooth`) and `.arc-mkt-card` transitions borders and elevation over 180–220 ms.
- **Reduced and off modes**: respects `ArcThemeManager.MotionLevel` (`ArcMotionLevel.Reduced` swaps card and bar transforms for 120 ms opacity fades; `ArcMotionLevel.Off` updates counts, bar width, and card states instantaneously).

## Accessibility and keyboard

- **Live cart announcements**: adding an item, adjusting quantities, or checking out publishes a descriptive message to `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`).
- **Keyboard navigation**: `Tab` moves across the header cart toggle, each catalog card's add button, the cart panel's `-` / `+` quantity stepper buttons, and `"Checkout now"`.
- **Disabled and icon-only controls**: `"Checkout now"` disables cleanly when `totalItems == 0`, and stepper icon buttons use `BlockParts.Glyph` with `aria-hidden="true"`.

## API reference

Public properties on `CartDrawer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `FreeShippingThreshold` | `double` | `150` | Subtotal required to unlock free express shipping in the cart progress meter. |
| `Catalog` | `IReadOnlyList<CartCatalogItem>?` | `null` | Custom product catalog; falls back to the 4 built-in studio items when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `CartCatalogItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to track item quantities in the cart dictionary. |
| `Name` | `string` | `—` | Product title displayed on the catalog card and cart line item. |
| `Category` | `string` | `—` | Category label rendered in the card's outline badge. |
| `Price` | `double` | `—` | Unit price used to calculate line totals and cart subtotal. |
| `BadgeText` | `string` | `—` | Highlight tag shown beside the category badge (for example `"Bestseller"` or `"New"`). |

## Related

- [Plan comparison](/arc/plan-comparison): Multi-tier plan cards with monthly/annual billing toggle and feature matrix.
- [Pricing calculator](/arc/pricing-calculator): Seat-slider pricing cards with live per-tier totals and Recommended badge.
- [Usage pricing](/arc/usage-pricing): Seat and monthly traffic sliders that compute the best-fit plan estimate.
- [Checkout summary](/arc/checkout-summary): Order summary with promo codes (`SAVE20` / `ARC10`), tax breakdown, and pay state machine.
- [Live checkout](/arc/checkout-live): Subscription checkout flow with add-ons, customer details, and receipt view.
- [Drawer](/arc/drawer): Window-level slide-over drawer primitive for non-cart panels.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/CartDrawer.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
