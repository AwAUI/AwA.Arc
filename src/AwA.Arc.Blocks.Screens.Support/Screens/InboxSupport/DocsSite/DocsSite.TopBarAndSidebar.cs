using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

public sealed partial class DocsSite
{
    // ----------------------------------------------------------------- Isolated Leaf 1: Top Bar (Area Tabs, Search, Version Pill, Sheet Toggles)

    private sealed partial class TopBarLeaf : Component
    {
        private readonly Ref<Element> _tabsContainerRef = new();
        private readonly Ref<Element> _gliderRef = new();
        private readonly Ref<Element> _docsTabRef = new();
        private readonly Ref<Element> _apiTabRef = new();
        private readonly KeyValuePair<string, string>[] _styleBuf = new KeyValuePair<string, string>[4];
        private bool _gliderReady;
        private float _gliderLeft;
        private float _gliderWidth;
        private float _gliderHeight;

        public DocsSite Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            var product = owner.EffectiveProduct;
            var versions = owner.EffectiveVersions;
            string activeVersion = owner._activeVersionId;
            bool hasDocs = owner.HasDocsArea;
            bool hasApi = owner.HasApiReferenceArea;
            string activeArea = owner._activeArea;
            bool useGlide = owner._areaGliderUseGlide;

            UseEffect(() =>
            {
                void Measure()
                {
                    if (!IsMounted) return;
                    if (_tabsContainerRef.Current is not { IsAttached: true } containerEl) return;
                    var targetRef = activeArea == "api" ? _apiTabRef : _docsTabRef;
                    if (targetRef.Current is not { IsAttached: true } tabEl) return;

                    var cRect = containerEl.BoundingRect;
                    var tRect = tabEl.BoundingRect;
                    if (!cRect.IsFinite || !tRect.IsFinite || tRect.Width <= 0f) return;

                    float left = tRect.Left - cRect.Left;
                    float width = tRect.Width;
                    float height = tRect.Height;
                    bool shouldGlide = _gliderReady && useGlide;

                    _gliderLeft = left;
                    _gliderWidth = width;
                    _gliderHeight = height;
                    _gliderReady = true;

                    if (_gliderRef.Current is { IsAttached: true } gliderEl)
                    {
                        gliderEl.SetAttributeOverride("data-glide", shouldGlide ? "true" : null);
                        _styleBuf[0] = new("transform", FormattableString.Invariant($"translateX({left:0.##}px)"));
                        _styleBuf[1] = new("width", FormattableString.Invariant($"{width:0.##}px"));
                        _styleBuf[2] = new("height", FormattableString.Invariant($"{height:0.##}px"));
                        _styleBuf[3] = new("opacity", "1");
                        gliderEl.SetStyleOverrides(_styleBuf);
                    }
                }

                Root?.RequestAfterLayout(Measure);
                return null;
            }, activeArea, hasDocs, hasApi);

            var leftCluster = new NodeList();

            // Narrow (<900px) sidebar sheet button
            var menuBtn = new UIButton
            {
                Class = "inline-flex size-8 items-center justify-center rounded-[8px] border border-border-subtle bg-surface text-secondary hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ => owner.SetMobileNavOpen(!owner._mobileNavOpen),
                Children = [BlockParts.Glyph(ArcIcons.Menu, "size-4")],
            };
            menuBtn.Attributes["type"] = "button";
            menuBtn.Attributes["aria-label"] = "Open navigation";
            menuBtn.Attributes["aria-expanded"] = owner._mobileNavOpen ? "true" : "false";
            menuBtn.Attributes["data-slot"] = "arc-docs-nav-toggle";
            leftCluster.Add(new Div { Class = "@[900px]:hidden! shrink-0", Children = [menuBtn] });

            // Brand mark + Product Name
            var brand = new UIButton
            {
                Class = "inline-flex items-center gap-2 rounded-[8px] px-1 py-1 text-left outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ =>
                {
                    if (owner._flatPages.Count > 0)
                    {
                        owner.NavigateToPage(owner._flatPages[0].Page.Id, viaPointer: true);
                    }
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex size-7 shrink-0 items-center justify-center rounded-[8px] border border-border bg-surface-raised text-foreground shadow-resting",
                        Children = [BlockParts.Glyph(s_ferryMark, "size-4 text-accent")],
                    },
                    new Span
                    {
                        Class = "text-sm font-semibold tracking-tight text-foreground",
                        Children = [new UIText(product.Name)],
                    },
                ],
            };
            brand.Attributes["type"] = "button";
            brand.Attributes["data-slot"] = "arc-docs-brand";
            leftCluster.Add(brand);

            // Top bar area tabs ("Docs" and "API reference") with gliding morph-spring highlight
            if (hasDocs || hasApi)
            {
                var tabListChildren = new NodeList();
                var glider = new Span
                {
                    Key = "__arc-docs-area-glider",
                    Ref = _gliderRef,
                    Class = "arc-docs-glider pointer-events-none absolute top-0.5 bottom-0.5 left-0 z-0 rounded-[7px] bg-surface-muted",
                    Style = FormattableString.Invariant(
                        $"transform: translateX({_gliderLeft:0.##}px); width: {_gliderWidth:0.##}px; height: {(_gliderHeight > 0 ? _gliderHeight : 28f):0.##}px; opacity: {(_gliderReady ? "1" : "0")};"),
                };
                glider.Attributes["aria-hidden"] = "true";
                glider.Attributes["data-slot"] = "arc-docs-area-glider";
                tabListChildren.Add(glider);

                if (hasDocs)
                {
                    tabListChildren.Add(BuildAreaTab(owner, "docs", "Docs", activeArea == "docs", _docsTabRef));
                }
                if (hasApi)
                {
                    tabListChildren.Add(BuildAreaTab(owner, "api", "API reference", activeArea == "api", _apiTabRef));
                }

                var areaNav = new Div
                {
                    Ref = _tabsContainerRef,
                    Role = Role.Navigation,
                    Class = "relative isolate ml-2 inline-flex items-center gap-0.5 rounded-[9px] p-0.5",
                    Children = tabListChildren,
                };
                areaNav.Attributes["aria-label"] = "Docs areas";
                areaNav.Attributes["data-slot"] = "arc-docs-areas";
                leftCluster.Add(areaNav);
            }

            // Right cluster: Search trigger + Version switcher pill + Narrow outline sheet toggle
            var rightCluster = new NodeList();

            var searchTrigger = new UIButton
            {
                Ref = owner._searchTriggerRef,
                Class = "inline-flex h-8 items-center gap-2 rounded-[8px] border border-border bg-surface-raised/70 px-2.5 text-xs text-muted hover:border-border-strong hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ => owner.OpenSearch(),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted"),
                    new Span { Class = "hidden @[640px]:inline! pr-4 text-xs text-muted", Children = [new UIText("Search docs...")] },
                    new Span
                    {
                        Class = "hidden @[520px]:inline-flex! items-center rounded-[5px] border border-border-subtle bg-surface px-1.5 py-0.5 font-mono text-[10px] font-medium text-muted",
                        Children = [new UIText("⌘K")],
                    },
                ],
            };
            searchTrigger.Attributes["type"] = "button";
            searchTrigger.Attributes["aria-label"] = "Search documentation";
            searchTrigger.Attributes["data-slot"] = "arc-docs-search-trigger";
            rightCluster.Add(searchTrigger);

            // Version switcher pill using Arc's DropdownMenu
            if (versions.Count > 0)
            {
                var currentVer = versions[owner.ActiveVersionIndex];
                var menuItems = new List<ArcMenuItem>(versions.Count);
                for (int i = 0; i < versions.Count; i++)
                {
                    var v = versions[i];
                    bool isCurrent = string.Equals(v.Id, activeVersion, StringComparison.Ordinal);
                    string capturedId = v.Id;
                    menuItems.Add(new ArcMenuItem(
                        Id: "ver-" + v.Id,
                        Label: v.Label,
                        Shortcut: v.Detail,
                        Icon: isCurrent ? ArcIcons.Check : null,
                        OnClick: () => owner.SelectVersion(capturedId)));
                }

                var verTriggerChildren = new NodeList
                {
                    new Span
                    {
                        Class = "size-1.5 rounded-full " + (owner.IsLatestVersion ? "bg-success" : "bg-warning"),
                    },
                    new Span
                    {
                        Class = "font-mono text-[11px] font-medium text-foreground",
                        Children = [new UIText(currentVer.Label)],
                    },
                    BlockParts.Glyph(ArcIcons.ChevronDown, "size-3 text-muted"),
                };

                var verTrigger = new UIButton
                {
                    Class = "inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-2.5 text-xs hover:border-border-strong hover:bg-surface-muted/50 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    Children = verTriggerChildren,
                };
                verTrigger.Attributes["type"] = "button";
                verTrigger.Attributes["aria-label"] = "API version " + currentVer.Label;
                verTrigger.Attributes["data-slot"] = "arc-docs-version-trigger";

                rightCluster.Add(new DropdownMenu
                {
                    Align = PopperAlign.End,
                    Trigger = verTrigger,
                    Items = menuItems,
                });
            }

            // Below 1080px: Outline sheet toggle button
            var outlineBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex size-8 items-center justify-center rounded-[8px] border outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    owner._outlineSheetOpen
                        ? "border-border-strong bg-surface-muted text-foreground"
                        : "border-border-subtle bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => owner.SetOutlineSheetOpen(!owner._outlineSheetOpen),
                Children = [BlockParts.Glyph(ArcIcons.PanelRight, "size-4")],
            };
            outlineBtn.Attributes["type"] = "button";
            outlineBtn.Attributes["aria-label"] = "On this page";
            outlineBtn.Attributes["aria-pressed"] = owner._outlineSheetOpen ? "true" : "false";
            outlineBtn.Attributes["data-slot"] = "arc-docs-outline-toggle";
            rightCluster.Add(new Div { Class = "@[1080px]:hidden! shrink-0", Children = [outlineBtn] });

            var header = new Div
            {
                Class = "flex h-13 shrink-0 items-center justify-between gap-3 border-b border-border-subtle bg-surface px-4 min-w-0",
                Children =
                [
                    new Div { Class = "flex items-center gap-1.5 min-w-0", Children = leftCluster },
                    new Div { Class = "flex items-center gap-2 shrink-0", Children = rightCluster },
                ],
            };
            header.Attributes["data-slot"] = "arc-docs-topbar";
            return header;
        }

        private static UIButton BuildAreaTab(DocsSite owner, string areaId, string label, bool active, Ref<Element> tabRef)
        {
            var btn = new UIButton
            {
                Ref = tabRef,
                Class = BlockParts.Cn(
                    "relative z-10 inline-flex h-7 items-center rounded-[7px] px-2.5 text-xs font-medium outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer transition-colors",
                    active ? "text-foreground" : "text-secondary hover:text-foreground"),
                OnClick = _ => owner.SelectArea(areaId, viaPointer: true),
                OnKeyDown = e =>
                {
                    if (e.Key is "ArrowLeft" or "ArrowRight")
                    {
                        e.PreventDefault();
                        string nextArea = areaId == "docs" ? "api" : "docs";
                        owner.SelectArea(nextArea, viaPointer: false);
                    }
                },
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-docs-area-" + areaId;
            if (active)
            {
                btn.Attributes["aria-current"] = "page";
            }
            return btn;
        }
    }

    // ----------------------------------------------------------------- Isolated Leaf 2: Left Navigation Sidebar

    private sealed partial class SidebarLeaf : Component
    {
        public DocsSite Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var aside = new Div
            {
                Class = "hidden @[900px]:flex! w-[256px] shrink-0 flex-col border-r border-border-subtle bg-surface-raised/35 min-w-0 min-h-0 overflow-hidden",
                Children = [BuildSidebarContent(Owner, isOverlay: false)],
            };
            aside.Attributes["data-slot"] = "arc-docs-sidebar";
            return aside;
        }

        internal static Div BuildSidebarContent(DocsSite owner, bool isOverlay)
        {
            var sections = owner.GetSectionsForActiveArea();
            var visibleRowOrder = new List<string>(24);
            CollectVisibleRowIds(sections, owner._expandedGroups, visibleRowOrder);

            var navNodes = new NodeList();
            for (int s = 0; s < sections.Count; s++)
            {
                var sec = sections[s];
                var secChildren = new NodeList
                {
                    new Div
                    {
                        Class = BlockParts.Cn(
                            "px-2.5 pb-1.5 text-[11px] font-medium text-muted select-none",
                            s == 0 ? "pt-1" : "pt-5"),
                        Children = [new UIText(sec.Label)],
                    },
                };

                for (int p = 0; p < sec.Pages.Count; p++)
                {
                    secChildren.Add(BuildPageRow(owner, sec.Pages[p], parentId: null, depth: 0, visibleRowOrder, isOverlay));
                }

                navNodes.Add(new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children = secChildren,
                });
            }

            var nav = new Div
            {
                Role = Role.Navigation,
                Class = "flex flex-1 flex-col overflow-y-auto px-3 py-3 min-h-0",
                Children = navNodes,
            };
            nav.Attributes["aria-label"] = "Documentation";

            var containerChildren = new NodeList { nav };

            // Sidebar footer with live product status
            var statusText = owner.EffectiveProduct.StatusText;
            if (!string.IsNullOrWhiteSpace(statusText))
            {
                var footer = new Div
                {
                    Class = "flex shrink-0 items-center gap-2 border-t border-border-subtle px-4 py-2.5 text-[11px] text-secondary",
                    Children =
                    [
                        new Span { Class = "size-2 shrink-0 rounded-full bg-success" },
                        new Span { Class = "truncate", Children = [new UIText(statusText)] },
                    ],
                };
                footer.Attributes["data-slot"] = "arc-docs-sidebar-status";
                containerChildren.Add(footer);
            }

            return new Div
            {
                Class = "flex flex-1 flex-col min-w-0 min-h-0 overflow-hidden",
                Children = containerChildren,
            };
        }

        private static void CollectVisibleRowIds(
            IReadOnlyList<DocsSection> sections,
            HashSet<string> expanded,
            List<string> acc)
        {
            for (int s = 0; s < sections.Count; s++)
            {
                CollectPageRowIds(sections[s].Pages, expanded, acc);
            }
        }

        private static void CollectPageRowIds(
            IReadOnlyList<DocsPage> pages,
            HashSet<string> expanded,
            List<string> acc)
        {
            for (int i = 0; i < pages.Count; i++)
            {
                var p = pages[i];
                acc.Add(p.Id);
                if (p.Children is { Count: > 0 } && expanded.Contains(p.Id))
                {
                    CollectPageRowIds(p.Children, expanded, acc);
                }
            }
        }

        private static Node BuildPageRow(
            DocsSite owner,
            DocsPage page,
            string? parentId,
            int depth,
            List<string> visibleRowOrder,
            bool isOverlay)
        {
            bool isActive = string.Equals(owner._activePageId, page.Id, StringComparison.Ordinal);
            bool hasChildren = page.Children is { Count: > 0 };
            bool isExpanded = hasChildren && owner._expandedGroups.Contains(page.Id);
            string displayLabel = !string.IsNullOrEmpty(page.NavLabel) ? page.NavLabel : page.Title;
            string groupBodyId = "arc-docs-group-" + page.Id;
            string pageId = page.Id;

            var rowLabelNodes = new NodeList
            {
                new Span
                {
                    Class = "flex-1 truncate text-left",
                    Children = [new UIText(displayLabel)],
                },
            };

            // Method labels are placed & read after the row name
            if (page.Endpoint is { } ep)
            {
                rowLabelNodes.Add(new Span
                {
                    Class = BlockParts.Cn(
                        "shrink-0 font-mono text-[10px] font-semibold tracking-tight uppercase",
                        DocsSiteHelpers.FormatMethodNavTextClass(ep.Method)),
                    Children = [new UIText(ep.Method.ToUpperInvariant())],
                });
            }

            var mainBtn = new UIButton
            {
                Ref = isOverlay ? null : owner.GetSidebarRowRef(pageId),
                Class = BlockParts.Cn(
                    "flex flex-1 min-w-0 items-center justify-between gap-2 rounded-[7px] px-2.5 py-1.5 text-[13px] leading-snug outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer transition-colors",
                    isActive
                        ? "bg-surface-muted font-medium text-foreground"
                        : "text-secondary hover:bg-surface-muted/60 hover:text-foreground"),
                OnClick = _ => owner.NavigateToPage(pageId, viaPointer: true),
                OnKeyDown = e => HandleSidebarRowKeyDown(e, owner, page, parentId, hasChildren, isExpanded, visibleRowOrder),
                Children = rowLabelNodes,
            };
            mainBtn.Attributes["type"] = "button";
            mainBtn.Attributes["data-slot"] = (isOverlay ? "arc-docs-mobile-nav-row-" : "arc-docs-nav-row-") + pageId;
            if (isActive)
            {
                mainBtn.Attributes["aria-current"] = "page";
            }

            Node rowHeader;
            if (hasChildren)
            {
                var chevronIcon = BlockParts.Glyph(ArcIcons.ChevronRight, "arc-docs-chevron size-3.5 text-muted");
                if (isExpanded) chevronIcon.Attributes["data-expanded"] = "true";

                var toggleBtn = new UIButton
                {
                    Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-[6px] text-muted hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    OnClick = _ => owner.ToggleNavGroup(pageId),
                    Children = [chevronIcon],
                };
                toggleBtn.Attributes["type"] = "button";
                toggleBtn.Attributes["aria-expanded"] = isExpanded ? "true" : "false";
                toggleBtn.Attributes["aria-controls"] = groupBodyId;
                toggleBtn.Attributes["aria-label"] = (isExpanded ? "Collapse " : "Expand ") + page.Title;
                toggleBtn.Attributes["data-slot"] = "arc-docs-nav-toggle-" + pageId;

                rowHeader = new Div
                {
                    Class = "flex items-center gap-0.5 min-w-0",
                    Children = [mainBtn, toggleBtn],
                };
            }
            else
            {
                rowHeader = mainBtn;
            }

            if (!hasChildren || !isExpanded)
            {
                return rowHeader;
            }

            var childNodes = new NodeList();
            for (int i = 0; i < page.Children!.Count; i++)
            {
                childNodes.Add(BuildPageRow(owner, page.Children[i], parentId: pageId, depth: depth + 1, visibleRowOrder, isOverlay));
            }

            // Nested pages indented under a fine guide line inside a labelled group
            var groupContainer = new Div
            {
                Id = groupBodyId,
                Role = Role.Group,
                Class = "arc-docs-group-body mt-0.5 ml-3 flex flex-col gap-0.5 border-l border-border-subtle pl-2.5",
                Children = childNodes,
            };
            groupContainer.Attributes["aria-label"] = page.Title;

            return new Div
            {
                Class = "flex flex-col",
                Children = [rowHeader, groupContainer],
            };
        }

        private static void HandleSidebarRowKeyDown(
            KeyEvent e,
            DocsSite owner,
            DocsPage page,
            string? parentId,
            bool hasChildren,
            bool isExpanded,
            List<string> visibleRowOrder)
        {
            switch (e.Key)
            {
                case "ArrowDown":
                {
                    e.PreventDefault();
                    int idx = visibleRowOrder.IndexOf(page.Id);
                    if (idx >= 0 && idx + 1 < visibleRowOrder.Count)
                    {
                        owner.GetSidebarRowRef(visibleRowOrder[idx + 1]).Current?.Focus();
                    }
                    break;
                }
                case "ArrowUp":
                {
                    e.PreventDefault();
                    int idx = visibleRowOrder.IndexOf(page.Id);
                    if (idx > 0)
                    {
                        owner.GetSidebarRowRef(visibleRowOrder[idx - 1]).Current?.Focus();
                    }
                    break;
                }
                case "ArrowRight":
                {
                    if (hasChildren)
                    {
                        e.PreventDefault();
                        if (!isExpanded)
                        {
                            owner.SetNavGroupExpanded(page.Id, true);
                        }
                        else if (page.Children is { Count: > 0 })
                        {
                            owner.GetSidebarRowRef(page.Children[0].Id).Current?.Focus();
                        }
                    }
                    break;
                }
                case "ArrowLeft":
                {
                    if (hasChildren && isExpanded)
                    {
                        e.PreventDefault();
                        owner.SetNavGroupExpanded(page.Id, false);
                    }
                    else if (!string.IsNullOrEmpty(parentId))
                    {
                        e.PreventDefault();
                        owner.GetSidebarRowRef(parentId).Current?.Focus();
                    }
                    break;
                }
            }
        }
    }
}
