using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcProgress = AwA.Arc.Progress;
using ArcTextarea = AwA.Arc.Textarea;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Step-by-step first-run survey supporting single-choice, multi-choice, and free-text questions, progress bar, Skip, and summary.</summary>
public sealed partial class OnboardingSurvey : Component
{
    private readonly State<int> _step = new(0); // 0=single, 1=multi, 2=text, 3=done
    private readonly State<string> _role = new("Engineering");
    private readonly State<HashSet<string>> _goals = new(new HashSet<string>(["Design systems", "Developer tools"], StringComparer.Ordinal));
    private readonly State<string> _note = new("");

    private static readonly string[] GoalOptions = ["Design systems", "Developer tools", "Analytics dashboards", "Team collaboration", "Customer portals"];

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int step = _step.Value;
        bool done = step >= 3;

        var header = BlockParts.HeaderBar(
            "Tailor your workspace",
            done ? "Preferences saved" : "Question " + (step + 1).ToString(CultureInfo.InvariantCulture) + " of 3",
            !done
                ? new ArcButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    OnClick = _ => _step.Value = 3,
                    Children = [new UIText("Skip survey")],
                }
                : new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("Complete")] },
            ArcIcons.Sparkles);

        var body = new NodeList
        {
            header,
            new Div
            {
                Class = "px-5 pt-4",
                Children = [new ArcProgress { Value = done ? 3 : step + 1, Max = 3, Tone = done ? ProgressTone.Success : ProgressTone.Accent }],
            },
        };

        if (done)
        {
            string noteText = _note.Value.Trim();
            var summaryChildren = new NodeList
            {
                new Div
                {
                    Class = "flex size-12 items-center justify-center rounded-pill bg-success-subtle text-success",
                    Children = [BlockParts.Glyph(ArcIcons.CircleCheck, "size-6")],
                },
                new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText("Thanks for sharing!")] },
                new Div
                {
                    Class = "text-xs text-secondary max-w-sm leading-relaxed",
                    Children = [new UIText("We configured templates for " + _role.Value + " focusing on " + (_goals.Value.Count > 0 ? string.Join(", ", _goals.Value) : "general workflows") + ".")],
                },
            };

            if (!string.IsNullOrEmpty(noteText))
            {
                summaryChildren.Add(new Div
                {
                    Class = "w-full max-w-sm rounded-panel border border-border-subtle bg-surface-muted/40 px-3.5 py-2.5 text-left text-xs text-secondary",
                    Children =
                    [
                        new Div { Class = "text-[11px] font-semibold text-muted mb-0.5", Children = [new UIText("Your note")] },
                        new Div { Class = "text-foreground", Children = [new UIText(noteText)] },
                    ],
                });
            }

            summaryChildren.Add(new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ =>
                {
                    _step.Value = 0;
                    _role.Value = "Engineering";
                    _goals.Value = new HashSet<string>(["Design systems", "Developer tools"], StringComparer.Ordinal);
                    _note.Value = "";
                },
                Children = [new UIText("Retake survey")],
            });

            body.Add(new Div
            {
                Class = "flex flex-col items-center gap-3 p-6 text-center",
                Children = summaryChildren,
            });
        }
        else
        {
            Node questionNode;
            if (step == 0)
            {
                questionNode = new Div
                {
                    Class = "flex flex-col gap-3",
                    Children =
                    [
                        new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Which team best describes your role?")] },
                        new RadioGroup
                        {
                            Value = _role.Value,
                            ValueChanged = v => _role.Value = v,
                            Children =
                            [
                                new RadioGroupItem { Value = "Engineering", Label = "Engineering & Platform" },
                                new RadioGroupItem { Value = "Design", Label = "Product Design" },
                                new RadioGroupItem { Value = "Product", Label = "Product Management" },
                                new RadioGroupItem { Value = "Operations", Label = "Operations & Security" },
                            ],
                        },
                    ],
                };
            }
            else if (step == 1)
            {
                var chips = new NodeList();
                var currentGoals = _goals.Value;
                foreach (string g in GoalOptions)
                {
                    string goal = g;
                    bool selected = currentGoals.Contains(goal);
                    chips.Add(BlockParts.PillButton(goal, selected, () =>
                    {
                        var next = new HashSet<string>(currentGoals, StringComparer.Ordinal);
                        if (!next.Add(goal)) next.Remove(goal);
                        _goals.Value = next;
                    }));
                }

                questionNode = new Div
                {
                    Class = "flex flex-col gap-3",
                    Children =
                    [
                        new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText("What are you building first? (Select all that apply)")] },
                        new Div { Class = "flex items-center gap-2 flex-wrap", Children = chips },
                    ],
                };
            }
            else
            {
                questionNode = new Div
                {
                    Class = "flex flex-col gap-3",
                    Children =
                    [
                        new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Anything else we should know? (Optional)")] },
                        new ArcTextarea
                        {
                            Value = _note.Value,
                            ValueChanged = v => _note.Value = v,
                            Placeholder = "Share a stack, migration timeline, or goal...",
                            Rows = 3,
                        },
                    ],
                };
            }

            body.Add(new Div { Class = "p-5", Children = [questionNode] });
            body.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/30 px-5 py-3.5",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Disabled = step == 0,
                        OnClick = _ => _step.Value = Math.Max(0, step - 1),
                        Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5"), new UIText("Back")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ => _step.Value = step + 1,
                        Children =
                        [
                            new UIText(step == 2 ? "Finish" : "Next"),
                            BlockParts.Glyph(step == 2 ? ArcIcons.Check : ArcIcons.ArrowRight, "size-3.5"),
                        ],
                    },
                ],
            });
        }

        body.Add(new BlockAnnouncer { Message = done ? "Onboarding survey completed" : null });

        return BlockParts.Shell("arc-block-onboarding-survey", Class, Rest, body, "max-w-lg w-full");
    }
}
