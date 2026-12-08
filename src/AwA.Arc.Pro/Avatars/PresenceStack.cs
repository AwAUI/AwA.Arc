using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pro;

/// <summary>Live presence activity of a collaborator in <see cref="PresenceStack"/>.</summary>
public enum PresenceActivity
{
    Editing,
    Viewing,
    Typing,
    Idle,
}

/// <summary>Online collaborator descriptor for <see cref="PresenceStack"/>.</summary>
public sealed record PresenceUser(
    string Id,
    string Name,
    string? ActivityDetail = null,
    PresenceActivity Activity = PresenceActivity.Viewing);

/// <summary>
/// Arc Pro live presence stack: tight overlapping faces that never push neighbours on hover,
/// 2px inner-visual lift with a single gliding name label pill floating above the stack,
/// rolling +N counter, live active/typing/idle status indicators, and expandable roster popover.
/// </summary>
public sealed partial class PresenceStack : Component
{
    private readonly State<int> _hoveredIndex = new(-1);
    private readonly State<bool> _rosterOpen = new(false);

    // Remember last hovered user & index so the floating pill fades out cleanly without collapsing to empty text
    private PresenceUser? _lastHoveredUser;
    private int _lastHoveredIndex;

    public IReadOnlyList<PresenceUser> Users { get; set; } = Array.Empty<PresenceUser>();
    public int MaxVisible { get; set; } = 4;
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public string? SelfId { get; set; }
    public string Heading { get; set; } = "Here now";
    public bool ShowCount { get; set; } = true;
    public Action<PresenceUser>? OnUserClick { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var users = Users ?? Array.Empty<PresenceUser>();
        int maxVis = Math.Max(1, MaxVisible);
        int visibleCount = Math.Min(users.Count, maxVis);
        int overflow = Math.Max(0, users.Count - visibleCount);
        bool rosterOpen = _rosterOpen.Value;
        int hoveredIdx = _hoveredIndex.Value;
        if (hoveredIdx >= visibleCount) hoveredIdx = -1;

        float avatarDiameter = Size switch
        {
            ControlSize.Small => 32f,
            ControlSize.Large => 48f,
            _ => 40f,
        };
        float stepPx = avatarDiameter - 10f; // matches -ml-[10px]

        var avatarNodes = new NodeList(visibleCount + 1);

        for (int i = 0; i < visibleCount; i++)
        {
            int idx = i;
            var user = users[i];
            bool isIdle = user.Activity == PresenceActivity.Idle;
            bool isTyping = user.Activity == PresenceActivity.Typing;

            Node statusBadge;
            if (isTyping)
            {
                statusBadge = new Span
                {
                    Class = "pointer-events-none absolute -right-1 -bottom-0.5 inline-flex h-3.5 items-center gap-[2px] rounded-pill border-2 border-surface bg-foreground px-1",
                    Children =
                    [
                        new Span { Class = "arc-typing-dot-1 size-[3px] rounded-pill bg-background" },
                        new Span { Class = "arc-typing-dot-2 size-[3px] rounded-pill bg-background" },
                        new Span { Class = "arc-typing-dot-3 size-[3px] rounded-pill bg-background" },
                    ],
                };
            }
            else
            {
                statusBadge = new Span
                {
                    Class = ArcProParts.Cn(
                        "pointer-events-none absolute right-0 bottom-0 size-2.5 rounded-pill border-2 border-surface",
                        isIdle ? "bg-muted" : "bg-success"),
                };
            }

            // Inner visual wrapper lifts -2px on hover while the outer <button> hit-box stays stationary (zero edge flicker!)
            var visual = new Div
            {
                Class = ArcProParts.Cn(
                    "arc-presence-visual arc-presence-join relative inline-flex rounded-pill ring-2 ring-surface",
                    isIdle ? "opacity-[0.55]" : "opacity-100"),
                Children =
                [
                    new Avatar
                    {
                        Name = user.Name,
                        Size = Size,
                    },
                    statusBadge,
                ],
            };

            var btn = new UIButton
            {
                Key = user.Id,
                Class = ArcProParts.Cn(
                    "arc-presence-item relative inline-flex rounded-pill border-0 bg-transparent p-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    i > 0 ? "-ml-[10px]" : null),
                Style = FormattableString.Invariant($"z-index: {visibleCount - i};"),
                OnPointerEnter = _ => _hoveredIndex.Value = idx,
                OnPointerLeave = _ =>
                {
                    if (_hoveredIndex.Peek() == idx) _hoveredIndex.Value = -1;
                },
                OnFocusIn = _ => _hoveredIndex.Value = idx,
                OnFocusOut = _ =>
                {
                    if (_hoveredIndex.Peek() == idx) _hoveredIndex.Value = -1;
                },
                OnClick = _ => _rosterOpen.Value = !_rosterOpen.Peek(),
                Children = [visual],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = FormatName(user) + " — " + (user.ActivityDetail ?? user.Activity.ToString());
            btn.Attributes["data-slot"] = "arc-presence-avatar";
            btn.Attributes["data-activity"] = user.Activity switch
            {
                PresenceActivity.Editing => "editing",
                PresenceActivity.Typing => "typing",
                PresenceActivity.Viewing => "viewing",
                _ => "idle",
            };
            avatarNodes.Add(btn);
        }

        if (overflow > 0)
        {
            string chipSize = Size switch
            {
                ControlSize.Small => "size-8",
                ControlSize.Large => "size-12",
                _ => "size-10",
            };

            var overflowBtn = new UIButton
            {
                Key = "__arc-presence-overflow",
                Class = ArcProParts.Cn(
                    "-ml-[10px] relative inline-flex shrink-0 items-center justify-center rounded-pill border border-border bg-surface-muted p-0 text-[11px] font-semibold text-foreground ring-2 ring-surface arc-press-96 hover:bg-surface cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    chipSize),
                OnClick = _ => _rosterOpen.Value = !_rosterOpen.Peek(),
                Children =
                [
                    new Span("+") { Class = "text-[11px] font-semibold" },
                    new ArcRollingDigits { Text = overflow.ToString(CultureInfo.InvariantCulture), Class = "text-[11px] font-semibold tabular-nums" },
                ],
            };
            overflowBtn.Attributes["type"] = "button";
            overflowBtn.Attributes["aria-expanded"] = rosterOpen ? "true" : "false";
            overflowBtn.Attributes["aria-label"] = overflow.ToString(CultureInfo.InvariantCulture) + " more collaborators";
            overflowBtn.Attributes["data-slot"] = "arc-presence-overflow";
            avatarNodes.Add(overflowBtn);
        }

        var stack = new Div
        {
            Class = "arc-presence-stack relative inline-flex items-center",
            Children = avatarNodes,
        };
        stack.Attributes["data-slot"] = "arc-presence-stack";

        // Gliding name label floating smoothly above the hovered face (position: absolute -> ZERO layout shift!)
        PresenceUser? hoveredUser = hoveredIdx >= 0 && hoveredIdx < visibleCount ? users[hoveredIdx] : null;
        if (hoveredUser is not null)
        {
            _lastHoveredUser = hoveredUser;
            _lastHoveredIndex = hoveredIdx;
        }
        PresenceUser? displayUser = hoveredUser ?? _lastHoveredUser;
        int displayIdx = hoveredUser is not null ? hoveredIdx : Math.Clamp(_lastHoveredIndex, 0, Math.Max(0, visibleCount - 1));
        float labelX = displayIdx * stepPx + avatarDiameter * 0.5f;

        var labelPillInner = new Div
        {
            Class = "-translate-x-1/2 inline-flex items-center gap-1.5 rounded-pill border border-border bg-foreground px-2.5 py-1 text-[11px] font-medium whitespace-nowrap text-background shadow-raised",
            Children = displayUser is not null
                ?
                [
                    new UIText(FormatName(displayUser)),
                    new Span("· " + (displayUser.ActivityDetail ?? displayUser.Activity.ToString()))
                    {
                        Class = "opacity-75",
                    },
                ]
                : [],
        };
        labelPillInner.Attributes["data-slot"] = "arc-presence-summary";

        var glidingLabel = new Div
        {
            Class = "arc-presence-label pointer-events-none absolute -top-9 left-0 z-30",
            Style = FormattableString.Invariant(
                $"transform: translateX({labelX:0.#}px); opacity: {(hoveredUser is not null ? "1" : "0")};"),
            Children = [labelPillInner],
        };
        glidingLabel.Attributes["aria-hidden"] = "true";
        glidingLabel.Attributes["data-slot"] = "arc-presence-gliding-label";

        var stackWrapper = new Div
        {
            Class = "relative inline-flex items-center",
            Children = [glidingLabel, stack],
        };

        var rowChildren = new NodeList { stackWrapper };

        // Optional static count pill (fixed copy — NEVER resizes on hover so neighbours never shift!)
        if (ShowCount)
        {
            string countText = SelfId is not null && users.Count > 1
                ? FormattableString.Invariant($"You and {users.Count - 1} others")
                : FormattableString.Invariant($"{users.Count} here now");

            var countPill = new Div
            {
                Class = "ml-2.5 inline-flex shrink-0 items-center gap-1.5 whitespace-nowrap rounded-pill border border-border-subtle bg-surface-muted/70 px-2.5 py-1 text-xs text-secondary",
                Children =
                [
                    new Span { Class = "size-1.5 rounded-pill shrink-0 bg-success" },
                    new UIText(countText) { Class = "whitespace-nowrap text-xs font-medium text-foreground" },
                ],
            };
            countPill.Attributes["data-slot"] = "arc-presence-count";
            rowChildren.Add(countPill);
        }

        var rootChildren = new NodeList
        {
            new Div { Class = "inline-flex items-center", Children = rowChildren },
        };

        if (rosterOpen && users.Count > 0)
        {
            var rosterItems = new NodeList(users.Count + 1)
            {
                new Div
                {
                    Class = "flex items-center justify-between px-2.5 py-1.5 border-b border-border-subtle mb-1",
                    Children =
                    [
                        new UIText(Heading) { Class = "text-xs font-semibold text-foreground" },
                        new ArcRollingDigits { Text = users.Count.ToString(CultureInfo.InvariantCulture), Class = "text-xs font-semibold tabular-nums text-muted" },
                    ],
                },
            };

            for (int i = 0; i < users.Count; i++)
            {
                var u = users[i];
                var dotClass = u.Activity switch
                {
                    PresenceActivity.Typing => "bg-accent",
                    PresenceActivity.Idle => "bg-muted",
                    _ => "bg-success",
                };

                var itemBtn = new UIButton
                {
                    Key = u.Id,
                    Class = "flex w-full items-center justify-between gap-2.5 rounded-control border-0 bg-transparent px-2.5 py-1.5 text-left hover:bg-surface-muted transition-colors cursor-pointer",
                    OnClick = _ =>
                    {
                        OnUserClick?.Invoke(u);
                        _rosterOpen.Value = false;
                    },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-0 items-center gap-2.5",
                            Children =
                            [
                                new Avatar { Name = u.Name, Size = ControlSize.Small },
                                new Div
                                {
                                    Class = "flex min-w-0 flex-col",
                                    Children =
                                    [
                                        new UIText(FormatName(u)) { Class = "truncate text-xs font-medium text-foreground" },
                                        new UIText(u.ActivityDetail ?? (u.Activity == PresenceActivity.Typing ? "Typing…" : u.Activity == PresenceActivity.Idle ? "Idle" : "Active now"))
                                        {
                                            Class = "truncate text-[11px] text-muted",
                                        },
                                    ],
                                },
                            ],
                        },
                        new Span { Class = ArcProParts.Cn("size-2 rounded-pill shrink-0", dotClass) },
                    ],
                };
                itemBtn.Attributes["type"] = "button";
                rosterItems.Add(itemBtn);
            }

            var popover = new Div
            {
                Key = "__arc-presence-roster",
                Class = "mt-2 w-[288px] rounded-panel border border-border bg-surface-raised p-1.5 shadow-floating animate-arc-menu-in",
                Children = rosterItems,
            };
            popover.Attributes["data-slot"] = "arc-presence-roster";
            rootChildren.Add(popover);
        }

        return ArcProParts.Style(
            new Div { Children = rootChildren },
            "arc-presence-root",
            "inline-flex flex-col items-start pt-8",
            Class,
            Rest);
    }

    private string FormatName(PresenceUser u)
        => !string.IsNullOrEmpty(SelfId) && string.Equals(u.Id, SelfId, StringComparison.Ordinal)
            ? u.Name + " (you)"
            : u.Name;
}
