using System;
using System.Globalization;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Empathetic 4-step cancellation flow: reason picker -> tailored retention offer -> impact summary -> HoldToConfirm cancel with Keep Plan return.</summary>
public sealed partial class CancelFlow : Component
{
    private readonly State<int> _step = new(0); // 0=reason, 1=offer, 2=impact, 3=confirm
    private readonly State<string> _reason = new("too-expensive");
    private readonly State<string?> _outcome = new((string?)null); // kept, paused, discounted, canceled

    public string PlanName { get; set; } = "Pro Workspace";
    public string RenewalDate { get; set; } = "Jun 1, 2026";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int step = _step.Value;
        string reason = _reason.Value;
        string? outcome = _outcome.Value;

        if (!string.IsNullOrEmpty(outcome))
        {
            bool canceled = string.Equals(outcome, "canceled", StringComparison.Ordinal);
            string title = outcome switch
            {
                "paused" => "Subscription paused for 2 months",
                "discounted" => "30% loyalty credit applied",
                "kept" => "Your " + PlanName + " plan stays active",
                _ => "Subscription scheduled to cancel",
            };
            string desc = outcome switch
            {
                "paused" => "Your projects and settings remain safely frozen until Aug 1, 2026.",
                "discounted" => "Your next 3 invoices are reduced by 30%. Thanks for staying with us!",
                "kept" => "Nothing was changed. Your next renewal remains " + RenewalDate + ".",
                _ => "You keep full access through " + RenewalDate + ". You can reactivate anytime before then.",
            };

            return BlockParts.Shell(
                "arc-block-cancel-flow",
                Class,
                Rest,
                [
                    new Div
                    {
                        Class = "flex flex-col items-center gap-3.5 p-6 text-center",
                        Children =
                        [
                            new Div
                            {
                                Class = BlockParts.Cn("flex size-12 items-center justify-center rounded-pill", canceled ? "bg-warning-subtle text-warning" : "bg-success-subtle text-success"),
                                Children = [BlockParts.Glyph(canceled ? ArcIcons.Clock : ArcIcons.CircleCheck, "size-6")],
                            },
                            new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText(title)] },
                            new Div { Class = "text-xs text-secondary max-w-sm leading-relaxed", Children = [new UIText(desc)] },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => { _outcome.Value = null; _step.Value = 0; },
                                Children = [new UIText(canceled ? "Undo cancellation & keep plan" : "Restart flow")],
                            },
                        ],
                    },
                    new BlockAnnouncer { Message = title },
                ],
                "max-w-lg w-full");
        }

        var steps = new StepItem[]
        {
            new("Reason", null, step > 0 ? StepStatus.Completed : StepStatus.Active),
            new("Offer", null, step > 1 ? StepStatus.Completed : step == 1 ? StepStatus.Active : StepStatus.Pending),
            new("Impact", null, step > 2 ? StepStatus.Completed : step == 2 ? StepStatus.Active : StepStatus.Pending),
            new("Confirm", null, step == 3 ? StepStatus.Active : StepStatus.Pending),
        };

        var header = BlockParts.HeaderBar(
            "Cancel " + PlanName,
            "Step " + (step + 1).ToString(CultureInfo.InvariantCulture) + " of 4",
            new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                OnClick = _ => _outcome.Value = "kept",
                Children = [new UIText("Keep my plan")],
            },
            ArcIcons.Heart);

        Node content;
        if (step == 0)
        {
            content = new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText("What's prompting the change?")] },
                    new RadioGroup
                    {
                        Value = reason,
                        ValueChanged = v => _reason.Value = v,
                        Children =
                        [
                            new RadioGroupItem { Value = "too-expensive", Label = "Price is too high for our current usage" },
                            new RadioGroupItem { Value = "seasonal", Label = "Taking a break between projects" },
                            new RadioGroupItem { Value = "missing-feature", Label = "Missing an integration or feature we need" },
                            new RadioGroupItem { Value = "switching", Label = "Moving to another tool" },
                        ],
                    },
                ],
            };
        }
        else if (step == 1)
        {
            bool suggestPause = string.Equals(reason, "seasonal", StringComparison.Ordinal);
            content = new Div
            {
                Class = "flex flex-col gap-3.5 rounded-panel border border-accent/35 bg-accent-subtle/20 p-4",
                Children =
                [
                    new Badge { Variant = BadgeVariant.Accent, Class = "self-start", Children = [new UIText(suggestPause ? "Pause option" : "Loyalty offer")] },
                    new Div
                    {
                        Class = "text-sm font-semibold text-foreground",
                        Children = [new UIText(suggestPause ? "Pause billing for 2 months at $0" : "Stay on Pro with 30% off for 3 months")],
                    },
                    new Div
                    {
                        Class = "text-xs text-secondary leading-relaxed",
                        Children = [new UIText(suggestPause
                            ? "Keep all repositories, API keys, and roles safely archived while you're away."
                            : "Reduce your Pro plan from $240/mo to $168/mo while keeping every seat and integration active.")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        Class = "self-start",
                        OnClick = _ => _outcome.Value = suggestPause ? "paused" : "discounted",
                        Children = [new UIText(suggestPause ? "Accept 2-month pause" : "Apply 30% discount")],
                    },
                ],
            };
        }
        else if (step == 2)
        {
            content = new Div
            {
                Class = "flex flex-col gap-2.5",
                Children =
                [
                    new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText("What changes on " + RenewalDate)] },
                    new Alert
                    {
                        Tone = AlertTone.Warning,
                        Title = "14 team seats will move to read-only",
                        Description = "Custom domains, scheduled webhooks, and 90-day audit history will pause at the end of the billing cycle.",
                    },
                    new Div { Class = "text-xs text-secondary", Children = [new UIText("Your data is never deleted automatically — export anytime in CSV or JSON.")] },
                ],
            };
        }
        else
        {
            content = new Div
            {
                Class = "flex flex-col items-center gap-3.5 py-2 text-center",
                Children =
                [
                    new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Confirm subscription cancellation")] },
                    new Div { Class = "text-xs text-secondary max-w-sm", Children = [new UIText("Press and hold below to schedule cancellation for " + RenewalDate + ".")] },
                    new HoldToConfirm
                    {
                        Label = "Hold to cancel subscription",
                        ConfirmingLabel = "Canceling...",
                        ConfirmedLabel = "Canceled",
                        Variant = ButtonVariant.Danger,
                        Size = ControlSize.Medium,
                        OnConfirm = () => _outcome.Value = "canceled",
                    },
                ],
            };
        }

        var footer = new Div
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
                step < 3
                    ? new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _step.Value = step + 1,
                        Children = [new UIText(step == 1 ? "No thanks, continue" : "Continue"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-3.5")],
                    }
                    : new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ => _outcome.Value = "kept",
                        Children = [new UIText("Keep my plan")],
                    },
            ],
        };

        return BlockParts.Shell(
            "arc-block-cancel-flow",
            Class,
            Rest,
            [
                header,
                new Div { Class = "border-b border-border-subtle bg-surface-muted/20 px-5 py-3", Children = [new Stepper { Steps = steps, ActiveIndex = step }] },
                new Div { Class = "p-5", Children = [content] },
                footer,
            ],
            "max-w-lg w-full");
    }
}
