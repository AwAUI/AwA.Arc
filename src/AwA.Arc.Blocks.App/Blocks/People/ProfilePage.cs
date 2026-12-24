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
    private readonly State<string> _draftName = new("Maya Lin");
    private readonly State<string> _draftRole = new("Staff Systems Engineer");
    private readonly State<string> _draftLocation = new("San Francisco, CA");
    private readonly State<string> _draftBio = new("Building cross-platform UI runtimes, accessible design systems, and low-latency edge APIs.");
    private readonly State<string?> _editError = new((string?)null);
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
                editing
                    ? new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => CancelEdit(),
                                Children = [new UIText("Cancel")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ => SaveEdit(),
                                Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText("Save profile")],
                            },
                        ],
                    }
                    : new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => BeginEdit(),
                        Children = [BlockParts.Glyph(ArcIcons.Pencil, "size-3.5"), new UIText("Edit profile")],
                    },
            ],
        };

        var leftCol = new NodeList();
        if (editing)
        {
            leftCol.Add(AppBlockHelpers.FieldLabel("Display name", new ArcInput
            {
                Value = _draftName.Value,
                ValueChanged = v => { _draftName.Value = v; _editError.Value = null; },
                OnSubmit = _ => SaveEdit(),
                Invalid = !string.IsNullOrEmpty(_editError.Value),
                Size = ControlSize.Small,
            }, error: _editError.Value));
            leftCol.Add(AppBlockHelpers.FieldLabel("Title", new ArcInput
            {
                Value = _draftRole.Value,
                ValueChanged = v => _draftRole.Value = v,
                OnSubmit = _ => SaveEdit(),
                Size = ControlSize.Small,
            }));
            leftCol.Add(AppBlockHelpers.FieldLabel("Location", new ArcInput
            {
                Value = _draftLocation.Value,
                ValueChanged = v => _draftLocation.Value = v,
                OnSubmit = _ => SaveEdit(),
                Size = ControlSize.Small,
            }));
            leftCol.Add(AppBlockHelpers.FieldLabel("Bio", new ArcTextarea
            {
                Value = _draftBio.Value,
                ValueChanged = v => _draftBio.Value = v,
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

        var shell = BlockParts.Shell("arc-block-profile-page", Class, Rest, body);
        shell.OnKeyDown = e =>
        {
            if (_editing.Peek() && string.Equals(e.Key, "Escape", StringComparison.Ordinal))
            {
                e.PreventDefault();
                CancelEdit();
            }
        };
        return shell;
    }

    private void BeginEdit()
    {
        _draftName.Value = _name.Peek();
        _draftRole.Value = _role.Peek();
        _draftLocation.Value = _location.Peek();
        _draftBio.Value = _bio.Peek();
        _editError.Value = null;
        _savedBanner.Value = null;
        _editing.Value = true;
    }

    private void CancelEdit()
    {
        _draftName.Value = _name.Peek();
        _draftRole.Value = _role.Peek();
        _draftLocation.Value = _location.Peek();
        _draftBio.Value = _bio.Peek();
        _editError.Value = null;
        _editing.Value = false;
    }

    private void SaveEdit()
    {
        string nextName = _draftName.Value.Trim();
        if (string.IsNullOrEmpty(nextName))
        {
            _editError.Value = "Display name cannot be empty.";
            return;
        }
        _name.Value = nextName;
        _role.Value = _draftRole.Value.Trim();
        _location.Value = _draftLocation.Value.Trim();
        _bio.Value = _draftBio.Value.Trim();
        _editError.Value = null;
        _editing.Value = false;
        _savedBanner.Value = "Profile updated for " + nextName;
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
