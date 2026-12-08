using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Article-style AI answer with collapsible reasoning, interactive citation pills highlighting sources, helpfulness actions, related questions, and follow-up box.</summary>
public sealed partial class AiAnswer : Component
{
    private sealed record AnswerSource(int Number, string Title, string Domain, string Excerpt);
    private sealed record AnswerClaim(string Heading, string Sentence, int CitationNumber);

    private static readonly AnswerSource[] s_sources =
    [
        new(1, "NativeAOT & Trimming in .NET 11", "learn.microsoft.com", "Source-generated JSON contexts and compile-time markup eliminate reflection lookups during cold start."),
        new(2, "Arc Design System Benchmarks", "awaui.com/docs", "Compiled Tailwind CSS rules with zero runtime style recalculation reduced initial frame time by 42%."),
        new(3, "Minimal API Envelope Patterns", "awaui.com/guides", "Endpoint filters wrap responses in closed generic envelopes registered in the AOT serializer context."),
    ];

    private static readonly AnswerClaim[] s_claims =
    [
        new("Compile-time markup & zero reflection", "Generating UI trees and JSON serializers at build time removes dynamic code generation, keeping cold start predictable across desktop and server hosts.", 1),
        new("Static design tokens & compiled CSS", "Arc components map semantic CSS custom properties to pre-compiled utility rules, cutting layout and style recalculation overhead on complex dashboards.", 2),
        new("Closed-envelope API contracts", "Registering every DTO and closed generic response envelope in a source-generated serializer context ensures zero-warning trimming.", 3),
    ];

    private static readonly string[] s_related =
    [
        "How do I register custom Tailwind themes for AOT?",
        "What breaks trimming in Minimal API endpoint filters?",
        "Compare startup latency between .NET 10 and .NET 11.",
    ];

    private readonly State<string> _question = new("Why does AwA.Arc compile Tailwind styles and JSON contracts at build time?");
    private readonly State<bool> _showReasoning = new(false);
    private readonly State<int?> _activeCite = new(1);
    private readonly State<int> _feedback = new(0); // -1 down, 0 none, 1 up
    private readonly State<string> _followUp = new("");
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string question = _question.Value;
        bool showReasoning = _showReasoning.Value;
        int? activeCite = _activeCite.Value;
        int feedback = _feedback.Value;

        var reasoningToggle = new UIButton
        {
            Class = "flex items-center justify-between gap-2 w-full rounded-control border border-border-subtle bg-surface-muted/40 px-3.5 py-2 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => _showReasoning.Value = !showReasoning,
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Sparkles, "size-3.5 text-accent"),
                        new UIText("Reasoned for 2.4s across 3 verified sources"),
                    ],
                },
                BlockParts.Glyph(showReasoning ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-3.5"),
            ],
        };
        reasoningToggle.Attributes["type"] = "button";

        var sourceCards = new NodeList();
        foreach (var src in s_sources)
        {
            bool highlighted = activeCite == src.Number;
            var card = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex flex-col gap-1 rounded-control border p-3 text-left cursor-pointer outline-none",
                    highlighted ? "border-accent bg-accent-subtle/35 shadow-resting" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ => _activeCite.Value = highlighted ? null : src.Number,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new Span
                            {
                                Class = BlockParts.Cn(
                                    "inline-flex size-5 items-center justify-center rounded-pill text-[10px] font-semibold",
                                    highlighted ? "bg-accent text-accent-foreground" : "bg-surface-muted text-secondary"),
                                Children = [new UIText(src.Number.ToString(CultureInfo.InvariantCulture))],
                            },
                            new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(src.Title)] },
                        ],
                    },
                    new Span { Class = "text-[11px] text-muted", Children = [new UIText(src.Domain)] },
                    new Span { Class = "text-[11px] text-secondary leading-snug", Children = [new UIText(src.Excerpt)] },
                ],
            };
            card.Attributes["type"] = "button";
            sourceCards.Add(card);
        }

        var claimNodes = new NodeList();
        foreach (var claim in s_claims)
        {
            bool lit = activeCite == claim.CitationNumber;
            claimNodes.Add(new Div
            {
                Class = BlockParts.Cn(
                    "flex flex-col gap-1 rounded-control border px-3.5 py-2.5 transition-colors",
                    lit ? "border-accent/40 bg-accent-subtle/25" : "border-transparent bg-transparent"),
                Children =
                [
                    new Div { Class = "text-xs font-semibold text-foreground", Children = [new UIText(claim.Heading)] },
                    new Div
                    {
                        Class = "text-sm text-foreground leading-relaxed",
                        Children =
                        [
                            new UIText(claim.Sentence + " "),
                            AiBlockParts.CitationPill(claim.CitationNumber, lit, () => _activeCite.Value = lit ? null : claim.CitationNumber),
                        ],
                    },
                ],
            });
        }

        string plainAnswer = string.Join("\n\n", s_claims.Select(c => $"{c.Heading}: {c.Sentence} [{c.CitationNumber}]"));

        var relatedChips = new NodeList();
        foreach (var rel in s_related)
        {
            string rq = rel;
            var chip = new UIButton
            {
                Class = "flex items-center justify-between gap-2 rounded-control border border-border bg-surface-raised px-3 py-2 text-left text-xs text-secondary hover:border-border-strong hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _question.Value = rq;
                    _activeCite.Value = 1;
                    _announcement.Value = "Loaded follow-up question.";
                },
                Children =
                [
                    new UIText(rq),
                    BlockParts.Glyph(ArcIcons.CornerDownRight, "size-3.5 text-muted shrink-0"),
                ],
            };
            chip.Attributes["type"] = "button";
            relatedChips.Add(chip);
        }

        void AskFollowUp()
        {
            string next = _followUp.Peek().Trim();
            if (string.IsNullOrEmpty(next)) return;
            _question.Value = next;
            _followUp.Value = "";
            _announcement.Value = "Updated answer for follow-up question.";
        }

        var body = new NodeList
        {
            new Div { Class = "text-lg font-semibold tracking-tight text-foreground leading-snug", Children = [new UIText(question)] },
            reasoningToggle,
        };

        if (showReasoning)
        {
            body.Add(new Div
            {
                Class = "flex flex-col gap-1.5 rounded-control border border-border-subtle bg-surface px-4 py-3 text-xs text-secondary",
                Children =
                [
                    new Div { Children = [new UIText("1. Parsed query intent: compile-time CSS and AOT JSON contract architecture.")] },
                    new Div { Children = [new UIText("2. Cross-referenced .NET 11 NativeAOT guidance with AwA.Arc stylesheet generator docs.")] },
                    new Div { Children = [new UIText("3. Synthesized 3 cited findings and verified benchmark figures.")] },
                ],
            });
        }

        body.Add(new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                AiBlockParts.SectionHeading("Sources", activeCite.HasValue ? $"Highlighting [{activeCite.Value}]" : "Click a source to highlight"),
                new Div { Class = "grid grid-cols-1 md:grid-cols-3 gap-2.5", Children = sourceCards },
            ],
        });

        body.Add(new Div { Class = "flex flex-col gap-2", Children = claimNodes });

        body.Add(new CodeBlock
        {
            FileName = "AwAUIJsonContext.cs",
            Language = "csharp",
            Code = "[JsonSerializable(typeof(ApiResponse<DocsMetaDto>))]\npublic partial class AwAUIJsonContext : JsonSerializerContext { }",
            ShowLineNumbers = false,
        });

        body.Add(new Div
        {
            Class = "flex items-center justify-between gap-2 flex-wrap border-y border-border-subtle py-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new CopyButton { Text = plainAnswer, Label = "Copy answer", CopiedLabel = "Copied", Size = ControlSize.Small },
                        new ArcButton
                        {
                            Variant = feedback == 1 ? ButtonVariant.Primary : ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => { _feedback.Value = feedback == 1 ? 0 : 1; _announcement.Value = "Marked answer helpful."; },
                            Children = [BlockParts.Glyph(ArcIcons.ThumbsUp, "size-3.5 mr-1"), new UIText("Helpful")],
                        },
                        new ArcButton
                        {
                            Variant = feedback == -1 ? ButtonVariant.Danger : ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => { _feedback.Value = feedback == -1 ? 0 : -1; _announcement.Value = "Marked answer needs work."; },
                            Children = [BlockParts.Glyph(ArcIcons.ThumbsDown, "size-3.5")],
                        },
                    ],
                },
                new Span { Class = "text-[11px] text-muted", Children = [new UIText("Sonnet 4.5 · Grounded in 3 sources")] },
            ],
        });

        body.Add(new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                AiBlockParts.SectionHeading("Related questions"),
                new Div { Class = "flex flex-col gap-1.5", Children = relatedChips },
            ],
        });

        body.Add(new Div
        {
            Class = "flex items-center gap-2 pt-1",
            Children =
            [
                new Input
                {
                    Value = _followUp.Value,
                    ValueChanged = v => _followUp.Value = v,
                    Placeholder = "Ask a follow-up question...",
                    Size = ControlSize.Small,
                    Class = "flex-1",
                    OnSubmit = _ => AskFollowUp(),
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ => AskFollowUp(),
                    Children = [BlockParts.Glyph(ArcIcons.ArrowRight, "size-3.5 mr-1"), new UIText("Ask")],
                },
            ],
        });

        return BlockParts.Shell(
            "arc-block-ai-answer",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("AI answer", "Synthesized response with interactive source verification.", new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText("3 citations")] }, ArcIcons.BookOpen),
                new Div { Class = "flex flex-col gap-4 p-5", Children = body },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
