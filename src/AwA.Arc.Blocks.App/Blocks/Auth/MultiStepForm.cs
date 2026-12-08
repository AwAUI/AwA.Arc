using System;
using System.Globalization;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcSelect = AwA.Arc.Select;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>4-step card wizard with progress stepper, Back/Continue navigation, per-step validation, and completion summary state.</summary>
public sealed partial class MultiStepForm : Component
{
    private readonly State<int> _step = new(0);
    private readonly State<string> _workspaceName = new("Acme Studio");
    private readonly State<string> _slug = new("acme-studio");
    private readonly State<string> _teamSize = new("11-50");
    private readonly State<string> _primaryGoal = new("Product shipping");
    private readonly State<bool> _enableSso = new(true);
    private readonly State<bool> _completed = new(false);
    private readonly State<string?> _error = new((string?)null);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int step = _step.Value;
        bool done = _completed.Value;

        var steps = new StepItem[]
        {
            new("Workspace", "Name & URL", done || step > 0 ? StepStatus.Completed : StepStatus.Active),
            new("Team", "Size & focus", done || step > 1 ? StepStatus.Completed : step == 1 ? StepStatus.Active : StepStatus.Pending),
            new("Security", "Access defaults", done || step > 2 ? StepStatus.Completed : step == 2 ? StepStatus.Active : StepStatus.Pending),
            new("Review", "Launch setup", done ? StepStatus.Completed : step == 3 ? StepStatus.Active : StepStatus.Pending),
        };

        var header = BlockParts.HeaderBar(
            "Workspace setup",
            done ? "Configuration complete" : "Step " + (step + 1).ToString(CultureInfo.InvariantCulture) + " of 4",
            new Badge { Variant = done ? BadgeVariant.Success : BadgeVariant.Secondary, Children = [new UIText(done ? "Ready" : ((step + 1) * 25).ToString(CultureInfo.InvariantCulture) + "%")] },
            ArcIcons.Layers);

        var stepperBar = new Div
        {
            Class = "border-b border-border-subtle bg-surface-muted/30 px-5 py-4",
            Children = [new Stepper { Steps = steps, ActiveIndex = done ? 3 : step }],
        };

        Node stepContent;
        if (done)
        {
            stepContent = new Div
            {
                Class = "flex flex-col items-center gap-3 py-6 text-center",
                Children =
                [
                    new Div
                    {
                        Class = "flex size-12 items-center justify-center rounded-pill bg-success-subtle text-success",
                        Children = [BlockParts.Glyph(ArcIcons.CircleCheck, "size-6")],
                    },
                    new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText(_workspaceName.Value + " is live")] },
                    new Div { Class = "text-xs text-secondary max-w-sm", Children = [new UIText("Workspace URL https://app.arc.dev/" + _slug.Value + " has been provisioned for " + _teamSize.Value + " teammates.")] },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => { _completed.Value = false; _step.Value = 0; },
                        Children = [BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText("Edit setup")],
                    },
                ],
            };
        }
        else
        {
            stepContent = step switch
            {
                0 => new Div
                {
                    Class = "flex flex-col gap-3.5",
                    Children =
                    [
                        AppBlockHelpers.FieldLabel("Workspace name", new ArcInput
                        {
                            Value = _workspaceName.Value,
                            ValueChanged = v => { _workspaceName.Value = v; _error.Value = null; },
                            Placeholder = "Acme Studio",
                        }),
                        AppBlockHelpers.FieldLabel("Workspace URL slug", new ArcInput
                        {
                            Value = _slug.Value,
                            ValueChanged = v => { _slug.Value = v; _error.Value = null; },
                            Placeholder = "acme-studio",
                        }, hint: "Used in https://app.arc.dev/" + _slug.Value),
                    ],
                },
                1 => new Div
                {
                    Class = "flex flex-col gap-3.5",
                    Children =
                    [
                        AppBlockHelpers.FieldLabel("Team size", new ArcSelect
                        {
                            Value = _teamSize.Value,
                            ValueChanged = v => _teamSize.Value = v,
                            Options =
                            [
                                new("1-10", "1–10 people"),
                                new("11-50", "11–50 people"),
                                new("51-200", "51–200 people"),
                                new("200+", "200+ people"),
                            ],
                        }),
                        AppBlockHelpers.FieldLabel("Primary workflow", new ArcInput
                        {
                            Value = _primaryGoal.Value,
                            ValueChanged = v => { _primaryGoal.Value = v; _error.Value = null; },
                            Placeholder = "Product shipping, developer docs, etc.",
                        }),
                    ],
                },
                2 => new Div
                {
                    Class = "flex flex-col gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-3 rounded-panel border border-border bg-surface-raised p-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-0.5",
                                    Children =
                                    [
                                        new Span { Class = "text-sm font-medium text-foreground", Children = [new UIText("Require SSO / 2FA")] },
                                        new Span { Class = "text-xs text-secondary", Children = [new UIText("Enforce verified identity for all invited members.")] },
                                    ],
                                },
                                new Switch { Checked = _enableSso.Value, CheckedChanged = v => _enableSso.Value = v },
                            ],
                        },
                        new Alert
                        {
                            Tone = AlertTone.Info,
                            Title = "Audit logs enabled",
                            Description = "All workspace changes are recorded for 90 days on the Pro plan.",
                        },
                    ],
                },
                _ => new Div
                {
                    Class = "flex flex-col gap-2.5 rounded-panel border border-border bg-surface-muted/30 p-4 text-xs",
                    Children =
                    [
                        SummaryRow("Workspace", _workspaceName.Value),
                        SummaryRow("Slug", "app.arc.dev/" + _slug.Value),
                        SummaryRow("Team size", _teamSize.Value),
                        SummaryRow("Focus", _primaryGoal.Value),
                        SummaryRow("SSO / 2FA", _enableSso.Value ? "Enforced" : "Optional"),
                    ],
                },
            };
        }

        var contentStack = new NodeList { stepContent };
        if (!string.IsNullOrEmpty(_error.Value))
        {
            contentStack.Add(new Alert { Tone = AlertTone.Danger, Title = _error.Value });
        }

        var body = new NodeList
        {
            header,
            stepperBar,
            new Div { Class = "flex flex-col gap-3 p-5", Children = contentStack },
        };

        if (!done)
        {
            body.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 border-t border-border-subtle bg-surface-muted/30 px-5 py-3.5",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        Disabled = step == 0,
                        OnClick = _ => { _error.Value = null; _step.Value = Math.Max(0, step - 1); },
                        Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5"), new UIText("Back")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ => Advance(step),
                        Children =
                        [
                            new UIText(step == 3 ? "Launch workspace" : "Continue"),
                            BlockParts.Glyph(step == 3 ? ArcIcons.Check : ArcIcons.ArrowRight, "size-3.5"),
                        ],
                    },
                ],
            });
        }

        body.Add(new BlockAnnouncer { Message = _error.Value ?? (done ? "Workspace setup complete" : null) });

        return BlockParts.Shell("arc-block-multi-step-form", Class, Rest, body, "max-w-xl w-full");
    }

    private void Advance(int step)
    {
        if (step == 0 && (string.IsNullOrWhiteSpace(_workspaceName.Value) || string.IsNullOrWhiteSpace(_slug.Value)))
        {
            _error.Value = "Enter both a workspace name and URL slug.";
            return;
        }
        if (step == 1 && string.IsNullOrWhiteSpace(_primaryGoal.Value))
        {
            _error.Value = "Specify your team's primary workflow.";
            return;
        }
        _error.Value = null;
        if (step >= 3)
        {
            _completed.Value = true;
        }
        else
        {
            _step.Value = step + 1;
        }
    }

    private static Div SummaryRow(string key, string value) =>
        new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle pb-2 last:border-b-0 last:pb-0",
            Children =
            [
                new Span { Class = "text-muted", Children = [new UIText(key)] },
                new Span { Class = "font-medium text-foreground", Children = [new UIText(value)] },
            ],
        };
}
