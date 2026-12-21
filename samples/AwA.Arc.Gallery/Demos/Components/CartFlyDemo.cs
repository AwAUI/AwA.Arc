using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class CartFlyDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("cart-fly", BuildSpec);

    public static ComponentPageSpec BuildSpec() => new(
        [
            new(
                "Shop grid",
                "Click Add to cart on any product. A cropped copy lifts off the card, arcs into the header bag from above, squashes the bag with additive catch impulses, and rolls the badge counter on arrival. Click Bag to inspect or clear items.",
                _ => new CartFlyShopShowcase(),
                """
                <CartFly Count={cartCount} CountChanged={c => cartCount = c}>
                  <header>
                    <CartFlyCart LabelText="Bag" OnClick={ToggleBag} />
                  </header>
                  <div data-cart-fly-item="true">
                    <div data-cart-fly-source="true">...</div>
                    <CartFlyButton Name="Linen throw" />
                  </div>
                </CartFly>
                """,
                IsHero: true),
            new(
                "Dense grid & rapid catch",
                "Quiet Secondary buttons in a dense row feeding an icon-only bag (role=\"img\"). Click rapidly to see consecutive catch impulses stack without restarting, and cross 9 → 10 to see the badge grow a tens column on the morph spring.",
                _ => new CartFlyRapidShowcase(),
                """
                new CartFly
                {
                    DefaultCount = 8,
                    Children =
                    [
                        new CartFlyCart(),
                        new CartFlyButton { Name = "Espresso cup", Variant = CartFlyButtonVariant.Secondary },
                    ],
                };
                """),
            new(
                "Reduced motion",
                "With reduced motion nothing flies: the count updates at once, the badge fades, the bag stays still, and the button confirms with a plain fade.",
                _ => new CartFlyReducedMotionShowcase(),
                """
                new CartFly
                {
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    Children = [ ... ],
                };
                """),
        ],
        [
            new("Count / DefaultCount", "int? / int", "null / 0", "Controlled or uncontrolled total item count on CartFly."),
            new("CountChanged", "Action<int>?", "null", "Called immediately on press before the flying copy lands."),
            new("OnAdd", "Action<CartFlyAddOptions>?", "null", "Called once per add with name, image, source element, and quantity."),
            new("Announce / CountLabel", "Func<string?, int, string>? / Func<int, string>?", "Built-in", "Customizes the polite live-region announcement and spoken count."),
            new("CartFlyCart.Label / Icon / OnClick", "Node? / SvgDocument? / Action<PointerEvent>?", "ShoppingBag", "Renders as a button when OnClick is set, or role=\"img\" otherwise."),
            new("CartFlyButton.Name / SourceRef", "string? / Ref<Element>?", "null", "Auto-discovers [data-cart-fly-source] inside closest [data-cart-fly-item]."),
            new("CartFlyButton.Label / AddedLabel / ConfirmForMs", "string / string / int", "\"Add to cart\" / \"Added\" / 1600", "Fixed-width confirmation face with self-drawing check; re-press resets timer."),
            new("CartFlyButton.Variant", "CartFlyButtonVariant", "Primary", "Filled Primary button or quiet bordered Secondary button."),
        ]);
}

internal enum CartFlyProductArt
{
    LinenThrow,
    StonewareCarafe,
    OakDeskLamp,
    MerinoCushion,
}

internal sealed record CartFlyProduct(
    string Id,
    string Name,
    string Subtitle,
    string Price,
    CartFlyProductArt Art,
    CartFlyButtonVariant Variant);

/// <summary>Hero interactive shop showcase with sticky-style header bag, procedural product cards, and bag popover.</summary>
internal sealed partial class CartFlyShopShowcase : Component
{
    private static readonly CartFlyProduct[] s_products =
    [
        new("linen-throw", "Linen throw", "Washed Belgian flax", "$118", CartFlyProductArt.LinenThrow, CartFlyButtonVariant.Primary),
        new("stoneware-carafe", "Stoneware carafe", "Matte celadon glaze", "$64", CartFlyProductArt.StonewareCarafe, CartFlyButtonVariant.Primary),
        new("oak-desk-lamp", "Oak desk lamp", "Turned ash & brass", "$185", CartFlyProductArt.OakDeskLamp, CartFlyButtonVariant.Primary),
        new("merino-cushion", "Merino cushion", "Loom-woven wool", "$78", CartFlyProductArt.MerinoCushion, CartFlyButtonVariant.Secondary),
    ];

    private readonly State<int> _count = new(0);
    private readonly State<bool> _bagOpen = new(false);
    private readonly State<int> _bagVersion = new(0);
    private readonly Dictionary<string, int> _lines = new(StringComparer.Ordinal);

    protected override Node Build()
    {
        int totalCount = _count.Value;
        bool bagOpen = _bagOpen.Value;
        _ = _bagVersion.Value;

        var header = new Div
        {
            Class = "flex items-center justify-between rounded-panel border border-border bg-surface px-4 py-3 shadow-resting",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5",
                    Children =
                    [
                        new Span
                        {
                            Class = "inline-flex size-7 items-center justify-center rounded-control bg-foreground text-xs font-semibold text-background",
                            Children = [new UIText("A")],
                        },
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new Span("Atelier Home") { Class = "text-sm font-semibold leading-tight text-foreground" },
                                new Span("Objects for calm rooms") { Class = "text-xs leading-tight text-muted" },
                            ],
                        },
                    ],
                },
                new CartFlyCart
                {
                    LabelText = "Bag",
                    OnClick = _ => _bagOpen.Value = !_bagOpen.Peek(),
                },
            ],
        };

        var rootChildren = new NodeList { header };

        if (bagOpen)
        {
            var lineNodes = new NodeList();
            if (totalCount <= 0 || _lines.Count == 0)
            {
                lineNodes.Add(new Span("Your bag is empty. Add any object below to watch it fly in.")
                {
                    Class = "text-xs text-muted",
                });
            }
            else
            {
                for (int i = 0; i < s_products.Length; i++)
                {
                    var p = s_products[i];
                    if (_lines.TryGetValue(p.Id, out int qty) && qty > 0)
                    {
                        lineNodes.Add(new Div
                        {
                            Class = "flex items-center justify-between text-xs",
                            Children =
                            [
                                new Span($"{p.Name} × {qty}") { Class = "font-medium text-foreground" },
                                new Span(p.Price) { Class = "tabular-nums text-secondary" },
                            ],
                        });
                    }
                }
            }

            var clearBtn = new UIButton("Clear bag")
            {
                Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                OnClick = _ =>
                {
                    _lines.Clear();
                    _count.Value = 0;
                    _bagVersion.Value = _bagVersion.Peek() + 1;
                },
            };
            clearBtn.Attributes["type"] = "button";

            var closeBtn = new UIButton("Done")
            {
                Class = "inline-flex h-7 items-center rounded-control bg-foreground px-2.5 text-xs font-medium text-background hover:opacity-90 cursor-pointer outline-none",
                OnClick = _ => _bagOpen.Value = false,
            };
            closeBtn.Attributes["type"] = "button";

            rootChildren.Add(new Div
            {
                Class = "flex flex-col gap-2.5 rounded-panel border border-border bg-surface-raised p-4 shadow-raised",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between",
                        Children =
                        [
                            new Span(FormattableString.Invariant($"Bag summary ({totalCount})"))
                            {
                                Class = "text-xs font-semibold uppercase tracking-wide text-secondary",
                            },
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children = [clearBtn, closeBtn],
                            },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-1.5", Children = lineNodes },
                ],
            });
        }

        var cards = new NodeList(s_products.Length);
        for (int i = 0; i < s_products.Length; i++)
        {
            var product = s_products[i];
            cards.Add(BuildProductCard(product));
        }

        rootChildren.Add(new Div
        {
            Class = "grid grid-cols-2 gap-4",
            Children = cards,
        });

        return new CartFly
        {
            Count = totalCount,
            CountChanged = next => _count.Value = next,
            Class = "flex w-full max-w-[680px] flex-col gap-4",
            Children = rootChildren,
        };
    }

    private Node BuildProductCard(CartFlyProduct product)
    {
        var visual = new CartFlyProductVisual { Art = product.Art };
        var sourceWrap = new Div
        {
            Class = "relative aspect-[4/3] w-full overflow-hidden rounded-[14px] border border-border-subtle bg-surface-muted",
            Children = [visual],
        };
        sourceWrap.Attributes["data-cart-fly-source"] = "true";

        var card = new Div
        {
            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface p-3 shadow-resting",
            Children =
            [
                sourceWrap,
                new Div
                {
                    Class = "flex items-baseline justify-between gap-2 px-0.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new Span(product.Name) { Class = "text-sm font-medium text-foreground" },
                                new Span(product.Subtitle) { Class = "text-xs text-muted" },
                            ],
                        },
                        new Span(product.Price) { Class = "text-sm font-semibold tabular-nums text-foreground" },
                    ],
                },
                new CartFlyButton
                {
                    Name = product.Name,
                    Variant = product.Variant,
                    Class = "w-full",
                    OnAdd = () =>
                    {
                        _lines.TryGetValue(product.Id, out int cur);
                        _lines[product.Id] = cur + 1;
                        _bagVersion.Value = _bagVersion.Peek() + 1;
                    },
                },
            ],
        };
        card.Attributes["data-cart-fly-item"] = "true";
        return card;
    }
}

/// <summary>Secondary dense grid & rapid multi-click catch showcase starting near 9 → 10 digit growth.</summary>
internal sealed partial class CartFlyRapidShowcase : Component
{
    private readonly State<int> _count = new(8);

    protected override Node Build()
    {
        int realCount = _count.Value;

        var items = new (string Name, string Price, int Qty, CartFlyProductArt Art)[]
        {
            ("Stoneware carafe", "$64", 1, CartFlyProductArt.StonewareCarafe),
            ("Linen throw", "$118", 1, CartFlyProductArt.LinenThrow),
            ("Merino duo (×2)", "$148", 2, CartFlyProductArt.MerinoCushion),
        };

        var rows = new NodeList(items.Length);
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            var thumb = new Div
            {
                Class = "size-12 shrink-0 overflow-hidden rounded-[12px] border border-border-subtle bg-surface-muted",
                Children = [new CartFlyProductVisual { Art = item.Art }],
            };
            thumb.Attributes["data-cart-fly-source"] = "true";

            var row = new Div
            {
                Class = "flex items-center justify-between gap-3 rounded-control border border-border bg-surface p-2.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3",
                        Children =
                        [
                            thumb,
                            new Div
                            {
                                Class = "flex flex-col",
                                Children =
                                [
                                    new Span(item.Name) { Class = "text-sm font-medium text-foreground" },
                                    new Span(item.Price) { Class = "text-xs tabular-nums text-muted" },
                                ],
                            },
                        ],
                    },
                    new CartFlyButton
                    {
                        Name = item.Name,
                        Quantity = item.Qty,
                        Variant = CartFlyButtonVariant.Secondary,
                        Label = item.Qty > 1 ? $"Add {item.Qty}" : "Add to cart",
                    },
                ],
            };
            row.Attributes["data-cart-fly-item"] = "true";
            rows.Add(row);
        }

        var resetBtn = new UIButton("Reset to 8")
        {
            Class = "inline-flex h-8 items-center rounded-control border border-border bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
            OnClick = _ => _count.Value = 8,
        };
        resetBtn.Attributes["type"] = "button";

        return new CartFly
        {
            Count = realCount,
            CountChanged = next => _count.Value = next,
            Class = "flex w-full max-w-[560px] flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between rounded-panel border border-border bg-surface px-4 py-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-3",
                            Children =
                            [
                                new Span(FormattableString.Invariant($"Real count: {realCount}"))
                                {
                                    Class = "text-xs font-medium tabular-nums text-secondary",
                                },
                                resetBtn,
                            ],
                        },
                        new CartFlyCart(),
                    ],
                },
                new Div { Class = "flex flex-col gap-2", Children = rows },
            ],
        };
    }
}

/// <summary>Reduced-motion comparison showcase demonstrating instant updates and plain fades.</summary>
internal sealed partial class CartFlyReducedMotionShowcase : Component
{
    protected override Node Build()
    {
        var thumb = new Div
        {
            Class = "size-14 shrink-0 overflow-hidden rounded-[12px] border border-border-subtle bg-surface-muted",
            Children = [new CartFlyProductVisual { Art = CartFlyProductArt.OakDeskLamp }],
        };
        thumb.Attributes["data-cart-fly-source"] = "true";

        var card = new Div
        {
            Class = "flex items-center justify-between gap-4 rounded-panel border border-border bg-surface p-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-3",
                    Children =
                    [
                        thumb,
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new Span("Oak desk lamp") { Class = "text-sm font-medium text-foreground" },
                                new Span("Instant badge fade, no airborne flight") { Class = "text-xs text-muted" },
                            ],
                        },
                    ],
                },
                new CartFlyButton { Name = "Oak desk lamp" },
            ],
        };
        card.Attributes["data-cart-fly-item"] = "true";

        return new CartFly
        {
            DefaultCount = 1,
            MotionLevelOverride = ArcMotionLevel.Reduced,
            Class = "flex w-full max-w-[560px] flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between rounded-panel border border-border bg-surface px-4 py-2.5",
                    Children =
                    [
                        new Span("Reduced motion mode") { Class = "text-xs font-medium text-secondary" },
                        new CartFlyCart { LabelText = "Bag" },
                    ],
                },
                card,
            ],
        };
    }
}

/// <summary>
/// Crisp procedural vector product studio illustrations rendered on <see cref="DrawingSurface"/>
/// so every card in the Gallery looks crafted in both light & dark themes and produces pixel-sharp
/// <c>CaptureSubtreeSnapshot</c> flying chips with zero external image dependencies.
/// </summary>
internal sealed partial class CartFlyProductVisual : Component
{
    private Action<DrawingSurfacePaintContext>? _drawDelegate;

    public CartFlyProductArt Art { get; set; }

    protected override Node Build()
    {
        _drawDelegate ??= Paint;
        return new DrawingSurface(_drawDelegate)
        {
            AlwaysRepaint = false,
            ClipToBounds = true,
            Class = "block size-full pointer-events-none",
        };
    }

    private void Paint(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        bool isDark = ArcThemeManager.Peek().Appearance == ArcAppearance.Dark;
        float w = rect.Width;
        float h = rect.Height;
        float cx = rect.X + w * 0.5f;
        float cy = rect.Y + h * 0.5f;
        float u = MathF.Min(w, h);

        switch (Art)
        {
            case CartFlyProductArt.LinenThrow:
            {
                Color bg = isDark ? Color.FromRgb(42, 38, 34) : Color.FromRgb(239, 233, 224);
                Color cloth1 = isDark ? Color.FromRgb(186, 171, 152) : Color.FromRgb(206, 192, 173);
                Color cloth2 = isDark ? Color.FromRgb(154, 139, 121) : Color.FromRgb(182, 166, 146);
                Color stitch = isDark ? Color.FromRgb(224, 213, 198) : Color.FromRgb(245, 240, 232);

                dc.FillRect(rect, bg);
                var foldBack = new Rect(cx - u * 0.34f, cy - u * 0.28f, u * 0.68f, u * 0.50f);
                dc.FillRoundRect(new RoundRect(foldBack, u * 0.08f), cloth2);
                var foldFront = new Rect(cx - u * 0.29f, cy - u * 0.16f, u * 0.62f, u * 0.42f);
                dc.FillRoundRect(new RoundRect(foldFront, u * 0.08f), cloth1);

                var weaveStroke = new Stroke(MathF.Max(1f, u * 0.015f), StrokeCap.Round, StrokeJoin.Round);
                for (int k = 0; k < 4; k++)
                {
                    float y = foldFront.Y + foldFront.Height * (0.22f + k * 0.2f);
                    dc.DrawLine(new Point(foldFront.X + u * 0.06f, y), new Point(foldFront.Right - u * 0.06f, y), stitch, weaveStroke);
                }
                break;
            }
            case CartFlyProductArt.StonewareCarafe:
            {
                Color bg = isDark ? Color.FromRgb(32, 41, 39) : Color.FromRgb(224, 234, 230);
                Color vessel = isDark ? Color.FromRgb(138, 168, 156) : Color.FromRgb(106, 138, 126);
                Color highlight = isDark ? Color.FromRgb(182, 208, 197) : Color.FromRgb(158, 188, 176);

                dc.FillRect(rect, bg);
                // Body
                var body = new Rect(cx - u * 0.21f, cy - u * 0.06f, u * 0.42f, u * 0.40f);
                dc.FillRoundRect(new RoundRect(body, u * 0.18f), vessel);
                // Neck
                var neck = new Rect(cx - u * 0.10f, cy - u * 0.33f, u * 0.20f, u * 0.32f);
                dc.FillRoundRect(new RoundRect(neck, u * 0.06f), vessel);
                // Lip
                var lip = new Rect(cx - u * 0.13f, cy - u * 0.35f, u * 0.26f, u * 0.06f);
                dc.FillRoundRect(new RoundRect(lip, u * 0.03f), highlight);
                // Glaze sheen
                var sheen = new Rect(cx - u * 0.13f, cy + u * 0.02f, u * 0.06f, u * 0.22f);
                dc.FillRoundRect(new RoundRect(sheen, u * 0.03f), highlight);
                break;
            }
            case CartFlyProductArt.OakDeskLamp:
            {
                Color bg = isDark ? Color.FromRgb(40, 36, 31) : Color.FromRgb(242, 236, 224);
                Color glow = isDark ? new Color(1f, 0.85f, 0.55f, 0.20f) : new Color(0.96f, 0.78f, 0.38f, 0.28f);
                Color oak = isDark ? Color.FromRgb(184, 146, 102) : Color.FromRgb(166, 124, 78);
                Color shade = isDark ? Color.FromRgb(218, 182, 122) : Color.FromRgb(64, 58, 52);

                dc.FillRect(rect, bg);
                // Warm glow pool
                var pool = new PathBuilder();
                pool.AddCircle(new Point(cx + u * 0.04f, cy + u * 0.08f), u * 0.30f);
                dc.FillPath(pool.ToPath(), glow);
                // Base
                var baseRect = new Rect(cx - u * 0.24f, cy + u * 0.26f, u * 0.48f, u * 0.08f);
                dc.FillRoundRect(new RoundRect(baseRect, u * 0.04f), oak);
                // Stem
                var stem = new Rect(cx - u * 0.035f, cy - u * 0.16f, u * 0.07f, u * 0.44f);
                dc.FillRoundRect(new RoundRect(stem, u * 0.03f), oak);
                // Shade dome
                var dome = new Rect(cx - u * 0.22f, cy - u * 0.33f, u * 0.44f, u * 0.24f);
                dc.FillRoundRect(new RoundRect(dome, u * 0.12f), shade);
                break;
            }
            default: // MerinoCushion
            {
                Color bg = isDark ? Color.FromRgb(46, 34, 32) : Color.FromRgb(242, 228, 222);
                Color wool = isDark ? Color.FromRgb(192, 114, 92) : Color.FromRgb(184, 98, 76);
                Color tuft = isDark ? Color.FromRgb(222, 162, 144) : Color.FromRgb(224, 174, 158);

                dc.FillRect(rect, bg);
                var pillow = new Rect(cx - u * 0.32f, cy - u * 0.28f, u * 0.64f, u * 0.56f);
                dc.FillRoundRect(new RoundRect(pillow, u * 0.16f), wool);
                // Subtle center button tuft & cross-stitch
                var centerDot = new PathBuilder();
                centerDot.AddCircle(new Point(cx, cy), u * 0.045f);
                dc.FillPath(centerDot.ToPath(), tuft);
                var seamStroke = new Stroke(MathF.Max(1f, u * 0.014f), StrokeCap.Round, StrokeJoin.Round);
                dc.DrawLine(new Point(cx - u * 0.16f, cy), new Point(cx + u * 0.16f, cy), tuft, seamStroke);
                dc.DrawLine(new Point(cx, cy - u * 0.14f), new Point(cx, cy + u * 0.14f), tuft, seamStroke);
                break;
            }
        }
    }
}
