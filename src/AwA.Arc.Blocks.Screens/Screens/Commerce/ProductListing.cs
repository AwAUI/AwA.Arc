using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Catalog product entry displayed in <see cref="ProductListing"/>.</summary>
public sealed record CatalogListingProduct(
    string Id,
    string Name,
    string Category,
    double Price,
    double? CompareAtPrice,
    double Rating,
    int Reviews,
    string[] Swatches,
    bool InStock,
    string? BadgeText = null);

/// <summary>
/// Storefront product listing screen with category filter pills, max-price slider, in-stock-only switch,
/// sort selector (Featured, Price Low-High, Price High-Low, Rating), responsive product card grid with
/// ratings, sale prices, color dots, and Quick Add to cart counter.
/// </summary>
public sealed partial class ProductListing : Component
{
    private static readonly string[] Categories = ["All", "Bags", "Outdoor", "Kitchen", "Home"];

    private static readonly SelectOption[] SortOptions =
    [
        new("featured", "Featured"),
        new("price-asc", "Price: Low to High"),
        new("price-desc", "Price: High to Low"),
        new("rating", "Highest Rated"),
    ];

    private static readonly CatalogListingProduct[] Products =
    [
        new("tote", "Market tote", "Bags", 48, null, 4.8, 126, ["#C9B79C", "#3F5A4A", "#2F3A56"], true, "Bestseller"),
        new("bottle", "Trail bottle, 750 ml", "Outdoor", 36, null, 4.6, 88, ["#3D7A8C", "#D9734E", "#2B2B2E"], true),
        new("mug", "Speckled stoneware mug", "Kitchen", 22, null, 4.9, 204, ["#E6DCCB", "#8E7C69"], true),
        new("cap", "Six-panel field cap", "Outdoor", 28, null, 4.3, 41, ["#5B6B48", "#B5523B", "#22324A"], true, "New"),
        new("candle", "Cedar & fig candle", "Home", 34, 42, 4.7, 63, ["#B98B5E", "#6F4E37"], true, "Sale"),
        new("notebook", "Linen notebook, A5", "Home", 18, null, 4.5, 150, ["#3E5C76", "#A23E48", "#6A7F5C"], true),
        new("tote-mini", "Mini canvas tote", "Bags", 32, null, 4.4, 37, ["#2F3A56", "#C9B79C"], true, "New"),
        new("flask", "Insulated coffee flask", "Kitchen", 29, null, 4.2, 22, ["#A9A49A", "#3D7A8C"], false),
        new("mug-pair", "Stacking mugs, pair", "Kitchen", 38, 46, 4.6, 59, ["#5E7F8F", "#E6DCCB"], true, "Sale"),
        new("cap-wool", "Brushed wool cap", "Outdoor", 34, null, 4.1, 18, ["#7A6A58", "#2B2B2E"], true),
        new("candle-trio", "Botanical votive trio", "Home", 26, null, 4.8, 47, ["#D7A6A0", "#9DB5A1"], true),
        new("sketchbook", "Hardbound sketchbook, A4", "Home", 24, null, 4.7, 95, ["#2D2D30", "#C2A878"], false),
    ];

    private readonly State<string> _search = new("");
    private readonly State<string> _category = new("All");
    private readonly State<double> _maxPrice = new(60.0);
    private readonly State<bool> _inStockOnly = new(false);
    private readonly State<string> _sort = new("featured");
    private readonly State<int> _cartItems = new(0);
    private readonly State<double> _cartSubtotal = new(0.0);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Everyday goods";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string query = _search.Value.Trim();
        string category = _category.Value;
        double maxPrice = _maxPrice.Value;
        bool inStockOnly = _inStockOnly.Value;
        string sort = _sort.Value;

        IEnumerable<CatalogListingProduct> filtered = Products.Where(p =>
        {
            if (!string.Equals(category, "All", StringComparison.Ordinal) &&
                !string.Equals(p.Category, category, StringComparison.Ordinal))
            {
                return false;
            }
            if (p.Price > maxPrice) return false;
            if (inStockOnly && !p.InStock) return false;
            if (!string.IsNullOrEmpty(query) &&
                !p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !p.Category.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return true;
        });

        List<CatalogListingProduct> sorted = sort switch
        {
            "price-asc" => filtered.OrderBy(p => p.Price).ToList(),
            "price-desc" => filtered.OrderByDescending(p => p.Price).ToList(),
            "rating" => filtered.OrderByDescending(p => p.Rating).ThenByDescending(p => p.Reviews).ToList(),
            _ => filtered.ToList(),
        };

        var headerActions = new Div
        {
            Class = "flex items-center gap-2",
            Children =
            [
                new Badge
                {
                    Variant = _cartItems.Value > 0 ? BadgeVariant.Accent : BadgeVariant.Default,
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Package, "size-3.5"),
                        new UIText("Cart: " + _cartItems.Value.ToString(CultureInfo.InvariantCulture) + " (" + BlockParts.FormatCurrency(_cartSubtotal.Value) + ")"),
                    ],
                },
            ],
        };

        var categoryPills = new NodeList();
        for (int i = 0; i < Categories.Length; i++)
        {
            string cat = Categories[i];
            int count = string.Equals(cat, "All", StringComparison.Ordinal)
                ? Products.Length
                : Products.Count(p => string.Equals(p.Category, cat, StringComparison.Ordinal));
            categoryPills.Add(BlockParts.PillButton(cat, string.Equals(category, cat, StringComparison.Ordinal), () => _category.Value = cat, count.ToString(CultureInfo.InvariantCulture)));
        }

        var toolbar = new Div
        {
            Class = "flex w-full items-center justify-between gap-4 flex-wrap",
            Children =
            [
                new Div { Class = "flex items-center gap-2 flex-wrap", Children = categoryPills },
                new Div
                {
                    Class = "flex items-center gap-4 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 min-w-[180px]",
                            Children =
                            [
                                new Span { Class = "text-xs text-secondary whitespace-nowrap tabular-nums", Children = [new UIText("Max $" + ((int)maxPrice).ToString(CultureInfo.InvariantCulture))] },
                                new Slider
                                {
                                    Min = 15,
                                    Max = 60,
                                    Step = 1,
                                    Value = maxPrice,
                                    ValueChanged = v => _maxPrice.Value = v,
                                    Class = "w-28",
                                },
                            ],
                        },
                        new Switch
                        {
                            Checked = inStockOnly,
                            CheckedChanged = v => _inStockOnly.Value = v,
                            Label = "In stock only",
                        },
                        new Select
                        {
                            Options = SortOptions,
                            Value = sort,
                            ValueChanged = v => _sort.Value = v,
                            Size = ControlSize.Small,
                            Class = "w-44",
                        },
                    ],
                },
            ],
        };

        Node gridContent;
        if (sorted.Count == 0)
        {
            gridContent = new Div
            {
                Class = "flex flex-col items-center justify-center gap-3 rounded-panel border border-dashed border-border bg-surface-muted/20 py-12 text-center",
                Children =
                [
                    new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText("No products match your filters")] },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => ResetFilters(),
                        Children = [new UIText("Reset filters")],
                    },
                ],
            };
        }
        else
        {
            var cards = new NodeList();
            for (int i = 0; i < sorted.Count; i++)
            {
                cards.Add(BuildProductCard(sorted[i]));
            }
            gridContent = new Div
            {
                Class = "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-4",
                Children = cards,
            };
        }

        var shell = new ScreenShell
        {
            Title = Title,
            Subtitle = sorted.Count.ToString(CultureInfo.InvariantCulture) + " of " + Products.Length.ToString(CultureInfo.InvariantCulture) + " goods shown",
            Icon = ArcIcons.LayoutGrid,
            SearchValue = _search.Value,
            SearchPlaceholder = "Search catalog...",
            SearchChanged = v => _search.Value = v,
            Actions = headerActions,
            Toolbar = toolbar,
            Children = [gridContent],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-product-listing", "w-full", Class, Rest);
    }

    private Div BuildProductCard(CatalogListingProduct product)
    {
        string primarySwatch = product.Swatches.Length > 0 ? product.Swatches[0] : "#6B7280";

        var dotNodes = new NodeList();
        for (int i = 0; i < product.Swatches.Length; i++)
        {
            dotNodes.Add(new Span
            {
                Class = "size-3 rounded-pill border border-border-strong",
                Style = "background-color: " + product.Swatches[i] + ";",
            });
        }

        var topBadges = new NodeList();
        if (!string.IsNullOrEmpty(product.BadgeText))
        {
            topBadges.Add(new Badge
            {
                Variant = string.Equals(product.BadgeText, "Sale", StringComparison.Ordinal) ? BadgeVariant.Danger : BadgeVariant.Accent,
                Children = [new UIText(product.BadgeText)],
            });
        }
        if (!product.InStock)
        {
            topBadges.Add(new Badge
            {
                Variant = BadgeVariant.Default,
                Children = [new UIText("Sold out")],
            });
        }

        return new Div
        {
            Class = "arc-screen-tile flex flex-col overflow-hidden rounded-panel border border-border bg-surface-raised hover:border-border-strong hover:shadow-resting",
            Children =
            [
                new Div
                {
                    Class = "relative flex h-36 items-center justify-center border-b border-border-subtle p-4",
                    Style = "background: linear-gradient(135deg, " + primarySwatch + "2E, " + primarySwatch + "10);",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex size-16 items-center justify-center rounded-panel border border-border shadow-resting",
                            Style = "background-color: " + primarySwatch + ";",
                            Children = [BlockParts.Glyph(ArcIcons.Package, "size-7 text-white")],
                        },
                        new Div
                        {
                            Class = "absolute left-2.5 top-2.5 flex items-center gap-1.5",
                            Children = topBadges,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-1 flex-col gap-2 p-3.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 text-[11px] text-muted",
                            Children =
                            [
                                new UIText(product.Category),
                                new Span
                                {
                                    Class = "inline-flex items-center gap-1 font-medium text-foreground tabular-nums",
                                    Children =
                                    [
                                        BlockParts.Glyph(ArcIcons.Star, "size-3 text-warning"),
                                        new UIText(product.Rating.ToString("0.0", CultureInfo.InvariantCulture) + " (" + product.Reviews.ToString(CultureInfo.InvariantCulture) + ")"),
                                    ],
                                },
                            ],
                        },
                        new Div { Class = "text-sm font-semibold text-foreground leading-snug", Children = [new UIText(product.Name)] },
                        new Div { Class = "flex items-center gap-1.5", Children = dotNodes },
                        new Div
                        {
                            Class = "mt-auto flex items-center justify-between gap-2 pt-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-baseline gap-1.5",
                                    Children =
                                    [
                                        new Span { Class = "text-sm font-semibold text-foreground tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(product.Price))] },
                                        product.CompareAtPrice.HasValue
                                            ? new Span { Class = "text-xs text-muted line-through tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(product.CompareAtPrice.Value))] }
                                            : new Span(),
                                    ],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    Disabled = !product.InStock,
                                    OnClick = _ => QuickAdd(product),
                                    Children =
                                    [
                                        BlockParts.Glyph(ArcIcons.Plus, "size-3"),
                                        new UIText("Quick Add"),
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private void QuickAdd(CatalogListingProduct product)
    {
        _cartItems.Value = _cartItems.Peek() + 1;
        _cartSubtotal.Value = _cartSubtotal.Peek() + product.Price;
        _announcement.Value = "Added " + product.Name + " to cart";
    }

    private void ResetFilters()
    {
        _search.Value = "";
        _category.Value = "All";
        _maxPrice.Value = 60.0;
        _inStockOnly.Value = false;
        _sort.Value = "featured";
        _announcement.Value = "Reset catalog filters";
    }
}
