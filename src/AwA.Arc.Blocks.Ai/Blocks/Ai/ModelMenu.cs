using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Structured model and reasoning effort picker menu with featured models, effort tiers, and provider-grouped catalog.</summary>
public sealed partial class ModelMenu : Component
{
    private readonly State<string> _selectedId = new(AiModelCatalog.DefaultModels[0].Id);
    private readonly State<AiModelEffort> _effort = new(AiModelEffort.Medium);
    private readonly State<bool> _showAllProviders = new(true);

    public IReadOnlyList<AiModelDescriptor>? Models { get; set; }
    public string? SelectedModelId { get; set; }
    public Action<AiModelDescriptor>? OnSelectModel { get; set; }
    public AiModelEffort? Effort { get; set; }
    public Action<AiModelEffort>? OnEffortChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var models = Models is { Count: > 0 } ? Models : AiModelCatalog.DefaultModels;
        string currentId = SelectedModelId ?? _selectedId.Value;
        var active = AiModelCatalog.FindOrDefault(models, currentId);
        var activeEffort = Effort ?? _effort.Value;
        bool showMore = _showAllProviders.Value;

        void Select(AiModelDescriptor m)
        {
            _selectedId.Value = m.Id;
            OnSelectModel?.Invoke(m);
        }

        void SelectEffort(AiModelEffort e)
        {
            _effort.Value = e;
            OnEffortChanged?.Invoke(e);
        }

        var featured = models.Where(m => m.Featured).ToArray();
        var others = models.Where(m => !m.Featured).GroupBy(m => m.Provider, StringComparer.Ordinal).ToArray();

        var featuredList = new NodeList();
        foreach (var m in featured)
        {
            bool isSelected = string.Equals(m.Id, active.Id, StringComparison.Ordinal);
            var row = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex w-full items-start justify-between gap-3 rounded-control border px-3 py-2.5 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSelected
                        ? "border-accent bg-accent-subtle/40"
                        : "border-transparent bg-transparent hover:bg-surface-muted"),
                OnClick = _ => Select(m),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-start gap-2.5 min-w-0",
                        Children =
                        [
                            new Span { Class = BlockParts.Cn("mt-1.5 size-2 shrink-0 rounded-pill", m.ProviderDotClass) },
                            new Div
                            {
                                Class = "flex flex-col gap-0.5 min-w-0",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-2 flex-wrap",
                                        Children =
                                        [
                                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(m.Name)] },
                                            .. (string.IsNullOrEmpty(m.Tag)
                                                ? Array.Empty<Node>()
                                                : [new Badge { Key = m.Id + "-tag", Variant = isSelected ? BadgeVariant.Secondary : BadgeVariant.Default, Children = [new UIText(m.Tag)] }]),
                                        ],
                                    },
                                    new Div { Class = "text-[11px] text-secondary leading-snug", Children = [new UIText(m.Blurb)] },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1.5 shrink-0 pt-0.5",
                        Children = isSelected
                            ? [BlockParts.Glyph(ArcIcons.Check, "size-4 text-accent")]
                            : [new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(AiModelCatalog.FormatTokens(m.ContextTokens))] }],
                    },
                ],
            };
            row.Attributes["type"] = "button";
            featuredList.Add(row);
        }

        var effortTiers = new NodeList();
        foreach (var tier in new[] { AiModelEffort.Low, AiModelEffort.Medium, AiModelEffort.High })
        {
            bool isOn = activeEffort == tier;
            var eBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex-1 rounded-control border px-2.5 py-1.5 text-xs font-medium transition-colors cursor-pointer",
                    isOn
                        ? "border-foreground bg-foreground text-background"
                        : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => SelectEffort(tier),
                Children = [new UIText(AiModelCatalog.EffortLabel(tier))],
            };
            eBtn.Attributes["type"] = "button";
            eBtn.Attributes["aria-pressed"] = isOn ? "true" : "false";
            effortTiers.Add(eBtn);
        }

        var content = new NodeList
        {
            AiBlockParts.SectionHeading("Featured models", $"{featured.Length} curated"),
            new Div { Class = "flex flex-col gap-1", Children = featuredList },
        };

        if (active.SupportsEffort)
        {
            content.Add(new Div
            {
                Class = "flex flex-col gap-2 border-t border-border-subtle pt-3",
                Children =
                [
                    AiBlockParts.SectionHeading("Reasoning effort", AiModelCatalog.EffortLabel(activeEffort)),
                    new Div { Class = "flex items-center gap-1.5", Children = effortTiers },
                ],
            });
        }

        if (others.Length > 0)
        {
            var toggleMore = new UIButton
            {
                Class = "flex w-full items-center justify-between rounded-control px-2 py-1 text-[11px] font-semibold uppercase tracking-wider text-muted hover:text-foreground cursor-pointer",
                OnClick = _ => _showAllProviders.Value = !showMore,
                Children =
                [
                    new UIText($"More models ({others.Sum(g => g.Count())})"),
                    BlockParts.Glyph(showMore ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-3.5"),
                ],
            };
            toggleMore.Attributes["type"] = "button";

            var moreBlock = new NodeList { toggleMore };
            if (showMore)
            {
                foreach (var group in others)
                {
                    moreBlock.Add(new Div
                    {
                        Class = "px-2 pt-1.5 text-[11px] font-medium text-muted",
                        Children = [new UIText(group.Key)],
                    });
                    foreach (var m in group)
                    {
                        bool isSelected = string.Equals(m.Id, active.Id, StringComparison.Ordinal);
                        var row = new UIButton
                        {
                            Class = BlockParts.Cn(
                                "flex w-full items-center justify-between gap-2 rounded-control px-2.5 py-1.5 text-left text-xs cursor-pointer transition-colors",
                                isSelected ? "bg-accent-subtle/50 text-foreground font-semibold" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                            OnClick = _ => Select(m),
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2 min-w-0",
                                    Children =
                                    [
                                        new Span { Class = BlockParts.Cn("size-2 shrink-0 rounded-pill", m.ProviderDotClass) },
                                        new Span { Class = "truncate", Children = [new UIText(m.Name)] },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex items-center gap-2 shrink-0",
                                    Children =
                                    [
                                        new Span { Class = "text-[11px] text-muted", Children = [new UIText(m.Tag ?? AiModelCatalog.FormatTokens(m.ContextTokens))] },
                                        .. (isSelected ? new Node[] { BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-accent") } : Array.Empty<Node>()),
                                    ],
                                },
                            ],
                        };
                        row.Attributes["type"] = "button";
                        moreBlock.Add(row);
                    }
                }
            }

            content.Add(new Div
            {
                Class = "flex flex-col gap-1 border-t border-border-subtle pt-3",
                Children = moreBlock,
            });
        }

        var root = new Div { Children = content };
        return BlockParts.Style(
            root,
            "arc-block-model-menu",
            "flex w-full max-w-sm flex-col gap-3 rounded-surface border border-border bg-surface-raised p-3.5 text-foreground shadow-floating",
            Class,
            Rest);
    }
}
