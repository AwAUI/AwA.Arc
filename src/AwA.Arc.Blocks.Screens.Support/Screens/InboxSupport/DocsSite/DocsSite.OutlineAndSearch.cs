using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

public sealed partial class DocsSite
{
    // ----------------------------------------------------------------- Isolated Leaf 4: Right Rail ("On this page" + Page Actions)

    private sealed partial class OutlineLeaf : Component
    {
        private readonly Ref<Element> _listRef = new();
        private readonly Ref<Element> _gliderRef = new();
        private readonly Dictionary<string, Ref<Element>> _itemRefs = new(StringComparer.Ordinal);
        private readonly KeyValuePair<string, string>[] _styleBuf = new KeyValuePair<string, string>[3];
        private bool _gliderReady;
        private float _gliderTop;
        private float _gliderHeight;

        public DocsSite Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        private Ref<Element> GetItemRef(string headingId)
        {
            if (!_itemRefs.TryGetValue(headingId, out var r))
            {
                r = new Ref<Element>();
                _itemRefs[headingId] = r;
            }
            return r;
        }

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            var page = owner.ActivePage;
            string? activeHeadingId = owner._activeOutlineHeadingId;
            bool useGlide = owner._outlineGliderUseGlide;

            UseEffect(() =>
            {
                void Measure()
                {
                    if (!IsMounted) return;
                    if (string.IsNullOrEmpty(activeHeadingId)) return;
                    if (_listRef.Current is not { IsAttached: true } listEl) return;
                    if (!_itemRefs.TryGetValue(activeHeadingId, out var iRef) || iRef.Current is not { IsAttached: true } itemEl) return;

                    var lRect = listEl.BoundingRect;
                    var iRect = itemEl.BoundingRect;
                    if (!lRect.IsFinite || !iRect.IsFinite || iRect.Height <= 0f) return;

                    float top = iRect.Top - lRect.Top;
                    float height = iRect.Height;
                    bool shouldGlide = _gliderReady && useGlide;

                    _gliderTop = top;
                    _gliderHeight = height;
                    _gliderReady = true;

                    if (_gliderRef.Current is { IsAttached: true } gliderEl)
                    {
                        gliderEl.SetAttributeOverride("data-glide", shouldGlide ? "true" : null);
                        _styleBuf[0] = new("transform", FormattableString.Invariant($"translateY({top:0.##}px)"));
                        _styleBuf[1] = new("height", FormattableString.Invariant($"{height:0.##}px"));
                        _styleBuf[2] = new("opacity", "1");
                        gliderEl.SetStyleOverrides(_styleBuf);
                    }
                }

                Root?.RequestAfterLayout(Measure);
                return null;
            }, page?.Id ?? "", activeHeadingId ?? "");

            var rail = new Div
            {
                Class = "hidden @[1080px]:flex! w-[232px] shrink-0 flex-col border-l border-border-subtle bg-surface px-4 py-6 min-w-0 min-h-0 overflow-y-auto",
                Children = [BuildOutlineContent(owner, isOverlay: false, _listRef, _gliderRef, _gliderTop, _gliderHeight, _gliderReady, GetItemRef)],
            };
            rail.Attributes["data-slot"] = "arc-docs-outline-rail";
            return rail;
        }

        internal static Div BuildOutlineContent(
            DocsSite owner,
            bool isOverlay,
            Ref<Element>? listRef = null,
            Ref<Element>? gliderRef = null,
            float gliderTop = 0f,
            float gliderHeight = 24f,
            bool gliderReady = false,
            Func<string, Ref<Element>>? getItemRef = null)
        {
            var page = owner.ActivePage;
            var product = owner.EffectiveProduct;
            var headings = page is not null ? DocsSiteHelpers.ExtractHeadings(page) : [];
            string? activeHeadingId = owner._activeOutlineHeadingId;

            var railChildren = new NodeList();

            // Outline nav
            var outlineNavChildren = new NodeList
            {
                new Div
                {
                    Class = "mb-2.5 flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wide text-muted",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.List, "size-3.5 text-muted"),
                        new UIText("On this page"),
                    ],
                },
            };

            if (headings.Count > 0)
            {
                var listNodes = new NodeList();
                if (!isOverlay && gliderRef is not null)
                {
                    var glider = new Span
                    {
                        Key = "__arc-docs-outline-glider",
                        Ref = gliderRef,
                        Class = "arc-docs-glider pointer-events-none absolute top-0 left-0 z-10 w-[2px] rounded-full bg-accent",
                        Style = FormattableString.Invariant(
                            $"transform: translateY({gliderTop:0.##}px); height: {(gliderHeight > 0 ? gliderHeight : 24f):0.##}px; opacity: {(gliderReady ? "1" : "0")};"),
                    };
                    glider.Attributes["aria-hidden"] = "true";
                    glider.Attributes["data-slot"] = "arc-docs-outline-glider";
                    listNodes.Add(glider);
                }

                for (int i = 0; i < headings.Count; i++)
                {
                    var h = headings[i];
                    bool isCurrent = string.Equals(h.Id, activeHeadingId, StringComparison.Ordinal);
                    string capturedId = h.Id;

                    var btn = new UIButton
                    {
                        Ref = getItemRef?.Invoke(h.Id),
                        Class = BlockParts.Cn(
                            "flex w-full items-center py-1.5 text-left text-xs leading-snug outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-r-[6px] cursor-pointer transition-colors",
                            h.Level >= 3 ? "pl-5 pr-2" : "pl-3 pr-2",
                            isCurrent
                                ? "bg-surface-muted/65 font-medium text-foreground"
                                : "text-secondary hover:text-foreground"),
                        OnClick = _ => owner.JumpToHeading(capturedId, glideOutline: false, focusHeading: true),
                        Children = [new Span { Class = "truncate", Children = [new UIText(h.Text)] }],
                    };
                    btn.Attributes["type"] = "button";
                    btn.Attributes["data-slot"] = (isOverlay ? "arc-docs-sheet-outline-" : "arc-docs-outline-") + h.Id;
                    if (isCurrent)
                    {
                        btn.Attributes["aria-current"] = "location";
                    }
                    listNodes.Add(btn);
                }

                outlineNavChildren.Add(new Div
                {
                    Ref = listRef,
                    Class = "relative flex flex-col border-l border-border-subtle",
                    Children = listNodes,
                });
            }
            else
            {
                outlineNavChildren.Add(new Div
                {
                    Class = "text-xs text-muted",
                    Children = [new UIText("No subsections")],
                });
            }

            var outlineNav = new Div
            {
                Role = Role.Navigation,
                Class = "flex flex-col",
                Children = outlineNavChildren,
            };
            outlineNav.Attributes["aria-label"] = "On this page";
            railChildren.Add(outlineNav);

            // Divider + Page actions ("Copy page as Markdown" & "Edit on GitHub")
            if (page is not null)
            {
                bool copied = owner._pageCopied;
                var tokens = ArcThemeManager.Tokens;

                Node copyGlyph = copied
                    ? new ArcStrokeDraw
                    {
                        Key = "docs-copy-check",
                        PathData = "M20 6 9 17l-5-5",
                        Size = 14f,
                        StrokeWidth = 2.0f,
                        StrokeColor = tokens.Success,
                        Spring = ArcSpring.Snappy,
                    }
                    : BlockParts.Glyph(ArcIcons.Copy, "size-3.5 text-muted shrink-0");

                var copyPageBtn = new UIButton
                {
                    Class = "inline-flex w-full items-center gap-2 rounded-[7px] px-2 py-1.5 text-left text-xs font-medium text-secondary hover:bg-surface-muted/70 hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    OnClick = _ => owner.CopyActivePageAsMarkdown(),
                    Children =
                    [
                        new Span { Class = "inline-flex size-4 shrink-0 items-center justify-center", Children = [copyGlyph] },
                        ArticleLeaf.BuildFixedLabelCell("Copy page as Markdown", "Copied as Markdown", copied),
                    ],
                };
                copyPageBtn.Attributes["type"] = "button";
                copyPageBtn.Attributes["data-slot"] = isOverlay ? "arc-docs-sheet-copy-page" : "arc-docs-copy-page";
                copyPageBtn.Attributes["data-copied"] = copied ? "true" : "false";

                var actionNodes = new NodeList { copyPageBtn };

                string editUrl = DocsSiteHelpers.BuildEditUrl(product, page);
                if (!string.IsNullOrEmpty(editUrl))
                {
                    var editBtn = new UIButton
                    {
                        Role = Role.Link,
                        Class = "inline-flex w-full items-center gap-2 rounded-[7px] px-2 py-1.5 text-left text-xs font-medium text-secondary hover:bg-surface-muted/70 hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                        OnClick = _ => owner.Announce("Edit source at " + editUrl),
                        Children =
                        [
                            new Span { Class = "inline-flex size-4 shrink-0 items-center justify-center", Children = [BlockParts.Glyph(ArcIcons.ExternalLink, "size-3.5 text-muted")] },
                            new Span { Class = "truncate", Children = [new UIText("Edit on GitHub")] },
                        ],
                    };
                    editBtn.Attributes["type"] = "button";
                    editBtn.Attributes["href"] = editUrl;
                    editBtn.Attributes["data-slot"] = isOverlay ? "arc-docs-sheet-edit-github" : "arc-docs-edit-github";
                    actionNodes.Add(editBtn);
                }

                railChildren.Add(new Div
                {
                    Class = "mt-6 flex flex-col gap-1 border-t border-border-subtle pt-4",
                    Children = actionNodes,
                });
            }

            return new Div
            {
                Class = "flex flex-col min-w-0",
                Children = railChildren,
            };
        }
    }

    // ----------------------------------------------------------------- Isolated Leaf 5: Overlays (⌘K Search Modal + Responsive Sheets)

    private sealed partial class OverlayLeaf : Component
    {
        public DocsSite Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            var overlays = new NodeList();

            // 1. Mobile Navigation Sheet (<900px)
            if (owner._mobileNavOpen)
            {
                var backdrop = new Div
                {
                    Class = "absolute inset-0 z-30 bg-scrim/35",
                    OnClick = _ => owner.SetMobileNavOpen(false),
                };
                backdrop.Attributes["data-slot"] = "arc-docs-mobile-nav-backdrop";

                var closeBtn = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.SetMobileNavOpen(false),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                closeBtn.Attributes["type"] = "button";
                closeBtn.Attributes["aria-label"] = "Close navigation";
                closeBtn.Attributes["data-slot"] = "arc-docs-mobile-nav-close";

                var sheet = new Div
                {
                    Role = Role.Dialog,
                    Class = "arc-screen-drawer absolute top-0 left-0 bottom-0 z-40 flex w-[280px] max-w-[85%] flex-col border-r border-border bg-surface shadow-floating overflow-hidden",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex h-12 shrink-0 items-center justify-between border-b border-border-subtle px-4",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(owner.EffectiveProduct.Name + " Docs")] },
                                closeBtn,
                            ],
                        },
                        SidebarLeaf.BuildSidebarContent(owner, isOverlay: true),
                    ],
                };
                sheet.Attributes["aria-modal"] = "true";
                sheet.Attributes["aria-label"] = "Navigation";
                sheet.Attributes["data-slot"] = "arc-docs-mobile-nav-sheet";

                overlays.Add(backdrop);
                overlays.Add(sheet);
            }

            // 2. Right Outline Sheet (<1080px)
            if (owner._outlineSheetOpen)
            {
                var backdrop = new Div
                {
                    Class = "absolute inset-0 z-30 bg-scrim/35",
                    OnClick = _ => owner.SetOutlineSheetOpen(false),
                };
                backdrop.Attributes["data-slot"] = "arc-docs-outline-sheet-backdrop";

                var closeBtn = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.SetOutlineSheetOpen(false),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                closeBtn.Attributes["type"] = "button";
                closeBtn.Attributes["aria-label"] = "Close outline";
                closeBtn.Attributes["data-slot"] = "arc-docs-outline-sheet-close";

                var sheet = new Div
                {
                    Role = Role.Dialog,
                    Class = "arc-screen-drawer absolute top-0 right-0 bottom-0 z-40 flex w-[280px] max-w-[85%] flex-col border-l border-border bg-surface shadow-floating overflow-hidden",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex h-12 shrink-0 items-center justify-between border-b border-border-subtle px-4",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("On this page")] },
                                closeBtn,
                            ],
                        },
                        new Div
                        {
                            Class = "flex-1 overflow-y-auto px-4 py-4",
                            Children = [OutlineLeaf.BuildOutlineContent(owner, isOverlay: true)],
                        },
                    ],
                };
                sheet.Attributes["aria-modal"] = "true";
                sheet.Attributes["aria-label"] = "On this page";
                sheet.Attributes["data-slot"] = "arc-docs-outline-sheet";

                overlays.Add(backdrop);
                overlays.Add(sheet);
            }

            // 3. ⌘K / `/` Search Modal
            if (owner._searchOpen)
            {
                overlays.Add(BuildSearchModal(owner));
            }

            return overlays.Count == 0 ? new Div { Class = "hidden" } : new Fragment { Children = overlays };
        }

        private static Node BuildSearchModal(DocsSite owner)
        {
            var results = DocsSiteHelpers.Search(owner._flatPages, owner._searchQuery);
            int activeIdx = results.Count == 0 ? -1 : Math.Clamp(owner._searchActiveIndex, 0, results.Count - 1);

            var input = new UIInput
            {
                Ref = owner._searchInputRef,
                Value = owner._searchQuery,
                Placeholder = "Search pages, endpoints, and headings...",
                Class = "flex-1 min-w-0 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
                OnInput = e => owner.SetSearchQuery(e.Value),
                OnKeyDown = e =>
                {
                    switch (e.Key)
                    {
                        case "ArrowDown":
                            e.PreventDefault();
                            owner.MoveSearchSelection(1);
                            break;
                        case "ArrowUp":
                            e.PreventDefault();
                            owner.MoveSearchSelection(-1);
                            break;
                        case "Enter":
                            e.PreventDefault();
                            owner.CommitSearchSelection();
                            break;
                        case "Escape":
                            e.PreventDefault();
                            if (!string.IsNullOrEmpty(owner._searchQuery)) owner.SetSearchQuery("");
                            else owner.CloseSearch();
                            break;
                    }
                },
            };
            input.Attributes["data-slot"] = "arc-docs-search-input";
            input.Attributes["aria-label"] = "Search documentation";

            var searchHeaderRight = new NodeList();
            if (!string.IsNullOrEmpty(owner._searchQuery))
            {
                var clearBtn = new UIButton
                {
                    Class = "inline-flex h-6 items-center rounded-[6px] px-1.5 text-[11px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.SetSearchQuery(""),
                    Children = [new UIText("Clear")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["data-slot"] = "arc-docs-search-clear";
                searchHeaderRight.Add(clearBtn);
            }

            var escKbd = new UIButton
            {
                Class = "inline-flex h-6 items-center rounded-[5px] border border-border-subtle bg-surface-muted px-1.5 font-mono text-[10px] text-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.CloseSearch(),
                Children = [new UIText("ESC")],
            };
            escKbd.Attributes["type"] = "button";
            escKbd.Attributes["aria-label"] = "Close search";
            escKbd.Attributes["data-slot"] = "arc-docs-search-close";
            searchHeaderRight.Add(escKbd);

            var searchHeader = new Div
            {
                Class = "flex items-center gap-2.5 border-b border-border-subtle px-4 py-3",
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Search, "size-4 shrink-0 text-muted"),
                    input,
                    new Div { Class = "flex items-center gap-1.5 shrink-0", Children = searchHeaderRight },
                ],
            };

            Node resultBody;
            if (results.Count == 0)
            {
                resultBody = new Div
                {
                    Class = "flex flex-col items-center justify-center gap-1.5 px-6 py-10 text-center",
                    Children =
                    [
                        new Div { Class = "text-sm font-medium text-foreground", Children = [new UIText($"No results for \"{owner._searchQuery}\"")] },
                        new Div { Class = "text-xs text-muted", Children = [new UIText("Try searching for \"payment\", \"webhook\", \"idempotency\", or \"capture\".")] },
                    ],
                };
            }
            else
            {
                var listNodes = new NodeList();
                string? lastSection = null;
                for (int i = 0; i < results.Count; i++)
                {
                    var item = results[i];
                    if (!string.Equals(lastSection, item.SectionLabel, StringComparison.Ordinal))
                    {
                        lastSection = item.SectionLabel;
                        listNodes.Add(new Div
                        {
                            Class = "px-3 pt-2.5 pb-1 text-[11px] font-medium text-muted",
                            Children = [new UIText(item.SectionLabel)],
                        });
                    }

                    bool isSelected = i == activeIdx;
                    var captured = item;
                    int capturedIdx = i;

                    var rowChildren = new NodeList
                    {
                        BlockParts.Glyph(
                            item.IsHeading ? ArcIcons.Hash : ArcIcons.FileText,
                            BlockParts.Cn("size-3.5 shrink-0", isSelected ? "text-accent" : "text-muted")),
                        new Div
                        {
                            Class = "flex flex-1 flex-col min-w-0 text-left",
                            Children =
                            [
                                new Span { Class = "truncate text-[13px] font-medium text-foreground", Children = [new UIText(item.Title)] },
                                .. (string.IsNullOrEmpty(item.Subtitle)
                                    ? Array.Empty<Node>()
                                    : [new Span { Class = "truncate text-[11px] text-muted", Children = [new UIText(item.Subtitle)] }]),
                            ],
                        },
                    };

                    if (!string.IsNullOrEmpty(item.Method))
                    {
                        rowChildren.Add(new Span
                        {
                            Class = BlockParts.Cn(
                                "shrink-0 rounded-[5px] border px-1.5 py-0.5 font-mono text-[10px] font-semibold uppercase",
                                DocsSiteHelpers.FormatMethodBadgeClass(item.Method)),
                            Children = [new UIText(item.Method)],
                        });
                    }

                    var rowBtn = new UIButton
                    {
                        Role = Role.Option,
                        Class = BlockParts.Cn(
                            "flex w-full items-center gap-2.5 rounded-[8px] px-3 py-2 outline-none cursor-pointer transition-colors",
                            isSelected ? "bg-surface-muted" : "hover:bg-surface-muted/60"),
                        OnPointerEnter = _ =>
                        {
                            if (owner._searchActiveIndex != capturedIdx)
                            {
                                owner._searchActiveIndex = capturedIdx;
                                owner.BumpOverlay();
                            }
                        },
                        OnClick = _ =>
                        {
                            owner.CloseSearch(restoreFocus: false);
                            owner.NavigateToPage(captured.PageId, captured.HeadingId, viaPointer: true);
                        },
                        Children = rowChildren,
                    };
                    rowBtn.Attributes["type"] = "button";
                    rowBtn.Attributes["aria-selected"] = isSelected ? "true" : "false";
                    rowBtn.Attributes["data-slot"] = item.IsHeading
                        ? $"arc-docs-search-heading-{item.PageId}-{item.HeadingId}"
                        : $"arc-docs-search-page-{item.PageId}";
                    listNodes.Add(rowBtn);
                }

                resultBody = new Div
                {
                    Role = Role.ListBox,
                    Class = "flex flex-col gap-0.5 overflow-y-auto max-h-[340px] p-2",
                    Children = listNodes,
                };
            }

            var footer = new Div
            {
                Class = "flex items-center justify-between border-t border-border-subtle bg-surface-muted/30 px-4 py-2 text-[11px] text-muted",
                Children =
                [
                    new Span
                    {
                        Children = [new UIText(results.Count == 1 ? "1 result" : $"{results.Count} results")],
                    },
                    new Span
                    {
                        Class = "hidden @[520px]:inline!",
                        Children = [new UIText("↑↓ navigate · Enter open · Esc close")],
                    },
                ],
            };

            var dialog = new Div
            {
                Role = Role.Dialog,
                Class = "relative z-50 mx-4 mt-14 flex w-full max-w-[560px] flex-col overflow-hidden rounded-[14px] border border-border bg-surface-raised shadow-floating",
                OnClick = e => e.StopPropagation(),
                Children = [searchHeader, resultBody, footer],
            };
            dialog.Attributes["aria-modal"] = "true";
            dialog.Attributes["aria-label"] = "Search documentation";
            dialog.Attributes["data-slot"] = "arc-docs-search-modal";

            var scrim = new Div
            {
                Class = "absolute inset-0 z-40 flex items-start justify-center bg-scrim/40",
                OnClick = _ => owner.CloseSearch(),
                Children = [dialog],
            };
            scrim.Attributes["data-slot"] = "arc-docs-search-scrim";
            return scrim;
        }
    }
}
