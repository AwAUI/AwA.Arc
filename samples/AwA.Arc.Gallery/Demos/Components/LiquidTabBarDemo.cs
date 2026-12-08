using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class LiquidTabBarDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-docks-tabs",
            "LiquidTabBar",
            new SpecialDemoItem(
                "LiquidTabBar",
                "Glyph tab bar with a foreground liquid pill lens that travels between tabs on a spring, adapts to each tab's width, inverts covered glyphs/labels/badges, leans toward hover, and supports drag-scrubbing and flicks.",
                static () => new LiquidTabBarShowcase()));
    }
}

/// <summary>
/// Official ArcGallery LiquidTabBar showcase recreating Preview, Labels, Badges, and ActiveGlyph demos.
/// </summary>
internal sealed partial class LiquidTabBarShowcase : Component
{
    private static readonly IReadOnlyList<LiquidTabBarItem> s_previewItems =
    [
        new LiquidTabBarItem { Id = "feed", Value = "feed", Label = "Feed", Glyph = ArcIcons.House },
        new LiquidTabBarItem { Id = "likes", Value = "likes", Label = "Likes", Glyph = ArcIcons.Heart },
        new LiquidTabBarItem { Id = "alerts", Value = "alerts", Label = "Alerts", Glyph = ArcIcons.Bell, BadgeCount = 3, BadgeLabel = "3 new" },
        new LiquidTabBarItem { Id = "account", Value = "account", Label = "Account", Glyph = ArcIcons.User },
    ];

    private static readonly IReadOnlyList<SegmentedOption> s_labelModeOptions =
    [
        new SegmentedOption("Active", "Selected label"),
        new SegmentedOption("Always", "Every label"),
        new SegmentedOption("None", "Glyphs only"),
    ];

    private static readonly IReadOnlyList<LiquidTabBarItem> s_libraryItems =
    [
        new LiquidTabBarItem { Id = "listen", Value = "listen", Label = "Listen", Glyph = ArcIcons.Music },
        new LiquidTabBarItem { Id = "search", Value = "search", Label = "Search", Glyph = ArcIcons.Search },
        new LiquidTabBarItem { Id = "starred", Value = "starred", Label = "Starred", Glyph = ArcIcons.Star },
    ];

    private static readonly IReadOnlyList<LiquidTabBarItem> s_activeGlyphItems =
    [
        new LiquidTabBarItem { Id = "projects", Value = "projects", Label = "Projects", Glyph = ArcIcons.Folder, ActiveGlyph = ArcIcons.FolderOpen },
        new LiquidTabBarItem { Id = "schedule", Value = "schedule", Label = "Schedule", Glyph = ArcIcons.Calendar, ActiveGlyph = ArcIcons.CalendarCheck },
        new LiquidTabBarItem { Id = "vault", Value = "vault", Label = "Vault", Glyph = ArcIcons.Lock, ActiveGlyph = ArcIcons.LockOpen },
    ];

    private readonly State<string> _demoTab = new("preview");
    private readonly State<string> _previewSection = new("feed");
    private readonly State<string> _previewLabelMode = new("Active");
    private readonly State<int> _mailBadge = new(8);
    private readonly State<int> _tasksBadge = new(1);

    protected override Node Build()
    {
        string activeTab = _demoTab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildDemoTab("preview", "Preview", activeTab == "preview"),
                BuildDemoTab("labels", "Labels", activeTab == "labels"),
                BuildDemoTab("badges", "Badges", activeTab == "badges"),
                BuildDemoTab("active-glyph", "Active glyph", activeTab == "active-glyph"),
            ],
        };
        tabs.Attributes["data-slot"] = "liquid-tab-bar-demo-tabs";

        Node stage = activeTab switch
        {
            "labels" => BuildLabelsDemo(),
            "badges" => BuildBadgesDemo(),
            "active-glyph" => BuildActiveGlyphDemo(),
            _ => BuildPreviewDemo(),
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-4",
            Children = [tabs, stage],
        };
    }

    private Node BuildDemoTab(string id, string label, bool active)
    {
        var btn = new UIButton
        {
            Class = active
                ? "inline-flex h-7 items-center rounded-full bg-foreground px-3 text-xs font-medium text-background transition-colors cursor-pointer outline-none"
                : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => _demoTab.Value = id,
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = $"liquid-tab-bar-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Navigation/LiquidTabBar/Preview.axaml</c>.
    /// </summary>
    private Node BuildPreviewDemo()
    {
        string section = _previewSection.Value;
        string modeStr = _previewLabelMode.Value;
        var labelsMode = modeStr switch
        {
            "Always" => LiquidTabBarLabels.Always,
            "None" => LiquidTabBarLabels.None,
            _ => LiquidTabBarLabels.Active,
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center rounded-panel border border-border-subtle bg-surface p-8",
            Style = "min-height: 240px; gap: 40px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center",
                    Style = "gap: 16px;",
                    Children =
                    [
                        new LiquidTabBar
                        {
                            Items = s_previewItems,
                            SelectedValue = section,
                            Labels = labelsMode,
                            AriaLabel = "App sections",
                            OnSelectedValueChange = v => _previewSection.Value = v,
                        },
                        new UIText(PanelText(section))
                        {
                            Class = "text-sm text-muted text-center",
                        },
                    ],
                },
                new ArcSegmentedControl
                {
                    Options = s_labelModeOptions,
                    Value = modeStr,
                    ValueChanged = v => _previewLabelMode.Value = v,
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Navigation/LiquidTabBar/Labels.axaml</c>.
    /// </summary>
    private static Node BuildLabelsDemo()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center rounded-panel border border-border-subtle bg-surface p-8",
            Style = "min-height: 240px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 16px;",
                    Children =
                    [
                        BuildLabelsRow("Active", LiquidTabBarLabels.Active),
                        BuildLabelsRow("Always", LiquidTabBarLabels.Always),
                        BuildLabelsRow("None", LiquidTabBarLabels.None),
                    ],
                },
            ],
        };
    }

    private static Node BuildLabelsRow(string title, LiquidTabBarLabels mode)
    {
        return new Div
        {
            Class = "flex items-center",
            Style = "gap: 20px;",
            Children =
            [
                new UIText(title)
                {
                    Class = "text-sm text-secondary shrink-0",
                    Style = "width: 56px;",
                },
                new LiquidTabBar
                {
                    Items = s_libraryItems,
                    Labels = mode,
                    TrackAnchor = 0.0,
                    AriaLabel = "Library",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Navigation/LiquidTabBar/Badges.axaml</c>.
    /// </summary>
    private Node BuildBadgesDemo()
    {
        int mailCount = _mailBadge.Value;
        int tasksCount = _tasksBadge.Value;

        var items = new LiquidTabBarItem[]
        {
            new() { Id = "board", Value = "board", Label = "Board", Glyph = ArcIcons.LayoutGrid },
            new() { Id = "mail", Value = "mail", Label = "Mail", Glyph = ArcIcons.Mail, BadgeCount = mailCount, BadgeLabel = mailCount == 1 ? "1 unread" : $"{mailCount} unread" },
            new() { Id = "tasks", Value = "tasks", Label = "Tasks", Glyph = ArcIcons.ListTodo, BadgeCount = tasksCount, BadgeLabel = tasksCount == 1 ? "1 due today" : $"{tasksCount} due today" },
            new() { Id = "team", Value = "team", Label = "Team", Glyph = ArcIcons.Users },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center rounded-panel border border-border-subtle bg-surface p-8",
            Style = "min-height: 220px; gap: 20px;",
            Children =
            [
                new LiquidTabBar
                {
                    Items = items,
                    AriaLabel = "Workspace",
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center",
                    Style = "gap: 8px;",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _mailBadge.Value = _mailBadge.Peek() + 3,
                            Children = [new UIText("Receive mail")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _mailBadge.Value = 0,
                            Children = [new UIText("Mark all read")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _tasksBadge.Value = _tasksBadge.Peek() + 1,
                            Children = [new UIText("Assign a task")],
                        },
                    ],
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Navigation/LiquidTabBar/ActiveGlyph.axaml</c>.
    /// </summary>
    private static Node BuildActiveGlyphDemo()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center rounded-panel border border-border-subtle bg-surface p-8",
            Style = "min-height: 200px; gap: 12px;",
            Children =
            [
                new LiquidTabBar
                {
                    Items = s_activeGlyphItems,
                    AriaLabel = "Storage",
                },
                new UIText("Inside the lens each tab switches to its ActiveGlyph: closed folder opens, calendar checks, lock unlocks.")
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }

    private static string PanelText(string section) => section switch
    {
        "likes" => "14 posts you liked",
        "alerts" => "3 alerts since yesterday",
        "account" => "Signed in on this device",
        _ => "New from people you follow",
    };
}
