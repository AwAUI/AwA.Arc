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

internal static class GlassMenuDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-glass",
            "GlassMenu",
            new SpecialDemoItem(
                "GlassMenu",
                "Frosted-glass command menu with real backdrop blur, directional 1px specular rim, spring-gliding highlight pill, pointer glow, popup anchor, and keyboard typeahead.",
                static () => new GlassMenuShowcase()));
    }
}

/// <summary>
/// Official ArcGallery GlassMenu showcase recreating Preview, Popup, Data (ItemsSource), and Optical Modes tabs.
/// </summary>
internal sealed partial class GlassMenuShowcase : Component
{
    private static readonly IReadOnlyList<GlassMenuItem> s_previewItems =
    [
        new GlassMenuItem { Id = "new-note", Label = "New note", Icon = ArcIcons.SquarePen, Shortcut = "Ctrl+N" },
        new GlassMenuItem { Id = "duplicate", Label = "Duplicate", Icon = ArcIcons.Copy, Shortcut = "Ctrl+D" },
        new GlassMenuItem { Id = "share", Label = "Share", Icon = ArcIcons.Share },
        new GlassMenuItem { Id = "pin", Label = "Pin to top", Icon = ArcIcons.Pin, IsEnabled = false },
        GlassMenuItem.Separator(),
        new GlassMenuItem { Id = "trash", Label = "Move to trash", Icon = ArcIcons.Trash2, IsDestructive = true },
    ];

    private static readonly IReadOnlyList<GlassMenuItem> s_popupItems =
    [
        new GlassMenuItem { Id = "front", Label = "Bring to front", Icon = ArcIcons.Layers, Shortcut = "Ctrl+]" },
        new GlassMenuItem { Id = "back", Label = "Send to back", Icon = ArcIcons.Layers3, Shortcut = "Ctrl+[" },
        GlassMenuItem.Separator(),
        new GlassMenuItem { Id = "group", Label = "Group", Icon = ArcIcons.Box, Shortcut = "Ctrl+G" },
        new GlassMenuItem { Id = "lock", Label = "Lock", Icon = ArcIcons.Lock },
    ];

    private static readonly string[] s_sortItems =
    [
        "Name",
        "Date modified",
        "Size",
        "Kind",
    ];

    private static readonly IReadOnlyList<GlassMenuItem> s_sectionedItems =
    [
        GlassMenuItem.Header("Workspace"),
        new GlassMenuItem { Id = "new-note", Label = "New note", Icon = ArcIcons.SquarePen, Shortcut = "⌘N" },
        new GlassMenuItem { Id = "duplicate", Label = "Duplicate", Icon = ArcIcons.Copy, Shortcut = "⌘D" },
        GlassMenuItem.Separator(),
        GlassMenuItem.Header("Danger zone"),
        new GlassMenuItem { Id = "delete", Label = "Move to trash", Icon = ArcIcons.Trash2, Shortcut = "⌘⌫", IsDestructive = true },
    ];

    private readonly State<string> _tab = new("preview");
    private readonly State<string> _previewLog = new("Move the pointer over the rows, or Tab in and use the arrow keys.");
    private readonly State<string> _popupLog = new("Pick a command");
    private readonly State<string> _dataLog = new("Sort by…");

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("popup", "Popup", activeTab == "popup"),
                BuildTab("data", "Data", activeTab == "data"),
                BuildTab("modes", "Modes", activeTab == "modes"),
            ],
        };
        tabs.Attributes["data-slot"] = "glass-menu-demo-tabs";

        Node stage = activeTab switch
        {
            "popup" => BuildPopupDemo(),
            "data" => BuildDataDemo(),
            "modes" => BuildModesDemo(),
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
        btn.Attributes["data-slot"] = $"glass-menu-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Glass/GlassMenu/Preview.axaml</c>:
    /// #2B1E3F -> #1B4D5C diagonal gradient with coral (#EE9B6D), sky (#6DC3EE), and lime (#B9E36D)
    /// shapes behind a centered inline GlassMenu with icons, shortcuts, disabled row, separator, and destructive action.
    /// </summary>
    private Node BuildPreviewDemo()
    {
        string log = _previewLog.Value;

        var menu = new GlassMenu
        {
            Items = s_previewItems,
            OnItemInvoked = item => _previewLog.Value = $"Ran \"{item.Label}\"",
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full items-center justify-center overflow-hidden",
                    Style = "height: 340px; border-radius: 14px; background: linear-gradient(135deg, #2B1E3F 0%, #1B4D5C 100%);",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 150px; top: 30px; width: 200px; height: 200px; border-radius: 9999px; background: #EE9B6D;",
                        },
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 320px; top: 170px; width: 180px; height: 180px; border-radius: 9999px; background: #6DC3EE;",
                        },
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 40px; top: 220px; width: 160px; height: 90px; border-radius: 18px; background: #B9E36D;",
                        },
                        new Div
                        {
                            Class = "relative z-10 flex items-center justify-center",
                            Children = [menu],
                        },
                    ],
                },
                new UIText(log) { Class = "text-xs text-muted" },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Glass/GlassMenu/Popup.axaml</c>:
    /// warm peach-to-periwinkle (#F6D5B8 -> #B9C9E8) backdrop with rose (#C2577A) &amp; steel blue (#3F7CAC)
    /// circles behind an "Arrange" Secondary trigger that opens a floating GlassMenu popup.
    /// </summary>
    private Node BuildPopupDemo()
    {
        string log = _popupLog.Value;

        var popupMenu = new GlassMenu
        {
            IsInline = false,
            TriggerLabel = "Arrange",
            TriggerVariant = ButtonVariant.Secondary,
            Placement = GlassMenuPlacement.BottomCenter,
            Items = s_popupItems,
            OnItemInvoked = item => _popupLog.Value = $"Ran \"{item.Label}\"",
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full flex-col items-center overflow-hidden",
                    Style = "height: 340px; border-radius: 14px; background: linear-gradient(180deg, #F6D5B8 0%, #B9C9E8 100%);",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 210px; top: 70px; width: 190px; height: 190px; border-radius: 9999px; background: #C2577A;",
                        },
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 380px; top: 150px; width: 140px; height: 140px; border-radius: 9999px; background: #3F7CAC;",
                        },
                        new Div
                        {
                            Class = "relative z-10 flex flex-col items-center",
                            Style = "margin-top: 32px; gap: 12px;",
                            Children =
                            [
                                popupMenu,
                                new UIText(log)
                                {
                                    Class = "text-xs font-medium text-foreground",
                                    Style = "opacity: 0.78;",
                                },
                            ],
                        },
                    ],
                },
                new UIText("Click Arrange (or focus it and press Down, Enter, or Space). Escape or clicking outside closes the popup.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Glass/GlassMenu/Data.axaml</c>:
    /// ItemsSource string data items with letter typeahead and selection feedback.
    /// </summary>
    private Node BuildDataDemo()
    {
        string log = _dataLog.Value;

        var menu = new GlassMenu
        {
            ItemsSource = s_sortItems,
            OnItemInvoked = item => _dataLog.Value = $"Sorted by {item.Data ?? item.Label}",
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full flex-col items-center justify-center overflow-hidden bg-surface-muted",
                    Style = "height: 280px; border-radius: 14px; gap: 14px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 120px; top: 40px; width: 200px; height: 200px; border-radius: 9999px; background: rgba(109, 195, 238, 0.35);",
                        },
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "right: 120px; bottom: 20px; width: 180px; height: 180px; border-radius: 9999px; background: rgba(238, 155, 109, 0.35);",
                        },
                        new Div
                        {
                            Class = "relative z-10 flex flex-col items-center",
                            Style = "gap: 12px;",
                            Children =
                            [
                                menu,
                                new UIText(log)
                                {
                                    Class = "text-xs font-medium text-foreground",
                                    Style = "opacity: 0.75;",
                                },
                            ],
                        },
                    ],
                },
                new UIText("Rows built from ItemsSource; focus the menu and type a letter (N, D, S, K) to jump to a row.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Optical fallback modes showcase: Section headers + NoBackdrop translucent fallback vs ReduceTransparency solid surface.
    /// </summary>
    private Node BuildModesDemo()
    {
        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full flex-wrap items-center justify-center overflow-hidden bg-surface-muted p-6",
                    Style = "min-height: 290px; border-radius: 14px; gap: 28px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none absolute inset-x-0 flex flex-col justify-center",
                            Style = "top: 0; bottom: 0; gap: 16px;",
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
                            Class = "relative z-10 flex flex-col items-center gap-2",
                            Children =
                            [
                                new GlassMenu
                                {
                                    Items = s_sectionedItems,
                                    NoBackdrop = true,
                                    DefaultHighlightedIndex = 1,
                                },
                                new UIText("NoBackdrop (sharp fallback)") { Class = "rounded-full bg-surface/90 px-2.5 py-0.5 text-[11px] font-medium text-foreground" },
                            ],
                        },
                        new Div
                        {
                            Class = "relative z-10 flex flex-col items-center gap-2",
                            Children =
                            [
                                new GlassMenu
                                {
                                    Items = s_sectionedItems,
                                    ReduceTransparency = true,
                                    DefaultHighlightedIndex = 1,
                                },
                                new UIText("ReduceTransparency (solid)") { Class = "rounded-full bg-surface/90 px-2.5 py-0.5 text-[11px] font-medium text-foreground" },
                            ],
                        },
                    ],
                },
                new UIText("Compare translucent unblurred FallbackTint (NoBackdrop) against opaque ReduceTransparency with section headers and shortcut keycaps.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }
}
