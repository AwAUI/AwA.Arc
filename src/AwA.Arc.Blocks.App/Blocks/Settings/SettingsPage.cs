using System;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcSelect = AwA.Arc.Select;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Full multi-section settings shell: left navigation + account summary card, active section panel, and sticky unsaved-changes Save/Reset bar.</summary>
public sealed partial class SettingsPage : Component
{
    private sealed record NavSection(string Id, string Label, SvgDocument Icon);

    private static readonly NavSection[] Sections =
    [
        new("profile", "Profile", ArcIcons.User),
        new("notifications", "Notifications", ArcIcons.Bell),
        new("appearance", "Appearance", ArcIcons.Palette),
        new("billing", "Billing", ArcIcons.CreditCard),
        new("danger", "Danger zone", ArcIcons.TriangleAlert),
    ];

    private readonly State<string> _section = new("profile");
    private readonly State<string> _displayName = new("Maya Lin");
    private readonly State<string> _email = new("maya@acme.dev");
    private readonly State<bool> _emailDigest = new(true);
    private readonly State<bool> _mentionPush = new(true);
    private readonly State<string> _theme = new("system");
    private readonly State<string> _accent = new("cobalt");
    private readonly State<bool> _dirty = new(false);
    private readonly State<string?> _status = new((string?)null);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string active = _section.Value;
        bool dirty = _dirty.Value;

        // Left navigation rail + account summary
        var navButtons = new NodeList();
        foreach (var sec in Sections)
        {
            string sid = sec.Id;
            bool isSel = string.Equals(sid, active, StringComparison.Ordinal);
            bool isDanger = string.Equals(sid, "danger", StringComparison.Ordinal);
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-app-row flex w-full items-center gap-2.5 rounded-control px-3 py-2 text-left text-xs font-medium cursor-pointer outline-none",
                    isSel
                        ? isDanger ? "bg-danger-subtle text-danger font-semibold" : "bg-accent-subtle text-accent font-semibold"
                        : isDanger ? "text-danger/80 hover:bg-danger-subtle/50" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _section.Value = sid,
                Children =
                [
                    BlockParts.Glyph(sec.Icon, "size-4 shrink-0"),
                    new UIText(sec.Label),
                ],
            };
            btn.Attributes["type"] = "button";
            navButtons.Add(btn);
        }

        var leftRail = new Div
        {
            Class = "flex flex-col gap-4 border-b md:border-b-0 md:border-r border-border-subtle bg-surface-muted/20 p-4 md:w-60 shrink-0",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 rounded-panel border border-border bg-surface p-3",
                    Children =
                    [
                        new Avatar { Name = _displayName.Value, Size = ControlSize.Small, Status = PresenceStatus.Online },
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(_displayName.Value)] },
                                new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(_email.Value)] },
                            ],
                        },
                    ],
                },
                new Div { Class = "flex flex-col gap-0.5", Children = navButtons },
            ],
        };

        // Active section body
        Node sectionPanel = active switch
        {
            "notifications" => new Div
            {
                Class = "flex flex-col gap-4",
                Children =
                [
                    SectionHeading("Notifications", "Choose how and when your workspace alerts you."),
                    ToggleRow("Weekly activity digest", "Send a Monday morning summary of releases and mentions.", _emailDigest.Value, v => { _emailDigest.Value = v; _dirty.Value = true; }),
                    ToggleRow("Instant @mention alerts", "Push notifications when teammates mention you in reviews or docs.", _mentionPush.Value, v => { _mentionPush.Value = v; _dirty.Value = true; }),
                ],
            },
            "appearance" => new Div
            {
                Class = "flex flex-col gap-4",
                Children =
                [
                    SectionHeading("Appearance", "Personalize color mode and brand accent across devices."),
                    AppBlockHelpers.FieldLabel("Color mode", new SegmentedControl
                    {
                        Value = _theme.Value,
                        ValueChanged = v => { _theme.Value = v; _dirty.Value = true; },
                        Size = ControlSize.Small,
                        Options = [new("system", "System"), new("light", "Light"), new("dark", "Dark")],
                    }),
                    AppBlockHelpers.FieldLabel("Accent palette", new ArcSelect
                    {
                        Value = _accent.Value,
                        ValueChanged = v => { _accent.Value = v; _dirty.Value = true; },
                        Size = ControlSize.Small,
                        Class = "max-w-xs",
                        Options = [new("cobalt", "Cobalt"), new("emerald", "Emerald"), new("violet", "Violet"), new("amber", "Amber")],
                    }),
                ],
            },
            "billing" => new Div
            {
                Class = "flex flex-col gap-4",
                Children =
                [
                    SectionHeading("Billing summary", "Acme Studio is on the Pro Annual plan."),
                    new Div
                    {
                        Class = "grid grid-cols-1 sm:grid-cols-2 gap-3",
                        Children =
                        [
                            BlockParts.KpiTile("Current plan", "Pro · $240/mo"),
                            BlockParts.KpiTile("Active seats", "14 / 15"),
                        ],
                    },
                    new UsageMeter { Label = "Included API calls", Used = 720_000, Total = 1_000_000, Unit = "calls" },
                ],
            },
            "danger" => new Div
            {
                Class = "flex flex-col gap-4",
                Children =
                [
                    SectionHeading("Danger zone", "Irreversible workspace lifecycle actions."),
                    new Alert
                    {
                        Tone = AlertTone.Danger,
                        Title = "Delete workspace",
                        Description = "Permanently deletes all projects, API keys, and audit history. This cannot be undone.",
                    },
                    new Div
                    {
                        Class = "flex justify-start",
                        Children =
                        [
                            new HoldToConfirm
                            {
                                Label = "Hold to delete workspace",
                                ConfirmingLabel = "Deleting...",
                                ConfirmedLabel = "Deletion queued",
                                Variant = ButtonVariant.Danger,
                                Size = ControlSize.Small,
                                OnConfirm = () => _status.Value = "Workspace deletion request queued (demo mode)",
                            },
                        ],
                    },
                ],
            },
            _ => new Div
            {
                Class = "flex flex-col gap-4",
                Children =
                [
                    SectionHeading("Profile", "Public name and workspace email visible to teammates."),
                    AppBlockHelpers.FieldLabel("Display name", new ArcInput
                    {
                        Value = _displayName.Value,
                        ValueChanged = v => { _displayName.Value = v; _dirty.Value = true; },
                        Size = ControlSize.Small,
                        Class = "max-w-sm",
                    }),
                    AppBlockHelpers.FieldLabel("Email address", new ArcInput
                    {
                        Value = _email.Value,
                        ValueChanged = v => { _email.Value = v; _dirty.Value = true; },
                        InputType = "email",
                        Size = ControlSize.Small,
                        Class = "max-w-sm",
                    }),
                ],
            },
        };

        var body = new NodeList
        {
            new Div
            {
                Class = "flex flex-col md:flex-row min-h-[360px]",
                Children =
                [
                    leftRail,
                    new Div { Class = "flex-1 p-5 min-w-0", Children = [sectionPanel] },
                ],
            },
        };

        // Sticky unsaved-changes Save/Reset bar
        if (dirty)
        {
            body.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 border-t border-border bg-accent-subtle/30 px-5 py-3 flex-wrap",
                Children =
                [
                    new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText("You have unsaved changes")] },
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _displayName.Value = "Maya Lin";
                                    _email.Value = "maya@acme.dev";
                                    _emailDigest.Value = true;
                                    _mentionPush.Value = true;
                                    _theme.Value = "system";
                                    _accent.Value = "cobalt";
                                    _dirty.Value = false;
                                    _status.Value = "Reset unsaved changes";
                                },
                                Children = [new UIText("Reset")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _dirty.Value = false;
                                    _status.Value = "Saved settings changes";
                                },
                                Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText("Save changes")],
                            },
                        ],
                    },
                ],
            });
        }
        else if (!string.IsNullOrEmpty(_status.Value))
        {
            body.Add(new Div
            {
                Class = "border-t border-border-subtle bg-surface-muted/30 px-5 py-2.5 text-xs text-success",
                Children = [new UIText(_status.Value)],
            });
        }

        body.Add(new BlockAnnouncer { Message = _status.Value });

        return BlockParts.Shell("arc-block-settings-page", Class, Rest, body);
    }

    private static Div SectionHeading(string title, string subtitle) =>
        new Div
        {
            Class = "flex flex-col gap-0.5 border-b border-border-subtle pb-3",
            Children =
            [
                new Span { Class = "text-base font-semibold text-foreground", Children = [new UIText(title)] },
                new Span { Class = "text-xs text-secondary", Children = [new UIText(subtitle)] },
            ],
        };

    private static Div ToggleRow(string title, string desc, bool value, Action<bool> onChanged) =>
        new Div
        {
            Class = "flex items-center justify-between gap-3 rounded-panel border border-border bg-surface-raised p-3.5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(title)] },
                        new Span { Class = "text-xs text-secondary", Children = [new UIText(desc)] },
                    ],
                },
                new Switch { Checked = value, CheckedChanged = onChanged },
            ],
        };
}
