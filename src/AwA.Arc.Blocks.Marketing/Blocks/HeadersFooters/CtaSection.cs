using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Presentation variant of <see cref="CtaSection"/>.</summary>
public enum CtaVariant
{
    Centered,
    Split,
    Banner,
}

/// <summary>
/// Call-to-action block supporting 3 variants (Centered, Split with interactive setup checklist card,
/// and Dismissible Banner) with a live variant switcher.
/// </summary>
public sealed partial class CtaSection : Component
{
    private static readonly string[] SetupChecklist =
    [
        "Install AwA.Arc NuGet package",
        "Register semantic Tailwind theme tokens",
        "Drop in ready-made marketing & pricing blocks",
        "Ship NativeAOT binary across desktop & web",
    ];

    private readonly State<CtaVariant> _variant = new(CtaVariant.Split);
    private readonly State<int> _completedSteps = new(2);
    private readonly State<bool> _bannerDismissed = new(false);
    private readonly State<bool> _started = new(false);

    public string Heading { get; set; } = "Ship polished interfaces in half the time";
    public string Subheading { get; set; } = "Start with 145 accessible, NativeAOT-ready blocks backed by semantic design tokens.";
    public string PrimaryCta { get; set; } = "Start building free";
    public string SecondaryCta { get; set; } = "Browse blocks";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var variant = _variant.Value;
        int done = Math.Clamp(_completedSteps.Value, 0, SetupChecklist.Length);
        bool dismissed = _bannerDismissed.Value;
        bool started = _started.Value;

        var variantBar = new Div
        {
            Class = "flex items-center gap-1.5 flex-wrap",
            Children =
            [
                BlockParts.PillButton("Centered", variant == CtaVariant.Centered, () => _variant.Value = CtaVariant.Centered),
                BlockParts.PillButton("Split Checklist", variant == CtaVariant.Split, () => _variant.Value = CtaVariant.Split),
                BlockParts.PillButton("Banner", variant == CtaVariant.Banner, () => { _variant.Value = CtaVariant.Banner; _bannerDismissed.Value = false; }),
            ],
        };

        var ctaButtons = new Div
        {
            Class = "flex flex-wrap items-center gap-2.5",
            Children =
            [
                new Button
                {
                    Variant = ButtonVariant.Primary,
                    OnClick = _ => _started.Value = true,
                    Children =
                    [
                        new UIText(started ? "Workspace created" : PrimaryCta),
                        BlockParts.Glyph(started ? ArcIcons.Check : ArcIcons.ArrowRight, "size-4"),
                    ],
                },
                new Button
                {
                    Variant = ButtonVariant.Secondary,
                    OnClick = _ => _started.Value = false,
                    Children = [new UIText(SecondaryCta)],
                },
            ],
        };

        Node body;
        if (variant == CtaVariant.Centered)
        {
            body = new Div
            {
                Class = "p-8 flex flex-col items-center text-center gap-4 bg-surface-raised/60",
                Children =
                [
                    new Badge { Variant = BadgeVariant.Accent, ShowDot = true, Children = [new UIText("AwA.Arc v2.8")] },
                    new Div { Class = "text-2xl sm:text-3xl font-semibold tracking-tight text-foreground max-w-xl", Children = [new UIText(Heading)] },
                    new Div { Class = "text-sm text-secondary max-w-lg leading-relaxed", Children = [new UIText(Subheading)] },
                    ctaButtons,
                ],
            };
        }
        else if (variant == CtaVariant.Banner)
        {
            body = dismissed
                ? new Div
                {
                    Class = "p-6 flex items-center justify-between gap-4 text-xs text-muted",
                    Children =
                    [
                        new UIText("Banner dismissed."),
                        new Button
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _bannerDismissed.Value = false,
                            Children = [new UIText("Restore banner")],
                        },
                    ],
                }
                : new Div
                {
                    Class = "p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "rounded-panel border border-accent/40 bg-accent-subtle/35 px-5 py-4 flex flex-wrap items-center justify-between gap-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-3 min-w-0",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex size-9 shrink-0 items-center justify-center rounded-control bg-accent text-accent-foreground",
                                            Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-4")],
                                        },
                                        new Div
                                        {
                                            Class = "flex flex-col gap-0.5 min-w-0",
                                            Children =
                                            [
                                                new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(Heading)] },
                                                new Div { Class = "text-xs text-secondary", Children = [new UIText(Subheading)] },
                                            ],
                                        },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex items-center gap-2 shrink-0",
                                    Children =
                                    [
                                        new Button
                                        {
                                            Variant = ButtonVariant.Primary,
                                            Size = ControlSize.Small,
                                            OnClick = _ => _started.Value = true,
                                            Children = [new UIText(started ? "Ready!" : PrimaryCta)],
                                        },
                                        new Button
                                        {
                                            Variant = ButtonVariant.Ghost,
                                            Size = ControlSize.Small,
                                            OnClick = _ => _bannerDismissed.Value = true,
                                            Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                                        },
                                    ],
                                },
                            ],
                        },
                    ],
                };
        }
        else
        {
            var checkRows = new NodeList();
            for (int i = 0; i < SetupChecklist.Length; i++)
            {
                bool isDone = i < done;
                int captured = i + 1;
                checkRows.Add(new Div
                {
                    Class = "flex items-center gap-2.5 py-1.5 text-xs cursor-pointer",
                    OnClick = _ => _completedSteps.Value = isDone ? captured - 1 : captured,
                    Children =
                    [
                        new Div
                        {
                            Class = BlockParts.Cn(
                                "flex size-5 shrink-0 items-center justify-center rounded-pill border",
                                isDone ? "border-success bg-success text-background" : "border-border-strong bg-surface"),
                            Children = isDone ? [BlockParts.Glyph(ArcIcons.Check, "size-3")] : new NodeList(),
                        },
                        new Span
                        {
                            Class = isDone ? "text-foreground font-medium line-through opacity-75" : "text-foreground font-medium",
                            Children = [new UIText(SetupChecklist[i])],
                        },
                    ],
                });
            }

            var checklistCard = new Div
            {
                Class = "rounded-panel border border-border bg-surface-raised p-5 flex flex-col gap-3 shadow-resting",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold uppercase tracking-wider text-secondary", Children = [new UIText("5-minute setup")] },
                            new Badge { Variant = done == SetupChecklist.Length ? BadgeVariant.Success : BadgeVariant.Accent, Children = [new UIText(done.ToString(CultureInfo.InvariantCulture) + " / " + SetupChecklist.Length.ToString(CultureInfo.InvariantCulture))] },
                        ],
                    },
                    BlockParts.ProgressBar(done / (double)SetupChecklist.Length, done == SetupChecklist.Length ? "bg-success" : "bg-accent", "h-1.5"),
                    new Div { Class = "flex flex-col gap-1", Children = checkRows },
                    new Button
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _completedSteps.Value = done >= SetupChecklist.Length ? 0 : done + 1,
                        Children = [new UIText(done >= SetupChecklist.Length ? "Reset checklist" : "Complete next step")],
                    },
                ],
            };

            body = new Div
            {
                Class = "p-6 grid grid-cols-1 lg:grid-cols-2 gap-6 items-center",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-4",
                        Children =
                        [
                            new Badge { Variant = BadgeVariant.Accent, Children = [new UIText("Production Ready")] },
                            new Div { Class = "text-2xl font-semibold tracking-tight text-foreground leading-tight", Children = [new UIText(Heading)] },
                            new Div { Class = "text-sm text-secondary leading-relaxed", Children = [new UIText(Subheading)] },
                            ctaButtons,
                        ],
                    },
                    checklistCard,
                ],
            };
        }

        return BlockParts.Shell(
            "arc-block-cta-section",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Call to action", "Switch between centered, split setup checklist, and dismissible banner", variantBar, ArcIcons.Zap),
                body,
            ]);
    }
}
