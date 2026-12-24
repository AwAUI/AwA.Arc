using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>A customer logo with its case study details in <see cref="LogoField"/>.</summary>
public sealed record CustomerLogoStory(
    string Id,
    string Brand,
    string Industry,
    string MetricLift,
    string Quote,
    string Author,
    string AccentHex);

/// <summary>
/// Customer brand logo wall with interactive selection opening a concise customer case study card
/// (quote, metric lift, industry) for any clicked logo.
/// </summary>
public sealed partial class LogoField : Component
{
    private static readonly CustomerLogoStory[] DefaultCustomers =
    [
        new("kestrel", "KESTREL", "Cloud Infrastructure", "-62% build time", "Replacing our custom XAML controls with AwA.Arc cut cold startup in half across macOS and Windows.", "Claire Tan, VP Engineering", "#3B82F6"),
        new("northwind", "NORTHWIND", "Developer Tools", "+34% activation", "The interactive pricing calculator and live checkout lifted annual plan upgrades in the first week.", "Marcus Chen, Head of Growth", "#10B981"),
        new("solstice", "SOLSTICE", "Fintech", "99.98% a11y pass", "Semantic tokens and built-in keyboard navigation saved our compliance audit months of work.", "Amina Patel, Staff Designer", "#8B5CF6"),
        new("veridian", "VERIDIAN", "AI Platform", "120fps charts", "Our streaming agent monitors render smoothly with zero allocations per frame.", "Liam O'Connor, CTO", "#F59E0B"),
        new("halcyon", "HALCYON", "Design Studio", "3× faster delivery", "Shipping 37 marketing blocks with realistic defaults lets designers test real layouts immediately.", "Sora Ito, Creative Director", "#EC4899"),
        new("meridian", "MERIDIAN", "Enterprise SaaS", "+41% seat expansion", "SeatManager and UsagePricing turned opaque enterprise quotes into self-serve upgrades.", "David Morales, CRO", "#06B6D4"),
    ];

    private readonly State<string> _selectedId = new("kestrel");

    public string Heading { get; set; } = "Trusted by product-obsessed teams";
    public string Subheading { get; set; } = "Select any customer wordmark to read their verified impact metrics.";
    public IReadOnlyList<CustomerLogoStory>? Customers { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var list = Customers is { Count: > 0 } ? Customers : DefaultCustomers;
        string selId = _selectedId.Value;
        CustomerLogoStory active = list[0];
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].Id == selId) { active = list[i]; break; }
        }

        var wall = new NodeList();
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            bool selected = c.Id == active.Id;
            string capturedId = c.Id;
            var logoBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-mkt-card w-full rounded-panel border px-4 py-5 flex flex-col items-center justify-center gap-1.5 cursor-pointer text-center outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected ? "border-accent bg-accent-subtle/25 shadow-resting" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ => _selectedId.Value = capturedId,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new Span { Class = "size-2.5 rounded-pill inline-block", Style = "background-color: " + c.AccentHex + ";" },
                            new Span { Class = "text-sm font-bold tracking-[0.18em] text-foreground", Children = [new UIText(c.Brand)] },
                        ],
                    },
                    new Span { Class = "text-[11px] text-muted", Children = [new UIText(c.Industry)] },
                ],
            };
            logoBtn.Attributes["type"] = "button";
            logoBtn.Attributes["aria-pressed"] = selected ? "true" : "false";
            wall.Add(logoBtn);
        }

        var caseCard = new Div
        {
            Class = "rounded-panel border border-accent/40 bg-surface-raised p-5 flex flex-col sm:flex-row sm:items-center justify-between gap-5 shadow-resting",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-2 max-w-2xl",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 flex-wrap",
                            Children =
                            [
                                new Span { Class = "size-2.5 rounded-pill inline-block", Style = "background-color: " + active.AccentHex + ";" },
                                new Span { Class = "text-xs font-bold tracking-[0.16em] text-foreground", Children = [new UIText(active.Brand)] },
                                new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(active.Industry)] },
                            ],
                        },
                        new Div { Class = "text-sm font-medium text-foreground leading-relaxed", Children = [new UIText("\u201c" + active.Quote + "\u201d")] },
                        new Span { Class = "text-xs text-muted", Children = [new UIText("— " + active.Author)] },
                    ],
                },
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface px-4 py-3 flex flex-col items-end shrink-0",
                    Children =
                    [
                        new Span { Class = "text-[10px] uppercase tracking-wider text-muted", Children = [new UIText("Measured impact")] },
                        new Span { Class = "text-xl font-bold text-accent tabular-nums", Children = [new UIText(active.MetricLift)] },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-logo-field",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, null, ArcIcons.Trophy),
                new Div
                {
                    Class = "p-5 flex flex-col gap-5",
                    Children =
                    [
                        new Div { Class = "grid grid-cols-2 sm:grid-cols-3 gap-3", Children = wall },
                        caseCard,
                    ],
                },
            ]);
    }
}
