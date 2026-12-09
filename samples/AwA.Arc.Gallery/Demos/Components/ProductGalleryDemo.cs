using System;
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

internal static class ProductGalleryDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-galleries",
            "ProductGallery",
            new SpecialDemoItem(
                "ProductGallery",
                "E-commerce product showcase with three-slot spring sliding stage, pointer-tracked hover magnification, touch swipe momentum, tabular counter pill, and thumbnail rail.",
                static () => new ProductGalleryShowcase()));
    }
}

/// <summary>
/// Official 3-tab ArcGallery showcase for <see cref="ProductGallery"/> recreating
/// <c>Preview.axaml</c>, <c>ThumbnailsLeft.axaml</c>, and <c>Variants.axaml</c> / <c>Variants.axaml.cs</c>.
/// </summary>
public sealed partial class ProductGalleryShowcase : Component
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
                BuildTab("thumbs-left", "Thumbnails left", activeTab == "thumbs-left"),
                BuildTab("variants", "Variants", activeTab == "variants"),
            ],
        };
        tabs.Attributes["data-slot"] = "product-gallery-demo-tabs";

        Node stage = activeTab switch
        {
            "thumbs-left" => BuildThumbnailsLeftDemo(),
            "variants" => new ProductGalleryVariantsView { Key = "pg-demo-variants" },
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
        btn.Attributes["data-slot"] = $"product-gallery-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Galleries/ProductGallery/Preview.axaml</c>:
    /// square 440 px stage with bottom thumbnail strip, speckled stoneware mug in Oat glaze.
    /// </summary>
    private static Node BuildPreviewDemo()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex w-full items-center justify-center rounded-panel border border-border-subtle bg-surface p-6",
                    Children =
                    [
                        new ProductGallery
                        {
                            Key = "product-gallery-preview",
                            MaxWidth = 440f,
                            Label = "Speckled stoneware mug",
                            Images = ProductGallerySamples.OatMug,
                        },
                    ],
                },
                new UIText("Hover the picture with a mouse to zoom toward the pointer; on a touch screen, swipe it.")
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Galleries/ProductGallery/ThumbnailsLeft.axaml</c>:
    /// vertical thumbnail strip down the left side, wider 5:4 stage (AspectRatio 1.25), stronger 2.5× glaze zoom.
    /// </summary>
    private static Node BuildThumbnailsLeftDemo()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex w-full items-center justify-center rounded-panel border border-border-subtle bg-surface p-6",
                    Children =
                    [
                        new ProductGallery
                        {
                            Key = "product-gallery-thumbs-left",
                            MaxWidth = 560f,
                            ThumbnailPlacement = ProductGalleryThumbnailPlacement.Left,
                            AspectRatio = 1.25,
                            ZoomScale = 2.5,
                            Label = "Speckled stoneware mug",
                            Images = ProductGallerySamples.OatMug,
                        },
                    ],
                },
                new UIText("Thumbnails down the left side, a wider stage and a stronger zoom for reading the glaze.")
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }
}

/// <summary>
/// Faithful 1:1 recreation of ArcGallery <c>Demos/Galleries/ProductGallery/Variants.axaml</c> and
/// <c>Variants.axaml.cs</c>: picking a glaze (Oat, Tide, Terracotta) swaps <see cref="ProductGallery.Images"/>
/// while keeping the same view on stage and updating the description readout.
/// </summary>
internal sealed partial class ProductGalleryVariantsView : Component
{
    private readonly State<int> _glaze = new(0);
    private readonly State<int> _selectedIndex = new(0);

    protected override Node Build()
    {
        int glaze = _glaze.Value;
        var images = ProductGallerySamples.Mug(glaze);
        int selected = Math.Clamp(_selectedIndex.Value, 0, images.Count - 1);
        string description = images[selected].Description ?? "";

        var readout = new UIText(description)
        {
            Class = "text-xs text-muted text-center",
        };
        readout.Attributes["data-slot"] = "product-gallery-variants-readout";

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex w-full flex-col items-center gap-3.5 rounded-panel border border-border-subtle bg-surface p-6",
                    Children =
                    [
                        new ProductGallery
                        {
                            Key = "product-gallery-variants",
                            MaxWidth = 440f,
                            Label = "Speckled stoneware mug",
                            Images = images,
                            SelectedIndex = selected,
                            OnSelectionChanged = (idx, _) => _selectedIndex.Value = idx,
                        },
                        new Div
                        {
                            Class = "flex flex-wrap items-center justify-center gap-2",
                            Children =
                            [
                                BuildGlazeButton("Oat", 0, glaze == 0),
                                BuildGlazeButton("Tide", 1, glaze == 1),
                                BuildGlazeButton("Terracotta", 2, glaze == 2),
                            ],
                        },
                        readout,
                    ],
                },
                new UIText("Picking a glaze swaps Images; the same view stays on the stage while SelectedIndex stays in sync.")
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }

    private Node BuildGlazeButton(string name, int glazeIndex, bool active)
        => new ArcButton
        {
            Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => _glaze.Value = glazeIndex,
            Children = [new UIText(name)],
        };
}
