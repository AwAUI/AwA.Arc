using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One destination link inside a <see cref="MorphNavItem"/> panel.</summary>
public sealed class MorphNavLink
{
    public string Label { get; set; } = "";
    public string? Description { get; set; }
    public SvgDocument? Icon { get; set; }
    public string? Href { get; set; }
}

/// <summary>Featured story card displayed alongside links in a <see cref="MorphNavItem"/> panel.</summary>
public sealed class MorphNavStory
{
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? Href { get; set; }
    public Color? AccentColor { get; set; }
}

/// <summary>Top-level section of <see cref="MorphNav"/>.</summary>
public sealed class MorphNavItem
{
    public string Value { get; set; } = "";
    public string Label { get; set; } = "";
    public string? Href { get; set; }
    public IReadOnlyList<MorphNavLink> Links { get; set; } = Array.Empty<MorphNavLink>();
    public MorphNavStory? Feature { get; set; }
    public string? FooterText { get; set; }
    public bool HasPanel => Links.Count > 0 || Feature is not null;
}

/// <summary>Searchable entry surfaced inside the <see cref="MorphNav"/> inline search face.</summary>
public sealed class MorphNavSearchEntry
{
    public string Label { get; set; } = "";
    public string? Description { get; set; }
    public string? Group { get; set; }
    public SvgDocument? Icon { get; set; }
    public string? Href { get; set; }
    public string? Keywords { get; set; }
}

/// <summary>Navigation payload raised when a <see cref="MorphNav"/> destination is chosen.</summary>
public sealed record MorphNavNavigateEvent(string Label, string? Href, string? Section);

/// <summary>
/// Single-surface morphing site navigation bar: sections expand downward into rich panels with links and
/// featured stories, while the search icon transforms the same surface into an inline ranked search view.
/// </summary>
public sealed partial class MorphNav : Component
{
    private static readonly IReadOnlyList<MorphNavItem> s_defaultItems =
    [
        new MorphNavItem
        {
            Value = "product",
            Label = "Product",
            Links =
            [
                new MorphNavLink { Label = "Design Tokens", Description = "OKLCH palettes, elevation & motion curves", Icon = ArcIcons.Palette, Href = "/tokens" },
                new MorphNavLink { Label = "Components", Description = "Accessible primitives and special controls", Icon = ArcIcons.LayoutGrid, Href = "/components" },
                new MorphNavLink { Label = "Motion Engine", Description = "Closed-form physical springs and gestures", Icon = ArcIcons.Sparkles, Href = "/motion" },
                new MorphNavLink { Label = "Architecture", Description = "AOT-ready rendering and zero-alloc paths", Icon = ArcIcons.Layers, Href = "/architecture" },
            ],
            Feature = new MorphNavStory
            {
                Title = "Arc Special v2",
                Description = "Fluid metaballs, glass optics, and interactive galleries built natively.",
                Href = "/release-notes",
            },
            FooterText = "Explore all 50+ Arc controls and live sandboxes",
        },
        new MorphNavItem
        {
            Value = "resources",
            Label = "Resources",
            Links =
            [
                new MorphNavLink { Label = "Guides", Description = "Step-by-step theming and layout tutorials", Icon = ArcIcons.BookOpen, Href = "/guides" },
                new MorphNavLink { Label = "Templates", Description = "Starter workspaces and dashboard shells", Icon = ArcIcons.FileCode, Href = "/templates" },
                new MorphNavLink { Label = "Changelog", Description = "Weekly improvements and release highlights", Icon = ArcIcons.Clock, Href = "/changelog" },
            ],
        },
        new MorphNavItem
        {
            Value = "pricing",
            Label = "Pricing",
            Href = "/pricing",
        },
    ];

    private static readonly IReadOnlyList<MorphNavSearchEntry> s_defaultSearch =
    [
        new MorphNavSearchEntry { Label = "GlassCard", Description = "Frosted glass panel with specular edge sheen", Group = "Glass", Icon = ArcIcons.Layers, Href = "/glass-card", Keywords = "frosted tilt sheen" },
        new MorphNavSearchEntry { Label = "GooeyMenu", Description = "Metaball liquid action bubbles", Group = "Docks", Icon = ArcIcons.Sparkles, Href = "/gooey-menu", Keywords = "liquid fab menu" },
        new MorphNavSearchEntry { Label = "CoverFlow", Description = "Perspective album carousel with reflections", Group = "Galleries", Icon = ArcIcons.Image, Href = "/cover-flow", Keywords = "carousel 3d covers" },
        new MorphNavSearchEntry { Label = "Theme Tokens", Description = "Configure light/dark OKLCH accent seeds", Group = "Docs", Icon = ArcIcons.Palette, Href = "/tokens", Keywords = "colors dark light" },
    ];

    private readonly State<string?> _openValue = new((string?)null);
    private readonly State<string?> _current = new((string?)null);
    private readonly State<bool> _searchOpen = new(false);
    private readonly State<string> _query = new("");
    private readonly Ref<Element> _artRef = new();
    private Color? _activeStoryAccent;

    private double _panelVal;
    private double _panelVel;
    private double _panelTarget;
    private IDisposable? _animTimer;

    public IReadOnlyList<MorphNavItem>? Items { get; set; }
    public IReadOnlyList<MorphNavSearchEntry>? SearchEntries { get; set; }
    public string BrandName { get; set; } = "Arc Studio";
    public string? BrandHref { get; set; } = "/";
    public string ActionLabel { get; set; } = "Get started";
    public string? Current { get; set; }
    public bool IsCompact { get; set; }
    public string Label { get; set; } = "Primary navigation";
    public string SearchPlaceholder { get; set; } = "Search components, tokens, guides...";
    public Action<MorphNavNavigateEvent>? OnNavigate { get; set; }
    public Action? OnActionInvoked { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    protected override Node Build()
    {
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        var entries = SearchEntries is { Count: > 0 } customSearch ? customSearch : s_defaultSearch;
        string? openVal = _openValue.Value;
        string? activeCurrent = Current ?? _current.Value ?? (items.Count > 0 ? items[0].Value : null);
        bool searchOpen = _searchOpen.Value;
        string query = _query.Value;

        MorphNavItem? openItem = null;
        if (!searchOpen && !string.IsNullOrEmpty(openVal))
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i].Value, openVal, StringComparison.Ordinal) && items[i].HasPanel)
                {
                    openItem = items[i];
                    break;
                }
            }
        }

        var shellChildren = new NodeList(2);
        shellChildren.Add(searchOpen
            ? BuildSearchHeader(query)
            : BuildTopBar(items, activeCurrent, openVal));

        if (searchOpen)
        {
            shellChildren.Add(BuildSearchResults(entries, query));
        }
        else if (openItem is not null)
        {
            shellChildren.Add(BuildPanel(openItem));
        }

        var surface = new Div
        {
            Class = ArcSpecialParts.Cn(
                "w-full max-w-[680px] overflow-hidden rounded-panel border border-border-strong bg-surface-raised shadow-raised transition-all",
                openItem is not null || searchOpen ? "shadow-floating" : null),
            OnKeyDown = HandleKeyDown,
            Children = shellChildren,
        };
        surface.Attributes["aria-label"] = Label;

        var styled = ArcSpecialParts.Style(surface, "arc-morph-nav", "relative inline-flex flex-col", Class, Rest);
        styled.Attributes["data-state"] = searchOpen ? "search" : openItem is not null ? "open" : "idle";
        return styled;
    }

    private Node BuildTopBar(IReadOnlyList<MorphNavItem> items, string? activeCurrent, string? openVal)
    {
        var brandBtn = new UIButton
        {
            Class = "flex items-center gap-2 rounded-control px-2.5 py-1.5 text-sm font-semibold text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => NavigateTo(BrandName, BrandHref, null),
            Children =
            [
                new Div
                {
                    Class = "flex size-6 items-center justify-center rounded-lg bg-accent text-accent-foreground",
                    Children = [ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-3.5 pointer-events-none")],
                },
                new UIText(BrandName),
            ],
        };
        brandBtn.Attributes["type"] = "button";
        brandBtn.Attributes["data-slot"] = "arc-morph-nav-brand";

        var navList = new Div { Class = "flex items-center gap-1" };
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool isOpen = string.Equals(item.Value, openVal, StringComparison.Ordinal);
            bool isCurrent = string.Equals(item.Value, activeCurrent, StringComparison.Ordinal);

            var labelChildren = new NodeList(2);
            labelChildren.Add(new UIText(item.Label));
            if (item.HasPanel)
            {
                labelChildren.Add(ArcSpecialParts.Glyph(
                    ArcIcons.ChevronDown,
                    ArcSpecialParts.Cn("size-3.5 pointer-events-none transition-transform", isOpen ? "rotate-180" : null)));
            }

            var btn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "flex items-center gap-1 rounded-pill px-3 py-1.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isOpen
                        ? "bg-surface-muted text-foreground"
                        : isCurrent
                            ? "text-foreground bg-surface-muted/50"
                            : "text-secondary hover:bg-surface-muted/60 hover:text-foreground"),
                OnClick = _ =>
                {
                    if (item.HasPanel)
                    {
                        bool nextOpen = !isOpen;
                        _openValue.Value = nextOpen ? item.Value : null;
                        StartPanelSpring(nextOpen ? 1.0 : 0.0);
                    }
                    else
                    {
                        NavigateTo(item.Label, item.Href, item.Value);
                    }
                },
                Children = labelChildren,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-expanded"] = item.HasPanel && isOpen ? "true" : "false";
            btn.Attributes["data-slot"] = "arc-morph-nav-item";
            navList.Children.Add(btn);
        }

        var searchBtn = new UIButton
        {
            Class = "flex size-8 items-center justify-center rounded-pill text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                _openValue.Value = null;
                _searchOpen.Value = true;
                StartPanelSpring(1.0);
            },
            Children = [ArcSpecialParts.Glyph(ArcIcons.Search, "size-4 pointer-events-none")],
        };
        searchBtn.Attributes["type"] = "button";
        searchBtn.Attributes["aria-label"] = "Open search";
        searchBtn.Attributes["data-slot"] = "arc-morph-nav-search";

        var ctaBtn = new UIButton
        {
            Class = "rounded-pill bg-accent px-3.5 py-1.5 text-xs font-semibold text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                CloseAll();
                OnActionInvoked?.Invoke();
            },
            Children = [new UIText(ActionLabel)],
        };
        ctaBtn.Attributes["type"] = "button";
        ctaBtn.Attributes["data-slot"] = "arc-morph-nav-cta";

        return new Div
        {
            Class = ArcSpecialParts.Cn(
                "flex items-center justify-between gap-3 px-3",
                IsCompact ? "py-1.5" : "py-2.5"),
            Children =
            [
                brandBtn,
                navList,
                new Div { Class = "flex items-center gap-1.5", Children = [searchBtn, ctaBtn] },
            ],
        };
    }

    private Node BuildPanel(MorphNavItem item)
    {
        var linkGrid = new Div
        {
            Class = item.Links.Count > 3 ? "grid grid-cols-2 gap-2 flex-1" : "flex flex-col gap-1.5 flex-1",
        };
        for (int i = 0; i < item.Links.Count; i++)
        {
            var link = item.Links[i];
            var textCol = new NodeList(2);
            textCol.Add(new UIText(link.Label) { Class = "text-xs font-semibold text-foreground" });
            if (!string.IsNullOrEmpty(link.Description))
            {
                textCol.Add(new UIText(link.Description) { Class = "text-[11px] text-muted leading-snug" });
            }

            var btn = new UIButton
            {
                Class = "flex items-start gap-2.5 rounded-control p-2.5 text-left hover:bg-surface-muted/80 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => NavigateTo(link.Label, link.Href, item.Value),
                Children =
                [
                    new Div
                    {
                        Class = "flex size-8 shrink-0 items-center justify-center rounded-control border border-border-subtle bg-surface text-foreground",
                        Children = [ArcSpecialParts.Glyph(link.Icon ?? ArcIcons.ArrowUpRight, "size-4 pointer-events-none")],
                    },
                    new Div { Class = "flex flex-col gap-0.5 min-w-0", Children = textCol },
                ],
            };
            btn.Attributes["type"] = "button";
            linkGrid.Children.Add(btn);
        }

        var rowChildren = new NodeList(2);
        rowChildren.Add(linkGrid);

        if (item.Feature is { } story)
        {
            _activeStoryAccent = story.AccentColor;
            var art = new DrawingSurface(PaintStoryArtSurface)
            {
                Ref = _artRef,
                Width = 188f,
                Height = 84f,
                Class = "block w-full rounded-control overflow-hidden",
                Style = "height: 84px;",
            };
            var card = new UIButton
            {
                Class = "flex w-[204px] shrink-0 flex-col gap-2 rounded-control border border-border-subtle bg-surface p-2.5 text-left hover:border-border-strong transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => NavigateTo(story.Title, story.Href, item.Value),
                Children =
                [
                    art,
                    new UIText(story.Title) { Class = "text-xs font-semibold text-foreground" },
                    new UIText(story.Description ?? "") { Class = "text-[11px] text-muted leading-snug" },
                ],
            };
            card.Attributes["type"] = "button";
            rowChildren.Add(card);
        }

        var panelChildren = new NodeList(2);
        panelChildren.Add(new Div { Class = "flex flex-wrap gap-3 p-3.5", Children = rowChildren });
        if (!string.IsNullOrEmpty(item.FooterText))
        {
            panelChildren.Add(new Div
            {
                Class = "flex items-center justify-between border-t border-border-subtle bg-surface-muted/40 px-4 py-2 text-[11px] text-secondary",
                Children = [new UIText(item.FooterText)],
            });
        }

        var panel = new Div
        {
            Class = "border-t border-border-subtle",
            Children = panelChildren,
        };
        panel.Attributes["data-slot"] = "arc-morph-nav-panel";
        return panel;
    }

    private Node BuildSearchHeader(string query)
    {
        var input = new UIInput
        {
            Value = query,
            Placeholder = SearchPlaceholder,
            InputType = "search",
            Class = "w-full min-w-0 flex-1 border-0 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
            OnInput = e => _query.Value = e.Value,
        };

        var closeBtn = new UIButton
        {
            Class = "flex size-7 items-center justify-center rounded-pill text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => CloseAll(),
            Children = [ArcSpecialParts.Glyph(ArcIcons.X, "size-4 pointer-events-none")],
        };
        closeBtn.Attributes["type"] = "button";
        closeBtn.Attributes["aria-label"] = "Close search";

        return new Div
        {
            Class = "flex items-center gap-2.5 px-3.5 py-2.5",
            Children = [ArcSpecialParts.Glyph(ArcIcons.Search, "size-4 text-muted shrink-0"), input, closeBtn],
        };
    }

    private Node BuildSearchResults(IReadOnlyList<MorphNavSearchEntry> entries, string query)
    {
        string trimmed = query.Trim();
        var list = new Div { Class = "flex flex-col gap-1 border-t border-border-subtle p-2.5" };
        list.Attributes["data-slot"] = "arc-morph-nav-panel";

        int matched = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (trimmed.Length > 0 && !MatchesEntry(entry, trimmed)) continue;
            matched++;

            var row = new UIButton
            {
                Class = "flex w-full items-center justify-between gap-3 rounded-control px-2.5 py-2 text-left hover:bg-surface-muted/80 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => NavigateTo(entry.Label, entry.Href, null),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0",
                        Children =
                        [
                            ArcSpecialParts.Glyph(entry.Icon ?? ArcIcons.Search, "size-4 text-secondary shrink-0"),
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(entry.Label) { Class = "text-xs font-medium text-foreground truncate" },
                                    new UIText(entry.Description ?? "") { Class = "text-[11px] text-muted truncate" },
                                ],
                            },
                        ],
                    },
                    new UIText(entry.Group ?? "") { Class = "text-[11px] text-muted shrink-0" },
                ],
            };
            row.Attributes["type"] = "button";
            list.Children.Add(row);
        }

        if (matched == 0)
        {
            list.Children.Add(new UIText(FormattableString.Invariant($"No results for \"{trimmed}\""))
            {
                Class = "px-3 py-4 text-center text-xs text-muted",
            });
        }

        return list;
    }

    private static bool MatchesEntry(MorphNavSearchEntry entry, string query)
        => entry.Label.Contains(query, StringComparison.OrdinalIgnoreCase)
           || (entry.Description is not null && entry.Description.Contains(query, StringComparison.OrdinalIgnoreCase))
           || (entry.Group is not null && entry.Group.Contains(query, StringComparison.OrdinalIgnoreCase))
           || (entry.Keywords is not null && entry.Keywords.Contains(query, StringComparison.OrdinalIgnoreCase));

    private void NavigateTo(string label, string? href, string? section)
    {
        if (!string.IsNullOrEmpty(section))
        {
            _current.Value = section;
        }
        CloseAll();
        OnNavigate?.Invoke(new MorphNavNavigateEvent(label, href, section));
    }

    private void CloseAll()
    {
        _openValue.Value = null;
        _searchOpen.Value = false;
        _query.Value = "";
        StartPanelSpring(0.0);
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            CloseAll();
        }
    }

    private void InvalidateArt() => (_artRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void StartPanelSpring(double target)
    {
        _panelTarget = target;
        _animTimer?.Dispose();
        _animTimer = null;
        if (Root?.Clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _panelVal = target;
            _panelVel = 0;
            InvalidateArt();
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool moving = ArcSpecialParts.StepSpring(ref _panelVal, ref _panelVel, _panelTarget, 1.0 / 60.0, ArcMotionPresets.Morph);
            InvalidateArt();
            if (moving) ScheduleTick();
            else _animTimer = null;
        });
    }

    private void PaintStoryArtSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.Tokens;
        PaintStoryArt(ctx.DrawingContext, ctx.ContentBox, _activeStoryAccent ?? tokens.Accent, tokens, Math.Clamp(_panelVal, 0.0, 1.0));
    }

    private static void PaintStoryArt(DrawingContext dc, Rect rect, Color accent, ArcDesignTokens tokens, double progress)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        var bg = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(rect.Width, rect.Height),
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(accent, 0.85f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Series3, 0.78f)),
            ]);
        dc.FillRoundRect(new RoundRect(rect, 10f), new Paint(bg));
        float ox = rect.Width * (0.3f + (float)progress * 0.15f);
        ArcSpecialParts.DrawCircle(dc, ox, rect.Height * 0.42f, 26f, ArcSpecialParts.WithAlpha(tokens.Background, 0.24f));
        ArcSpecialParts.StrokeCircle(dc, rect.Width * 0.72f, rect.Height * 0.62f, 20f, ArcSpecialParts.WithAlpha(tokens.Background, 0.45f), new Stroke(1.5f));
    }
}
