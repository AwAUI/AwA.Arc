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

/// <summary>Voice tone for <see cref="ReplyDraft"/>.</summary>
public enum ReplyDraftTone
{
    Friendly,
    Concise,
    Formal,
}

/// <summary>Length target for <see cref="ReplyDraft"/>.</summary>
public enum ReplyDraftLength
{
    Short,
    Medium,
    Long,
}

/// <summary>Generation status of <see cref="ReplyDraft"/>.</summary>
public enum ReplyDraftStatus
{
    Idle,
    Streaming,
    Ready,
    Inserted,
}

/// <summary>Incoming message that <see cref="ReplyDraft"/> composes a reply to.</summary>
public sealed record ReplyDraftMessage(
    string FromName,
    string Subject,
    string Body,
    string? FromEmail = null,
    string? ReceivedLabel = null);

/// <summary>Quick-reply intent chip for <see cref="ReplyDraft"/>.</summary>
public sealed record ReplyDraftSuggestion(string Id, string Label);

/// <summary>
/// AI email/message reply composer with incoming context card, quick-reply intent chips,
/// tone &amp; length controls, paced word streaming, editable draft box, and Insert/Copy actions.
/// </summary>
public sealed partial class ReplyDraft : Component
{
    private static readonly ReplyDraftTone[] s_tones = [ReplyDraftTone.Friendly, ReplyDraftTone.Concise, ReplyDraftTone.Formal];
    private static readonly ReplyDraftLength[] s_lengths = [ReplyDraftLength.Short, ReplyDraftLength.Medium, ReplyDraftLength.Long];

    private static readonly ReplyDraftMessage s_defaultMessage = new(
        "Maya Chen",
        "Q4 design review schedule",
        "Hi team, could we lock in Thursday at 2:00 PM for the Q4 design review? Let me know if you want to walk through the mobile navigation prototypes first.",
        "maya@arcstudio.dev",
        "10:24 AM");

    private static readonly ReplyDraftSuggestion[] s_defaultSuggestions =
    [
        new("confirm", "Sounds good"),
        new("reschedule", "Propose Friday"),
        new("agenda", "Confirm agenda"),
    ];

    private readonly State<string?> _selectedId = new((string?)null);
    private readonly State<ReplyDraftTone> _tone = new(ReplyDraftTone.Friendly);
    private readonly State<ReplyDraftLength> _length = new(ReplyDraftLength.Medium);
    private readonly State<ReplyDraftStatus> _status = new(ReplyDraftStatus.Ready);
    private readonly State<string?> _draft = new((string?)null);
    private readonly State<bool> _copied = new(false);
    private IDisposable? _timer;

    public ReplyDraftMessage? Message { get; set; }
    public IReadOnlyList<ReplyDraftSuggestion>? Suggestions { get; set; }
    public string ModelName { get; set; } = "Arc Writer";
    public Func<string, ReplyDraftTone, ReplyDraftLength, string>? DraftBuilder { get; set; }
    public Action<string>? OnInsert { get; set; }
    public Action<string>? OnCopy { get; set; }
    public Action<ReplyDraftTone>? OnToneChanged { get; set; }
    public Action<ReplyDraftLength>? OnLengthChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var message = Message ?? s_defaultMessage;
        var suggestions = Suggestions ?? s_defaultSuggestions;
        string selectedId = _selectedId.Value ?? (suggestions.Count > 0 ? suggestions[0].Id : "confirm");
        var tone = _tone.Value;
        var length = _length.Value;
        var status = _status.Value;
        bool copied = _copied.Value;
        string draftText = _draft.Value ?? ComposeText(selectedId, tone, length, message);

        var header = new Div
        {
            Class = "flex items-start justify-between gap-3 border-b border-border-subtle pb-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex size-8 shrink-0 items-center justify-center rounded-pill bg-accent-subtle text-xs font-semibold text-accent",
                            Children = [new UIText(Initials(message.FromName))],
                        },
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText(message.Subject) { Class = "truncate text-sm font-semibold text-foreground" },
                                new UIText(string.IsNullOrEmpty(message.FromEmail) ? message.FromName : message.FromName + " · " + message.FromEmail)
                                {
                                    Class = "truncate text-xs text-muted",
                                },
                            ],
                        },
                    ],
                },
                new UIText(message.ReceivedLabel ?? "Just now") { Class = "text-[11px] text-muted shrink-0" },
            ],
        };

        var quoteBox = new Div
        {
            Class = "rounded-control bg-surface-muted/50 px-3 py-2.5 text-xs leading-relaxed text-secondary",
            Children = [new UIText(message.Body)],
        };

        var chipsRow = new Div { Class = "flex flex-wrap items-center gap-1.5" };
        chipsRow.Attributes["data-slot"] = "arc-reply-draft-suggestions";
        for (int i = 0; i < suggestions.Count; i++)
        {
            var s = suggestions[i];
            bool active = string.Equals(s.Id, selectedId, StringComparison.Ordinal);
            var chip = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex items-center gap-1.5 rounded-pill border px-2.5 py-1 text-xs font-medium transition-colors cursor-pointer",
                    active
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border-subtle bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    _selectedId.Value = s.Id;
                    StreamDraft(s.Id, _tone.Peek(), _length.Peek(), message);
                },
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Reply, "size-3 shrink-0"),
                    new UIText(s.Label),
                ],
            };
            chip.Attributes["type"] = "button";
            chip.Attributes["aria-pressed"] = active ? "true" : "false";
            chipsRow.Children.Add(chip);
        }

        var controlsRow = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                BuildToneGroup(tone, message),
                BuildLengthGroup(length, message),
            ],
        };

        var editor = new TextArea
        {
            Value = draftText,
            Placeholder = "Write or refine your reply...",
            Class = "min-h-[96px] w-full rounded-control border border-border bg-surface p-3 text-xs leading-relaxed text-foreground placeholder:text-muted outline-none focus:border-accent",
            OnInput = e =>
            {
                _draft.Value = e.Value;
                if (_status.Peek() == ReplyDraftStatus.Inserted) _status.Value = ReplyDraftStatus.Ready;
            },
        };
        editor.Attributes["data-slot"] = "arc-reply-draft-editor";

        var regenBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-control border border-border-subtle bg-surface px-2.5 py-1.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
            OnClick = _ => StreamDraft(selectedId, _tone.Peek(), _length.Peek(), message),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.RefreshCw, "size-3.5 shrink-0"),
                new UIText("Regenerate"),
            ],
        };
        regenBtn.Attributes["type"] = "button";
        regenBtn.Attributes["data-slot"] = "arc-reply-draft-regenerate";

        var copyBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-control border border-border-subtle bg-surface px-2.5 py-1.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
            OnClick = _ =>
            {
                string current = _draft.Peek() ?? draftText;
                _copied.Value = true;
                OnCopy?.Invoke(current);
                _timer?.Dispose();
                _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(1600), () => _copied.Value = false);
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(copied ? ArcIcons.Check : ArcIcons.Copy, "size-3.5 shrink-0"),
                new UIText(copied ? "Copied" : "Copy"),
            ],
        };
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["data-slot"] = "arc-reply-draft-copy";

        var insertBtn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "inline-flex items-center gap-1.5 rounded-control px-3 py-1.5 text-xs font-medium transition-colors cursor-pointer",
                status == ReplyDraftStatus.Inserted
                    ? "bg-success-subtle text-success"
                    : "bg-accent text-accent-foreground hover:bg-accent-strong"),
            OnClick = _ =>
            {
                _status.Value = ReplyDraftStatus.Inserted;
                OnInsert?.Invoke(_draft.Peek() ?? draftText);
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(status == ReplyDraftStatus.Inserted ? ArcIcons.Check : ArcIcons.Send, "size-3.5 shrink-0"),
                new UIText(status == ReplyDraftStatus.Inserted ? "Inserted" : "Insert reply"),
            ],
        };
        insertBtn.Attributes["type"] = "button";
        insertBtn.Attributes["data-slot"] = "arc-reply-draft-insert";

        string statusLabel = status switch
        {
            ReplyDraftStatus.Streaming => "Drafting with " + ModelName + "...",
            ReplyDraftStatus.Inserted => "Inserted into composer",
            _ => "Drafted by " + ModelName,
        };

        var footer = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 pt-1",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 text-[11px] text-muted",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, ArcSpecialAiParts.Cn("size-3.5 shrink-0 text-accent", status == ReplyDraftStatus.Streaming ? "arc-ai-pulse" : null)),
                        new UIText(statusLabel),
                    ],
                },
                new Div { Class = "flex items-center gap-1.5", Children = [regenBtn, copyBtn, insertBtn] },
            ],
        };

        return ArcSpecialAiParts.Style(
            new Div { Children = [header, quoteBox, chipsRow, controlsRow, editor, footer] },
            "arc-reply-draft",
            "flex w-full max-w-[520px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private Div BuildToneGroup(ReplyDraftTone current, ReplyDraftMessage message)
    {
        var group = new Div { Class = "inline-flex items-center rounded-control border border-border-subtle bg-surface-muted/50 p-0.5" };
        group.Attributes["data-slot"] = "arc-reply-draft-tone";
        for (int i = 0; i < s_tones.Length; i++)
        {
            var t = s_tones[i];
            bool active = t == current;
            var btn = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "rounded-control px-2 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                    active ? "bg-surface text-foreground shadow-resting" : "text-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    _tone.Value = t;
                    OnToneChanged?.Invoke(t);
                    StreamDraft(_selectedId.Peek() ?? "confirm", t, _length.Peek(), message);
                },
                Children = [new UIText(t.ToString())],
            };
            btn.Attributes["type"] = "button";
            group.Children.Add(btn);
        }
        return group;
    }

    private Div BuildLengthGroup(ReplyDraftLength current, ReplyDraftMessage message)
    {
        var group = new Div { Class = "inline-flex items-center rounded-control border border-border-subtle bg-surface-muted/50 p-0.5" };
        group.Attributes["data-slot"] = "arc-reply-draft-length";
        for (int i = 0; i < s_lengths.Length; i++)
        {
            var len = s_lengths[i];
            bool active = len == current;
            var btn = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "rounded-control px-2 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                    active ? "bg-surface text-foreground shadow-resting" : "text-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    _length.Value = len;
                    OnLengthChanged?.Invoke(len);
                    StreamDraft(_selectedId.Peek() ?? "confirm", _tone.Peek(), len, message);
                },
                Children = [new UIText(len.ToString())],
            };
            btn.Attributes["type"] = "button";
            group.Children.Add(btn);
        }
        return group;
    }

    private void StreamDraft(string intentId, ReplyDraftTone tone, ReplyDraftLength length, ReplyDraftMessage message)
    {
        string target = ComposeText(intentId, tone, length, message);
        _timer?.Dispose();
        _timer = null;

        var clock = Root?.Clock;
        if (clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _draft.Value = target;
            _status.Value = ReplyDraftStatus.Ready;
            return;
        }

        string[] words = target.Split(' ');
        int index = 0;
        _status.Value = ReplyDraftStatus.Streaming;
        _draft.Value = "";

        void Tick()
        {
            index = Math.Min(words.Length, index + 3);
            _draft.Value = string.Join(' ', words, 0, index);
            if (index >= words.Length)
            {
                _status.Value = ReplyDraftStatus.Ready;
                _timer = null;
                return;
            }
            _timer = clock.Schedule(TimeSpan.FromMilliseconds(32), Tick);
        }

        _timer = clock.Schedule(TimeSpan.FromMilliseconds(32), Tick);
    }

    private string ComposeText(string intentId, ReplyDraftTone tone, ReplyDraftLength length, ReplyDraftMessage message)
    {
        if (DraftBuilder is not null) return DraftBuilder(intentId, tone, length);

        string firstName = message.FromName.Split(' ', StringSplitOptions.RemoveEmptyEntries) is { Length: > 0 } parts
            ? parts[0]
            : "there";

        string opening = tone switch
        {
            ReplyDraftTone.Formal => "Dear " + firstName + ",",
            ReplyDraftTone.Concise => firstName + ",",
            _ => "Hi " + firstName + ",",
        };

        string core = intentId switch
        {
            "reschedule" => "Thursday at 2:00 PM is tight on my end. Could we move the review to Friday at 10:30 AM instead?",
            "agenda" => "Thursday at 2:00 PM works well. Starting with the mobile navigation prototypes sounds ideal so we have time for edge cases.",
            _ => "Thursday at 2:00 PM works great for me. Walking through the mobile navigation prototypes first makes a lot of sense.",
        };

        string extra = length switch
        {
            ReplyDraftLength.Short => "",
            ReplyDraftLength.Long => " I will share the updated Figma links and open questions ahead of the call so everyone can review asynchronously before we meet.",
            _ => " I will bring the latest prototype notes.",
        };

        string closing = tone switch
        {
            ReplyDraftTone.Formal => "\n\nBest regards,",
            ReplyDraftTone.Concise => "",
            _ => "\n\nThanks!",
        };

        return opening + " " + core + extra + closing;
    }

    private static string Initials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        int space = name.IndexOf(' ', StringComparison.Ordinal);
        return space > 0 && space + 1 < name.Length
            ? string.Concat(char.ToUpperInvariant(name[0]), char.ToUpperInvariant(name[space + 1]))
            : new string(char.ToUpperInvariant(name[0]), 1);
    }
}
