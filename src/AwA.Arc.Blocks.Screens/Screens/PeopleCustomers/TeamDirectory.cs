using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Directory member profile displayed in <see cref="TeamDirectory"/>.</summary>
public sealed record TeamDirectoryMember(
    BlockPerson Person,
    string Location,
    string Timezone,
    string ManagerId,
    string Bio,
    string[] Skills);

/// <summary>
/// Company people directory screen with live search bar, team filter pills (All, Engineering, Design, Product, Operations),
/// scrollable member list, and side profile pane displaying presence status, bio, timezone, clickable manager link,
/// and <see cref="CopyButton"/> for email.
/// </summary>
public sealed partial class TeamDirectory : Component
{
    private static readonly string[] Teams = ["All", "Engineering", "Design", "Product", "Operations"];

    private static readonly TeamDirectoryMember[] Members =
    [
        new(
            new BlockPerson("nadia", "Nadia Chen", "Principal Design Systems Engineer", "nadia@arc.example", "Engineering", "NC", PresenceStatus.Online),
            "San Francisco, US", "UTC-7 · 09:42 AM", "elena",
            "Leads component architecture, keyboard accessibility, and motion primitives across AwA.Arc.",
            ["Design Systems", "C# / AOT", "Accessibility"]),
        new(
            new BlockPerson("devon", "Devon Brooks", "Staff Rendering Engineer", "devon@arc.example", "Engineering", "DB", PresenceStatus.Online),
            "Seattle, US", "UTC-7 · 09:42 AM", "nadia",
            "Builds GPU-accelerated charts, layout engines, and high-throughput virtualization pipelines.",
            ["Graphics", "Charts", "Performance"]),
        new(
            new BlockPerson("sora", "Sora Takahashi", "Staff Product Designer", "sora@arc.example", "Design", "ST", PresenceStatus.Away),
            "Tokyo, JP", "UTC+9 · 01:42 AM", "elena",
            "Shapes semantic color tokens, typography scales, and full-page workspace patterns.",
            ["Visual Systems", "Prototyping", "Typography"]),
        new(
            new BlockPerson("liam", "Liam Patel", "Senior Product Manager", "liam@arc.example", "Product", "LP", PresenceStatus.Online),
            "London, UK", "UTC+1 · 05:42 PM", "elena",
            "Drives customer discovery, enterprise onboarding, and quarterly roadmap sequencing.",
            ["Roadmaps", "Analytics", "Enterprise"]),
        new(
            new BlockPerson("amara", "Amara Okafor", "Interaction Designer", "amara@arc.example", "Design", "AO", PresenceStatus.Busy),
            "Toronto, CA", "UTC-4 · 12:42 PM", "sora",
            "Designs calendar, inbox triage, and commerce workflows with tactile micro-interactions.",
            ["Interaction", "Motion", "User Research"]),
        new(
            new BlockPerson("elena", "Elena Rossi", "VP of Operations", "elena@arc.example", "Operations", "ER", PresenceStatus.Online),
            "New York, US", "UTC-4 · 12:42 PM", "",
            "Oversees finance, people operations, security compliance, and distributed team cadence.",
            ["Operations", "Finance", "Security"]),
        new(
            new BlockPerson("mateo", "Mateo Silva", "Platform Reliability Engineer", "mateo@arc.example", "Engineering", "MS", PresenceStatus.Offline),
            "Lisbon, PT", "UTC+1 · 05:42 PM", "nadia",
            "Maintains CI release pipelines, telemetry dashboards, and zero-downtime deployments.",
            ["CI/CD", "Observability", "Linux"]),
        new(
            new BlockPerson("hannah", "Hannah Lindqvist", "People Operations Lead", "hannah@arc.example", "Operations", "HL", PresenceStatus.Away),
            "Stockholm, SE", "UTC+2 · 06:42 PM", "elena",
            "Runs hiring loops, remote offsites, and onboarding playbooks across four timezones.",
            ["Onboarding", "Recruiting", "Culture"]),
    ];

    private readonly State<string> _search = new("");
    private readonly State<string> _team = new("All");
    private readonly State<string> _selectedId = new("nadia");
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Team directory";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string query = _search.Value.Trim();
        string team = _team.Value;

        var filtered = Members.Where(m =>
        {
            if (!string.Equals(team, "All", StringComparison.Ordinal) &&
                !string.Equals(m.Person.Team, team, StringComparison.Ordinal))
            {
                return false;
            }
            if (!string.IsNullOrEmpty(query) &&
                !m.Person.Name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !m.Person.Role.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !m.Person.Email.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !m.Location.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return true;
        }).ToList();

        var selected = filtered.FirstOrDefault(m => string.Equals(m.Person.Id, _selectedId.Value, StringComparison.Ordinal))
            ?? Members.FirstOrDefault(m => string.Equals(m.Person.Id, _selectedId.Value, StringComparison.Ordinal))
            ?? (filtered.Count > 0 ? filtered[0] : Members[0]);

        var pills = new NodeList();
        for (int i = 0; i < Teams.Length; i++)
        {
            string t = Teams[i];
            int count = string.Equals(t, "All", StringComparison.Ordinal)
                ? Members.Length
                : Members.Count(m => string.Equals(m.Person.Team, t, StringComparison.Ordinal));
            pills.Add(BlockParts.PillButton(t, string.Equals(team, t, StringComparison.Ordinal), () =>
            {
                _team.Value = t;
                _announcement.Value = "Filtered directory to " + t;
            }, count.ToString(CultureInfo.InvariantCulture)));
        }

        var toolbar = new Div
        {
            Class = "flex w-full items-center justify-between gap-3 flex-wrap",
            Children =
            [
                new Div { Class = "flex items-center gap-2 flex-wrap", Children = pills },
                new Badge
                {
                    Variant = BadgeVariant.Default,
                    Children = [new UIText(filtered.Count.ToString(CultureInfo.InvariantCulture) + " people")],
                },
            ],
        };

        var split = new Div
        {
            Class = "grid grid-cols-1 2xl:grid-cols-[minmax(0,1fr)_340px] gap-5 items-start",
            Children = [BuildMemberList(filtered, selected.Person.Id), BuildProfilePane(selected)],
        };

        var shell = new ScreenShell
        {
            Title = Title,
            Subtitle = "Search teammates by role, location, or department",
            Icon = ArcIcons.Users,
            SearchValue = _search.Value,
            SearchPlaceholder = "Search people...",
            SearchChanged = v => _search.Value = v,
            Toolbar = toolbar,
            Children = [split],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-team-directory", "w-full", Class, Rest);
    }

    private Div BuildMemberList(List<TeamDirectoryMember> members, string selectedId)
    {
        if (members.Count == 0)
        {
            return new Div
            {
                Class = "rounded-panel border border-dashed border-border bg-surface-muted/20 p-8 text-center text-xs text-muted",
                Children = [new UIText("No team members match your search.")],
            };
        }

        var rows = new NodeList();
        for (int i = 0; i < members.Count; i++)
        {
            var m = members[i];
            string id = m.Person.Id;
            bool selected = string.Equals(id, selectedId, StringComparison.Ordinal);

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-screen-tile flex w-full items-center justify-between gap-3 rounded-panel border px-3.5 py-3 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected ? "border-accent bg-accent-subtle/30 shadow-resting" : "border-border bg-surface hover:border-border-strong"),
                OnClick = _ =>
                {
                    _selectedId.Value = id;
                    _announcement.Value = "Viewing profile of " + m.Person.Name;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3 min-w-0",
                        Children =
                        [
                            new Avatar
                            {
                                Name = m.Person.Name,
                                Initials = m.Person.Initials,
                                Status = m.Person.Status,
                                Size = ControlSize.Medium,
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-0.5 min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-sm font-semibold text-foreground truncate", Children = [new UIText(m.Person.Name)] },
                                    new Span { Class = "text-xs text-secondary truncate", Children = [new UIText(m.Person.Role)] },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 shrink-0",
                        Children =
                        [
                            new Badge { Variant = BadgeVariant.Default, Children = [new UIText(m.Person.Team ?? "General")] },
                            new Span { Class = "hidden sm:inline text-[11px] text-muted", Children = [new UIText(m.Location)] },
                        ],
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            rows.Add(btn);
        }

        return new Div { Class = "flex flex-col gap-2 max-h-[520px] overflow-y-auto pr-1", Children = rows };
    }

    private Div BuildProfilePane(TeamDirectoryMember member)
    {
        var manager = string.IsNullOrEmpty(member.ManagerId)
            ? null
            : Members.FirstOrDefault(m => string.Equals(m.Person.Id, member.ManagerId, StringComparison.Ordinal));

        (string statusText, BadgeVariant statusVariant) = member.Person.Status switch
        {
            PresenceStatus.Online => ("Online", BadgeVariant.Success),
            PresenceStatus.Busy => ("In a meeting", BadgeVariant.Danger),
            PresenceStatus.Away => ("Away", BadgeVariant.Warning),
            _ => ("Offline", BadgeVariant.Default),
        };

        var skillBadges = new NodeList();
        for (int i = 0; i < member.Skills.Length; i++)
        {
            skillBadges.Add(new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(member.Skills[i])] });
        }

        var children = new NodeList
        {
            new Div
            {
                Class = "flex flex-col items-start gap-3 border-b border-border-subtle pb-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-start justify-between gap-3",
                        Children =
                        [
                            new Avatar
                            {
                                Name = member.Person.Name,
                                Initials = member.Person.Initials,
                                Status = member.Person.Status,
                                Size = ControlSize.Large,
                            },
                            new Badge { Variant = statusVariant, ShowDot = true, Children = [new UIText(statusText)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "text-lg font-semibold tracking-tight text-foreground", Children = [new UIText(member.Person.Name)] },
                            new Span { Class = "text-xs text-secondary", Children = [new UIText(member.Person.Role)] },
                        ],
                    },
                ],
            },
            new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(member.Bio)] },
            new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface px-3 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Mail, "size-3.5 text-muted"),
                            new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(member.Person.Email)] },
                        ],
                    },
                    new CopyButton
                    {
                        Text = member.Person.Email,
                        Label = "Copy",
                        CopiedLabel = "Copied",
                        Size = ControlSize.Small,
                        OnCopy = _ => _announcement.Value = "Copied email " + member.Person.Email,
                    },
                ],
            },
            new Div
            {
                Class = "flex flex-col gap-2 text-xs",
                Children =
                [
                    DetailRow("Department", member.Person.Team ?? "General"),
                    DetailRow("Location", member.Location),
                    DetailRow("Local time", member.Timezone),
                ],
            },
        };

        if (manager is not null)
        {
            string managerId = manager.Person.Id;
            var mgrBtn = new UIButton
            {
                Class = "flex w-full items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface px-3 py-2 text-left hover:border-border-strong cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    _selectedId.Value = managerId;
                    _team.Value = "All";
                    _announcement.Value = "Jumped to manager " + manager.Person.Name;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Avatar { Name = manager.Person.Name, Initials = manager.Person.Initials, Size = ControlSize.Small },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(manager.Person.Name)] },
                                    new Span { Class = "text-[10px] text-muted truncate", Children = [new UIText("Reports to")] },
                                ],
                            },
                        ],
                    },
                    BlockParts.Glyph(ArcIcons.ChevronRight, "size-3.5 text-muted"),
                ],
            };
            mgrBtn.Attributes["type"] = "button";
            children.Add(mgrBtn);
        }

        children.Add(new Div
        {
            Class = "flex flex-col gap-2 border-t border-border-subtle pt-3",
            Children =
            [
                new Span { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Focus areas")] },
                new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = skillBadges },
            ],
        });

        return new Div
        {
            Class = "flex flex-col gap-4 rounded-panel border border-border bg-surface-raised p-4",
            Children = children,
        };
    }

    private static Div DetailRow(string label, string value) => new()
    {
        Class = "flex items-center justify-between gap-2",
        Children =
        [
            new Span { Class = "text-muted", Children = [new UIText(label)] },
            new Span { Class = "font-medium text-foreground text-right", Children = [new UIText(value)] },
        ],
    };
}
