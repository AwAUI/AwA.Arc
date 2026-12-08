using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSelect = AwA.Arc.Select;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Workspace navigation sidebar with workspace switcher, sections, nested pages, unread counts, active indicator, and icon collapse toggle.</summary>
public sealed partial class Sidebar : Component
{
    public sealed record SidebarSection(string Title, IReadOnlyList<BlockNavItem> Items);

    private readonly State<string> _workspace = new("acme");
    private readonly State<string> _activeId = new("dashboard");
    private readonly State<bool> _collapsed = new(false);
    private readonly State<HashSet<string>> _expandedIds = new(new HashSet<string>(StringComparer.Ordinal) { "projects" });

    public IReadOnlyList<SelectOption> Workspaces { get; set; } =
    [
        new("acme", "Acme Studio", "Pro · 14 seats"),
        new("northstar", "Northstar Labs", "Enterprise · 48 seats"),
        new("sandbox", "Personal Sandbox", "Free · 1 seat"),
    ];

    public IReadOnlyList<SidebarSection> Sections { get; set; } = DefaultSections();
    public Action<string>? ItemSelected { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static IReadOnlyList<SidebarSection> DefaultSections() =>
    [
        new("Workspace",
        [
            new("dashboard", "Home", ArcIcons.House),
            new("inbox", "Inbox", ArcIcons.Inbox, "7"),
            new("projects", "Projects", ArcIcons.Folder, Children:
            [
                new("proj-arc", "Arc UI v2.4"),
                new("proj-api", "Edge API"),
                new("proj-mobile", "Mobile Sync"),
            ]),
            new("analytics", "Analytics", ArcIcons.ChartBar),
        ]),
        new("Organization",
        [
            new("team", "Team members", ArcIcons.Users, "14"),
            new("billing", "Billing", ArcIcons.CreditCard),
            new("developer", "Developer", ArcIcons.Terminal),
            new("settings", "Settings", ArcIcons.Settings),
        ]),
    ];

    protected override Node Build()
    {
        bool collapsed = _collapsed.Value;
        string activeId = _activeId.Value;
        var expanded = _expandedIds.Value;

        var topBar = new Div
        {
            Class = BlockParts.Cn("flex items-center gap-2 border-b border-border-subtle p-3", collapsed ? "justify-center" : "justify-between"),
            Children = collapsed
                ? new NodeList
                {
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _collapsed.Value = false,
                        Children = [BlockParts.Glyph(ArcIcons.PanelLeft, "size-4")],
                    },
                }
                : new NodeList
                {
                    new ArcSelect
                    {
                        Options = Workspaces ?? Array.Empty<SelectOption>(),
                        Value = _workspace.Value,
                        ValueChanged = v => _workspace.Value = v,
                        Size = ControlSize.Small,
                        Class = "flex-1 min-w-0",
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _collapsed.Value = true,
                        Children = [BlockParts.Glyph(ArcIcons.PanelLeft, "size-4")],
                    },
                },
        };

        var navList = new NodeList();
        foreach (var section in Sections ?? Array.Empty<SidebarSection>())
        {
            if (!collapsed)
            {
                navList.Add(new Div
                {
                    Class = "px-2.5 pt-2.5 pb-1 text-[11px] font-semibold uppercase tracking-wide text-muted",
                    Children = [new UIText(section.Title)],
                });
            }

            foreach (var item in section.Items)
            {
                navList.Add(RenderItem(item, activeId, collapsed, expanded, 0));
            }
        }

        var footer = new Div
        {
            Class = BlockParts.Cn("flex items-center gap-2.5 border-t border-border-subtle bg-surface-muted/30 p-3", collapsed ? "justify-center" : null),
            Children = collapsed
                ? new NodeList { new Avatar { Name = "Maya Lin", Size = ControlSize.Small, Status = PresenceStatus.Online } }
                : new NodeList
                {
                    new Avatar { Name = "Maya Lin", Size = ControlSize.Small, Status = PresenceStatus.Online },
                    new Div
                    {
                        Class = "flex flex-col min-w-0 flex-1",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText("Maya Lin")] },
                            new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText("maya@acme.dev")] },
                        ],
                    },
                },
        };

        return BlockParts.Shell(
            "arc-block-sidebar",
            Class,
            Rest,
            [
                topBar,
                new Div { Class = "flex flex-col gap-0.5 p-2 flex-1", Children = navList },
                footer,
                new BlockAnnouncer { Message = "Selected navigation item: " + activeId },
            ],
            collapsed ? "w-16" : "w-64");
    }

    private Node RenderItem(BlockNavItem item, string activeId, bool collapsed, HashSet<string> expanded, int depth)
    {
        bool active = string.Equals(item.Id, activeId, StringComparison.Ordinal);
        bool hasChildren = item.Children is { Count: > 0 } && !collapsed;
        bool isExpanded = expanded.Contains(item.Id);
        string iid = item.Id;

        var rowChildren = new NodeList();
        if (item.Icon is not null)
        {
            rowChildren.Add(BlockParts.Glyph(item.Icon, BlockParts.Cn("size-4 shrink-0", active ? "text-accent" : "text-secondary")));
        }
        if (!collapsed)
        {
            rowChildren.Add(new Span { Class = "flex-1 truncate text-left", Children = [new UIText(item.Label)] });
            if (!string.IsNullOrEmpty(item.Badge))
            {
                rowChildren.Add(new Span
                {
                    Class = BlockParts.Cn(
                        "rounded-pill px-1.5 py-0.5 text-[11px] font-semibold tabular-nums",
                        active ? "bg-accent text-accent-foreground" : "bg-surface-muted text-secondary"),
                    Children = [new UIText(item.Badge)],
                });
            }
            if (hasChildren)
            {
                rowChildren.Add(BlockParts.Glyph(isExpanded ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-3.5 text-muted shrink-0"));
            }
        }

        var btn = new UIButton
        {
            Class = BlockParts.Cn(
                "arc-app-row flex items-center gap-2.5 rounded-control px-2.5 py-2 text-xs font-medium cursor-pointer outline-none",
                collapsed ? "justify-center" : "w-full",
                depth > 0 ? "pl-8" : null,
                active ? "bg-accent-subtle text-accent font-semibold" : "text-foreground hover:bg-surface-muted"),
            OnClick = _ =>
            {
                if (hasChildren)
                {
                    var next = new HashSet<string>(expanded, StringComparer.Ordinal);
                    if (!next.Add(iid)) next.Remove(iid);
                    _expandedIds.Value = next;
                }
                _activeId.Value = iid;
                ItemSelected?.Invoke(iid);
            },
            Children = rowChildren,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-current"] = active ? "page" : "false";

        if (!hasChildren || !isExpanded)
        {
            return btn;
        }

        var group = new NodeList { btn };
        foreach (var child in item.Children!)
        {
            group.Add(RenderItem(child, activeId, false, expanded, depth + 1));
        }
        return new Div { Class = "flex flex-col gap-0.5", Children = group };
    }
}
