using System;
using System.Collections.Generic;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Key/value metric displayed in the footer of <see cref="HoverCardProfile"/>.</summary>
public sealed record HoverCardProfileStat(string Label, string Value);

/// <summary>
/// Structured rich user or workspace profile card built for <see cref="HoverCardContent"/>
/// (or standalone use) featuring avatar, verified/role badge, bio, stats, and follow/action toggle.
/// </summary>
public sealed partial class HoverCardProfile : Component
{
    private ControllableState<bool> _following => field ??= new();

    /// <summary>Display name of the person or entity.</summary>
    public string Name { get; set; } = "";

    /// <summary>Optional handle or email (e.g. "@ada").</summary>
    public string? Handle { get; set; }

    /// <summary>Optional role or status pill badge.</summary>
    public string? RoleBadge { get; set; }

    /// <summary>Optional biographical summary.</summary>
    public string? Bio { get; set; }

    /// <summary>Optional metadata footer line (e.g. location or join date).</summary>
    public string? Meta { get; set; }

    /// <summary>Optional initials override for the avatar.</summary>
    public string? Initials { get; set; }

    /// <summary>Presence status shown on the avatar (default <see cref="PresenceStatus.None"/>).</summary>
    public PresenceStatus Presence { get; set; } = PresenceStatus.None;

    /// <summary>Optional key/value profile statistics (e.g. Followers, Projects).</summary>
    public IReadOnlyList<HoverCardProfileStat>? Stats { get; set; }

    /// <summary>Optional primary action button label (e.g. "Follow").</summary>
    public string? ActionLabel { get; set; }

    /// <summary>Label shown when <see cref="Following"/> is true (default "Following").</summary>
    public string ActiveActionLabel { get; set; } = "Following";

    /// <summary>Controlled toggle state for the action button.</summary>
    public bool? Following { get; set; }

    /// <summary>Initial uncontrolled toggle state.</summary>
    public bool DefaultFollowing { get; set; }

    /// <summary>Invoked when the action/follow button toggles.</summary>
    public Action<bool>? FollowingChanged { get; set; }

    /// <summary>Invoked whenever the action button is clicked.</summary>
    public Action? OnAction { get; set; }

    /// <summary>Additional Tailwind classes merged onto the profile container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool isFollowing = _following.Sync(Following, DefaultFollowing, FollowingChanged);

        var headerRight = new NodeList(2);
        if (!string.IsNullOrEmpty(ActionLabel))
        {
            var actionBtn = new UIButton(isFollowing ? ActiveActionLabel : ActionLabel)
            {
                Class = ArcParts.Cn(
                    "inline-flex h-7 items-center rounded-pill px-3 text-xs font-medium arc-press-96 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isFollowing
                        ? "border border-border bg-surface text-foreground hover:bg-surface-muted"
                        : "bg-accent text-accent-foreground hover:bg-accent-strong"),
                OnClick = _ =>
                {
                    _following.Set(!isFollowing);
                    OnAction?.Invoke();
                },
            };
            actionBtn.Attributes["type"] = "button";
            actionBtn.Attributes["aria-pressed"] = isFollowing ? "true" : "false";
            actionBtn.Attributes["data-slot"] = "arc-hover-profile-action";
            headerRight.Add(actionBtn);
        }

        var topRow = new Div
        {
            Class = "flex items-start justify-between gap-3",
            Children =
            [
                new Avatar
                {
                    Name = Name,
                    Initials = Initials,
                    Size = ControlSize.Large,
                    Status = Presence,
                },
                new Div { Class = "flex items-center gap-1.5", Children = headerRight },
            ],
        };

        var nameRowChildren = new NodeList(2)
        {
            new UIText(Name) { Class = "truncate text-sm font-semibold text-foreground" },
        };
        if (!string.IsNullOrEmpty(RoleBadge))
        {
            nameRowChildren.Add(new Span(RoleBadge)
            {
                Class = "inline-flex shrink-0 items-center rounded-pill bg-accent-subtle px-2 py-0.5 text-[10px] font-medium text-accent",
            });
        }

        var children = new NodeList(5)
        {
            topRow,
            new Div
            {
                Class = "mt-2.5 flex flex-col gap-0.5",
                Children =
                [
                    new Div { Class = "flex items-center gap-1.5", Children = nameRowChildren },
                    !string.IsNullOrEmpty(Handle)
                        ? new UIText(Handle) { Class = "text-xs text-muted" }
                        : new Fragment(),
                ],
            },
        };

        if (!string.IsNullOrEmpty(Bio))
        {
            children.Add(new UIText(Bio) { Class = "mt-2 text-xs leading-relaxed text-secondary" });
        }

        if (!string.IsNullOrEmpty(Meta))
        {
            children.Add(new Div
            {
                Class = "mt-2 flex items-center gap-1.5 text-[11px] text-muted",
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Calendar, "size-3 shrink-0 pointer-events-none"),
                    new UIText(Meta),
                ],
            });
        }

        if (Stats is { Count: > 0 })
        {
            var statNodes = new NodeList(Stats.Count);
            for (int i = 0; i < Stats.Count; i++)
            {
                var s = Stats[i];
                statNodes.Add(new Div
                {
                    Class = "flex items-baseline gap-1 text-xs",
                    Children =
                    [
                        new UIText(s.Value) { Class = "font-semibold tabular-nums text-foreground" },
                        new UIText(s.Label) { Class = "text-muted" },
                    ],
                });
            }
            children.Add(new Div
            {
                Class = "mt-3 flex flex-wrap items-center gap-3 border-t border-border-subtle pt-2.5",
                Children = statNodes,
            });
        }

        var root = ArcParts.Style(
            new Div { Children = children },
            "arc-hover-card-profile",
            "flex w-full flex-col text-left",
            Class,
            Rest);
        root.Attributes["data-following"] = isFollowing ? "true" : "false";
        return root;
    }
}
