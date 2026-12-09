using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class ActionMorphDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-docks-tabs",
            "ActionMorph",
            new SpecialDemoItem(
                "ActionMorph",
                "Corner quick-entry FAB that springs into a quick-action menu with a gliding highlight and reshapes into an inline composer with preserved drafts, gliding radio choices, async spinner, validation shake, and stroke-drawn check confirmation.",
                static () => new ActionMorphDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="ActionMorph"/> recreating official
/// <c>Preview</c> and <c>Corner</c> demos plus a <c>Reduced motion</c> verification tab.
/// </summary>
public sealed partial class ActionMorphDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "A weekly plan with the morph in its bottom-right corner. Pick an action (or press D, N, or E), write a line and submit: the surface folds back into the button with a stroke-drawn check and the entry joins the list. Switch to Fails to see error recovery with a stiff-spring field shake."),
        ("Corner", "Corner=\"Start\" anchors the 56 px button in the bottom-left corner so the surface grows up and to the right. Without a SubmitHandler every submission is accepted immediately and the check stays for ResetAfter (2.4 s)."),
        ("Reduced motion", "Under Reduced motion every flow works identically — drafts, shortcuts, validation, and submit — while faces cross-fade cleanly without blur, scale, slide, or field shake."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"action-morph-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new ActionMorphCornerDemoView { Key = "am-tab-corner" },
            2 => new ActionMorphPreviewDemoView { Key = "am-tab-reduced", MotionLevelOverride = ArcMotionLevel.Reduced },
            _ => new ActionMorphPreviewDemoView { Key = "am-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 540px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center py-2",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[540px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: "This week" planner + Saves/Fails toggle.</summary>
internal sealed partial class ActionMorphPreviewDemoView : Component
{
    private enum EntryKind
    {
        Todo,
        Note,
        Event,
    }

    private sealed record Entry(EntryKind Kind, string Text, string? Meta, bool Done);

    private static readonly SegmentedOption[] s_outcomeOptions =
    [
        new("saves", "Saves"),
        new("fails", "Fails"),
    ];

    private static readonly IReadOnlyList<ActionMorphAction> s_actions =
    [
        new ActionMorphAction
        {
            Id = "todo",
            Label = "To-do",
            Description = "Something to finish",
            Glyph = ArcIcons.ListTodo,
            Shortcut = "d",
            Title = "New to-do",
            Placeholder = "What needs to get done?",
            ChoicesLabel = "When",
            Choices = ["Today", "This week", "Someday"],
            DefaultChoice = "Today",
            SubmitLabel = "Add to-do",
            SuccessLabel = "To-do added",
            EmptyHint = "Name the to-do first",
        },
        new ActionMorphAction
        {
            Id = "note",
            Label = "Note",
            Description = "Only you can see it",
            Glyph = ArcIcons.FileText,
            Shortcut = "n",
            Title = "New note",
            Placeholder = "Jot it down",
            IsMultiline = true,
            SubmitLabel = "Save note",
            SuccessLabel = "Note saved",
            EmptyHint = "Nothing to save yet",
        },
        new ActionMorphAction
        {
            Id = "event",
            Label = "Event",
            Description = "Put it on the calendar",
            Glyph = ArcIcons.Calendar,
            Shortcut = "e",
            Title = "New event",
            Placeholder = "What's happening?",
            ChoicesLabel = "Starts",
            Choices = ["9:00 AM", "Noon", "6:30 PM"],
            DefaultChoice = "Noon",
            SubmitLabel = "Add event",
            SuccessLabel = "Event added",
            EmptyHint = "Give the event a name",
        },
    ];

    private readonly List<Entry> _entries =
    [
        new(EntryKind.Todo, "Draft the onboarding checklist", "Today", false),
        new(EntryKind.Event, "Design review with the mobile team", "2:00 PM", false),
        new(EntryKind.Todo, "Renew the studio's domain name", "This week", true),
        new(EntryKind.Note, "Ask for a quieter room for interviews", null, false),
    ];

    private readonly State<string> _outcome = new("saves");
    private readonly State<int> _revision = new(0);

    public ArcMotionLevel? MotionLevelOverride { get; set; }

    private async Task SaveAsync(ActionMorphSubmission submission, CancellationToken token)
    {
        await Task.Delay(700, token).ConfigureAwait(false);
        if (string.Equals(_outcome.Peek(), "fails", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The plan could not be saved.");
        }
    }

    private void OnSubmitted(ActionMorphSubmission submission)
    {
        var kind = submission.Action.Id switch
        {
            "note" => EntryKind.Note,
            "event" => EntryKind.Event,
            _ => EntryKind.Todo,
        };
        string cleaned = submission.Text.Replace("\r\n", " ", StringComparison.Ordinal).Replace('\n', ' ');
        _entries.Insert(0, new Entry(kind, cleaned, submission.Choice, false));
        _revision.Update(v => v + 1);
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        var tokens = ArcThemeManager.Tokens;

        int openCount = 0;
        for (int i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].Kind == EntryKind.Todo && !_entries[i].Done)
            {
                openCount++;
            }
        }
        string summary = openCount == 1
            ? "1 open to-do"
            : string.Format(CultureInfo.InvariantCulture, "{0} open to-dos", openCount);

        int visible = Math.Min(5, _entries.Count);
        var rows = new NodeList(visible);
        for (int i = 0; i < visible; i++)
        {
            rows.Add(BuildEntryRow(_entries[i], tokens));
        }

        var card = new Div
        {
            Class = "relative w-full bg-surface border border-border",
            Style = FormattableString.Invariant(
                $"width:540px;max-width:100%;height:440px;border-radius:{tokens.RadiusSurface:0.##}px;"),
            Children =
            [
                new Div
                {
                    Class = "flex flex-col h-full w-full",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Style = "padding:24px 24px 12px 24px;",
                            Children =
                            [
                                new UIText("This week")
                                {
                                    Class = "text-foreground",
                                    Style = "font-size:24px;font-weight:500;line-height:30px;",
                                },
                                new UIText(summary)
                                {
                                    Class = "text-muted",
                                    Style = FormattableString.Invariant($"font-size:{tokens.TypeSM:0.##}px;"),
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col flex-1",
                            Style = "padding:0 12px 96px 12px;",
                            Children = rows,
                        },
                    ],
                },
                new Div
                {
                    Style = "position:absolute;right:16px;bottom:16px;z-index:20;",
                    Children =
                    [
                        new ActionMorph
                        {
                            Label = "Create",
                            Corner = ActionMorphCorner.End,
                            Actions = s_actions,
                            SubmitHandler = SaveAsync,
                            OnSubmit = OnSubmitted,
                            MotionLevel = MotionLevelOverride,
                        },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Style = "width:540px;max-width:100%;",
            Children =
            [
                card,
                new ArcSegmentedControl
                {
                    Options = s_outcomeOptions,
                    Value = _outcome.Value,
                    ValueChanged = v => _outcome.Value = v,
                    Size = ControlSize.Small,
                },
            ],
        };
    }

    private static Node BuildEntryRow(Entry entry, ArcDesignTokens tokens)
    {
        Node lead;
        if (entry.Kind == EntryKind.Todo)
        {
            if (entry.Done)
            {
                var check = new AwAUI.UI.Svg(ArcIcons.Check)
                {
                    Class = "pointer-events-none",
                    Style = "width:12px;height:12px;",
                };
                check.Attributes["aria-hidden"] = "true";
                lead = new Div
                {
                    Class = "flex shrink-0 items-center justify-center rounded-pill bg-foreground text-background",
                    Style = "width:20px;height:20px;",
                    Children = [check],
                };
            }
            else
            {
                lead = new Div
                {
                    Class = "shrink-0 rounded-pill border border-border-strong",
                    Style = "width:20px;height:20px;",
                };
            }
        }
        else
        {
            var glyph = new AwAUI.UI.Svg(entry.Kind == EntryKind.Note ? ArcIcons.FileText : ArcIcons.Calendar)
            {
                Class = "pointer-events-none",
                Style = "width:16px;height:16px;",
            };
            glyph.Attributes["aria-hidden"] = "true";
            lead = new Div
            {
                Class = "flex shrink-0 items-center justify-center text-muted",
                Style = "width:20px;height:20px;",
                Children = [glyph],
            };
        }

        var rowChildren = new NodeList(3);
        rowChildren.Add(lead);
        rowChildren.Add(new UIText(entry.Text)
        {
            Class = entry.Done ? "flex-1 min-w-0 truncate text-muted" : "flex-1 min-w-0 truncate text-foreground",
            Style = FormattableString.Invariant(
                $"font-size:{tokens.TypeSM:0.##}px;{(entry.Done ? "text-decoration:line-through;" : "")}"),
        });
        if (!string.IsNullOrEmpty(entry.Meta))
        {
            rowChildren.Add(new UIText(entry.Meta)
            {
                Class = "shrink-0 text-muted",
                Style = FormattableString.Invariant($"font-size:{tokens.TypeXS:0.##}px;"),
            });
        }

        return new Div
        {
            Class = "flex items-center border-b border-border-subtle",
            Style = "height:48px;padding:0 12px;gap:12px;",
            Children = rowChildren,
        };
    }
}

/// <summary>Official <c>Corner.axaml</c> / <c>Corner.axaml.cs</c>: "Release notes" + Corner="Start" Feedback morph.</summary>
internal sealed partial class ActionMorphCornerDemoView : Component
{
    private static readonly IReadOnlyList<ActionMorphAction> s_feedbackActions =
    [
        new ActionMorphAction
        {
            Id = "bug",
            Label = "Report a problem",
            Description = "Something broke or looks wrong",
            Glyph = ArcIcons.TriangleAlert,
            Shortcut = "p",
            Title = "Report a problem",
            Placeholder = "What happened?",
            IsMultiline = true,
            SubmitLabel = "Send report",
            SuccessLabel = "Report sent",
        },
        new ActionMorphAction
        {
            Id = "idea",
            Label = "Share an idea",
            Description = "What would make it better",
            Glyph = ArcIcons.Lightbulb,
            Shortcut = "i",
            Title = "Share an idea",
            Placeholder = "I wish I could…",
            ChoicesLabel = "How much would it help?",
            Choices = ["A little", "A lot"],
            DefaultChoice = "A little",
            SubmitLabel = "Send idea",
            SuccessLabel = "Idea sent",
        },
    ];

    private readonly State<string> _log = new("Nothing sent yet.");

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;

        var card = new Div
        {
            Class = "relative w-full bg-surface-muted border border-border-subtle",
            Style = FormattableString.Invariant(
                $"width:520px;max-width:100%;height:340px;border-radius:{tokens.RadiusPanel:0.##}px;"),
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "padding:28px;gap:10px;",
                    Children =
                    [
                        new UIText("Release notes")
                        {
                            Class = "text-foreground",
                            Style = FormattableString.Invariant($"font-size:{tokens.TypeXL:0.##}px;font-weight:500;"),
                        },
                        new UIText("Exports now keep their layers, and large boards open about twice as fast. Tell us what you think with the button in the corner.")
                        {
                            Class = "text-secondary",
                            Style = FormattableString.Invariant($"font-size:{tokens.TypeSM:0.##}px;line-height:21px;"),
                        },
                    ],
                },
                new Div
                {
                    Style = "position:absolute;left:16px;bottom:16px;z-index:20;",
                    Children =
                    [
                        new ActionMorph
                        {
                            Label = "Feedback",
                            Corner = ActionMorphCorner.Start,
                            ResetAfter = TimeSpan.FromSeconds(2.4),
                            Actions = s_feedbackActions,
                            OnSubmit = submission =>
                            {
                                _log.Value = submission.Choice is { } choice
                                    ? $"Sent: {submission.Action.Label} ({choice})"
                                    : $"Sent: {submission.Action.Label}";
                            },
                        },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex flex-col items-center gap-3",
            Style = "width:520px;max-width:100%;",
            Children =
            [
                card,
                new UIText(_log.Value)
                {
                    Class = "text-secondary text-center",
                    Style = FormattableString.Invariant($"font-size:{tokens.TypeSM:0.##}px;"),
                },
            ],
        };
    }
}
