using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>A team member displayed in <see cref="TeamShowcase"/>.</summary>
public sealed record TeamMemberProfile(
    string Id,
    string Name,
    string Role,
    string Department,
    string Location,
    string Bio,
    PresenceStatus Status = PresenceStatus.Online);

/// <summary>
/// Team gallery with department filter pills, portrait avatar cards with click/focus bio reveal,
/// and live team headcount summary.
/// </summary>
public sealed partial class TeamShowcase : Component
{
    private static readonly TeamMemberProfile[] DefaultMembers =
    [
        new("m1", "Maya Lin", "VP of Design Systems", "Design", "San Francisco", "Leads typography, semantic color architecture, and spring motion standards across Arc.", PresenceStatus.Online),
        new("m2", "Devon Brooks", "Principal Runtime Engineer", "Engineering", "San Francisco", "Architect of the NativeAOT markup compiler and zero-reflection Tailwind generator.", PresenceStatus.Online),
        new("m3", "Sora Takahashi", "Staff Motion Designer", "Design", "Tokyo", "Crafts gesture physics, tactile micro-interactions, and reduced-motion fallbacks.", PresenceStatus.Away),
        new("m4", "Elena Alvarez", "Accessibility Lead", "Engineering", "London", "Owns roving keyboard focus, ARIA contracts, and high-contrast token verification.", PresenceStatus.Online),
        new("m5", "Noah Patel", "Head of Product", "Product", "New York", "Shapes enterprise commerce, analytics, and multi-agent block workflows with customers.", PresenceStatus.Busy),
        new("m6", "Hannah Kim", "Staff Graphics Engineer", "Engineering", "Singapore", "Builds linear-light mesh gradients, sparkline renderers, and crisp HiDPI vector pipelines.", PresenceStatus.Online),
    ];

    private readonly State<string> _department = new("All");
    private readonly State<string?> _revealedId = new("m1");

    public string Heading { get; set; } = "Meet the people behind Arc";
    public string Subheading { get; set; } = "Click any portrait card to read their bio and focus area.";
    public IReadOnlyList<TeamMemberProfile>? Members { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var members = Members is { Count: > 0 } ? Members : DefaultMembers;
        string dept = _department.Value;
        string? revealedId = _revealedId.Value;

        var departments = new List<string> { "All" };
        for (int i = 0; i < members.Count; i++)
        {
            if (!departments.Contains(members[i].Department)) departments.Add(members[i].Department);
        }

        var filtered = new List<TeamMemberProfile>();
        for (int i = 0; i < members.Count; i++)
        {
            if (dept == "All" || string.Equals(members[i].Department, dept, StringComparison.OrdinalIgnoreCase))
            {
                filtered.Add(members[i]);
            }
        }

        var pills = new NodeList();
        for (int i = 0; i < departments.Count; i++)
        {
            string d = departments[i];
            int count = d == "All" ? members.Count : CountDept(members, d);
            pills.Add(BlockParts.PillButton(d, d == dept, () => _department.Value = d, count.ToString(CultureInfo.InvariantCulture)));
        }

        var cards = new NodeList();
        for (int i = 0; i < filtered.Count; i++)
        {
            var member = filtered[i];
            bool open = member.Id == revealedId;
            string capturedId = member.Id;

            var cardChildren = new NodeList
            {
                new Div
                {
                    Class = "w-full flex items-start justify-between gap-3",
                    Children =
                    [
                        new Avatar { Key = "av-" + member.Id, Name = member.Name, Size = ControlSize.Large, Status = member.Status },
                        new Badge { Key = "dp-" + member.Id, Variant = open ? BadgeVariant.Accent : BadgeVariant.Outline, Children = [new UIText(member.Department)] },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(member.Name)] },
                        new Div { Class = "text-xs text-secondary", Children = [new UIText(member.Role)] },
                        new Div
                        {
                            Class = "inline-flex items-center gap-1 text-[11px] text-muted mt-0.5",
                            Children = [BlockParts.Glyph(ArcIcons.Pin, "size-3"), new UIText(member.Location)],
                        },
                    ],
                },
            };

            if (open)
            {
                cardChildren.Add(new Div
                {
                    Class = "mt-1 pt-3 border-t border-border-subtle text-xs text-secondary leading-relaxed",
                    Children = [new UIText(member.Bio)],
                });
            }
            else
            {
                cardChildren.Add(new Div
                {
                    Class = "mt-1 text-[11px] font-medium text-accent",
                    Children = [new UIText("Click to reveal bio")],
                });
            }

            var cardBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-mkt-card w-full text-left rounded-panel border p-4 flex flex-col items-stretch gap-3 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    open ? "border-accent bg-accent-subtle/25 shadow-resting" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ => _revealedId.Value = open ? null : capturedId,
                Children = cardChildren,
            };
            cardBtn.Attributes["type"] = "button";
            cardBtn.Attributes["aria-expanded"] = open ? "true" : "false";
            cards.Add(cardBtn);
        }

        var summaryBadge = new Badge
        {
            Variant = BadgeVariant.Secondary,
            Children = [new UIText(filtered.Count.ToString(CultureInfo.InvariantCulture) + " of " + members.Count.ToString(CultureInfo.InvariantCulture) + " members")],
        };

        return BlockParts.Shell(
            "arc-block-team-showcase",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, summaryBadge, ArcIcons.Users),
                new Div
                {
                    Class = "p-5 flex flex-col gap-4",
                    Children =
                    [
                        new Div { Class = "flex flex-wrap items-center gap-1.5", Children = pills },
                        new Div { Class = "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4", Children = cards },
                    ],
                },
            ]);
    }

    private static int CountDept(IReadOnlyList<TeamMemberProfile> list, string dept)
    {
        int count = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Department, dept, StringComparison.OrdinalIgnoreCase)) count++;
        }
        return count;
    }
}
