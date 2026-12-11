using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Inbox message queued in <see cref="InboxTriage"/>.</summary>
public sealed record InboxTriageMessage(
    string Id,
    string Sender,
    string Role,
    string Subject,
    string Body,
    string TimeAgo,
    string Label,
    string? Assignee = null,
    bool IsUrgent = false);

/// <summary>Undo entry stored after a triage action in <see cref="InboxTriage"/>.</summary>
public sealed record InboxTriageUndo(InboxTriageMessage Message, int OriginalIndex, string ActionLabel);

/// <summary>
/// High-velocity inbox triage screen with a live unread <see cref="AnimatedCounter"/> rolling down toward inbox zero,
/// active message card with Archive, Snooze, Assign, and Label actions, bottom Undo bar for the last action,
/// and clickable triage queue list.
/// </summary>
public sealed partial class InboxTriage : Component
{
    private static readonly string[] Assignees = ["Nadia Chen", "Devon Brooks", "Sora Takahashi", "Liam Patel"];
    private static readonly string[] Labels = ["Product", "Billing", "Enterprise", "Bug", "Design"];

    private readonly State<List<InboxTriageMessage>> _queue = new(CreateDefaultQueue);
    private readonly State<int> _initialTotal = new(6);
    private readonly State<string?> _activeId = new("msg-1");
    private readonly State<InboxTriageUndo?> _lastUndo = new((InboxTriageUndo?)null);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Inbox triage";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var queue = _queue.Value;
        var active = queue.FirstOrDefault(m => string.Equals(m.Id, _activeId.Value, StringComparison.Ordinal))
            ?? (queue.Count > 0 ? queue[0] : null);
        int cleared = Math.Max(0, _initialTotal.Value - queue.Count);
        double progress = _initialTotal.Value > 0 ? cleared / (double)_initialTotal.Value : 1.0;

        var headerActions = new Div
        {
            Class = "flex items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 rounded-pill border border-border bg-surface-muted px-3 py-1 text-xs font-medium text-foreground",
                    Children =
                    [
                        new AnimatedCounter
                        {
                            Value = queue.Count,
                            Format = "N0",
                            Class = "font-semibold text-accent tabular-nums",
                        },
                        new UIText("remaining"),
                    ],
                },
                new Div
                {
                    Class = "w-28",
                    Children = [BlockParts.ProgressBar(progress, queue.Count == 0 ? "bg-success" : "bg-accent", "h-2")],
                },
            ],
        };

        Node body;
        if (active is null)
        {
            body = new Div
            {
                Class = "flex flex-col items-center justify-center gap-3 rounded-panel border border-border bg-surface-raised py-14 text-center",
                Children =
                [
                    new Div
                    {
                        Class = "flex size-12 items-center justify-center rounded-pill bg-success-subtle text-success",
                        Children = [BlockParts.Glyph(ArcIcons.CheckCheck, "size-6")],
                    },
                    new Div { Class = "text-lg font-semibold text-foreground", Children = [new UIText("Inbox zero reached")] },
                    new Div { Class = "text-xs text-secondary", Children = [new UIText("Every message in your queue has been archived or snoozed.")] },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => ResetQueue(),
                        Children = [BlockParts.Glyph(ArcIcons.RefreshCw, "size-3.5"), new UIText("Reload sample queue")],
                    },
                ],
            };
        }
        else
        {
            body = new Div
            {
                Class = "grid grid-cols-1 2xl:grid-cols-[310px_minmax(0,1fr)] gap-5 items-start",
                Children = [BuildQueueList(queue, active.Id), BuildActiveCard(active)],
            };
        }

        Node? footer = _lastUndo.Value is { } undo
            ? new Div
            {
                Class = "flex items-center justify-between gap-3 flex-wrap",
                Children =
                [
                    new Span
                    {
                        Class = "text-xs text-secondary",
                        Children = [new UIText(undo.ActionLabel + " \"" + undo.Message.Subject + "\"")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => PerformUndo(),
                        Children = [BlockParts.Glyph(ArcIcons.Undo2, "size-3.5"), new UIText("Undo")],
                    },
                ],
            }
            : null;

        var shell = new ScreenShell
        {
            Title = Title,
            Subtitle = "Archive, snooze, assign, or label messages on the way to inbox zero",
            Icon = ArcIcons.Inbox,
            Actions = headerActions,
            Footer = footer,
            Children = [body],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-inbox-triage", "w-full", Class, Rest);
    }

    private Div BuildQueueList(List<InboxTriageMessage> queue, string activeId)
    {
        var items = new NodeList();
        for (int i = 0; i < queue.Count; i++)
        {
            var msg = queue[i];
            string id = msg.Id;
            bool selected = string.Equals(id, activeId, StringComparison.Ordinal);

            var row = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-screen-tile flex w-full flex-col gap-1.5 rounded-panel border p-3 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected ? "border-accent bg-accent-subtle/30 shadow-resting" : "border-border bg-surface hover:border-border-strong"),
                OnClick = _ => _activeId.Value = id,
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
                                    new Avatar { Name = msg.Sender, Size = ControlSize.Small },
                                    new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(msg.Sender)] },
                                ],
                            },
                            new Span { Class = "text-[10px] text-muted shrink-0", Children = [new UIText(msg.TimeAgo)] },
                        ],
                    },
                    new Div { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(msg.Subject)] },
                    new Div
                    {
                        Class = "flex items-center gap-1.5 flex-wrap",
                        Children =
                        [
                            new Badge { Variant = msg.IsUrgent ? BadgeVariant.Danger : BadgeVariant.Default, Children = [new UIText(msg.Label)] },
                            !string.IsNullOrEmpty(msg.Assignee)
                                ? new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(msg.Assignee)] }
                                : new Span(),
                        ],
                    },
                ],
            };
            row.Attributes["type"] = "button";
            items.Add(row);
        }

        return new Div { Class = "flex flex-col gap-2", Children = items };
    }

    private Div BuildActiveCard(InboxTriageMessage msg) => new()
    {
        Class = "flex flex-col gap-4 rounded-panel border border-border bg-surface-raised p-5 shadow-resting",
        Children =
        [
            new Div
            {
                Class = "flex items-start justify-between gap-3 border-b border-border-subtle pb-4 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3",
                        Children =
                        [
                            new Avatar { Name = msg.Sender, Size = ControlSize.Medium, Status = PresenceStatus.Online },
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(msg.Sender)] },
                                    new Span { Class = "text-xs text-secondary", Children = [new UIText(msg.Role + " · " + msg.TimeAgo)] },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 flex-wrap",
                        Children =
                        [
                            new Badge { Variant = msg.IsUrgent ? BadgeVariant.Danger : BadgeVariant.Accent, Children = [new UIText(msg.Label)] },
                            !string.IsNullOrEmpty(msg.Assignee)
                                ? new Badge { Variant = BadgeVariant.Success, Children = [new UIText("Assigned: " + msg.Assignee)] }
                                : new Badge { Variant = BadgeVariant.Default, Children = [new UIText("Unassigned")] },
                        ],
                    },
                ],
            },
            new Div
            {
                Class = "flex flex-col gap-2",
                Children =
                [
                    new Div { Class = "text-lg font-semibold tracking-tight text-foreground", Children = [new UIText(msg.Subject)] },
                    new Div { Class = "text-sm text-secondary leading-relaxed", Children = [new UIText(msg.Body)] },
                ],
            },
            new Div
            {
                Class = "flex items-center justify-between gap-2 border-t border-border-subtle pt-4 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 flex-wrap",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ => DismissActive(msg, "Archived"),
                                Children = [BlockParts.Glyph(ArcIcons.Archive, "size-3.5"), new UIText("Archive")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => DismissActive(msg, "Snoozed until tomorrow"),
                                Children = [BlockParts.Glyph(ArcIcons.Clock, "size-3.5"), new UIText("Snooze")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => CycleAssignee(msg.Id),
                                Children = [BlockParts.Glyph(ArcIcons.User, "size-3.5"), new UIText("Assign")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => CycleLabel(msg.Id),
                                Children = [BlockParts.Glyph(ArcIcons.Tag, "size-3.5"), new UIText("Label")],
                            },
                        ],
                    },
                    new Span { Class = "text-[11px] text-muted", Children = [new UIText("Actions update live queue count")] },
                ],
            },
        ],
    };

    private void DismissActive(InboxTriageMessage msg, string verb)
    {
        var current = _queue.Peek();
        int idx = current.FindIndex(m => string.Equals(m.Id, msg.Id, StringComparison.Ordinal));
        if (idx < 0) return;
        var next = new List<InboxTriageMessage>(current);
        next.RemoveAt(idx);
        _lastUndo.Value = new InboxTriageUndo(msg, idx, verb);
        _queue.Value = next;
        _activeId.Value = next.Count > 0 ? next[Math.Min(idx, next.Count - 1)].Id : null;
        _announcement.Value = verb + " " + msg.Subject + ". " + next.Count.ToString(CultureInfo.InvariantCulture) + " remaining.";
    }

    private void CycleAssignee(string id)
    {
        string chosen = Assignees[0];
        _queue.Value = _queue.Peek().Select(m =>
        {
            if (!string.Equals(m.Id, id, StringComparison.Ordinal)) return m;
            int idx = m.Assignee is null ? -1 : Array.IndexOf(Assignees, m.Assignee);
            chosen = Assignees[(idx + 1) % Assignees.Length];
            return m with { Assignee = chosen };
        }).ToList();
        _announcement.Value = "Assigned message to " + chosen;
    }

    private void CycleLabel(string id)
    {
        string chosen = Labels[0];
        _queue.Value = _queue.Peek().Select(m =>
        {
            if (!string.Equals(m.Id, id, StringComparison.Ordinal)) return m;
            int idx = Array.IndexOf(Labels, m.Label);
            chosen = Labels[(idx + 1) % Labels.Length];
            return m with { Label = chosen };
        }).ToList();
        _announcement.Value = "Relabeled message as " + chosen;
    }

    private void PerformUndo()
    {
        var undo = _lastUndo.Peek();
        if (undo is null) return;
        var next = new List<InboxTriageMessage>(_queue.Peek());
        int insertIdx = Math.Clamp(undo.OriginalIndex, 0, next.Count);
        next.Insert(insertIdx, undo.Message);
        _queue.Value = next;
        _activeId.Value = undo.Message.Id;
        _lastUndo.Value = null;
        _announcement.Value = "Restored " + undo.Message.Subject + " to queue";
    }

    private void ResetQueue()
    {
        var fresh = CreateDefaultQueue();
        _queue.Value = fresh;
        _initialTotal.Value = fresh.Count;
        _activeId.Value = fresh[0].Id;
        _lastUndo.Value = null;
        _announcement.Value = "Reloaded sample triage queue";
    }

    private static List<InboxTriageMessage> CreateDefaultQueue() =>
    [
        new("msg-1", "Elena Vance", "VP Operations, Harbor & Pine", "Invoice #0041 tax exemption certificate",
            "Hi team — we attached our updated state tax exemption form for Q4 invoices. Could you confirm it is linked to our billing profile before Friday's run?",
            "4m ago", "Billing", IsUrgent: true),
        new("msg-2", "Marcus Reid", "Staff Engineer, Northstar", "SSO SAML metadata rotation window",
            "Our security team rotates the IdP signing certificate next Tuesday at 09:00 UTC. Do we need to upload the secondary cert ahead of time to avoid downtime?",
            "18m ago", "Enterprise"),
        new("msg-3", "Priya Nair", "Design Lead, Lumen Field", "Token export missing dark surface contrast",
            "When exporting the dark palette JSON from the theme studio, surface-raised resolves to the same value as surface. Repro steps included in our workspace.",
            "42m ago", "Bug", Assignee: "Nadia Chen", IsUrgent: true),
        new("msg-4", "Owen Gallagher", "Founder, Tallgrass", "Seat expansion for 12 seasonal contractors",
            "We are onboarding twelve collaborators for November and December. Can we add prorated monthly seats without changing our annual base agreement?",
            "1h ago", "Billing"),
        new("msg-5", "Mei-Ling Zhou", "Product Manager, Solstice", "Webhook delivery retry schedule",
            "Could you clarify the exponential backoff timing when our staging endpoint returns HTTP 503? We want to tune our alerting threshold accordingly.",
            "2h ago", "Product"),
        new("msg-6", "Rafael Ortiz", "Creative Director, Quarry", "Requesting early access to Blocks Screens",
            "Saw the preview of MonthCalendar and InvoiceStudio in the changelog. We would love to test them in our customer portal prototype this sprint.",
            "3h ago", "Design"),
    ];
}
