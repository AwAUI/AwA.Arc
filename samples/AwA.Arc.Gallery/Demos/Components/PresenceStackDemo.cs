using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Pro;
using AwAUI;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="PresenceStack"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to override <c>DemosPro</c>.
/// Demonstrates the live "Q3 launch plan" collaborator simulator (join pop + expanding pulse ring,
/// rolling +N overflow chip, gliding name + activity pill, 3-dot animated typing indicator, grouped
/// expandable roster popover, click-to-follow), Small/Medium/Large sizes with deterministic ring
/// identities, and Full / Reduced / Off motion compliance.
/// </summary>
public static partial class PresenceStackDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("presence-stack", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Preview",
                "Hover or arrow-key across faces to glide the single floating name + activity pill without shifting any neighbour. Simulate joins (scale-in + 720 ms pulse ring + polite announcement), toggle Typing/Editing/Viewing/Idle states, or open the grouped roster popover to click-to-follow.",
                toasts => new PresenceStackPreviewShowcase { Toasts = toasts },
                """
                using AwA.Arc.Pro;

                new PresenceStack
                {
                    MaxVisible = 4,
                    SelfId = "u1",
                    Heading = "Here now",
                    Users = collaborators,
                    OnUserClick = user => FollowCollaborator(user.Id),
                };
                """,
                IsHero: true,
                AwauiCode: """
                @using AwA.Arc.Pro

                <PresenceStack MaxVisible="4"
                               SelfId="u1"
                               Heading="Here now"
                               Users="@_collaborators" />
                """),
            new ComponentDemoSection(
                "Sizes, ring identities & count formats",
                "Small (32 px), Medium (40 px), and Large (48 px) circular avatars in deterministic FNV-1a series rings (or custom cursor colors) that dim to 0.45 opacity when idle. Use CountLabel for TKCode.Arc-style rolling \"N viewing\" counters.",
                _ => new PresenceStackSizesShowcase(),
                """
                new PresenceStack
                {
                    Size = ControlSize.Small,
                    MaxVisible = 4,
                    CountLabel = "viewing",
                    Users = viewers,
                };
                """),
            new ComponentDemoSection(
                "Reduced & Off motion",
                "Under Reduced motion, hover lift, join pulse rings, spatial pill glide, and typing dot waves settle quietly into brief opacity crossfades. Under Off motion every state change snaps immediately with zero animation timers.",
                _ => new PresenceStackMotionShowcase(),
                """
                new PresenceStack
                {
                    MotionLevel = ArcMotionLevel.Reduced,
                    MaxVisible = 4,
                    Users = collaborators,
                };
                """),
        ],
        [
            new("Users", "IReadOnlyList<PresenceUser>", "[]", "Online collaborators with activity state (Editing, Viewing, Typing, Idle), detail, optional AvatarSrc, and RingColor."),
            new("MaxVisible", "int", "4", "Maximum visible faces before folding the rest into the rolling +N overflow chip (clamped 1..12)."),
            new("Size", "ControlSize", "Medium", "Avatar diameter preset: Small (32 px), Medium (40 px), or Large (48 px)."),
            new("SelfId", "string?", "null", "Collaborator Id marked with \" (you)\" in the gliding pill, roster, and accessible labels."),
            new("IsNewestFirst", "bool", "false", "When true, displays the most recent collaborator first and on top (TKCode.Arc parity)."),
            new("Heading", "string", "\"Here now\"", "Header title inside the expandable roster popover."),
            new("ShowCount", "bool", "true", "Displays the rolling collaborator count pill beside the avatar stack."),
            new("CountLabel", "string?", "null", "Optional suffix after the rolling count (e.g. \"viewing\"); null uses default Arc Pro copy."),
            new("GroupRosterByActivity", "bool", "true", "Groups and sorts roster rows by live activity (Typing → Editing → Viewing → Idle)."),
            new("AnnouncesChanges", "bool", "true", "Polite aria-live announcements for post-mount joins and leaves."),
            new("MotionLevel", "ArcMotionLevel?", "null", "Optional per-instance motion override (Full, Reduced, Off); null inherits theme motion."),
            new("OnUserClick", "Action<PresenceUser>?", "null", "Invoked when a collaborator row in the roster popover is clicked (e.g. follow cursor)."),
        ]);
}

internal sealed partial class PresenceStackPreviewShowcase : Component
{
    private static readonly PresenceUser[] s_initialUsers =
    [
        new("u1", "Mira Holt", "Editing Pricing", PresenceActivity.Editing),
        new("u2", "Tobias Brandt", "Typing in Summary\u2026", PresenceActivity.Typing),
        new("u3", "Chloe Nguyen", "Viewing Roadmap", PresenceActivity.Viewing),
        new("u4", "Daniel Kim", "Idle \u00b7 4m ago", PresenceActivity.Idle),
        new("u5", "Samira Patel", "Reviewing Copy", PresenceActivity.Viewing),
        new("u6", "Owen Park", "Editing Timeline", PresenceActivity.Editing),
    ];

    private static readonly PresenceUser[] s_guestPool =
    [
        new("g1", "Elena Gomez", "Viewing Launch checklist", PresenceActivity.Viewing),
        new("g2", "Marcus Cole", "Typing in Q&A\u2026", PresenceActivity.Typing),
        new("g3", "Zoe Lindqvist", "Editing Metrics", PresenceActivity.Editing),
        new("g4", "Noah Park", "Viewing Architecture", PresenceActivity.Viewing),
    ];

    private readonly State<List<PresenceUser>> _users = new(() => new List<PresenceUser>(s_initialUsers));
    private readonly State<ControlSize> _size = new(ControlSize.Medium);
    private readonly State<bool> _newestFirst = new(false);
    private readonly State<string?> _following = new((string?)null);
    private readonly State<string> _lastEvent = new("Hover a face to glide the label, or click +N to inspect everyone.");
    private int _guestCursor;

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        var users = _users.Value;
        var size = _size.Value;
        bool newestFirst = _newestFirst.Value;
        string? following = _following.Value;

        var sizeSwitcher = new ArcSegmentedControl
        {
            Size = ControlSize.Small,
            Value = size.ToString(),
            Options =
            [
                new("Small", "Small"),
                new("Medium", "Medium"),
                new("Large", "Large"),
            ],
            OnValueChange = v => _size.Value = v switch
            {
                "Small" => ControlSize.Small,
                "Large" => ControlSize.Large,
                _ => ControlSize.Medium,
            },
        };

        var joinBtn = new UIButton("+ Join")
        {
            Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
            OnClick = _ =>
            {
                var next = new List<PresenceUser>(_users.Peek());
                var template = s_guestPool[_guestCursor % s_guestPool.Length];
                _guestCursor++;
                string uniqueId = template.Id + "-" + _guestCursor.ToString(CultureInfo.InvariantCulture);
                var newcomer = template with { Id = uniqueId };
                next.Add(newcomer);
                _users.Value = next;
                _lastEvent.Value = newcomer.Name + " joined";
            },
        };
        joinBtn.Attributes["type"] = "button";

        var leaveBtn = new UIButton("\u2212 Leave")
        {
            Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
            OnClick = _ =>
            {
                var cur = _users.Peek();
                if (cur.Count <= 2) return;
                var removed = cur[^1];
                var next = new List<PresenceUser>(cur);
                next.RemoveAt(next.Count - 1);
                _users.Value = next;
                _lastEvent.Value = removed.Name + " left";
            },
        };
        leaveBtn.Attributes["type"] = "button";

        var cycleBtn = new UIButton("Cycle activity")
        {
            Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
            OnClick = _ =>
            {
                var cur = _users.Peek();
                if (cur.Count < 2) return;
                var next = new List<PresenceUser>(cur);
                var u = next[1];
                var nextAct = u.Activity switch
                {
                    PresenceActivity.Typing => PresenceActivity.Editing,
                    PresenceActivity.Editing => PresenceActivity.Viewing,
                    PresenceActivity.Viewing => PresenceActivity.Idle,
                    _ => PresenceActivity.Typing,
                };
                string nextDetail = nextAct switch
                {
                    PresenceActivity.Typing => "Typing in Summary\u2026",
                    PresenceActivity.Editing => "Editing Pricing",
                    PresenceActivity.Viewing => "Viewing Roadmap",
                    _ => "Idle \u00b7 2m ago",
                };
                next[1] = u with { Activity = nextAct, ActivityDetail = nextDetail };
                _users.Value = next;
                _lastEvent.Value = $"{u.Name} is now {PresenceStackMath.FormatActivityBadge(nextAct)}";
            },
        };
        cycleBtn.Attributes["type"] = "button";

        var orderBtn = new UIButton(newestFirst ? "Order: Newest first" : "Order: List order")
        {
            Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
            OnClick = _ => _newestFirst.Value = !_newestFirst.Peek(),
        };
        orderBtn.Attributes["type"] = "button";

        var headerChildren = new NodeList(2)
        {
            new Div
            {
                Class = "flex flex-col gap-0.5",
                Children =
                [
                    new UIText("Q3 launch plan") { Class = "text-sm font-semibold text-foreground" },
                    new UIText(following is not null ? $"Following {following}" : $"You and {Math.Max(0, users.Count - 1)} others")
                    {
                        Class = following is not null ? "text-xs font-medium text-accent" : "text-xs text-secondary",
                    },
                ],
            },
            new PresenceStack
            {
                MaxVisible = 4,
                Size = size,
                SelfId = "u1",
                IsNewestFirst = newestFirst,
                ShowCount = true,
                Users = users,
                OnUserClick = u =>
                {
                    _following.Value = u.Name;
                    _lastEvent.Value = $"Following {u.Name} ({PresenceStackMath.FormatActivityDetail(u)})";
                    Toasts?.Show("Following " + u.Name, PresenceStackMath.FormatActivityDetail(u), ToastTone.Info, 1800);
                },
            },
        };

        return new Div
        {
            Class = "flex w-full max-w-[640px] flex-col gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
            Children =
            [
                new Div { Class = "flex flex-wrap items-center justify-between gap-3", Children = headerChildren },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-3",
                    Children =
                    [
                        new Div { Class = "flex flex-wrap items-center gap-1.5", Children = [joinBtn, leaveBtn, cycleBtn, orderBtn] },
                        sizeSwitcher,
                    ],
                },
                new UIText(_lastEvent.Value) { Class = "text-[11px] text-muted" },
            ],
        };
    }
}

internal sealed partial class PresenceStackSizesShowcase : Component
{
    private static readonly PresenceUser[] s_viewers =
    [
        new("s1", "Avery Kim", "Editing Design tokens", PresenceActivity.Editing),
        new("s2", "Sora Lin", "Typing comment\u2026", PresenceActivity.Typing),
        new("s3", "Milo Reyes", "Viewing Charts", PresenceActivity.Viewing) { RingColor = new Color(0.92f, 0.36f, 0.24f, 1f) },
        new("s4", "Ida Lind", "Away \u00b7 6m", PresenceActivity.Idle),
        new("s5", "Elena Novak", "Reviewing PR #412", PresenceActivity.Viewing),
        new("s6", "Noah Park", "Editing DataGrid", PresenceActivity.Editing),
    ];

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full max-w-[640px] flex-col gap-5 rounded-surface border border-border bg-surface p-5 shadow-resting",
            Children =
            [
                BuildRow("Small (32 px)", ControlSize.Small, "viewing"),
                BuildRow("Medium (40 px)", ControlSize.Medium, "viewing"),
                BuildRow("Large (48 px)", ControlSize.Large, "collaborators"),
            ],
        };
    }

    private static Node BuildRow(string caption, ControlSize size, string countLabel)
    {
        return new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-3 border-b border-border-subtle pb-4 last:border-b-0 last:pb-0",
            Children =
            [
                new UIText(caption) { Class = "text-xs font-medium text-secondary" },
                new PresenceStack
                {
                    Size = size,
                    MaxVisible = 4,
                    CountLabel = countLabel,
                    Users = s_viewers,
                },
            ],
        };
    }
}

internal sealed partial class PresenceStackMotionShowcase : Component
{
    private static readonly PresenceUser[] s_team =
    [
        new("m1", "Mira Holt", "Editing Tokens", PresenceActivity.Editing),
        new("m2", "Tobias Brandt", "Typing in Specs\u2026", PresenceActivity.Typing),
        new("m3", "Chloe Nguyen", "Viewing Overview", PresenceActivity.Viewing),
        new("m4", "Daniel Kim", "Idle \u00b7 5m", PresenceActivity.Idle),
        new("m5", "Samira Patel", "Reviewing Diff", PresenceActivity.Viewing),
    ];

    private readonly State<ArcMotionLevel> _motion = new(ArcMotionLevel.Reduced);

    protected override Node Build()
    {
        var motion = _motion.Value;
        var selector = new ArcSegmentedControl
        {
            Size = ControlSize.Small,
            Value = motion.ToString(),
            Options =
            [
                new("Full", "Full"),
                new("Reduced", "Reduced"),
                new("Off", "Off"),
            ],
            OnValueChange = v => _motion.Value = v switch
            {
                "Full" => ArcMotionLevel.Full,
                "Off" => ArcMotionLevel.Off,
                _ => ArcMotionLevel.Reduced,
            },
        };

        return new Div
        {
            Class = "flex w-full max-w-[640px] flex-col gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-3",
                    Children =
                    [
                        new UIText("Motion level") { Class = "text-xs font-medium text-secondary" },
                        selector,
                    ],
                },
                new PresenceStack
                {
                    MaxVisible = 3,
                    SelfId = "m1",
                    MotionLevel = motion,
                    Users = s_team,
                },
            ],
        };
    }
}
