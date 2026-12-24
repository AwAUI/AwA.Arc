using System;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Interactive subscription checkout with plan picker, <see cref="BillingToggle"/>,
/// add-on checkboxes, customer details, live recalculating summary, and a Complete purchase
/// transition into a formatted receipt.
/// </summary>
public sealed partial class LiveCheckout : Component
{
    private sealed record CheckoutPlan(string Id, string Name, double MonthlyPrice, string Tagline);

    private static readonly CheckoutPlan[] Plans =
    [
        new("starter", "Starter", 29, "Up to 5 seats & core blocks"),
        new("pro", "Pro Studio", 79, "Unlimited projects + GradientMesh"),
        new("scale", "Scale", 199, "SSO, audit logs & SLA support"),
    ];

    private readonly State<string> _planId = new("pro");
    private readonly State<BillingPeriod> _period = new(BillingPeriod.Annual);
    private readonly State<bool> _addonSso = new(false);
    private readonly State<bool> _addonSupport = new(true);
    private readonly State<string> _company = new("Northwind Labs");
    private readonly State<string> _email = new("billing@northwind.dev");
    private readonly State<string?> _error = new((string?)null);
    private readonly State<bool> _completed = new(false);
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string planId = _planId.Value;
        var period = _period.Value;
        bool sso = _addonSso.Value;
        bool support = _addonSupport.Value;
        bool completed = _completed.Value;

        CheckoutPlan plan = Plans[1];
        for (int i = 0; i < Plans.Length; i++)
        {
            if (Plans[i].Id == planId) { plan = Plans[i]; break; }
        }

        double discount = period == BillingPeriod.Annual ? 0.8 : 1.0;
        double planMonthly = Math.Round(plan.MonthlyPrice * discount, 2);
        double addonsMonthly = (sso ? 25.0 : 0.0) + (support ? 40.0 : 0.0);
        double perMonth = planMonthly + addonsMonthly;
        double billedToday = period == BillingPeriod.Annual ? perMonth * 12.0 : perMonth;

        if (completed)
        {
            var receiptLines = new NodeList
            {
                SummaryLine(plan.Name + " (" + period + ")", BlockParts.FormatCurrency(planMonthly) + "/mo"),
            };
            if (sso) receiptLines.Add(SummaryLine("Enterprise SAML SSO", "$25/mo"));
            if (support) receiptLines.Add(SummaryLine("Priority Slack Support", "$40/mo"));

            var receipt = new Div
            {
                Class = "p-6 flex flex-col items-center",
                Children =
                [
                    new Div
                    {
                        Class = "w-full max-w-md rounded-panel border border-success/40 bg-surface-raised p-6 flex flex-col gap-4 shadow-raised",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between",
                                Children =
                                [
                                    new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("Receipt #ARC-9042")] },
                                    new Span { Class = "text-xs text-muted", Children = [new UIText("Paid just now")] },
                                ],
                            },
                            new Div { Class = "text-xl font-semibold text-foreground", Children = [new UIText("Welcome to " + plan.Name)] },
                            new Div { Class = "text-xs text-secondary", Children = [new UIText("Billed to " + _company.Value.Trim() + " (" + _email.Value.Trim() + ")")] },
                            new Div
                            {
                                Class = "border-t border-b border-border-subtle py-3 flex flex-col gap-2 text-xs",
                                Children = receiptLines,
                            },
                            new Div
                            {
                                Class = "flex items-center justify-between text-base font-semibold text-foreground",
                                Children =
                                [
                                    new Span { Children = [new UIText("Total paid")] },
                                    new Span { Class = "tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(billedToday, "$", 2))] },
                                ],
                            },
                            new Button
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                Class = "w-full justify-center",
                                OnClick = _ => _completed.Value = false,
                                Children = [new UIText("Modify subscription")],
                            },
                        ],
                    },
                ],
            };

            return BlockParts.Shell(
                "arc-block-checkout-live",
                Class,
                Rest,
                [
                    BlockParts.HeaderBar("Live checkout", "Subscription receipt generated", null, ArcIcons.CircleCheck),
                    receipt,
                    new BlockAnnouncer { Message = _announcement.Value },
                ]);
        }

        // Plan selector cards (native buttons so plans are keyboard-reachable).
        var planCards = new NodeList();
        for (int i = 0; i < Plans.Length; i++)
        {
            var p = Plans[i];
            bool active = p.Id == plan.Id;
            string capturedId = p.Id;
            double priceShown = Math.Round(p.MonthlyPrice * discount);
            var cardBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-mkt-card w-full text-left rounded-panel border p-3.5 flex items-center justify-between gap-3 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "border-accent bg-accent-subtle/30" : "border-border bg-surface hover:border-border-strong"),
                OnClick = _ => _planId.Value = capturedId,
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(p.Name)] },
                            new Span { Class = "text-xs text-muted", Children = [new UIText(p.Tagline)] },
                        ],
                    },
                    new Span { Class = "text-sm font-semibold text-foreground tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(priceShown) + "/mo")] },
                ],
            };
            cardBtn.Attributes["type"] = "button";
            cardBtn.Attributes["aria-pressed"] = active ? "true" : "false";
            planCards.Add(cardBtn);
        }

        var leftCol = new Div
        {
            Class = "flex flex-col gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold uppercase tracking-wider text-secondary", Children = [new UIText("1. Choose plan")] },
                        new BillingToggle
                        {
                            Period = period,
                            PeriodChanged = p => _period.Value = p,
                            SavingsBadge = "Save 20%",
                        },
                    ],
                },
                new Div { Class = "flex flex-col gap-2", Children = planCards },
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface-raised p-4 flex flex-col gap-2.5",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold uppercase tracking-wider text-secondary", Children = [new UIText("2. Optional add-ons")] },
                        new Checkbox { Checked = sso, Label = "Enterprise SAML SSO (+$25/mo)", CheckedChanged = v => _addonSso.Value = v },
                        new Checkbox { Checked = support, Label = "Priority Slack Support (+$40/mo)", CheckedChanged = v => _addonSupport.Value = v },
                    ],
                },
                new Div
                {
                    Class = "grid grid-cols-1 sm:grid-cols-2 gap-3",
                    Children =
                    [
                        new Input
                        {
                            Value = _company.Value,
                            ValueChanged = v => { _company.Value = v; _error.Value = null; },
                            OnSubmit = _ => TryComplete(billedToday),
                            Invalid = !string.IsNullOrEmpty(_error.Value) && string.IsNullOrWhiteSpace(_company.Value),
                            Placeholder = "Company name",
                            Size = ControlSize.Small,
                        },
                        new Input
                        {
                            Value = _email.Value,
                            ValueChanged = v => { _email.Value = v; _error.Value = null; },
                            OnSubmit = _ => TryComplete(billedToday),
                            Invalid = !string.IsNullOrEmpty(_error.Value) && !IsValidEmail(_email.Value),
                            Placeholder = "Billing email",
                            Size = ControlSize.Small,
                        },
                    ],
                },
            ],
        };

        var summaryLines = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between",
                Children =
                [
                    new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Live summary")] },
                    new Badge { Variant = BadgeVariant.Accent, Children = [new UIText(period.ToString())] },
                ],
            },
            SummaryLine(plan.Name + " plan", BlockParts.FormatCurrency(planMonthly, "$", 2) + "/mo"),
        };
        if (sso) summaryLines.Add(SummaryLine("SAML SSO add-on", "$25.00/mo"));
        if (support) summaryLines.Add(SummaryLine("Priority support", "$40.00/mo"));
        summaryLines.Add(new Div
        {
            Class = "pt-3 border-t border-border-subtle flex items-baseline justify-between",
            Children =
            [
                new Span { Class = "text-xs text-secondary", Children = [new UIText(period == BillingPeriod.Annual ? "Billed annually today" : "Billed monthly today")] },
                new AnimatedCounter { Value = billedToday, Prefix = "$", Format = "N2", Class = "text-2xl font-semibold text-foreground tabular-nums" },
            ],
        });

        var actionNodes = new NodeList();
        if (!string.IsNullOrEmpty(_error.Value))
        {
            actionNodes.Add(new Div
            {
                Class = "rounded-control border border-danger/40 bg-danger-subtle px-3 py-2 text-xs text-danger",
                Children = [new UIText(_error.Value)],
            });
        }
        actionNodes.Add(new Button
        {
            Variant = ButtonVariant.Primary,
            Class = "w-full justify-center",
            OnClick = _ => TryComplete(billedToday),
            Children = [BlockParts.Glyph(ArcIcons.Lock, "size-4"), new UIText("Complete purchase")],
        });

        var summaryCol = new Div
        {
            Class = "rounded-panel border border-border bg-surface-raised p-5 flex flex-col justify-between gap-4 shadow-resting",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-3",
                    Children = summaryLines,
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children = actionNodes,
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-checkout-live",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Live subscription checkout", "Change plans, billing period, or add-ons to recalculate in real time", null, ArcIcons.CreditCard),
                new Div { Class = "p-5 grid grid-cols-1 lg:grid-cols-12 gap-6", Children = [new Div { Class = "lg:col-span-7", Children = [leftCol] }, new Div { Class = "lg:col-span-5", Children = [summaryCol] }] },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private void TryComplete(double billedToday)
    {
        if (string.IsNullOrWhiteSpace(_company.Value))
        {
            const string msg = "Enter a company name before completing purchase.";
            _error.Value = msg;
            _announcement.Value = msg;
            return;
        }

        if (!IsValidEmail(_email.Value))
        {
            const string msg = "Enter a valid billing email address before completing purchase.";
            _error.Value = msg;
            _announcement.Value = msg;
            return;
        }

        _error.Value = null;
        _completed.Value = true;
        _announcement.Value = "Completed subscription purchase for " + BlockParts.FormatCurrency(billedToday, "$", 2);
    }

    private static bool IsValidEmail(string? raw)
    {
        string email = (raw ?? "").Trim();
        int at = email.IndexOf('@', StringComparison.Ordinal);
        if (at <= 0 || at >= email.Length - 1 || email.Contains(' ', StringComparison.Ordinal)) return false;
        int dot = email.IndexOf('.', at + 1);
        return dot > at + 1 && dot < email.Length - 1;
    }

    private static Div SummaryLine(string label, string value) => new()
    {
        Class = "flex items-center justify-between text-xs text-secondary",
        Children =
        [
            new Span { Children = [new UIText(label)] },
            new Span { Class = "font-medium text-foreground tabular-nums", Children = [new UIText(value)] },
        ],
    };
}
