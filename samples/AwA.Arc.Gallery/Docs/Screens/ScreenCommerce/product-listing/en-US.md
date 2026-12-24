---
title: "Product listing"
summary: "A product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart."
---

<Demo name="Product listing" />

## When to use

`ProductListing` is a full-page Oakmere commerce catalog and merchandising workspace built around a single retained 60fps `DrawingSurface`. It pairs a store sidebar (navigation plus live `Online store`, `Instagram`, `TikTok Shop`, and `Amazon` sales-channel sync counts) with status tabs (`All`, `Active`, `Drafts`, `Low stock`, `Archived`), multi-facet filters (Collection, Price range, Color swatches, Size), `Grid` / `List` switching, drag-to-reorder rows with spring settle, bulk status actions with Undo, CSV export, and a slide-over Product Inspector drawer with inline editing and 14-day Daily Sales charts.

- **E-commerce catalog and inventory operations**: filter products across collections (`Seating`, `Lighting`, `Textiles`, `Tableware`, `Furniture`), colorways, sizes, and price ranges, check multiple items for bulk status updates, or export the active view to CSV (`ExportCsv`).
- **Visual merchandising with drag-to-reorder**: switch to `Featured` sort and drag rows directly on the retained `DrawingSurface` to reprioritize catalog order, while inspecting studio/room thumbnails and live colorway swatches.
- **In-place SKU inspection without page transitions**: open any card or row in the slide-over Product Inspector drawer to edit name and price (`PatchProduct`), step per-size stock (`SetProductStock`), toggle sales channels (`SetProductChannel`), and inspect 14-day daily sales bars.

## When not to use

- **Deep single-SKU editing and live customer storefront PDP**: use [Product detail](/arc/product-detail) for multi-location warehouse transfers, variant margin calculators, and a customer shopping bag drawer.
- **Invoice authoring and B2B billing**: use [Invoice studio](/arc/invoice-studio) for line-item invoicing and receivables.
- **Standalone filter bar without catalog cards or inspector**: use [Filter toolbar](/arc/filter-toolbar) or [Chip group](/arc/chip-group) inside your own layout.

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

<ProductListing StoreName="Oakmere"
                Title="Products"
                DefaultSort="featured"
                DefaultView="grid" />
```

### C#

```csharp
using System;
using AwA.Arc.Blocks;

var catalog = new ProductListing
{
    StoreName = "Oakmere",
    Title = "Products",
    DefaultSort = "best-selling",
    DefaultView = "list",
    OnProductChange = product => Console.WriteLine($"Updated {product.Name}: ${product.Price}"),
};
```

### Anatomy and states

1. **Workspace sidebar & sales channels**: Switches across `Home`, `Orders`, `Products`, `Inventory` (with live low-stock badge), `Customers`, `Discounts`, and `Analytics`, plus `Online store`, `Instagram`, `TikTok Shop`, and `Amazon` channel filters with active item counts.
2. **Header, status tabs & multi-facet toolbar**: Provides CSV export, `+ Add product` draft creation (with Undo), status tabs (`All`, `Active`, `Drafts`, `Low stock`, `Archived`), search, Collection / Price / Color / Size filter popovers, sort selector, and `Grid` / `List` segmented toggle.
3. **Retained catalog `DrawingSurface`**: Renders procedural vector studio artwork cached in `DisplayList`s, colorway swatch dots, compare-at pricing, stock meters, channel marks, bulk selection checkboxes, and drag-to-reorder handles—all without rebuilding the root `Component`.
4. **Floating bulk bar & Undo toast**: Checking cards or rows (`SelectedProductIds`) surfaces bulk status actions (`Active`, `Draft`, `Archived`); adding, bulk-updating, or editing displays an undoable notice (`NoticeText`).
5. **Slide-over Product Inspector drawer**: Opens on card/row activation with studio/room gallery toggle, inline name & price editing, status switcher, interactive 14-day Daily Sales bar chart, per-size inventory steppers, channel toggles, and activity feed.

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Dragging rows to reorder, scrolling, and hover/selection highlights run on the retained `DrawingSurface` at 60fps with spring settle and zero per-frame VDOM rebuilds, halting the frame loop automatically once settled.
- Honors `ArcThemeManager.MotionLevel` (or the local `MotionLevel` override): **Full** plays row settle springs and inspector/toast transitions, **Reduced** falls back to quick fades, and **Off** snaps immediately.

## Accessibility and keyboard

- **Roles and live announcements**: Status tabs and layout toggles expose `aria-current` and `aria-pressed`, filter triggers expose `aria-expanded`, and filter updates, bulk selection, product creation, stock edits, and CSV export announce updates via a polite `status` live region (`aria-live="polite"`, `aria-atomic="true"`).
- **Non-color cues**: Low-stock and out-of-stock states pair color indicators with numeric stock readouts (`Stock`), status pills (`Active`, `Draft`, `Archived`), and channel icons.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Moves focus to the previous or next product in `Grid` or `List` layout. |
| `ArrowUp` / `ArrowDown` | Moves focus by one row (stride equals active column count in `Grid` mode or `1` in `List` mode). |
| `Home` / `End` | Jumps focus to the first or last visible product. |
| `Enter` | Opens the Product Inspector drawer for the focused product. |
| `X` | Toggles bulk selection on the focused product. |
| `J` / `K` | Steps the open Product Inspector forward or backward through visible products. |
| `Escape` | Cancels an active row drag, clears bulk selection, closes the compact sidebar, or closes the Product Inspector. |

## API reference

Public properties and callbacks on `ProductListing`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Products"` | Primary title for the products catalog workspace. |
| `StoreName` | `string` | `"Oakmere"` | Store name displayed in the sidebar switcher and header breadcrumb. |
| `DefaultSort` | `string` | `"featured"` | Initial sort order (`"featured"`, `"best-selling"`, `"newest"`, `"stock-asc"`, `"price-asc"`, or `"price-desc"`). |
| `DefaultView` | `string` | `"grid"` | Initial layout mode (`"grid"` or `"list"`). |
| `InitialProducts` | `IReadOnlyList<CatalogProduct>?` | `null` | Optional custom product dataset; loads the 14-item Oakmere catalog when `null`. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnProductChange` | `Action<CatalogProduct>?` | `null` | Invoked whenever a product's name, price, status, stock, or channels mutate. |
| `OnReady` | `Action<ProductListing>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveNav` | `string` | `not extracted` | Read-only active sidebar section or sales channel ID. |
| `ActiveStatusTab` | `string` | `not extracted` | Read-only active status tab (`"all"`, `"active"`, `"draft"`, `"low"`, or `"archived"`). |
| `ActiveViewMode` | `string` | `not extracted` | Read-only current layout mode (`"grid"` or `"list"`). |
| `HasActiveFilters` | `bool` | `not extracted` | Read-only flag indicating whether collection, price, color, size, or search filters are active. |
| `InspectedProductId` | `string?` | `not extracted` | Read-only ID of the product currently open in the inspector drawer, or `null`. |
| `IsDraggingRow` | `bool` | `not extracted` | Read-only flag indicating whether a drag-to-reorder gesture is active. |
| `IsInspectorOpen` | `bool` | `not extracted` | Read-only flag indicating whether the slide-over Product Inspector is open. |
| `LastExportCsv` | `string` | `not extracted` | Read-only CSV string produced by the most recent `ExportCsv` call. |
| `NoticeText` | `string?` | `not extracted` | Read-only active notice/undo banner text, or `null`. |
| `Products` | `IReadOnlyList<CatalogProduct>` | `not extracted` | Read-only full list of products in the catalog. |
| `SearchQuery` | `string` | `not extracted` | Read-only live search query filtering products. |
| `SelectedProductIds` | `IReadOnlyCollection<string>` | `not extracted` | Read-only set of product IDs currently checked for bulk actions. |
| `ShowSales` | `bool` | `not extracted` | Read-only flag toggling 30-day sales readouts on cards and rows. |
| `SortBy` | `string` | `not extracted` | Read-only active sort key. |
| `VisibleProducts` | `IReadOnlyList<CatalogProduct>` | `not extracted` | Read-only filtered and sorted products currently displayed on the canvas. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

### `CatalogProduct` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique product identifier. |
| `Name` | `string` | `—` | Product title displayed on cards, list rows, and the inspector header. |
| `Detail` | `string` | `—` | Short material or subtitle string (for example `"Oak and paper cord"`). |
| `Price` | `int` | `—` | Current unit price in USD. |
| `CompareAt` | `int?` | `null` | Optional original price shown struck through when discounted. |
| `ArtKind` | `string` | `—` | Procedural vector artwork key (for example `"lounge-chair"` or `"table-lamp"`). |
| `Colors` | `IReadOnlyList<string>` | `—` | List of color option IDs matching `DefaultColors` (`"oat"`, `"clay"`, `"sage"`, `"charcoal"`, `"chalk"`). |
| `Sizes` | `IReadOnlyList<string>` | `—` | Available size codes (`"S"`, `"M"`, `"L"`). |
| `Sku` | `string` | `—` | Base SKU code displayed in the list and inspector. |
| `Category` | `string` | `—` | Collection name (`"Seating"`, `"Lighting"`, `"Textiles"`, `"Tableware"`, `"Furniture"`). |
| `Status` | `string` | `—` | Merchandising status (`"active"`, `"draft"`, or `"archived"`). |
| `Stock` | `IReadOnlyDictionary<string, int>` | `—` | Per-size available unit counts keyed by size code. |
| `Sold30` | `int` | `—` | Units sold over the trailing 30 days. |
| `Sales14` | `IReadOnlyList<int>` | `—` | 14-day daily unit sales array plotted in the Product Inspector chart. |
| `Channels` | `IReadOnlyList<string>` | `—` | Enabled sales channel IDs (`"online"`, `"instagram"`, `"tiktok"`, `"amazon"`). |
| `Updated` | `string` | `—` | Formatted last-updated date string. |
| `Badge` | `string?` | `null` | Optional merchandising badge label (for example `"New"`). |
| `Added` | `int` | `—` | Relative recency rank used by `Newest` sorting. |
| `Rank` | `int` | `—` | Featured order rank used by `Featured` sorting. |
| `Activity` | `IReadOnlyList<ProductActivityItem>` | `—` | Product audit history displayed inside the inspector drawer. |

### `ProductActivityItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the product activity entry. |
| `PersonId` | `string` | `—` | Identifier of the team member who made the change. |
| `PersonName` | `string` | `—` | Team member display name shown in the inspector activity list. |
| `Text` | `string` | `—` | Description of the inventory, pricing, or channel update. |
| `When` | `string` | `—` | Formatted relative or short date label. |

## Related

- [Product detail](/arc/product-detail): Single-product merchant SKU editor and live storefront PDP.
- [Invoice studio](/arc/invoice-studio): Multi-invoice billing editor and receivables workspace.
- [Filter toolbar](/arc/filter-toolbar): Standalone search and facet filter bar.
- [Chip group](/arc/chip-group): Standalone interactive filter chips primitive.

## Source

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/Commerce/ProductListing.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
