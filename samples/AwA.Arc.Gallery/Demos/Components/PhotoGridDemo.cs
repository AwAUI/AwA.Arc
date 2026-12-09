using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class PhotoGridDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-galleries",
            "PhotoGrid",
            new SpecialDemoItem(
                "PhotoGrid",
                "Edge-to-edge justified rows and masonry columns with click-to-expand hero feature row, live ObservableCollection FLIP spring reflow, keyboard spatial navigation, and reduced-motion cross-fade.",
                static () => new PhotoGridShowcase()));
    }
}

/// <summary>
/// Official 3-tab ArcGallery PhotoGrid showcase recreating <c>Preview.axaml</c>, <c>Masonry.axaml</c>,
/// and <c>Reflow.axaml</c> / <c>Reflow.axaml.cs</c> with the official walking-trip landscape collection.
/// </summary>
public sealed partial class PhotoGridShowcase : Component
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
                BuildTab("masonry", "Masonry", activeTab == "masonry"),
                BuildTab("reflow", "Reflow", activeTab == "reflow"),
            ],
        };
        tabs.Attributes["data-slot"] = "photo-grid-demo-tabs";

        Node stage = activeTab switch
        {
            "masonry" => BuildMasonryDemo(),
            "reflow" => new PhotoGridReflowDemoView { Key = "photo-grid-demo-reflow-view" },
            _ => BuildPreviewDemo(),
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Children = [tabs, stage],
        };
    }

    private Node BuildTab(string id, string label, bool active)
    {
        var btn = new UIButton
        {
            Class = active
                ? "inline-flex h-7 items-center rounded-full bg-foreground px-3 text-xs font-medium text-background transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => _tab.Value = id,
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = $"photo-grid-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Galleries/PhotoGrid/Preview.axaml</c>:
    /// justified rows of uniform height (150 px) at MaxWidth 760 px with eighteen mixed-aspect landscapes.
    /// </summary>
    private static Node BuildPreviewDemo()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-2.5",
            Style = "max-width: 760px;",
            Children =
            [
                new PhotoGrid
                {
                    Key = "photo-grid-preview",
                    Layout = PhotoGridLayout.Justified,
                    RowHeight = 150f,
                    Spacing = 6f,
                    Label = "Walking trip photos",
                    Photos = PhotoGridArt.GridPhotos,
                },
                new UIText("Justified rows of one height. Click a photo (or press Enter/Space) to open it wide in place; arrow keys navigate across rows.")
                {
                    Class = "text-center text-xs text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Galleries/PhotoGrid/Masonry.axaml</c>:
    /// masonry columns (170 px min column width, 8 px spacing, MaxWidth 760 px).
    /// </summary>
    private static Node BuildMasonryDemo()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-2.5",
            Style = "max-width: 760px;",
            Children =
            [
                new PhotoGrid
                {
                    Key = "photo-grid-masonry",
                    Layout = PhotoGridLayout.Masonry,
                    ColumnWidth = 170f,
                    Spacing = 8f,
                    Label = "Walking trip photos",
                    Photos = PhotoGridArt.GridPhotos,
                },
                new UIText("Masonry columns: each photo goes to the shortest column. Selecting a photo opens it across every column below the tallest one.")
                {
                    Class = "text-center text-xs text-muted",
                },
            ],
        };
    }
}

/// <summary>
/// Faithful 1:1 recreation of ArcGallery <c>Demos/Galleries/PhotoGrid/Reflow.axaml</c> and
/// <c>Reflow.axaml.cs</c>: follows an <see cref="ObservableCollection{T}"/> so added photos grow in,
/// removed photos fade out in place, shuffled photos glide, and switching layout reflows smoothly.
/// </summary>
internal sealed partial class PhotoGridReflowDemoView : Component
{
    private readonly ObservableCollection<PhotoGridPhoto> _photos = PhotoGridArt.NewAlbum();
    private readonly State<PhotoGridLayout> _layout = new(PhotoGridLayout.Justified);
    private readonly State<int> _photoCount = new(10);
    private int _next = 10;

    protected override Node Build()
    {
        var layout = _layout.Value;
        int count = _photoCount.Value;

        var controls = new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-2",
            Children =
            [
                BuildActionButton("Add a photo", "photo-grid-reflow-add", ButtonVariant.Secondary, OnAdd),
                BuildActionButton("Remove the first", "photo-grid-reflow-remove", ButtonVariant.Secondary, OnRemove, disabled: count == 0),
                BuildActionButton("Shuffle", "photo-grid-reflow-shuffle", ButtonVariant.Secondary, OnShuffle, disabled: count < 2),
                BuildActionButton("Switch layout", "photo-grid-reflow-switch", ButtonVariant.Ghost, OnSwitchLayout),
            ],
        };
        controls.Attributes["data-slot"] = "photo-grid-reflow-controls";

        var status = new UIText(string.Create(
            CultureInfo.InvariantCulture,
            $"{(layout == PhotoGridLayout.Justified ? "Justified" : "Masonry")} · {count} photos — new photos grow in, removed ones fade, the rest glide."))
        {
            Class = "text-center text-xs text-muted",
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Style = "max-width: 760px;",
            Children =
            [
                controls,
                new PhotoGrid
                {
                    Key = "photo-grid-reflow",
                    Layout = layout,
                    RowHeight = 120f,
                    ColumnWidth = 150f,
                    Spacing = 6f,
                    Label = "New album",
                    Photos = _photos,
                },
                status,
            ],
        };
    }

    private static Node BuildActionButton(
        string text,
        string slot,
        ButtonVariant variant,
        Action onClick,
        bool disabled = false)
    {
        var btn = new ArcButton
        {
            Variant = variant,
            Size = ControlSize.Small,
            Disabled = disabled,
            OnClick = _ => onClick(),
            Children = [new UIText(text)],
        };
        btn.Rest = new AttributeDictionary { ["data-slot"] = slot };
        return btn;
    }

    private void OnAdd()
    {
        _photos.Insert(Math.Min(2, _photos.Count), PhotoGridArt.GridPhoto(_next++));
        _photoCount.Value = _photos.Count;
    }

    private void OnRemove()
    {
        if (_photos.Count > 0)
        {
            _photos.RemoveAt(0);
            _photoCount.Value = _photos.Count;
        }
    }

    private void OnShuffle()
    {
        // Exact official fixed rotation rather than random order, so the demo is deterministic every time.
        if (_photos.Count > 1)
        {
            _photos.Move(_photos.Count - 1, 0);
            _photos.Move(_photos.Count - 1, 3 % _photos.Count);
        }
    }

    private void OnSwitchLayout()
    {
        _layout.Value = _layout.Value == PhotoGridLayout.Justified
            ? PhotoGridLayout.Masonry
            : PhotoGridLayout.Justified;
    }
}
