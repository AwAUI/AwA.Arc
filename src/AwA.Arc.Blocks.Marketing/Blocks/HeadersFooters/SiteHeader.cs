using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>A mega-menu destination card inside <see cref="SiteHeader"/>.</summary>
public sealed record HeaderMegaItem(string Title, string Description, SvgDocument Icon, string? Badge = null);

/// <summary>
/// Sticky website header with brand mark, active nav links, interactive mega-menu dropdown panels,
/// mobile menu drawer toggle, and primary CTA buttons.
/// </summary>
public sealed partial class SiteHeader : Component
{
    private static readonly string[] NavLinks = ["Product", "Blocks", "Developers", "Pricing"];

    private static readonly Dictionary<string, HeaderMegaItem[]> MegaMenus = new(StringComparer.Ordinal)
    {
        ["Product"] =
        [
            new("Core Components", "90+ accessible primitives with semantic tokens and spring motion.", ArcIcons.Layers, "MIT"),
            new("GradientMesh", "Linear-light interactive mesh gradients with CSS and PNG export.", ArcIcons.Palette, "New"),
            new("NativeAOT Runtime", "Compile-time Tailwind CSS and zero-reflection markup trees.", ArcIcons.Cpu),
        ],
        ["Blocks"] =
        [
            new("Marketing & Heroes", "37 landing, pricing, commerce, and social-proof blocks.", ArcIcons.Sparkles, "37"),
            new("Analytics & Finance", "KPI drilldowns, MRR waterfalls, and cohort retention heatmaps.", ArcIcons.ChartLine, "16"),
            new("AI & Agents", "Chat threads, eval suites, prompt studio, and approval queues.", ArcIcons.Brain, "28"),
        ],
        ["Developers"] =
        [
            new("Documentation", "Guides, API reference, and theming recipes.", ArcIcons.BookOpen),
            new("Changelog", "Weekly releases, benchmarks, and migration notes.", ArcIcons.GitBranch),
        ],
    };

    private readonly State<string> _activeNav = new("Product");
    private readonly State<string?> _openMenu = new((string?)null);
    private readonly State<bool> _mobileOpen = new(false);

    public string BrandName { get; set; } = "AwA.Arc";
    public string PrimaryCta { get; set; } = "Get started";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string active = _activeNav.Value;
        string? openMenu = _openMenu.Value;
        bool mobileOpen = _mobileOpen.Value;

        var navButtons = new NodeList();
        for (int i = 0; i < NavLinks.Length; i++)
        {
            string link = NavLinks[i];
            bool hasMega = MegaMenus.ContainsKey(link);
            bool isOpen = openMenu == link;
            bool isActive = active == link;

            var btnChildren = new NodeList { new UIText(link) };
            if (hasMega)
            {
                btnChildren.Add(BlockParts.Glyph(isOpen ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-3.5"));
            }

            var navBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex items-center gap-1 rounded-control px-3 py-1.5 text-xs font-medium cursor-pointer transition-colors",
                    isActive || isOpen ? "bg-surface-muted text-foreground" : "text-secondary hover:text-foreground hover:bg-surface-muted/60"),
                OnClick = _ =>
                {
                    _activeNav.Value = link;
                    if (hasMega) _openMenu.Value = isOpen ? null : link;
                    else _openMenu.Value = null;
                },
                Children = btnChildren,
            };
            navBtn.Attributes["type"] = "button";
            navBtn.Attributes["aria-expanded"] = isOpen ? "true" : "false";
            navButtons.Add(navBtn);
        }

        var topBar = new Div
        {
            Class = "flex items-center justify-between gap-4 px-5 py-3.5 bg-surface/95 border-b border-border-subtle",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-6",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 font-semibold text-sm text-foreground",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex size-7 items-center justify-center rounded-control bg-foreground text-background",
                                    Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-3.5")],
                                },
                                new UIText(BrandName),
                            ],
                        },
                        new Div { Class = "hidden md:flex items-center gap-1", Children = navButtons },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Class = "hidden sm:inline-flex", Children = [new UIText("Sign in")] },
                        new Button { Variant = ButtonVariant.Primary, Size = ControlSize.Small, Children = [new UIText(PrimaryCta)] },
                        new UIButton
                        {
                            Class = "inline-flex md:hidden size-8 items-center justify-center rounded-control border border-border text-foreground cursor-pointer",
                            OnClick = _ => _mobileOpen.Value = !_mobileOpen.Peek(),
                            Children = [BlockParts.Glyph(mobileOpen ? ArcIcons.X : ArcIcons.Menu, "size-4")],
                        },
                    ],
                },
            ],
        };

        var rootChildren = new NodeList { topBar };

        // Mega-menu dropdown panel
        if (!string.IsNullOrEmpty(openMenu) && MegaMenus.TryGetValue(openMenu, out var items))
        {
            var cards = new NodeList();
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                cards.Add(new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface-raised p-3.5 flex items-start gap-3 hover:border-accent cursor-pointer transition-colors",
                    OnClick = _ => _openMenu.Value = null,
                    Children =
                    [
                        new Div
                        {
                            Class = "flex size-8 shrink-0 items-center justify-center rounded-control bg-accent-subtle text-accent",
                            Children = [BlockParts.Glyph(item.Icon, "size-4")],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-0.5 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(item.Title)] },
                                        !string.IsNullOrEmpty(item.Badge)
                                            ? new Badge { Variant = BadgeVariant.Accent, Children = [new UIText(item.Badge)] }
                                            : new Span(),
                                    ],
                                },
                                new Div { Class = "text-[11px] text-secondary leading-relaxed", Children = [new UIText(item.Description)] },
                            ],
                        },
                    ],
                });
            }

            rootChildren.Add(new Div
            {
                Class = "p-4 bg-surface border-b border-border grid grid-cols-1 md:grid-cols-3 gap-3 shadow-floating",
                Children = cards,
            });
        }

        // Mobile menu drawer
        if (mobileOpen)
        {
            var mobileItems = new NodeList();
            for (int i = 0; i < NavLinks.Length; i++)
            {
                string link = NavLinks[i];
                mobileItems.Add(new Div
                {
                    Class = BlockParts.Cn(
                        "rounded-control px-3 py-2 text-sm font-medium cursor-pointer",
                        link == active ? "bg-accent-subtle text-accent" : "text-foreground hover:bg-surface-muted"),
                    OnClick = _ =>
                    {
                        _activeNav.Value = link;
                        _mobileOpen.Value = false;
                    },
                    Children = [new UIText(link)],
                });
            }

            rootChildren.Add(new Div
            {
                Class = "p-4 bg-surface-raised border-b border-border flex flex-col gap-1.5",
                Children = mobileItems,
            });
        }

        // Context bar showing active section
        rootChildren.Add(new Div
        {
            Class = "px-5 py-2.5 bg-surface-muted/35 text-xs text-muted flex items-center justify-between",
            Children =
            [
                new UIText("Active navigation: " + active),
                new Span { Class = "text-secondary", Children = [new UIText(openMenu is not null ? "Mega menu open: " + openMenu : "Click Product, Blocks, or Developers to open mega menu")] },
            ],
        });

        return BlockParts.Shell("arc-block-site-header", Class, Rest, rootChildren);
    }
}
