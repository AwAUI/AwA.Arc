using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One visual card placed on an <see cref="InfiniteMoodboard"/>.</summary>
public sealed class MoodboardItem
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Caption { get; set; }
    public double AspectRatio { get; set; } = 1.15;
    public Color? AccentColor { get; set; }
}

/// <summary>
/// Infinitely panning and zoomable editorial moodboard canvas: drag anywhere with momentum coasting,
/// zoom in or out with the wheel or controls, and click any tile to inspect its details.
/// </summary>
public sealed partial class InfiniteMoodboard : Component
{
    private static readonly IReadOnlyList<MoodboardItem> s_defaultItems =
    [
        new MoodboardItem { Id = "m1", Title = "Brutalist Concrete", Caption = "Architectural light study", AspectRatio = 0.85 },
        new MoodboardItem { Id = "m2", Title = "Warm Terracotta", Caption = "Ceramic glaze palette", AspectRatio = 1.32 },
        new MoodboardItem { Id = "m3", Title = "Mist Over Fjord", Caption = "Atmospheric depth reference", AspectRatio = 1.05 },
        new MoodboardItem { Id = "m4", Title = "Chromatic Prism", Caption = "Refractive glass refraction", AspectRatio = 1.42 },
        new MoodboardItem { Id = "m5", Title = "Botanical Shadow", Caption = "High-contrast foliage", AspectRatio = 0.78 },
        new MoodboardItem { Id = "m6", Title = "Anodized Surface", Caption = "Industrial finish macro", AspectRatio = 1.22 },
        new MoodboardItem { Id = "m7", Title = "Dune Geometry", Caption = "Organic wind ripples", AspectRatio = 1.36 },
        new MoodboardItem { Id = "m8", Title = "Cobalt Ceramic", Caption = "Sculptural vessel form", AspectRatio = 0.92 },
    ];

    private readonly Ref<Element> _viewportRef = new();
    private readonly Ref<Element> _boardRef = new();
    private readonly State<double> _zoom = new(1.0);
    private readonly State<int> _selectedIndex = new(-1);

    private Point _camVal = new(0f, 0f);
    private float _velX;
    private float _velY;
    private bool _dragging;
    private bool _dragMoved;
    private long _dragPointerId = -1;
    private Point _lastPointer;
    private IDisposable? _coastTimer;

    public IReadOnlyList<MoodboardItem>? Items { get; set; }
    public float CellWidth { get; set; } = 152f;
    public float CellHeight { get; set; } = 136f;
    public float Gap { get; set; } = 18f;
    public double Friction { get; set; } = 0.91;
    public bool IsZoomEnabled { get; set; } = true;
    public bool ShowCaptions { get; set; } = true;
    public string Label { get; set; } = "Infinite moodboard";
    public Action<MoodboardItem, int>? OnItemInvoked { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _coastTimer?.Dispose();
        _coastTimer = null;
    }

    protected override Node Build()
    {
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        double zoom = Math.Clamp(_zoom.Value, 0.65, 1.8);
        int selected = _selectedIndex.Value;

        const float viewW = 560f;
        const float viewH = 336f;
        float pitchX = Math.Clamp(CellWidth, 96f, 220f) + Math.Clamp(Gap, 8f, 36f);
        float pitchY = Math.Clamp(CellHeight, 88f, 200f) + Math.Clamp(Gap, 8f, 36f);

        var surface = new DrawingSurface(PaintBoardSurface)
        {
            Ref = _boardRef,
            Width = viewW,
            Height = viewH,
            Class = "block w-full",
            Style = FormattableString.Invariant($"height: {viewH:0.##}px;"),
        };

        var overlayChildren = new NodeList(3);
        overlayChildren.Add(surface);

        // Top-right HUD controls
        var hudChildren = new NodeList(3);
        if (IsZoomEnabled)
        {
            hudChildren.Add(BuildHudBtn(ArcIcons.ZoomOut, "Zoom out", () => SetZoom(zoom - 0.15)));
            hudChildren.Add(new UIText(FormattableString.Invariant($"{Math.Round(zoom * 100):0}%"))
            {
                Class = "text-[11px] font-medium tabular-nums text-foreground px-1",
            });
            hudChildren.Add(BuildHudBtn(ArcIcons.ZoomIn, "Zoom in", () => SetZoom(zoom + 0.15)));
        }
        hudChildren.Add(BuildHudBtn(ArcIcons.RotateCcw, "Reset view", ResetView));

        var hud = new Div
        {
            Class = "absolute top-3 right-3 flex items-center gap-1 rounded-pill border border-border bg-surface-raised/90 px-2 py-1 shadow-raised",
            Children = hudChildren,
        };
        hud.Attributes["data-slot"] = "arc-infinite-moodboard-controls";
        overlayChildren.Add(hud);

        if (ShowCaptions && selected >= 0 && selected < items.Count)
        {
            var item = items[selected];
            var detail = new Div
            {
                Class = "absolute bottom-3 left-3 right-3 flex items-center justify-between gap-3 rounded-panel border border-border-strong bg-surface-raised/95 px-3.5 py-2.5 shadow-floating",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new UIText(item.Title) { Class = "text-xs font-semibold text-foreground truncate" },
                            new UIText(item.Caption ?? "Moodboard reference") { Class = "text-[11px] text-muted truncate" },
                        ],
                    },
                    BuildHudBtn(ArcIcons.X, "Close detail", () => _selectedIndex.Value = -1),
                ],
            };
            detail.Attributes["data-slot"] = "arc-infinite-moodboard-detail";
            overlayChildren.Add(detail);
        }

        var viewport = new Div
        {
            Ref = _viewportRef,
            TabIndex = 0,
            Style = FormattableString.Invariant($"width: {viewW:0.##}px; height: {viewH:0.##}px;"),
            Class = "relative overflow-hidden rounded-panel border border-border bg-surface-muted/40 cursor-grab select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnPointerDown = HandlePointerDown,
            OnPointerMove = e => HandlePointerMove(e, (float)zoom),
            OnPointerUp = e => HandlePointerUp(e, items, (float)zoom, pitchX, pitchY),
            OnPointerCancel = e => HandlePointerUp(e, items, (float)zoom, pitchX, pitchY),
            OnWheel = e => HandleWheel(e, zoom),
            OnKeyDown = HandleKeyDown,
            Children = overlayChildren,
        };
        viewport.Attributes["aria-label"] = Label;
        viewport.Attributes["data-slot"] = "arc-infinite-moodboard-viewport";

        return ArcSpecialParts.Style(
            viewport,
            "arc-infinite-moodboard",
            "relative inline-flex shadow-resting",
            Class,
            Rest);
    }

    private static UIButton BuildHudBtn(AwAUI.Svg.SvgDocument glyph, string ariaLabel, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "flex size-6 items-center justify-center rounded-pill text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnPointerDown = e => e.StopPropagation(),
            OnClick = e =>
            {
                e.StopPropagation();
                onClick();
            },
            Children = [ArcSpecialParts.Glyph(glyph, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        return btn;
    }

    private void InvalidateBoard() => (_boardRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void SetZoom(double next)
    {
        _zoom.Value = Math.Clamp(next, 0.65, 1.8);
        InvalidateBoard();
    }

    private void ResetView()
    {
        _coastTimer?.Dispose();
        _coastTimer = null;
        _velX = 0;
        _velY = 0;
        _camVal = new Point(0f, 0f);
        _zoom.Value = 1.0;
        _selectedIndex.Value = -1;
        InvalidateBoard();
    }

    private void HandlePointerDown(PointerEvent e)
    {
        _coastTimer?.Dispose();
        _coastTimer = null;
        _dragging = true;
        _dragMoved = false;
        _dragPointerId = e.PointerId;
        _lastPointer = e.Position;
        _velX = 0;
        _velY = 0;
    }

    private void HandlePointerMove(PointerEvent e, float zoom)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        float dx = (e.Position.X - _lastPointer.X) / zoom;
        float dy = (e.Position.Y - _lastPointer.Y) / zoom;
        if (MathF.Abs(dx) > 2f || MathF.Abs(dy) > 2f) _dragMoved = true;
        _lastPointer = e.Position;
        _velX = dx;
        _velY = dy;
        _camVal = new Point(_camVal.X - dx, _camVal.Y - dy);
        InvalidateBoard();
    }

    private void HandlePointerUp(PointerEvent e, IReadOnlyList<MoodboardItem> items, float zoom, float pitchX, float pitchY)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        _dragging = false;
        _dragPointerId = -1;

        if (!_dragMoved && _viewportRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            float localX = e.Position.X - rect.Left - rect.Width * 0.5f;
            float localY = e.Position.Y - rect.Top - rect.Height * 0.5f;
            float worldX = _camVal.X + localX / zoom;
            float worldY = _camVal.Y + localY / zoom;
            int gx = (int)Math.Floor(worldX / pitchX);
            int gy = (int)Math.Floor(worldY / pitchY);
            int idx = CellItemIndex(gx, gy, items.Count);
            _selectedIndex.Value = idx;
            OnItemInvoked?.Invoke(items[idx], idx);
            return;
        }

        if (Root?.Clock is not null && (MathF.Abs(_velX) > 0.6f || MathF.Abs(_velY) > 0.6f))
        {
            ScheduleCoast();
        }
    }

    private void HandleWheel(WheelEvent e, double zoom)
    {
        e.PreventDefault();
        if (IsZoomEnabled && (e.Modifiers & KeyModifiers.Control) != 0)
        {
            SetZoom(zoom - e.DeltaY * 0.002);
        }
        else
        {
            _camVal = new Point(_camVal.X + e.DeltaX / (float)zoom, _camVal.Y + e.DeltaY / (float)zoom);
            InvalidateBoard();
        }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        const float step = 48f;
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            _selectedIndex.Value = -1;
            InvalidateBoard();
            return;
        }
        Point? delta = e.Key switch
        {
            "ArrowLeft" => new Point(-step, 0f),
            "ArrowRight" => new Point(step, 0f),
            "ArrowUp" => new Point(0f, -step),
            "ArrowDown" => new Point(0f, step),
            _ => null,
        };
        if (delta.HasValue)
        {
            e.PreventDefault();
            _camVal = new Point(_camVal.X + delta.Value.X, _camVal.Y + delta.Value.Y);
            InvalidateBoard();
        }
    }

    private void ScheduleCoast()
    {
        double friction = Math.Clamp(Friction, 0.78, 0.97);
        _coastTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _velX = (float)(_velX * friction);
            _velY = (float)(_velY * friction);
            _camVal = new Point(_camVal.X - _velX, _camVal.Y - _velY);
            InvalidateBoard();
            if (MathF.Abs(_velX) > 0.25f || MathF.Abs(_velY) > 0.25f) ScheduleCoast();
            else _coastTimer = null;
        });
    }

    private void PaintBoardSurface(DrawingSurfacePaintContext ctx)
    {
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        float zoom = (float)Math.Clamp(_zoom.Peek(), 0.65, 1.8);
        float pitchX = Math.Clamp(CellWidth, 96f, 220f) + Math.Clamp(Gap, 8f, 36f);
        float pitchY = Math.Clamp(CellHeight, 88f, 200f) + Math.Clamp(Gap, 8f, 36f);
        PaintBoard(ctx.DrawingContext, ctx.ContentBox, items, _camVal, zoom, pitchX, pitchY, _selectedIndex.Peek(), ArcThemeManager.Tokens);
    }

    private static int CellItemIndex(int gx, int gy, int count)
    {
        unchecked
        {
            int h = gx * 73856093 ^ gy * 19349663;
            return ((h % count) + count) % count;
        }
    }

    private static void PaintBoard(
        DrawingContext dc,
        Rect rect,
        IReadOnlyList<MoodboardItem> items,
        Point cam,
        float zoom,
        float pitchX,
        float pitchY,
        int selected,
        ArcDesignTokens tokens)
    {
        if (rect.Width <= 0 || rect.Height <= 0 || items.Count == 0) return;

        float halfW = (rect.Width * 0.5f) / zoom;
        float halfH = (rect.Height * 0.5f) / zoom;
        int minX = (int)Math.Floor((cam.X - halfW) / pitchX) - 1;
        int maxX = (int)Math.Ceiling((cam.X + halfW) / pitchX) + 1;
        int minY = (int)Math.Floor((cam.Y - halfH) / pitchY) - 1;
        int maxY = (int)Math.Ceiling((cam.Y + halfH) / pitchY) + 1;

        for (int gy = minY; gy <= maxY; gy++)
        {
            for (int gx = minX; gx <= maxX; gx++)
            {
                int idx = CellItemIndex(gx, gy, items.Count);
                var item = items[idx];
                float staggerY = (gx & 1) != 0 ? pitchY * 0.34f : 0f;
                float worldX = gx * pitchX + 10f;
                float worldY = gy * pitchY + staggerY + 10f;
                float cardW = (pitchX - 20f);
                float ratio = (float)Math.Clamp(item.AspectRatio > 0 ? item.AspectRatio : 1.15, 0.72, 1.48);
                float cardH = Math.Clamp(cardW / ratio, 78f, pitchY - 18f);

                float sx = (worldX - cam.X) * zoom + rect.Width * 0.5f;
                float sy = (worldY - cam.Y) * zoom + rect.Height * 0.5f;
                float sw = cardW * zoom;
                float sh = cardH * zoom;
                if (sx + sw < -10f || sx > rect.Width + 10f || sy + sh < -10f || sy > rect.Height + 10f) continue;

                var cardRect = new Rect(sx, sy, sw, sh);
                Color c1 = ArcSpecialParts.SeriesColor(tokens, idx, item.AccentColor);
                Color c2 = ArcSpecialParts.SeriesColor(tokens, idx + 3);
                var grad = new LinearGradientBrush(
                    cardRect.TopLeft,
                    cardRect.BottomRight,
                    [new GradientStop(0f, c1), new GradientStop(1f, c2)]);

                dc.FillRoundRect(new RoundRect(cardRect.Offset(0f, 3f), 12f), ArcSpecialParts.WithAlpha(tokens.Foreground, 0.1f));
                dc.FillRoundRect(new RoundRect(cardRect, 12f), new Paint(grad));

                dc.Save();
                dc.ClipRoundRect(new RoundRect(cardRect, 12f));
                ArcSpecialParts.DrawCircle(dc, sx + sw * 0.32f, sy + sh * 0.35f, sh * 0.32f, ArcSpecialParts.WithAlpha(tokens.Background, 0.22f));
                dc.FillRect(new Rect(sx + sw * 0.1f, sy + sh - 16f * zoom, sw * 0.52f, 4f * zoom), ArcSpecialParts.WithAlpha(tokens.Background, 0.55f));
                dc.Restore();

                bool isSelected = idx == selected;
                dc.StrokeRoundRect(
                    new RoundRect(cardRect.Inflate(-0.5f), 12f),
                    isSelected ? tokens.Accent : ArcSpecialParts.WithAlpha(tokens.Background, 0.45f),
                    new Stroke(isSelected ? 2f : 1f));
            }
        }
    }
}
