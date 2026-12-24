---
title: "Delivery tracker"
summary: "Where an order is: the estimated arrival, five status steps from ordered to delivered, a drawn route with the van on it, and the history of scans, newest first."
---

<Demo name="Delivery tracker" />

## When to use

`DeliveryTracker` answers "where is my order?" inside a single self-contained card. At the top sit the carrier, dynamic arrival estimate, order badge, and stage preview pills. Five steps follow the parcel from `Ordered` to `Delivered`, a retained-canvas diagram draws the curved route from the origin hub to the destination with the delivery marker along it, and the scan timeline lists every milestone scan from newest to oldest.

- **Order detail pages** in a storefront, subscription portal, or marketplace where buyers track a single shipment.
- **Delivery notification destinations** opened from email, SMS, or push alerts that need full milestone context at a glance.
- **Customer support consoles** where agents inspect parcel progress and copy the tracking code alongside scan timestamps.

## When not to use

- **Live GPS turn-by-turn tracking on a geographic map**: use [Geo map](/arc/geo-map) or [Choropleth explorer](/arc/choropleth-explorer) when rendering real latitude/longitude map tiles; the route here is an illustrated cubic curve.
- **Multi-parcel batch overviews**: list shipments in a [Table](/arc/table) or [Data grid](/arc/data-grid) and open one `DeliveryTracker` per selected order.
- **Non-shipping workflows**: use [Stepper](/arc/stepper) and [Timeline](/arc/timeline) directly for onboarding, approval, or audit processes.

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

<DeliveryTracker OrderId="ARC-48291"
                 Carrier="Arc Express · Priority Air"
                 TrackingCode="1Z999AA10123456784"
                 Destination="742 Valencia St, San Francisco, CA"
                 InitialStage="3" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var tracker = new DeliveryTracker
{
    OrderId = "ARC-90412",
    Carrier = "Larkpost · Two-Day Ground",
    TrackingCode = "LP-8840-2910-441",
    Destination = "410 Terry Ave N, Seattle, WA",
    InitialStage = 2,
    Scans =
    [
        new("Arrived at regional sortation hub", "Portland, OR", "Today, 7:15 AM", 2, IsMilestone: true),
        new("Departed fulfillment facility", "Reno, NV", "Yesterday, 6:40 PM", 2),
        new("Packed & sealed", "Fulfillment Center #4", "Yesterday, 1:10 PM", 1, IsMilestone: true),
        new("Order confirmed & label printed", "Online Store", "Mon, 9:05 AM", 0, IsMilestone: true),
    ],
};
```

### Anatomy and stages

1. **Header bar**: Displays a package icon, `"Delivery tracker"` title, subtitle, a live status `Badge` (`Accent` when out for delivery, `Success` when delivered, `Default` for earlier stages), and an outline `#OrderId` badge.
2. **ETA banner and stage switcher**: Pairs `Carrier` and a stage-aware arrival headline (for example `"Arriving today by 4:30 PM"` at stage `3` or `"Delivered · Today at 2:18 PM"` at stage `4`) with five interactive stage pill buttons (`Ordered`, `Packed`, `Shipped`, `Out for Delivery`, `Delivered`).
3. **Interactive stepper**: Renders a five-step `Stepper` synchronized with the active stage; clicking any step updates the route and visible scan history.
4. **Route graphic card**: Draws a cubic Bezier path on a `DrawingSurface` with five stage waypoint dots, a glowing active marker at `stage / 4.0`, origin/destination labels, route percentage readout, `Destination` pin row, and a `CopyButton` for `TrackingCode`.
5. **Newest-first scan history**: Filters `Scans` to entries with `StageIndex <= stage` and renders them inside a `Timeline`, highlighting the latest scan with `TimelineTone.Accent` (or `TimelineTone.Success` when delivered).

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Stage transitions update the `DrawingSurface` `PaintVersion`, `Stepper`, and filtered `Timeline` reactively and inherit `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**) from the underlying `Stepper`, `Badge`, `CopyButton`, and pill button transitions.
- Under **Reduced** motion, interactive button and card transitions fall back to short `120ms` opacity fades; under **Off**, all updates snap immediately.

## Accessibility and keyboard

- **Status announcements**: Switching stages via either the `Stepper` or the stage preview pills updates a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`), announcing the newly selected stage.
- **Copyable tracking code**: The tracking number sits beside a keyboard-accessible `CopyButton` that flips its label from `"Copy"` to `"Copied"`.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves across the stage preview pills, `Stepper` items, and tracking-code `CopyButton`; `Enter` or `Space` activates the focused control.

## API reference

Public properties on `DeliveryTracker` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `OrderId` | `string` | `"ARC-48291"` | Order identifier displayed as an outline `#OrderId` badge in the header. |
| `Carrier` | `string` | `"Arc Express · Priority Air"` | Carrier and service-tier label displayed above the ETA headline. |
| `TrackingCode` | `string` | `"1Z999AA10123456784"` | Monospace carrier tracking number rendered beneath the route with a `CopyButton`. |
| `Destination` | `string` | `"742 Valencia St, San Francisco, CA"` | Delivery street address displayed beside the map pin beneath the route graphic. |
| `InitialStage` | `int` | `3` | Initial zero-based stage index (`0` = Ordered through `4` = Delivered), clamped to `0..4`. |
| `Scans` | `IReadOnlyList<DeliveryScanEvent>?` | `null` | Scan events ordered newest-first; falls back to seven sample scans when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `DeliveryScanEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Headline describing the carrier scan or milestone event. |
| `Location` | `string` | `—` | City, facility, or origin label displayed beneath the scan title. |
| `Timestamp` | `string` | `—` | Formatted date and time text shown on the timeline item. |
| `StageIndex` | `int` | `—` | Zero-based stage (`0..4`) at which this scan becomes visible in the timeline. |
| `IsMilestone` | `bool` | `false` | Uses `ArcIcons.Package` instead of `ArcIcons.CircleDot` when `true`. |

## Related

- [Wallet card](/arc/wallet-card): Payment card surface with freeze frost state, number reveal, spend meter, and recent transactions.
- [Seat map](/arc/seat-map): Interactive venue seat picker with price-tier legend, selection limit, and fee breakdown.
- [Turntable viewer](/arc/turntable-viewer): 48-frame 360° glass speaker viewer with drag coasting and finish switching.
- [Stepper](/arc/stepper): Standalone multi-step progress indicator for linear workflows.
- [Timeline](/arc/timeline): Chronological event list used for the scan history feed.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/DeliveryTracker.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
