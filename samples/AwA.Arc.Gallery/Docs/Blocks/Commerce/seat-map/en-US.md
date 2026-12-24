---
title: "Seat map"
summary: "Choose seats on a map of a venue or a cabin: sections colored by price tier, taken seats, a legend with prices, keyboard and pointer picking up to a limit, and a summary with fees and a total."
---

<Demo name="Seat map" />

## When to use

`SeatMap` lets attendees pick seats directly from a tiered seating layout with a center aisle, live price-tier legend, removable seat chips, per-seat booking fees, and a live 10-minute (`10:00`) hold countdown. By default, rows `A`–`F` map across three price tiers (`Front Orchestra`, `Main Floor`, and `Mezzanine`), taken seats are marked unavailable, and pre-selected seats (`B3`, `B4` on mount) can be toggled or cleared at any time—or you can supply custom `Tiers` and `Seats`.

- **Event and concert ticketing**: let buyers compare row pricing tiers and pick adjacent seats up to an order cap (`MaxSelection`).
- **Conference keynote or theater reservations**: display available vs. taken seats alongside transparent service-fee calculations before checkout.
- **Structured cabin or auditorium booking**: organize numbered seats into lettered rows separated by a center aisle.

## When not to use

- **General admission or unreserved tickets**: a simple quantity control or [Pricing calculator](/arc/pricing-calculator) is clearer than a seat grid.
- **Team license seat allocation**: use [Seat manager](/arc/seat-manager) when adjusting workspace member counts rather than physical venue positions.
- **Payment collection after seats are held**: hand off to [Checkout summary](/arc/checkout-summary) or [Checkout live](/arc/checkout-live) once seats are reserved.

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

<SeatMap VenueTitle="Arc Design Keynote · Main Hall"
         EventSubtitle="Fri, Nov 14 · 7:30 PM · Up to 6 seats per order"
         MaxSelection="6"
         ServiceFeePerSeat="12.5" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var seatMap = new SeatMap
{
    VenueTitle = "Symphony Hall · Evening Gala",
    EventSubtitle = "Sat, Dec 6 · 8:00 PM · Max 4 seats per order",
    MaxSelection = 4,
    ServiceFeePerSeat = 15.0,
    Class = "max-w-5xl",
};
```

### Anatomy and states

1. **Header bar**: Displays `VenueTitle`, `EventSubtitle`, and an accent `"Interactive Map"` badge.
2. **Legend and stage**: Shows color swatches with formatted prices for each `SeatTier` (defaulting to `Front Orchestra` $165, `Main Floor` $110, `Mezzanine` $72) and `Taken`, positioned above a pill-shaped `"Stage"` indicator.
3. **Seating grid**: Groups `Seats` by `Row` in declaration order (defaulting to rows `A`–`F`, seats `1`–`8` across the three default tiers), inserting a center aisle spacer when a row has 8 or more seats.
4. **Seat states**:
   - **Available**: Styled with its tier swatch (`aria-pressed="false"`).
   - **Selected**: Highlighted with `bg-foreground text-background scale-105` (`aria-pressed="true"`).
   - **Taken**: Muted with `line-through`, `cursor-not-allowed`, and `disabled="true"`.
5. **Summary sidebar**: Displays the `Selected seats` count badge (`count / MaxSelection`, turning `BadgeVariant.Warning` at the limit), removable seat chips (`B3 · $165`), seat subtotal, `Venue & booking fees`, tabular `Total`, a `"Reserve seats"` button (which starts a live `10:00` countdown banner `"Held N seat(s) for MM:SS."` via `Root.Clock.Schedule`, resetting if selection changes or expiring with `"Seat hold expired."`), and `"Clear selection"`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- Available seat buttons transition border and background colors smoothly, while selected seats scale to `1.05` via `scale-105 transition-transform`.
- Interactive action buttons and badges inherit `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**).

## Accessibility and keyboard

- **Seat labels and pressed state**: Each seat renders as a `<button type="button">` with `aria-pressed` (`"true"` or `"false"`) and a full `aria-label` (for example `"Seat B3, Front Orchestra, Selected"` or `"Seat A3, Front Orchestra, Taken"`). Taken seats also carry `disabled="true"`.
- **Polite live announcements**: Adding a seat, removing a seat via the grid or summary chip, hitting `MaxSelection`, clearing all seats, reserving seats, or letting the 10-minute hold expire (`"Seat hold expired."`) writes a status message to `BlockAnnouncer` (`role="status"`, `aria-live="polite"`).
- **Keyboard flow**: `Tab` / `Shift+Tab` moves across enabled seats, removable seat chips in the summary panel, `"Reserve seats"`, and `"Clear selection"`; `Enter` or `Space` toggles or activates the focused button.

## API reference

Public properties on `SeatMap` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `VenueTitle` | `string` | `"Arc Design Keynote · Main Hall"` | Primary venue or event title rendered in the block header bar. |
| `EventSubtitle` | `string` | `"Fri, Nov 14 · 7:30 PM · Up to 6 seats per order"` | Schedule and order-limit subtitle shown under `VenueTitle`. |
| `Tiers` | `IReadOnlyList<SeatTier>?` | `null` | Custom pricing tiers for the legend and seats; falls back to `Front Orchestra` ($165), `Main Floor` ($110), and `Mezzanine` ($72) when `null` or empty. |
| `Seats` | `IReadOnlyList<SeatItem>?` | `null` | Custom seat definitions grouped by `Row` in declaration order; falls back to 48 seats (`A1`–`F8`) when `null` or empty. |
| `MaxSelection` | `int` | `6` | Maximum number of seats a user may select simultaneously (clamped to at least `1`). |
| `ServiceFeePerSeat` | `double` | `12.5` | Per-seat venue and booking fee added to the ticket subtotal in the summary panel. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SeatTier` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Identifier key for the pricing tier (`"vip"`, `"std"`, or `"bal"`). |
| `Label` | `string` | `—` | Human-readable tier name displayed in the legend and seat `aria-label`. |
| `Price` | `double` | `—` | Base ticket price per seat in this tier. |
| `SwatchClass` | `string` | `—` | Tailwind/Arc utility classes applied to legend swatches and available seats. |

### `SeatItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Seat identifier combining row letter and column number (for example `"B3"`). |
| `Row` | `string` | `—` | Row label letter (`"A"` through `"F"`). |
| `Number` | `int` | `—` | 1-based seat number within the row. |
| `TierId` | `string` | `—` | Identifier referencing the seat's `SeatTier`. |
| `Taken` | `bool` | `false` | Whether the seat is already occupied and disabled from selection. |

## Related

- [Seat manager](/arc/seat-manager): Manage team seat quotas rather than physical venue positions.
- [Checkout summary](/arc/checkout-summary): Order summary and payment confirmation step after reserving seats.
- [Wallet card](/arc/wallet-card): Payment card face, spend meter, freeze toggle, and recent activity.
- [Delivery tracker](/arc/delivery-tracker): Five-stage order tracking card with route diagram and scan history.
- [Turntable viewer](/arc/turntable-viewer): 48-frame 360° glass speaker viewer with drag coasting and finish switching.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/SeatMap.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
