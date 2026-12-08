using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Queue of agent actions awaiting human approval with risk tiers, evidence facts, optional notes, and high-risk double confirmation.</summary>
public sealed partial class AgentApprovals : Component
{
    private enum RiskLevel { High, Medium, Low }
    private enum Decision { Pending, Approved, Denied }

    private sealed record ApprovalRequest(
        string Id,
        string AgentName,
        string ActionTitle,
        string Reason,
        RiskLevel Risk,
        string Target,
        string RequestedAt,
        (string Key, string Value)[] Facts);

    private static readonly ApprovalRequest[] s_initial =
    [
        new(
            "apr-1",
            "Release Copilot",
            "Promote build 4.18.2 to production cluster",
            "All 142 integration checks and canary latency gates passed for 30 minutes with 0.01% error rate.",
            RiskLevel.High,
            "prod-us-east-1 (12 replicas)",
            "2m ago",
            [("Canary p95", "41 ms (-6 ms)"), ("Error budget", "99.98% intact"), ("Rollback SHA", "c9a41f0")]),
        new(
            "apr-2",
            "Billing Watchdog",
            "Issue $420.00 prorated credit to Northwind Labs",
            "Customer experienced 18 minutes of webhook delivery failures during yesterday's ingress maintenance.",
            RiskLevel.Medium,
            "Stripe · inv_992841",
            "9m ago",
            [("Account ARR", "$48,000"), ("SLA credit rule", "10% monthly fee"), ("Ticket", "#SUP-4812")]),
        new(
            "apr-3",
            "Schema Steward",
            "Drop unused index idx_events_legacy_v1",
            "Index has zero scans over the last 45 days and consumes 14.8 GB of primary storage.",
            RiskLevel.High,
            "postgres-primary / public.events",
            "16m ago",
            [("Index size", "14.8 GB"), ("Scans (45d)", "0"), ("Lock mode", "CONCURRENTLY")]),
        new(
            "apr-4",
            "Docs Curator",
            "Open PR updating OAuth callback troubleshooting guide",
            "Three support threads this week cited an outdated redirect URI example in the quickstart.",
            RiskLevel.Low,
            "github / awaui-docs #319",
            "24m ago",
            [("Files changed", "2 markdown files"), ("Diff size", "+38 / -12 lines"), ("Reviewers", "@maya, @dev")]),
    ];

    private readonly State<string> _filter = new("Pending");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");
    private readonly Dictionary<string, Decision> _decisions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _notes = new(StringComparer.Ordinal);
    private readonly HashSet<string> _armedHighRisk = new(StringComparer.Ordinal);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        string filter = _filter.Value;

        Decision GetDecision(string id) => _decisions.TryGetValue(id, out var d) ? d : Decision.Pending;
        string GetNote(string id) => _notes.TryGetValue(id, out var n) ? n : "";

        int pendingCount = s_initial.Count(r => GetDecision(r.Id) == Decision.Pending);
        int highRiskPending = s_initial.Count(r => GetDecision(r.Id) == Decision.Pending && r.Risk == RiskLevel.High);
        int approvedCount = s_initial.Count(r => GetDecision(r.Id) == Decision.Approved);
        int deniedCount = s_initial.Count(r => GetDecision(r.Id) == Decision.Denied);

        var filtered = s_initial.Where(r => filter switch
        {
            "Pending" => GetDecision(r.Id) == Decision.Pending,
            "High risk" => r.Risk == RiskLevel.High && GetDecision(r.Id) == Decision.Pending,
            "Resolved" => GetDecision(r.Id) != Decision.Pending,
            _ => true,
        }).ToArray();

        void Decide(ApprovalRequest req, Decision decision)
        {
            _decisions[req.Id] = decision;
            _armedHighRisk.Remove(req.Id);
            _announcement.Value = $"{req.ActionTitle} marked {decision}.";
            _revision.Value = _revision.Peek() + 1;
        }

        var filterBar = new Div
        {
            Class = "flex items-center justify-between gap-3 flex-wrap border-b border-border-subtle bg-surface-muted/30 px-5 py-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 flex-wrap",
                    Children =
                    [
                        BlockParts.PillButton("Pending", filter == "Pending", () => _filter.Value = "Pending", pendingCount.ToString(CultureInfo.InvariantCulture)),
                        BlockParts.PillButton("High risk", filter == "High risk", () => _filter.Value = "High risk", highRiskPending.ToString(CultureInfo.InvariantCulture)),
                        BlockParts.PillButton("Resolved", filter == "Resolved", () => _filter.Value = "Resolved", (approvedCount + deniedCount).ToString(CultureInfo.InvariantCulture)),
                        BlockParts.PillButton("All", filter == "All", () => _filter.Value = "All", s_initial.Length.ToString(CultureInfo.InvariantCulture)),
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2 text-xs text-secondary",
                    Children =
                    [
                        new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText($"{approvedCount} approved")] },
                        new Badge { Variant = BadgeVariant.Danger, ShowDot = true, Children = [new UIText($"{deniedCount} denied")] },
                    ],
                },
            ],
        };

        var list = new NodeList();
        if (filtered.Length == 0)
        {
            list.Add(new Div
            {
                Class = "flex flex-col items-center justify-center gap-2 rounded-panel border border-dashed border-border py-10 text-center",
                Children =
                [
                    BlockParts.Glyph(ArcIcons.ShieldCheck, "size-7 text-success"),
                    new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Queue is clear")] },
                    new Div { Class = "text-xs text-secondary", Children = [new UIText("No agent approval requests match this filter.")] },
                ],
            });
        }
        else
        {
            foreach (var req in filtered)
            {
                var decision = GetDecision(req.Id);
                bool armed = _armedHighRisk.Contains(req.Id);
                var riskBadge = req.Risk switch
                {
                    RiskLevel.High => new Badge { Key = req.Id + "-risk", Variant = BadgeVariant.Danger, ShowDot = true, Children = [new UIText("High risk")] },
                    RiskLevel.Medium => new Badge { Key = req.Id + "-risk", Variant = BadgeVariant.Warning, ShowDot = true, Children = [new UIText("Medium risk")] },
                    _ => new Badge { Key = req.Id + "-risk", Variant = BadgeVariant.Default, ShowDot = true, Children = [new UIText("Low risk")] },
                };

                var factNodes = new NodeList();
                foreach (var (k, v) in req.Facts)
                {
                    factNodes.Add(new Div
                    {
                        Class = "flex flex-col gap-0.5 rounded-control border border-border-subtle bg-surface px-3 py-2",
                        Children =
                        [
                            new Span { Class = "text-[11px] text-muted", Children = [new UIText(k)] },
                            new Span { Class = "text-xs font-medium text-foreground tabular-nums", Children = [new UIText(v)] },
                        ],
                    });
                }

                var actionRow = new NodeList();
                if (decision == Decision.Pending)
                {
                    actionRow.Add(new Input
                    {
                        Key = req.Id + "-note",
                        Value = GetNote(req.Id),
                        ValueChanged = val =>
                        {
                            _notes[req.Id] = val;
                            _revision.Value = _revision.Peek() + 1;
                        },
                        Placeholder = "Optional audit note...",
                        Size = ControlSize.Small,
                        Class = "flex-1 min-w-[180px]",
                    });

                    actionRow.Add(new ArcButton
                    {
                        Key = req.Id + "-deny",
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => Decide(req, Decision.Denied),
                        Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5 mr-1"), new UIText("Deny")],
                    });

                    if (req.Risk == RiskLevel.High && !armed)
                    {
                        actionRow.Add(new ArcButton
                        {
                            Key = req.Id + "-arm",
                            Variant = ButtonVariant.Danger,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _armedHighRisk.Add(req.Id);
                                _announcement.Value = $"Confirm high-risk action: {req.ActionTitle}";
                                _revision.Value = _revision.Peek() + 1;
                            },
                            Children = [BlockParts.Glyph(ArcIcons.Shield, "size-3.5 mr-1"), new UIText("Review & Approve")],
                        });
                    }
                    else if (req.Risk == RiskLevel.High && armed)
                    {
                        actionRow.Add(new HoldToConfirm
                        {
                            Key = req.Id + "-hold",
                            Label = "Hold to approve",
                            ConfirmingLabel = "Authorizing...",
                            ConfirmedLabel = "Approved",
                            Variant = ButtonVariant.Danger,
                            Size = ControlSize.Small,
                            HoldDurationMs = 700,
                            OnConfirm = () => Decide(req, Decision.Approved),
                        });
                        actionRow.Add(new ArcButton
                        {
                            Key = req.Id + "-cancel",
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _armedHighRisk.Remove(req.Id);
                                _revision.Value = _revision.Peek() + 1;
                            },
                            Children = [new UIText("Cancel")],
                        });
                    }
                    else
                    {
                        actionRow.Add(new ArcButton
                        {
                            Key = req.Id + "-approve",
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ => Decide(req, Decision.Approved),
                            Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5 mr-1"), new UIText("Approve")],
                        });
                    }
                }
                else
                {
                    string savedNote = GetNote(req.Id);
                    actionRow.Add(new Div
                    {
                        Class = "flex flex-1 items-center justify-between gap-2 flex-wrap",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new Badge
                                    {
                                        Key = req.Id + "-status",
                                        Variant = decision == Decision.Approved ? BadgeVariant.Success : BadgeVariant.Danger,
                                        ShowDot = true,
                                        Children = [new UIText(decision == Decision.Approved ? "Approved" : "Denied")],
                                    },
                                    .. (string.IsNullOrWhiteSpace(savedNote)
                                        ? Array.Empty<Node>()
                                        : [new Span { Class = "text-xs text-secondary", Children = [new UIText("Note: " + savedNote)] }]),
                                ],
                            },
                            new ArcButton
                            {
                                Key = req.Id + "-undo",
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _decisions.Remove(req.Id);
                                    _announcement.Value = $"Reopened {req.ActionTitle}";
                                    _revision.Value = _revision.Peek() + 1;
                                },
                                Children = [BlockParts.Glyph(ArcIcons.Undo2, "size-3.5 mr-1"), new UIText("Undo")],
                            },
                        ],
                    });
                }

                list.Add(new Div
                {
                    Class = BlockParts.Cn(
                        "arc-ai-card flex flex-col gap-3 rounded-panel border p-4",
                        armed ? "border-danger bg-danger-subtle/20" : "border-border bg-surface-raised"),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-start justify-between gap-3 flex-wrap",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-1 min-w-0",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-center gap-2 flex-wrap",
                                            Children =
                                            [
                                                new Badge { Key = req.Id + "-agent", Variant = BadgeVariant.Outline, Children = [new UIText(req.AgentName)] },
                                                riskBadge,
                                                new Span { Class = "text-[11px] text-muted", Children = [new UIText($"{req.Target} · {req.RequestedAt}")] },
                                            ],
                                        },
                                        new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(req.ActionTitle)] },
                                        new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(req.Reason)] },
                                    ],
                                },
                            ],
                        },
                        new Div { Class = "grid grid-cols-1 sm:grid-cols-3 gap-2", Children = factNodes },
                        .. (armed
                            ? new Node[]
                            {
                                new Div
                                {
                                    Class = "flex items-center gap-2 rounded-control border border-danger/30 bg-danger-subtle px-3 py-2 text-xs text-danger",
                                    Children =
                                    [
                                        BlockParts.Glyph(ArcIcons.TriangleAlert, "size-4 shrink-0"),
                                        new UIText("High-risk production action. Hold the confirmation button to authorize execution."),
                                    ],
                                },
                            }
                            : Array.Empty<Node>()),
                        new Div { Class = "flex items-center gap-2 flex-wrap pt-1", Children = actionRow },
                    ],
                });
            }
        }

        return BlockParts.Shell(
            "arc-block-agent-approvals",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Agent approvals",
                    "Review sensitive actions requested by autonomous agents before execution.",
                    new Badge
                    {
                        Variant = pendingCount > 0 ? BadgeVariant.Warning : BadgeVariant.Success,
                        ShowDot = true,
                        Children = [new UIText(pendingCount > 0 ? $"{pendingCount} awaiting review" : "All reviewed")],
                    },
                    ArcIcons.ShieldCheck),
                filterBar,
                new Div { Class = "flex flex-col gap-3 p-5", Children = list },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
