using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Completion status of <see cref="GhostText"/>.</summary>
public enum GhostTextStatus
{
    Idle = 0,
    Thinking = 1,
    Ready = 2,
}

/// <summary>Visual density of <see cref="GhostText"/>.</summary>
public enum GhostTextVariant
{
    Default = 0,
    Compact = 1,
}

/// <summary>
/// Inline AI ghost-text completion field: predicts the continuation of what the user types, renders it
/// inline in muted ghost text, and supports full accept (<c>Tab</c>), word-by-word accept (<c>→</c>), or dismiss (<c>Esc</c>).
/// </summary>
public sealed partial class GhostText : Component
{
    private static readonly (string Prefix, string Completion)[] s_defaultPairs =
    [
        ("Thanks for sending", " over the Q3 metrics — I've reviewed the funnel and added two comments."),
        ("Let's schedule", " a 20-minute sync tomorrow afternoon to finalize the rollout checklist."),
        ("Please review", " the updated API contract before we cut the release branch this Friday."),
        ("We shipped", " native AOT trimming support and reduced cold-start latency by 42%."),
    ];

    private readonly State<string> _text = new("Thanks for sending");
    private readonly State<string> _suggestion = new(" over the Q3 metrics — I've reviewed the funnel and added two comments.");
    private readonly State<GhostTextStatus> _status = new(GhostTextStatus.Ready);
    private IDisposable? _timer;
    private bool _syncedInitial;

    /// <summary>Initial or controlled text in the input.</summary>
    public string? Text { get; set; }

    /// <summary>Placeholder shown when empty.</summary>
    public string Placeholder { get; set; } = "Start typing to trigger inline AI completion...";

    /// <summary>Model name shown in the subtle footer hint.</summary>
    public string ModelName { get; set; } = "GPT-4o mini";

    /// <summary>Layout density variant.</summary>
    public GhostTextVariant Variant { get; set; } = GhostTextVariant.Default;

    /// <summary>Optional custom completion resolver given the current input text.</summary>
    public Func<string, string?>? Suggest { get; set; }

    /// <summary>Debounce delay in milliseconds before showing a new completion.</summary>
    public int DelayMs { get; set; } = 220;

    /// <summary>Minimum characters required before requesting a suggestion.</summary>
    public int MinLength { get; set; } = 3;

    /// <summary>Shows keyboard shortcut chips below the editor.</summary>
    public bool IsHintVisible { get; set; } = true;

    /// <summary>Invoked whenever the text changes.</summary>
    public Action<string>? OnTextChanged { get; set; }

    /// <summary>Invoked when a completion (or next word) is accepted.</summary>
    public Action<string>? OnAccepted { get; set; }

    /// <summary>Invoked when a completion is dismissed.</summary>
    public Action? OnDismissed { get; set; }

    /// <summary>Invoked when the suggestion status changes.</summary>
    public Action<GhostTextStatus>? OnStatusChanged { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void SetStatus(GhostTextStatus next)
    {
        if (_status.Peek() == next) return;
        _status.Value = next;
        OnStatusChanged?.Invoke(next);
    }

    private string? ResolveSuggestion(string current)
    {
        if (current.Length < MinLength) return null;
        if (Suggest is not null) return Suggest(current);

        for (int i = 0; i < s_defaultPairs.Length; i++)
        {
            string full = s_defaultPairs[i].Prefix + s_defaultPairs[i].Completion;
            if (full.StartsWith(current, StringComparison.OrdinalIgnoreCase) && full.Length > current.Length)
            {
                return full.Substring(current.Length);
            }
        }

        if (!current.EndsWith('.') && !current.EndsWith('!') && !current.EndsWith('?'))
        {
            return " and follow up with the team once testing passes.";
        }
        return null;
    }

    private void ScheduleSuggest(string nextText)
    {
        _timer?.Dispose();
        _timer = null;
        _suggestion.Value = "";

        if (nextText.Length < MinLength)
        {
            SetStatus(GhostTextStatus.Idle);
            return;
        }

        SetStatus(GhostTextStatus.Thinking);
        var clock = Root?.Clock;
        if (clock is null)
        {
            ApplySuggestion(nextText);
            return;
        }

        _timer = clock.Schedule(TimeSpan.FromMilliseconds(Math.Max(40, DelayMs)), () =>
        {
            _timer = null;
            if (!IsMounted) return;
            ApplySuggestion(_text.Peek());
        });
    }

    private void ApplySuggestion(string current)
    {
        string? next = ResolveSuggestion(current);
        if (!string.IsNullOrEmpty(next))
        {
            _suggestion.Value = next;
            SetStatus(GhostTextStatus.Ready);
        }
        else
        {
            _suggestion.Value = "";
            SetStatus(GhostTextStatus.Idle);
        }
    }

    private void AcceptAll()
    {
        string sug = _suggestion.Peek();
        if (string.IsNullOrEmpty(sug)) return;
        string combined = _text.Peek() + sug;
        _text.Value = combined;
        _suggestion.Value = "";
        SetStatus(GhostTextStatus.Idle);
        OnTextChanged?.Invoke(combined);
        OnAccepted?.Invoke(sug);
    }

    private void AcceptWord()
    {
        string sug = _suggestion.Peek();
        if (string.IsNullOrEmpty(sug)) return;
        int idx = 0;
        while (idx < sug.Length && char.IsWhiteSpace(sug[idx])) idx++;
        while (idx < sug.Length && !char.IsWhiteSpace(sug[idx])) idx++;
        string chunk = sug.Substring(0, idx);
        string rest = sug.Substring(idx);
        string combined = _text.Peek() + chunk;
        _text.Value = combined;
        _suggestion.Value = rest;
        if (rest.Length == 0) SetStatus(GhostTextStatus.Idle);
        OnTextChanged?.Invoke(combined);
        OnAccepted?.Invoke(chunk);
    }

    private void Dismiss()
    {
        if (string.IsNullOrEmpty(_suggestion.Peek())) return;
        _suggestion.Value = "";
        SetStatus(GhostTextStatus.Idle);
        OnDismissed?.Invoke();
    }

    protected override Node Build()
    {
        if (!_syncedInitial && Text is not null)
        {
            _syncedInitial = true;
            _text.Value = Text;
            _suggestion.Value = ResolveSuggestion(Text) ?? "";
            _status.Value = _suggestion.Peek().Length > 0 ? GhostTextStatus.Ready : GhostTextStatus.Idle;
        }

        string text = _text.Value;
        string suggestion = _suggestion.Value;
        var status = _status.Value;
        bool hasSuggestion = suggestion.Length > 0;

        var input = new UIInput
        {
            Value = text,
            Placeholder = Placeholder,
            Class = "w-full bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
            OnInput = e =>
            {
                _text.Value = e.Value;
                OnTextChanged?.Invoke(e.Value);
                ScheduleSuggest(e.Value);
            },
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Tab", StringComparison.Ordinal) && hasSuggestion)
                {
                    e.PreventDefault();
                    AcceptAll();
                }
                else if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal) && hasSuggestion)
                {
                    e.PreventDefault();
                    AcceptWord();
                }
                else if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && hasSuggestion)
                {
                    e.PreventDefault();
                    Dismiss();
                }
            },
        };
        input.Attributes["data-slot"] = "arc-ghost-text-input";

        var previewChildren = new NodeList
        {
            new Span { Class = "text-foreground", Children = [new UIText(text)] },
        };
        if (hasSuggestion)
        {
            var ghostSpan = new Span
            {
                Class = "text-muted/80",
                Children = [new UIText(suggestion)],
            };
            ghostSpan.Attributes["data-slot"] = "arc-ghost-text-suggestion";
            previewChildren.Add(ghostSpan);
        }
        else if (status == GhostTextStatus.Thinking)
        {
            previewChildren.Add(new Span
            {
                Class = "ml-1.5 text-xs text-accent arc-ai-pulse",
                Children = [new UIText("predicting...")],
            });
        }

        var acceptBtn = new UIButton
        {
            Disabled = !hasSuggestion,
            Class = "inline-flex h-6 items-center gap-1 rounded-pill bg-accent px-2.5 text-[11px] font-medium text-accent-foreground disabled:opacity-40 cursor-pointer",
            OnClick = _ => AcceptAll(),
            Children = [new UIText("Tab · Accept")],
        };
        acceptBtn.Attributes["data-slot"] = "arc-ghost-text-accept";

        var wordBtn = new UIButton
        {
            Disabled = !hasSuggestion,
            Class = "inline-flex h-6 items-center rounded-pill border border-border-subtle bg-surface-muted px-2 text-[11px] text-secondary hover:text-foreground disabled:opacity-40 cursor-pointer",
            OnClick = _ => AcceptWord(),
            Children = [new UIText("→ Word")],
        };
        wordBtn.Attributes["data-slot"] = "arc-ghost-text-accept-word";

        var dismissBtn = new UIButton
        {
            Disabled = !hasSuggestion,
            Class = "inline-flex h-6 items-center rounded-pill border border-border-subtle bg-surface-muted px-2 text-[11px] text-muted hover:text-foreground disabled:opacity-40 cursor-pointer",
            OnClick = _ => Dismiss(),
            Children = [new UIText("Esc")],
        };
        dismissBtn.Attributes["data-slot"] = "arc-ghost-text-dismiss";

        var starters = new NodeList();
        for (int i = 0; i < s_defaultPairs.Length; i++)
        {
            string prefix = s_defaultPairs[i].Prefix;
            starters.Add(new UIButton
            {
                Class = "rounded-pill border border-border-subtle bg-surface-muted px-2.5 py-0.5 text-[11px] text-secondary hover:border-border-strong hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _text.Value = prefix;
                    OnTextChanged?.Invoke(prefix);
                    ApplySuggestion(prefix);
                },
                Children = [new UIText(prefix + "...")],
            });
        }

        var cardChildren = new NodeList
        {
            new Div
            {
                Class = "rounded-control border border-border bg-background px-3.5 py-2.5 flex flex-col gap-2",
                Children =
                [
                    input,
                    new Div
                    {
                        Class = "min-h-5 border-t border-border-subtle/70 pt-2 text-sm leading-relaxed",
                        Children = previewChildren,
                    },
                ],
            },
        };

        if (IsHintVisible)
        {
            cardChildren.Add(new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2",
                Children =
                [
                    new Div { Class = "flex flex-wrap items-center gap-1.5", Children = [acceptBtn, wordBtn, dismissBtn] },
                    new Div
                    {
                        Class = "flex items-center gap-1.5 text-[11px] text-muted",
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3 shrink-0 text-accent"),
                            new UIText(ModelName),
                        ],
                    },
                ],
            });
        }

        if (Variant == GhostTextVariant.Default)
        {
            cardChildren.Add(new Div
            {
                Class = "flex flex-wrap items-center gap-1.5 border-t border-border-subtle pt-2.5",
                Children = starters,
            });
        }

        var root = new Div { Children = cardChildren };
        return ArcSpecialAiParts.Style(
            root,
            "arc-ghost-text",
            "flex w-full max-w-2xl flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }
}
