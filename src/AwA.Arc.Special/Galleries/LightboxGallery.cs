using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One photograph entry inside <see cref="LightboxGallery"/>.</summary>
public sealed class LightboxGalleryImage
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Caption { get; set; }
    public Color? AccentColor { get; set; }
    public double AspectRatio { get; set; } = 1.45;
}

/// <summary>
/// Grid of artwork tiles that opens any image into an interactive lightbox viewer with zoom in/out,
/// drag-to-pan when zoomed, next/previous navigation, keyboard shortcuts, and caption readout.
/// </summary>
public sealed partial class LightboxGallery : Component
{
    private static readonly IReadOnlyList<LightboxGalleryImage> s_defaultImages =
    [
        new LightboxGalleryImage { Id = "lb1", Title = "Nordic Dusk", Caption = "Fjord horizon after sunset · 35mm" },
        new LightboxGalleryImage { Id = "lb2", Title = "Glass Atrium", Caption = "Skylight geometry in midday sun" },
        new LightboxGalleryImage { Id = "lb3", Title = "Desert Ridge", Caption = "Wind-carved dune shadows" },
        new LightboxGalleryImage { Id = "lb4", Title = "Alpine Mist", Caption = "Morning inversion over granite peaks" },
        new LightboxGalleryImage { Id = "lb5", Title = "Obsidian Arch", Caption = "Basalt sea stack at low tide" },
        new LightboxGalleryImage { Id = "lb6", Title = "Tidal Light", Caption = "Long exposure coastal shimmer" },
    ];

    private readonly State<int> _openIndex = new(-1);
    private readonly State<double> _zoom = new(1.0);
    private readonly State<Point> _pan = new(new Point(0f, 0f));

    private bool _panning;
    private long _panPointerId = -1;
    private Point _lastPointer;

    public IReadOnlyList<LightboxGalleryImage>? Images { get; set; }
    public int Columns { get; set; } = 3;
    public double MaxZoom { get; set; } = 3.0;
    public string Label { get; set; } = "Lightbox gallery";
    public Action<int, LightboxGalleryImage?>? OnOpenIndexChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var images = Images is { Count: > 0 } custom ? custom : s_defaultImages;
        int openIdx = _openIndex.Value;
        if (openIdx >= images.Count) openIdx = -1;
        double zoom = Math.Clamp(_zoom.Value, 1.0, Math.Max(1.5, MaxZoom));
        Point pan = _pan.Value;
        var tokens = ArcThemeManager.Tokens;

        int cols = Math.Clamp(Columns, 2, 4);
        string gridCols = cols switch
        {
            2 => "grid-cols-2",
            4 => "grid-cols-4",
            _ => "grid-cols-3",
        };

        var grid = new Div
        {
            Class = ArcSpecialParts.Cn("grid gap-3 w-full max-w-[560px]", gridCols),
        };
        grid.Attributes["data-slot"] = "arc-lightbox-gallery-grid";

        for (int i = 0; i < images.Count; i++)
        {
            int idx = i;
            var img = images[i];
            var thumbArt = new PaintSurface((dc, rect) => PaintScene(dc, rect, idx, img, 1.0f, new Point(0f, 0f), tokens))
            {
                Width = 172f,
                Height = 114f,
                Class = "block w-full",
            };

            var tile = new UIButton
            {
                Class = "group relative overflow-hidden rounded-control border border-border bg-surface text-left shadow-resting hover:border-border-strong hover:shadow-raised transition-all cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => OpenAt(idx, images),
                Children =
                [
                    thumbArt,
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 px-2.5 py-2",
                        Children =
                        [
                            new UIText(img.Title) { Class = "text-xs font-medium text-foreground truncate" },
                            ArcSpecialParts.Glyph(ArcIcons.Maximize2, "size-3.5 text-muted shrink-0 pointer-events-none"),
                        ],
                    },
                ],
            };
            tile.Attributes["type"] = "button";
            tile.Attributes["aria-label"] = img.Title;
            tile.Attributes["data-slot"] = "arc-lightbox-gallery-tile";
            grid.Children.Add(tile);
        }

        var rootChildren = new NodeList(2);
        rootChildren.Add(grid);

        if (openIdx >= 0)
        {
            rootChildren.Add(BuildLightboxViewer(images, openIdx, zoom, pan, tokens));
        }

        var root = new Div
        {
            Class = "relative inline-flex flex-col gap-4 w-full max-w-[560px]",
            OnKeyDown = e => HandleKeyDown(e, openIdx, zoom, images),
            Children = rootChildren,
        };
        root.Attributes["aria-label"] = Label;

        var styled = ArcSpecialParts.Style(root, "arc-lightbox-gallery", "relative inline-flex flex-col", Class, Rest);
        styled.Attributes["data-open"] = openIdx >= 0 ? "true" : "false";
        return styled;
    }

    private Node BuildLightboxViewer(IReadOnlyList<LightboxGalleryImage> images, int idx, double zoom, Point pan, ArcDesignTokens tokens)
    {
        var current = images[idx];
        const float stageW = 528f;
        const float stageH = 290f;

        var fullArt = new PaintSurface((dc, rect) => PaintScene(dc, rect, idx, current, (float)zoom, pan, tokens))
        {
            Width = stageW,
            Height = stageH,
            Class = "block w-full",
        };

        var canvasHost = new Div
        {
            Style = FormattableString.Invariant($"width: {stageW:0.##}px; height: {stageH:0.##}px;"),
            Class = ArcSpecialParts.Cn(
                "relative overflow-hidden rounded-control border border-border-subtle",
                zoom > 1.01 ? "cursor-grab" : "cursor-zoom-in"),
            OnPointerDown = e =>
            {
                if (zoom > 1.01)
                {
                    _panning = true;
                    _panPointerId = e.PointerId;
                    _lastPointer = e.Position;
                }
            },
            OnPointerMove = e =>
            {
                if (!_panning || e.PointerId != _panPointerId) return;
                float dx = e.Position.X - _lastPointer.X;
                float dy = e.Position.Y - _lastPointer.Y;
                _lastPointer = e.Position;
                Point cur = _pan.Peek();
                float maxShift = (float)((zoom - 1.0) * 180.0);
                _pan.Value = new Point(Math.Clamp(cur.X + dx, -maxShift, maxShift), Math.Clamp(cur.Y + dy, -maxShift, maxShift));
            },
            OnPointerUp = e =>
            {
                if (_panning && e.PointerId == _panPointerId)
                {
                    _panning = false;
                    _panPointerId = -1;
                }
            },
            OnClick = _ =>
            {
                if (zoom <= 1.01) SetZoom(2.0);
            },
            Children = [fullArt],
        };

        var toolbar = new Div
        {
            Class = "flex items-center justify-between gap-2",
            Children =
            [
                new UIText(FormattableString.Invariant($"{idx + 1} / {images.Count}"))
                {
                    Class = "text-xs font-medium tabular-nums text-secondary",
                },
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        BuildToolBtn(ArcIcons.ZoomOut, "Zoom out", "arc-lightbox-gallery-zoom-out", zoom > 1.01, () => SetZoom(zoom - 0.5)),
                        new UIText(FormattableString.Invariant($"{Math.Round(zoom * 100):0}%")) { Class = "text-[11px] font-medium tabular-nums text-foreground w-10 text-center" },
                        BuildToolBtn(ArcIcons.ZoomIn, "Zoom in", "arc-lightbox-gallery-zoom-in", zoom < MaxZoom - 0.01, () => SetZoom(zoom + 0.5)),
                        BuildToolBtn(ArcIcons.ChevronLeft, "Previous image", "arc-lightbox-gallery-prev", images.Count > 1, () => StepIndex(-1, images)),
                        BuildToolBtn(ArcIcons.ChevronRight, "Next image", "arc-lightbox-gallery-next", images.Count > 1, () => StepIndex(1, images)),
                        BuildToolBtn(ArcIcons.X, "Close lightbox", "arc-lightbox-gallery-close", true, () => CloseLightbox(images)),
                    ],
                },
            ],
        };

        var viewer = new Div
        {
            TabIndex = 0,
            Class = "flex flex-col gap-3 rounded-panel border border-border-strong bg-surface-raised p-4 shadow-floating outline-none",
            Children =
            [
                toolbar,
                canvasHost,
                new Div
                {
                    Class = "flex items-center justify-between gap-3",
                    Children =
                    [
                        new UIText(current.Title) { Class = "text-sm font-semibold text-foreground" },
                        new UIText(current.Caption ?? "") { Class = "text-xs text-muted truncate" },
                    ],
                },
            ],
        };
        viewer.Attributes["data-slot"] = "arc-lightbox-gallery-viewer";
        return viewer;
    }

    private static UIButton BuildToolBtn(AwAUI.Svg.SvgDocument icon, string ariaLabel, string slot, bool enabled, Action onClick)
    {
        var btn = new UIButton
        {
            Disabled = !enabled,
            Class = "flex size-7 items-center justify-center rounded-pill border border-border bg-surface text-foreground hover:bg-surface-muted disabled:opacity-40 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => onClick(),
            Children = [ArcSpecialParts.Glyph(icon, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private void OpenAt(int index, IReadOnlyList<LightboxGalleryImage> images)
    {
        _openIndex.Value = index;
        _zoom.Value = 1.0;
        _pan.Value = new Point(0f, 0f);
        OnOpenIndexChanged?.Invoke(index, images[index]);
    }

    private void CloseLightbox(IReadOnlyList<LightboxGalleryImage> images)
    {
        _openIndex.Value = -1;
        _zoom.Value = 1.0;
        _pan.Value = new Point(0f, 0f);
        OnOpenIndexChanged?.Invoke(-1, null);
    }

    private void StepIndex(int delta, IReadOnlyList<LightboxGalleryImage> images)
    {
        int cur = _openIndex.Peek();
        if (cur < 0) return;
        int next = (cur + delta + images.Count) % images.Count;
        OpenAt(next, images);
    }

    private void SetZoom(double next)
    {
        double clamped = Math.Clamp(next, 1.0, Math.Max(1.5, MaxZoom));
        _zoom.Value = clamped;
        if (clamped <= 1.01)
        {
            _pan.Value = new Point(0f, 0f);
        }
    }

    private void HandleKeyDown(KeyEvent e, int openIdx, double zoom, IReadOnlyList<LightboxGalleryImage> images)
    {
        if (openIdx < 0) return;
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            CloseLightbox(images);
        }
        else if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal))
        {
            e.PreventDefault();
            StepIndex(-1, images);
        }
        else if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal))
        {
            e.PreventDefault();
            StepIndex(1, images);
        }
        else if (string.Equals(e.Key, "+", StringComparison.Ordinal) || string.Equals(e.Key, "=", StringComparison.Ordinal))
        {
            e.PreventDefault();
            SetZoom(zoom + 0.5);
        }
        else if (string.Equals(e.Key, "-", StringComparison.Ordinal))
        {
            e.PreventDefault();
            SetZoom(zoom - 0.5);
        }
    }

    private static void PaintScene(DrawingContext dc, Rect rect, int idx, LightboxGalleryImage img, float zoom, Point pan, ArcDesignTokens tokens)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        Color skyA = ArcSpecialParts.SeriesColor(tokens, idx, img.AccentColor);
        Color skyB = ArcSpecialParts.SeriesColor(tokens, idx + 2);

        dc.Save();
        dc.ClipRect(rect);
        dc.Translate(rect.Width * 0.5f + pan.X, rect.Height * 0.5f + pan.Y);
        dc.Transform(System.Numerics.Matrix3x2.CreateScale(zoom));
        dc.Translate(-rect.Width * 0.5f, -rect.Height * 0.5f);

        var sky = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [new GradientStop(0f, skyA), new GradientStop(1f, skyB)]);
        dc.FillRect(rect, new Paint(sky));

        // Sun halo
        float sunX = rect.Width * (0.24f + (idx % 3) * 0.25f);
        float sunY = rect.Height * 0.34f;
        var halo = new RadialGradientBrush(
            new Point(sunX, sunY),
            rect.Height * 0.45f,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.Background, 0.72f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Background, 0f)),
            ]);
        ArcSpecialParts.DrawCircle(dc, sunX, sunY, rect.Height * 0.45f, new Paint(halo));
        ArcSpecialParts.DrawCircle(dc, sunX, sunY, rect.Height * 0.12f, ArcSpecialParts.WithAlpha(tokens.Background, 0.85f));

        // Layered mountain horizon
        var backHill = new PathBuilder();
        backHill.MoveTo(0f, rect.Height);
        backHill.LineTo(0f, rect.Height * 0.68f);
        backHill.LineTo(rect.Width * 0.34f, rect.Height * (0.44f + (idx % 2) * 0.08f));
        backHill.LineTo(rect.Width * 0.68f, rect.Height * 0.62f);
        backHill.LineTo(rect.Width, rect.Height * 0.48f);
        backHill.LineTo(rect.Width, rect.Height);
        backHill.Close();
        dc.FillPath(backHill.ToPath(), ArcSpecialParts.WithAlpha(tokens.Foreground, 0.24f));

        var frontHill = new PathBuilder();
        frontHill.MoveTo(0f, rect.Height);
        frontHill.LineTo(0f, rect.Height * 0.78f);
        frontHill.LineTo(rect.Width * 0.48f, rect.Height * 0.58f);
        frontHill.LineTo(rect.Width, rect.Height * 0.74f);
        frontHill.LineTo(rect.Width, rect.Height);
        frontHill.Close();
        dc.FillPath(frontHill.ToPath(), ArcSpecialParts.WithAlpha(tokens.Foreground, 0.42f));

        dc.Restore();
    }
}
