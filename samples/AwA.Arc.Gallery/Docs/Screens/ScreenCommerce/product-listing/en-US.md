---
title: "Product listing"
summary: "A product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart."
---

<Demo name="Product listing" />

## When to use

`ProductListing` — A product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart.

- Use when you need a product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart.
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

`ProductListing` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Full-page commerce product listing screen (1:1 port of official `uiarc.dev/components/screens/product-listing`): Oakmere merchant workspace with sidebar navigation (Home, Orders, Products, Inventory with live low-stock badge, Customers, Discounts, Analytics) and Sales Channels section (Online store, Instagram, TikTok Shop, Amazon with sync status and live active counts), header with breadcrumbs, CSV Export, Add Product draft creation with undo, status tabs (All, Active, Drafts, Low stock, Archived), search and multi-facet filters (Collection, Price range, Color swatches, Size), sort selector, Grid/List layout toggle, a single retained 60fps DrawingSurface rendering crisp procedural vector studio thumbnails, selection checkboxes, stock meters, channel marks, and drag-to-reorder rows with spring settle and zero VDOM rebuilds, a floating bulk-action / undo toast bar, and a slide-over Product Inspector drawer with studio/room gallery toggle, inline name & price editing, status switcher, interactive 14-day Daily Sales bar chart, per-size inventory steppers, channel switches, and activity feed.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-current`, `aria-expanded`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: A product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart.
- **Responsive**: Full-page commerce product listing screen (1:1 port of official `uiarc.dev/components/screens/product-listing`): Oakmere merchant workspace with sidebar navigation (Home, Orders, Products, Inventory with live low-stock badge, Customers, Discounts, Analytics) and Sales Channels section (Online store, Instagram, TikTok Shop, Amazon with sync status and live active counts), header with breadcrumbs, CSV Export, Add Product draft creation with undo, status tabs (All, Active, Drafts, Low stock, Archived), search and multi-facet filters (Collection, Price range, Color swatches, Size), sort selector, Grid/List layout toggle, a single retained 60fps DrawingSurface rendering crisp procedural vector studio thumbnails, selection checkboxes, stock meters, channel marks, and drag-to-reorder rows with spring settle and zero VDOM rebuilds, a floating bulk-action / undo toast bar, and a slide-over Product Inspector drawer with studio/room gallery toggle, inline name & price editing, status switcher, interactive 14-day Daily Sales bar chart, per-size inventory steppers, channel switches, and activity feed.
- **Performance**: Full-page commerce product listing screen (1:1 port of official `uiarc.dev/components/screens/product-listing`): Oakmere merchant workspace with sidebar navigation (Home, Orders, Products, Inventory with live low-stock badge, Customers, Discounts, Analytics) and Sales Channels section (Online store, Instagram, TikTok Shop, Amazon with sync status and live active counts), header with breadcrumbs, CSV Export, Add Product draft creation with undo, status tabs (All, Active, Drafts, Low stock, Archived), search and multi-facet filters (Collection, Price range, Color swatches, Size), sort selector, Grid/List layout toggle, a single retained 60fps DrawingSurface rendering crisp procedural vector studio thumbnails, selection checkboxes, stock meters, channel marks, and drag-to-reorder rows with spring settle and zero VDOM rebuilds, a floating bulk-action / undo toast bar, and a slide-over Product Inspector drawer with studio/room gallery toggle, inline name & price editing, status switcher, interactive 14-day Daily Sales bar chart, per-size inventory steppers, channel switches, and activity feed.

## API reference

Public properties and callbacks on `ProductListing`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultSort` | `string` | `"featured"` | Text value controlling the component's default sort content. |
| `DefaultView` | `string` | `"grid"` | Text value controlling the component's default view content. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `StoreName` | `string` | `"Oakmere"` | Text value controlling the component's store name content. |
| `Title` | `string` | `"Products"` | Primary title displayed by the component. |
| `InitialProducts` | `IReadOnlyList<CatalogProduct>?` | `null` | Collection or structured initial products data consumed by the component. |
| `OnProductChange` | `Action<CatalogProduct>?` | `null` | Invoked after product changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<ProductListing>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveNav` | `string` | `not extracted` | Read-only active nav state exposed by the component. |
| `ActiveStatusTab` | `string` | `not extracted` | Read-only active status tab state exposed by the component. |
| `ActiveViewMode` | `string` | `not extracted` | Read-only active view mode state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `FrameTickCount` | `int` | `not extracted` | Read-only frame tick count state exposed by the component. |
| `HasActiveFilters` | `bool` | `not extracted` | Read-only has active filters state exposed by the component. |
| `InspectedProductId` | `string?` | `not extracted` | Read-only inspected product id state exposed by the component. |
| `IsAnimationLoopActive` | `bool` | `not extracted` | Read-only is animation loop active state exposed by the component. |
| `IsDraggingRow` | `bool` | `not extracted` | Read-only is dragging row state exposed by the component. |
| `IsInspectorOpen` | `bool` | `not extracted` | Read-only is inspector open state exposed by the component. |
| `LastExportCsv` | `string` | `not extracted` | Read-only last export csv state exposed by the component. |
| `NoticeText` | `string?` | `not extracted` | Read-only notice text state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | Read-only paint count state exposed by the component. |
| `Products` | `IReadOnlyList<CatalogProduct>` | `not extracted` | Read-only products state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | Read-only search query state exposed by the component. |
| `SelectedProductIds` | `IReadOnlyCollection<string>` | `not extracted` | Read-only selected product ids state exposed by the component. |
| `ShowSales` | `bool` | `not extracted` | Read-only show sales state exposed by the component. |
| `SortBy` | `string` | `not extracted` | Read-only sort by state exposed by the component. |
| `VisibleProducts` | `IReadOnlyList<CatalogProduct>` | `not extracted` | Read-only visible products state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `CatalogProduct` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Detail` | `string` | `—` | Text data supplied by the consuming application. |
| `Price` | `int` | `—` | Numeric value supplied by the consuming application. |
| `CompareAt` | `int?` | `—` | Structured data supplied by the consuming application. |
| `ArtKind` | `string` | `—` | Text data supplied by the consuming application. |
| `Colors` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `Sizes` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `Sku` | `string` | `—` | Text data supplied by the consuming application. |
| `Category` | `string` | `—` | Text data supplied by the consuming application. |
| `Status` | `string` | `—` | Text data supplied by the consuming application. |
| `Stock` | `IReadOnlyDictionary<string, int>` | `—` | Collection data supplied by the consuming application. |
| `Sold30` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Sales14` | `IReadOnlyList<int>` | `—` | Collection data supplied by the consuming application. |
| `Channels` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `Updated` | `string` | `—` | Text data supplied by the consuming application. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `Added` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Rank` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Activity` | `IReadOnlyList<ProductActivityItem>` | `—` | Collection data supplied by the consuming application. |

### `ProductActivityItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `PersonId` | `string` | `—` | Text data supplied by the consuming application. |
| `PersonName` | `string` | `—` | Text data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `When` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Product detail](/arc/product-detail): A product page: pictures per color with thumbnails, the price, color swatches, sizes with their stock, a quantity, add to cart and save, and the details and reviews behind a switch.
- [Invoice studio](/arc/invoice-studio): An invoice editor with a live printed preview: a client and payment terms, line items with quantity, price and tax, a discount as a percentage or an amount, totals that follow every edit, and a checked send.

## Source

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/Commerce/ProductListing.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
