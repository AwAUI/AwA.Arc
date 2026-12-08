using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special.Ai;

/// <summary>Origin channel of a support ticket in <see cref="TicketRouter"/>.</summary>
public enum TicketChannel
{
    Email,
    Chat,
    Messages,
    HelpDesk,
}

/// <summary>Classified intent of a <see cref="TicketMessage"/>.</summary>
public enum TicketIntent
{
    Billing,
    Refund,
    Bug,
    Feature,
    Question,
}

/// <summary>Classified customer sentiment of a <see cref="TicketMessage"/>.</summary>
public enum TicketSentiment
{
    Positive,
    Neutral,
    Negative,
}

/// <summary>Classifier output for a ticket.</summary>
public sealed record TicketClassification(TicketIntent Intent, TicketSentiment Sentiment, double Confidence);

/// <summary>Incoming support message queued for triage inside <see cref="TicketRouter"/>.</summary>
public sealed record TicketMessage(
    string Id,
    TicketChannel Channel,
    string Customer,
    string Company,
    string Subject,
    string Preview,
    TicketClassification Classification);

/// <summary>Destination team lane inside <see cref="TicketRouter"/>.</summary>
public sealed record TicketLane(string Id, string Label, string Assignee, bool IsReview = false);

/// <summary>A ticket that has been assigned to a lane.</summary>
public sealed record RoutedTicket(TicketMessage Ticket, string LaneId, bool NeedsReview);

/// <summary>
/// Real-time AI support ticket router with live classification chips, animated PaintSurface
/// routing connector lines to team lanes, and human review approval for low-confidence items.
/// </summary>
public sealed partial class TicketRouter : Component
{
    private static readonly TicketLane[] s_defaultLanes =
    [
        new("billing", "Billing", "Nadia K."),
        new("engineering", "Engineering", "Samir R."),
        new("success", "Customer Success", "Claire B."),
        new("review", "Needs Review", "Triage Lead", IsReview: true),
    ];

    private static readonly TicketMessage[] s_defaultTickets =
    [
        new("tk-101", TicketChannel.Email, "Liam Patel", "Northwind", "Duplicate charge on October invoice", "We noticed two identical $240 charges on our card statement this morning.", new(TicketIntent.Billing, TicketSentiment.Negative, 0.96)),
        new("tk-102", TicketChannel.Chat, "Sofia Rossi", "Verve Labs", "Webhook retries timing out after 5s", "Since v2.4 our order.created webhook returns 504 on cold workers.", new(TicketIntent.Bug, TicketSentiment.Negative, 0.93)),
        new("tk-103", TicketChannel.Messages, "Owen Kim", "Kestrel AI", "Can we export audit logs to S3?", "Looking for scheduled Parquet exports for our compliance team.", new(TicketIntent.Feature, TicketSentiment.Positive, 0.89)),
        new("tk-104", TicketChannel.HelpDesk, "Hannah Wu", "Fieldwork", "Credit note for prorated seat change", "Not sure whether to cancel the annual add-on or transfer seats to EU.", new(TicketIntent.Refund, TicketSentiment.Neutral, 0.64)),
    ];

    private readonly State<int> _queueIndex = new(0);
    private readonly State<bool> _paused = new(false);
    private readonly State<double> _pulse = new(0.5);
    private readonly State<IReadOnlyList<RoutedTicket>> _routed = new(new RoutedTicket[]
    {
        new(s_defaultTickets[0], "billing", false),
        new(s_defaultTickets[1], "engineering", false),
    });
    private IDisposable? _timer;

    public string Title { get; set; } = "AI Ticket Router";
    public string ModelName { get; set; } = "Arc Classifier v2";
    public IReadOnlyList<TicketLane>? Lanes { get; set; }
    public IReadOnlyList<TicketMessage>? Tickets { get; set; }
    public double ReviewThreshold { get; set; } = 0.78;
    public bool AutoPlay { get; set; } = true;
    public Action<RoutedTicket>? OnTicketRouted { get; set; }
    public Action<RoutedTicket>? OnReviewApproved { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var lanes = Lanes ?? s_defaultLanes;
        var tickets = Tickets ?? s_defaultTickets;
        bool paused = _paused.Value;
        bool fullMotion = tokens.MotionLevel == ArcMotionLevel.Full;
        bool running = AutoPlay && !paused && fullMotion && tickets.Count > 0;

        UseEffect(() =>
        {
            _timer?.Dispose();
            _timer = null;
            var clock = Root?.Clock;
            if (!running || clock is null) return null;

            void Tick()
            {
                double nextPulse = _pulse.Peek() + 0.14;
                if (nextPulse >= 1.0)
                {
                    RouteCurrent(tickets, lanes);
                    _pulse.Value = 0.0;
                }
                else
                {
                    _pulse.Value = nextPulse;
                }
                _timer = clock.Schedule(TimeSpan.FromMilliseconds(320), Tick);
            }

            _timer = clock.Schedule(TimeSpan.FromMilliseconds(320), Tick);
            return () =>
            {
                _timer?.Dispose();
                _timer = null;
            };
        }, running, tickets.Count, lanes.Count);

        var current = tickets.Count > 0 ? tickets[_queueIndex.Value % tickets.Count] : null;
        string targetLaneId = current is not null ? ResolveLane(current, lanes, ReviewThreshold) : "";
        int targetLaneIdx = IndexOfLane(lanes, targetLaneId);
        var routed = _routed.Value;

        var pauseBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-control border border-border-subtle bg-surface px-2.5 py-1 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _paused.Value = !_paused.Peek(),
            Children =
            [
                ArcSpecialAiParts.Glyph(paused ? ArcIcons.Play : ArcIcons.Pause, "size-3 shrink-0"),
                new UIText(paused ? "Resume" : "Pause"),
            ],
        };
        pauseBtn.Attributes["type"] = "button";
        pauseBtn.Attributes["data-slot"] = "arc-ticket-router-toggle";

        var stepBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-control bg-accent px-2.5 py-1 text-xs font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer",
            OnClick = _ => RouteCurrent(tickets, lanes),
            Children = [new UIText("Route next"), ArcSpecialAiParts.Glyph(ArcIcons.ArrowRight, "size-3 shrink-0")],
        };
        stepBtn.Attributes["type"] = "button";
        stepBtn.Attributes["data-slot"] = "arc-ticket-router-step";

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-4 shrink-0 text-accent"),
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new Div
                        {
                            Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[10px] font-medium text-muted",
                            Children = [new UIText(ModelName)],
                        },
                    ],
                },
                new Div { Class = "flex items-center gap-1.5", Children = [pauseBtn, stepBtn] },
            ],
        };

        var children = new NodeList(4) { header };

        if (current is not null)
        {
            int confPct = (int)Math.Round(current.Classification.Confidence * 100.0);
            bool lowConf = current.Classification.Confidence < ReviewThreshold;

            var card = new Div
            {
                Class = "flex flex-col gap-2 rounded-control border border-border bg-surface-muted/40 p-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(current.Customer + " · " + current.Company) { Class = "text-xs font-medium text-secondary" },
                            new UIText(current.Channel.ToString()) { Class = "rounded-pill bg-surface px-2 py-0.5 text-[10px] font-medium text-muted" },
                        ],
                    },
                    new UIText(current.Subject) { Class = "text-xs font-semibold text-foreground" },
                    new UIText(current.Preview) { Class = "truncate text-[11px] text-muted" },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1.5 pt-0.5",
                        Children =
                        [
                            TagPill(current.Classification.Intent.ToString(), "bg-accent-subtle text-accent"),
                            TagPill(current.Classification.Sentiment.ToString(), SentimentClass(current.Classification.Sentiment)),
                            TagPill(
                                FormattableString.Invariant($"{confPct}% confidence"),
                                lowConf ? "bg-warning-subtle text-warning" : "bg-success-subtle text-success"),
                        ],
                    },
                ],
            };
            card.Attributes["data-slot"] = "arc-ticket-router-incoming";
            children.Add(card);
        }

        const float flowW = 500f;
        const float flowH = 42f;
        float pulseVal = (float)_pulse.Value;
        int laneCount = Math.Max(1, lanes.Count);

        var connectors = new PaintSurface((dc, rect) => DrawConnectors(dc, rect, laneCount, targetLaneIdx, pulseVal, tokens))
        {
            Width = flowW,
            Height = flowH,
            Style = FormattableString.Invariant($"width: {flowW:0.##}px; height: {flowH:0.##}px;"),
            Class = "block w-full",
        };
        connectors.Attributes["data-slot"] = "arc-ticket-router-connectors";
        children.Add(connectors);

        var lanesGrid = new Div { Class = "grid grid-cols-2 gap-2 sm:grid-cols-4" };
        lanesGrid.Attributes["data-slot"] = "arc-ticket-router-lanes";

        for (int i = 0; i < lanes.Count; i++)
        {
            var lane = lanes[i];
            bool isTarget = i == targetLaneIdx;
            var laneTickets = TicketsInLane(routed, lane.Id);

            var laneCol = new Div
            {
                Class = ArcSpecialAiParts.Cn(
                    "flex flex-col gap-1.5 rounded-control border p-2.5 transition-colors",
                    isTarget ? "border-accent bg-accent-subtle/30" : "border-border-subtle bg-surface-muted/30"),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-1",
                        Children =
                        [
                            new UIText(lane.Label) { Class = "truncate text-xs font-semibold text-foreground" },
                            new UIText(laneTickets.Count.ToString(CultureInfo.InvariantCulture))
                            {
                                Class = "rounded-pill bg-surface px-1.5 py-0.5 text-[10px] font-semibold tabular-nums text-secondary",
                            },
                        ],
                    },
                    new UIText(lane.Assignee) { Class = "text-[10px] text-muted" },
                ],
            };

            int show = Math.Min(laneTickets.Count, 2);
            for (int k = 0; k < show; k++)
            {
                var rt = laneTickets[k];
                var itemRow = new Div
                {
                    Class = "flex items-center justify-between gap-1 rounded bg-surface px-2 py-1 text-[10px] text-secondary border border-border-subtle",
                    Children = [new UIText(rt.Ticket.Subject) { Class = "truncate" }],
                };
                if (rt.NeedsReview)
                {
                    var approveBtn = new UIButton
                    {
                        Class = "rounded bg-accent-subtle px-1.5 py-0.5 text-[10px] font-medium text-accent cursor-pointer shrink-0",
                        OnClick = _ => ApproveReview(rt),
                        Children = [new UIText("OK")],
                    };
                    approveBtn.Attributes["type"] = "button";
                    approveBtn.Attributes["data-slot"] = "arc-ticket-router-approve";
                    itemRow.Children.Add(approveBtn);
                }
                laneCol.Children.Add(itemRow);
            }
            lanesGrid.Children.Add(laneCol);
        }
        children.Add(lanesGrid);

        return ArcSpecialAiParts.Style(
            new Div { Children = children },
            "arc-ticket-router",
            "flex w-full max-w-[560px] flex-col gap-2.5 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void RouteCurrent(IReadOnlyList<TicketMessage> tickets, IReadOnlyList<TicketLane> lanes)
    {
        if (tickets.Count == 0 || lanes.Count == 0) return;
        int idx = _queueIndex.Peek() % tickets.Count;
        var ticket = tickets[idx];
        string laneId = ResolveLane(ticket, lanes, ReviewThreshold);
        bool review = ticket.Classification.Confidence < ReviewThreshold;

        var entry = new RoutedTicket(ticket, laneId, review);
        var next = new List<RoutedTicket> { entry };
        var existing = _routed.Peek();
        for (int i = 0; i < Math.Min(existing.Count, 11); i++) next.Add(existing[i]);
        _routed.Value = next;
        _queueIndex.Value = (idx + 1) % tickets.Count;
        OnTicketRouted?.Invoke(entry);
    }

    private void ApproveReview(RoutedTicket item)
    {
        var current = _routed.Peek();
        var next = new List<RoutedTicket>(current.Count);
        for (int i = 0; i < current.Count; i++)
        {
            if (ReferenceEquals(current[i], item))
            {
                var updated = item with { NeedsReview = false };
                next.Add(updated);
                OnReviewApproved?.Invoke(updated);
            }
            else
            {
                next.Add(current[i]);
            }
        }
        _routed.Value = next;
    }

    private static void DrawConnectors(DrawingContext dc, Rect rect, int laneCount, int targetIdx, float pulse, ArcDesignTokens tokens)
    {
        float startX = rect.Left + rect.Width * 0.5f;
        float startY = rect.Top + 2f;
        float endY = rect.Bottom - 2f;
        float midY = rect.Top + rect.Height * 0.52f;

        var baseStroke = new Stroke(1.25f, StrokeCap.Round, StrokeJoin.Round);
        var activeStroke = new Stroke(2f, StrokeCap.Round, StrokeJoin.Round);

        for (int i = 0; i < laneCount; i++)
        {
            float endX = rect.Left + rect.Width * ((i + 0.5f) / laneCount);
            var path = new PathBuilder();
            path.MoveTo(startX, startY);
            path.CubicTo(new Point(startX, midY), new Point(endX, midY), new Point(endX, endY));

            bool isTarget = i == targetIdx;
            Color color = isTarget ? tokens.Accent : ArcSpecialAiParts.WithAlpha(tokens.Border, 0.7f);
            dc.StrokePath(path.ToPath(), color, isTarget ? activeStroke : baseStroke);

            if (isTarget)
            {
                float t = Math.Clamp(pulse, 0f, 1f);
                float px = startX + (endX - startX) * t;
                float py = startY + (endY - startY) * t;
                ArcSpecialAiParts.DrawCircle(dc, px, py, 5.5f, ArcSpecialAiParts.WithAlpha(tokens.Accent, 0.25f));
                ArcSpecialAiParts.DrawCircle(dc, px, py, 3f, tokens.Accent);
            }
        }
    }

    private static Div TagPill(string text, string toneClass) => new()
    {
        Class = ArcSpecialAiParts.Cn("inline-flex items-center gap-1 rounded-pill px-2 py-0.5 text-[10px] font-medium", toneClass),
        Children = [ArcSpecialAiParts.Glyph(ArcIcons.Tag, "size-2.5 shrink-0"), new UIText(text)],
    };

    private static string SentimentClass(TicketSentiment sentiment) => sentiment switch
    {
        TicketSentiment.Positive => "bg-success-subtle text-success",
        TicketSentiment.Negative => "bg-danger-subtle text-danger",
        _ => "bg-surface-muted text-secondary",
    };

    private static string ResolveLane(TicketMessage ticket, IReadOnlyList<TicketLane> lanes, double threshold)
    {
        if (ticket.Classification.Confidence < threshold)
        {
            for (int i = 0; i < lanes.Count; i++)
            {
                if (lanes[i].IsReview) return lanes[i].Id;
            }
        }

        string preferred = ticket.Classification.Intent switch
        {
            TicketIntent.Billing or TicketIntent.Refund => "billing",
            TicketIntent.Bug => "engineering",
            _ => "success",
        };
        for (int i = 0; i < lanes.Count; i++)
        {
            if (string.Equals(lanes[i].Id, preferred, StringComparison.OrdinalIgnoreCase)) return lanes[i].Id;
        }
        return lanes.Count > 0 ? lanes[0].Id : "";
    }

    private static int IndexOfLane(IReadOnlyList<TicketLane> lanes, string laneId)
    {
        for (int i = 0; i < lanes.Count; i++)
        {
            if (string.Equals(lanes[i].Id, laneId, StringComparison.Ordinal)) return i;
        }
        return 0;
    }

    private static List<RoutedTicket> TicketsInLane(IReadOnlyList<RoutedTicket> routed, string laneId)
    {
        var list = new List<RoutedTicket>();
        for (int i = 0; i < routed.Count; i++)
        {
            if (string.Equals(routed[i].LaneId, laneId, StringComparison.Ordinal)) list.Add(routed[i]);
        }
        return list;
    }
}
