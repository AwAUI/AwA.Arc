using System;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Seat-based pricing calculator with a seat <see cref="Slider"/> and <see cref="BillingToggle"/>,
/// live per-plan totals, and a dynamically gliding Recommended badge to the best-fit tier.
/// </summary>
public sealed partial class PricingCalculator : Component
{
    private sealed record CalcTier(string Id, string Name, double PerSeatMonthly, int MaxRecommendedSeats, string Summary);

    private static readonly CalcTier[] Tiers =
    [
        new("starter", "Starter", 18, 8, "Best for focused product squads up to 8 seats."),
        new("growth", "Growth", 29, 30, "Best for scaling engineering teams (9–30 seats)."),
        new("scale", "Enterprise", 42, 200, "Best for multi-org deployments with SAML & SLA."),
    ];

    private readonly State<double> _seats = new(14);
    private readonly State<BillingPeriod> _period = new(BillingPeriod.Annual);
    private readonly State<string?> _chosenTier = new((string?)null);

    public string Heading { get; set; } = "Estimate your team's investment";
    public string Subheading { get; set; } = "Slide your seat count to watch per-tier pricing and the recommended plan update live.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int seats = Math.Clamp((int)Math.Round(_seats.Value), 1, 100);
        var period = _period.Value;
        double mult = period == BillingPeriod.Annual ? 0.8 : 1.0;

        string recommendedId = seats <= 8 ? "starter" : (seats <= 30 ? "growth" : "scale");
        string? chosen = _chosenTier.Value;

        var cards = new NodeList();
        for (int i = 0; i < Tiers.Length; i++)
        {
            var tier = Tiers[i];
            bool isRec = tier.Id == recommendedId;
            bool exceedsLimit = seats > tier.MaxRecommendedSeats;
            bool isChosen = tier.Id == chosen && !exceedsLimit;
            double perSeat = Math.Round(tier.PerSeatMonthly * mult, 2);
            double monthlyTotal = Math.Round(perSeat * seats);
            string capturedId = tier.Id;

            var badges = new NodeList
            {
                new Badge { Key = "price-" + tier.Id, Variant = BadgeVariant.Outline, Children = [new UIText(BlockParts.FormatCurrency(perSeat, "$", 0) + "/seat")] },
            };
            if (isRec)
            {
                badges.Add(new Badge { Key = "rec-" + tier.Id, Variant = BadgeVariant.Accent, ShowDot = true, Children = [new UIText("Recommended")] });
            }

            cards.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-mkt-card rounded-panel border p-5 flex flex-col justify-between gap-4",
                    isRec ? "border-accent bg-accent-subtle/25 shadow-raised" : "border-border bg-surface-raised",
                    exceedsLimit ? "opacity-70" : null),
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2 flex-wrap",
                                Children =
                                [
                                    new Span { Class = "text-base font-semibold text-foreground", Children = [new UIText(tier.Name)] },
                                    new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = badges },
                                ],
                            },
                            new Div { Class = "text-xs text-secondary", Children = [new UIText(tier.Summary)] },
                            new Div
                            {
                                Class = "flex items-baseline gap-1.5 pt-2",
                                Children =
                                [
                                    new AnimatedCounter { Key = "tot-" + tier.Id, Value = monthlyTotal, Prefix = "$", Format = "N0", Class = "text-3xl font-bold tracking-tight text-foreground tabular-nums" },
                                    new Span { Class = "text-xs text-muted", Children = [new UIText("/ mo (" + seats.ToString(CultureInfo.InvariantCulture) + " seats)")] },
                                ],
                            },
                        ],
                    },
                    new Button
                    {
                        Key = "btn-" + tier.Id,
                        Variant = isRec ? ButtonVariant.Primary : ButtonVariant.Secondary,
                        Class = "w-full justify-center",
                        Disabled = exceedsLimit,
                        OnClick = _ => { if (!exceedsLimit) _chosenTier.Value = capturedId; },
                        Children = [new UIText(exceedsLimit ? tier.Name + " (max " + tier.MaxRecommendedSeats.ToString(CultureInfo.InvariantCulture) + " seats)" : isChosen ? "Selected ✓" : "Choose " + tier.Name)],
                    },
                ],
            });
        }

        var controlsBar = new Div
        {
            Class = "rounded-panel border border-border-subtle bg-surface-muted/40 p-4 flex flex-col md:flex-row md:items-center justify-between gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex-1 flex flex-col gap-2 min-w-[220px]",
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
                        new Slider
                        {
                            Min = 1,
                            Max = 100,
                            Step = 1,
                            Value = seats,
                            ValueChanged = v =>
                            {
                                _seats.Value = v;
                                int nextSeats = Math.Clamp((int)Math.Round(v), 1, 100);
                                string? currentChoice = _chosenTier.Peek();
                                if (currentChoice is not null)
                                {
                                    for (int t = 0; t < Tiers.Length; t++)
                                    {
                                        if (Tiers[t].Id == currentChoice && nextSeats > Tiers[t].MaxRecommendedSeats)
                                        {
                                            _chosenTier.Value = null;
                                            break;
                                        }
                                    }
                                }
                            },
                        },
                    ],
                },
                new BillingToggle
                {
                    Period = period,
                    PeriodChanged = p => _period.Value = p,
                    SavingsBadge = "Save 20%",
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-pricing-calculator",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, null, ArcIcons.SlidersHorizontal),
                new Div
                {
                    Class = "p-5 flex flex-col gap-5",
                    Children =
                    [
                        controlsBar,
                        new Div { Class = "grid grid-cols-1 md:grid-cols-3 gap-4", Children = cards },
                    ],
                },
            ]);
    }
}
