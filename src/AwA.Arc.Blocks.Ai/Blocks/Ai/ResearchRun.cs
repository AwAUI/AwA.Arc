using System;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Deep research workflow displaying a 5-stage stepper, research plan checklist, live sources, extracted notes, and a cited report linked to its sources.</summary>
public sealed partial class ResearchRun : Component
{
    private sealed record ResearchSource(int Number, string Title, string Domain, string Status, string Note);

    private static readonly StepItem[] s_stages =
    [
        new("Plan", "Scope queries"),
        new("Search", "Gather sources"),
        new("Read", "Extract facts"),
        new("Synthesize", "Cross-check"),
        new("Report", "Cited brief"),
    ];

    private static readonly string[] s_planItems =
    [
        "Benchmark cold-start latency across .NET 11 NativeAOT vs containerized Node 22",
        "Verify Tailwind v4 build-time CSS compilation overhead on 150-component suites",
        "Audit source-generated JSON context ergonomics for Minimal API response envelopes",
    ];

    private static readonly ResearchSource[] s_sources =
    [
        new(1, ".NET 11 NativeAOT Web API Benchmarks", "devblogs.microsoft.com", "Read", "Cold start averages 34 ms with 28 MB working set on linux-x64."),
        new(2, "Arc Blocks CSS Compilation Study", "awaui.com/engineering", "Read", "Pre-compiled Tailwind stylesheets eliminate 100% of runtime class parsing."),
        new(3, "System.Text.Json Source Generation Guide", "learn.microsoft.com", "Read", "Closed generic envelopes guarantee zero IL2026/IL3050 warnings during publish."),
    ];

    private readonly State<int> _stageIndex = new(4);
    private readonly State<int?> _focusedSource = new(1);
    private readonly State<string> _announcement = new("");

    public string Topic { get; set; } = "Evaluating NativeAOT & compiled styling for full-stack .NET 11 design-system portals";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int stage = _stageIndex.Value;
        int? focused = _focusedSource.Value;

        var planRows = new NodeList();
        for (int i = 0; i < s_planItems.Length; i++)
        {
            bool done = stage > i || stage == 4;
            planRows.Add(new Div
            {
                Class = "flex items-start gap-2 text-xs",
                Children =
                [
                    BlockParts.Glyph(done ? ArcIcons.CircleCheck : ArcIcons.Circle, done ? "size-3.5 text-success shrink-0 mt-0.5" : "size-3.5 text-muted shrink-0 mt-0.5"),
                    new Span { Class = done ? "text-foreground" : "text-secondary", Children = [new UIText(s_planItems[i])] },
                ],
            });
        }

        var sourceRows = new NodeList();
        foreach (var src in s_sources)
        {
            var s = src;
            bool lit = focused == s.Number;
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex flex-col gap-1 rounded-control border p-3 text-left cursor-pointer",
                    lit ? "border-accent bg-accent-subtle/35 shadow-resting" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ => _focusedSource.Value = lit ? null : s.Number,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 min-w-0",
                                Children =
                                [
                                    new Span
                                    {
                                        Class = BlockParts.Cn(
                                            "inline-flex size-5 items-center justify-center rounded-pill text-[10px] font-semibold shrink-0",
                                            lit ? "bg-accent text-accent-foreground" : "bg-surface-muted text-secondary"),
                                        Children = [new UIText(s.Number.ToString(CultureInfo.InvariantCulture))],
                                    },
                                    new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(s.Title)] },
                                ],
                            },
                            new Badge { Key = $"src-{s.Number}-st", Variant = BadgeVariant.Success, Children = [new UIText(s.Status)] },
                        ],
                    },
                    new Span { Class = "text-[11px] text-muted", Children = [new UIText(s.Domain)] },
                    new Span { Class = "text-[11px] text-secondary leading-snug", Children = [new UIText("Note: " + s.Note)] },
                ],
            };
            btn.Attributes["type"] = "button";
            sourceRows.Add(btn);
        }

        var report = new Div
        {
            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        AiBlockParts.SectionHeading("Synthesized research report", focused.HasValue ? $"Focused source [{focused.Value}]" : "Click a citation to inspect source"),
                        new CopyButton
                        {
                            Text = "NativeAOT reduces cold start to 34ms [1], compiled Tailwind removes runtime parsing [2], and closed JSON contexts preserve zero-warning trimming [3].",
                            Label = "Copy brief",
                            CopiedLabel = "Copied",
                            Size = ControlSize.Small,
                        },
                    ],
                },
                new Div
                {
                    Class = "text-sm text-foreground leading-relaxed",
                    Children =
                    [
                        new UIText("Compiling .NET 11 services with NativeAOT brings cold start down to ~34 ms with a 28 MB working set "),
                        AiBlockParts.CitationPill(1, focused == 1, () => _focusedSource.Value = 1),
                        new UIText(". Pairing that host with build-time Tailwind CSS generation removes runtime utility parsing across large component libraries "),
                        AiBlockParts.CitationPill(2, focused == 2, () => _focusedSource.Value = 2),
                        new UIText(". Finally, registering every closed generic API envelope in a source-generated serializer context keeps release builds trimming-safe "),
                        AiBlockParts.CitationPill(3, focused == 3, () => _focusedSource.Value = 3),
                        new UIText("."),
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-research-run",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Research run",
                    Topic,
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            int next = (stage + 1) % s_stages.Length;
                            _stageIndex.Value = next;
                            _announcement.Value = $"Viewing research stage: {s_stages[next].Title}.";
                        },
                        Children = [BlockParts.Glyph(ArcIcons.Play, "size-3.5 mr-1"), new UIText($"Stage: {s_stages[stage].Title}")],
                    },
                    ArcIcons.BookOpen),
                new Div
                {
                    Class = "flex flex-col gap-5 p-5",
                    Children =
                    [
                        new Stepper
                        {
                            Steps = s_stages,
                            ActiveIndex = stage,
                            OnStepClick = idx => _stageIndex.Value = idx,
                        },
                        new Div
                        {
                            Class = "grid grid-cols-1 lg:grid-cols-5 gap-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "lg:col-span-2 flex flex-col gap-4",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex flex-col gap-2 rounded-panel border border-border-subtle bg-surface-muted/20 p-3.5",
                                            Children =
                                            [
                                                AiBlockParts.SectionHeading("Research plan", $"{s_planItems.Length} steps"),
                                                .. planRows,
                                            ],
                                        },
                                        new Div
                                        {
                                            Class = "flex flex-col gap-2",
                                            Children =
                                            [
                                                AiBlockParts.SectionHeading("Sources & extracted notes", $"{s_sources.Length} read"),
                                                .. sourceRows,
                                            ],
                                        },
                                    ],
                                },
                                new Div { Class = "lg:col-span-3", Children = [report] },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
