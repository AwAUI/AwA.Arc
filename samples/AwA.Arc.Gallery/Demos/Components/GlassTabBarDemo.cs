using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class GlassTabBarDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-glass",
            "GlassTabBar",
            new SpecialDemoItem(
                "GlassTabBar",
                "Floating frosted-glass navigation tab bar with independent spring-gliding lens capsule, pointer drag scrubbing, badges, and NoBackdrop fallback.",
                static () => new GlassTabBarShowcase()));
    }
}

/// <summary>
/// Official ArcGallery GlassTabBar showcase faithfully recreating <c>Preview.axaml</c> (Discover app shell),
/// <c>IconsOnly.axaml</c> (compact bar with dot/count badges over ambient gradient orbs), and optical fallback states.
/// </summary>
internal sealed partial class GlassTabBarShowcase : Component
{
    private static readonly IReadOnlyList<GlassTab> s_previewTabs =
    [
        new GlassTab { Id = "home", Label = "Home", Icon = ArcIcons.House },
        new GlassTab { Id = "search", Label = "Search", Icon = ArcIcons.Search },
        new GlassTab { Id = "saved", Label = "Saved", Icon = ArcIcons.Bookmark, Badge = "" },
        new GlassTab { Id = "profile", Label = "Profile", Icon = ArcIcons.User },
    ];

    private static readonly IReadOnlyList<GlassTab> s_iconsOnlyTabs =
    [
        new GlassTab { Id = "inbox", Label = "Inbox", Icon = ArcIcons.Inbox, Badge = "3" },
        new GlassTab { Id = "calendar", Label = "Calendar", Icon = ArcIcons.Calendar },
        new GlassTab { Id = "messages", Label = "Messages", Icon = ArcIcons.MessageCircle, Badge = "" },
        new GlassTab { Id = "files", Label = "Files", Icon = ArcIcons.Folder },
        new GlassTab { Id = "settings", Label = "Settings", Icon = ArcIcons.Settings },
    ];

    private readonly State<string> _tab = new("preview");
    private readonly State<int> _previewSelected = new(0);
    private readonly State<int> _iconsSelected = new(2);

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("icons-only", "Icons only", activeTab == "icons-only"),
                BuildTab("fallbacks", "No backdrop", activeTab == "fallbacks"),
            ],
        };
        tabs.Attributes["data-slot"] = "glass-tab-bar-demo-tabs";

        Node stage = activeTab switch
        {
            "icons-only" => BuildIconsOnlyDemo(),
            "fallbacks" => BuildFallbacksDemo(),
            _ => BuildPreviewDemo(),
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-4",
            Children = [tabs, stage],
        };
    }

    private Node BuildTab(string id, string label, bool active)
    {
        var btn = new UIButton
        {
            Class = active
                ? "inline-flex h-7 items-center rounded-full bg-foreground px-3 text-xs font-medium text-background transition-colors cursor-pointer outline-none"
                : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => _tab.Value = id,
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = $"glass-tab-bar-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Glass/GlassTabBar/Preview.axaml</c>:
    /// 360×560 rounded-32px app shell with scrolling colorful "Discover" cards underneath the floating frosted pill.
    /// </summary>
    private Node BuildPreviewDemo()
    {
        int selected = _previewSelected.Value;
        string heading = selected switch
        {
            1 => "Search",
            2 => "Saved",
            3 => "Profile",
            _ => "Discover",
        };

        var feed = new Div
        {
            Class = "flex w-full flex-col",
            Style = "gap: 12px; padding: 20px 16px 110px 16px;",
            Children =
            [
                new UIText(heading)
                {
                    Class = "font-semibold text-foreground",
                    Style = "font-size: 26px; line-height: 1.2; margin: 0 0 4px 4px;",
                },
                BuildFeedCard("Coastal walks", 180, "#E07A5F", "#FFFFFF"),
                BuildFeedCard("Night markets", 120, "#3D405B", "#FFFFFF"),
                BuildFeedCard("Lake cabins", 180, "#81B29A", "#FFFFFF"),
                BuildFeedCard("Bakeries", 140, "#F2CC8F", "#3D405B"),
                BuildFeedCard("Ferry routes", 180, "#5E81AC", "#FFFFFF"),
            ],
        };

        var phoneShell = new Div
        {
            Class = "relative mx-auto overflow-hidden border border-border bg-background",
            Style = "width: 360px; height: 560px; border-radius: 32px;",
            Children =
            [
                new Div
                {
                    Class = "h-full w-full overflow-y-auto",
                    Children = [feed],
                },
                new Div
                {
                    Class = "pointer-events-none absolute inset-x-0 bottom-0 flex justify-center",
                    Style = "padding-bottom: 18px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-auto",
                            Children =
                            [
                                new GlassTabBar
                                {
                                    Tabs = s_previewTabs,
                                    SelectedIndex = selected,
                                    OnSelect = (i, _) => _previewSelected.Value = i,
                                },
                            ],
                        },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-2",
            Children =
            [
                phoneShell,
                new UIText("Scroll the feed behind the floating pill, click any tab, or press and drag the active glass lens to scrub across tabs.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    private static Node BuildFeedCard(string title, int heightPx, string bgHex, string fgHex)
    {
        return new Div
        {
            Class = "flex w-full shrink-0 items-end",
            Style = $"height: {heightPx}px; border-radius: 20px; background: {bgHex}; padding: 16px;",
            Children =
            [
                new UIText(title)
                {
                    Class = "font-semibold",
                    Style = $"font-size: 20px; line-height: 1.2; color: {fgHex};",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Glass/GlassTabBar/IconsOnly.axaml</c>:
    /// 200px tall gradient scene (#FDE2C4 -> #C7E3F2) with coral (#E76F51) and teal (#2A9D8F) circles
    /// behind a compact icon-only GlassTabBar with count ("3") and dot ("") badges.
    /// </summary>
    private Node BuildIconsOnlyDemo()
    {
        int selected = _iconsSelected.Value;

        var stage = new Div
        {
            Class = "relative flex w-full items-end justify-center overflow-hidden",
            Style = "height: 200px; border-radius: 16px; background: linear-gradient(135deg, #FDE2C4 0%, #C7E3F2 100%); padding-bottom: 24px;",
            Children =
            [
                new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = "left: 170px; top: 90px; width: 140px; height: 140px; border-radius: 9999px; background: #E76F51;",
                },
                new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = "left: 330px; top: 110px; width: 110px; height: 110px; border-radius: 9999px; background: #2A9D8F;",
                },
                new Div
                {
                    Class = "relative z-10",
                    Children =
                    [
                        new GlassTabBar
                        {
                            Tabs = s_iconsOnlyTabs,
                            ShowLabels = false,
                            SelectedIndex = selected,
                            OnSelect = (i, _) => _iconsSelected.Value = i,
                        },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                stage,
                new UIText($"ShowLabels=false lowers the bar to compact 44px tabs while keeping accessible names and dot/count badges. Active: {s_iconsOnlyTabs[selected].Label}.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Demonstrates <see cref="GlassTabBar.NoBackdrop"/> (translucent fallback tint over crisp unblurred stripes)
    /// alongside <see cref="GlassTabBar.ReduceTransparency"/> (opaque solid surface fallback).
    /// </summary>
    private Node BuildFallbacksDemo()
    {
        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full flex-col items-center justify-center gap-5 overflow-hidden bg-surface-muted",
                    Style = "height: 230px; border-radius: 16px; padding: 20px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none absolute inset-x-0 flex flex-col justify-center",
                            Style = "top: 0; bottom: 0; gap: 14px;",
                            Children =
                            [
                                new Div { Style = "height: 18px; width: 100%; background: #4C7DD9;" },
                                new Div { Style = "height: 18px; width: 100%; background: #E3A63B;" },
                                new Div { Style = "height: 18px; width: 100%; background: #47A57A;" },
                                new Div { Style = "height: 18px; width: 100%; background: #C8506B;" },
                            ],
                        },
                        new Div
                        {
                            Class = "relative z-10 flex flex-col items-center gap-4",
                            Children =
                            [
                                new GlassTabBar
                                {
                                    Tabs = s_previewTabs,
                                    NoBackdrop = true,
                                    DefaultSelectedIndex = 1,
                                    Label = "No backdrop tab bar",
                                },
                                new GlassTabBar
                                {
                                    Tabs = s_iconsOnlyTabs,
                                    ShowLabels = false,
                                    ReduceTransparency = true,
                                    DefaultSelectedIndex = 2,
                                    Label = "Reduce transparency tab bar",
                                },
                            ],
                        },
                    ],
                },
                new UIText("Top: NoBackdrop uses the higher-opacity translucent fallback tint without blur. Bottom: ReduceTransparency renders opaque surfaces with crisp borders.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }
}
