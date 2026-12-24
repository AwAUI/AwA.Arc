using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Payment step state of <see cref="CheckoutSummary"/>.</summary>
public enum CheckoutPayState
{
    Ready,
    Processing,
    Paid,
}

/// <summary>
/// Order summary with promo code input (<c>SAVE20</c> / <c>ARC10</c>) creating a removable discount chip,
/// animated discount &amp; tax breakdown, and a Pay button stepping through Processing → Paid.
/// </summary>
public sealed partial class CheckoutSummary : Component
{
    private readonly State<string> _promoInput = new("");
    private readonly State<string?> _appliedPromo = new((string?)null);
    private readonly State<string?> _promoError = new((string?)null);
    private readonly State<CheckoutPayState> _payState = new(CheckoutPayState.Ready);
    private readonly State<string> _announcement = new("");
    private IDisposable? _payTimer;

    public double BaseSubtotal { get; set; } = 240.0;
    public double TaxRate { get; set; } = 0.085;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _payTimer?.Dispose();
        _payTimer = null;
    }

    protected override Node Build()
    {
        string? applied = _appliedPromo.Value;
        string? promoErr = _promoError.Value;
        var payState = _payState.Value;

        double discountRate = applied switch
        {
            "SAVE20" => 0.20,
            "ARC10" => 0.10,
            _ => 0.0,
        };

        double discount = BaseSubtotal * discountRate;
        double taxable = Math.Max(0, BaseSubtotal - discount);
        double tax = taxable * TaxRate;
        double total = taxable + tax;

        double seatPortion = Math.Round(BaseSubtotal * 0.75, 2);
        double addonPortion = Math.Round(BaseSubtotal - seatPortion, 2);
        var items = new Div
        {
            Class = "flex flex-col gap-2.5 pb-4 border-b border-border-subtle text-xs",
            Children =
            [
                LineItem("AwA.Arc Pro Annual Seat × 2", BlockParts.FormatCurrency(seatPortion, "$", 2)),
                LineItem("GradientMesh Studio Add-on", BlockParts.FormatCurrency(addonPortion, "$", 2)),
            ],
        };

        // Promo input / active chip
        var promoSection = new NodeList
        {
            new Div
            {
                Class = "flex items-center gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex-1 min-w-0",
                        Children =
                        [
                            new Input
                            {
                                Value = _promoInput.Value,
                                ValueChanged = v => { _promoInput.Value = v; _promoError.Value = null; },
                                OnSubmit = _ => { if (_payState.Peek() == CheckoutPayState.Ready) ApplyPromo(); },
                                Placeholder = "Try SAVE20 or ARC10",
                                Size = ControlSize.Small,
                                Disabled = payState != CheckoutPayState.Ready,
                            },
                        ],
                    },
                    new Button
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        Disabled = payState != CheckoutPayState.Ready,
                        OnClick = _ => ApplyPromo(),
                        Children = [new UIText("Apply")],
                    },
                ],
            },
        };

        if (!string.IsNullOrEmpty(applied))
        {
            bool locked = payState != CheckoutPayState.Ready;
            var removeBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex items-center text-success",
                    locked ? "opacity-40 cursor-not-allowed" : "hover:opacity-75 cursor-pointer"),
                Disabled = locked,
                OnClick = _ =>
                {
                    if (_payState.Peek() != CheckoutPayState.Ready) return;
                    _appliedPromo.Value = null;
                    _announcement.Value = "Removed promo code " + applied;
                },
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
            };
            removeBtn.Attributes["type"] = "button";
            removeBtn.Attributes["aria-label"] = "Remove promo code " + applied;

            promoSection.Add(new Div
            {
                Class = "flex items-center justify-between rounded-control border border-success/40 bg-success-subtle px-3 py-1.5 text-xs text-success font-medium",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex items-center gap-1.5",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Tag, "size-3.5"),
                            new UIText(applied + " applied (" + ((int)Math.Round(discountRate * 100)).ToString(CultureInfo.InvariantCulture) + "% off)"),
                        ],
                    },
                    removeBtn,
                ],
            });
        }

        if (!string.IsNullOrEmpty(promoErr))
        {
            promoSection.Add(new Div { Class = "text-xs text-danger", Children = [new UIText(promoErr)] });
        }

        // Breakdown
        var totalsChildren = new NodeList
        {
            LineItem("Subtotal", BlockParts.FormatCurrency(BaseSubtotal, "$", 2)),
        };
        if (discount > 0)
        {
            totalsChildren.Add(new Div
            {
                Class = "flex items-center justify-between text-xs text-success font-medium",
                Children =
                [
                    new Span { Children = [new UIText("Promo discount (" + applied + ")")] },
                    new Span { Class = "tabular-nums", Children = [new UIText("-" + BlockParts.FormatCurrency(discount, "$", 2))] },
                ],
            });
        }
        string taxPct = (TaxRate * 100.0).ToString("0.##", CultureInfo.InvariantCulture);
        totalsChildren.Add(LineItem("Estimated tax (" + taxPct + "%)", BlockParts.FormatCurrency(tax, "$", 2)));
        totalsChildren.Add(new Div
        {
            Class = "flex items-center justify-between pt-3 mt-1 border-t border-border-subtle text-base font-semibold text-foreground",
            Children =
            [
                new Span { Children = [new UIText("Total due")] },
                new AnimatedCounter { Value = total, Prefix = "$", Format = "N2", Class = "tabular-nums" },
            ],
        });

        Node payButton;
        if (payState == CheckoutPayState.Paid)
        {
            payButton = new Div
            {
                Class = "rounded-control border border-success/40 bg-success-subtle px-4 py-3 flex items-center justify-between gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 text-xs text-success font-semibold",
                        Children = [BlockParts.Glyph(ArcIcons.CircleCheck, "size-4"), new UIText("Payment confirmed · " + BlockParts.FormatCurrency(total, "$", 2))],
                    },
                    new Button
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _payState.Value = CheckoutPayState.Ready,
                        Children = [new UIText("Reset")],
                    },
                ],
            };
        }
        else
        {
            payButton = new Button
            {
                Variant = ButtonVariant.Primary,
                IsLoading = payState == CheckoutPayState.Processing,
                Disabled = payState == CheckoutPayState.Processing,
                Class = "w-full justify-center",
                OnClick = _ => StartPayment(total),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Lock, "size-4"),
                    new UIText(payState == CheckoutPayState.Processing
                        ? "Processing payment..."
                        : "Pay " + BlockParts.FormatCurrency(total, "$", 2)),
                ],
            };
        }

        return BlockParts.Shell(
            "arc-block-checkout-summary",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Order summary", "Promo codes SAVE20 (20%) and ARC10 (10%) supported", new Badge { Variant = BadgeVariant.Outline, Children = [new UIText("Encrypted")] }, ArcIcons.CreditCard),
                new Div
                {
                    Class = "p-5 flex flex-col gap-4 max-w-lg",
                    Children =
                    [
                        items,
                        new Div { Class = "flex flex-col gap-2", Children = promoSection },
                        new Div { Class = "flex flex-col gap-2", Children = totalsChildren },
                        payButton,
                        new BlockAnnouncer { Message = _announcement.Value },
                    ],
                },
            ]);
    }

    private void ApplyPromo()
    {
        string code = _promoInput.Peek().Trim().ToUpperInvariant();
        if (code is "SAVE20" or "ARC10")
        {
            _appliedPromo.Value = code;
            _promoInput.Value = "";
            _promoError.Value = null;
            _announcement.Value = "Applied promo code " + code;
        }
        else
        {
            _promoError.Value = "Unrecognized code. Try SAVE20 or ARC10.";
        }
    }

    private void StartPayment(double total)
    {
        _payState.Value = CheckoutPayState.Processing;
        _announcement.Value = "Processing payment of " + BlockParts.FormatCurrency(total, "$", 2);
        _payTimer?.Dispose();
        if (Root?.Clock is { } clock)
        {
            _payTimer = clock.Schedule(TimeSpan.FromMilliseconds(900), () =>
            {
                _payTimer = null;
                if (!IsMounted) return;
                _payState.Value = CheckoutPayState.Paid;
                _announcement.Value = "Payment complete.";
            });
        }
        else
        {
            _payState.Value = CheckoutPayState.Paid;
        }
    }

    private static Div LineItem(string label, string amount) => new()
    {
        Class = "flex items-center justify-between gap-2 text-xs text-secondary",
        Children =
        [
            new Span { Children = [new UIText(label)] },
            new Span { Class = "font-medium text-foreground tabular-nums", Children = [new UIText(amount)] },
        ],
    };
}
