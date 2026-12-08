using System;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class ImageTrailDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-cursor",
            "ImageTrail",
            new SpecialDemoItem(
                "ImageTrail",
                "Pointer-driven trail of tilted editorial pictures with exact distance-threshold spawning, overshoot pop-in spring, raised shadows, and graceful sink-out.",
                static () => new ImageTrailShowcase()));
    }
}

/// <summary>
/// Official ArcGallery ImageTrail showcase recreating Preview and Dense tabs 1:1.
/// </summary>
internal sealed partial class ImageTrailShowcase : Component
{
    private readonly State<string> _tab = new("preview");

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("dense", "Dense", activeTab == "dense"),
            ],
        };
        tabs.Attributes["data-slot"] = "image-trail-demo-tabs";

        Node stage = activeTab == "dense"
            ? BuildDenseDemo()
            : BuildPreviewDemo();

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
        btn.Attributes["data-slot"] = $"image-trail-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Cursor/ImageTrail/Preview.axaml</c>:
    /// Twelve 4:3 seasonal landscapes trailing behind the pointer over the "Field notes" headline.
    /// </summary>
    private static Node BuildPreviewDemo()
    {
        var trail = new ImageTrail
        {
            Key = "preview",
            Label = "Field notes, autumn",
            Height = 360f,
            MaxWidth = 720f,
            Class = "w-full cursor-crosshair border border-border bg-surface",
            Sources = ImageTrailArt.DefaultPhotos,
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center justify-center text-center",
                    Style = "gap: 6px; padding: 24px;",
                    Children =
                    [
                        new UIText("Field notes")
                        {
                            Class = "font-semibold tracking-tight text-foreground text-center",
                            Style = "font-size: 40px; line-height: 1.1;",
                        },
                        new UIText("Twelve walks, one season")
                        {
                            Class = "text-sm text-secondary text-center",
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
                trail,
                new UIText("Move across the surface, or Tab in and use the arrow keys. The headline stays under the trail.")
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Cursor/ImageTrail/Dense.axaml</c>:
    /// Eight 84px square landscapes closely spaced (36px) with a quick 0.5s lifetime over a muted surface.
    /// </summary>
    private static Node BuildDenseDemo()
    {
        var trail = new ImageTrail
        {
            Key = "dense",
            Label = "Studio snapshots",
            Height = 260f,
            MaxWidth = 560f,
            ImageSize = 84f,
            Spacing = 36.0,
            Lifetime = TimeSpan.FromMilliseconds(500),
            MaxImages = 10,
            Class = "w-full cursor-crosshair border-0 bg-surface-muted",
            Sources = ImageTrailArt.DefaultSquares,
            Children =
            [
                new UIText("Studio snapshots")
                {
                    Class = "text-secondary text-center",
                    Style = "font-size: 18px; line-height: 1.3;",
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-2",
            Children =
            [
                trail,
                new UIText("Small square pictures close together that leave quickly: a tighter, busier trail.")
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }
}
