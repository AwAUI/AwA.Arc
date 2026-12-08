using System;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Recommendation calculator driven by seats &amp; monthly traffic sliders that dynamically selects
/// the fitting plan tier, calculates estimated monthly cost, and updates the CTA.
/// </summary>
public sealed partial class UsagePricing : Component
{
    private readonly State<double> _seats = new(12);
    private readonly State<double> _trafficMillions = new(2.5);
    private readonly State<bool> _lockedIn = new(false);

    public string Heading { get; set; } = "We'll pick the right plan for your scale";
    public string Subheading { get; set; } = "Adjust seats and monthly request volume to calculate your best-fit tier.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int seats = Math.Clamp((int)Math.Round(_seats.Value), 1, 100);
        double trafficM = Math.Clamp(Math.Round(_trafficMillions.Value * 2.0) / 2.0, 0.5, 25.0);
        bool lockedIn = _lockedIn.Value;

        string tierName;
        string tierDesc;
        string ctaLabel;
        double estimate;
        string[] included;

        if (seats <= 5 && trafficM <= 1.5)
        {
            tierName = "Starter";
            tierDesc = "Lean plan for early products and prototypes.";
            ctaLabel = "Start Starter free";
            estimate = seats * 15 + trafficM * 18;
            included = ["Up to 5 seats included", "1.5M monthly events", "Community support"];
        }
        else if (seats <= 30 && trafficM <= 10.0)
        {
            tierName = "Growth";
            tierDesc = "Auto-scaling throughput and full analytics suite.";
            ctaLabel = "Start Growth trial";
            estimate = 79 + seats * 22 + trafficM * 14;
            included = ["Up to 30 seats + RBAC", "10M monthly events", "4-hour email & Slack SLA"];
        }
        else
        {
            tierName = "Enterprise";
            tierDesc = "Dedicated edge capacity, SAML SSO, and volume discounts.";
            ctaLabel = "Talk to Enterprise sales";
            estimate = 299 + seats * 18 + trafficM * 10;
            included = ["Unlimited seats & SAML SSO", "Custom multi-region SLA", "Dedicated solutions architect"];
        }

        var featNodes = new NodeList();
        for (int i = 0; i < included.Length; i++)
        {
            featNodes.Add(new Div
            {
                Class = "flex items-center gap-2 text-xs text-secondary",
                Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-accent shrink-0"), new UIText(included[i])],
            });
        }

        var slidersPanel = new Div
        {
            Class = "flex flex-col gap-5 justify-center",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between text-xs",
                            Children =
                            [
                                new Span { Class = "font-semibold text-foreground", Children = [new UIText("Team seats")] },
                                new Badge { Variant = BadgeVariant.Accent, Children = [new UIText(seats.ToString(CultureInfo.InvariantCulture) + " seats")] },
                            ],
                        },
                        new Slider { Min = 1, Max = 100, Step = 1, Value = seats, ValueChanged = v => { _seats.Value = v; _lockedIn.Value = false; } },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between text-xs",
                            Children =
                            [
                                new Span { Class = "font-semibold text-foreground", Children = [new UIText("Monthly traffic")] },
                                new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(trafficM.ToString("0.0", CultureInfo.InvariantCulture) + "M requests")] },
                            ],
                        },
                        new Slider { Min = 0.5, Max = 25.0, Step = 0.5, Value = trafficM, ValueChanged = v => { _trafficMillions.Value = v; _lockedIn.Value = false; } },
                    ],
                },
                new UsageMeter
                {
                    Label = "Traffic capacity utilization",
                    Used = trafficM,
                    Total = 25.0,
                    Unit = "M",
                },
            ],
        };

        var recCard = new Div
        {
            Class = "rounded-panel border border-accent bg-accent-subtle/20 p-5 flex flex-col justify-between gap-4 shadow-raised",
            Children =
            [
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
                                new Badge { Variant = BadgeVariant.Accent, ShowDot = true, Children = [new UIText("Best fit")] },
                                new Span { Class = "text-xs text-muted", Children = [new UIText("Estimated monthly")] },
                            ],
                        },
                        new Div { Class = "text-2xl font-bold tracking-tight text-foreground", Children = [new UIText(tierName)] },
                        new Div { Class = "text-xs text-secondary", Children = [new UIText(tierDesc)] },
                        new Div
                        {
                            Class = "flex items-baseline gap-1 pt-2",
                            Children =
                            [
                                new AnimatedCounter { Value = Math.Round(estimate), Prefix = "$", Format = "N0", Class = "text-3xl font-bold tracking-tight text-foreground tabular-nums" },
                                new Span { Class = "text-xs text-muted", Children = [new UIText("/ month")] },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-1.5 pt-2 border-t border-border-subtle", Children = featNodes },
                    ],
                },
                new Button
                {
                    Variant = ButtonVariant.Primary,
                    Class = "w-full justify-center",
                    OnClick = _ => _lockedIn.Value = true,
                    Children = [new UIText(lockedIn ? tierName + " quote saved ✓" : ctaLabel), BlockParts.Glyph(ArcIcons.ArrowRight, "size-4")],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-usage-pricing",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, new Badge { Variant = BadgeVariant.Accent, Children = [new UIText(tierName)] }, ArcIcons.Gauge),
                new Div { Class = "p-5 grid grid-cols-1 lg:grid-cols-2 gap-6", Children = [slidersPanel, recCard] },
            ]);
    }
}
