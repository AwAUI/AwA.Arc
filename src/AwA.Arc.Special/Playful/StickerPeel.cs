using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special;

/// <summary>Silhouette shape of a sticker inside <see cref="StickerPeel"/>.</summary>
public enum StickerPeelShape
{
    Badge,
    Pill,
    Circle,
}

/// <summary>Normalized board coordinates and rotation of a placed sticker.</summary>
public readonly record struct StickerPlacement(double X, double Y, double AngleDeg);

/// <summary>One peelable sticker definition on a <see cref="StickerPeel"/> board.</summary>
public sealed record StickerPeelItem(
    string Id,
    string Label,
    string Tagline,
    StickerPeelShape Shape = StickerPeelShape.Badge,
    double InitialX = 0.2,
    double InitialY = 0.25,
    double InitialAngle = -4.0,
    Color? Accent = null);

/// <summary>
/// Playful peel-and-stick sticker board: hover lifts a glossy corner fold, dragging peels the sticker
/// off its backing paper with a lifted drop shadow, and dropping sticks it down at the new spot.
/// </summary>
public sealed partial class StickerPeel : Component
{
    private static readonly IReadOnlyList<StickerPeelItem> s_defaultStickers =
    [
        new("arc-spark", "ARC UI", "60fps Springs", StickerPeelShape.Badge, 0.16, 0.24, -6.0),
        new("ship-it", "SHIP IT", "v1.0 Ready", StickerPeelShape.Pill, 0.54, 0.20, 4.5),
        new("zero-alloc", "AOT", "Trimmed", StickerPeelShape.Circle, 0.34, 0.56, -3.0),
        new("crafted", "CRAFTED", "Hand-tuned", StickerPeelShape.Badge, 0.68, 0.54, 7.0),
    ];

    private readonly State<Dictionary<string, StickerPlacement>> _positions = new(() => new Dictionary<string, StickerPlacement>(StringComparer.Ordinal));
    private readonly State<string?> _hoveredId = new((string?)null);
    private readonly State<string?> _draggingId = new((string?)null);
    private readonly Ref<Element> _boardRef = new();

    private bool _seeded;

    public string Label { get; set; } = "Sticker board";
    public IReadOnlyList<StickerPeelItem>? Stickers { get; set; }
    public Action<IReadOnlyDictionary<string, StickerPlacement>>? OnPositionsChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private Dictionary<string, StickerPlacement> ResolvePositions(IReadOnlyList<StickerPeelItem> items)
    {
        var cur = _positions.Value;
        if (cur.Count > 0) return cur;
        var dict = new Dictionary<string, StickerPlacement>(StringComparer.Ordinal);
        for (int i = 0; i < items.Count; i++)
        {
            var s = items[i];
            dict[s.Id] = new StickerPlacement(s.InitialX, s.InitialY, s.InitialAngle);
        }
        return dict;
    }

    protected override void OnMount()
    {
        if (!_seeded)
        {
            _seeded = true;
            var items = Stickers is { Count: > 0 } ? Stickers : s_defaultStickers;
            var dict = new Dictionary<string, StickerPlacement>(StringComparer.Ordinal);
            for (int i = 0; i < items.Count; i++)
            {
                var s = items[i];
                dict[s.Id] = new StickerPlacement(s.InitialX, s.InitialY, s.InitialAngle);
            }
            _positions.Value = dict;
        }
    }

    private void ResetBoard(IReadOnlyList<StickerPeelItem> items)
    {
        var dict = new Dictionary<string, StickerPlacement>(StringComparer.Ordinal);
        for (int i = 0; i < items.Count; i++)
        {
            var s = items[i];
            dict[s.Id] = new StickerPlacement(s.InitialX, s.InitialY, s.InitialAngle);
        }
        _positions.Value = dict;
        OnPositionsChanged?.Invoke(dict);
    }

    private void UpdateDrag(PointerEvent e)
    {
        string? dragId = _draggingId.Peek();
        if (dragId is null || _boardRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        double nx = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.1, 0.88);
        double ny = Math.Clamp((e.Position.Y - rect.Top) / rect.Height, 0.14, 0.84);
        var next = new Dictionary<string, StickerPlacement>(_positions.Peek(), StringComparer.Ordinal);
        double angle = next.TryGetValue(dragId, out var prev) ? prev.AngleDeg : 0.0;
        next[dragId] = new StickerPlacement(nx, ny, angle);
        _positions.Value = next;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var items = Stickers is { Count: > 0 } ? Stickers : s_defaultStickers;
        var positions = ResolvePositions(items);
        string? hovered = _hoveredId.Value;
        string? dragging = _draggingId.Value;

        const float boardW = 480f;
        const float boardH = 240f;

        // Subtle dotted backing paper canvas
        var backdrop = new PaintSurface((dc, rect) =>
        {
            var dotCol = ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.45f);
            for (float x = 16f; x < rect.Width; x += 20f)
            {
                for (float y = 16f; y < rect.Height; y += 20f)
                {
                    ArcSpecialParts.DrawCircle(dc, x, y, 1.1f, dotCol);
                }
            }
        })
        {
            Width = boardW,
            Height = boardH,
            Class = "pointer-events-none absolute inset-0 h-full w-full",
        };

        var boardChildren = new NodeList(items.Count + 1) { backdrop };
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var pos = positions.TryGetValue(item.Id, out var p)
                ? p
                : new StickerPlacement(item.InitialX, item.InitialY, item.InitialAngle);
            bool isDrag = string.Equals(dragging, item.Id, StringComparison.Ordinal);
            bool isHover = string.Equals(hovered, item.Id, StringComparison.Ordinal);
            var tint = ArcSpecialParts.SeriesColor(tokens, i, item.Accent);

            string shapeCls = item.Shape switch
            {
                StickerPeelShape.Circle => "size-20 rounded-pill flex-col justify-center text-center",
                StickerPeelShape.Pill => "rounded-pill px-4 py-2 flex-row items-center gap-2",
                _ => "rounded-panel px-4 py-2.5 flex-col items-start",
            };

            float cornerSize = isDrag ? 18f : (isHover ? 12f : 0f);
            var cornerCanvas = new PaintSurface((dc, rect) =>
            {
                if (cornerSize <= 0.5f) return;
                float x1 = rect.Width;
                float y1 = rect.Height;
                float x0 = x1 - cornerSize;
                float y0 = y1 - cornerSize;
                var back = new PathBuilder();
                back.MoveTo(x0, y1);
                back.LineTo(x1, y0);
                back.LineTo(x1, y1);
                back.Close();
                dc.FillPath(back.ToPath(), tokens.SurfaceMuted);

                var fold = new PathBuilder();
                fold.MoveTo(x0, y1);
                fold.LineTo(x1, y0);
                fold.LineTo(x0 + 2f, y0 + 2f);
                fold.Close();
                dc.FillPath(fold.ToPath(), ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, 0.92f));
            })
            {
                Width = 96f,
                Height = 64f,
                Class = "pointer-events-none absolute inset-0 h-full w-full",
            };

            double scale = isDrag ? 1.09 : (isHover ? 1.04 : 1.0);
            double rot = isDrag ? pos.AngleDeg * 0.35 : pos.AngleDeg;
            string style = FormattableString.Invariant(
                $"left: {pos.X * 100.0:0.#}%; top: {pos.Y * 100.0:0.#}%; background: {ArcSpecialParts.CssColor(tint)}; transform: translate(-50%, -50%) rotate({rot:0.#}deg) scale({scale:0.##});");

            var sticker = new Div
            {
                Key = item.Id,
                Class = ArcSpecialParts.Cn(
                    "absolute flex overflow-hidden border-2 border-surface-raised text-accent-foreground select-none transition-shadow",
                    shapeCls,
                    isDrag ? "z-20 shadow-floating cursor-grabbing" : "z-10 shadow-raised cursor-grab"),
                Style = style,
                OnPointerEnter = _ => _hoveredId.Value = item.Id,
                OnPointerLeave = _ =>
                {
                    if (string.Equals(_hoveredId.Peek(), item.Id, StringComparison.Ordinal)) _hoveredId.Value = null;
                },
                OnPointerDown = e =>
                {
                    e.StopPropagation();
                    _draggingId.Value = item.Id;
                },
                Children =
                [
                    new UIText(item.Label) { Class = "text-xs font-extrabold tracking-wide" },
                    new UIText(item.Tagline) { Class = "text-[10px] opacity-90" },
                    cornerCanvas,
                ],
            };
            sticker.Attributes["data-slot"] = "arc-sticker-peel-item";
            sticker.Attributes["data-peeling"] = isDrag ? "true" : "false";
            boardChildren.Add(sticker);
        }

        var board = new Div
        {
            Ref = _boardRef,
            Class = "relative w-full overflow-hidden rounded-panel border border-border-subtle bg-surface-muted/45 select-none",
            Style = FormattableString.Invariant($"height: {boardH:0}px;"),
            OnPointerMove = e =>
            {
                if (_draggingId.Peek() is not null) UpdateDrag(e);
            },
            OnPointerUp = _ =>
            {
                if (_draggingId.Peek() is not null)
                {
                    _draggingId.Value = null;
                    OnPositionsChanged?.Invoke(_positions.Peek());
                }
            },
            OnPointerLeave = _ =>
            {
                if (_draggingId.Peek() is not null)
                {
                    _draggingId.Value = null;
                    OnPositionsChanged?.Invoke(_positions.Peek());
                }
            },
            Children = boardChildren,
        };
        board.Attributes["data-slot"] = "arc-sticker-peel-board";

        var resetBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-control border border-border bg-surface px-2.5 py-1 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => ResetBoard(items),
            Children = [ArcSpecialParts.Glyph(ArcIcons.RotateCcw, "size-3"), new UIText("Reset")],
        };
        resetBtn.Attributes["type"] = "button";
        resetBtn.Attributes["data-slot"] = "arc-sticker-peel-reset";

        return ArcSpecialParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col",
                                Children =
                                [
                                    new UIText(Label) { Class = "text-sm font-semibold text-foreground" },
                                    new UIText("Hover a sticker to lift a corner, drag to peel and restick anywhere.") { Class = "text-xs text-muted" },
                                ],
                            },
                            resetBtn,
                        ],
                    },
                    board,
                ],
            },
            "arc-sticker-peel",
            "flex w-full max-w-xl flex-col gap-3 rounded-surface border border-border bg-surface p-4 text-foreground shadow-resting",
            Class,
            Rest);
    }
}
