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

/// <summary>Active mode of <see cref="AiCommandPalette"/>.</summary>
public enum AiCommandPaletteMode
{
    Search,
    Ask,
}

/// <summary>Searchable command or navigation entry inside <see cref="AiCommandPalette"/>.</summary>
public sealed record AiCommandPaletteItem(
    string Id,
    string Label,
    string Group,
    string? Meta = null,
    string? Shortcut = null,
    string? Keywords = null);

/// <summary>Cited documentation or workspace source attached to an AI answer.</summary>
public sealed record AiCommandPaletteSource(
    string Title,
    string Section);

/// <summary>Follow-up action suggested beneath an AI answer.</summary>
public sealed record AiCommandPaletteAction(
    string Id,
    string Label,
    string DoneLabel);

/// <summary>
/// Dual-mode Search &amp; Ask AI command palette: filter grouped commands with keyboard shortcut badges,
/// or switch to Ask AI for streaming answers with cited sources and one-click follow-up actions.
/// </summary>
public sealed partial class AiCommandPalette : Component
{
    private static readonly TimeSpan StreamInterval = TimeSpan.FromMilliseconds(45);

    private static readonly AiCommandPaletteItem[] s_defaultItems =
    [
        new("billing", "Billing & invoices", "Pages", "Workspace settings", "G B", "payment card receipt"),
        new("keys", "API keys & tokens", "Pages", "Security", "G K", "secret oauth"),
        new("members", "Invite team member", "Actions", "4 seats left", "I M", "user role"),
        new("deploy", "Trigger staging deploy", "Actions", "main · 2m ago", "D S", "release preview"),
        new("logs", "Inspect error logs", "Actions", "Last 24 hours", "G L", "traces 500"),
    ];

    private static readonly string[] s_defaultSuggestions =
    [
        "How do I rotate our webhook signing secret?",
        "Why did staging deploy fail last night?",
        "Compare Pro and Enterprise seat limits",
    ];

    private static readonly AiCommandPaletteSource[] s_defaultSources =
    [
        new("Webhook security guide", "Docs · Security"),
        new("Zero-downtime secret rotation", "Runbook"),
    ];

    private static readonly AiCommandPaletteAction[] s_defaultActions =
    [
        new("rotate", "Generate secondary secret", "Secondary secret generated"),
        new("open-settings", "Open webhook settings", "Opened webhook settings"),
    ];

    private const string DefaultAnswer =
        "To rotate your webhook signing secret with zero downtime, generate a secondary secret in Security → Webhooks. Both secrets stay valid for 24 hours so your servers can roll over cleanly before you expire the previous key.";

    private readonly State<AiCommandPaletteMode> _mode = new(AiCommandPaletteMode.Search);
    private readonly State<string> _query = new("");
    private readonly State<string?> _askedQuestion = new((string?)null);
    private readonly State<int> _streamWords = new(0);
    private readonly State<string?> _invokedNotice = new((string?)null);
    private readonly State<HashSet<string>> _completedActions = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<bool> _initialized = new(false);

    private IDisposable? _timer;
    private string[] _answerWords = [];

    public IReadOnlyList<AiCommandPaletteItem>? Items { get; set; }
    public IReadOnlyList<string>? SuggestedQuestions { get; set; }
    public string ModelName { get; set; } = "Claude Sonnet";
    public AiCommandPaletteMode DefaultMode { get; set; } = AiCommandPaletteMode.Search;
    public Func<string, string>? AnswerProvider { get; set; }
    public Action<AiCommandPaletteItem>? OnItemInvoked { get; set; }
    public Action<AiCommandPaletteAction>? OnActionCompleted { get; set; }
    public Action<AiCommandPaletteMode>? OnModeChanged { get; set; }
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

    private void SwitchMode(AiCommandPaletteMode next)
    {
        if (_mode.Peek() == next) return;
        _mode.Value = next;
        OnModeChanged?.Invoke(next);
    }

    private void AskQuestion(string question)
    {
        string q = question.Trim();
        if (q.Length == 0) return;

        StopTimer();
        SwitchMode(AiCommandPaletteMode.Ask);
        _query.Value = q;
        _askedQuestion.Value = q;
        _completedActions.Value = new HashSet<string>(StringComparer.Ordinal);

        string answer = AnswerProvider?.Invoke(q) ?? DefaultAnswer;
        _answerWords = answer.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        _streamWords.Value = 0;

        if (Root?.Clock is not { } clock)
        {
            _streamWords.Value = _answerWords.Length;
            return;
        }

        void ScheduleNext()
        {
            _timer = clock.Schedule(StreamInterval, () =>
            {
                _timer = null;
                if (!IsMounted) return;
                int next = Math.Min(_answerWords.Length, _streamWords.Peek() + 2);
                _streamWords.Value = next;
                if (next < _answerWords.Length) ScheduleNext();
            });
        }

        ScheduleNext();
    }

    protected override Node Build()
    {
        var items = Items is { Count: > 0 } it ? it : s_defaultItems;
        var suggestions = SuggestedQuestions is { Count: > 0 } sg ? sg : s_defaultSuggestions;
        var mode = _mode.Value;
        string query = _query.Value;
        string? asked = _askedQuestion.Value;
        int shownWords = _streamWords.Value;
        string? notice = _invokedNotice.Value;
        var doneActions = _completedActions.Value;

        UseEffect(() =>
        {
            if (!_initialized.Peek())
            {
                _initialized.Value = true;
                _mode.Value = DefaultMode;
            }
            return null;
        });

        // Search / Ask bar
        var input = new UIInput
        {
            Value = query,
            Placeholder = mode == AiCommandPaletteMode.Ask ? "Ask AI anything about your workspace..." : "Search pages, actions, or switch to Ask AI...",
            Class = "h-9 flex-1 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
            OnInput = e => _query.Value = e.Value,
            OnSubmit = _ =>
            {
                if (mode == AiCommandPaletteMode.Ask || !string.IsNullOrWhiteSpace(query))
                {
                    if (mode == AiCommandPaletteMode.Ask) AskQuestion(query);
                }
            },
        };
        input.Attributes["data-slot"] = "arc-ai-command-palette-input";

        var searchTab = MakeModeTab("Search", mode == AiCommandPaletteMode.Search, "arc-ai-command-palette-mode-search", () => SwitchMode(AiCommandPaletteMode.Search));
        var askTab = MakeModeTab("Ask AI", mode == AiCommandPaletteMode.Ask, "arc-ai-command-palette-mode-ask", () => SwitchMode(AiCommandPaletteMode.Ask));

        var topBar = new Div
        {
            Class = "flex items-center gap-2 border-b border-border-subtle px-4 py-2.5",
            Children =
            [
                ArcSpecialAiParts.Glyph(mode == AiCommandPaletteMode.Ask ? ArcIcons.Sparkles : ArcIcons.Search,
                    ArcSpecialAiParts.Cn("size-4 shrink-0", mode == AiCommandPaletteMode.Ask ? "text-accent" : "text-muted")),
                input,
                new Div
                {
                    Class = "flex items-center gap-1 rounded-pill bg-surface-muted p-0.5 shrink-0",
                    Children = [searchTab, askTab],
                },
            ],
        };

        var bodyChildren = new NodeList();
        if (mode == AiCommandPaletteMode.Search)
        {
            string q = query.Trim();
            var filtered = new List<AiCommandPaletteItem>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (q.Length == 0
                    || item.Label.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || item.Group.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrEmpty(item.Keywords) && item.Keywords.Contains(q, StringComparison.OrdinalIgnoreCase)))
                {
                    filtered.Add(item);
                }
            }

            string? lastGroup = null;
            for (int i = 0; i < filtered.Count; i++)
            {
                var item = filtered[i];
                if (!string.Equals(lastGroup, item.Group, StringComparison.Ordinal))
                {
                    lastGroup = item.Group;
                    bodyChildren.Add(new UIText(item.Group) { Class = "px-2 pt-2 pb-1 text-[10px] font-semibold uppercase tracking-wider text-muted" });
                }

                var rowBtn = new UIButton
                {
                    Key = item.Id,
                    Class = "flex w-full items-center justify-between gap-2 rounded-control border-0 bg-transparent px-2.5 py-2 text-left hover:bg-surface-muted transition-colors cursor-pointer",
                    OnClick = _ =>
                    {
                        _invokedNotice.Value = "Ran: " + item.Label;
                        OnItemInvoked?.Invoke(item);
                    },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 min-w-0",
                            Children =
                            [
                                ArcSpecialAiParts.Glyph(ArcIcons.Command, "size-3.5 text-muted shrink-0"),
                                new UIText(item.Label) { Class = "truncate text-xs font-medium text-foreground" },
                                !string.IsNullOrEmpty(item.Meta)
                                    ? new UIText(item.Meta) { Class = "truncate text-[11px] text-muted" }
                                    : new Span(),
                            ],
                        },
                        !string.IsNullOrEmpty(item.Shortcut)
                            ? new Span(item.Shortcut) { Class = "rounded border border-border bg-surface-muted px-1.5 py-0.5 text-[10px] font-mono text-secondary shrink-0" }
                            : new Span(),
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["data-slot"] = "arc-ai-command-palette-item";
                bodyChildren.Add(rowBtn);
            }

            if (q.Length > 0)
            {
                var askRow = new UIButton
                {
                    Class = "mt-1 flex w-full items-center gap-2 rounded-control border border-accent/30 bg-accent-subtle/50 px-2.5 py-2 text-left text-xs font-medium text-accent hover:bg-accent-subtle transition-colors cursor-pointer",
                    OnClick = _ => AskQuestion(q),
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 shrink-0"),
                        new UIText(FormattableString.Invariant($"Ask {ModelName}: \"{q}\"")) { Class = "truncate" },
                    ],
                };
                askRow.Attributes["type"] = "button";
                askRow.Attributes["data-slot"] = "arc-ai-command-palette-ask-query";
                bodyChildren.Add(askRow);
            }

            if (!string.IsNullOrEmpty(notice))
            {
                bodyChildren.Add(new Div
                {
                    Class = "mt-2 flex items-center gap-1.5 rounded-control bg-success-subtle/60 px-2.5 py-1.5 text-[11px] font-medium text-success",
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.CircleCheck, "size-3.5"), new UIText(notice)],
                });
            }
        }
        else
        {
            if (asked is null)
            {
                bodyChildren.Add(new UIText("Suggested questions") { Class = "px-1 pt-1 pb-1.5 text-[10px] font-semibold uppercase tracking-wider text-muted" });
                for (int i = 0; i < suggestions.Count; i++)
                {
                    string sug = suggestions[i];
                    var sugBtn = new UIButton
                    {
                        Key = "sug-" + i.ToString(CultureInfo.InvariantCulture),
                        Class = "flex w-full items-center justify-between gap-2 rounded-control border-0 bg-transparent px-2.5 py-2 text-left text-xs text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
                        OnClick = _ => AskQuestion(sug),
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 min-w-0",
                                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 text-accent shrink-0"), new UIText(sug) { Class = "truncate" }],
                            },
                            ArcSpecialAiParts.Glyph(ArcIcons.ArrowRight, "size-3.5 text-muted shrink-0"),
                        ],
                    };
                    sugBtn.Attributes["type"] = "button";
                    sugBtn.Attributes["data-slot"] = "arc-ai-command-palette-suggestion";
                    bodyChildren.Add(sugBtn);
                }
            }
            else
            {
                bool streaming = shownWords < _answerWords.Length;
                string visibleText = shownWords > 0
                    ? string.Join(' ', _answerWords, 0, Math.Min(shownWords, _answerWords.Length))
                    : "";

                bodyChildren.Add(new Div
                {
                    Class = "flex flex-col gap-2.5 p-1",
                    Children =
                    [
                        new UIText(asked) { Class = "text-xs font-semibold text-foreground" },
                        new UIText(visibleText + (streaming ? " ▍" : "")) { Class = "text-xs leading-relaxed text-secondary" },
                    ],
                });

                if (!streaming)
                {
                    // Cited sources
                    var srcNodes = new NodeList(s_defaultSources.Length);
                    for (int i = 0; i < s_defaultSources.Length; i++)
                    {
                        var src = s_defaultSources[i];
                        srcNodes.Add(new Span
                        {
                            Key = "src-" + i.ToString(CultureInfo.InvariantCulture),
                            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-muted/70 px-2 py-0.5 text-[10px] font-medium text-secondary",
                            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Link, "size-2.5 text-muted"), new UIText(src.Title)],
                        });
                    }
                    bodyChildren.Add(new Div { Class = "flex flex-wrap items-center gap-1.5 px-1 pt-1", Children = srcNodes });

                    // Suggested follow-up actions
                    var actNodes = new NodeList(s_defaultActions.Length);
                    for (int i = 0; i < s_defaultActions.Length; i++)
                    {
                        var act = s_defaultActions[i];
                        bool isDone = doneActions.Contains(act.Id);
                        var actBtn = new UIButton
                        {
                            Key = act.Id,
                            Class = ArcSpecialAiParts.Cn(
                                "inline-flex items-center gap-1.5 rounded-control border px-2.5 py-1.5 text-xs font-medium transition-colors cursor-pointer",
                                isDone
                                    ? "border-success/30 bg-success-subtle text-success"
                                    : "border-border bg-surface text-foreground hover:bg-surface-muted"),
                            OnClick = _ =>
                            {
                                var nextSet = new HashSet<string>(doneActions, StringComparer.Ordinal) { act.Id };
                                _completedActions.Value = nextSet;
                                OnActionCompleted?.Invoke(act);
                            },
                            Children =
                            [
                                ArcSpecialAiParts.Glyph(isDone ? ArcIcons.Check : ArcIcons.Zap, "size-3"),
                                new UIText(isDone ? act.DoneLabel : act.Label),
                            ],
                        };
                        actBtn.Attributes["type"] = "button";
                        actBtn.Attributes["data-slot"] = "arc-ai-command-palette-action";
                        actNodes.Add(actBtn);
                    }
                    bodyChildren.Add(new Div { Class = "flex flex-wrap items-center gap-2 px-1 pt-2", Children = actNodes });
                }
            }
        }

        var footer = new Div
        {
            Class = "flex items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/30 px-4 py-2 text-[11px] text-muted",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3 text-accent"), new UIText(ModelName)],
                },
                new UIText("Enter to run · Switch mode anytime"),
            ],
        };

        return ArcSpecialAiParts.Style(
            new Div
            {
                Children =
                [
                    topBar,
                    new Div { Class = "flex flex-col gap-0.5 p-3", Children = bodyChildren },
                    footer,
                ],
            },
            "arc-ai-command-palette",
            "flex w-full flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-raised text-foreground",
            Class,
            Rest);
    }

    private static UIButton MakeModeTab(string text, bool active, string slot, Action onClick)
    {
        var btn = new UIButton(text)
        {
            Class = ArcSpecialAiParts.Cn(
                "rounded-pill border-0 px-2.5 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                active ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-muted hover:text-foreground"),
            OnClick = _ => onClick(),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }
}
