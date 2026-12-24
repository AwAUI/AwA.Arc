using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI.UI;
using ArcSelect = AwA.Arc.Select;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Workspace navigation sidebar with workspace switcher, sections, nested pages and unread counts. It springs to a 64px
/// icon rail from the toggle or the <c>[</c> key, where counts become dots and rows get tooltips; nested pages open by height.
/// </summary>
public sealed partial class Sidebar : Component
{
    public sealed record SidebarSection(string Title, IReadOnlyList<BlockNavItem> Items);

    private readonly State<string> _workspace = new("acme");
    private readonly State<string> _activeId = new("dashboard");
    private readonly SidebarFold _fold = new();
    private readonly State<HashSet<string>> _expandedIds = new(new HashSet<string>(StringComparer.Ordinal) { "projects" });

    public IReadOnlyList<SelectOption> Workspaces { get; set; } =
    [
        new("acme", "Acme Studio", "Pro · 14 seats"),
        new("northstar", "Northstar Labs", "Enterprise · 48 seats"),
        new("sandbox", "Personal Sandbox", "Free · 1 seat"),
    ];

    public IReadOnlyList<SidebarSection> Sections { get; set; } = DefaultSections();
    /// <summary>Whether the <c>[</c> key folds and unfolds the sidebar. Turn it off when the app uses that key itself.</summary>
    public bool IsShortcutEnabled { get; set; } = true;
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
        var root = Root;
        _fold.IsShortcutEnabled = IsShortcutEnabled;
        UseEffect(() => _fold.Attach(root), root);

        bool collapsed = _fold.Collapsed.Value;
        string activeId = _activeId.Value;
        var expanded = _expandedIds.Value;

        // The switcher clips away as the pane narrows; the toggle rides the right edge and lands on the rail's center.
        var switcher = new Div
        {
            Class = BlockParts.Cn("arc-app-fold-fade min-w-0 flex-1 overflow-hidden", collapsed ? "opacity-0" : "opacity-100"),
            Children =
            [
                new Div
                {
                    Class = "flex pr-2",
                    Children =
                    [
                        new ArcSelect
                        {
                            Options = Workspaces ?? Array.Empty<SelectOption>(),
                            Value = _workspace.Value,
                            ValueChanged = v => _workspace.Value = v,
                            Size = ControlSize.Small,
                            Disabled = collapsed,
                            Class = "flex-1 min-w-0",
                        },
                    ],
                },
            ],
        };
        switcher.Attributes["aria-hidden"] = collapsed ? "true" : null;

        var topBar = new Div
        {
            Class = "flex items-center border-b border-border-subtle px-2.5 py-3",
            Children = [switcher, SidebarParts.Toggle(_fold, collapsed)],
        };

        var navList = new NodeList();
        bool first = true;
        foreach (var section in Sections ?? Array.Empty<SidebarSection>())
        {
            navList.Add(SidebarParts.Heading(section.Title, collapsed, first));
            first = false;
            foreach (var item in section.Items)
            {
                navList.Add(RenderItem(item, activeId, collapsed, expanded));
            }
        }

        var footer = new Div
        {
            Class = "flex items-center overflow-hidden border-t border-border-subtle bg-surface-muted/30 px-[15px] py-3",
            Children =
            [
                new Avatar { Name = "Maya Lin", Size = ControlSize.Small, Status = PresenceStatus.Online, Class = "shrink-0" },
                new Div
                {
                    Class = BlockParts.Cn("arc-app-fold-fade min-w-0 flex-1 overflow-hidden", collapsed ? "opacity-0" : "opacity-100"),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col pl-2.5",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText("Maya Lin")] },
                                new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText("maya@acme.dev")] },
                            ],
                        },
                    ],
                },
            ],
        };

        var shell = BlockParts.Shell(
            "arc-block-sidebar",
            Class,
            Rest,
            [
                topBar,
                new Div { Class = "flex flex-col gap-0.5 p-2 flex-1", Children = navList },
                footer,
                new BlockAnnouncer { Message = "Selected navigation item: " + activeId },
            ],
            "w-64");
        shell.Ref = _fold.RootRef;
        shell.Style = _fold.RootStyle;
        shell.Attributes["data-state"] = collapsed ? "collapsed" : "expanded";
        return shell;
    }

    private Node RenderItem(BlockNavItem item, string activeId, bool collapsed, HashSet<string> expanded)
    {
        bool active = string.Equals(item.Id, activeId, StringComparison.Ordinal);
        bool hasChildren = item.Children is { Count: > 0 };
        bool open = hasChildren && !collapsed && expanded.Contains(item.Id);
        // While the selected page is folded away, its parent carries the highlight.
        bool holdsActive = !open && hasChildren && item.Children!.Any(c => string.Equals(c.Id, activeId, StringComparison.Ordinal));

        var row = SidebarParts.Row(
            item.Icon is null ? new Fragment() : SidebarParts.Icon(item.Icon, active || holdsActive),
            item.Label,
            item.Badge,
            active || holdsActive,
            active ? "page" : holdsActive ? "true" : "false",
            collapsed,
            () =>
            {
                if (hasChildren && !collapsed)
                {
                    _expandedIds.Value = SidebarParts.Toggled(expanded, item.Id);
                }
                Select(item.Id);
            },
            hasChildren ? open : null);

        if (!hasChildren)
        {
            return row;
        }

        var pages = new NodeList();
        foreach (var child in item.Children!)
        {
            pages.Add(RenderChild(child, string.Equals(child.Id, activeId, StringComparison.Ordinal)));
        }

        return new Div
        {
            Class = "flex flex-col",
            Children =
            [
                row,
                new ArcSpringDisclosure
                {
                    IsOpen = open,
                    Spring = ArcSpring.Quick,
                    Children = [new Div { Class = "flex flex-col gap-0.5 pt-0.5", Children = pages }],
                },
            ],
        };
    }

    private Node RenderChild(BlockNavItem item, bool active)
    {
        var children = new NodeList
        {
            new Span { Class = "min-w-0 flex-1 truncate text-left", Children = [new UIText(item.Label)] },
        };
        if (!string.IsNullOrEmpty(item.Badge))
        {
            children.Add(new Span
            {
                Class = "shrink-0 rounded-pill bg-surface-muted px-1.5 py-0.5 text-[11px] font-semibold tabular-nums text-secondary",
                Children = [new UIText(item.Badge)],
            });
        }
        return SidebarParts.RowButton(children, active, active ? "page" : "false", () => Select(item.Id), "pl-[41px] pr-[15px]");
    }

    private void Select(string id)
    {
        _activeId.Value = id;
        ItemSelected?.Invoke(id);
    }
}
