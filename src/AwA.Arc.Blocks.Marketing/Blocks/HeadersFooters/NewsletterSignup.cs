using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>An issue card in the stack inside <see cref="NewsletterSignup"/>.</summary>
public sealed record NewsletterIssue(int Number, string Title, string Date, string Summary, string? AddressedTo = null);

/// <summary>
/// Email newsletter signup beside a clickable stack of past issues; valid subscription drops
/// a personalized new issue card addressed to the subscriber onto the front of the stack.
/// </summary>
public sealed partial class NewsletterSignup : Component
{
    private readonly State<string> _email = new("");
    private readonly State<string?> _error = new((string?)null);
    private readonly State<List<NewsletterIssue>> _issues = new(() =>
    [
        new(48, "Spring physics & 120Hz transitions", "Oct 14, 2026", "Why critically damped motion feels faster than linear easing."),
        new(47, "Designing NativeAOT component libraries", "Oct 07, 2026", "Eliminating runtime reflection across 145 production UI blocks."),
        new(46, "Semantic elevation in dark mode", "Sep 30, 2026", "Four surface tokens that replace dozens of brittle hex overrides."),
    ]);
    private readonly State<int> _frontIndex = new(0);
    private readonly State<string> _announcement = new("");

    public string Heading { get; set; } = "The Arc Craft Dispatch";
    public string Subheading { get; set; } = "One concise engineering & design-systems essay every Tuesday. Join 24,800 readers.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var issues = _issues.Value;
        int frontIdx = Math.Clamp(_frontIndex.Value, 0, Math.Max(0, issues.Count - 1));
        var activeIssue = issues[frontIdx];
        string? error = _error.Value;

        var formChildren = new NodeList
        {
            new Badge { Variant = BadgeVariant.Accent, ShowDot = true, Children = [new UIText("Weekly · Zero spam")] },
            new Div { Class = "text-2xl font-semibold tracking-tight text-foreground leading-tight", Children = [new UIText(Heading)] },
            new Div { Class = "text-sm text-secondary leading-relaxed", Children = [new UIText(Subheading)] },
            new Div
            {
                Class = "flex flex-col sm:flex-row gap-2 mt-1",
                Children =
                [
                    new Div
                    {
                        Class = "flex-1 min-w-0",
                        Children =
                        [
                            new Input
                            {
                                Value = _email.Value,
                                ValueChanged = v => { _email.Value = v; _error.Value = null; },
                                Placeholder = "alex@company.com",
                                InputType = "email",
                            },
                        ],
                    },
                    new Button
                    {
                        Variant = ButtonVariant.Primary,
                        OnClick = _ => Subscribe(),
                        Children = [new UIText("Subscribe"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-4")],
                    },
                ],
            },
        };

        if (!string.IsNullOrEmpty(error))
        {
            formChildren.Add(new Div
            {
                Class = "text-xs text-danger font-medium flex items-center gap-1.5",
                Children = [BlockParts.Glyph(ArcIcons.CircleAlert, "size-3.5"), new UIText(error)],
            });
        }

        // Clickable issue stack on the right
        var stackPills = new NodeList();
        for (int i = 0; i < issues.Count; i++)
        {
            int captured = i;
            var iss = issues[i];
            stackPills.Add(BlockParts.PillButton(
                "#" + iss.Number.ToString(CultureInfo.InvariantCulture),
                i == frontIdx,
                () => _frontIndex.Value = captured));
        }

        var issueCardChildren = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children =
                [
                    new Badge { Variant = activeIssue.AddressedTo is not null ? BadgeVariant.Success : BadgeVariant.Outline, Children = [new UIText("Issue #" + activeIssue.Number.ToString(CultureInfo.InvariantCulture))] },
                    new Span { Class = "text-xs text-muted", Children = [new UIText(activeIssue.Date)] },
                ],
            },
        };

        if (!string.IsNullOrEmpty(activeIssue.AddressedTo))
        {
            issueCardChildren.Add(new Div
            {
                Class = "rounded-control border border-success/40 bg-success-subtle px-2.5 py-1.5 text-xs text-success font-medium",
                Children = [new UIText("Addressed to " + activeIssue.AddressedTo)],
            });
        }

        issueCardChildren.Add(new Div { Class = "text-base font-semibold text-foreground leading-snug", Children = [new UIText(activeIssue.Title)] });
        issueCardChildren.Add(new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(activeIssue.Summary)] });
        issueCardChildren.Add(new Div
        {
            Class = "pt-3 mt-1 border-t border-border-subtle flex items-center justify-between text-xs text-muted",
            Children =
            [
                new Span { Children = [new UIText("Click card to cycle issues")] },
                BlockParts.Glyph(ArcIcons.ChevronRight, "size-3.5 text-accent"),
            ],
        });

        var issueStack = new Div
        {
            Class = "flex flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold uppercase tracking-wider text-secondary", Children = [new UIText("Past issues")] },
                        new Div { Class = "flex items-center gap-1 flex-wrap", Children = stackPills },
                    ],
                },
                new Div
                {
                    Class = "arc-mkt-card rounded-panel border border-border bg-surface-raised p-5 flex flex-col gap-2.5 shadow-raised cursor-pointer hover:border-accent",
                    OnClick = _ => _frontIndex.Value = (frontIdx + 1) % issues.Count,
                    Children = issueCardChildren,
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-newsletter-signup",
            Class,
            Rest,
            [
                new Div
                {
                    Class = "p-6 grid grid-cols-1 lg:grid-cols-2 gap-6 items-center",
                    Children =
                    [
                        new Div { Class = "flex flex-col gap-3", Children = formChildren },
                        issueStack,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private void Subscribe()
    {
        string email = _email.Peek().Trim();
        int at = email.IndexOf('@');
        if (at <= 0 || at >= email.Length - 3 || !email[(at + 1)..].Contains('.'))
        {
            _error.Value = "Enter a valid email address to receive Issue #49.";
            return;
        }

        var current = _issues.Peek();
        int nextNum = current[0].Number + 1;
        var nextList = new List<NewsletterIssue>(current.Count + 1)
        {
            new(nextNum, "Welcome to The Arc Craft Dispatch", "Just now", "Your personalized welcome edition with starter templates, motion guides, and API tokens.", email),
        };
        nextList.AddRange(current);
        _issues.Value = nextList;
        _frontIndex.Value = 0;
        _email.Value = "";
        _error.Value = null;
        _announcement.Value = "Subscribed " + email + " and added Issue #" + nextNum.ToString(CultureInfo.InvariantCulture) + " to the stack.";
    }
}
