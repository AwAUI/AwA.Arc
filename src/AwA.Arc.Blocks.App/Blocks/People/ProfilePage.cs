using System;
using System.Globalization;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcTextarea = AwA.Arc.Textarea;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>User profile page with cover banner, avatar, about column with stats, Activity & Projects tabs, and Edit profile mode.</summary>
public sealed partial class ProfilePage : Component
{
    private readonly State<string> _name = new("Maya Lin");
    private readonly State<string> _role = new("Staff Systems Engineer");
    private readonly State<string> _location = new("San Francisco, CA");
    private readonly State<string> _bio = new("Building cross-platform UI runtimes, accessible design systems, and low-latency edge APIs.");
    private readonly State<string> _tab = new("activity");
    private readonly State<bool> _editing = new(false);
    private readonly State<string?> _savedBanner = new((string?)null);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool editing = _editing.Value;
        string tab = _tab.Value;

        var cover = new Div
        {
            Class = "arc-app-immersive-bg relative h-28 border-b border-border-subtle px-6 flex items-end justify-between pb-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-3.5",
                    Children =
                    [
                        new Avatar { Name = _name.Value, Size = ControlSize.Large, Status = PresenceStatus.Online },
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new Span { Class = "text-lg font-semibold tracking-tight text-foreground", Children = [new UIText(_name.Value)] },
                                new Span { Class = "text-xs text-secondary", Children = [new UIText(_role.Value + " · " + _location.Value)] },
                            ],
                        },
                    ],
                },
                new ArcButton
                {
                    Variant = editing ? ButtonVariant.Primary : ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        if (editing)
                        {
                            _editing.Value = false;
                            _savedBanner.Value = "Profile updated for " + _name.Value;
                        }
                        else
                        {
                            _editing.Value = true;
                            _savedBanner.Value = null;
                        }
                    },
                    Children =
                    [
                        BlockParts.Glyph(editing ? ArcIcons.Check : ArcIcons.Pencil, "size-3.5"),
                        new UIText(editing ? "Save profile" : "Edit profile"),
                    ],
                },
            ],
        };

        var leftCol = new NodeList();
        if (editing)
        {
            leftCol.Add(AppBlockHelpers.FieldLabel("Display name", new ArcInput
            {
                Value = _name.Value,
                ValueChanged = v => _name.Value = v,
                Size = ControlSize.Small,
            }));
            leftCol.Add(AppBlockHelpers.FieldLabel("Title", new ArcInput
            {
                Value = _role.Value,
                ValueChanged = v => _role.Value = v,
                Size = ControlSize.Small,
            }));
            leftCol.Add(AppBlockHelpers.FieldLabel("Location", new ArcInput
            {
                Value = _location.Value,
                ValueChanged = v => _location.Value = v,
                Size = ControlSize.Small,
            }));
            leftCol.Add(AppBlockHelpers.FieldLabel("Bio", new ArcTextarea
            {
                Value = _bio.Value,
                ValueChanged = v => _bio.Value = v,
                Rows = 3,
            }));
        }
        else
        {
            leftCol.Add(new Div { Class = "text-xs font-semibold uppercase tracking-wide text-muted", Children = [new UIText("About")] });
            leftCol.Add(new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(_bio.Value)] });
            leftCol.Add(new Div
            {
                Class = "grid grid-cols-3 gap-2 pt-2",
                Children =
                [
                    BlockParts.KpiTile("PRs merged", "142"),
                    BlockParts.KpiTile("Reviews", "89"),
                    BlockParts.KpiTile("Projects", "6"),
                ],
            });
            leftCol.Add(new Div
            {
                Class = "flex items-center gap-2 pt-1 text-xs text-muted",
                Children = [BlockParts.Glyph(ArcIcons.Mail, "size-3.5"), new UIText("maya@acme.dev")],
            });
        }

        Node rightContent = string.Equals(tab, "activity", StringComparison.Ordinal)
            ? new Timeline
            {
                Items =
                [
                    new("Merged PR #418: Refresh token grace window", "Approved by Alex Rivera · All 18 CI checks green", "2h ago", TimelineTone.Success, ArcIcons.GitBranch),
                    new("Published AwA.Arc.Blocks v2.4 preview", "Added 49 application blocks across 7 categories", "Yesterday", TimelineTone.Accent, ArcIcons.Package),
                    new("Reviewed Design Tokens contrast audit", "Signed off on dark-mode focus rings", "3d ago", TimelineTone.Default, ArcIcons.Palette),
                ],
            }
            : new Div
            {
                Class = "grid grid-cols-1 sm:grid-cols-2 gap-3",
                Children =
                [
                    ProjectCard("Arc Design System", "Lead Maintainer", "Active", BadgeVariant.Success, 0.84),
                    ProjectCard("Edge Auth Runtime", "Core Contributor", "v2.4 Beta", BadgeVariant.Secondary, 0.68),
                    ProjectCard("Docs Pipeline", "Owner", "Stable", BadgeVariant.Default, 0.95),
                    ProjectCard("Mobile Sync SDK", "Reviewer", "Planning", BadgeVariant.Warning, 0.35),
                ],
            };

        var rightCol = new Div
        {
            Class = "lg:col-span-3 flex flex-col gap-4",
            Children =
            [
                new SegmentedControl
                {
                    Size = ControlSize.Small,
                    Value = tab,
                    ValueChanged = v => _tab.Value = v,
                    Options =
                    [
                        new("activity", "Activity", ArcIcons.Activity),
                        new("projects", "Projects", ArcIcons.Folder),
                    ],
                },
                rightContent,
            ],
        };

        var body = new NodeList { cover };
        if (!string.IsNullOrEmpty(_savedBanner.Value))
        {
            body.Add(new Div
            {
                Class = "px-5 pt-4",
                Children = [new Alert { Tone = AlertTone.Success, Title = _savedBanner.Value }],
            });
        }

        body.Add(new Div
        {
            Class = "grid grid-cols-1 lg:grid-cols-5 gap-5 p-5",
            Children =
            [
                new Div { Class = "lg:col-span-2 flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4 self-start", Children = leftCol },
                rightCol,
            ],
        });
        body.Add(new BlockAnnouncer { Message = _savedBanner.Value });

        return BlockParts.Shell("arc-block-profile-page", Class, Rest, body);
    }

    private static Div ProjectCard(string name, string role, string status, BadgeVariant variant, double progress) =>
        new Div
        {
            Class = "flex flex-col gap-2.5 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(name)] },
                        new Badge { Variant = variant, Children = [new UIText(status)] },
                    ],
                },
                new Span { Class = "text-xs text-secondary", Children = [new UIText(role)] },
                BlockParts.ProgressBar(progress),
                new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(((int)(progress * 100)).ToString(CultureInfo.InvariantCulture) + "% milestone progress")] },
            ],
        };
}
