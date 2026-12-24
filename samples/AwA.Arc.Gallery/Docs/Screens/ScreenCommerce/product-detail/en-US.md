---
title: "Product detail"
summary: "A product page: pictures per color with thumbnails, the price, color swatches, sizes with their stock, a quantity, add to cart and save, and the details and reviews behind a switch."
---

<Demo name="Product detail" />

## When to use

`ProductDetail` — A product page: pictures per color with thumbnails, the price, color swatches, sizes with their stock, a quantity, add to cart and save, and the details and reviews behind a switch.

- Use when you need a product page: pictures per color with thumbnails, the price, color swatches, sizes with their stock, a quantity, add to cart and save, and the details and reviews behind a switch.
- **Complete workspace templates**: assemble full-page CRM, calendar, inbox, commerce, or project views wired to Arc tokens.
- **Interactive product prototypes**: demonstrate realistic multi-panel workflows with keyboard navigation and live state.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensCommerceControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`ProductDetail` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Full-page Product Detail merchant & storefront workspace (1:1 port of official `uiarc.dev/components/screens/product-detail` for Fernhill's `Arch ceramic lamp`): Features the Fernhill store sidebar (navigation + Recently edited catalog + Sofia Ramirez account), live Save / Discard / Preview header, 4 product tabs (`Overview`, `Inventory`, `Analytics`, `Storefront`), docked right Variant Editor panel (pricing with live profit/margin, multi-location stock steppers, tracking/oversell switches, SKU/barcode, 30-day sparkline, `J`/`K` variant stepping), incoming Transfer `T-0193` receiving, 7/30/90-day Analytics daily Revenue/Units/Views bar chart, and the live embedded Storefront PDP (Clay/Oat/Charcoal finishes, Small/Large sizes, swipeable studio photography carousel with lightbox zoom, wishlist, back-in-stock notify, shipping perks, interactive rating histogram & verified reviews, accordions, and slide-over Bag drawer) — powered by retained 60fps DrawingSurface rendering with cached TextLayouts, zero idle timers, full Reduced support, and zero root Build rebuilds.
- **Semantic roles**: `dialog`, `status`.
- **ARIA attributes**: `aria-atomic`, `aria-checked`, `aria-expanded`, `aria-label`, `aria-live`, `aria-pressed`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Full-page Product Detail merchant & storefront workspace (1:1 port of official `uiarc.dev/components/screens/product-detail` for Fernhill's `Arch ceramic lamp`): Features the Fernhill store sidebar (navigation + Recently edited catalog + Sofia Ramirez account), live Save / Discard / Preview header, 4 product tabs (`Overview`, `Inventory`, `Analytics`, `Storefront`), docked right Variant Editor panel (pricing with live profit/margin, multi-location stock steppers, tracking/oversell switches, SKU/barcode, 30-day sparkline, `J`/`K` variant stepping), incoming Transfer `T-0193` receiving, 7/30/90-day Analytics daily Revenue/Units/Views bar chart, and the live embedded Storefront PDP (Clay/Oat/Charcoal finishes, Small/Large sizes, swipeable studio photography carousel with lightbox zoom, wishlist, back-in-stock notify, shipping perks, interactive rating histogram & verified reviews, accordions, and slide-over Bag drawer) — powered by retained 60fps DrawingSurface rendering with cached TextLayouts, zero idle timers, full Reduced support, and zero root Build rebuilds.
- **Performance**: Full-page Product Detail merchant & storefront workspace (1:1 port of official `uiarc.dev/components/screens/product-detail` for Fernhill's `Arch ceramic lamp`): Features the Fernhill store sidebar (navigation + Recently edited catalog + Sofia Ramirez account), live Save / Discard / Preview header, 4 product tabs (`Overview`, `Inventory`, `Analytics`, `Storefront`), docked right Variant Editor panel (pricing with live profit/margin, multi-location stock steppers, tracking/oversell switches, SKU/barcode, 30-day sparkline, `J`/`K` variant stepping), incoming Transfer `T-0193` receiving, 7/30/90-day Analytics daily Revenue/Units/Views bar chart, and the live embedded Storefront PDP (Clay/Oat/Charcoal finishes, Small/Large sizes, swipeable studio photography carousel with lightbox zoom, wishlist, back-in-stock notify, shipping perks, interactive rating histogram & verified reviews, accordions, and slide-over Bag drawer) — powered by retained 60fps DrawingSurface rendering with cached TextLayouts, zero idle timers, full Reduced support, and zero root Build rebuilds.

## API reference

Public properties and callbacks on `ProductDetail`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Brand` | `string` | `"Fernhill"` | Text value controlling the component's brand content. |
| `CompareAtPrice` | `double` | `0` | Controls the compare at price setting. |
| `DefaultFinish` | `string` | `"clay"` | Text value controlling the component's default finish content. |
| `DefaultSize` | `string` | `"small"` | Text value controlling the component's default size content. |
| `DefaultView` | `string` | `"overview"` | Text value controlling the component's default view content. |
| `MaxQuantity` | `int` | `9` | Controls the max quantity setting. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `Price` | `double` | `180` | Controls the price setting. |
| `ProductName` | `string` | `"Arch ceramic lamp"` | Text value controlling the component's product name content. |
| `OnReady` | `Action<ProductDetail>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveNav` | `string` | `not extracted` | Read-only active nav state exposed by the component. |
| `ActiveOverviewPhotoId` | `string` | `not extracted` | Read-only active overview photo id state exposed by the component. |
| `ActiveView` | `string` | `not extracted` | Read-only active view state exposed by the component. |
| `Activity` | `IReadOnlyList<ProductActivityRecord>` | `not extracted` | Read-only activity state exposed by the component. |
| `AnalyticsMetric` | `string` | `not extracted` | Read-only analytics metric state exposed by the component. |
| `AnalyticsRangeDays` | `int` | `not extracted` | Read-only analytics range days state exposed by the component. |
| `BagItemCount` | `int` | `not extracted` | Read-only bag item count state exposed by the component. |
| `BagItems` | `IReadOnlyList<StorefrontBagItem>` | `not extracted` | Read-only bag items state exposed by the component. |
| `BagSubtotal` | `int` | `not extracted` | Read-only bag subtotal state exposed by the component. |
| `DirtyChangeCount` | `int` | `not extracted` | Read-only dirty change count state exposed by the component. |
| `DraftChannels` | `IReadOnlyList<string>` | `not extracted` | Read-only draft channels state exposed by the component. |
| `DraftImages` | `IReadOnlyList<ProductPhotoSpec>` | `not extracted` | Read-only draft images state exposed by the component. |
| `DraftName` | `string` | `not extracted` | Read-only draft name state exposed by the component. |
| `DraftStatus` | `string` | `not extracted` | Read-only draft status state exposed by the component. |
| `DraftSummary` | `string` | `not extracted` | Read-only draft summary state exposed by the component. |
| `DraftTags` | `IReadOnlyList<string>` | `not extracted` | Read-only draft tags state exposed by the component. |
| `HoveredAnalyticsBarIndex` | `int?` | `not extracted` | Read-only hovered analytics bar index state exposed by the component. |
| `IsBagOpen` | `bool` | `not extracted` | Read-only is bag open state exposed by the component. |
| `IsDirty` | `bool` | `not extracted` | Read-only is dirty state exposed by the component. |
| `IsLightboxOpen` | `bool` | `not extracted` | Read-only is lightbox open state exposed by the component. |
| `IsWishlisted` | `bool` | `not extracted` | Read-only is wishlisted state exposed by the component. |
| `LowOrOutVariantCount` | `int` | `not extracted` | Read-only low or out variant count state exposed by the component. |
| `ReviewSort` | `string` | `not extracted` | Read-only review sort state exposed by the component. |
| `ReviewStarFilter` | `int?` | `not extracted` | Read-only review star filter state exposed by the component. |
| `SelectedVariantKey` | `string` | `not extracted` | Read-only selected variant key state exposed by the component. |
| `ShowCost` | `bool` | `not extracted` | Read-only show cost state exposed by the component. |
| `StorefrontDevice` | `string` | `not extracted` | Read-only storefront device state exposed by the component. |
| `StorefrontFinishId` | `string` | `not extracted` | Read-only storefront finish id state exposed by the component. |
| `StorefrontQuantity` | `int` | `not extracted` | Read-only storefront quantity state exposed by the component. |
| `StorefrontSizeId` | `string` | `not extracted` | Read-only storefront size id state exposed by the component. |
| `StorefrontSlideIndex` | `int` | `not extracted` | Read-only storefront slide index state exposed by the component. |
| `ToastMessage` | `string?` | `not extracted` | Read-only toast message state exposed by the component. |
| `TotalAvailable` | `int` | `not extracted` | Read-only total available state exposed by the component. |
| `TotalCommitted` | `int` | `not extracted` | Read-only total committed state exposed by the component. |
| `TotalIncoming` | `int` | `not extracted` | Read-only total incoming state exposed by the component. |
| `TotalOnHand` | `int` | `not extracted` | Read-only total on hand state exposed by the component. |
| `TransferReceived` | `bool` | `not extracted` | Read-only transfer received state exposed by the component. |
| `UpdatedLabel` | `string` | `not extracted` | Read-only updated label state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ProductActivityRecord` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `PersonId` | `string` | `—` | Text data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `When` | `string` | `—` | Text data supplied by the consuming application. |

### `ProductPhotoSpec` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Alt` | `string` | `—` | Text data supplied by the consuming application. |

### `StorefrontBagItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `VariantKey` | `string` | `—` | Text data supplied by the consuming application. |
| `ProductName` | `string` | `—` | Text data supplied by the consuming application. |
| `FinishName` | `string` | `—` | Text data supplied by the consuming application. |
| `SizeName` | `string` | `—` | Text data supplied by the consuming application. |
| `SwatchHex` | `string` | `—` | Text data supplied by the consuming application. |
| `ImageId` | `string` | `—` | Text data supplied by the consuming application. |
| `UnitPrice` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Quantity` | `int` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Product listing](/arc/product-listing): A product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart.
- [Invoice studio](/arc/invoice-studio): An invoice editor with a live printed preview: a client and payment terms, line items with quantity, price and tax, a discount as a percentage or an amount, totals that follow every edit, and a checked send.

## Source

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/Commerce/ProductDetail.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
