using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Zoom fit strategy for <see cref="PageViewer"/>.</summary>
public enum PageFitMode
{
    None,
    Width,
    Height,
    Page,
}

/// <summary>Page arrangement mode for <see cref="PageViewer"/>.</summary>
public enum PageLayoutMode
{
    Single,
    Continuous,
}

/// <summary>Pointer drag behavior for <see cref="PageViewer"/>.</summary>
public enum PageInteractionMode
{
    Select,
    Pan,
}

/// <summary>One document page displayed inside <see cref="PageViewer"/>.</summary>
public sealed record PageViewerPage(
    string Id,
    string? Title = null,
    float Width = 420f,
    float Height = 560f,
    Node? Content = null,
    Bitmap? Image = null);

/// <summary>
/// Multi-page document and image viewer with page navigation, zoom (25%–400%), fit mode,
/// Single/Continuous layout toggle, Pan/Select interaction mode, and white paper framing.
/// </summary>
public sealed partial class PageViewer : Component
{
    private readonly ControllableState<int> _pageIndex = new();
    private readonly ControllableState<double> _zoom = new();
    private readonly ControllableState<PageLayoutMode> _layout = new();
    private readonly ControllableState<PageFitMode> _fit = new();
    private readonly ControllableState<PageInteractionMode> _interaction = new();

    /// <summary>Ordered collection of document pages.</summary>
    public IReadOnlyList<PageViewerPage> Pages { get; set; } = Array.Empty<PageViewerPage>();

    /// <summary>Controlled zero-based current page index.</summary>
    public int? CurrentPage { get; set; }

    /// <summary>Initial uncontrolled zero-based page index.</summary>
    public int DefaultPage { get; set; }

    /// <summary>Invoked when the current page changes.</summary>
    public Action<int>? CurrentPageChanged { get; set; }

    /// <summary>Controlled zoom factor (1.0 = 100%, clamped 0.25..4.0).</summary>
    public double? Zoom { get; set; }

    /// <summary>Initial uncontrolled zoom factor (default 1.0).</summary>
    public double DefaultZoom { get; set; } = 1.0;

    /// <summary>Invoked when zoom changes.</summary>
    public Action<double>? ZoomChanged { get; set; }

    /// <summary>Controlled layout mode (Single or Continuous).</summary>
    public PageLayoutMode? LayoutMode { get; set; }

    /// <summary>Initial uncontrolled layout mode (default <see cref="PageLayoutMode.Single"/>).</summary>
    public PageLayoutMode DefaultLayoutMode { get; set; } = PageLayoutMode.Single;

    /// <summary>Invoked when layout mode toggles.</summary>
    public Action<PageLayoutMode>? LayoutModeChanged { get; set; }

    /// <summary>Controlled fit mode.</summary>
    public PageFitMode? FitMode { get; set; }

    /// <summary>Initial uncontrolled fit mode.</summary>
    public PageFitMode DefaultFitMode { get; set; } = PageFitMode.None;

    /// <summary>Invoked when fit mode changes.</summary>
    public Action<PageFitMode>? FitModeChanged { get; set; }

    /// <summary>Controlled pointer interaction mode.</summary>
    public PageInteractionMode? InteractionMode { get; set; }

    /// <summary>Initial uncontrolled interaction mode.</summary>
    public PageInteractionMode DefaultInteractionMode { get; set; } = PageInteractionMode.Select;

    /// <summary>Invoked when interaction mode changes.</summary>
    public Action<PageInteractionMode>? InteractionModeChanged { get; set; }

    /// <summary>Shows the top viewer toolbar (default true).</summary>
    public bool ShowToolbar { get; set; } = true;

    /// <summary>Viewport height in logical pixels (default 380).</summary>
    public float ViewportHeight { get; set; } = 380f;

    /// <summary>Additional Tailwind classes merged onto the outer container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var pages = Pages ?? Array.Empty<PageViewerPage>();
        int count = pages.Count;
        int current = count > 0 ? Math.Clamp(_pageIndex.Sync(CurrentPage, DefaultPage, CurrentPageChanged), 0, count - 1) : 0;
        double zoom = Math.Clamp(_zoom.Sync(Zoom, DefaultZoom, ZoomChanged), 0.25, 4.0);
        var layout = _layout.Sync(LayoutMode, DefaultLayoutMode, LayoutModeChanged);
        var fit = _fit.Sync(FitMode, DefaultFitMode, FitModeChanged);
        var interaction = _interaction.Sync(InteractionMode, DefaultInteractionMode, InteractionModeChanged);

        var rootChildren = new NodeList(2);

        if (ShowToolbar)
        {
            var prevBtn = ArcParts.IconButton(
                ArcIcons.ChevronLeft,
                "Previous page",
                _ => SetPage(current - 1, count),
                "size-7 rounded-control",
                disabled: count == 0 || current <= 0);
            prevBtn.Attributes["data-slot"] = "arc-page-viewer-prev";

            var nextBtn = ArcParts.IconButton(
                ArcIcons.ChevronRight,
                "Next page",
                _ => SetPage(current + 1, count),
                "size-7 rounded-control",
                disabled: count == 0 || current >= count - 1);
            nextBtn.Attributes["data-slot"] = "arc-page-viewer-next";

            var pageReadout = new UIText(count > 0
                ? string.Format(CultureInfo.InvariantCulture, "{0} / {1}", current + 1, count)
                : "0 / 0")
            {
                Class = "min-w-[3.2rem] text-center text-xs font-medium tabular-nums text-foreground",
            };

            var zoomOutBtn = ArcParts.IconButton(
                ArcIcons.ZoomOut,
                "Zoom out",
                _ => SetZoom(zoom - 0.25),
                "size-7 rounded-control",
                disabled: zoom <= 0.25);
            zoomOutBtn.Attributes["data-slot"] = "arc-page-viewer-zoom-out";

            var zoomResetBtn = new UIButton(Math.Round(zoom * 100.0).ToString("0", CultureInfo.InvariantCulture) + "%")
            {
                Class = "inline-flex h-7 min-w-[3rem] items-center justify-center rounded-control px-2 text-xs font-medium tabular-nums text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => SetZoom(1.0),
            };
            zoomResetBtn.Attributes["type"] = "button";
            zoomResetBtn.Attributes["data-slot"] = "arc-page-viewer-zoom-reset";

            var zoomInBtn = ArcParts.IconButton(
                ArcIcons.ZoomIn,
                "Zoom in",
                _ => SetZoom(zoom + 0.25),
                "size-7 rounded-control",
                disabled: zoom >= 4.0);
            zoomInBtn.Attributes["data-slot"] = "arc-page-viewer-zoom-in";

            var layoutBtn = new UIButton(layout == PageLayoutMode.Single ? "Single" : "Continuous")
            {
                Class = "inline-flex h-7 items-center gap-1 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => _layout.Set(layout == PageLayoutMode.Single ? PageLayoutMode.Continuous : PageLayoutMode.Single),
            };
            layoutBtn.Attributes["type"] = "button";
            layoutBtn.Attributes["data-slot"] = "arc-page-viewer-layout";

            var modeBtn = new UIButton(interaction == PageInteractionMode.Pan ? "Pan" : "Select")
            {
                Class = ArcParts.Cn(
                    "inline-flex h-7 items-center gap-1 rounded-control border px-2.5 text-xs font-medium transition-colors cursor-pointer",
                    interaction == PageInteractionMode.Pan
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _interaction.Set(interaction == PageInteractionMode.Pan ? PageInteractionMode.Select : PageInteractionMode.Pan),
            };
            modeBtn.Attributes["type"] = "button";
            modeBtn.Attributes["data-slot"] = "arc-page-viewer-mode";

            var toolbar = new Div
            {
                Role = Role.Toolbar,
                AriaLabel = "Page viewer toolbar",
                Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border bg-surface-muted/50 px-3 py-2",
                Children =
                [
                    new Div { Class = "flex items-center gap-1", Children = [prevBtn, pageReadout, nextBtn] },
                    new Div { Class = "flex items-center gap-1", Children = [zoomOutBtn, zoomResetBtn, zoomInBtn] },
                    new Div { Class = "flex items-center gap-1.5", Children = [layoutBtn, modeBtn] },
                ],
            };
            toolbar.Attributes["data-slot"] = "arc-page-viewer-toolbar";
            rootChildren.Add(toolbar);
        }

        var paperNodes = new NodeList();
        if (count == 0)
        {
            paperNodes.Add(new UIText("No pages loaded.") { Class = "py-12 text-xs text-muted" });
        }
        else if (layout == PageLayoutMode.Single)
        {
            paperNodes.Add(RenderPaper(pages[current], current, zoom));
        }
        else
        {
            for (int i = 0; i < count; i++)
            {
                paperNodes.Add(RenderPaper(pages[i], i, zoom));
            }
        }

        var viewport = new Div
        {
            TabIndex = 0,
            Class = ArcParts.Cn(
                "flex w-full flex-col items-center gap-4 overflow-auto bg-surface-muted/70 p-6 outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                interaction == PageInteractionMode.Pan ? "cursor-grab" : "cursor-default"),
            Style = FormattableString.Invariant($"height: {MathF.Max(160f, ViewportHeight):0.##}px;"),
            OnKeyDown = e =>
            {
                if (e.Key is "ArrowRight" or "PageDown")
                {
                    e.PreventDefault();
                    SetPage(current + 1, count);
                }
                else if (e.Key is "ArrowLeft" or "PageUp")
                {
                    e.PreventDefault();
                    SetPage(current - 1, count);
                }
                else if (e.Key is "+" or "=")
                {
                    e.PreventDefault();
                    SetZoom(zoom + 0.25);
                }
                else if (e.Key is "-" or "_")
                {
                    e.PreventDefault();
                    SetZoom(zoom - 0.25);
                }
            },
            Children = paperNodes,
        };
        viewport.Attributes["data-slot"] = "arc-page-viewer-viewport";
        rootChildren.Add(viewport);

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = "Document page viewer",
            Children = rootChildren,
        };
        root.Attributes["data-page"] = current.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-zoom"] = zoom.ToString("0.##", CultureInfo.InvariantCulture);
        root.Attributes["data-layout"] = layout.ToString().ToLowerInvariant();
        root.Attributes["data-fit"] = fit.ToString().ToLowerInvariant();
        root.Attributes["data-interaction"] = interaction.ToString().ToLowerInvariant();

        return ArcParts.Style(
            root,
            "arc-page-viewer",
            "flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }

    private static Node RenderPaper(PageViewerPage page, int index, double zoom)
    {
        float scaledW = MathF.Max(120f, page.Width * (float)zoom);
        float scaledH = MathF.Max(140f, page.Height * (float)zoom);
        var contentNodes = new NodeList(2);

        if (page.Image is { } bmp)
        {
            contentNodes.Add(new PaintSurface((dc, rect) => dc.DrawImage(bmp, rect))
            {
                Width = scaledW,
                Height = scaledH,
                Class = "block h-full w-full",
            });
        }
        else if (page.Content is not null)
        {
            contentNodes.Add(page.Content);
        }
        else
        {
            contentNodes.Add(new Div
            {
                Class = "flex h-full w-full flex-col justify-between p-6 text-[#18181B]",
                Children =
                [
                    new UIText(page.Title ?? ("Page " + (index + 1).ToString(CultureInfo.InvariantCulture)))
                    {
                        Class = "text-sm font-semibold",
                    },
                    new UIText("Page " + (index + 1).ToString(CultureInfo.InvariantCulture))
                    {
                        Class = "self-end text-[11px] tabular-nums text-[#71717A]",
                    },
                ],
            });
        }

        // Pages stay white paper even in dark themes
        var paper = new Div
        {
            Key = page.Id,
            Class = "relative shrink-0 overflow-hidden rounded-[4px] border border-black/10 bg-[#FFFFFF] shadow-raised",
            Style = FormattableString.Invariant($"width: {scaledW:0.##}px; min-height: {scaledH:0.##}px;"),
            Children = contentNodes,
        };
        paper.Attributes["data-slot"] = "arc-page-viewer-page";
        paper.Attributes["data-page-index"] = index.ToString(CultureInfo.InvariantCulture);
        return paper;
    }

    private void SetPage(int index, int count)
    {
        if (count <= 0) return;
        _pageIndex.Set(Math.Clamp(index, 0, count - 1));
    }

    private void SetZoom(double next)
    {
        _zoom.Set(Math.Clamp(Math.Round(next * 100.0) / 100.0, 0.25, 4.0));
    }
}
