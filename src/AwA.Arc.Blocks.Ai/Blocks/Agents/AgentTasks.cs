using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Four-column agent task board (Queued, Running, Needs you, Done) with owner agent filter pills and a task run inspector panel.</summary>
public sealed partial class AgentTasks : Component
{
    private enum TaskLane { Queued, Running, NeedsYou, Done }

    private sealed record AgentTaskItem(
        string Id,
        string Title,
        string Agent,
        TaskLane Lane,
        double Progress,
        string? Question,
        string LastStep,
        string Elapsed);

    private readonly List<AgentTaskItem> _tasks =
    [
        new("tsk-1", "Backfill billing usage CSV for March", "Billing Bot", TaskLane.Queued, 0, null, "Waiting for warehouse read slot", "—"),
        new("tsk-2", "Generate localization keys for zh-CN docs", "Docs Curator", TaskLane.Queued, 0, null, "Queued behind PR #319", "—"),
        new("tsk-3", "Refactor GraphQL pagination cursors", "Repo Analyst", TaskLane.Running, 0.68, null, "Running 48 contract tests after cursor rewrite", "2m 14s"),
        new("tsk-4", "Re-index Q2 customer support tickets", "Docs Curator", TaskLane.Running, 0.42, null, "Embedding batch 14 of 33 (1,420 chunks)", "1m 08s"),
        new("tsk-5", "Approve production rollback window", "Release Copilot", TaskLane.NeedsYou, 0.85, "Should canary stay at 10% for another 15 minutes before promoting?", "Awaiting human reply before cluster rollout", "4m 30s"),
        new("tsk-6", "Audit unused Stripe coupon codes", "Billing Bot", TaskLane.Done, 1.0, null, "Archived 14 expired coupons and posted audit CSV", "54s"),
        new("tsk-7", "Triage nightly flaky UI snapshots", "Repo Analyst", TaskLane.Done, 1.0, null, "Isolated timing flake in ToastTests and opened PR #408", "3m 11s"),
    ];

    private readonly State<string> _agentFilter = new("All");
    private readonly State<string> _selectedId = new("tsk-5");
    private readonly State<string> _replyDraft = new("");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        string agentFilter = _agentFilter.Value;

        var agents = new[] { "All" }.Concat(_tasks.Select(t => t.Agent).Distinct(StringComparer.Ordinal)).ToArray();
        var visible = _tasks.Where(t => agentFilter == "All" || t.Agent == agentFilter).ToArray();
        var selected = visible.FirstOrDefault(t => t.Id == _selectedId.Value) ?? visible.FirstOrDefault() ?? _tasks[0];

        var filterPills = new NodeList();
        foreach (var ag in agents)
        {
            string a = ag;
            int cnt = a == "All" ? _tasks.Count : _tasks.Count(t => t.Agent == a);
            filterPills.Add(BlockParts.PillButton(a, agentFilter == a, () => _agentFilter.Value = a, cnt.ToString(CultureInfo.InvariantCulture)));
        }

        Div RenderColumn(string title, TaskLane lane, BlockStatusTone tone)
        {
            var items = visible.Where(t => t.Lane == lane).ToArray();
            var cards = new NodeList();
            foreach (var item in items)
            {
                bool active = item.Id == selected.Id;
                var cardBody = new NodeList
                {
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-[11px] font-medium text-muted", Children = [new UIText(item.Agent)] },
                            new Span { Class = "text-[10px] text-muted tabular-nums", Children = [new UIText(item.Elapsed)] },
                        ],
                    },
                    new Div { Class = "text-xs font-semibold text-foreground leading-snug", Children = [new UIText(item.Title)] },
                };

                if (lane == TaskLane.Running)
                {
                    cardBody.Add(BlockParts.ProgressBar(item.Progress, "bg-accent", "h-1.5"));
                }
                else if (!string.IsNullOrEmpty(item.Question))
                {
                    cardBody.Add(new Div
                    {
                        Class = "rounded-control border border-warning/30 bg-warning-subtle px-2 py-1.5 text-[11px] text-warning leading-snug",
                        Children = [new UIText(item.Question)],
                    });
                }

                var card = new UIButton
                {
                    Class = BlockParts.Cn(
                        "arc-ai-card flex flex-col gap-2 rounded-control border p-3 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        active ? "border-accent bg-accent-subtle/30" : "border-border bg-surface hover:border-border-strong"),
                    OnClick = _ => _selectedId.Value = item.Id,
                    Children = cardBody,
                };
                card.Attributes["type"] = "button";
                cards.Add(card);
            }

            return new Div
            {
                Class = "flex flex-col gap-2.5 rounded-panel border border-border-subtle bg-surface-muted/30 p-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 px-1",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new Span { Class = BlockParts.Cn("size-2 rounded-pill", BlockParts.ToneDotClass(tone)) },
                                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(title)] },
                                ],
                            },
                            new Span { Class = "rounded-pill bg-surface px-1.5 py-0.5 text-[10px] font-semibold text-secondary tabular-nums", Children = [new UIText(items.Length.ToString(CultureInfo.InvariantCulture))] },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-2", Children = cards },
                ],
            };
        }

        void MoveSelected(TaskLane nextLane, string stepNote)
        {
            int idx = _tasks.FindIndex(t => t.Id == selected.Id);
            if (idx < 0) return;
            _tasks[idx] = selected with
            {
                Lane = nextLane,
                Progress = nextLane == TaskLane.Done ? 1.0 : (nextLane == TaskLane.Running ? Math.Max(0.25, selected.Progress) : selected.Progress),
                Question = nextLane == TaskLane.NeedsYou ? selected.Question : null,
                LastStep = stepNote,
            };
            _replyDraft.Value = "";
            _announcement.Value = $"Moved {selected.Title} to {nextLane}.";
            _revision.Value = _revision.Peek() + 1;
        }

        var inspectorActions = new NodeList();
        if (selected.Lane == TaskLane.NeedsYou)
        {
            inspectorActions.Add(new Input
            {
                Value = _replyDraft.Value,
                ValueChanged = v => _replyDraft.Value = v,
                Placeholder = "Answer agent to unblock...",
                Size = ControlSize.Small,
                Class = "flex-1 min-w-[180px]",
            });
            inspectorActions.Add(new ArcButton
            {
                Variant = ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = _ =>
                {
                    string reply = string.IsNullOrWhiteSpace(_replyDraft.Peek()) ? "Proceed with promotion." : _replyDraft.Peek().Trim();
                    MoveSelected(TaskLane.Running, "Human replied: " + reply);
                },
                Children = [new UIText("Unblock & resume")],
            });
        }
        else if (selected.Lane != TaskLane.Done)
        {
            inspectorActions.Add(new ArcButton
            {
                Variant = ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = _ => MoveSelected(TaskLane.Done, "Marked complete from task inspector."),
                Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5 mr-1"), new UIText("Mark done")],
            });
        }
        else
        {
            inspectorActions.Add(new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ => MoveSelected(TaskLane.Queued, "Re-queued for fresh run."),
                Children = [BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5 mr-1"), new UIText("Re-run")],
            });
        }

        var inspector = new Div
        {
            Class = "flex flex-col gap-3 border-t border-border-subtle bg-surface-raised px-5 py-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-3 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 flex-wrap",
                            Children =
                            [
                                new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(selected.Agent)] },
                                new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(selected.Title)] },
                            ],
                        },
                        new Span { Class = "text-xs text-muted", Children = [new UIText("Latest: " + selected.LastStep)] },
                    ],
                },
                new Div { Class = "flex items-center gap-2 flex-wrap", Children = inspectorActions },
            ],
        };

        return BlockParts.Shell(
            "arc-block-agent-tasks",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Agent tasks",
                    "Track delegated agent work across stages and unblock items needing human input.",
                    new Badge
                    {
                        Variant = BadgeVariant.Warning,
                        ShowDot = true,
                        Children = [new UIText($"{_tasks.Count(t => t.Lane == TaskLane.NeedsYou)} needs you")],
                    },
                    ArcIcons.ListTodo),
                new Div
                {
                    Class = "flex items-center gap-2 flex-wrap border-b border-border-subtle bg-surface-muted/30 px-5 py-3",
                    Children = filterPills,
                },
                new Div
                {
                    Class = "grid grid-cols-1 md:grid-cols-2 xl:grid-cols-4 gap-3 p-5",
                    Children =
                    [
                        RenderColumn("Queued", TaskLane.Queued, BlockStatusTone.Neutral),
                        RenderColumn("Running", TaskLane.Running, BlockStatusTone.Accent),
                        RenderColumn("Needs you", TaskLane.NeedsYou, BlockStatusTone.Warning),
                        RenderColumn("Done", TaskLane.Done, BlockStatusTone.Success),
                    ],
                },
                inspector,
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
