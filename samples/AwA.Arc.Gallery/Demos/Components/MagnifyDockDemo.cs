using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class MagnifyDockDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-docks-tabs",
            "MagnifyDock",
            new SpecialDemoItem(
                "MagnifyDock",
                "macOS-inspired cosine-bell proximity-magnified icon dock with frosted glass shelf, 3-hop launch bounce, floating tooltip pill, running dots, dividers, and keyboard focus navigation.",
                static () => new MagnifyDockShowcase()));
    }
}

/// <summary>
/// Official ArcGallery MagnifyDock showcase faithfully recreating <c>Preview.axaml</c> and
/// <c>Launch.axaml</c> plus a grouped divider &amp; frosted glass stage.
/// </summary>
internal sealed partial class MagnifyDockShowcase : Component
{
    private readonly State<string> _tab = new("preview");
    private readonly State<string> _launchReadout = new("Nothing open yet");
    private readonly State<int> _launchVersion = new(0);
    private readonly State<bool> _frosted = new(true);

    private readonly MagnifyDockItem[] _launchItems =
    [
        new() { Id = "search", Label = "Search", Glyph = ArcIcons.Search },
        new() { Id = "inbox", Label = "Inbox", Glyph = ArcIcons.Inbox },
        new() { Id = "charts", Label = "Charts", Glyph = ArcIcons.ChartBar },
        new() { Id = "database", Label = "Database", Glyph = ArcIcons.Database },
        new() { Id = "archive", Label = "Archive", Glyph = ArcIcons.Archive },
    ];

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("launch", "Launch & running", activeTab == "launch"),
                BuildTab("dividers", "Dividers & glass", activeTab == "dividers"),
            ],
        };
        tabs.Attributes["data-slot"] = "magnify-dock-demo-tabs";

        Node stage = activeTab switch
        {
            "launch" => BuildLaunchDemo(),
            "dividers" => BuildDividersDemo(),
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
        btn.Attributes["data-slot"] = $"magnify-dock-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Navigation/MagnifyDock/Preview.axaml</c>:
    /// 8 vibrant app icons (Files [running], Mail, Calendar, Notes, Music, Photos, Terminal [running], Settings),
    /// default ItemSize=48, Gap=8, Magnification=1.8, Reach=150.
    /// </summary>
    private Node BuildPreviewDemo()
    {
        var tokens = ArcThemeManager.Tokens;
        var items = new MagnifyDockItem[]
        {
            new() { Id = "files", Label = "Files", Glyph = ArcIcons.Folder, IsRunning = true, AccentColor = tokens.Series1 },
            new() { Id = "mail", Label = "Mail", Glyph = ArcIcons.Mail, AccentColor = tokens.Series2 },
            new() { Id = "calendar", Label = "Calendar", Glyph = ArcIcons.Calendar, AccentColor = tokens.Series3 },
            new() { Id = "notes", Label = "Notes", Glyph = ArcIcons.PenLine, AccentColor = tokens.Series4 },
            new() { Id = "music", Label = "Music", Glyph = ArcIcons.Music, AccentColor = tokens.Accent },
            new() { Id = "photos", Label = "Photos", Glyph = ArcIcons.Image, AccentColor = tokens.Series1 },
            new() { Id = "terminal", Label = "Terminal", Glyph = ArcIcons.Terminal, IsRunning = true, AccentColor = tokens.Series2 },
            new() { Id = "settings", Label = "Settings", Glyph = ArcIcons.Settings, AccentColor = tokens.Series3 },
        };

        string stageBg = tokens.IsDark
            ? "linear-gradient(180deg, #101522 0%, #172033 58%, #1B2538 100%)"
            : "linear-gradient(180deg, #EEF2FA 0%, #E7EDF8 55%, #F4F1FA 100%)";

        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full items-end justify-center overflow-hidden border border-border-subtle px-4 pb-6 pt-8",
                    Style = $"min-height: 220px; border-radius: 14px; background: {stageBg};",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = tokens.IsDark
                                ? "left: 8%; bottom: -40px; width: 220px; height: 220px; border-radius: 9999px; background: rgba(74, 134, 247, 0.24);"
                                : "left: 8%; bottom: -40px; width: 220px; height: 220px; border-radius: 9999px; background: rgba(74, 134, 247, 0.22);",
                        },
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = tokens.IsDark
                                ? "right: 10%; bottom: -50px; width: 240px; height: 240px; border-radius: 9999px; background: rgba(232, 121, 160, 0.20);"
                                : "right: 10%; bottom: -50px; width: 240px; height: 240px; border-radius: 9999px; background: rgba(242, 140, 107, 0.24);",
                        },
                        new Div
                        {
                            Class = "relative z-10 flex items-end justify-center",
                            Children =
                            [
                                new MagnifyDock
                                {
                                    Label = "Apps",
                                    Items = items,
                                },
                            ],
                        },
                    ],
                },
                new UIText("Sweep the pointer along the dock; click an icon to launch it. Tab in and use the arrow keys, Home/End, then Enter or Space.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Navigation/MagnifyDock/Launch.axaml</c>:
    /// smaller muted tool icons (ItemSize=40, Magnification=1.5, Reach=190), live launch readout,
    /// and a Ghost "Quit all" button clearing running dots.
    /// </summary>
    private Node BuildLaunchDemo()
    {
        _ = _launchVersion.Value;
        string readout = _launchReadout.Value;

        var dock = new MagnifyDock
        {
            Label = "Tools",
            ItemSize = 40f,
            Magnification = 1.5,
            Reach = 190.0,
            MarksLaunched = true,
            Items = _launchItems,
            OnItemLaunched = (item, _) =>
            {
                _launchReadout.Value = $"Opened {item.Label}";
                _launchVersion.Update(v => v + 1);
            },
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex w-full flex-col items-center justify-center gap-4 border border-border-subtle bg-surface px-4 py-6",
                    Style = "min-height: 220px; border-radius: 14px;",
                    Children =
                    [
                        dock,
                        new Div
                        {
                            Class = "flex items-center justify-center gap-3",
                            Children =
                            [
                                new UIText(readout)
                                {
                                    Class = "text-xs text-secondary",
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ =>
                                    {
                                        for (int i = 0; i < _launchItems.Length; i++)
                                        {
                                            _launchItems[i].IsRunning = false;
                                        }
                                        _launchReadout.Value = "Nothing open";
                                        _launchVersion.Update(v => v + 1);
                                    },
                                    Children = [new UIText("Quit all")],
                                },
                            ],
                        },
                    ],
                },
                new UIText("Smaller icons (40px), gentler 1.5× lens, and wider 190px reach. Click any icon to bounce and mark it running; Quit all clears every indicator dot.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Showcases divider separators between app groups over a vibrant wallpaper backdrop with
    /// real frosted glass <c>DrawBackdrop</c> blur + 1px specular rim.
    /// </summary>
    private Node BuildDividersDemo()
    {
        var tokens = ArcThemeManager.Tokens;
        bool frosted = _frosted.Value;

        var groupedItems = new MagnifyDockItem[]
        {
            new() { Id = "files", Label = "Files", Glyph = ArcIcons.Folder, IsRunning = true, AccentColor = tokens.Series1 },
            new() { Id = "browser", Label = "Browser", Glyph = ArcIcons.Globe, IsRunning = true, AccentColor = tokens.Series2 },
            new() { Id = "messages", Label = "Messages", Glyph = ArcIcons.MessageCircle, AccentColor = tokens.Success },
            new() { Id = "music", Label = "Music", Glyph = ArcIcons.Music, AccentColor = tokens.Series4 },
            MagnifyDockItem.Separator("sep-utils"),
            new() { Id = "terminal", Label = "Terminal", Glyph = ArcIcons.Terminal, IsRunning = true, AccentColor = tokens.Accent },
            new() { Id = "settings", Label = "Settings", Glyph = ArcIcons.Settings, AccentColor = tokens.Series3 },
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full items-end justify-center overflow-hidden px-4 pb-6 pt-8",
                    Style = "min-height: 220px; border-radius: 14px; background: linear-gradient(135deg, #1E2A4A 0%, #3B2F5C 52%, #0F3B45 100%);",
                    Children =
                    [
                        new Div { Class = "pointer-events-none absolute", Style = "left: 70px; bottom: -20px; width: 200px; height: 200px; border-radius: 9999px; background: #F28C6B;" },
                        new Div { Class = "pointer-events-none absolute", Style = "right: 90px; bottom: -30px; width: 220px; height: 220px; border-radius: 9999px; background: #5DC8C0;" },
                        new Div { Class = "pointer-events-none absolute", Style = "left: 44%; top: -40px; width: 150px; height: 150px; border-radius: 9999px; background: #F5D46A;" },
                        new Div
                        {
                            Class = "relative z-10 flex items-end justify-center",
                            Children =
                            [
                                new MagnifyDock
                                {
                                    Label = "Grouped apps",
                                    Items = groupedItems,
                                    NoBackdrop = !frosted,
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-between gap-3",
                    Children =
                    [
                        new UIText("Divider separators stay fixed-width while icons on both sides smoothly push aside around them.")
                        {
                            Class = "text-xs text-muted",
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => _frosted.Value = !_frosted.Peek(),
                            Children = [new UIText(frosted ? "Backdrop: Frosted" : "Backdrop: Translucent")],
                        },
                    ],
                },
            ],
        };
    }
}
