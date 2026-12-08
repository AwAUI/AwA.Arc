using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Processing status of <see cref="MeetingSummary"/>.</summary>
public enum MeetingSummaryStatus
{
    Summarizing = 0,
    Ready = 1,
    Error = 2,
}

/// <summary>Meeting participant displayed as an avatar chip.</summary>
public sealed record MeetingAttendee(string Id, string Name, string? Role = null);

/// <summary>Transcript quote backing a summary point, decision, or action item.</summary>
public sealed record MeetingSummaryQuote(string SpeakerId, string Timestamp, string Text);

/// <summary>One bullet in the summary or decisions list.</summary>
public sealed record MeetingSummaryPoint(string Id, string Text, MeetingSummaryQuote? Quote = null);

/// <summary>Action item extracted from the call with owner, due date, and completion flag.</summary>
public sealed record MeetingActionItem(
    string Id,
    string Text,
    string? OwnerId = null,
    string? Due = null,
    bool IsDone = false,
    MeetingSummaryQuote? Quote = null);

/// <summary>Structured summary payload for one meeting.</summary>
public sealed record MeetingSummaryData(
    string Title,
    string DateLabel,
    string DurationLabel,
    IReadOnlyList<MeetingAttendee> Attendees,
    IReadOnlyList<MeetingSummaryPoint> Summary,
    IReadOnlyList<MeetingSummaryPoint> Decisions,
    IReadOnlyList<MeetingActionItem> ActionItems);

/// <summary>
/// AI meeting summary card with attendees, summary bullets, key decisions, interactive action items
/// with checkboxes &amp; tracker export, and clickable transcript timestamp citations.
/// </summary>
public sealed partial class MeetingSummary : Component
{
    private static readonly MeetingSummaryData s_defaultMeeting = new(
        "Q3 Design System & SDK Sync",
        "Oct 29 · 10:00 AM",
        "32 min",
        [
            new("maya", "Maya Lin", "Design"),
            new("alex", "Alex Rivera", "Platform"),
            new("sam", "Sam Patel", "Product"),
        ],
        [
            new("sum-1", "Reviewed v2.4 component token coverage and confirmed dark-mode contrast meets AA across all AI cards.", new("maya", "04:18", "All 17 special AI cards passed AA contrast on both neutral and slate dark themes.")),
            new("sum-2", "Benchmarked AOT trimming size after migrating to source-generated serialization; binary shrank by 31%.", new("alex", "14:52", "Turning on IsAotCompatible cut the published API image down by roughly a third.")),
        ],
        [
            new("dec-1", "Freeze public component props by Friday and ship the preview NuGet package Monday morning.", new("sam", "21:05", "Let's lock the prop names Friday EOD so docs and demos stay in sync.")),
            new("dec-2", "Default all animated AI widgets to respect reduced-motion tokens automatically.", new("maya", "25:40", "If motion is reduced or off, every mascot and chart holds a clean resting pose.")),
        ],
        [
            new("act-1", "Publish updated interactive gallery snippets for Special.Ai", "maya", "Fri", false, new("maya", "27:10", "I'll push the updated gallery examples before noon Friday.")),
            new("act-2", "Run cross-platform AOT smoke tests on macOS and Linux", "alex", "Thu", true, new("alex", "28:34", "Linux x64 smoke suite is already green; running macOS next.")),
            new("act-3", "Draft changelog announcement for enterprise customers", "sam", "Mon", false, new("sam", "30:12", "I'll circulate the draft changelog right after the freeze.")),
        ]);

    private readonly State<MeetingSummaryStatus> _simStatus = new(MeetingSummaryStatus.Ready);
    private readonly State<string?> _expandedQuoteId = new((string?)null);
    private readonly State<int> _revision = new(0);
    private readonly Dictionary<string, bool> _doneOverrides = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _sentRefs = new(StringComparer.Ordinal);
    private IDisposable? _timer;
    private int _issueCounter = 410;

    /// <summary>Structured meeting notes; defaults to realistic sample notes when null.</summary>
    public MeetingSummaryData? Meeting { get; set; }

    /// <summary>Explicit status override. Leave null to let Regenerate animate summarizing.</summary>
    public MeetingSummaryStatus? Status { get; set; }

    /// <summary>Error message when status is <see cref="MeetingSummaryStatus.Error"/>.</summary>
    public string? ErrorText { get; set; }

    /// <summary>Model name shown in the footer.</summary>
    public string ModelName { get; set; } = "Claude Sonnet 4";

    /// <summary>Issue tracker target label shown on Send buttons.</summary>
    public string SendTargetName { get; set; } = "Linear";

    /// <summary>Invoked when an action item is checked or unchecked.</summary>
    public Action<MeetingActionItem, bool>? OnActionItemChanged { get; set; }

    /// <summary>Invoked when an action item is exported to the tracker.</summary>
    public Action<MeetingActionItem, string>? OnSendActionItem { get; set; }

    /// <summary>Invoked when the user clicks Regenerate.</summary>
    public Action? OnRegenerate { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void TriggerRegenerate()
    {
        OnRegenerate?.Invoke();
        if (Status is not null) return;

        _timer?.Dispose();
        _timer = null;
        _simStatus.Value = MeetingSummaryStatus.Summarizing;
        var clock = Root?.Clock;
        if (clock is null)
        {
            _simStatus.Value = MeetingSummaryStatus.Ready;
            return;
        }
        _timer = clock.Schedule(TimeSpan.FromMilliseconds(750), () =>
        {
            _timer = null;
            if (IsMounted) _simStatus.Value = MeetingSummaryStatus.Ready;
        });
    }

    private static string Initials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        string[] parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1) return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
        return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[^1][0]));
    }

    private static MeetingAttendee? FindAttendee(MeetingSummaryData data, string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < data.Attendees.Count; i++)
        {
            if (string.Equals(data.Attendees[i].Id, id, StringComparison.Ordinal)) return data.Attendees[i];
        }
        return null;
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        var data = Meeting ?? s_defaultMeeting;
        var status = Status ?? _simStatus.Value;
        string? expandedQuoteId = _expandedQuoteId.Value;

        var attendeeChips = new NodeList();
        for (int i = 0; i < data.Attendees.Count; i++)
        {
            var att = data.Attendees[i];
            attendeeChips.Add(new Div
            {
                Class = "inline-flex items-center gap-1.5 rounded-pill border border-border-subtle bg-surface-muted px-2 py-0.5 text-[11px] text-secondary",
                Children =
                [
                    new Span
                    {
                        Class = "inline-flex size-4 items-center justify-center rounded-pill bg-accent-subtle text-[9px] font-semibold text-accent",
                        Children = [new UIText(Initials(att.Name))],
                    },
                    new UIText(att.Name),
                ],
            });
        }

        var regenBtn = new UIButton
        {
            Disabled = status == MeetingSummaryStatus.Summarizing,
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground disabled:opacity-50 cursor-pointer",
            OnClick = _ => TriggerRegenerate(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.RefreshCw, "size-3 shrink-0"),
                new UIText(status == MeetingSummaryStatus.Summarizing ? "Summarizing..." : "Regenerate"),
            ],
        };
        regenBtn.Attributes["data-slot"] = "arc-meeting-summary-regenerate";

        var header = new Div
        {
            Class = "flex flex-col gap-2 border-b border-border-subtle pb-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-start justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText(data.Title) { Class = "text-sm font-semibold text-foreground" },
                                new UIText(FormattableString.Invariant($"{data.DateLabel} · {data.DurationLabel}")) { Class = "text-xs text-muted tabular-nums" },
                            ],
                        },
                        regenBtn,
                    ],
                },
                new Div { Class = "flex flex-wrap items-center gap-1.5", Children = attendeeChips },
            ],
        };

        Node body;
        if (status == MeetingSummaryStatus.Summarizing)
        {
            body = new Div
            {
                Class = "flex items-center gap-2 py-8 justify-center text-xs text-accent arc-ai-pulse",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-4 shrink-0"),
                    new UIText("Synthesizing transcript, decisions, and action items..."),
                ],
            };
        }
        else if (status == MeetingSummaryStatus.Error)
        {
            body = new Div
            {
                Class = "flex items-center gap-2 rounded-control bg-danger-subtle px-3 py-2.5 text-xs text-danger",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-4 shrink-0"),
                    new UIText(ErrorText ?? "Could not summarize transcript."),
                ],
            };
        }
        else
        {
            // Summary bullets
            var summaryNodes = new NodeList();
            foreach (var pt in data.Summary)
            {
                summaryNodes.Add(BuildPointRow(data, pt, expandedQuoteId));
            }

            // Decisions
            var decisionNodes = new NodeList();
            foreach (var pt in data.Decisions)
            {
                decisionNodes.Add(BuildPointRow(data, pt, expandedQuoteId));
            }

            // Action items
            var actionNodes = new NodeList();
            int doneCount = 0;
            foreach (var item in data.ActionItems)
            {
                bool isDone = _doneOverrides.TryGetValue(item.Id, out var ov) ? ov : item.IsDone;
                if (isDone) doneCount++;
                var owner = FindAttendee(data, item.OwnerId);
                bool hasSent = _sentRefs.TryGetValue(item.Id, out var sentRef);

                var checkBtn = new UIButton
                {
                    Class = ArcSpecialAiParts.Cn(
                        "mt-0.5 inline-flex size-4 shrink-0 items-center justify-center rounded border transition-colors cursor-pointer",
                        isDone ? "border-success bg-success text-accent-foreground" : "border-border-strong bg-background"),
                    OnClick = _ =>
                    {
                        bool next = !isDone;
                        _doneOverrides[item.Id] = next;
                        _revision.Value = _revision.Peek() + 1;
                        OnActionItemChanged?.Invoke(item, next);
                    },
                    Children = isDone ? [ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-3 shrink-0")] : [],
                };
                checkBtn.Attributes["data-slot"] = "arc-meeting-summary-action-toggle";

                var sendBtn = new UIButton
                {
                    Disabled = hasSent,
                    Class = ArcSpecialAiParts.Cn(
                        "inline-flex h-6 items-center gap-1 rounded-pill px-2 text-[11px] font-medium cursor-pointer",
                        hasSent
                            ? "bg-success-subtle text-success"
                            : "border border-border-subtle bg-surface-muted text-secondary hover:text-foreground"),
                    OnClick = _ =>
                    {
                        _issueCounter++;
                        string key = FormattableString.Invariant($"ARC-{_issueCounter}");
                        _sentRefs[item.Id] = key;
                        _revision.Value = _revision.Peek() + 1;
                        OnSendActionItem?.Invoke(item, key);
                    },
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(hasSent ? ArcIcons.Check : ArcIcons.Plus, "size-3 shrink-0"),
                        new UIText(hasSent ? sentRef! : SendTargetName),
                    ],
                };
                sendBtn.Attributes["data-slot"] = "arc-meeting-summary-send";

                var metaChildren = new NodeList();
                if (owner is not null)
                {
                    metaChildren.Add(new UIText(owner.Name) { Class = "text-[11px] text-muted" });
                }
                if (!string.IsNullOrEmpty(item.Due))
                {
                    metaChildren.Add(new Span
                    {
                        Class = "rounded-pill bg-surface-muted px-1.5 py-0.5 text-[10px] text-muted",
                        Children = [new UIText("Due " + item.Due)],
                    });
                }
                if (item.Quote is not null)
                {
                    metaChildren.Add(BuildQuoteButton(item.Id, item.Quote.Timestamp, expandedQuoteId));
                }

                var rowChildren = new NodeList
                {
                    new Div
                    {
                        Class = "flex items-start justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-start gap-2 min-w-0",
                                Children =
                                [
                                    checkBtn,
                                    new Div
                                    {
                                        Class = "flex flex-col gap-1",
                                        Children =
                                        [
                                            new UIText(item.Text)
                                            {
                                                Class = isDone ? "text-xs text-muted line-through" : "text-xs font-medium text-foreground",
                                            },
                                            new Div { Class = "flex flex-wrap items-center gap-1.5", Children = metaChildren },
                                        ],
                                    },
                                ],
                            },
                            sendBtn,
                        ],
                    },
                };

                if (item.Quote is not null && string.Equals(expandedQuoteId, item.Id, StringComparison.Ordinal))
                {
                    rowChildren.Add(BuildQuoteCard(data, item.Quote));
                }

                actionNodes.Add(new Div { Class = "flex flex-col gap-1.5 rounded-control border border-border-subtle bg-background/60 p-2.5", Children = rowChildren });
            }

            body = new Div
            {
                Class = "flex flex-col gap-3.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1.5",
                        Children =
                        [
                            new UIText("Summary") { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted" },
                            new Div { Class = "flex flex-col gap-2", Children = summaryNodes },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1.5",
                        Children =
                        [
                            new UIText("Decisions") { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted" },
                            new Div { Class = "flex flex-col gap-2", Children = decisionNodes },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between",
                                Children =
                                [
                                    new UIText("Action items") { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted" },
                                    new UIText(FormattableString.Invariant($"{doneCount}/{data.ActionItems.Count} done")) { Class = "text-[11px] text-muted tabular-nums" },
                                ],
                            },
                            new Div { Class = "flex flex-col gap-2", Children = actionNodes },
                        ],
                    },
                ],
            };
        }

        var footer = new Div
        {
            Class = "flex items-center justify-between border-t border-border-subtle pt-2.5 text-[11px] text-muted",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.FileText, "size-3.5 shrink-0"),
                        new UIText("Click any timestamp to inspect transcript quote"),
                    ],
                },
                new UIText(ModelName),
            ],
        };

        var root = new Div { Children = [header, body, footer] };
        return ArcSpecialAiParts.Style(
            root,
            "arc-meeting-summary",
            "flex w-full max-w-2xl flex-col gap-3.5 rounded-surface border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private Div BuildPointRow(MeetingSummaryData data, MeetingSummaryPoint pt, string? expandedQuoteId)
    {
        var lineChildren = new NodeList
        {
            new Span { Class = "mt-1.5 size-1.5 shrink-0 rounded-pill bg-accent" },
            new UIText(pt.Text) { Class = "flex-1 text-xs leading-relaxed text-foreground" },
        };
        if (pt.Quote is not null)
        {
            lineChildren.Add(BuildQuoteButton(pt.Id, pt.Quote.Timestamp, expandedQuoteId));
        }

        var children = new NodeList
        {
            new Div { Class = "flex items-start gap-2", Children = lineChildren },
        };
        if (pt.Quote is not null && string.Equals(expandedQuoteId, pt.Id, StringComparison.Ordinal))
        {
            children.Add(BuildQuoteCard(data, pt.Quote));
        }

        return new Div { Class = "flex flex-col gap-1.5", Children = children };
    }

    private UIButton BuildQuoteButton(string id, string timestamp, string? expandedQuoteId)
    {
        bool open = string.Equals(expandedQuoteId, id, StringComparison.Ordinal);
        var btn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "shrink-0 rounded-pill px-2 py-0.5 font-mono text-[10px] tabular-nums cursor-pointer",
                open ? "bg-accent text-accent-foreground" : "bg-surface-muted text-muted hover:text-foreground"),
            OnClick = _ => _expandedQuoteId.Value = open ? null : id,
            Children = [new UIText(timestamp)],
        };
        btn.Attributes["data-slot"] = "arc-meeting-summary-quote";
        return btn;
    }

    private static Div BuildQuoteCard(MeetingSummaryData data, MeetingSummaryQuote quote)
    {
        var speaker = FindAttendee(data, quote.SpeakerId);
        string byline = speaker is not null
            ? (speaker.Role is not null ? FormattableString.Invariant($"{speaker.Name} · {speaker.Role} · {quote.Timestamp}") : FormattableString.Invariant($"{speaker.Name} · {quote.Timestamp}"))
            : quote.Timestamp;
        return new Div
        {
            Class = "ml-3.5 rounded-control border-l-2 border-accent bg-surface-muted/70 px-3 py-2 flex flex-col gap-0.5",
            Children =
            [
                new UIText(byline) { Class = "text-[10px] font-medium text-muted" },
                new UIText("\"" + quote.Text + "\"") { Class = "text-xs italic text-secondary" },
            ],
        };
    }
}
