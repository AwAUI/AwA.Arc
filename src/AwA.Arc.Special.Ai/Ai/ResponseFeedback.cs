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

/// <summary>Rating chosen in <see cref="ResponseFeedback"/>.</summary>
public enum FeedbackRating
{
    None,
    Up,
    Down,
}

/// <summary>Submission payload emitted by <see cref="ResponseFeedback"/>.</summary>
public sealed record FeedbackSubmission(
    string? MessageId,
    FeedbackRating Rating,
    IReadOnlyList<string> Reasons,
    string? Comment);

/// <summary>
/// AI response card with copy, regenerate, thumbs up/down rating, expandable reason chips,
/// optional comment field, and calm thank-you confirmation.
/// </summary>
public sealed partial class ResponseFeedback : Component
{
    private static readonly string[] s_positiveReasons =
    [
        "Accurate",
        "Clear & concise",
        "Helpful code",
        "Great tone",
    ];

    private static readonly string[] s_negativeReasons =
    [
        "Inaccurate",
        "Too verbose",
        "Missed context",
        "Outdated info",
    ];

    private readonly State<FeedbackRating> _rating = new(FeedbackRating.None);
    private readonly State<bool> _panelOpen = new(false);
    private readonly State<bool> _showThanks = new(false);
    private readonly State<bool> _copied = new(false);
    private readonly State<string> _comment = new("");
    private readonly State<IReadOnlyList<string>> _selectedReasons = new(Array.Empty<string>());
    private IDisposable? _timer;

    public string? MessageId { get; set; } = "msg-42";
    public string ModelName { get; set; } = "Arc Assistant";
    public string? PromptText { get; set; } = "How can we cut cold-start latency on our edge worker without sacrificing streaming?";
    public string ReplyText { get; set; } = "Keep the entry bundle under 40 KB by lazy-loading parser plugins, enable HTTP/2 chunked flushes before tool calls finish, and pre-warm DNS + TLS pools at boot.";
    public IReadOnlyList<string>? PositiveReasons { get; set; }
    public IReadOnlyList<string>? NegativeReasons { get; set; }
    public bool AllowsRegenerate { get; set; } = true;
    public bool AllowComment { get; set; } = true;
    public string PrivacyNote { get; set; } = "Feedback is used to improve response quality.";
    public Action<FeedbackRating>? OnRatingChanged { get; set; }
    public Action<FeedbackSubmission>? OnSubmitFeedback { get; set; }
    public Action? OnRegenerate { get; set; }
    public Action<string>? OnCopy { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var rating = _rating.Value;
        bool panelOpen = _panelOpen.Value;
        bool showThanks = _showThanks.Value;
        bool copied = _copied.Value;
        var selected = _selectedReasons.Value;
        string comment = _comment.Value;

        var children = new NodeList(5);

        if (!string.IsNullOrEmpty(PromptText))
        {
            children.Add(new Div
            {
                Class = "self-end max-w-[88%] rounded-panel bg-surface-muted px-3.5 py-2 text-xs text-foreground",
                Children = [new UIText(PromptText)],
            });
        }

        children.Add(new Div
        {
            Class = "flex items-center gap-1.5 text-xs font-medium text-secondary",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 shrink-0 text-accent"),
                new UIText(ModelName),
            ],
        });

        children.Add(new UIText(ReplyText)
        {
            Class = "text-xs leading-relaxed text-foreground",
        });

        var copyBtn = IconAction(
            copied ? ArcIcons.Check : ArcIcons.Copy,
            copied ? "Copied" : "Copy",
            "arc-response-feedback-copy",
            copied,
            () =>
            {
                _copied.Value = true;
                OnCopy?.Invoke(ReplyText);
                Schedule(() => _copied.Value = false, 1600);
            });

        var upBtn = IconAction(
            ArcIcons.ThumbsUp,
            "Helpful",
            "arc-response-feedback-up",
            rating == FeedbackRating.Up,
            () => ToggleRating(FeedbackRating.Up));

        var downBtn = IconAction(
            ArcIcons.ThumbsDown,
            "Not helpful",
            "arc-response-feedback-down",
            rating == FeedbackRating.Down,
            () => ToggleRating(FeedbackRating.Down));

        var actionRow = new Div { Class = "flex items-center gap-1 pt-1" };
        actionRow.Children.Add(copyBtn);
        if (AllowsRegenerate)
        {
            actionRow.Children.Add(IconAction(
                ArcIcons.RefreshCw,
                "Regenerate",
                "arc-response-feedback-regenerate",
                false,
                () => OnRegenerate?.Invoke()));
        }
        actionRow.Children.Add(new Div { Class = "mx-1 h-3.5 w-px bg-border-subtle" });
        actionRow.Children.Add(upBtn);
        actionRow.Children.Add(downBtn);
        children.Add(actionRow);

        if (showThanks)
        {
            children.Add(new Div
            {
                Class = "flex items-center gap-2 rounded-control border border-border-subtle bg-success-subtle/60 px-3 py-2 text-xs text-success",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.CircleCheck, "size-3.5 shrink-0"),
                    new UIText("Thanks for your feedback!"),
                ],
            });
        }
        else if (panelOpen && rating != FeedbackRating.None)
        {
            var reasons = rating == FeedbackRating.Up
                ? (PositiveReasons ?? s_positiveReasons)
                : (NegativeReasons ?? s_negativeReasons);

            var chips = new Div { Class = "flex flex-wrap gap-1.5" };
            for (int i = 0; i < reasons.Count; i++)
            {
                string reason = reasons[i];
                bool isPicked = ContainsOrdinal(selected, reason);
                var chip = new UIButton
                {
                    Class = ArcSpecialAiParts.Cn(
                        "rounded-pill border px-2.5 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                        isPicked
                            ? "border-accent bg-accent-subtle text-accent"
                            : "border-border-subtle bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ => ToggleReason(reason),
                    Children = [new UIText(reason)],
                };
                chip.Attributes["type"] = "button";
                chip.Attributes["aria-pressed"] = isPicked ? "true" : "false";
                chips.Children.Add(chip);
            }

            var panel = new Div
            {
                Class = "flex flex-col gap-2.5 rounded-control border border-border-subtle bg-surface-muted/50 p-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(rating == FeedbackRating.Up ? "What worked well?" : "What could be better?")
                            {
                                Class = "text-xs font-medium text-foreground",
                            },
                            BuildCloseButton(),
                        ],
                    },
                    chips,
                ],
            };
            panel.Attributes["data-slot"] = "arc-response-feedback-panel";

            if (AllowComment)
            {
                var input = new UIInput
                {
                    Value = comment,
                    Placeholder = "Add an optional note...",
                    Class = "w-full rounded-control border border-border bg-surface px-2.5 py-1.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-accent",
                    OnInput = e => _comment.Value = e.Value,
                    OnSubmit = _ => Submit(),
                };
                input.Attributes["data-slot"] = "arc-response-feedback-comment";
                panel.Children.Add(input);
            }

            var submitBtn = new UIButton
            {
                Class = "rounded-control bg-accent px-3 py-1 text-xs font-medium text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer",
                OnClick = _ => Submit(),
                Children = [new UIText("Submit")],
            };
            submitBtn.Attributes["type"] = "button";
            submitBtn.Attributes["data-slot"] = "arc-response-feedback-submit";

            panel.Children.Add(new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children =
                [
                    new UIText(PrivacyNote) { Class = "text-[11px] text-muted" },
                    submitBtn,
                ],
            });
            children.Add(panel);
        }

        return ArcSpecialAiParts.Style(
            new Div { Children = children },
            "arc-response-feedback",
            "flex w-full max-w-[500px] flex-col gap-2.5 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private UIButton BuildCloseButton()
    {
        var btn = new UIButton
        {
            Class = "inline-flex size-6 items-center justify-center rounded-control text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _panelOpen.Value = false,
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-3.5")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = "Close feedback panel";
        return btn;
    }

    private void ToggleRating(FeedbackRating next)
    {
        var current = _rating.Peek();
        var resolved = current == next ? FeedbackRating.None : next;
        _rating.Value = resolved;
        _selectedReasons.Value = Array.Empty<string>();
        _comment.Value = "";
        _showThanks.Value = false;
        _panelOpen.Value = resolved != FeedbackRating.None;
        OnRatingChanged?.Invoke(resolved);
    }

    private void ToggleReason(string reason)
    {
        var list = new List<string>(_selectedReasons.Peek());
        int idx = list.FindIndex(r => string.Equals(r, reason, StringComparison.Ordinal));
        if (idx >= 0) list.RemoveAt(idx);
        else list.Add(reason);
        _selectedReasons.Value = list;
    }

    private void Submit()
    {
        string trimmed = _comment.Peek().Trim();
        var payload = new FeedbackSubmission(
            MessageId,
            _rating.Peek(),
            _selectedReasons.Peek(),
            trimmed.Length > 0 ? trimmed : null);
        OnSubmitFeedback?.Invoke(payload);
        _panelOpen.Value = false;
        _showThanks.Value = true;
        Schedule(() => _showThanks.Value = false, 2400);
    }

    private void Schedule(Action action, int ms)
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(ms), action);
    }

    private static UIButton IconAction(AwAUI.Svg.SvgDocument icon, string label, string slot, bool active, Action onClick)
    {
        var btn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "inline-flex items-center gap-1 rounded-control px-2 py-1 text-xs transition-colors cursor-pointer",
                active ? "bg-accent-subtle text-accent" : "text-muted hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ => onClick(),
            Children = [ArcSpecialAiParts.Glyph(icon, "size-3.5 shrink-0")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static bool ContainsOrdinal(IReadOnlyList<string> list, string item)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], item, StringComparison.Ordinal)) return true;
        }
        return false;
    }
}
