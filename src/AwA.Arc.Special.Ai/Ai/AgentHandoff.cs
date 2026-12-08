using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle stage of an <see cref="AgentHandoff"/> conversation.</summary>
public enum AgentHandoffStage
{
    Assistant,
    Transferring,
    Human,
    Resolved,
    Unavailable,
}

/// <summary>Sender role for a message in <see cref="AgentHandoff"/>.</summary>
public enum AgentHandoffSender
{
    User,
    Assistant,
    Human,
    System,
}

/// <summary>A single chat message inside <see cref="AgentHandoff"/>.</summary>
public sealed record AgentHandoffMessage(
    string Id,
    AgentHandoffSender Sender,
    string Author,
    string Text,
    string Timestamp);

/// <summary>Key-value metadata row inside the collapsible handoff summary.</summary>
public sealed record AgentHandoffSummaryField(
    string Label,
    string Value);

/// <summary>
/// Support conversation card showing an AI-to-human escalation: assistant chat thread,
/// expandable handoff context brief, live transfer state, human specialist join banner, and interactive composer.
/// </summary>
public sealed partial class AgentHandoff : Component
{
    private static readonly TimeSpan TransferDelay = TimeSpan.FromMilliseconds(1400);

    private static readonly AgentHandoffMessage[] s_defaultMessages =
    [
        new("m1", AgentHandoffSender.User, "You", "We were double-charged on invoice #INV-4821 after upgrading seats.", "10:14"),
        new("m2", AgentHandoffSender.Assistant, "Arc Support AI", "I checked invoice #INV-4821 and confirmed two $240 charges within 4 minutes. Refunds over $200 require a billing specialist—would you like me to hand this off with full context?", "10:14"),
    ];

    private static readonly AgentHandoffSummaryField[] s_defaultSummary =
    [
        new("Workspace", "Northwind Labs (Pro)"),
        new("Invoice", "#INV-4821 · $240 duplicate"),
        new("Verification", "Billing admin confirmed"),
        new("Priority", "High · Refund approval"),
    ];

    private readonly State<AgentHandoffStage> _stage = new(AgentHandoffStage.Assistant);
    private readonly State<bool> _summaryOpen = new(true);
    private readonly State<string> _draft = new("");
    private readonly State<List<AgentHandoffMessage>> _extraMessages = new(() => new List<AgentHandoffMessage>());
    private readonly State<bool> _initialized = new(false);

    private IDisposable? _timer;

    public AgentHandoffStage? Stage { get; set; }
    public string Title { get; set; } = "Billing Support";
    public string AssistantName { get; set; } = "Arc Support AI";
    public string AssistantModel { get; set; } = "claude-sonnet";
    public string HumanAgentName { get; set; } = "Elena Park";
    public string HumanAgentRole { get; set; } = "Billing Specialist";
    public string ReplyEstimate { get; set; } = "Usually replies in < 1 min";
    public IReadOnlyList<AgentHandoffMessage>? Messages { get; set; }
    public IReadOnlyList<AgentHandoffSummaryField>? SummaryFields { get; set; }
    public bool ShowsComposer { get; set; } = true;
    public bool AllowsRequestHuman { get; set; } = true;
    public string Placeholder { get; set; } = "Write a reply...";
    public Action<string>? OnSend { get; set; }
    public Action? OnHumanRequested { get; set; }
    public Action? OnCancelTransfer { get; set; }
    public Action<AgentHandoffStage>? OnStageChanged { get; set; }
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

    private void RequestHuman()
    {
        StopTimer();
        SetStage(AgentHandoffStage.Transferring);
        OnHumanRequested?.Invoke();

        if (Root?.Clock is { } clock)
        {
            _timer = clock.Schedule(TransferDelay, () =>
            {
                _timer = null;
                if (!IsMounted) return;
                SetStage(AgentHandoffStage.Human);
                var list = new List<AgentHandoffMessage>(_extraMessages.Peek())
                {
                    new(
                        ArcSpecialAiParts.NextId("hm"),
                        AgentHandoffSender.Human,
                        HumanAgentName,
                        "Hi! I reviewed the summary from Arc AI and issued the $240 refund for #INV-4821. You'll see it back on your card in 2–3 business days.",
                        "10:16"),
                };
                _extraMessages.Value = list;
            });
        }
    }

    private void SetStage(AgentHandoffStage next)
    {
        _stage.Value = next;
        OnStageChanged?.Invoke(next);
    }

    private void SendDraft(AgentHandoffStage currentStage)
    {
        string text = _draft.Peek().Trim();
        if (text.Length == 0) return;

        var list = new List<AgentHandoffMessage>(_extraMessages.Peek())
        {
            new(ArcSpecialAiParts.NextId("um"), AgentHandoffSender.User, "You", text, "Now"),
        };
        if (currentStage == AgentHandoffStage.Human)
        {
            list.Add(new(
                ArcSpecialAiParts.NextId("hr"),
                AgentHandoffSender.Human,
                HumanAgentName,
                "Got it—I've attached your confirmation receipt to the ticket as well.",
                "Now"));
        }
        _extraMessages.Value = list;
        _draft.Value = "";
        OnSend?.Invoke(text);
    }

    protected override Node Build()
    {
        var baseMessages = Messages is { Count: > 0 } m ? m : s_defaultMessages;
        var summary = SummaryFields is { Count: > 0 } s ? s : s_defaultSummary;
        var storedStage = _stage.Value;
        bool summaryOpen = _summaryOpen.Value;
        string draft = _draft.Value;
        var extra = _extraMessages.Value;

        UseEffect(() =>
        {
            if (!_initialized.Peek())
            {
                _initialized.Value = true;
                if (Stage.HasValue) _stage.Value = Stage.Value;
            }
            return null;
        });

        var activeStage = Stage ?? storedStage;

        // Header
        bool withHuman = activeStage is AgentHandoffStage.Human or AgentHandoffStage.Resolved;
        var header = new Div
        {
            Class = "flex items-center justify-between gap-3 border-b border-border-subtle pb-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0",
                    Children =
                    [
                        new Div
                        {
                            Class = ArcSpecialAiParts.Cn(
                                "flex size-8 shrink-0 items-center justify-center rounded-pill",
                                withHuman ? "bg-success-subtle text-success" : "bg-accent-subtle text-accent"),
                            Children = [ArcSpecialAiParts.Glyph(withHuman ? ArcIcons.User : ArcIcons.Sparkles, "size-4")],
                        },
                        new Div
                        {
                            Class = "flex min-w-0 flex-col",
                            Children =
                            [
                                new UIText(withHuman ? HumanAgentName : Title) { Class = "truncate text-sm font-semibold text-foreground" },
                                new UIText(withHuman ? HumanAgentRole : FormattableString.Invariant($"{AssistantName} · {AssistantModel}"))
                                {
                                    Class = "truncate text-[11px] text-muted",
                                },
                            ],
                        },
                    ],
                },
                new Span(StageBadge(activeStage))
                {
                    Class = ArcSpecialAiParts.Cn(
                        "inline-flex items-center gap-1.5 rounded-pill px-2.5 py-0.5 text-[11px] font-medium shrink-0",
                        activeStage switch
                        {
                            AgentHandoffStage.Human => "bg-success-subtle text-success",
                            AgentHandoffStage.Transferring => "bg-accent-subtle text-accent arc-ai-pulse",
                            AgentHandoffStage.Unavailable => "bg-danger-subtle text-danger",
                            _ => "bg-surface-muted text-secondary",
                        }),
                },
            ],
        };

        // Messages list
        var threadNodes = new NodeList(baseMessages.Count + extra.Count + 2);
        for (int i = 0; i < baseMessages.Count; i++)
        {
            threadNodes.Add(BuildMessage(baseMessages[i]));
        }

        // Handoff summary card once transfer starts
        if (activeStage != AgentHandoffStage.Assistant)
        {
            var fieldNodes = new NodeList(summary.Count);
            for (int i = 0; i < summary.Count; i++)
            {
                fieldNodes.Add(new Div
                {
                    Key = "sf-" + i.ToString(CultureInfo.InvariantCulture),
                    Class = "flex items-center justify-between gap-2 text-xs",
                    Children =
                    [
                        new UIText(summary[i].Label) { Class = "text-muted" },
                        new UIText(summary[i].Value) { Class = "font-medium text-foreground text-right" },
                    ],
                });
            }

            var toggleBtn = new UIButton
            {
                Class = "flex w-full items-center justify-between gap-2 border-0 bg-transparent p-0 text-left cursor-pointer",
                OnClick = _ => _summaryOpen.Value = !summaryOpen,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5 text-xs font-semibold text-foreground",
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(ArcIcons.Users, "size-3.5 text-accent"),
                            new UIText("Handoff summary passed to specialist"),
                        ],
                    },
                    ArcSpecialAiParts.Glyph(summaryOpen ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-3.5 text-muted"),
                ],
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["data-slot"] = "arc-agent-handoff-summary-toggle";

            var cardChildren = new NodeList { toggleBtn };
            if (summaryOpen)
            {
                cardChildren.Add(new Div { Class = "mt-2 flex flex-col gap-1.5 border-t border-border-subtle pt-2", Children = fieldNodes });
            }
            if (activeStage == AgentHandoffStage.Transferring)
            {
                var cancelBtn = new UIButton("Cancel transfer")
                {
                    Class = "mt-2 self-start rounded-control border border-border bg-surface px-2.5 py-1 text-[11px] font-medium text-secondary hover:bg-surface-muted cursor-pointer",
                    OnClick = _ =>
                    {
                        StopTimer();
                        SetStage(AgentHandoffStage.Assistant);
                        OnCancelTransfer?.Invoke();
                    },
                };
                cancelBtn.Attributes["type"] = "button";
                cancelBtn.Attributes["data-slot"] = "arc-agent-handoff-cancel";
                cardChildren.Add(new Div
                {
                    Class = "mt-2 flex items-center justify-between gap-2 text-[11px] text-muted",
                    Children =
                    [
                        new UIText(ReplyEstimate),
                        cancelBtn,
                    ],
                });
            }

            var summaryCard = new Div
            {
                Class = "flex flex-col rounded-panel border border-accent/25 bg-accent-subtle/40 px-3 py-2.5",
                Children = cardChildren,
            };
            summaryCard.Attributes["data-slot"] = "arc-agent-handoff-summary";
            threadNodes.Add(summaryCard);
        }

        for (int i = 0; i < extra.Count; i++)
        {
            threadNodes.Add(BuildMessage(extra[i]));
        }

        // Quick action banner while still with assistant
        var bodyChildren = new NodeList
        {
            header,
            new Div { Class = "flex flex-col gap-2.5", Children = threadNodes },
        };

        if (activeStage == AgentHandoffStage.Assistant && AllowsRequestHuman)
        {
            var escalateBtn = new UIButton
            {
                Class = "inline-flex items-center justify-center gap-1.5 rounded-control border border-accent/35 bg-accent-subtle px-3 py-2 text-xs font-medium text-accent hover:bg-accent hover:text-accent-foreground transition-colors cursor-pointer",
                OnClick = _ => RequestHuman(),
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Users, "size-3.5"),
                    new UIText("Transfer to human specialist"),
                    ArcSpecialAiParts.Glyph(ArcIcons.ArrowRight, "size-3.5"),
                ],
            };
            escalateBtn.Attributes["type"] = "button";
            escalateBtn.Attributes["data-slot"] = "arc-agent-handoff-transfer";
            bodyChildren.Add(escalateBtn);
        }

        if (ShowsComposer)
        {
            var input = new UIInput
            {
                Value = draft,
                Placeholder = Placeholder,
                Disabled = activeStage == AgentHandoffStage.Transferring,
                Class = "h-9 flex-1 rounded-control border border-border bg-surface-muted/40 px-3 text-xs text-foreground placeholder:text-muted outline-none focus:border-border-strong",
                OnInput = e => _draft.Value = e.Value,
                OnSubmit = _ => SendDraft(activeStage),
            };
            input.Attributes["data-slot"] = "arc-agent-handoff-input";

            var sendBtn = new UIButton
            {
                Disabled = string.IsNullOrWhiteSpace(draft) || activeStage == AgentHandoffStage.Transferring,
                Class = "inline-flex size-9 shrink-0 items-center justify-center rounded-control border-0 bg-accent text-accent-foreground hover:bg-accent-strong disabled:opacity-40 transition-colors cursor-pointer",
                OnClick = _ => SendDraft(activeStage),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Send, "size-3.5")],
            };
            sendBtn.Attributes["type"] = "button";
            sendBtn.Attributes["aria-label"] = "Send message";
            sendBtn.Attributes["data-slot"] = "arc-agent-handoff-send";

            bodyChildren.Add(new Div
            {
                Class = "flex items-center gap-2 border-t border-border-subtle pt-3",
                Children = [input, sendBtn],
            });
        }

        return ArcSpecialAiParts.Style(
            new Div { Children = bodyChildren },
            "arc-agent-handoff",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private static Div BuildMessage(AgentHandoffMessage msg)
    {
        bool isUser = msg.Sender == AgentHandoffSender.User;
        return new Div
        {
            Key = msg.Id,
            Class = ArcSpecialAiParts.Cn("flex flex-col gap-1", isUser ? "items-end" : "items-start"),
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 text-[10px] text-muted",
                    Children =
                    [
                        new UIText(msg.Author) { Class = "font-medium" },
                        new UIText(msg.Timestamp),
                    ],
                },
                new Div
                {
                    Class = ArcSpecialAiParts.Cn(
                        "max-w-[88%] rounded-panel px-3 py-2 text-xs leading-relaxed",
                        isUser
                            ? "bg-accent text-accent-foreground"
                            : msg.Sender == AgentHandoffSender.Human
                                ? "border border-success/30 bg-success-subtle/50 text-foreground"
                                : "border border-border-subtle bg-surface-muted/60 text-foreground"),
                    Children = [new UIText(msg.Text)],
                },
            ],
        };
    }

    private static string StageBadge(AgentHandoffStage s) => s switch
    {
        AgentHandoffStage.Assistant => "AI Assistant",
        AgentHandoffStage.Transferring => "Connecting...",
        AgentHandoffStage.Human => "Live specialist",
        AgentHandoffStage.Resolved => "Resolved",
        AgentHandoffStage.Unavailable => "Unavailable",
        _ => "AI Assistant",
    };
}
