using System;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// 3-tier plan cards (Starter, Pro highlighted, Enterprise) with <see cref="BillingToggle"/>
/// (Monthly/Annual), rolling prices, and an expandable feature comparison matrix.
/// </summary>
public sealed partial class PlanComparison : Component
{
    private sealed record PlanTier(string Id, string Name, string Tagline, double Monthly, double Annual, bool Highlighted, string Cta, string[] Features);

    private static readonly PlanTier[] Tiers =
    [
        new("starter", "Starter", "For indie builders and prototypes", 24, 19, false, "Start Starter", ["All 90+ MIT primitives", "Light & dark semantic themes", "Community Discord support", "Up to 3 workspace seats"]),
        new("pro", "Pro", "For shipping production teams", 79, 64, true, "Start Pro trial", ["Everything in Starter", "All 145 Blocks & Screens", "GradientMesh & Pro Charts", "Priority 4h email & Slack SLA"]),
        new("enterprise", "Enterprise", "For multi-brand organizations", 240, 192, false, "Contact sales", ["Everything in Pro", "SAML SSO & audit logs", "Custom token packs & Figma sync", "Dedicated design-systems engineer"]),
    ];

    private static readonly (string Feature, string Starter, string Pro, string Enterprise)[] MatrixRows =
    [
        ("NativeAOT & trim-safe packages", "Included", "Included", "Included"),
        ("Marketing & Pricing blocks (37)", "—", "Included", "Included"),
        ("Analytics, AI & Agent blocks", "—", "Included", "Included"),
        ("Custom brand theme consulting", "—", "Optional", "Included"),
        ("Support SLA", "Community", "4 hours", "1 hour + Slack"),
    ];

    private readonly State<BillingPeriod> _period = new(BillingPeriod.Annual);
    private readonly State<string> _selectedTier = new("pro");
    private readonly State<bool> _showMatrix = new(true);

    public string Heading { get; set; } = "Simple, predictable pricing";
    public string Subheading { get; set; } = "Switch between monthly and annual billing to compare per-seat savings.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var period = _period.Value;
        string selected = _selectedTier.Value;
        bool showMatrix = _showMatrix.Value;

        var cards = new NodeList();
        for (int i = 0; i < Tiers.Length; i++)
        {
            var t = Tiers[i];
            double price = period == BillingPeriod.Annual ? t.Annual : t.Monthly;
            bool isSelected = t.Id == selected;
            string capturedId = t.Id;

            var feats = new NodeList();
            for (int f = 0; f < t.Features.Length; f++)
            {
                feats.Add(new Div
                {
                    Class = "flex items-center gap-2 text-xs text-secondary",
                    Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-accent shrink-0"), new UIText(t.Features[f])],
                });
            }

            cards.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-mkt-card rounded-panel border p-5 flex flex-col justify-between gap-5",
                    t.Highlighted
                        ? "border-accent bg-accent-subtle/20 shadow-raised"
                        : isSelected
                            ? "border-foreground bg-surface-raised shadow-resting"
                            : "border-border bg-surface-raised"),
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2",
                                Children =
                                [
                                    new Span { Class = "text-base font-semibold text-foreground", Children = [new UIText(t.Name)] },
                                    t.Highlighted
                                        ? new Badge { Variant = BadgeVariant.Accent, Children = [new UIText("Most popular")] }
                                        : new Span(),
                                ],
                            },
                            new Div { Class = "text-xs text-secondary", Children = [new UIText(t.Tagline)] },
                            new Div
                            {
                                Class = "flex items-baseline gap-1 pt-1",
                                Children =
                                [
                                    new AnimatedCounter { Value = price, Prefix = "$", Format = "N0", Class = "text-3xl font-bold tracking-tight text-foreground tabular-nums" },
                                    new Span { Class = "text-xs text-muted", Children = [new UIText("/ seat / mo")] },
                                ],
                            },
                            new Div { Class = "flex flex-col gap-2 pt-2 border-t border-border-subtle", Children = feats },
                        ],
                    },
                    new Button
                    {
                        Variant = t.Highlighted ? ButtonVariant.Primary : ButtonVariant.Secondary,
                        Class = "w-full justify-center",
                        OnClick = _ => _selectedTier.Value = capturedId,
                        Children = [new UIText(isSelected ? "Selected · " + t.Name : t.Cta)],
                    },
                ],
            });
        }

        var bodyChildren = new NodeList
        {
            new Div { Class = "grid grid-cols-1 md:grid-cols-3 gap-4", Children = cards },
            new Div
            {
                Class = "flex items-center justify-between pt-1",
                Children =
                [
                    new Span { Class = "text-xs font-semibold uppercase tracking-wider text-secondary", Children = [new UIText("Feature comparison")] },
                    new Button
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _showMatrix.Value = !_showMatrix.Peek(),
                        Children =
                        [
                            new UIText(showMatrix ? "Hide matrix" : "Expand matrix"),
                            BlockParts.Glyph(showMatrix ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-3.5"),
                        ],
                    },
                ],
            },
        };

        if (showMatrix)
        {
            var matrixNodes = new NodeList
            {
                new Div
                {
                    Class = "grid grid-cols-12 bg-surface-muted/50 px-4 py-2.5 text-xs font-semibold border-b border-border",
                    Children =
                    [
                        new Div { Class = "col-span-6 text-secondary", Children = [new UIText("Capability")] },
                        new Div { Class = "col-span-2 text-center text-secondary", Children = [new UIText("Starter")] },
                        new Div { Class = "col-span-2 text-center text-accent", Children = [new UIText("Pro")] },
                        new Div { Class = "col-span-2 text-center text-secondary", Children = [new UIText("Enterprise")] },
                    ],
                },
            };

            for (int i = 0; i < MatrixRows.Length; i++)
            {
                var r = MatrixRows[i];
                matrixNodes.Add(new Div
                {
                    Class = "grid grid-cols-12 px-4 py-2.5 text-xs border-b border-border-subtle last:border-b-0",
                    Children =
                    [
                        new Div { Class = "col-span-6 font-medium text-foreground", Children = [new UIText(r.Feature)] },
                        new Div { Class = "col-span-2 text-center text-secondary", Children = [new UIText(r.Starter)] },
                        new Div { Class = "col-span-2 text-center font-medium text-accent", Children = [new UIText(r.Pro)] },
                        new Div { Class = "col-span-2 text-center text-secondary", Children = [new UIText(r.Enterprise)] },
                    ],
                });
            }

            bodyChildren.Add(new Div
            {
                Class = "rounded-panel border border-border overflow-hidden bg-surface",
                Children = matrixNodes,
            });
        }

        var toggle = new BillingToggle
        {
            Period = period,
            PeriodChanged = p => _period.Value = p,
            SavingsBadge = "Save 20%",
        };

        return BlockParts.Shell(
            "arc-block-plan-comparison",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, toggle, ArcIcons.DollarSign),
                new Div { Class = "p-5 flex flex-col gap-4", Children = bodyChildren },
            ]);
    }
}
