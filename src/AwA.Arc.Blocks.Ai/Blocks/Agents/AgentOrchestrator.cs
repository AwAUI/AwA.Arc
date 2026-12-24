using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Lead agent orchestrating specialized sub-agents with an interactive topology, step/run controls, message log, and detail inspector.</summary>
public sealed partial class AgentOrchestrator : Component
{
    private sealed record AgentNode(
        string Id,
        string Name,
        string Role,
        string Task,
        string CurrentStep,
        string Output,
        BlockStatusTone Tone,
        string StatusLabel,
        int ActiveAtTick);

    private sealed record AgentLogEntry(int Tick, string From, string To, string Summary, string Kind);

    private static readonly AgentNode[] s_nodes =
    [
        new("lead", "Orchestrator", "Lead planner", "Prepare Q2 Launch Readiness Brief", "Synthesizing sub-agent findings into final memo", "3 of 3 sub-agents reported back; executive brief ready.", BlockStatusTone.Accent, "Coordinating", 0),
        new("code", "Repo Analyst", "Sub-agent", "Audit open P0/P1 release blockers", "Scanned 18 PRs across api & web", "0 P0 blockers; 1 low-risk migration script awaiting sign-off.", BlockStatusTone.Success, "Completed", 1),
        new("metrics", "Telemetry Scout", "Sub-agent", "Verify staging p95 & error budget", "Comparing 7-day staging canary curves", "p95 latency 42ms (target <60ms), error rate 0.02%.", BlockStatusTone.Success, "Completed", 2),
        new("docs", "Release Scribe", "Sub-agent", "Draft changelog and migration notes", "Cross-checking API contract diffs", "Drafted 4 changelog highlights and 2 breaking-change notes.", BlockStatusTone.Warning, "Streaming", 3),
    ];

    private static readonly AgentLogEntry[] s_logs =
    [
        new(0, "Orchestrator", "Repo Analyst", "Dispatch: scan release/4.18 branch for P0/P1 issues.", "Task"),
        new(1, "Orchestrator", "Telemetry Scout", "Dispatch: verify staging p95 latency and canary stability.", "Task"),
        new(2, "Repo Analyst", "Orchestrator", "Result: 0 P0 blockers; migration #812 flagged for review.", "Result"),
        new(2, "Orchestrator", "Release Scribe", "Dispatch: draft customer changelog from merged PRs.", "Task"),
        new(3, "Telemetry Scout", "Orchestrator", "Result: staging p95 is 42ms, error budget 99.98% intact.", "Result"),
        new(4, "Release Scribe", "Orchestrator", "Result: changelog draft ready with 4 highlights.", "Result"),
    ];

    private readonly State<string> _selectedId = new("lead");
    private readonly State<int> _tick = new(4);
    private readonly State<bool> _paused = new(false);
    private readonly State<string> _announcement = new("");
    private IDisposable? _timer;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        int tick = _tick.Value;
        bool paused = _paused.Value;
        var motion = ArcThemeManager.MotionLevel;
        bool shouldTick = !paused && tick < 4;

        UseEffect(() =>
        {
            StopTimer();
            if (!shouldTick || motion != ArcMotionLevel.Full || Root?.Clock is not { } clock) return null;

            void ScheduleNext()
            {
                _timer = clock.Schedule(TimeSpan.FromMilliseconds(650), () =>
                {
                    _timer = null;
                    if (!IsMounted || _paused.Peek()) return;
                    int next = _tick.Peek() + 1;
                    if (next >= 4)
                    {
                        _tick.Value = 4;
                        _announcement.Value = "Orchestration completed (step 4 of 4).";
                        return;
                    }
                    _tick.Value = next;
                    ScheduleNext();
                });
            }

            ScheduleNext();
            return StopTimer;
        }, shouldTick, motion);

        var selected = s_nodes.FirstOrDefault(n => n.Id == _selectedId.Value) ?? s_nodes[0];

        var visibleLogs = s_logs.Where(l => l.Tick <= tick).ToArray();

        UIButton RenderNodeCard(AgentNode node, bool isLead)
        {
            bool active = node.Id == selected.Id;
            bool reached = tick >= node.ActiveAtTick;
            string statusText = !reached ? "Waiting" : (tick >= 4 ? "Completed" : node.StatusLabel);
            var tone = !reached ? BlockStatusTone.Neutral : (tick >= 4 ? BlockStatusTone.Success : node.Tone);

            var card = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex flex-col gap-2 rounded-panel border p-3.5 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "border-accent bg-accent-subtle/30 shadow-resting" : "border-border bg-surface-raised hover:border-border-strong",
                    isLead ? "w-full" : "w-full"),
                OnClick = _ => _selectedId.Value = node.Id,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new Span { Class = BlockParts.Cn("size-2 rounded-pill", BlockParts.ToneDotClass(tone)) },
                                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(node.Name)] },
                                ],
                            },
                            new Badge { Variant = BlockParts.ToBadgeVariant(tone), Children = [new UIText(statusText)] },
                        ],
                    },
                    new Div { Class = "text-[11px] text-muted", Children = [new UIText(node.Role)] },
                    new Div { Class = "text-xs text-secondary leading-snug", Children = [new UIText(node.Task)] },
                ],
            };
            card.Attributes["type"] = "button";
            return card;
        }

        var topology = new Div
        {
            Class = "flex flex-col gap-3",
            Children =
            [
                AiBlockParts.SectionHeading("Delegation topology", $"Step {tick}/4"),
                RenderNodeCard(s_nodes[0], true),
                new Div
                {
                    Class = "flex items-center justify-center gap-2 text-[11px] text-muted",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.GitBranch, "size-3.5 text-accent"),
                        new UIText("Delegates in parallel to 3 specialist sub-agents"),
                    ],
                },
                new Div
                {
                    Class = "grid grid-cols-1 sm:grid-cols-3 gap-2.5",
                    Children =
                    [
                        RenderNodeCard(s_nodes[1], false),
                        RenderNodeCard(s_nodes[2], false),
                        RenderNodeCard(s_nodes[3], false),
                    ],
                },
            ],
        };

        var logRows = new NodeList();
        foreach (var entry in visibleLogs)
        {
            logRows.Add(new Div
            {
                Class = "flex items-start justify-between gap-2 rounded-control border border-border-subtle bg-surface px-3 py-2 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5 font-medium text-foreground",
                                Children =
                                [
                                    new UIText(entry.From),
                                    BlockParts.Glyph(ArcIcons.ArrowRight, "size-3 text-muted"),
                                    new UIText(entry.To),
                                ],
                            },
                            new Div { Class = "text-secondary", Children = [new UIText(entry.Summary)] },
                        ],
                    },
                    new Badge
                    {
                        Key = $"log-{entry.Tick}-{entry.From}-{entry.To}",
                        Variant = entry.Kind == "Result" ? BadgeVariant.Success : BadgeVariant.Secondary,
                        Children = [new UIText(entry.Kind)],
                    },
                ],
            });
        }

        var detailPanel = new Div
        {
            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                AiBlockParts.SectionHeading("Selected agent", selected.Role),
                new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(selected.Name)] },
                new Div
                {
                    Class = "flex flex-col gap-1 rounded-control border border-border-subtle bg-surface p-3",
                    Children =
                    [
                        new Span { Class = "text-[11px] font-medium text-muted", Children = [new UIText("Assigned task")] },
                        new Span { Class = "text-xs text-foreground", Children = [new UIText(selected.Task)] },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1 rounded-control border border-border-subtle bg-surface p-3",
                    Children =
                    [
                        new Span { Class = "text-[11px] font-medium text-muted", Children = [new UIText("Current step")] },
                        new Span { Class = "text-xs text-secondary", Children = [new UIText(selected.CurrentStep)] },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1 rounded-control border border-border-subtle bg-surface p-3",
                    Children =
                    [
                        new Span { Class = "text-[11px] font-medium text-muted", Children = [new UIText("Latest output")] },
                        new Span { Class = "text-xs text-foreground leading-relaxed", Children = [new UIText(tick >= selected.ActiveAtTick ? selected.Output : "Pending dispatch from lead orchestrator...")] },
                    ],
                },
            ],
        };

        var controls = new Div
        {
            Class = "flex items-center gap-2",
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        if (paused)
                        {
                            _paused.Value = false;
                            if (tick >= 4)
                            {
                                _tick.Value = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full ? 0 : 4;
                            }
                            else if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
                            {
                                _tick.Value = 4;
                            }
                            _announcement.Value = "Orchestration resumed.";
                        }
                        else
                        {
                            StopTimer();
                            _paused.Value = true;
                            _announcement.Value = "Orchestration paused.";
                        }
                    },
                    Children =
                    [
                        BlockParts.Glyph(paused ? ArcIcons.Play : ArcIcons.Pause, "size-3.5 mr-1"),
                        new UIText(paused ? "Resume" : "Pause"),
                    ],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        if (tick >= 4)
                        {
                            _tick.Value = 0;
                            _paused.Value = false;
                            _announcement.Value = "Restarted orchestration at step 0 of 4.";
                        }
                        else
                        {
                            int next = tick + 1;
                            _tick.Value = next;
                            _announcement.Value = $"Advanced orchestration to step {next} of 4.";
                        }
                    },
                    Children =
                    [
                        BlockParts.Glyph(tick >= 4 ? ArcIcons.RotateCcw : ArcIcons.ChevronRight, "size-3.5 mr-1"),
                        new UIText(tick >= 4 ? "Replay" : "Step"),
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-agent-orchestrator",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Agent orchestrator",
                    "Inspect live delegation, inter-agent messages, and each sub-agent's output.",
                    controls,
                    ArcIcons.Share2),
                new Div
                {
                    Class = "grid grid-cols-1 lg:grid-cols-3 gap-5 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "lg:col-span-2 flex flex-col gap-4",
                            Children =
                            [
                                topology,
                                new Div
                                {
                                    Class = "flex flex-col gap-2 border-t border-border-subtle pt-4",
                                    Children =
                                    [
                                        AiBlockParts.SectionHeading("Message log", $"{visibleLogs.Length} events"),
                                        new Div { Class = "flex flex-col gap-1.5", Children = logRows },
                                    ],
                                },
                            ],
                        },
                        detailPanel,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
