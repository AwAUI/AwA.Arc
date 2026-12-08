using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class CoverFlowDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-galleries",
            "CoverFlow",
            new SpecialDemoItem(
                "CoverFlow",
                "Projective 3D perspective carousel with mirrored floor reflections, flick momentum, spring settling, and 3D homography hit-testing.",
                static () => new CoverFlowShowcase()));
    }
}

/// <summary>
/// Official 3-tab ArcGallery CoverFlow showcase recreating <c>Preview.axaml</c>, <c>Books.axaml</c>,
/// and <c>Invoked.axaml</c> with the official album and reading-list cover collections.
/// </summary>
public sealed partial class CoverFlowShowcase : Component
{
    private static readonly IReadOnlyList<CoverFlowItem> s_albums =
    [
        new CoverFlowItem { Title = "Paper Lanterns", Subtitle = "Mira Vale", PaletteIndex = 0 },
        new CoverFlowItem { Title = "Copper Hours", Subtitle = "The Lindens", PaletteIndex = 1 },
        new CoverFlowItem { Title = "North of Nowhere", Subtitle = "Oskar Fen", PaletteIndex = 2 },
        new CoverFlowItem { Title = "Static Bloom", Subtitle = "Juno & the Tidewater", PaletteIndex = 3 },
        new CoverFlowItem { Title = "Glass Garden", Subtitle = "Ayla Brook", PaletteIndex = 4 },
        new CoverFlowItem { Title = "Slow Orbit", Subtitle = "Kites Over Harlow", PaletteIndex = 5 },
        new CoverFlowItem { Title = "Velvet Signal", Subtitle = "Nadia Quill", PaletteIndex = 6 },
        new CoverFlowItem { Title = "Salt and Ember", Subtitle = "The Moss Choir", PaletteIndex = 7 },
        new CoverFlowItem { Title = "Quiet Machines", Subtitle = "Rook Avenue", PaletteIndex = 8 },
        new CoverFlowItem { Title = "Night Ferry", Subtitle = "Ilse Marrow", PaletteIndex = 9 },
        new CoverFlowItem { Title = "Field Notes", Subtitle = "Tomas Brae", PaletteIndex = 10 },
        new CoverFlowItem { Title = "Second Summer", Subtitle = "Pale Harbour", PaletteIndex = 11 },
    ];

    private static readonly IReadOnlyList<CoverFlowItem> s_books =
    [
        new CoverFlowItem { Title = "The Lighthouse Keeper's Almanac", Subtitle = "R. Okonkwo", PaletteIndex = 3 },
        new CoverFlowItem { Title = "Small Rivers", Subtitle = "Helena Strand", PaletteIndex = 4 },
        new CoverFlowItem { Title = "A Field Guide to Clouds", Subtitle = "Ivo Marsh", PaletteIndex = 5 },
        new CoverFlowItem { Title = "The Cartographer's Daughter", Subtitle = "Lin Ashby", PaletteIndex = 6 },
        new CoverFlowItem { Title = "Bread and Weather", Subtitle = "Pia Kettering", PaletteIndex = 7 },
        new CoverFlowItem { Title = "Winter Orchard", Subtitle = "Samir Doyle", PaletteIndex = 8 },
        new CoverFlowItem { Title = "Notes from the Night Train", Subtitle = "Elsa Wren", PaletteIndex = 9 },
        new CoverFlowItem { Title = "How Bridges Stand", Subtitle = "D. Halloran", PaletteIndex = 10 },
    ];

    private readonly State<string> _tab = new("preview");
    private readonly State<string> _readout = new("Click the centred cover to play it.");

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("books", "Books", activeTab == "books"),
                BuildTab("invoked", "Invoked", activeTab == "invoked"),
            ],
        };
        tabs.Attributes["data-slot"] = "cover-flow-demo-tabs";

        Node stage = activeTab switch
        {
            "books" => BuildBooksDemo(),
            "invoked" => BuildInvokedDemo(),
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
        btn.Attributes["data-slot"] = $"cover-flow-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Galleries/CoverFlow/Preview.axaml</c>:
    /// twelve square albums with glossy floor reflections, initially centred on "Glass Garden" (index 4).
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
                    Class = "flex w-full items-center justify-center rounded-panel border border-border-subtle bg-surface px-4 py-2",
                    Children =
                    [
                        new CoverFlow
                        {
                            Key = "cover-flow-preview",
                            Label = "Albums",
                            DefaultSelectedIndex = 4,
                            CoverWidth = 180f,
                            CoverAspectRatio = 1f,
                            TiltAngle = 55f,
                            ShowsReflection = true,
                            Items = s_albums,
                        },
                    ],
                },
                new UIText("Drag or flick the row, use the arrow keys, or click a side cover to bring it to the centre.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Galleries/CoverFlow/Books.axaml</c>:
    /// eight 2:3 book covers (CoverWidth 140, TiltAngle 40, ShowsReflection false, centred on index 2).
    /// </summary>
    private static Node BuildBooksDemo()
    {
        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex w-full items-center justify-center rounded-panel border border-border-subtle bg-surface px-4 py-2",
                    Children =
                    [
                        new CoverFlow
                        {
                            Key = "cover-flow-books",
                            Label = "Reading list",
                            CoverWidth = 140f,
                            CoverAspectRatio = 0.6667f,
                            TiltAngle = 40f,
                            ShowsReflection = false,
                            DefaultSelectedIndex = 2,
                            Items = s_books,
                        },
                    ],
                },
                new UIText("Book covers: taller 2:3 proportions, a gentler 40° turn, and no floor reflection.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Galleries/CoverFlow/Invoked.axaml</c>:
    /// clicking the centred cover (or pressing Enter/Space) fires OnItemInvoked and updates the readout.
    /// </summary>
    private Node BuildInvokedDemo()
    {
        var readoutText = new UIText(_readout.Value)
        {
            Class = "text-xs text-muted text-center",
        };
        readoutText.Attributes["data-slot"] = "cover-flow-demo-readout";

        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex w-full flex-col items-center gap-2 rounded-panel border border-border-subtle bg-surface px-4 py-3",
                    Children =
                    [
                        new CoverFlow
                        {
                            Key = "cover-flow-invoked",
                            Label = "Albums",
                            CoverWidth = 150f,
                            DefaultSelectedIndex = 0,
                            Items = s_albums,
                            OnItemInvoked = (_, item) => _readout.Value = $"Playing {item.Title} by {item.Subtitle}.",
                        },
                        readoutText,
                    ],
                },
                new UIText("ItemInvoked fires when the centred cover is clicked, or when Enter or Space is pressed.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }
}
