using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class MorphNavDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-docks-tabs",
            "MorphNav",
            new SpecialDemoItem(
                "MorphNav",
                "Single-surface morphing navigation bar: a centered pill that springs smoothly into multi-column link panels with featured story cards, inline 4-tier ranked search, compact scroll tightening, and responsive folding below 720 px.",
                static () => new MorphNavDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="MorphNav"/> recreating all four official demos:
/// <c>Preview</c>, <c>Current</c>, <c>Folded</c>, and <c>Tighten on scroll</c>.
/// </summary>
public sealed partial class MorphNavDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Hover a section: the surface grows into its panel and follows you to the next one. Press search, or switch to compact."),
        ("Current", "Plain items are links. Navigate reports each choice; setting Current marks the section you are in."),
        ("Folded", "Narrower than CollapseBelow (720 px of its own width), the bar folds its items into one menu."),
        ("Tighten on scroll", "Scroll the page: past 24 px the bar tightens; back at the top it opens up again."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"morph-nav-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new MorphNavCurrentDemoView { Key = "mn-tab-current" },
            2 => new MorphNavFoldedDemoView { Key = "mn-tab-folded" },
            3 => new MorphNavTightenOnScrollDemoView { Key = "mn-tab-scroll" },
            _ => new MorphNavPreviewDemoView { Key = "mn-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 620px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-start justify-center py-1",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[540px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }

    internal static Node BuildLanternMark(ArcDesignTokens tokens)
    {
        var icon = new AwAUI.UI.Svg(ArcIcons.Sparkles)
        {
            Class = "shrink-0 pointer-events-none",
            Style = FormattableString.Invariant(
                $"width:15px;height:15px;color:{CssColor(tokens.Background)};"),
        };
        icon.Attributes["aria-hidden"] = "true";

        return new Div
        {
            Class = "flex items-center justify-center",
            Style = FormattableString.Invariant(
                $"width:26px;height:26px;border-radius:8px;background:{CssColor(tokens.Foreground)};"),
            Children = [icon],
        };
    }

    internal static string CssColor(Color c)
    {
        int r = Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return FormattableString.Invariant($"rgb({r},{g},{b})");
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: Lantern nav with 3 rich panels, search, status, and Full/Compact switch.</summary>
internal sealed partial class MorphNavPreviewDemoView : Component
{
    private static readonly SegmentedOption[] s_barSizeOptions =
    [
        new("full", "Full"),
        new("compact", "Compact"),
    ];

    private static readonly IReadOnlyList<MorphNavItem> s_items =
    [
        new MorphNavItem
        {
            Value = "platform",
            Label = "Platform",
            Links =
            [
                new MorphNavLink { Label = "Notebooks", Description = "Notes, sketches and photos in one place", Icon = ArcIcons.FileText, Href = "/notebooks" },
                new MorphNavLink { Label = "Maps", Description = "Pin every note to where you took it", Icon = ArcIcons.Globe, Href = "/maps" },
                new MorphNavLink { Label = "Timeline", Description = "Walk back through trips and seasons", Icon = ArcIcons.Clock, Href = "/timeline" },
                new MorphNavLink { Label = "Sync", Description = "Works offline and catches up later", Icon = ArcIcons.RefreshCw, Href = "/sync" },
                new MorphNavLink { Label = "Sharing", Description = "Send a trail to friends or a class", Icon = ArcIcons.Share2, Href = "/sharing" },
                new MorphNavLink { Label = "Exports", Description = "PDF, CSV and GPX in one step", Icon = ArcIcons.Download, Href = "/exports" },
            ],
            Feature = new MorphNavStory
            {
                Title = "Lantern 3 brings tide tables",
                Description = "Plan your walks around the water, hour by hour",
                Href = "/blog/lantern-3",
                SceneIndex = 1,
            },
            FooterLink = new MorphNavLink { Label = "Exports now keep your photo captions", Href = "/changelog/captions" },
        },
        new MorphNavItem
        {
            Value = "teams",
            Label = "Teams",
            Links =
            [
                new MorphNavLink { Label = "Classrooms", Description = "Shared notebooks for a whole class", Icon = ArcIcons.Users, Href = "/teams/classrooms" },
                new MorphNavLink { Label = "Birding clubs", Description = "Species lists that fill in as you walk", Icon = ArcIcons.Eye, Href = "/teams/birding" },
                new MorphNavLink { Label = "Research", Description = "Tag, filter and cite every sighting", Icon = ArcIcons.Database, Href = "/teams/research" },
                new MorphNavLink { Label = "Hiking groups", Description = "One shared map for every trip", Icon = ArcIcons.Flag, Href = "/teams/hiking" },
            ],
            Feature = new MorphNavStory
            {
                Title = "How a river trust logged four thousand sightings",
                Description = "Case study · 6 min read",
                Href = "/stories/river-trust",
                SceneIndex = 10,
            },
        },
        new MorphNavItem
        {
            Value = "learn",
            Label = "Learn",
            Links =
            [
                new MorphNavLink { Label = "Guides", Description = "Start with the basics", Icon = ArcIcons.BookOpen, Href = "/guides" },
                new MorphNavLink { Label = "Changelog", Description = "What changed this month", Icon = ArcIcons.Sparkles, Href = "/changelog" },
                new MorphNavLink { Label = "Community", Description = "Ask other walkers", Icon = ArcIcons.MessageCircle, Href = "/community" },
                new MorphNavLink { Label = "Help", Description = "Talk to a person", Icon = ArcIcons.CircleHelp, Href = "/help" },
            ],
            Feature = new MorphNavStory
            {
                Title = "A beginner's field kit",
                Description = "Guide · 9 min read",
                Href = "/guides/field-kit",
                SceneIndex = 2,
            },
        },
        new MorphNavItem { Value = "pricing", Label = "Pricing", Href = "/pricing" },
    ];

    private static readonly IReadOnlyList<MorphNavSearchEntry> s_searchEntries =
    [
        new MorphNavSearchEntry { Label = "Notebooks", Description = "Notes, sketches and photos in one place", Group = "Platform", Icon = ArcIcons.FileText, Href = "/notebooks" },
        new MorphNavSearchEntry { Label = "Maps", Description = "Pin every note to where you took it", Group = "Platform", Icon = ArcIcons.Globe, Href = "/maps" },
        new MorphNavSearchEntry { Label = "Pricing", Description = "Free, Plus and Team plans", Group = "Company", Icon = ArcIcons.Tag, Href = "/pricing", Keywords = "plans cost billing" },
        new MorphNavSearchEntry { Label = "Guides", Description = "Start with the basics", Group = "Learn", Icon = ArcIcons.BookOpen, Href = "/guides" },
        new MorphNavSearchEntry { Label = "Changelog", Description = "What changed this month", Group = "Learn", Icon = ArcIcons.Sparkles, Href = "/changelog", Keywords = "release news" },
        new MorphNavSearchEntry { Label = "Sync", Description = "Works offline and catches up later", Group = "Platform", Icon = ArcIcons.RefreshCw, Href = "/sync" },
        new MorphNavSearchEntry { Label = "Exports", Description = "PDF, CSV and GPX in one step", Group = "Platform", Icon = ArcIcons.Download, Href = "/exports" },
        new MorphNavSearchEntry { Label = "Classrooms", Description = "Shared notebooks for a whole class", Group = "Teams", Icon = ArcIcons.Users, Href = "/teams/classrooms", Keywords = "school students" },
        new MorphNavSearchEntry { Label = "Help", Description = "Talk to a person", Group = "Learn", Icon = ArcIcons.CircleHelp, Href = "/help", Keywords = "support contact" },
        new MorphNavSearchEntry { Label = "About Lantern", Description = "The small team behind the app", Group = "Company", Icon = ArcIcons.Heart, Href = "/about" },
    ];

    private readonly State<string> _barSize = new("full");
    private readonly State<string?> _current = new((string?)null);
    private readonly State<string> _status = new("Point at a section, or open search from the bar");

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool isCompact = string.Equals(_barSize.Value, "compact", StringComparison.Ordinal);

        return new Div
        {
            Class = "relative w-full flex flex-col justify-between items-center",
            Style = "max-width:740px;height:560px;padding:14px 14px 8px 14px;overflow:visible;",
            Children =
            [
                new MorphNav
                {
                    BrandName = "Lantern",
                    BrandMark = MorphNavDemoShowcase.BuildLanternMark(tokens),
                    ActionLabel = "Get started",
                    SearchPlaceholder = "Search Lantern",
                    Label = "Lantern",
                    Current = _current.Value,
                    IsCompact = isCompact,
                    Items = s_items,
                    SearchEntries = s_searchEntries,
                    OnNavigate = e =>
                    {
                        _status.Value = $"Opened {e.Label}";
                        if (e.Section is not null)
                        {
                            _current.Value = e.Section;
                        }
                    },
                    OnActionInvoked = () => _status.Value = "Clicked Get started",
                },
                new Div
                {
                    Class = "flex flex-col items-center gap-3",
                    Children =
                    [
                        new UIText(_status.Value)
                        {
                            Class = "text-xs text-muted text-center",
                        },
                        new ArcSegmentedControl
                        {
                            Options = s_barSizeOptions,
                            Value = _barSize.Value,
                            ValueChanged = v => _barSize.Value = v,
                            Size = ControlSize.Small,
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>Current.axaml</c> / <c>Current.axaml.cs</c>: plain-item docs nav tracking Current.</summary>
internal sealed partial class MorphNavCurrentDemoView : Component
{
    private static readonly IReadOnlyList<MorphNavItem> s_items =
    [
        new MorphNavItem { Value = "overview", Label = "Overview", Href = "/docs" },
        new MorphNavItem { Value = "guides", Label = "Guides", Href = "/docs/guides" },
        new MorphNavItem { Value = "api", Label = "API", Href = "/docs/api" },
        new MorphNavItem { Value = "changelog", Label = "Changelog", Href = "/docs/changelog" },
    ];

    private readonly State<string> _current = new("overview");
    private readonly State<string> _pageTitle = new("Overview");

    protected override Node Build()
    {
        return new Div
        {
            Class = "relative w-full flex flex-col items-center",
            Style = "max-width:740px;height:220px;padding:14px 14px 0 14px;overflow:visible;",
            Children =
            [
                new MorphNav
                {
                    BrandName = "Lantern docs",
                    ActionLabel = null,
                    Current = _current.Value,
                    Items = s_items,
                    SearchEntries = Array.Empty<MorphNavSearchEntry>(),
                    OnNavigate = e =>
                    {
                        _pageTitle.Value = e.Label;
                        _current.Value = e.Section ?? "overview";
                    },
                },
                new Div
                {
                    Class = "flex flex-1 items-center justify-center",
                    Style = "margin-top:24px;",
                    Children =
                    [
                        new UIText(_pageTitle.Value)
                        {
                            Class = "text-foreground",
                            Style = "font-size:22px;font-weight:500;",
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>Folded.axaml</c>: 460 px container below CollapseBelow (720 px) collapsing sections into one Menu.</summary>
internal sealed partial class MorphNavFoldedDemoView : Component
{
    private static readonly IReadOnlyList<MorphNavItem> s_items =
    [
        new MorphNavItem
        {
            Value = "platform",
            Label = "Platform",
            Links =
            [
                new MorphNavLink { Label = "Notebooks", Icon = ArcIcons.FileText, Href = "/notebooks" },
                new MorphNavLink { Label = "Maps", Icon = ArcIcons.Globe, Href = "/maps" },
                new MorphNavLink { Label = "Timeline", Icon = ArcIcons.Clock, Href = "/timeline" },
                new MorphNavLink { Label = "Sync", Icon = ArcIcons.RefreshCw, Href = "/sync" },
            ],
        },
        new MorphNavItem
        {
            Value = "teams",
            Label = "Teams",
            Links =
            [
                new MorphNavLink { Label = "Classrooms", Icon = ArcIcons.Users, Href = "/teams/classrooms" },
                new MorphNavLink { Label = "Research", Icon = ArcIcons.Database, Href = "/teams/research" },
                new MorphNavLink { Label = "Hiking groups", Icon = ArcIcons.Flag, Href = "/teams/hiking" },
            ],
        },
        new MorphNavItem
        {
            Value = "learn",
            Label = "Learn",
            Links =
            [
                new MorphNavLink { Label = "Guides", Icon = ArcIcons.BookOpen, Href = "/guides" },
                new MorphNavLink { Label = "Help", Icon = ArcIcons.CircleHelp, Href = "/help" },
            ],
        },
        new MorphNavItem { Value = "pricing", Label = "Pricing", Href = "/pricing" },
        new MorphNavItem { Value = "journal", Label = "Journal", Href = "/journal" },
    ];

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;

        return new Div
        {
            Class = "relative flex flex-col items-center border border-dashed border-border-subtle rounded-[16px] bg-surface/30",
            Style = "width:460px;max-width:100%;height:420px;padding-top:14px;overflow:visible;",
            Children =
            [
                new MorphNav
                {
                    BrandName = "Lantern",
                    BrandMark = MorphNavDemoShowcase.BuildLanternMark(tokens),
                    ActionLabel = "Get started",
                    ViewportWidth = 460.0,
                    Items = s_items,
                    SearchEntries = Array.Empty<MorphNavSearchEntry>(),
                },
            ],
        };
    }
}

/// <summary>Official <c>TightenOnScroll.axaml</c> / <c>TightenOnScroll.axaml.cs</c>: scrollable article tightening MorphNav past 24 px.</summary>
internal sealed partial class MorphNavTightenOnScrollDemoView : Component
{
    private static readonly IReadOnlyList<MorphNavItem> s_items =
    [
        new MorphNavItem
        {
            Value = "platform",
            Label = "Platform",
            Links =
            [
                new MorphNavLink { Label = "Notebooks", Description = "Notes, sketches and photos in one place", Icon = ArcIcons.FileText, Href = "/notebooks" },
                new MorphNavLink { Label = "Maps", Description = "Pin every note to where you took it", Icon = ArcIcons.Globe, Href = "/maps" },
                new MorphNavLink { Label = "Timeline", Description = "Walk back through trips and seasons", Icon = ArcIcons.Clock, Href = "/timeline" },
            ],
        },
        new MorphNavItem { Value = "journal", Label = "Journal", Href = "/journal" },
        new MorphNavItem { Value = "pricing", Label = "Pricing", Href = "/pricing" },
    ];

    private readonly State<bool> _compact = new(false);
    private readonly State<string?> _current = new("journal");

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;

        return new Div
        {
            Class = "relative w-full rounded-[16px] border border-border bg-surface",
            Style = "max-width:680px;height:420px;overflow:hidden;",
            Children =
            [
                new Div
                {
                    Class = "w-full h-full",
                    Style = "overflow-y:auto;box-sizing:border-box;",
                    OnScroll = e =>
                    {
                        bool next = e.Offset.Y > 24f;
                        if (next != _compact.Peek())
                        {
                            _compact.Value = next;
                        }
                    },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col mx-auto",
                            Style = "max-width:560px;padding:96px 40px 40px 40px;gap:14px;",
                            Children =
                            [
                                new UIText("Notes from the estuary")
                                {
                                    Class = "text-foreground",
                                    Style = "font-size:28px;font-weight:500;line-height:34px;",
                                },
                                new UIText("Every spring the river brings the same visitors back: terns first, then the waders that feed on the mud at low tide. This season we kept a shared notebook for the whole walk, one page per morning.")
                                {
                                    Class = "text-secondary",
                                    Style = "font-size:14px;line-height:22px;",
                                },
                                new UIText("The tide tables decided our hours. On neap tides the flats stay covered and the birds keep to the far bank, so those mornings went to the reed beds and the old sea wall instead.")
                                {
                                    Class = "text-secondary",
                                    Style = "font-size:14px;line-height:22px;",
                                },
                                new Div
                                {
                                    Class = "w-full bg-surface-muted",
                                    Style = "height:160px;border-radius:16px;",
                                },
                                new UIText("What we counted")
                                {
                                    Class = "text-foreground",
                                    Style = "font-size:18px;font-weight:500;margin-top:8px;",
                                },
                                new UIText("Two hundred and twelve redshank on the best morning, a single spoonbill that stayed for three days, and more curlew than any of us had seen in one place. Each sighting is pinned to the spot where it was made.")
                                {
                                    Class = "text-secondary",
                                    Style = "font-size:14px;line-height:22px;",
                                },
                                new UIText("Next year we want to start earlier and walk the north shore as well. If you would like to join, the notebook is open to anyone in the club.")
                                {
                                    Class = "text-secondary",
                                    Style = "font-size:14px;line-height:22px;",
                                },
                                new Div
                                {
                                    Class = "w-full bg-surface-muted",
                                    Style = "height:160px;border-radius:16px;",
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Style = "position:absolute;top:14px;left:14px;right:14px;z-index:20;pointer-events:none;",
                    Children =
                    [
                        new Div
                        {
                            Style = "pointer-events:auto;",
                            Children =
                            [
                                new MorphNav
                                {
                                    BrandName = "Lantern",
                                    BrandMark = MorphNavDemoShowcase.BuildLanternMark(tokens),
                                    ActionLabel = "Get started",
                                    Current = _current.Value,
                                    IsCompact = _compact.Value,
                                    Items = s_items,
                                    SearchEntries = Array.Empty<MorphNavSearchEntry>(),
                                    OnNavigate = e =>
                                    {
                                        if (e.Section is not null)
                                        {
                                            _current.Value = e.Section;
                                        }
                                    },
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}
