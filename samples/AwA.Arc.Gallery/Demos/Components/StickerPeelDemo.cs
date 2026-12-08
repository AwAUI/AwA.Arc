using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class StickerPeelDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-playful",
            "StickerPeel",
            new SpecialDemoItem(
                "StickerPeel",
                "Die-cut vinyl stickers on a surface: hover lifts the nearest corner, dragging folds back along a real ±35° fold with glossy sheen and paper backing, pulling past the threshold peels off to carry with 3% lift and rubber-band edges, and releasing sticks down with critically damped springs.",
                static () => new StickerPeelShowcase()));
    }
}

/// <summary>
/// Faithful 1:1 recreation of all official ArcGallery <c>Demos/Playful/StickerPeel/</c> tabs:
/// Preview (Laptop lid), Badges (Badge shelf), and Saved layout (Notebook cover).
/// </summary>
internal sealed partial class StickerPeelShowcase : Component
{
    private static readonly SvgDocument s_boltSvg = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"40\" height=\"40\" viewBox=\"0 0 24 24\" fill=\"#FFFFFF\">" +
        "<path d=\"M13 2 3 14h8l-1 8 10-12h-8z\"/></svg>");

    private static readonly SvgDocument s_starSvg = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"38\" height=\"38\" viewBox=\"0 0 24 24\" fill=\"#3a2a00\">" +
        "<path d=\"M12 2l3.1 6.3 6.9 1-5 4.9 1.2 6.8L12 17.8 5.8 21l1.2-6.8-5-4.9 6.9-1z\"/></svg>");

    private static readonly SvgDocument s_moonSvg = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"38\" height=\"38\" viewBox=\"0 0 24 24\" fill=\"#f2e9e4\">" +
        "<path d=\"M21 12.8A9 9 0 1 1 11.2 3a7 7 0 0 0 9.8 9.8z\"/></svg>");

    private readonly State<string> _tab = new("preview");
    private readonly State<string> _savedReadout = new("Move a sticker to save the layout.");
    private readonly State<IReadOnlyDictionary<string, StickerPlacement>?> _restoredPositions = new((IReadOnlyDictionary<string, StickerPlacement>?)null);

    private StickerPeel? _previewBoard;
    private StickerPeel? _savedBoard;
    private IReadOnlyDictionary<string, StickerPlacement>? _savedSnapshot;

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("badges", "Badges", activeTab == "badges"),
                BuildTab("saved", "Saved layout", activeTab == "saved"),
            ],
        };
        tabs.Attributes["data-slot"] = "sticker-peel-demo-tabs";

        Node stage = activeTab switch
        {
            "badges" => BuildBadgesDemo(),
            "saved" => BuildSavedDemo(),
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
        btn.Attributes["data-slot"] = $"sticker-peel-demo-tab-{id}";
        return btn;
    }

    /// <summary>Official <c>Preview.axaml</c>: Laptop lid (340px) with Ship it, hello, Lightning, and :) stickers + Reset.</summary>
    private Node BuildPreviewDemo()
    {
        IReadOnlyList<StickerPeelItem> stickers =
        [
            new StickerPeelItem
            {
                Id = "ship",
                Label = "Ship it sticker",
                Shape = StickerPeelShape.Pill,
                X = 0.30,
                Y = 0.35,
                Rotate = -6.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 112px; height: 40px; background: #ffd84d;",
                    Children =
                    [
                        new UIText("Ship it")
                        {
                            Class = "font-bold select-none",
                            Style = "font-size: 14px; color: #1f1f1f;",
                        },
                    ],
                },
            },
            new StickerPeelItem
            {
                Id = "hello",
                Label = "Hello sticker",
                Shape = StickerPeelShape.Circle,
                X = 0.68,
                Y = 0.55,
                Rotate = 8.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 96px; height: 96px; background: #3b82f6;",
                    Children =
                    [
                        new UIText("hello")
                        {
                            Class = "font-bold select-none",
                            Style = "font-size: 20px; color: #ffffff;",
                        },
                    ],
                },
            },
            new StickerPeelItem
            {
                Id = "bolt",
                Label = "Lightning sticker",
                Shape = StickerPeelShape.Rounded,
                X = 0.50,
                Y = 0.25,
                Rotate = 4.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 80px; height: 80px; background: #ef476f;",
                    Children =
                    [
                        new AwAUI.UI.Svg(s_boltSvg)
                        {
                            Class = "pointer-events-none",
                            Style = "width: 40px; height: 40px;",
                        },
                    ],
                },
            },
            new StickerPeelItem
            {
                Id = "smile",
                Label = "Smile sticker",
                Shape = StickerPeelShape.Circle,
                X = 0.15,
                Y = 0.70,
                Rotate = -12.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 72px; height: 72px; background: #06d6a0;",
                    Children =
                    [
                        new UIText(":)")
                        {
                            Class = "font-bold select-none",
                            Style = "font-size: 26px; color: #12372a;",
                        },
                    ],
                },
            },
        ];

        var board = new StickerPeel
        {
            Key = "preview-board",
            Height = 340f,
            Label = "Laptop lid",
            Stickers = stickers,
            OnReady = b => _previewBoard = b,
            Content = new Div
            {
                Class = "flex h-full w-full items-end justify-center",
                Style = "padding: 16px;",
                Children =
                [
                    new UIText("Pull a corner. Enter picks a sticker up, arrow keys move it.")
                    {
                        Class = "text-muted select-none",
                        Style = "font-size: 12px;",
                    },
                ],
            },
        };

        var resetBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            OnClick = _ => _previewBoard?.Reset(),
            Children = [new UIText("Reset")],
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Style = "max-width: 640px;",
            Children =
            [
                board,
                new Div
                {
                    Class = "flex items-center",
                    Children = [resetBtn],
                },
            ],
        };
    }

    /// <summary>Official <c>Badges.axaml</c>: Badge shelf (300px) with 2px shelf rule underneath earned badges.</summary>
    private Node BuildBadgesDemo()
    {
        IReadOnlyList<StickerPeelItem> badges =
        [
            new StickerPeelItem
            {
                Id = "first",
                Label = "First build badge",
                Shape = StickerPeelShape.Circle,
                X = 0.16,
                Y = 0.55,
                Rotate = -8.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 76px; height: 76px; background: #fb8500;",
                    Children =
                    [
                        new UIText("1st")
                        {
                            Class = "font-bold select-none",
                            Style = "font-size: 22px; color: #ffffff;",
                        },
                    ],
                },
            },
            new StickerPeelItem
            {
                Id = "streak",
                Label = "Seven day streak badge",
                Shape = StickerPeelShape.Pill,
                X = 0.42,
                Y = 0.40,
                Rotate = 5.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 124px; height: 36px; background: #8338ec;",
                    Children =
                    [
                        new UIText("7 day streak")
                        {
                            Class = "font-semibold select-none",
                            Style = "font-size: 13px; color: #ffffff;",
                        },
                    ],
                },
            },
            new StickerPeelItem
            {
                Id = "star",
                Label = "Star badge",
                Shape = StickerPeelShape.Rounded,
                X = 0.70,
                Y = 0.55,
                Rotate = -4.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 76px; height: 76px; background: #ffbe0b;",
                    Children =
                    [
                        new AwAUI.UI.Svg(s_starSvg)
                        {
                            Class = "pointer-events-none",
                            Style = "width: 38px; height: 38px;",
                        },
                    ],
                },
            },
            new StickerPeelItem
            {
                Id = "team",
                Label = "Team player badge",
                Shape = StickerPeelShape.Rounded,
                X = 0.88,
                Y = 0.35,
                Rotate = 9.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 84px; height: 56px; background: #00b4d8;",
                    Children =
                    [
                        new UIText("Team")
                        {
                            Class = "font-bold select-none",
                            Style = "font-size: 14px; color: #ffffff;",
                        },
                    ],
                },
            },
        ];

        return new Div
        {
            Class = "w-full",
            Style = "max-width: 640px;",
            Children =
            [
                new StickerPeel
                {
                    Key = "badges-board",
                    Height = 300f,
                    Label = "Badge shelf",
                    Stickers = badges,
                    Content = new Div
                    {
                        Class = "flex h-full w-full items-end",
                        Style = "padding: 0 24px 48px 24px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full bg-border-strong",
                                Style = "height: 2px;",
                            },
                        ],
                    },
                },
            ],
        };
    }

    /// <summary>Official <c>Saved.axaml</c>: Notebook cover (260px) with controlled Positions restore + Reset + live readout.</summary>
    private Node BuildSavedDemo()
    {
        IReadOnlyList<StickerPeelItem> notebookStickers =
        [
            new StickerPeelItem
            {
                Id = "moon",
                Label = "Moon sticker",
                Shape = StickerPeelShape.Circle,
                X = 0.25,
                Y = 0.50,
                Rotate = 0.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 84px; height: 84px; background: #22223b;",
                    Children =
                    [
                        new AwAUI.UI.Svg(s_moonSvg)
                        {
                            Class = "pointer-events-none",
                            Style = "width: 38px; height: 38px;",
                        },
                    ],
                },
            },
            new StickerPeelItem
            {
                Id = "note",
                Label = "Note sticker",
                Shape = StickerPeelShape.Rounded,
                X = 0.70,
                Y = 0.45,
                Rotate = 6.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 120px; height: 70px; background: #c9ada7;",
                    Children =
                    [
                        new UIText("notes")
                        {
                            Class = "font-semibold select-none",
                            Style = "font-size: 14px; color: #22223b;",
                        },
                    ],
                },
            },
        ];

        var board = new StickerPeel
        {
            Key = "saved-board",
            Height = 260f,
            Label = "Notebook cover",
            Stickers = notebookStickers,
            Positions = _restoredPositions.Value,
            OnReady = b => _savedBoard = b,
            PositionsChanged = e =>
            {
                _savedSnapshot = e.Positions;
                var placed = e.Positions[e.Id];
                _savedReadout.Value = string.Create(
                    CultureInfo.InvariantCulture,
                    $"Saved {e.Id}: x {placed.X:0.00}, y {placed.Y:0.00}");
            },
        };

        var restoreBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            OnClick = _ =>
            {
                if (_savedSnapshot is not null)
                {
                    // Pass a fresh copy so controlled Positions triggers glide even if restored twice after dragging
                    _restoredPositions.Value = new Dictionary<string, StickerPlacement>(_savedSnapshot, StringComparer.Ordinal);
                }
            },
            Children = [new UIText("Restore saved layout")],
        };

        var resetBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            OnClick = _ =>
            {
                _restoredPositions.Value = null;
                _savedBoard?.Reset();
            },
            Children = [new UIText("Reset")],
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Style = "max-width: 640px;",
            Children =
            [
                board,
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children = [restoreBtn, resetBtn],
                },
                new UIText(_savedReadout.Value)
                {
                    Class = "text-muted",
                    Style = "font-size: 12px;",
                },
            ],
        };
    }
}
