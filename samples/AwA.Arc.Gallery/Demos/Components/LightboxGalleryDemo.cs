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
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class LightboxGalleryDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-galleries",
            "LightboxGallery",
            new SpecialDemoItem(
                "LightboxGallery",
                "Responsive photo grid opening into a full-viewport lightbox with shared-element crop flight, backdrop-blurred dark scrim, swipe carousel, anchored pan/zoom, and pull-to-dismiss.",
                static () => new LightboxGalleryShowcase()));
    }
}

/// <summary>
/// Official 3-tab ArcGallery LightboxGallery showcase recreating <c>Preview.axaml</c>,
/// <c>WideTiles.axaml</c>, and <c>OpenFromCode.axaml</c> / <c>OpenFromCode.axaml.cs</c>.
/// </summary>
public sealed partial class LightboxGalleryShowcase : Component
{
    private static readonly (string Key, string Label, string Caption)[] s_tabs =
    [
        ("preview", "Preview", "Open a tile. In the lightbox: arrows or a swipe move, the wheel or a double click zooms, Escape closes."),
        ("wide-tiles", "Wide tiles", "Three columns of 3:2 tiles with 6x max zoom; the lightbox still shows each photo whole, in its own proportions."),
        ("open-from-code", "Open from code", "Open(index) opens the lightbox from your own button; OpenIndex reports the photo on show, or -1 once closed."),
    ];

    private static readonly IReadOnlyList<LightboxGalleryImage> s_firstEightLandscapes = BuildFirstEight();

    private readonly State<string> _tab = new("preview");

    private static IReadOnlyList<LightboxGalleryImage> BuildFirstEight()
    {
        // Mirrors PhotosDemoData.Landscapes.Take(8) from OpenFromCode.axaml.cs.
        return
        [
            new LightboxGalleryImage { Id = "lb-1", Title = "Dawn ridge", Caption = "First light on the ridge, from the hut at 2,100 m", AspectRatio = 900.0 / 600.0, SceneIndex = 0 },
            new LightboxGalleryImage { Id = "lb-2", Title = "Harbour dusk", Caption = "Boats coming home as the harbour lights come on", AspectRatio = 600.0 / 800.0, SceneIndex = 1 },
            new LightboxGalleryImage { Id = "lb-3", Title = "Pine valley", Caption = "Pine valley after the rain", AspectRatio = 900.0 / 600.0, SceneIndex = 2 },
            new LightboxGalleryImage { Id = "lb-4", Title = "Dune noon", Caption = "Wind lines on the dunes at noon", AspectRatio = 1000.0 / 560.0, SceneIndex = 3 },
            new LightboxGalleryImage { Id = "lb-5", Title = "Night pass", Caption = "Clear night over the pass", AspectRatio = 700.0 / 700.0, SceneIndex = 4 },
            new LightboxGalleryImage { Id = "lb-6", Title = "Meadow", Caption = "Wildflowers along the old cart road", AspectRatio = 900.0 / 600.0, SceneIndex = 5 },
            new LightboxGalleryImage { Id = "lb-7", Title = "Snow peaks", Caption = "Fresh snow on the three sisters", AspectRatio = 600.0 / 900.0, SceneIndex = 6 },
            new LightboxGalleryImage { Id = "lb-8", Title = "Still lake", Caption = "The lake before the wind gets up", AspectRatio = 900.0 / 600.0, SceneIndex = 7 },
        ];
    }

    protected override Node Build()
    {
        string active = _tab.Value;

        var tabButtons = new NodeList(s_tabs.Length);
        string caption = s_tabs[0].Caption;
        for (int i = 0; i < s_tabs.Length; i++)
        {
            var entry = s_tabs[i];
            bool selected = string.Equals(active, entry.Key, StringComparison.Ordinal);
            if (selected)
            {
                caption = entry.Caption;
            }
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tab.Value = entry.Key,
                Children = [new UIText(entry.Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"lightbox-gallery-demo-tab-{entry.Key}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            "wide-tiles" => BuildWideTilesDemo(),
            "open-from-code" => new LightboxGalleryOpenFromCodeView { Key = "lb-demo-open-from-code", Images = s_firstEightLandscapes },
            _ => BuildPreviewDemo(),
        };

        var tabsWrap = new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-1.5",
            Children = tabButtons,
        };
        tabsWrap.Attributes["data-slot"] = "lightbox-gallery-demo-tabs";

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 460px;",
            Children =
            [
                tabsWrap,
                new Div
                {
                    Class = "flex w-full items-center justify-center py-2",
                    Children = [stage],
                },
                new UIText(caption)
                {
                    Class = "max-w-[540px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }

    private static Node BuildPreviewDemo() => new LightboxGallery
    {
        Key = "lb-demo-preview",
        MaxWidth = 640.0,
        MinTileWidth = 140.0,
        Label = "Walking trip photos",
    };

    private static Node BuildWideTilesDemo() => new LightboxGallery
    {
        Key = "lb-demo-wide",
        MaxWidth = 640.0,
        Columns = 3,
        TileAspectRatio = 1.5,
        MaxZoom = 6.0,
        Label = "Walking trip photos",
    };
}

/// <summary>Official <c>OpenFromCode.axaml</c> / <c>OpenFromCode.axaml.cs</c> interactive demo.</summary>
internal sealed partial class LightboxGalleryOpenFromCodeView : Component
{
    private readonly State<int> _reportedIndex = new(-1);
    private LightboxGallery? _gallery;

    public IReadOnlyList<LightboxGalleryImage>? Images { get; set; }

    protected override Node Build()
    {
        int openIdx = _reportedIndex.Value;
        int total = Images?.Count ?? 8;
        string readoutText = openIdx < 0
            ? "The lightbox is closed."
            : FormattableString.Invariant($"Showing photo {openIdx + 1} of {total}.");

        var openBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => _gallery?.Open(4),
            Children = [new UIText("Open the night sky")],
        };

        var readout = new UIText(readoutText)
        {
            Class = "text-xs text-muted text-center",
        };
        readout.Attributes["data-slot"] = "lightbox-gallery-open-readout";

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Style = "max-width: 520px;",
            Children =
            [
                new LightboxGallery
                {
                    Columns = 4,
                    MaxWidth = 520.0,
                    Label = "Walking trip photos",
                    Images = Images,
                    OnReady = g => _gallery = g,
                    OnOpenIndexChanged = (idx, _) => _reportedIndex.Value = idx,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-2 pt-1",
                    Children = [openBtn],
                },
                readout,
            ],
        };
    }
}
