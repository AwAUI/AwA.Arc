---
title: "Product detail"
summary: "A product page: pictures per color with thumbnails, the price, color swatches, sizes with their stock, a quantity, add to cart and save, and the details and reviews behind a switch."
---

<Demo name="Product detail" />

## When to use

`ProductDetail` is a full-page dual-perspective Fernhill product workspace uniting a merchant back-office editor (`Overview`, `Inventory`, `Analytics`, and a docked `Variant Editor` panel) with a live embedded customer **Storefront** product detail page (`Arch ceramic lamp`). Everything is wired to the same underlying variant matrix (`Clay`, `Oat`, `Charcoal` × `Small`, `Large`): editing prices, toggling tracking/oversell, or receiving inbound inventory transfer `T-0193` updates the live storefront stock, add-to-bag state, and dirty-save workflow immediately.

- **E-commerce merchandising and catalog tools**: manage product title, status (`Active`, `Draft`, `Archived`), studio photo gallery, sales channels (`Online`, `Instagram`, `TikTok`, `Amazon`), per-variant profit/margin, and multi-location warehouse stock (`Porto studio`, `Brooklyn warehouse`).
- **Live storefront preview and QA**: switch to the `Storefront` tab (and toggle `Desktop` / `Mobile` frames) to test finish swatches, size stock limits, swipeable studio photo carousels with lightbox zoom, wishlist saving, back-in-stock notifications, interactive rating histograms, and the slide-over shopping bag drawer.
- **Product performance analytics**: inspect 7/30/90-day daily `Revenue`, `Units`, and `Views` bar charts on a retained 60fps `DrawingSurface` alongside traffic sources and recent orders.

## When not to use

- **Multi-product catalog grid with faceted filtering and bulk status actions**: use [Product listing](/arc/product-listing) when browsing or managing an entire catalog rather than one product's SKU matrix.
- **Standalone image carousel without inventory or pricing controls**: use [Product gallery](/arc/product-gallery) or [Carousel](/arc/carousel).
- **Standalone shopping bag drawer**: use [Cart drawer](/arc/cart-drawer) when composing your own storefront page.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and register Arc theme tokens and commerce screen styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensCommerceControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<ProductDetail Brand="Fernhill"
               ProductName="Arch ceramic lamp"
               Price="180"
               DefaultFinish="clay"
               DefaultSize="small"
               DefaultView="overview"
               MaxQuantity="9" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var productDetail = new ProductDetail
{
    Brand = "Fernhill",
    ProductName = "Arch ceramic lamp",
    Price = 180,
    DefaultFinish = "oat",
    DefaultSize = "large",
    DefaultView = "storefront",
    OnReady = pd =>
    {
        pd.SetView("overview");
    },
};
```

### Anatomy and states

1. **Store sidebar & dirty header**: Navigates the Fernhill catalog (`Recently edited`), tracks unsaved edits (`IsDirty`, `DirtyChangeCount`) with `Save` (`Cmd+S`/`Ctrl+S`) and `Discard`, and switches among `Overview`, `Inventory`, `Analytics`, and `Storefront`.
2. **Overview & Variant Editor panel**: Edits `DraftName`, `DraftSummary`, `DraftStatus`, `DraftTags`, `DraftChannels`, and studio photography; the docked right Variant Editor configures `Price`, `CompareAt`, optional `Cost` margin (`ShowCost`), per-location stock steppers, `Track` / `Oversell` switches, SKU/barcode, and 30-day variant sales sparklines.
3. **Inventory & Analytics `DrawingSurface` views**: Receive inbound transfer `T-0193` (`TransferReceived`), review audit `Activity`, and hover-inspect 7/30/90-day `Revenue`, `Units`, or `Views` bar charts alongside traffic sources (`DefaultTrafficSources`) and `DefaultOrders`.
4. **Embedded Storefront PDP**: Renders finish swatches (`DefaultFinishes`), sizes with live sold-out/low-stock states (`DefaultSizes`), studio photo carousel + lightbox (`IsLightboxOpen`), quantity stepper capped by `MaxQuantity` and available stock, wishlist toggle (`IsWishlisted`), accordions, star-filterable reviews (`ReviewStarFilter`, `ReviewSort`), and slide-over Bag drawer (`BagItems`, `BagSubtotal`).

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Retained `DrawingSurface` views animate gallery slides, hover highlights, and Analytics bars smoothly at 60fps with zero idle timers once settled.
- Honors `ArcThemeManager.MotionLevel` (or the local `MotionLevel` override): **Full** runs smooth slide/drawer/hover transitions, **Reduced** replaces spatial motion with quick fades, and **Off** snaps immediately.

## Accessibility and keyboard

- **Roles and live announcements**: Modal lightbox and shopping bag drawers expose `dialog` semantics, toggles and accordions expose `aria-checked`, `aria-expanded`, `aria-pressed`, and `aria-selected`, and variant updates, saves, bag additions, and wishlist changes announce updates via a polite `status` live region (`aria-live="polite"`, `aria-atomic="true"`).
- **Non-color cues**: Sold-out variants show strikethrough styling and explicit `"Out of stock"` labels, while finish swatches pair hex swatches with full finish names (`Clay`, `Oat`, `Charcoal`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Cmd+S` / `Ctrl+S` | Saves unsaved merchant edits (`DirtyChangeCount` resets to `0`). |
| `ArrowLeft` / `ArrowRight` | Steps through storefront photography slides in `Storefront` view or when the lightbox is open. |
| `J` / `K` | Steps forward or backward through product variants in merchant editing tabs (`Overview`, `Inventory`, `Analytics`). |
| `Escape` | Closes the photo lightbox, shopping bag drawer, narrow variant/sidebar drawers, or dismisses the active toast. |

## API reference

Public properties and callbacks on `ProductDetail`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Brand` | `string` | `"Fernhill"` | Storefront and merchant brand name displayed in the header and sidebar. |
| `ProductName` | `string` | `"Arch ceramic lamp"` | Initial product title loaded into the draft editor and storefront PDP. |
| `Price` | `double` | `180` | Base price for the default small variant. |
| `CompareAtPrice` | `double` | `0` | Optional compare-at price shown as a struck-through original price when greater than `Price`. |
| `DefaultFinish` | `string` | `"clay"` | Initial selected finish ID (`"clay"`, `"oat"`, or `"charcoal"`). |
| `DefaultSize` | `string` | `"small"` | Initial selected size ID (`"small"` or `"large"`). |
| `DefaultView` | `string` | `"overview"` | Initial active product workspace tab (`"overview"`, `"inventory"`, `"analytics"`, or `"storefront"`). |
| `MaxQuantity` | `int` | `9` | Upper quantity bound per storefront add-to-bag action. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnReady` | `Action<ProductDetail>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveNav` | `string` | `not extracted` | Read-only active sidebar navigation item ID. |
| `ActiveOverviewPhotoId` | `string` | `not extracted` | Read-only photo ID highlighted in the Overview media grid. |
| `ActiveView` | `string` | `not extracted` | Read-only active product tab (`"overview"`, `"inventory"`, `"analytics"`, or `"storefront"`). |
| `Activity` | `IReadOnlyList<ProductActivityRecord>` | `not extracted` | Read-only product and inventory audit history entries. |
| `AnalyticsMetric` | `string` | `not extracted` | Read-only metric plotted on the Analytics bar chart (`"revenue"`, `"units"`, or `"views"`). |
| `AnalyticsRangeDays` | `int` | `not extracted` | Read-only Analytics lookback window (`7`, `30`, or `90` days). |
| `BagItemCount` | `int` | `not extracted` | Read-only total unit quantity currently in the storefront shopping bag. |
| `BagItems` | `IReadOnlyList<StorefrontBagItem>` | `not extracted` | Read-only list of items currently in the storefront shopping bag. |
| `BagSubtotal` | `int` | `not extracted` | Read-only dollar subtotal of items in the storefront shopping bag. |
| `DirtyChangeCount` | `int` | `not extracted` | Read-only count of unsaved merchant edits. |
| `DraftChannels` | `IReadOnlyList<string>` | `not extracted` | Read-only list of enabled sales channel IDs (`"online"`, `"instagram"`, `"tiktok"`, `"amazon"`). |
| `DraftImages` | `IReadOnlyList<ProductPhotoSpec>` | `not extracted` | Read-only ordered list of studio photos staged in the draft product. |
| `DraftName` | `string` | `not extracted` | Read-only current draft product title. |
| `DraftStatus` | `string` | `not extracted` | Read-only current draft status (`"active"`, `"draft"`, or `"archived"`). |
| `DraftSummary` | `string` | `not extracted` | Read-only current draft product summary copy. |
| `DraftTags` | `IReadOnlyList<string>` | `not extracted` | Read-only list of product taxonomy tags. |
| `HoveredAnalyticsBarIndex` | `int?` | `not extracted` | Read-only day index hovered in the Analytics bar chart, or `null`. |
| `IsBagOpen` | `bool` | `not extracted` | Read-only flag indicating whether the slide-over storefront Bag drawer is open. |
| `IsDirty` | `bool` | `not extracted` | Read-only flag indicating whether there are unsaved merchant changes. |
| `IsLightboxOpen` | `bool` | `not extracted` | Read-only flag indicating whether the studio photography lightbox is open. |
| `IsWishlisted` | `bool` | `not extracted` | Read-only flag indicating whether the storefront shopper saved the item. |
| `LowOrOutVariantCount` | `int` | `not extracted` | Read-only count of `finish:size` variants with low or zero available stock. |
| `ReviewSort` | `string` | `not extracted` | Read-only customer review sort mode (`"helpful"`, `"newest"`, or `"highest"`). |
| `ReviewStarFilter` | `int?` | `not extracted` | Read-only active star rating filter (`1`–`5`), or `null` for all reviews. |
| `SelectedVariantKey` | `string` | `not extracted` | Read-only active `finish:size` key loaded in the Variant Editor (for example `"clay:small"`). |
| `ShowCost` | `bool` | `not extracted` | Read-only flag controlling visibility of unit cost and profit margin in the Variant Editor. |
| `StorefrontDevice` | `string` | `not extracted` | Read-only preview viewport mode (`"desktop"` or `"mobile"`) on the Storefront tab. |
| `StorefrontFinishId` | `string` | `not extracted` | Read-only finish ID currently selected in the Storefront PDP. |
| `StorefrontQuantity` | `int` | `not extracted` | Read-only quantity staged in the Storefront PDP stepper. |
| `StorefrontSizeId` | `string` | `not extracted` | Read-only size ID currently selected in the Storefront PDP. |
| `StorefrontSlideIndex` | `int` | `not extracted` | Read-only active photo slide index in the Storefront PDP carousel. |
| `ToastMessage` | `string?` | `not extracted` | Read-only active toast notification message, or `null`. |
| `TotalAvailable` | `int` | `not extracted` | Read-only sum of available inventory across all variants and locations. |
| `TotalCommitted` | `int` | `not extracted` | Read-only sum of inventory committed to unfulfilled orders. |
| `TotalIncoming` | `int` | `not extracted` | Read-only sum of inbound inventory from pending transfers. |
| `TotalOnHand` | `int` | `not extracted` | Read-only sum of physical on-hand inventory across all locations. |
| `TransferReceived` | `bool` | `not extracted` | Read-only flag indicating whether inbound transfer `T-0193` has been received. |
| `UpdatedLabel` | `string` | `not extracted` | Read-only formatted timestamp of the last save or update. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

### `ProductActivityRecord` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the inventory or product audit event. |
| `PersonId` | `string` | `—` | Slug identifying the team member who performed the action. |
| `Text` | `string` | `—` | Human-readable summary of the price, stock, media, or channel update. |
| `When` | `string` | `—` | Formatted timestamp string displayed in the activity feed. |

### `ProductPhotoSpec` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Photo asset key mapped to procedural vector studio photography. |
| `Alt` | `string` | `—` | Descriptive accessible alt text for the studio or room photograph. |

### `StorefrontBagItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `VariantKey` | `string` | `—` | Composite `finish:size` key (for example `"clay:small"`). |
| `ProductName` | `string` | `—` | Product title displayed in the shopping bag drawer. |
| `FinishName` | `string` | `—` | Selected finish label (for example `"Clay"`). |
| `SizeName` | `string` | `—` | Selected size label (for example `"Small"`). |
| `SwatchHex` | `string` | `—` | Hex color string for the variant swatch indicator. |
| `ImageId` | `string` | `—` | Thumbnail photo key displayed beside the bag line item. |
| `UnitPrice` | `int` | `—` | Unit price in USD for this variant. |
| `Quantity` | `int` | `—` | Quantity of this variant added to the shopping bag. |

## Related

- [Product listing](/arc/product-listing): Multi-product catalog grid/table with faceted filtering and quick inspection.
- [Invoice studio](/arc/invoice-studio): Multi-invoice billing editor and receivables tracker.
- [Product gallery](/arc/product-gallery): Standalone multi-photo product viewer with thumbnails.
- [Cart drawer](/arc/cart-drawer): Slide-over shopping bag drawer block.

## Source

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/Commerce/ProductDetail.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
