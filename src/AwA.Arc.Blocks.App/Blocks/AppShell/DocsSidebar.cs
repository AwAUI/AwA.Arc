using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI.UI;
using ArcSelect = AwA.Arc.Select;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Documentation sidebar with version switcher, live page search, active page highlight, and sections and nested pages that open by height.</summary>
public sealed partial class DocsSidebar : Component
{
    public sealed record DocsSection(string Id, string Title, IReadOnlyList<BlockNavItem> Pages);

    private readonly State<string> _version = new("v2.4");
    private readonly State<string> _query = new("");
    private readonly State<string> _activePageId = new("getting-started");
    private readonly State<HashSet<string>> _collapsedSections = new(new HashSet<string>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _expandedGroups = new(new HashSet<string>(StringComparer.Ordinal) { "components-overview" });

    public IReadOnlyList<string> Versions { get; set; } = ["v2.4", "v2.3", "v2.0 LTS", "v1.9"];
    public IReadOnlyList<DocsSection> Sections { get; set; } = DefaultSections();
    public Action<string>? ActivePageChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static IReadOnlyList<DocsSection> DefaultSections() =>
    [
        new("start", "Getting started",
        [
            new("getting-started", "Introduction", ArcIcons.BookOpen),
            new("installation", "Installation", ArcIcons.Download),
            new("theming", "Theming & tokens", ArcIcons.Palette, "New"),
        ]),
        new("core", "Core concepts",
        [
            new("components-overview", "Components", ArcIcons.Layers, Children:
            [
                new("comp-buttons", "Buttons & actions"),
                new("comp-forms", "Forms & inputs"),
                new("comp-overlays", "Dialogs & popovers"),
            ]),
            new("layout-grid", "Layout & spacing", ArcIcons.LayoutGrid),
            new("accessibility", "Accessibility", ArcIcons.ShieldCheck),
        ]),
        new("api", "API reference",
        [
            new("cli-commands", "CLI commands", ArcIcons.Terminal),
            new("sdk-hooks", "State & hooks", ArcIcons.Code),
            new("changelog", "Changelog", ArcIcons.Sparkles, "v2.4"),
        ]),
    ];

    protected override Node Build()
    {
        string version = _version.Value;
        string query = _query.Value.Trim();
        string activeId = _activePageId.Value;
        var collapsed = _collapsedSections.Value;
        var expanded = _expandedGroups.Value;

        var versionOptions = (Versions ?? Array.Empty<string>())
            .Select(v => new SelectOption(v, v, v.Contains("LTS", StringComparison.Ordinal) ? "Long-term support" : null))
            .ToArray();

        var topControls = new Div
        {
            Class = "flex flex-col gap-2.5 border-b border-border-subtle p-3.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 text-sm font-semibold text-foreground",
                            Children = [BlockParts.Glyph(ArcIcons.BookOpen, "size-4 text-accent"), new UIText("Arc Docs")],
                        },
                        new ArcSelect
                        {
                            Options = versionOptions,
                            Value = version,
                            ValueChanged = v => _version.Value = v,
                            Size = ControlSize.Small,
                            Class = "w-28",
                        },
                    ],
                },
                new SearchField
                {
                    Value = _query.Value,
                    ValueChanged = v => _query.Value = v,
                    Placeholder = "Filter pages...",
                    Size = ControlSize.Small,
                },
            ],
        };

        var navContent = new NodeList();
        int matchCount = 0;
        foreach (var sec in Sections ?? Array.Empty<DocsSection>())
        {
            var matchingPages = FilterPages(sec.Pages, query);
            if (matchingPages.Count == 0) continue;
            matchCount += matchingPages.Count;

            bool isCollapsed = string.IsNullOrEmpty(query) && collapsed.Contains(sec.Id);
            string secId = sec.Id;

            var secHeader = new UIButton
            {
                Class = "flex w-full items-center justify-between gap-2 rounded-control px-2 py-1.5 text-left text-[11px] font-semibold uppercase tracking-wide text-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _collapsedSections.Value = SidebarParts.Toggled(collapsed, secId);
                },
                Children =
                [
                    new UIText(sec.Title),
                    SidebarParts.Chevron(!isCollapsed),
                ],
            };
            secHeader.Attributes["type"] = "button";
            secHeader.Attributes["aria-expanded"] = isCollapsed ? "false" : "true";

            var pageList = new NodeList();
            foreach (var page in matchingPages)
            {
                pageList.Add(RenderPageItem(page, activeId, query, expanded, 0));
            }
            navContent.Add(new Div
            {
                Key = "section-" + secId,
                Class = "flex flex-col",
                Children =
                [
                    secHeader,
                    new ArcSpringDisclosure
                    {
                        Key = "pages",
                        IsOpen = !isCollapsed,
                        Spring = ArcSpring.Quick,
                        Children = [new Div { Class = "flex flex-col gap-0.5 pb-3", Children = pageList }],
                    },
                ],
            });
        }

        if (matchCount == 0)
        {
            navContent.Add(new Div
            {
                Class = "px-3 py-6 text-center text-xs text-muted",
                Children = [new UIText("No docs pages match \"" + query + "\".")],
            });
        }

        string activeLabel = FindLabel(Sections ?? Array.Empty<DocsSection>(), activeId) ?? activeId;
        var footer = new Div
        {
            Class = "flex items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/30 px-3.5 py-2.5 text-xs text-secondary",
            Children =
            [
                new Span { Class = "truncate", Children = [new UIText("Viewing: " + activeLabel)] },
                new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(version)] },
            ],
        };

        return BlockParts.Shell(
            "arc-block-docs-sidebar",
            Class,
            Rest,
            [
                topControls,
                new Div { Class = "flex flex-col p-2.5 overflow-y-auto max-h-[420px]", Children = navContent },
                footer,
                new BlockAnnouncer { Message = "Active docs page: " + activeLabel },
            ],
            "w-72");
    }

    private Node RenderPageItem(BlockNavItem item, string activeId, string query, HashSet<string> expanded, int depth)
    {
        bool isActive = string.Equals(item.Id, activeId, StringComparison.Ordinal);
        bool hasChildren = item.Children is { Count: > 0 };
        bool isExpanded = !string.IsNullOrEmpty(query) || expanded.Contains(item.Id);

        var rowChildren = new NodeList();
        if (item.Icon is not null && depth == 0)
        {
            rowChildren.Add(BlockParts.Glyph(item.Icon, BlockParts.Cn("size-3.5 shrink-0", isActive ? "text-accent" : "text-muted")));
        }
        rowChildren.Add(new Span { Class = "flex-1 truncate", Children = [AppBlockHelpers.HighlightText(item.Label, query)] });
        if (!string.IsNullOrEmpty(item.Badge))
        {
            rowChildren.Add(new Badge { Variant = BadgeVariant.Secondary, Class = "min-h-0 px-1.5 py-0 text-[10px]", Children = [new UIText(item.Badge)] });
        }
        if (hasChildren)
        {
            rowChildren.Add(SidebarParts.Chevron(isExpanded));
        }

        string itemId = item.Id;
        var btn = new UIButton
        {
            Class = BlockParts.Cn(
                "arc-app-row flex w-full items-center gap-2 rounded-control px-2.5 py-1.5 text-left text-xs cursor-pointer outline-none",
                depth > 0 ? "pl-7" : null,
                isActive
                    ? "bg-accent-subtle text-accent font-semibold"
                    : "text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ =>
            {
                if (hasChildren)
                {
                    _expandedGroups.Value = SidebarParts.Toggled(expanded, itemId);
                }
                _activePageId.Value = itemId;
                ActivePageChanged?.Invoke(itemId);
            },
            Children = rowChildren,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-current"] = isActive ? "page" : "false";

        if (!hasChildren)
        {
            return btn;
        }

        btn.Attributes["aria-expanded"] = isExpanded ? "true" : "false";
        var pages = new NodeList();
        foreach (var child in item.Children!)
        {
            pages.Add(RenderPageItem(child, activeId, query, expanded, depth + 1));
        }
        return new Div
        {
            Key = "group-" + itemId,
            Class = "flex flex-col",
            Children =
            [
                btn,
                new ArcSpringDisclosure
                {
                    IsOpen = isExpanded,
                    Spring = ArcSpring.Quick,
                    Children = [new Div { Class = "flex flex-col gap-0.5 pt-0.5", Children = pages }],
                },
            ],
        };
    }

    private static List<BlockNavItem> FilterPages(IReadOnlyList<BlockNavItem> pages, string query)
    {
        if (string.IsNullOrEmpty(query)) return pages.ToList();
        var result = new List<BlockNavItem>();
        foreach (var p in pages)
        {
            bool selfMatch = p.Label.Contains(query, StringComparison.OrdinalIgnoreCase);
            var matchedKids = p.Children is { Count: > 0 } ? FilterPages(p.Children, query) : new List<BlockNavItem>();
            if (selfMatch)
            {
                result.Add(p);
            }
            else if (matchedKids.Count > 0)
            {
                result.Add(p with { Children = matchedKids });
            }
        }
        return result;
    }

    private static string? FindLabel(IReadOnlyList<DocsSection> sections, string id)
    {
        foreach (var s in sections)
        {
            foreach (var p in s.Pages)
            {
                if (string.Equals(p.Id, id, StringComparison.Ordinal)) return p.Label;
                if (p.Children is not null)
                {
                    foreach (var c in p.Children)
                    {
                        if (string.Equals(c.Id, id, StringComparison.Ordinal)) return c.Label;
                    }
                }
            }
        }
        return null;
    }
}
