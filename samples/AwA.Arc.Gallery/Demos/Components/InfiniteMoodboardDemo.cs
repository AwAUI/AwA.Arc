using System;
using System.Collections.Generic;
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

internal static class InfiniteMoodboardDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-galleries",
            "InfiniteMoodboard",
            new SpecialDemoItem(
                "InfiniteMoodboard",
                "Endless 2D toroidal moodboard with momentum coasting, depth parallax trailing, cursor-centered wheel zoom, and shared-element spring lightbox.",
                static () => new InfiniteMoodboardShowcase()));
    }
}

/// <summary>
/// Faithful 1:1 recreation of the official ArcGallery <c>Demos/Galleries/InfiniteMoodboard/Preview.axaml</c>
/// studio reference board with all 12 curated editorial studies, plus a compact contact-sheet study tab.
/// </summary>
public sealed partial class InfiniteMoodboardShowcase : Component
{
    private const string DefaultStatus = "Drag or flick to roam the endless canvas. Click any study to expand it full frame.";

    private static readonly IReadOnlyList<MoodboardItem> s_editorialStudies =
    [
        new MoodboardItem
        {
            Id = "kiln-glaze",
            Title = "Kiln glaze No. 4",
            Caption = "Stoneware test tile fired in reduction at 1,280 °C.",
            AccentColor = Color.FromRgb(0xC9, 0x6A, 0x4B),
            AspectRatio = 0.78,
        },
        new MoodboardItem
        {
            Id = "harbour-dusk",
            Title = "Harbour dusk",
            Caption = "Sodium streetlamps reflecting across slack tide.",
            AccentColor = Color.FromRgb(0x2E, 0x4A, 0x7D),
            AspectRatio = 1.48,
        },
        new MoodboardItem
        {
            Id = "limestone-arcade",
            Title = "Limestone arcade",
            Caption = "Afternoon shadows cutting across a cloister colonnade.",
            AccentColor = Color.FromRgb(0xC9, 0xA9, 0x7E),
            AspectRatio = 0.72,
        },
        new MoodboardItem
        {
            Id = "glasshouse-ferns",
            Title = "Glasshouse ferns",
            Caption = "Condensation on cast-iron ribs after morning misting.",
            AccentColor = Color.FromRgb(0x3D, 0x7A, 0x68),
            AspectRatio = 1.32,
        },
        new MoodboardItem
        {
            Id = "raw-linen",
            Title = "Raw linen drape",
            Caption = "Unbleached flax weave studied under raking north light.",
            AccentColor = Color.FromRgb(0xB8, 0x9F, 0x8D),
            AspectRatio = 1.0,
        },
        new MoodboardItem
        {
            Id = "exhibition-proof",
            Title = "Exhibition proof",
            Caption = "Two-plate risograph test in vermillion and warm black.",
            AccentColor = Color.FromRgb(0xD9, 0x4E, 0x3B),
            AspectRatio = 0.75,
        },
        new MoodboardItem
        {
            Id = "salt-pan",
            Title = "Salt pan geometry",
            Caption = "Evaporation basins photographed under low winter sun.",
            AccentColor = Color.FromRgb(0x5C, 0x8A, 0xA6),
            AspectRatio = 1.56,
        },
        new MoodboardItem
        {
            Id = "ochre-courtyard",
            Title = "Ochre courtyard",
            Caption = "Limewash facade weathered by forty coastal summers.",
            AccentColor = Color.FromRgb(0xD4, 0x9B, 0x3E),
            AspectRatio = 0.82,
        },
        new MoodboardItem
        {
            Id = "stage-drapery",
            Title = "Stage drapery",
            Caption = "Heavy wool-velvet folds in an empty rehearsal hall.",
            AccentColor = Color.FromRgb(0x7A, 0x49, 0x78),
            AspectRatio = 1.25,
        },
        new MoodboardItem
        {
            Id = "basalt-steps",
            Title = "Basalt sea steps",
            Caption = "Wet volcanic stone descending quietly into the cove.",
            AccentColor = Color.FromRgb(0x4A, 0x55, 0x68),
            AspectRatio = 0.74,
        },
        new MoodboardItem
        {
            Id = "rose-terrazzo",
            Title = "Rose terrazzo",
            Caption = "Crushed Verona marble cast in pale hydraulic cement.",
            AccentColor = Color.FromRgb(0xC9, 0x7B, 0x84),
            AspectRatio = 1.38,
        },
        new MoodboardItem
        {
            Id = "cedar-louvres",
            Title = "Cedar louvres",
            Caption = "Quarter-sawn timber slats filtering steep noon sun.",
            AccentColor = Color.FromRgb(0x9C, 0x63, 0x41),
            AspectRatio = 1.0,
        },
    ];

    private static readonly IReadOnlyList<MoodboardItem> s_botanicalPlateStudies =
    [
        new MoodboardItem
        {
            Id = "moss-fern",
            Title = "Pressed fern frond",
            Caption = "Dryopteris specimen mounted on cotton rag paper.",
            AccentColor = Color.FromRgb(0x2F, 0x6F, 0x5E),
            AspectRatio = 0.76,
        },
        new MoodboardItem
        {
            Id = "cobalt-cyanotype",
            Title = "Prussian cyanotype",
            Caption = "Sun-exposed ferric blueprint washed in rainwater.",
            AccentColor = Color.FromRgb(0x27, 0x52, 0x89),
            AspectRatio = 1.35,
        },
        new MoodboardItem
        {
            Id = "saffron-pigment",
            Title = "Saffron mineral wash",
            Caption = "Hand-mulled earth pigment suspended in gum arabic.",
            AccentColor = Color.FromRgb(0xD8, 0x8A, 0x2E),
            AspectRatio = 1.05,
        },
        new MoodboardItem
        {
            Id = "plum-indigo",
            Title = "Indigo vat sample",
            Caption = "Six-dip natural linen swatch oxidized at twilight.",
            AccentColor = Color.FromRgb(0x5A, 0x43, 0x78),
            AspectRatio = 0.80,
        },
        new MoodboardItem
        {
            Id = "chalk-pumice",
            Title = "Chalk & pumice ground",
            Caption = "Gesso panel burnished with river agate.",
            AccentColor = Color.FromRgb(0xA9, 0x9F, 0x91),
            AspectRatio = 1.42,
        },
        new MoodboardItem
        {
            Id = "verdigris-copper",
            Title = "Patina plate VII",
            Caption = "Salt-aged copper sheet photographed under overcast sky.",
            AccentColor = Color.FromRgb(0x49, 0x8D, 0x88),
            AspectRatio = 0.90,
        },
        new MoodboardItem
        {
            Id = "madder-lake",
            Title = "Madder lake study",
            Caption = "Transparent crimson glaze over warm chalk underpainting.",
            AccentColor = Color.FromRgb(0xB9, 0x4A, 0x52),
            AspectRatio = 1.28,
        },
        new MoodboardItem
        {
            Id = "slate-charcoal",
            Title = "Vine charcoal rubbing",
            Caption = "Frottage lifted from quarry-split Welsh slate.",
            AccentColor = Color.FromRgb(0x4B, 0x55, 0x63),
            AspectRatio = 0.74,
        },
    ];

    private readonly State<string> _tab = new("preview");
    private readonly State<string> _statusText = new(DefaultStatus);
    private readonly State<string> _compactStatus = new("Compact contact sheet (144×156 cells, 0.96 friction). Ctrl+Wheel zooms around cursor.");

    private InfiniteMoodboard? _previewBoard;
    private InfiniteMoodboard? _compactBoard;

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("compact", "Contact sheet", activeTab == "compact"),
            ],
        };
        tabs.Attributes["data-slot"] = "infinite-moodboard-demo-tabs";

        Node stage = activeTab == "compact" ? BuildCompactDemo() : BuildPreviewDemo();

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
        btn.Attributes["data-slot"] = $"infinite-moodboard-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Exact 1:1 recreation of official <c>ArcGallery/Demos/Galleries/InfiniteMoodboard/Preview.axaml</c>:
    /// MaxWidth 780, Height 420, CellWidth 188, CellHeight 208, Gap 18, Label "Studio reference board",
    /// 12 curated editorial studies, live selection status text, and Ghost "Reset view" button.
    /// </summary>
    private Node BuildPreviewDemo()
    {
        var board = new InfiniteMoodboard
        {
            Key = "moodboard-preview",
            Height = 420f,
            CellWidth = 188f,
            CellHeight = 208f,
            Gap = 18f,
            Label = "Studio reference board",
            Items = s_editorialStudies,
            OnReady = b => _previewBoard = b,
            OnSelectionChanged = (_, next) =>
            {
                _statusText.Value = next is not null
                    ? $"Viewing {next.Title} — click, pull down or press Escape to return."
                    : DefaultStatus;
            },
        };

        var status = new UIText(_statusText.Value)
        {
            Class = "text-xs text-muted flex-1 min-w-0",
        };
        status.Attributes["data-slot"] = "infinite-moodboard-demo-status";

        var resetBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            OnClick = _ =>
            {
                if (_previewBoard is { } b)
                {
                    if (b.IsExpanded)
                    {
                        b.Close();
                    }
                    b.ResetView();
                }
            },
            Children = [new UIText("Reset view")],
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Style = "max-width: 780px;",
            Children =
            [
                board,
                new Div
                {
                    Class = "flex items-center justify-between gap-3",
                    Children = [status, resetBtn],
                },
            ],
        };
    }

    /// <summary>
    /// Secondary showcase highlighting denser toroidal cell tiling, higher glide friction (0.96),
    /// and a distinct botanical/pigment specimen palette.
    /// </summary>
    private Node BuildCompactDemo()
    {
        var board = new InfiniteMoodboard
        {
            Key = "moodboard-compact",
            Height = 380f,
            CellWidth = 144f,
            CellHeight = 156f,
            Gap = 14f,
            Friction = 0.96,
            Label = "Botanical contact sheet",
            Items = s_botanicalPlateStudies,
            OnReady = b => _compactBoard = b,
            OnSelectionChanged = (_, next) =>
            {
                _compactStatus.Value = next is not null
                    ? $"Inspecting {next.Title} ({next.Caption})"
                    : "Compact contact sheet (144×156 cells, 0.96 friction). Ctrl+Wheel zooms around cursor.";
            },
        };

        var resetBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            OnClick = _ =>
            {
                if (_compactBoard is { } b)
                {
                    if (b.IsExpanded)
                    {
                        b.Close();
                    }
                    b.ResetView();
                }
            },
            Children = [new UIText("Reset view")],
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Style = "max-width: 780px;",
            Children =
            [
                board,
                new Div
                {
                    Class = "flex items-center justify-between gap-3",
                    Children =
                    [
                        new UIText(_compactStatus.Value) { Class = "text-xs text-muted flex-1 min-w-0" },
                        resetBtn,
                    ],
                },
            ],
        };
    }
}
