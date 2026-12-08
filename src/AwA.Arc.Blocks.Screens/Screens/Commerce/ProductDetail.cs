using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Color option for <see cref="ProductDetail"/>.</summary>
public sealed record ProductDetailColor(string Id, string Name, string Hex, string FinishNote);

/// <summary>Size and stock option for <see cref="ProductDetail"/>.</summary>
public sealed record ProductDetailSize(string Code, int Stock);

/// <summary>Customer review displayed inside <see cref="ProductDetail"/>.</summary>
public sealed record ProductDetailReview(string Author, int Stars, string Title, string Body, string Date);

/// <summary>
/// Full product detail screen with gallery thumbnails per color swatch, price and rating summary,
/// size picker with live stock badges, quantity stepper, Add to Cart and Save/Wishlist toggles,
/// and Details / Reviews tab switcher.
/// </summary>
public sealed partial class ProductDetail : Component
{
    private static readonly ProductDetailColor[] Colors =
    [
        new("sand", "Sand", "#C9B79C", "Natural waxed 18 oz cotton canvas"),
        new("moss", "Moss", "#5B6B48", "Forest-dyed waxed cotton canvas"),
        new("ink", "Ink", "#2F3A56", "Deep indigo waxed cotton canvas"),
    ];

    private static readonly string[] GalleryAngles =
    [
        "Front elevation",
        "Shoulder carry",
        "Interior pocket",
        "Reinforced base",
    ];

    private static readonly ProductDetailSize[] Sizes =
    [
        new("XS", 0),
        new("S", 6),
        new("M", 2),
        new("L", 9),
        new("XL", 4),
    ];

    private static readonly string[] DetailsList =
    [
        "Heavyweight 18 oz waxed cotton canvas, water-repellent finish",
        "Internal brass-zipped pocket and vegetable-tanned leather key loop",
        "Double-stitched cotton webbing handles sized for shoulder carry",
        "Self-standing gusseted base; wipe clean and re-wax annually",
    ];

    private static readonly ProductDetailReview[] Reviews =
    [
        new("Mara L.", 5, "Carries everything", "Fits a 16-inch laptop, lunch, and a knit jumper with room to spare.", "Oct 28, 2026"),
        new("Teo R.", 5, "Better with age", "The waxed canvas softened nicely after a month and holds its crease character.", "Oct 14, 2026"),
        new("Ines D.", 4, "Handles a bit long", "Lovely sturdy weave; I knot the straps occasionally when carrying by hand.", "Sep 30, 2026"),
        new("Kofi M.", 4, "Solid everyday tote", "Stands upright on the train floor without tipping over.", "Sep 2, 2026"),
    ];

    private readonly State<string> _selectedColorId = new("sand");
    private readonly State<int> _selectedImageIndex = new(0);
    private readonly State<string> _selectedSize = new("M");
    private readonly State<int> _quantity = new(1);
    private readonly State<int> _cartCount = new(0);
    private readonly State<bool> _saved = new(false);
    private readonly State<string> _activeTab = new("details");
    private readonly State<string> _announcement = new("");

    public string Brand { get; set; } = "Fernhill Supply";
    public string ProductName { get; set; } = "Field tote";
    public double Price { get; set; } = 58.0;
    public double CompareAtPrice { get; set; } = 72.0;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var color = Colors.FirstOrDefault(c => string.Equals(c.Id, _selectedColorId.Value, StringComparison.Ordinal)) ?? Colors[0];
        var size = Sizes.FirstOrDefault(s => string.Equals(s.Code, _selectedSize.Value, StringComparison.Ordinal)) ?? Sizes[2];
        int maxQty = Math.Max(1, size.Stock);
        int qty = Math.Clamp(_quantity.Value, 1, maxQty);
        int imgIdx = Math.Clamp(_selectedImageIndex.Value, 0, GalleryAngles.Length - 1);
        int discountPct = CompareAtPrice > Price ? (int)Math.Round((1.0 - Price / CompareAtPrice) * 100.0) : 0;

        var headerActions = new Div
        {
            Class = "flex items-center gap-2",
            Children =
            [
                new Badge
                {
                    Variant = _cartCount.Value > 0 ? BadgeVariant.Accent : BadgeVariant.Default,
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Package, "size-3.5"),
                        new UIText("Bag: " + _cartCount.Value.ToString(CultureInfo.InvariantCulture)),
                    ],
                },
            ],
        };

        var galleryPane = BuildGallery(color, imgIdx);
        var buyPane = BuildBuyPane(color, size, qty, discountPct);
        var detailsTabs = BuildDetailsTabs();

        var body = new Div
        {
            Class = "flex flex-col gap-6",
            Children =
            [
                new Breadcrumb
                {
                    Items =
                    [
                        new BreadcrumbItem("Shop"),
                        new BreadcrumbItem("Bags"),
                        new BreadcrumbItem(ProductName, IsCurrent: true),
                    ],
                },
                new Div
                {
                    Class = "grid grid-cols-1 lg:grid-cols-2 gap-6 items-start",
                    Children = [galleryPane, buyPane],
                },
                detailsTabs,
            ],
        };

        var shell = new ScreenShell
        {
            Title = Brand + " · " + ProductName,
            Subtitle = "Interactive product gallery, variants, stock status, and reviews",
            Icon = ArcIcons.Tag,
            Actions = headerActions,
            Children = [body],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-product-detail", "w-full", Class, Rest);
    }

    private Div BuildGallery(ProductDetailColor color, int imgIdx)
    {
        var heroVisual = new Div
        {
            Class = "flex min-h-[300px] flex-col items-center justify-center gap-4 rounded-panel border border-border p-8 text-center",
            Style = "background: linear-gradient(145deg, " + color.Hex + "33, " + color.Hex + "14);",
            Children =
            [
                new Div
                {
                    Class = "flex size-32 items-center justify-center rounded-[24px] border border-border shadow-raised",
                    Style = "background-color: " + color.Hex + ";",
                    Children = [BlockParts.Glyph(ArcIcons.Package, "size-12 text-white")],
                },
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(ProductName + " — " + color.Name)] },
                        new Span { Class = "text-xs text-secondary", Children = [new UIText(GalleryAngles[imgIdx] + " · " + color.FinishNote)] },
                    ],
                },
            ],
        };

        var thumbs = new NodeList();
        for (int i = 0; i < GalleryAngles.Length; i++)
        {
            int capturedIdx = i;
            bool active = i == imgIdx;
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-screen-tile flex flex-col items-center gap-1.5 rounded-control border p-2.5 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "border-accent bg-accent-subtle/30" : "border-border bg-surface hover:border-border-strong"),
                OnClick = _ =>
                {
                    _selectedImageIndex.Value = capturedIdx;
                    _announcement.Value = "Viewing " + GalleryAngles[capturedIdx];
                },
                Children =
                [
                    new Div
                    {
                        Class = "h-10 w-full rounded-[6px] border border-border-subtle",
                        Style = "background-color: " + color.Hex + "; opacity: " + (0.65 + i * 0.1).ToString("0.0", CultureInfo.InvariantCulture) + ";",
                    },
                    new Span { Class = "text-[11px] font-medium text-secondary truncate w-full text-center", Children = [new UIText(GalleryAngles[i])] },
                ],
            };
            btn.Attributes["type"] = "button";
            thumbs.Add(btn);
        }

        return new Div
        {
            Class = "flex flex-col gap-3",
            Children =
            [
                heroVisual,
                new Div { Class = "grid grid-cols-4 gap-2", Children = thumbs },
            ],
        };
    }

    private Div BuildBuyPane(ProductDetailColor color, ProductDetailSize size, int qty, int discountPct)
    {
        var swatchNodes = new NodeList();
        for (int i = 0; i < Colors.Length; i++)
        {
            var c = Colors[i];
            string cId = c.Id;
            bool selected = string.Equals(cId, color.Id, StringComparison.Ordinal);
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex items-center gap-2 rounded-pill border px-3 py-1.5 text-xs font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected ? "border-foreground bg-surface-raised text-foreground shadow-resting" : "border-border bg-surface text-secondary hover:border-border-strong"),
                OnClick = _ =>
                {
                    _selectedColorId.Value = cId;
                    _selectedImageIndex.Value = 0;
                    _announcement.Value = "Selected color " + c.Name;
                },
                Children =
                [
                    new Span { Class = "size-3.5 rounded-pill border border-border-strong", Style = "background-color: " + c.Hex + ";" },
                    new UIText(c.Name),
                ],
            };
            btn.Attributes["type"] = "button";
            swatchNodes.Add(btn);
        }

        var sizeNodes = new NodeList();
        for (int i = 0; i < Sizes.Length; i++)
        {
            var s = Sizes[i];
            string code = s.Code;
            bool outOfStock = s.Stock <= 0;
            bool selected = string.Equals(code, size.Code, StringComparison.Ordinal);
            var btn = new UIButton
            {
                Disabled = outOfStock,
                Class = BlockParts.Cn(
                    "flex flex-col items-center justify-center rounded-control border px-3 py-2 text-xs font-semibold cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:cursor-not-allowed",
                    selected ? "border-accent bg-accent-subtle/40 text-foreground" : "border-border bg-surface text-foreground hover:border-border-strong"),
                OnClick = _ =>
                {
                    _selectedSize.Value = code;
                    _quantity.Value = Math.Clamp(_quantity.Peek(), 1, Math.Max(1, s.Stock));
                    _announcement.Value = "Selected size " + code + " (" + s.Stock.ToString(CultureInfo.InvariantCulture) + " in stock)";
                },
                Children =
                [
                    new UIText(code),
                    new Span
                    {
                        Class = BlockParts.Cn("text-[10px] font-normal", outOfStock ? "text-danger" : s.Stock <= 3 ? "text-warning" : "text-muted"),
                        Children = [new UIText(outOfStock ? "Sold out" : s.Stock.ToString(CultureInfo.InvariantCulture) + " left")],
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            sizeNodes.Add(btn);
        }

        BadgeVariant stockBadgeVariant = size.Stock <= 0
            ? BadgeVariant.Danger
            : size.Stock <= 3
                ? BadgeVariant.Warning
                : BadgeVariant.Success;
        string stockText = size.Stock <= 0
            ? "Out of stock"
            : size.Stock <= 3
                ? "Low stock — only " + size.Stock.ToString(CultureInfo.InvariantCulture) + " remaining"
                : "In stock (" + size.Stock.ToString(CultureInfo.InvariantCulture) + " ready to ship)";

        return new Div
        {
            Class = "flex flex-col gap-5 rounded-panel border border-border bg-surface-raised p-5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText(Brand)] },
                        new Div { Class = "text-2xl font-semibold tracking-tight text-foreground", Children = [new UIText(ProductName)] },
                        new Div
                        {
                            Class = "flex items-center gap-2.5 flex-wrap",
                            Children =
                            [
                                new Rating { Value = 5, ReadOnly = true, Size = ControlSize.Small },
                                new Span { Class = "text-xs font-semibold text-foreground tabular-nums", Children = [new UIText("4.7")] },
                                new Span { Class = "text-xs text-muted", Children = [new UIText("(128 reviews)")] },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-baseline gap-2.5",
                    Children =
                    [
                        new Span { Class = "text-2xl font-semibold text-foreground tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(Price, decimals: 2))] },
                        CompareAtPrice > Price
                            ? new Span { Class = "text-sm text-muted line-through tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(CompareAtPrice, decimals: 2))] }
                            : new Span(),
                        discountPct > 0
                            ? new Badge { Variant = BadgeVariant.Success, Children = [new UIText("Save " + discountPct.ToString(CultureInfo.InvariantCulture) + "%")] }
                            : new Span(),
                    ],
                },
                new Div
                {
                    Class = "text-sm text-secondary leading-relaxed",
                    Children = [new UIText("A roomy everyday bag cut from heavy waxed canvas, with an inside zip pocket for keys and a structured base that stands on its own.")],
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold text-secondary", Children = [new UIText("Color · " + color.Name)] },
                        new Div { Class = "flex items-center gap-2 flex-wrap", Children = swatchNodes },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-secondary", Children = [new UIText("Size")] },
                                new Badge { Variant = stockBadgeVariant, ShowDot = true, Children = [new UIText(stockText)] },
                            ],
                        },
                        new Div { Class = "grid grid-cols-5 gap-2", Children = sizeNodes },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-3 flex-wrap pt-1",
                    Children =
                    [
                        new Div
                        {
                            Class = "inline-flex items-center rounded-control border border-border bg-surface",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    Disabled = qty <= 1,
                                    OnClick = _ => _quantity.Value = Math.Max(1, qty - 1),
                                    Children = [BlockParts.Glyph(ArcIcons.Minus, "size-3.5")],
                                },
                                new Span
                                {
                                    Class = "min-w-[34px] text-center text-sm font-semibold text-foreground tabular-nums",
                                    Children = [new UIText(qty.ToString(CultureInfo.InvariantCulture))],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    Disabled = qty >= size.Stock,
                                    OnClick = _ => _quantity.Value = Math.Min(Math.Max(1, size.Stock), qty + 1),
                                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5")],
                                },
                            ],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Disabled = size.Stock <= 0,
                            Class = "flex-1",
                            OnClick = _ => AddToCart(color.Name, size.Code, qty),
                            Children =
                            [
                                new UIText("Add to cart · " + BlockParts.FormatCurrency(Price * qty, decimals: 2)),
                            ],
                        },
                        new ArcButton
                        {
                            Variant = _saved.Value ? ButtonVariant.Primary : ButtonVariant.Secondary,
                            OnClick = _ => ToggleSaved(),
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Heart, "size-4"),
                                new UIText(_saved.Value ? "Saved" : "Save"),
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private Tabs BuildDetailsTabs()
    {
        var detailItems = new NodeList();
        for (int i = 0; i < DetailsList.Length; i++)
        {
            detailItems.Add(new Div
            {
                Class = "flex items-start gap-2 text-sm text-secondary",
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Check, "size-4 text-success mt-0.5"),
                    new UIText(DetailsList[i]),
                ],
            });
        }

        var reviewCards = new NodeList();
        for (int i = 0; i < Reviews.Length; i++)
        {
            var r = Reviews[i];
            reviewCards.Add(new Div
            {
                Class = "flex flex-col gap-1.5 rounded-panel border border-border-subtle bg-surface p-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(r.Title)] },
                            new Rating { Value = r.Stars, ReadOnly = true, Size = ControlSize.Small },
                        ],
                    },
                    new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(r.Body)] },
                    new Div { Class = "text-[11px] text-muted", Children = [new UIText(r.Author + " · " + r.Date)] },
                ],
            });
        }

        return new Tabs
        {
            Value = _activeTab.Value,
            ValueChanged = v => _activeTab.Value = v,
            Children =
            [
                new TabsList
                {
                    Children =
                    [
                        new TabsTrigger { Value = "details", Children = [new UIText("Product details")] },
                        new TabsTrigger { Value = "reviews", Children = [new UIText("Customer reviews (" + Reviews.Length.ToString(CultureInfo.InvariantCulture) + ")")] },
                    ],
                },
                new TabsContent
                {
                    Value = "details",
                    Class = "mt-4 rounded-panel border border-border bg-surface-raised p-5",
                    Children = [new Div { Class = "flex flex-col gap-2.5", Children = detailItems }],
                },
                new TabsContent
                {
                    Value = "reviews",
                    Class = "mt-4 grid grid-cols-1 md:grid-cols-2 gap-3",
                    Children = reviewCards,
                },
            ],
        };
    }

    private void AddToCart(string colorName, string sizeCode, int qty)
    {
        _cartCount.Value = _cartCount.Peek() + qty;
        _announcement.Value = "Added " + qty.ToString(CultureInfo.InvariantCulture) + " " + ProductName + " (" + colorName + ", " + sizeCode + ") to bag";
    }

    private void ToggleSaved()
    {
        bool next = !_saved.Peek();
        _saved.Value = next;
        _announcement.Value = next ? "Saved to wishlist" : "Removed from wishlist";
    }
}
