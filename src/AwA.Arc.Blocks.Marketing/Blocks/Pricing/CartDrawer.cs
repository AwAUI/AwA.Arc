using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>A catalog product item for <see cref="CartDrawer"/>.</summary>
public sealed record CartCatalogItem(string Id, string Name, string Category, double Price, string BadgeText);

/// <summary>
/// Product catalog grid with Add to cart buttons, rolling cart badge counter,
/// openable cart panel with quantity steppers, free-shipping progress bar, subtotal, and checkout state.
/// </summary>
public sealed partial class CartDrawer : Component
{
    private static readonly CartCatalogItem[] DefaultCatalog =
    [
        new("p1", "Arc Mechanical Keycap Set", "Hardware", 68, "Bestseller"),
        new("p2", "Studio Desk Mat (Charcoal)", "Workspace", 42, "In stock"),
        new("p3", "CNC Aluminum Rotary Dial", "Hardware", 125, "Limited"),
        new("p4", "Typography Specimen Book", "Print", 34, "New"),
    ];

    private readonly State<Dictionary<string, int>> _cart = new(() => new Dictionary<string, int>(StringComparer.Ordinal) { ["p1"] = 1 });
    private readonly State<bool> _drawerOpen = new(true);
    private readonly State<bool> _checkedOut = new(false);
    private readonly State<string> _announcement = new("");

    public double FreeShippingThreshold { get; set; } = 150.0;
    public IReadOnlyList<CartCatalogItem>? Catalog { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var catalog = Catalog is { Count: > 0 } ? Catalog : DefaultCatalog;
        var cart = _cart.Value;
        bool open = _drawerOpen.Value;
        bool checkedOut = _checkedOut.Value;

        int totalItems = 0;
        double subtotal = 0;
        for (int i = 0; i < catalog.Count; i++)
        {
            if (cart.TryGetValue(catalog[i].Id, out int qty) && qty > 0)
            {
                totalItems += qty;
                subtotal += qty * catalog[i].Price;
            }
        }

        double shippingRemaining = Math.Max(0, FreeShippingThreshold - subtotal);
        double shippingPct = FreeShippingThreshold > 0 ? Math.Clamp(subtotal / FreeShippingThreshold, 0, 1) : 1;

        var cartToggle = new Button
        {
            Variant = open ? ButtonVariant.Primary : ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => _drawerOpen.Value = !_drawerOpen.Peek(),
            Children =
            [
                BlockParts.Glyph(ArcIcons.Package, "size-3.5"),
                new UIText(open ? "Hide cart" : "Open cart"),
                new Badge { Variant = BadgeVariant.Accent, Children = [new UIText(totalItems.ToString(CultureInfo.InvariantCulture))] },
            ],
        };

        // Product catalog grid
        var productCards = new NodeList();
        for (int i = 0; i < catalog.Count; i++)
        {
            var prod = catalog[i];
            int inCart = cart.TryGetValue(prod.Id, out int q) ? q : 0;
            string capturedId = prod.Id;
            string capturedName = prod.Name;
            productCards.Add(new Div
            {
                Class = "arc-mkt-card rounded-panel border border-border bg-surface-raised p-4 flex flex-col justify-between gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2",
                                Children =
                                [
                                    new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(prod.Category)] },
                                    new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(prod.BadgeText)] },
                                ],
                            },
                            new Div { Class = "text-sm font-semibold text-foreground mt-1", Children = [new UIText(prod.Name)] },
                            new Div { Class = "text-base font-semibold text-foreground tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(prod.Price))] },
                        ],
                    },
                    new Button
                    {
                        Variant = inCart > 0 ? ButtonVariant.Secondary : ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        Class = "w-full justify-center",
                        OnClick = _ => UpdateQty(capturedId, 1, capturedName),
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Plus, "size-3.5"),
                            new UIText(inCart > 0 ? "Add another (" + inCart.ToString(CultureInfo.InvariantCulture) + ")" : "Add to cart"),
                        ],
                    },
                ],
            });
        }

        // Cart drawer panel
        var drawerRows = new NodeList();
        for (int i = 0; i < catalog.Count; i++)
        {
            var prod = catalog[i];
            if (!cart.TryGetValue(prod.Id, out int qty) || qty <= 0) continue;
            string capturedId = prod.Id;
            string capturedName = prod.Name;

            drawerRows.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 py-2.5 border-b border-border-subtle last:border-b-0 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "font-medium text-foreground truncate", Children = [new UIText(prod.Name)] },
                            new Span { Class = "text-muted tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(prod.Price * qty))] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1 shrink-0",
                        Children =
                        [
                            new Button
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => UpdateQty(capturedId, -1, capturedName),
                                Children = [BlockParts.Glyph(ArcIcons.Minus, "size-3")],
                            },
                            new Span { Class = "w-6 text-center font-semibold text-foreground tabular-nums", Children = [new UIText(qty.ToString(CultureInfo.InvariantCulture))] },
                            new Button
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => UpdateQty(capturedId, 1, capturedName),
                                Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3")],
                            },
                        ],
                    },
                ],
            });
        }

        var drawerPanel = new Div
        {
            Class = "w-full lg:w-80 shrink-0 rounded-panel border border-border bg-surface-raised p-4 flex flex-col gap-3.5 shadow-raised",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between",
                    Children =
                    [
                        new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Your cart")] },
                        new AnimatedCounter { Value = totalItems, Suffix = " items", Class = "text-xs font-medium text-secondary" },
                    ],
                },
                new Div
                {
                    Class = "rounded-control border border-border-subtle bg-surface p-3 flex flex-col gap-1.5",
                    Children =
                    [
                        new Span
                        {
                            Class = shippingRemaining <= 0 ? "text-xs font-medium text-success" : "text-xs text-secondary",
                            Children = [new UIText(shippingRemaining <= 0 ? "Free express shipping unlocked!" : "Add " + BlockParts.FormatCurrency(shippingRemaining) + " more for free shipping")],
                        },
                        BlockParts.ProgressBar(shippingPct, shippingRemaining <= 0 ? "bg-success" : "bg-accent", "h-1.5"),
                    ],
                },
                drawerRows.Count > 0
                    ? new Div { Class = "flex flex-col", Children = drawerRows }
                    : new Div { Class = "py-4 text-center text-xs text-muted", Children = [new UIText("Your cart is empty.")] },
                new Div
                {
                    Class = "pt-3 border-t border-border-subtle flex items-center justify-between text-sm font-semibold text-foreground",
                    Children =
                    [
                        new Span { Children = [new UIText("Subtotal")] },
                        new AnimatedCounter { Value = subtotal, Prefix = "$", Format = "N0", Class = "tabular-nums" },
                    ],
                },
                checkedOut
                    ? new Div
                    {
                        Class = "rounded-control border border-success/40 bg-success-subtle px-3 py-2 text-xs text-success font-medium flex items-center gap-2",
                        Children = [BlockParts.Glyph(ArcIcons.CircleCheck, "size-4 shrink-0"), new UIText("Order placed! Receipt emailed.")],
                    }
                    : new Button
                    {
                        Variant = ButtonVariant.Primary,
                        Disabled = totalItems == 0,
                        Class = "w-full justify-center",
                        OnClick = _ =>
                        {
                            _checkedOut.Value = true;
                            _announcement.Value = "Checked out " + totalItems.ToString(CultureInfo.InvariantCulture) + " items for " + BlockParts.FormatCurrency(subtotal);
                        },
                        Children = [new UIText("Checkout now")],
                    },
            ],
        };

        var layoutChildren = new NodeList
        {
            new Div { Class = "flex-1 min-w-0 grid grid-cols-1 sm:grid-cols-2 gap-4", Children = productCards },
        };
        if (open) layoutChildren.Add(drawerPanel);

        return BlockParts.Shell(
            "arc-block-cart-drawer",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Arc Studio Store", "Add products to watch the cart drawer and shipping meter respond", cartToggle, ArcIcons.Package),
                new Div { Class = "p-5 flex flex-col lg:flex-row gap-5 items-start", Children = layoutChildren },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private void UpdateQty(string id, int delta, string name)
    {
        var next = new Dictionary<string, int>(_cart.Peek(), StringComparer.Ordinal);
        int cur = next.TryGetValue(id, out int q) ? q : 0;
        int updated = Math.Max(0, cur + delta);
        if (updated == 0) next.Remove(id);
        else next[id] = updated;
        _cart.Value = next;
        _checkedOut.Value = false;
        _drawerOpen.Value = true;
        _announcement.Value = delta > 0 ? "Added " + name + " to cart." : "Updated " + name + " quantity.";
    }
}
