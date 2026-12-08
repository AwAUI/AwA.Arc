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

internal static class GlassSegmentedDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-glass",
            "GlassSegmented",
            new SpecialDemoItem(
                "GlassSegmented",
                "Frosted-glass segmented switcher with compositor backdrop blur, dual-spring stretching liquid lens, press swell, drag scrubbing, icons, and accessibility modes.",
                static () => new GlassSegmentedShowcase()));
    }
}

/// <summary>
/// Official ArcGallery GlassSegmented showcase recreating Preview, Icons, Bound, and optical mode demos.
/// </summary>
internal sealed partial class GlassSegmentedShowcase : Component
{
    private static readonly IReadOnlyList<GlassSegment> s_previewSegments =
    [
        new GlassSegment { Value = "day", Label = "Day" },
        new GlassSegment { Value = "week", Label = "Week" },
        new GlassSegment { Value = "month", Label = "Month" },
        new GlassSegment { Value = "year", Label = "Year" },
    ];

    private static readonly IReadOnlyList<GlassSegment> s_iconSegments =
    [
        new GlassSegment { Value = "light", Label = "Light", Icon = ArcIcons.Sun },
        new GlassSegment { Value = "dark", Label = "Dark", Icon = ArcIcons.Moon },
        new GlassSegment { Value = "auto", Label = "Auto", Icon = ArcIcons.SunMoon, IsEnabled = false },
        new GlassSegment { Value = "screen", Label = "Screen", Icon = ArcIcons.Monitor },
    ];

    private static readonly IReadOnlyList<string> s_speedItems = ["0.5×", "1×", "1.5×", "2×"];

    private static readonly IReadOnlyList<GlassSegment> s_modeSegments =
    [
        new GlassSegment { Value = "grid", Label = "Grid" },
        new GlassSegment { Value = "list", Label = "List" },
        new GlassSegment { Value = "board", Label = "Board" },
    ];

    private readonly State<string> _tab = new("preview");
    private readonly State<int> _speedIndex = new(1);

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("icons", "Icons", activeTab == "icons"),
                BuildTab("bound", "Bound", activeTab == "bound"),
                BuildTab("modes", "Modes", activeTab == "modes"),
            ],
        };
        tabs.Attributes["data-slot"] = "glass-segmented-demo-tabs";

        Node stage = activeTab switch
        {
            "icons" => BuildIconsDemo(),
            "bound" => BuildBoundDemo(),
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
        btn.Attributes["data-slot"] = $"glass-segmented-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Glass/GlassSegmented/Preview.axaml</c>:
    /// Deep teal gradient (#203A43 -> #2C5364) with amber, coral, and mint circles behind Day/Week/Month/Year.
    /// </summary>
    private static Node BuildPreviewDemo()
    {
        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full items-center justify-center overflow-hidden",
                    Style = "height: 240px; border-radius: 14px; background: linear-gradient(90deg, #203A43 0%, #2C5364 100%);",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 70px; top: 70px; width: 150px; height: 150px; border-radius: 9999px; background: #FFB547;",
                        },
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 280px; top: 20px; width: 120px; height: 120px; border-radius: 9999px; background: #FF6F61;",
                        },
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 430px; top: 110px; width: 170px; height: 170px; border-radius: 9999px; background: #7FD1AE;",
                        },
                        new Div
                        {
                            Class = "relative z-10 flex items-center justify-center",
                            Children =
                            [
                                new GlassSegmented
                                {
                                    Label = "Time range",
                                    DefaultSelectedIndex = 1,
                                    Segments = s_previewSegments,
                                },
                            ],
                        },
                    ],
                },
                new UIText("Click a segment, or press the selected one and drag the lens across. Arrow keys, Home, and End move the selection too.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Glass/GlassSegmented/Icons.axaml</c>:
    /// Warm sand backdrop (#EDE6DA) with terracotta &amp; slate rounded blocks behind Light/Dark/Auto(disabled)/Screen.
    /// </summary>
    private static Node BuildIconsDemo()
    {
        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full items-center justify-center overflow-hidden",
                    Style = "height: 180px; border-radius: 14px; background: #EDE6DA;",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 40px; top: 30px; width: 200px; height: 120px; border-radius: 20px; background: #D97B57;",
                        },
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 300px; top: 60px; width: 260px; height: 90px; border-radius: 20px; background: #5B7FA6;",
                        },
                        new Div
                        {
                            Class = "relative z-10 flex items-center justify-center",
                            Children =
                            [
                                new GlassSegmented
                                {
                                    Label = "Appearance mode",
                                    Segments = s_iconSegments,
                                },
                            ],
                        },
                    ],
                },
                new UIText("Segments with icons; Auto is disabled, so keyboard arrows and drag release skip it.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Glass/GlassSegmented/Bound.axaml</c>:
    /// Periwinkle-to-silver gradient (#C9D6FF -> #E2E2E2) with violet &amp; rose orbs behind 0.5× / 1× / 1.5× / 2×.
    /// </summary>
    private Node BuildBoundDemo()
    {
        int speedIdx = _speedIndex.Value;
        string speedLabel = s_speedItems[Math.Clamp(speedIdx, 0, s_speedItems.Count - 1)];

        return new Div
        {
            Class = "flex w-full flex-col",
            Style = "gap: 14px;",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full items-center justify-center overflow-hidden",
                    Style = "height: 150px; border-radius: 14px; background: linear-gradient(135deg, #C9D6FF 0%, #E2E2E2 100%);",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 140px; top: 10px; width: 130px; height: 130px; border-radius: 9999px; background: #7A6FF0;",
                        },
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 360px; top: 40px; width: 110px; height: 110px; border-radius: 9999px; background: #F07AA8;",
                        },
                        new Div
                        {
                            Class = "relative z-10 flex items-center justify-center",
                            Children =
                            [
                                new GlassSegmented
                                {
                                    Label = "Playback speed",
                                    Items = s_speedItems,
                                    SelectedIndex = speedIdx,
                                    OnSelect = (idx, _) => _speedIndex.Value = idx,
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex justify-center",
                    Children =
                    [
                        new UIText($"Playback speed: {speedLabel}")
                        {
                            Class = "text-sm text-foreground",
                            Style = "opacity: 0.7;",
                        },
                    ],
                },
            ],
        };
    }

    /// <summary>
    /// Side-by-side optical comparison of Frosted (compositor blur), NoBackdrop (sharp fallback tint),
    /// and ReduceTransparency (opaque surface &amp; border).
    /// </summary>
    private static Node BuildModesDemo()
    {
        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full flex-col items-center justify-center overflow-hidden bg-surface-muted",
                    Style = "height: 240px; border-radius: 14px; gap: 16px;",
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
                            Class = "relative z-10 flex flex-wrap items-center justify-center",
                            Style = "gap: 16px;",
                            Children =
                            [
                                BuildModeColumn("Frosted", new GlassSegmented { DefaultSelectedIndex = 0, Segments = s_modeSegments }),
                                BuildModeColumn("NoBackdrop", new GlassSegmented { DefaultSelectedIndex = 1, NoBackdrop = true, Segments = s_modeSegments }),
                                BuildModeColumn("ReduceTransparency", new GlassSegmented { DefaultSelectedIndex = 2, ReduceTransparency = true, Segments = s_modeSegments }),
                            ],
                        },
                    ],
                },
                new UIText("Compare compositor backdrop blur (Frosted), higher-opacity sharp tint (NoBackdrop), and opaque accessible surface (ReduceTransparency).")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    private static Node BuildModeColumn(string caption, Node control)
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-2",
            Children =
            [
                control,
                new Div
                {
                    Class = "inline-flex items-center rounded-full border border-border-subtle bg-surface px-2.5 py-0.5",
                    Children = [new UIText(caption) { Class = "text-[11px] font-medium text-foreground" }],
                },
            ],
        };
    }
}
