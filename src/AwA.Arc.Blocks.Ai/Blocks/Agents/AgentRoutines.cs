using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Scheduled agent routines with plain-English cron cadence, outcome strip, pause/resume switch, Run now trigger, and expandable instructions &amp; history.</summary>
public sealed partial class AgentRoutines : Component
{
    private sealed record RoutineRun(string Time, bool Passed, string Duration, string Summary);
    private sealed record RoutineItem(
        string Id,
        string Name,
        string ScheduleWords,
        string CronExpr,
        string NextRun,
        string Instructions,
        bool[] Outcomes,
        RoutineRun[] History);

    private static readonly RoutineItem[] s_defaults =
    [
        new(
            "rt-1",
            "Morning Incident Digest",
            "Every weekday at 8:30 AM",
            "30 8 * * 1-5",
            "Tomorrow, 8:30 AM",
            "Aggregate overnight PagerDuty incidents, group related alerts, and post a 5-bullet briefing to #ops-daily.",
            [true, true, true, true, false, true, true, true],
            [
                new("Today 08:30", true, "14s", "Posted 3 overnight alerts (all auto-resolved)."),
                new("Yesterday 08:30", true, "16s", "Posted 1 latency spike summary."),
                new("Mon 08:30", false, "42s", "Timed out reading PagerDuty API; retried successfully."),
            ]),
        new(
            "rt-2",
            "Stale PR Nudge",
            "Every Tuesday & Thursday at 10:00 AM",
            "0 10 * * 2,4",
            "Thu, 10:00 AM",
            "Find pull requests older than 48h with passing CI and remind assigned reviewers with a 2-sentence diff summary.",
            [true, true, true, true, true, true, true, true],
            [
                new("Tue 10:00", true, "19s", "Nudged 4 reviewers across 3 repositories."),
                new("Last Thu 10:00", true, "12s", "Nudged 2 reviewers; 0 escalations."),
            ]),
        new(
            "rt-3",
            "Weekly Churn Signal Scan",
            "Every Sunday at 6:00 PM",
            "0 18 * * 0",
            "Sun, 6:00 PM",
            "Compare 14-day seat activity against 60-day baseline and open account health tasks for drops exceeding 25%.",
            [true, false, true, true, true, true, true, false],
            [
                new("Last Sun 18:00", false, "31s", "CRM rate limit hit at account #148."),
                new("2w ago", true, "24s", "Flagged 3 enterprise accounts for CSM outreach."),
            ]),
    ];

    private readonly State<string?> _expandedId = new("rt-1");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");
    private readonly Dictionary<string, bool> _enabled = new(StringComparer.Ordinal)
    {
        ["rt-1"] = true,
        ["rt-2"] = true,
        ["rt-3"] = false,
    };
    private readonly Dictionary<string, List<bool>> _outcomes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<RoutineRun>> _history = new(StringComparer.Ordinal);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        string? expandedId = _expandedId.Value;

        List<bool> GetOutcomes(RoutineItem r)
        {
            if (!_outcomes.TryGetValue(r.Id, out var list))
            {
                list = [.. r.Outcomes];
                _outcomes[r.Id] = list;
            }
            return list;
        }

        List<RoutineRun> GetHistory(RoutineItem r)
        {
            if (!_history.TryGetValue(r.Id, out var list))
            {
                list = [.. r.History];
                _history[r.Id] = list;
            }
            return list;
        }

        int activeCount = _enabled.Values.Count(v => v);
        var rows = new NodeList();
        foreach (var rt in s_defaults)
        {
            bool isOn = _enabled.TryGetValue(rt.Id, out var e) && e;
            bool expanded = expandedId == rt.Id;
            var dots = GetOutcomes(rt);
            var runs = GetHistory(rt);

            var dotNodes = new NodeList();
            foreach (bool ok in dots.TakeLast(8))
            {
                dotNodes.Add(new Span
                {
                    Class = BlockParts.Cn("size-2 rounded-pill", ok ? "bg-success" : "bg-danger"),
                });
            }

            var cardChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-3 flex-wrap",
                    Children =
                    [
                        new UIButton
                        {
                            Class = "flex flex-1 items-center gap-3 text-left min-w-0 cursor-pointer outline-none",
                            OnClick = _ => _expandedId.Value = expanded ? null : rt.Id,
                            Children =
                            [
                                BlockParts.Glyph(expanded ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-4 text-muted shrink-0"),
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
                                                new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(rt.Name)] },
                                                new Badge
                                                {
                                                    Key = rt.Id + "-status",
                                                    Variant = isOn ? BadgeVariant.Success : BadgeVariant.Default,
                                                    ShowDot = true,
                                                    Children = [new UIText(isOn ? "Active" : "Paused")],
                                                },
                                            ],
                                        },
                                        new Div
                                        {
                                            Class = "text-xs text-secondary",
                                            Children = [new UIText($"{rt.ScheduleWords} · Next: {(isOn ? rt.NextRun : "Paused")}")],
                                        },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-3 shrink-0 flex-wrap",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-1 rounded-pill border border-border-subtle bg-surface px-2.5 py-1",
                                    Children = dotNodes,
                                },
                                new ArcButton
                                {
                                    Key = rt.Id + "-run",
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    OnClick = _ =>
                                    {
                                        dots.Add(true);
                                        runs.Insert(0, new("Just now", true, "11s", "Manual run completed with 0 warnings."));
                                        _expandedId.Value = rt.Id;
                                        _announcement.Value = $"Triggered {rt.Name} manually.";
                                        _revision.Value = _revision.Peek() + 1;
                                    },
                                    Children = [BlockParts.Glyph(ArcIcons.Play, "size-3 mr-1"), new UIText("Run now")],
                                },
                                new Switch
                                {
                                    Key = rt.Id + "-sw",
                                    Checked = isOn,
                                    CheckedChanged = val =>
                                    {
                                        _enabled[rt.Id] = val;
                                        _announcement.Value = $"{rt.Name} {(val ? "resumed" : "paused")}.";
                                        _revision.Value = _revision.Peek() + 1;
                                    },
                                },
                            ],
                        },
                    ],
                },
            };

            if (expanded)
            {
                var histRows = new NodeList();
                foreach (var run in runs.Take(4))
                {
                    histRows.Add(new Div
                    {
                        Class = "flex items-center justify-between gap-3 rounded-control border border-border-subtle bg-surface px-3 py-2 text-xs",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 min-w-0",
                                Children =
                                [
                                    new Span { Class = BlockParts.Cn("size-2 rounded-pill shrink-0", run.Passed ? "bg-success" : "bg-danger") },
                                    new Span { Class = "font-medium text-foreground shrink-0", Children = [new UIText(run.Time)] },
                                    new Span { Class = "text-secondary truncate", Children = [new UIText(run.Summary)] },
                                ],
                            },
                            new Span { Class = "text-[11px] text-muted tabular-nums shrink-0", Children = [new UIText(run.Duration)] },
                        ],
                    });
                }

                cardChildren.Add(new Div
                {
                    Class = "flex flex-col gap-3 border-t border-border-subtle pt-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-1",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Instructions", rt.CronExpr),
                                new Div { Class = "rounded-control border border-border-subtle bg-surface px-3 py-2 text-xs text-secondary leading-relaxed", Children = [new UIText(rt.Instructions)] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-1.5",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Recent run history", $"{runs.Count} recorded"),
                                new Div { Class = "flex flex-col gap-1.5", Children = histRows },
                            ],
                        },
                    ],
                });
            }

            rows.Add(new Div
            {
                Class = "arc-ai-card flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                Children = cardChildren,
            });
        }

        return BlockParts.Shell(
            "arc-block-agent-routines",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Agent routines",
                    "Scheduled autonomous workflows with outcome telemetry and on-demand execution.",
                    new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText($"{activeCount} of {s_defaults.Length} active")] },
                    ArcIcons.CalendarCheck),
                new Div { Class = "flex flex-col gap-3 p-5", Children = rows },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
