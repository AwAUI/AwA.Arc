using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Thumbnail strip placement for <see cref="ProductGallery"/>.</summary>
public enum ProductGalleryThumbnailPlacement
{
    Bottom,
    Start,
    End,
}

/// <summary>One product angle or detail image in <see cref="ProductGallery"/>.</summary>
public sealed class ProductGalleryImage
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public Color? AccentColor { get; set; }
}

/// <summary>
/// Studio product showcase gallery with pointer-tracked hover zoom, click-to-lock inspection zoom,
/// previous/next arrows, keyboard navigation, and configurable thumbnail strip placement.
/// </summary>
public sealed partial class ProductGallery : Component
{
    private static readonly IReadOnlyList<ProductGalleryImage> s_defaultImages =
    [
        new ProductGalleryImage { Id = "front", Title = "Front Profile", Description = "Anodized aluminum chassis · Matte titanium" },
        new ProductGalleryImage { Id = "side", Title = "Side Silhouette", Description = "Precision 45° brushed chamfer edge" },
        new ProductGalleryImage { Id = "dial", Title = "Tactile Crown", Description = "Micro-detent rotary encoder ring" },
        new ProductGalleryImage { Id = "mesh", Title = "Acoustic Grille", Description = "Laser-milled micro-perforation array" },
        new ProductGalleryImage { Id = "box", Title = "In the Box", Description = "Woven USB-C cable & magnetic dock" },
    ];

    private readonly Ref<Element> _stageRef = new();
    private readonly State<int> _selectedIndex = new(0);
    private readonly State<bool> _zoomed = new(false);
    private readonly State<Point> _focusNorm = new(new Point(0.5f, 0.5f));

    public IReadOnlyList<ProductGalleryImage>? Images { get; set; }
    public int? SelectedIndex { get; set; }
    public double ZoomScale { get; set; } = 2.0;
    public bool IsHoverZoomEnabled { get; set; } = true;
    public ProductGalleryThumbnailPlacement ThumbnailPlacement { get; set; } = ProductGalleryThumbnailPlacement.Bottom;
    public string Label { get; set; } = "Product gallery";
    public Action<int, ProductGalleryImage>? OnSelectionChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var images = Images is { Count: > 0 } custom ? custom : s_defaultImages;
        int selected = Math.Clamp(SelectedIndex ?? _selectedIndex.Value, 0, images.Count - 1);
        bool zoomed = _zoomed.Value;
        Point focus = _focusNorm.Value;
        var tokens = ArcThemeManager.Tokens;

        const float stageW = 440f;
        const float stageH = 286f;
        float scale = zoomed ? (float)Math.Clamp(ZoomScale, 1.3, 3.0) : 1.0f;
        var current = images[selected];

        var art = new PaintSurface((dc, rect) => PaintProductAngle(dc, rect, selected, current, scale, focus, tokens))
        {
            Width = stageW,
            Height = stageH,
            Class = "block w-full",
        };

        var prevBtn = BuildArrowBtn(ArcIcons.ChevronLeft, "Previous view", "arc-product-gallery-prev", () => SelectIndex((selected - 1 + images.Count) % images.Count, images));
        var nextBtn = BuildArrowBtn(ArcIcons.ChevronRight, "Next view", "arc-product-gallery-next", () => SelectIndex((selected + 1) % images.Count, images));

        var zoomBadge = new Div
        {
            Class = "absolute top-3 right-3 inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised/90 px-2.5 py-1 text-[11px] font-medium text-foreground shadow-resting pointer-events-none",
            Children =
            [
                ArcSpecialParts.Glyph(zoomed ? ArcIcons.ZoomOut : ArcIcons.ZoomIn, "size-3.5"),
                new UIText(zoomed ? FormattableString.Invariant($"{scale:0.#}×") : "Inspect"),
            ],
        };

        var stage = new Div
        {
            Ref = _stageRef,
            TabIndex = 0,
            Style = FormattableString.Invariant($"width: {stageW:0.##}px; height: {stageH:0.##}px;"),
            Class = ArcSpecialParts.Cn(
                "relative overflow-hidden rounded-panel border border-border bg-surface-muted/40 select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                zoomed ? "cursor-zoom-out" : "cursor-zoom-in"),
            OnPointerEnter = _ =>
            {
                if (IsHoverZoomEnabled) _zoomed.Value = true;
            },
            OnPointerLeave = _ =>
            {
                if (IsHoverZoomEnabled)
                {
                    _zoomed.Value = false;
                    _focusNorm.Value = new Point(0.5f, 0.5f);
                }
            },
            OnPointerMove = HandlePointerMove,
            OnClick = _ => _zoomed.Value = !_zoomed.Peek(),
            OnKeyDown = e => HandleKeyDown(e, selected, images),
            Children =
            [
                art,
                zoomBadge,
                new Div { Class = "absolute left-3 top-1/2 -translate-y-1/2", Children = [prevBtn] },
                new Div { Class = "absolute right-3 top-1/2 -translate-y-1/2", Children = [nextBtn] },
                new Div
                {
                    Class = "absolute inset-x-3 bottom-3 flex items-center justify-between gap-2 rounded-control border border-border/70 bg-surface-raised/90 px-3 py-1.5 pointer-events-none",
                    Children =
                    [
                        new UIText(current.Title) { Class = "text-xs font-semibold text-foreground" },
                        new UIText(current.Description ?? "") { Class = "text-[11px] text-muted truncate" },
                    ],
                },
            ],
        };
        stage.Attributes["aria-label"] = Label;
        stage.Attributes["data-slot"] = "arc-product-gallery-stage";

        bool verticalThumbs = ThumbnailPlacement is ProductGalleryThumbnailPlacement.Start or ProductGalleryThumbnailPlacement.End;
        var thumbs = new Div
        {
            Class = verticalThumbs ? "flex flex-col gap-2" : "flex items-center gap-2",
        };
        thumbs.Attributes["data-slot"] = "arc-product-gallery-thumbs";

        for (int i = 0; i < images.Count; i++)
        {
            int idx = i;
            var img = images[i];
            bool active = i == selected;
            var thumbSurface = new PaintSurface((dc, rect) => PaintProductAngle(dc, rect, idx, img, 1.0f, new Point(0.5f, 0.5f), tokens))
            {
                Width = 76f,
                Height = 52f,
                Class = "block",
            };
            var thumbBtn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "overflow-hidden rounded-control border transition-all cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "border-accent ring-2 ring-accent/35 shadow-resting" : "border-border opacity-75 hover:opacity-100"),
                OnClick = _ => SelectIndex(idx, images),
                Children = [thumbSurface],
            };
            thumbBtn.Attributes["type"] = "button";
            thumbBtn.Attributes["aria-label"] = img.Title;
            thumbBtn.Attributes["aria-current"] = active ? "true" : "false";
            thumbBtn.Attributes["data-slot"] = "arc-product-gallery-thumb";
            thumbs.Children.Add(thumbBtn);
        }

        var layoutChildren = new NodeList(2);
        if (ThumbnailPlacement == ProductGalleryThumbnailPlacement.Start)
        {
            layoutChildren.Add(thumbs);
            layoutChildren.Add(stage);
        }
        else
        {
            layoutChildren.Add(stage);
            layoutChildren.Add(thumbs);
        }

        return ArcSpecialParts.Style(
            new Div
            {
                Class = verticalThumbs ? "inline-flex items-start gap-3" : "inline-flex flex-col items-center gap-3",
                Children = layoutChildren,
            },
            "arc-product-gallery",
            "inline-flex rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private static UIButton BuildArrowBtn(AwAUI.Svg.SvgDocument icon, string ariaLabel, string slot, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "flex size-8 items-center justify-center rounded-pill border border-border bg-surface-raised/90 text-foreground shadow-resting hover:bg-surface-raised transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = e =>
            {
                e.StopPropagation();
                onClick();
            },
            Children = [ArcSpecialParts.Glyph(icon, "size-4 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private void SelectIndex(int index, IReadOnlyList<ProductGalleryImage> images)
    {
        int clamped = Math.Clamp(index, 0, images.Count - 1);
        _selectedIndex.Value = clamped;
        _zoomed.Value = false;
        _focusNorm.Value = new Point(0.5f, 0.5f);
        OnSelectionChanged?.Invoke(clamped, images[clamped]);
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (_stageRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f) return;
        float nx = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0f, 1f);
        float ny = Math.Clamp((e.Position.Y - rect.Top) / rect.Height, 0f, 1f);
        _focusNorm.Value = new Point(nx, ny);
    }

    private void HandleKeyDown(KeyEvent e, int selected, IReadOnlyList<ProductGalleryImage> images)
    {
        if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal))
        {
            e.PreventDefault();
            SelectIndex((selected - 1 + images.Count) % images.Count, images);
        }
        else if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal))
        {
            e.PreventDefault();
            SelectIndex((selected + 1) % images.Count, images);
        }
        else if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            _zoomed.Value = false;
        }
    }

    private static void PaintProductAngle(DrawingContext dc, Rect rect, int idx, ProductGalleryImage img, float scale, Point focus, ArcDesignTokens tokens)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        Color accent = ArcSpecialParts.SeriesColor(tokens, idx, img.AccentColor);

        dc.Save();
        dc.ClipRect(rect);
        if (scale > 1.01f)
        {
            float fx = focus.X * rect.Width;
            float fy = focus.Y * rect.Height;
            dc.Translate(fx, fy);
            dc.Transform(System.Numerics.Matrix3x2.CreateScale(scale));
            dc.Translate(-fx, -fy);
        }

        // Studio cyclorama backdrop
        var backdrop = new RadialGradientBrush(
            new Point(rect.Width * 0.5f, rect.Height * 0.42f),
            rect.Width * 0.65f,
            [
                new GradientStop(0f, ArcSpecialParts.LerpColor(tokens.SurfaceRaised, accent, 0.14f)),
                new GradientStop(1f, tokens.SurfaceMuted),
            ]);
        dc.FillRect(rect, new Paint(backdrop));

        float cx = rect.Width * 0.5f;
        float cy = rect.Height * 0.46f;
        float unit = MathF.Min(rect.Width, rect.Height);

        // Contact shadow
        dc.FillEllipse(new Rect(cx - unit * 0.34f, cy + unit * 0.28f, unit * 0.68f, unit * 0.09f), ArcSpecialParts.WithAlpha(tokens.Foreground, 0.14f));

        // Distinct product silhouette per angle
        switch (idx % 5)
        {
            case 0: // Front profile hardware speaker/controller
            {
                var body = new Rect(cx - unit * 0.32f, cy - unit * 0.24f, unit * 0.64f, unit * 0.48f);
                var metal = new LinearGradientBrush(body.TopLeft, body.BottomRight, [new GradientStop(0f, tokens.SurfaceRaised), new GradientStop(1f, ArcSpecialParts.LerpColor(tokens.SurfaceMuted, accent, 0.28f))]);
                dc.FillRoundRect(new RoundRect(body, unit * 0.09f), new Paint(metal));
                dc.StrokeRoundRect(new RoundRect(body.Inflate(-0.5f), unit * 0.09f), tokens.BorderStrong, new Stroke(1.5f));
                ArcSpecialParts.DrawCircle(dc, cx - unit * 0.11f, cy, unit * 0.13f, ArcSpecialParts.WithAlpha(tokens.Foreground, 0.12f));
                ArcSpecialParts.StrokeCircle(dc, cx - unit * 0.11f, cy, unit * 0.13f, accent, new Stroke(2.2f));
                ArcSpecialParts.DrawCircle(dc, cx + unit * 0.15f, cy - unit * 0.06f, unit * 0.045f, accent);
                dc.FillRoundRect(new RoundRect(new Rect(cx + unit * 0.1f, cy + unit * 0.06f, unit * 0.12f, unit * 0.04f), 4f), tokens.BorderStrong);
                break;
            }
            case 1: // Side profile chamfer
            {
                var body = new Rect(cx - unit * 0.4f, cy - unit * 0.1f, unit * 0.8f, unit * 0.2f);
                var grad = new LinearGradientBrush(body.TopLeft, body.BottomLeft, [new GradientStop(0f, accent), new GradientStop(1f, tokens.Foreground)]);
                dc.FillRoundRect(new RoundRect(body, unit * 0.06f), new Paint(grad));
                dc.DrawLine(new Point(body.Left + 12f, body.Top + 4f), new Point(body.Right - 12f, body.Top + 4f), ArcSpecialParts.WithAlpha(tokens.Background, 0.65f), new Stroke(1.5f));
                break;
            }
            case 2: // Tactile rotary crown close-up
            {
                ArcSpecialParts.DrawCircle(dc, cx, cy, unit * 0.26f, ArcSpecialParts.WithAlpha(accent, 0.18f));
                ArcSpecialParts.StrokeCircle(dc, cx, cy, unit * 0.22f, accent, new Stroke(3f));
                ArcSpecialParts.DrawCircle(dc, cx, cy, unit * 0.15f, tokens.SurfaceRaised);
                ArcSpecialParts.StrokeCircle(dc, cx, cy, unit * 0.15f, tokens.BorderStrong, new Stroke(1.5f));
                dc.DrawLine(new Point(cx, cy - unit * 0.12f), new Point(cx, cy - unit * 0.03f), accent, new Stroke(2.5f, StrokeCap.Round));
                break;
            }
            case 3: // Micro-perforation acoustic mesh
            {
                var plate = new Rect(cx - unit * 0.34f, cy - unit * 0.22f, unit * 0.68f, unit * 0.44f);
                dc.FillRoundRect(new RoundRect(plate, unit * 0.07f), tokens.SurfaceRaised);
                dc.StrokeRoundRect(new RoundRect(plate.Inflate(-0.5f), unit * 0.07f), tokens.BorderStrong, new Stroke(1.2f));
                for (int r = 0; r < 5; r++)
                {
                    for (int c = 0; c < 8; c++)
                    {
                        float px = plate.Left + plate.Width * (0.14f + c * 0.103f);
                        float py = plate.Top + plate.Height * (0.2f + r * 0.15f);
                        ArcSpecialParts.DrawCircle(dc, px, py, MathF.Max(1.5f, unit * 0.015f), ArcSpecialParts.WithAlpha(accent, 0.65f));
                    }
                }
                break;
            }
            default: // In the box accessories
            {
                var dock = new Rect(cx - unit * 0.34f, cy - unit * 0.14f, unit * 0.32f, unit * 0.28f);
                dc.FillRoundRect(new RoundRect(dock, unit * 0.06f), tokens.SurfaceRaised);
                dc.StrokeRoundRect(new RoundRect(dock, unit * 0.06f), accent, new Stroke(1.5f));
                ArcSpecialParts.StrokeCircle(dc, cx + unit * 0.18f, cy, unit * 0.15f, tokens.Foreground, new Stroke(3f));
                ArcSpecialParts.StrokeCircle(dc, cx + unit * 0.18f, cy, unit * 0.10f, accent, new Stroke(2f));
                break;
            }
        }

        dc.Restore();
    }
}
