using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Layout presentation mode for <see cref="FaqSection"/>.</summary>
public enum FaqLayoutMode
{
    Accordion,
    TopicRail,
    SearchableList,
}

/// <summary>A single question/answer entry in <see cref="FaqSection"/>.</summary>
public sealed record FaqEntry(string Id, string Topic, string Question, string Answer);

/// <summary>
/// FAQ showcase with layout switcher (Accordion, Topic Rail, Searchable List),
/// live search highlighting match count, and expandable Q&amp;A items.
/// </summary>
public sealed partial class FaqSection : Component
{
    private static readonly FaqEntry[] DefaultFaqs =
    [
        new("q1", "Licensing", "Can we use AwA.Arc blocks in commercial desktop and SaaS apps?", "Yes. Every MIT-licensed block can be shipped in unlimited commercial, internal, and client projects with no seat royalties or runtime telemetry."),
        new("q2", "Licensing", "How does upgrading from single-seat to team licensing work?", "Upgrades are prorated automatically based on remaining billing days. You can add or remove seats at any time inside your workspace billing settings."),
        new("q3", "Architecture", "Are all blocks compatible with NativeAOT and IL trimming?", "Every package sets IsAotCompatible=true and IsTrimmable=true. Component markup and Tailwind utility sheets are generated at build time with zero reflection."),
        new("q4", "Architecture", "How do blocks adapt to dark mode and custom brand accents?", "All surfaces read semantic CSS variables such as --arc-surface, --arc-border, and --arc-accent so switching themes updates every block instantaneously."),
        new("q5", "Motion", "What happens when a user enables reduced motion?", "Springs degrade smoothly to short opacity fades when ArcMotionLevel.Reduced is active, and disable transitions completely under ArcMotionLevel.Off."),
        new("q6", "Support", "Do you offer architecture reviews or custom block engineering?", "Enterprise plans include dedicated Slack channels, quarterly design-system reviews, and prioritized bug fixes within one business day."),
    ];

    private readonly State<FaqLayoutMode> _layout = new(FaqLayoutMode.Accordion);
    private readonly State<string> _query = new("");
    private readonly State<string> _activeTopic = new("Licensing");
    private readonly State<string> _openId = new("q1");

    public string Heading { get; set; } = "Frequently asked questions";
    public string Subheading { get; set; } = "Everything you need to know about licensing, NativeAOT, theming, and support.";
    public IReadOnlyList<FaqEntry>? Items { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var items = Items is { Count: > 0 } ? Items : DefaultFaqs;
        var layout = _layout.Value;
        string q = _query.Value.Trim();

        var topics = new List<string>();
        for (int i = 0; i < items.Count; i++)
        {
            if (!topics.Contains(items[i].Topic)) topics.Add(items[i].Topic);
        }
        string activeTopic = topics.Contains(_activeTopic.Value) ? _activeTopic.Value : (topics.Count > 0 ? topics[0] : "");

        var matched = new List<FaqEntry>();
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (layout == FaqLayoutMode.TopicRail && item.Topic != activeTopic && q.Length == 0) continue;
            if (q.Length > 0 &&
                !item.Question.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                !item.Answer.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                !item.Topic.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            matched.Add(item);
        }

        var modeSwitcher = new Div
        {
            Class = "flex items-center gap-1.5 flex-wrap",
            Children =
            [
                BlockParts.PillButton("Accordion", layout == FaqLayoutMode.Accordion, () => _layout.Value = FaqLayoutMode.Accordion),
                BlockParts.PillButton("Topic Rail", layout == FaqLayoutMode.TopicRail, () => _layout.Value = FaqLayoutMode.TopicRail),
                BlockParts.PillButton("Searchable List", layout == FaqLayoutMode.SearchableList, () => _layout.Value = FaqLayoutMode.SearchableList),
            ],
        };

        var searchRow = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-3",
            Children =
            [
                new SearchField
                {
                    Value = _query.Value,
                    ValueChanged = v => _query.Value = v,
                    Placeholder = "Search questions or topics...",
                    Size = ControlSize.Small,
                    Class = "w-full sm:w-72",
                },
                new Badge
                {
                    Variant = q.Length > 0 ? BadgeVariant.Accent : BadgeVariant.Secondary,
                    Children = [new UIText(matched.Count.ToString(CultureInfo.InvariantCulture) + " matching")],
                },
            ],
        };

        Node bodyContent;
        if (matched.Count == 0)
        {
            bodyContent = new Div
            {
                Class = "rounded-panel border border-dashed border-border p-8 text-center text-sm text-muted",
                Children = [new UIText("No FAQ entries matched \"" + q + "\".")],
            };
        }
        else if (layout == FaqLayoutMode.SearchableList)
        {
            var cards = new NodeList();
            for (int i = 0; i < matched.Count; i++)
            {
                var faq = matched[i];
                cards.Add(new Div
                {
                    Class = "rounded-panel border border-border bg-surface-raised p-4 flex flex-col gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(faq.Question)] },
                                new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(faq.Topic)] },
                            ],
                        },
                        new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(faq.Answer)] },
                    ],
                });
            }
            bodyContent = new Div { Class = "grid grid-cols-1 md:grid-cols-2 gap-3", Children = cards };
        }
        else
        {
            var accItems = new NodeList();
            for (int i = 0; i < matched.Count; i++)
            {
                var faq = matched[i];
                accItems.Add(new AccordionItem
                {
                    Value = faq.Id,
                    Title = faq.Question,
                    Subtitle = faq.Topic,
                    Children = [new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(faq.Answer)] }],
                });
            }

            var accordion = new Accordion
            {
                Value = _openId.Value,
                ValueChanged = v => _openId.Value = v,
                Collapsible = true,
                Children = accItems,
            };

            if (layout == FaqLayoutMode.TopicRail)
            {
                var railPills = new NodeList();
                for (int i = 0; i < topics.Count; i++)
                {
                    string t = topics[i];
                    int count = 0;
                    for (int j = 0; j < items.Count; j++)
                    {
                        if (items[j].Topic == t) count++;
                    }
                    railPills.Add(BlockParts.PillButton(t, t == activeTopic, () => _activeTopic.Value = t, count.ToString(CultureInfo.InvariantCulture)));
                }
                bodyContent = new Div
                {
                    Class = "flex flex-col md:flex-row gap-5",
                    Children =
                    [
                        new Div { Class = "flex md:flex-col gap-2 md:w-48 shrink-0 flex-wrap", Children = railPills },
                        new Div { Class = "flex-1 min-w-0", Children = [accordion] },
                    ],
                };
            }
            else
            {
                bodyContent = accordion;
            }
        }

        return BlockParts.Shell(
            "arc-block-faq-section",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, modeSwitcher, ArcIcons.CircleHelp),
                new Div { Class = "p-5 flex flex-col gap-4", Children = [searchRow, bodyContent] },
            ]);
    }
}
