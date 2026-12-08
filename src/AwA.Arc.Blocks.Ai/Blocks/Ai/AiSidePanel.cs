using System;
using System.Collections.Generic;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Split document reader beside an AI assistant side panel with selectable paragraphs, Q&amp;A/Edits tabs, proposed word-diff cards, Apply/Discard, and Undo pill.</summary>
public sealed partial class AiSidePanel : Component
{
    private const string OrigP0 = "Arc Cloud replicates workspace snapshots across two availability zones every 15 minutes to keep disaster recovery windows short.";
    private const string OrigP1 = "Customers who need strict data residency can pick either the US-East or EU-Central region during onboarding, though moving regions later requires support.";
    private const string OrigP2 = "All webhook payloads are signed with HMAC-SHA256 so receiving servers can verify authenticity before processing events.";

    private const string ProposedP1 = "Customers with data residency requirements can pin workspaces to US-East or EU-Central during onboarding, or migrate regions self-serve with zero downtime.";

    private readonly State<int> _selectedPara = new(1);
    private readonly State<string> _tab = new("edits");
    private readonly State<string> _p1Text = new(OrigP1);
    private readonly State<bool> _applied = new(false);
    private readonly State<bool> _discarded = new(false);
    private readonly State<string> _question = new("");
    private readonly State<string> _answer = new("Paragraph 2 explains regional pinning during onboarding. I proposed an update noting self-serve region migration.");
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int selectedPara = _selectedPara.Value;
        string tab = _tab.Value;
        string p1 = _p1Text.Value;
        bool applied = _applied.Value;
        bool discarded = _discarded.Value;

        string[] paragraphs = [OrigP0, p1, OrigP2];
        var docNodes = new NodeList();
        for (int i = 0; i < paragraphs.Length; i++)
        {
            int idx = i;
            bool sel = selectedPara == idx;
            bool isAppliedP1 = idx == 1 && applied;
            var pBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex flex-col gap-1.5 rounded-control border p-3.5 text-left cursor-pointer outline-none",
                    isAppliedP1
                        ? "border-success bg-success-subtle/30"
                        : sel
                            ? "border-accent bg-accent-subtle/25"
                            : "border-transparent bg-transparent hover:bg-surface-muted/40"),
                OnClick = _ => _selectedPara.Value = idx,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-[10px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText($"Paragraph {idx + 1}")] },
                            .. (isAppliedP1
                                ? new Node[]
                                {
                                    new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("Updated")] },
                                }
                                : sel
                                    ? new Node[] { new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText("Selected")] } }
                                    : Array.Empty<Node>()),
                        ],
                    },
                    new Div { Class = "text-sm text-foreground leading-relaxed", Children = [new UIText(paragraphs[idx])] },
                ],
            };
            pBtn.Attributes["type"] = "button";
            docNodes.Add(pBtn);
        }

        if (applied)
        {
            docNodes.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-pill border border-success/40 bg-success-subtle px-3.5 py-2 text-xs text-success",
                Children =
                [
                    new Span { Children = [new UIText("Applied AI rewrite to Paragraph 2.")] },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _p1Text.Value = OrigP1;
                            _applied.Value = false;
                            _announcement.Value = "Undid change to Paragraph 2.";
                        },
                        Children = [BlockParts.Glyph(ArcIcons.Undo2, "size-3.5 mr-1"), new UIText("Undo")],
                    },
                ],
            });
        }

        void AskAboutPage()
        {
            string q = _question.Peek().Trim();
            if (string.IsNullOrEmpty(q)) return;
            _answer.Value = $"Regarding Paragraph {selectedPara + 1} (“{q}”): The current text covers {paragraphs[selectedPara][..Math.Min(64, paragraphs[selectedPara].Length)]}... and aligns with the Q2 residency spec.";
            _question.Value = "";
            _announcement.Value = "Assistant answered document question.";
        }

        var sideContent = new NodeList
        {
            new Tabs
            {
                Value = tab,
                ValueChanged = v => _tab.Value = v,
                Children =
                [
                    new TabsList
                    {
                        Children =
                        [
                            new TabsTrigger { Value = "edits", Children = [new UIText("Proposed edits")] },
                            new TabsTrigger { Value = "ask", Children = [new UIText("Ask page")] },
                        ],
                    },
                    new TabsContent
                    {
                        Value = "edits",
                        Class = "pt-3 flex flex-col gap-3",
                        Children =
                        [
                            discarded
                                ? new Div
                                {
                                    Class = "flex flex-col gap-2 rounded-control border border-dashed border-border p-4 text-center text-xs text-secondary",
                                    Children =
                                    [
                                        new UIText("Proposal discarded."),
                                        new ArcButton
                                        {
                                            Variant = ButtonVariant.Secondary,
                                            Size = ControlSize.Small,
                                            OnClick = _ => _discarded.Value = false,
                                            Children = [new UIText("Restore suggestion")],
                                        },
                                    ],
                                }
                                : new Div
                                {
                                    Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-3.5",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-center justify-between gap-2",
                                            Children =
                                            [
                                                new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Clarify region migration (P2)")] },
                                                new Badge { Variant = applied ? BadgeVariant.Success : BadgeVariant.Secondary, Children = [new UIText(applied ? "Applied" : "Proposed")] },
                                            ],
                                        },
                                        AiBlockParts.RenderWordDiffInline(OrigP1, ProposedP1, "text-xs"),
                                        new Div
                                        {
                                            Class = "flex items-center justify-end gap-2",
                                            Children = applied
                                                ?
                                                [
                                                    new ArcButton
                                                    {
                                                        Variant = ButtonVariant.Secondary,
                                                        Size = ControlSize.Small,
                                                        OnClick = _ => { _p1Text.Value = OrigP1; _applied.Value = false; },
                                                        Children = [BlockParts.Glyph(ArcIcons.Undo2, "size-3.5 mr-1"), new UIText("Undo")],
                                                    },
                                                ]
                                                :
                                                [
                                                    new ArcButton
                                                    {
                                                        Variant = ButtonVariant.Ghost,
                                                        Size = ControlSize.Small,
                                                        OnClick = _ => { _discarded.Value = true; _announcement.Value = "Discarded proposed edit."; },
                                                        Children = [new UIText("Discard")],
                                                    },
                                                    new ArcButton
                                                    {
                                                        Variant = ButtonVariant.Primary,
                                                        Size = ControlSize.Small,
                                                        OnClick = _ =>
                                                        {
                                                            _p1Text.Value = ProposedP1;
                                                            _applied.Value = true;
                                                            _selectedPara.Value = 1;
                                                            _announcement.Value = "Applied edit to Paragraph 2.";
                                                        },
                                                        Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5 mr-1"), new UIText("Apply")],
                                                    },
                                                ],
                                        },
                                    ],
                                },
                        ],
                    },
                    new TabsContent
                    {
                        Value = "ask",
                        Class = "pt-3 flex flex-col gap-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "rounded-panel border border-border bg-surface-raised p-3.5 text-xs text-foreground leading-relaxed",
                                Children = [new UIText(_answer.Value)],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new Input
                                    {
                                        Value = _question.Value,
                                        ValueChanged = v => _question.Value = v,
                                        Placeholder = $"Ask about Paragraph {selectedPara + 1}...",
                                        Size = ControlSize.Small,
                                        Class = "flex-1",
                                        OnSubmit = _ => AskAboutPage(),
                                    },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Primary,
                                        Size = ControlSize.Small,
                                        OnClick = _ => AskAboutPage(),
                                        Children = [new UIText("Ask")],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            },
        };

        return BlockParts.Shell(
            "arc-block-ai-side-panel",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("AI side panel", "Read alongside an assistant that answers about selections and applies word-diff edits.", null, ArcIcons.PanelRight),
                new Div
                {
                    Class = "grid grid-cols-1 lg:grid-cols-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "lg:col-span-3 flex flex-col gap-2 border-b lg:border-b-0 lg:border-r border-border-subtle p-5",
                            Children =
                            [
                                new Div { Class = "text-base font-semibold text-foreground pb-1", Children = [new UIText("Security & Data Residency Overview")] },
                                .. docNodes,
                            ],
                        },
                        new Div
                        {
                            Class = "lg:col-span-2 bg-surface-muted/20 p-5",
                            Children = sideContent,
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
