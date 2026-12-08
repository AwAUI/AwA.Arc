using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class GooeyMenuDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-docks-tabs",
            "GooeyMenu",
            new SpecialDemoItem(
                "GooeyMenu",
                "Floating action button whose actions bud off like liquid droplets with analytical tangent-continuous metaball bridges, pinch off cleanly, and merge back in as one pull on close.",
                static () => new GooeyMenuShowcase()));
    }
}

/// <summary>
/// Official ArcGallery GooeyMenu showcase recreating <c>Demos/Navigation/GooeyMenu/Preview.axaml</c> 1:1
/// plus dedicated tabs for directions/label sides and custom colors/states.
/// </summary>
internal sealed partial class GooeyMenuShowcase : Component
{
    private static readonly IReadOnlyList<GooeyMenuItem> s_previewItems =
    [
        new GooeyMenuItem { Id = "note", Label = "New note", Glyph = ArcIcons.FilePlus, Shortcut = "N" },
        new GooeyMenuItem { Id = "upload", Label = "Upload file", Glyph = ArcIcons.Upload, Shortcut = "U" },
        new GooeyMenuItem { Id = "share", Label = "Share link", Glyph = ArcIcons.Share2, Shortcut = "S" },
        new GooeyMenuItem { Id = "delete", Label = "Delete draft", Glyph = ArcIcons.Trash2, Shortcut = "D", IsDanger = true },
    ];

    private static readonly IReadOnlyList<SegmentedOption> s_directionOptions =
    [
        new SegmentedOption("up", "Up"),
        new SegmentedOption("down", "Down"),
        new SegmentedOption("left", "Left"),
        new SegmentedOption("right", "Right"),
    ];

    private static readonly IReadOnlyList<GooeyMenuItem> s_compactItems =
    [
        new GooeyMenuItem { Id = "note", Label = "Note", Glyph = ArcIcons.FileText, Shortcut = "N" },
        new GooeyMenuItem { Id = "photo", Label = "Photo", Glyph = ArcIcons.Camera, Shortcut = "P" },
        new GooeyMenuItem { Id = "voice", Label = "Voice memo", Glyph = ArcIcons.Mic, Shortcut = "V" },
    ];

    private static readonly IReadOnlyList<GooeyMenuItem> s_statesItems =
    [
        new GooeyMenuItem { Id = "write", Label = "New note", Glyph = ArcIcons.PenLine, Shortcut = "N" },
        new GooeyMenuItem { Id = "locked", Label = "Export PDF (Pro)", Glyph = ArcIcons.Lock, Shortcut = "E", IsEnabled = false },
        new GooeyMenuItem { Id = "share", Label = "Share link", Glyph = ArcIcons.Share2, Shortcut = "S" },
        new GooeyMenuItem { Id = "trash", Label = "Delete draft", Glyph = ArcIcons.Trash2, Shortcut = "D", IsDanger = true },
    ];

    private readonly State<string> _demoTab = new("preview");
    private readonly State<string> _direction = new("up");
    private readonly State<bool> _previewOpen = new(false);
    private readonly State<string> _lastActionText = new("Open the menu or press N, U, S, D");
    private readonly State<SvgDocument> _lastGlyph = new(ArcIcons.Sparkles);
    private readonly State<string> _statesStatus = new("Disabled items stay inert and are skipped by keyboard.");

    protected override Node Build()
    {
        string activeTab = _demoTab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildDemoTab("preview", "Preview", activeTab == "preview"),
                BuildDemoTab("directions", "Directions & labels", activeTab == "directions"),
                BuildDemoTab("states", "States & colors", activeTab == "states"),
            ],
        };
        tabs.Attributes["data-slot"] = "gooey-menu-demo-tabs";

        Node stage = activeTab switch
        {
            "directions" => BuildDirectionsDemo(),
            "states" => BuildStatesDemo(),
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
        btn.Attributes["data-slot"] = $"gooey-menu-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of official ArcGallery <c>Demos/Navigation/GooeyMenu/Preview.axaml</c> and <c>Preview.axaml.cs</c>.
    /// </summary>
    private Node BuildPreviewDemo()
    {
        string dirKey = _direction.Value;
        bool isOpen = _previewOpen.Value;

        (GooeyMenuDirection dir, GooeyMenuLabelSide side, string anchorStyle) = dirKey switch
        {
            "down" => (GooeyMenuDirection.Down, GooeyMenuLabelSide.Start, "right: 36px; top: 24px;"),
            "left" => (GooeyMenuDirection.Left, GooeyMenuLabelSide.Start, "right: 36px; top: 153px;"),
            "right" => (GooeyMenuDirection.Right, GooeyMenuLabelSide.Start, "left: 36px; top: 153px;"),
            _ => (GooeyMenuDirection.Up, GooeyMenuLabelSide.Start, "right: 36px; bottom: 24px;"),
        };

        var glyphIcon = new AwAUI.UI.Svg(_lastGlyph.Value)
        {
            Class = "size-3.5 shrink-0 text-accent pointer-events-none",
        };
        glyphIcon.Attributes["aria-hidden"] = "true";

        var statusBadge = new Div
        {
            Class = "absolute left-4 top-4 inline-flex items-center gap-2 rounded-pill border border-border-subtle bg-surface px-3 py-2",
            Children =
            [
                glyphIcon,
                new UIText(_lastActionText.Value)
                {
                    Class = "text-xs font-medium text-secondary",
                },
            ],
        };
        statusBadge.Attributes["data-slot"] = "gooey-menu-demo-status";

        var menuAnchor = new Div
        {
            Class = "absolute",
            Style = anchorStyle,
            Children =
            [
                new GooeyMenu
                {
                    Label = "Quick actions",
                    Direction = dir,
                    LabelSide = side,
                    Size = 54f,
                    Gap = 14f,
                    IsOpen = isOpen,
                    Items = s_previewItems,
                    OnOpenChange = next => _previewOpen.Value = next,
                    OnItemInvoked = (item, _) =>
                    {
                        if (item.Glyph is not null)
                        {
                            _lastGlyph.Value = item.Glyph;
                        }
                        string shortcut = string.IsNullOrWhiteSpace(item.Shortcut) ? "" : $" ({item.Shortcut})";
                        _lastActionText.Value = $"Invoked: {item.Label}{shortcut}";
                    },
                },
            ],
        };

        var card = new Div
        {
            Class = "relative w-full rounded-surface border border-border bg-surface-muted",
            Style = "height: 360px; max-width: 600px; overflow: visible;",
            Children = [statusBadge, menuAnchor],
        };

        var controls = new Div
        {
            Class = "flex flex-wrap items-center gap-3",
            Style = "max-width: 600px;",
            Children =
            [
                new ArcSegmentedControl
                {
                    Options = s_directionOptions,
                    Value = dirKey,
                    ValueChanged = v => _direction.Value = v,
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _previewOpen.Value = !_previewOpen.Peek(),
                    Children = [new UIText(isOpen ? "Close menu" : "Open menu")],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3.5",
            Children = [card, controls],
        };
    }

    private static Node BuildDirectionsDemo()
    {
        return new Div
        {
            Class = "grid w-full grid-cols-2 gap-4",
            Style = "max-width: 640px;",
            Children =
            [
                BuildDirectionCard("Up · LabelSide.Start", "right: 28px; bottom: 20px;", GooeyMenuDirection.Up, GooeyMenuLabelSide.Start),
                BuildDirectionCard("Down · LabelSide.End", "left: 28px; top: 20px;", GooeyMenuDirection.Down, GooeyMenuLabelSide.End),
            ],
        };
    }

    private static Node BuildDirectionCard(string title, string anchorStyle, GooeyMenuDirection dir, GooeyMenuLabelSide side)
    {
        return new Div
        {
            Class = "relative rounded-panel border border-border-subtle bg-surface-muted p-4",
            Style = "height: 290px; overflow: visible;",
            Children =
            [
                new UIText(title) { Class = "text-xs font-medium text-muted" },
                new Div
                {
                    Class = "absolute",
                    Style = anchorStyle,
                    Children =
                    [
                        new GooeyMenu
                        {
                            Label = title,
                            Direction = dir,
                            LabelSide = side,
                            Size = 52f,
                            Gap = 14f,
                            DefaultOpen = true,
                            CloseOnOutsideClick = false,
                            Items = s_compactItems,
                        },
                    ],
                },
            ],
        };
    }

    private Node BuildStatesDemo()
    {
        var accentPalette = ArcPalette.Resolve(ArcAccentPreset.Blue, ArcThemeManager.Tokens.IsDark);
        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Style = "max-width: 600px;",
            Children =
            [
                new Div
                {
                    Class = "relative rounded-panel border border-border-subtle bg-surface-muted p-4",
                    Style = "height: 320px; overflow: visible;",
                    Children =
                    [
                        new UIText(_statesStatus.Value) { Class = "text-xs text-secondary" },
                        new Div
                        {
                            Class = "absolute",
                            Style = "right: 32px; bottom: 22px;",
                            Children =
                            [
                                new GooeyMenu
                                {
                                    Label = "Custom liquid menu",
                                    Direction = GooeyMenuDirection.Up,
                                    LabelSide = GooeyMenuLabelSide.Start,
                                    Size = 54f,
                                    Gap = 14f,
                                    DefaultOpen = true,
                                    CloseOnInvoke = false,
                                    CloseOnOutsideClick = false,
                                    LiquidColor = accentPalette.Accent,
                                    LiquidForeground = accentPalette.AccentForeground,
                                    Items = s_statesItems,
                                    OnItemInvoked = (item, _) => _statesStatus.Value = $"Invoked (stays open): {item.Label}",
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}
