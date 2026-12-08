using System;
using System.Globalization;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Compact first-run onboarding card stepping through 4 milestones (Workspace, Files, Team, Ready) with changing visual artwork.</summary>
public sealed partial class OnboardingIllustration : Component
{
    private sealed record Milestone(string Key, string Label, string Title, string Description, SvgDocument Icon, BlockStatusTone Tone);

    private static readonly Milestone[] Milestones =
    [
        new("workspace", "Workspace", "Start with a clean workspace", "Your space holds repositories, specs, and environments under one unified roof.", ArcIcons.Box, BlockStatusTone.Neutral),
        new("files", "Files", "Import your docs & assets", "Drop Markdown guides, CSV datasets, or connect Git to sync everything automatically.", ArcIcons.FolderOpen, BlockStatusTone.Accent),
        new("team", "Team", "Bring your teammates in", "Assign roles, review diffs together, and track milestones in real time.", ArcIcons.Users, BlockStatusTone.Warning),
        new("ready", "Ready", "You're ready to ship", "Everything is wired up with automated checks, alerts, and live previews.", ArcIcons.Trophy, BlockStatusTone.Success),
    ];

    private readonly State<int> _index = new(0);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int idx = Math.Clamp(_index.Value, 0, Milestones.Length - 1);
        var current = Milestones[idx];

        string badgeBg = current.Tone switch
        {
            BlockStatusTone.Accent => "bg-accent-subtle border-accent/30 text-accent",
            BlockStatusTone.Success => "bg-success-subtle border-success/30 text-success",
            BlockStatusTone.Warning => "bg-warning-subtle border-warning/30 text-warning",
            _ => "bg-surface-muted border-border text-foreground",
        };

        var dots = new NodeList();
        for (int i = 0; i < Milestones.Length; i++)
        {
            int target = i;
            bool active = i == idx;
            dots.Add(BlockParts.PillButton(Milestones[i].Label, active, () => _index.Value = target));
        }

        // Visual illustration stage that morphs per milestone
        var orbitalItems = new NodeList();
        if (idx >= 1)
        {
            orbitalItems.Add(new Badge { Variant = BadgeVariant.Secondary, Children = [BlockParts.Glyph(ArcIcons.FileText, "size-3"), new UIText("docs.md")] });
        }
        if (idx >= 2)
        {
            orbitalItems.Add(new AvatarGroup { Size = ControlSize.Small, Max = 3, Items = [("Maya Lin", null), ("Devon Brooks", null), ("Priya Nair", null)] });
        }
        if (idx >= 3)
        {
            orbitalItems.Add(new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("Verified")] });
        }

        var stage = new Div
        {
            Class = "flex flex-col items-center justify-center gap-3 rounded-panel border border-border-subtle bg-surface-muted/40 p-6 min-h-[160px]",
            Children =
            [
                new Div
                {
                    Class = BlockParts.Cn("flex size-16 items-center justify-center rounded-surface border-2 shadow-resting", badgeBg),
                    Children = [BlockParts.Glyph(current.Icon, "size-7")],
                },
                orbitalItems.Count > 0
                    ? new Div { Class = "flex items-center justify-center gap-2 flex-wrap", Children = orbitalItems }
                    : new Span { Class = "text-[11px] text-muted", Children = [new UIText("Empty canvas ready for setup")] },
            ],
        };

        var body = new NodeList
        {
            new Div { Class = "flex items-center justify-center gap-1.5 flex-wrap border-b border-border-subtle p-3.5", Children = dots },
            new Div
            {
                Class = "flex flex-col gap-3.5 p-5",
                Children =
                [
                    stage,
                    new Div
                    {
                        Class = "flex flex-col gap-1 text-center",
                        Children =
                        [
                            new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText(current.Title)] },
                            new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(current.Description)] },
                        ],
                    },
                    BlockParts.ProgressBar((idx + 1) / (double)Milestones.Length),
                ],
            },
            new Div
            {
                Class = "flex items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/30 px-5 py-3",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Disabled = idx == 0,
                        OnClick = _ => _index.Value = Math.Max(0, idx - 1),
                        Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5"), new UIText("Back")],
                    },
                    new Span
                    {
                        Class = "text-xs text-muted tabular-nums",
                        Children = [new UIText((idx + 1).ToString(CultureInfo.InvariantCulture) + " / " + Milestones.Length.ToString(CultureInfo.InvariantCulture))],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ => _index.Value = (idx + 1) % Milestones.Length,
                        Children =
                        [
                            new UIText(idx == Milestones.Length - 1 ? "Restart" : "Next"),
                            BlockParts.Glyph(idx == Milestones.Length - 1 ? ArcIcons.RotateCcw : ArcIcons.ArrowRight, "size-3.5"),
                        ],
                    },
                ],
            },
            new BlockAnnouncer { Message = "Onboarding step: " + current.Label },
        };

        return BlockParts.Shell("arc-block-onboarding-illustration", Class, Rest, body, "max-w-md w-full");
    }
}
