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

/// <summary>Active drawing tool for <see cref="CursorTrailDraw"/>.</summary>
public enum CursorTrailDrawTool
{
    Pen,
    Laser,
}

/// <summary>Recognized or freehand geometry type on a <see cref="CursorTrailDraw"/> board.</summary>
public enum CursorTrailDrawShape
{
    Stroke,
    Line,
    Circle,
    Ellipse,
    Rectangle,
    Square,
    Triangle,
    Quad,
}

/// <summary>Reason the items on a <see cref="CursorTrailDraw"/> board changed.</summary>
public enum CursorTrailDrawChange
{
    Added,
    Snapped,
    KeptAsDrawn,
    Undone,
    Cleared,
}

/// <summary>One committed stroke or snapped geometric shape on <see cref="CursorTrailDraw"/>.</summary>
public sealed record CursorTrailDrawItem(
    string Id,
    CursorTrailDrawShape Shape,
    string InkId,
    double Width,
    IReadOnlyList<Point> Points);

/// <summary>Ink swatch definition for <see cref="CursorTrailDraw"/>.</summary>
public sealed record CursorTrailDrawInk(string Id, string Label, Color? Color = null);

/// <summary>
/// Interactive sketch whiteboard with smooth freehand ink, fading laser pointer trail,
/// automatic rough-shape snapping (circle, rectangle, line) with keep-as-drawn revert, and undo/clear controls.
/// </summary>
public sealed partial class CursorTrailDraw : Component
{
    private static readonly TimeSpan s_laserTick = TimeSpan.FromMilliseconds(33);
    private static readonly CursorTrailDrawInk[] s_defaultInks =
    [
        new("ink", "Ink"),
        new("accent", "Accent"),
        new("red", "Crimson"),
    ];

    private sealed class LaserPoint
    {
        public Point Pos;
        public double Age;
    }

    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<CursorTrailDrawTool> _tool = new(CursorTrailDrawTool.Pen);
    private readonly State<string> _inkId = new("accent");
    private readonly State<bool> _snapEnabled = new(true);
    private readonly State<int> _itemsVersion = new(0);
    private readonly State<string?> _snapNotice = new((string?)null);

    private readonly List<CursorTrailDrawItem> _items = [];
    private readonly List<LaserPoint> _laserTrail = [];
    private List<Point>? _activeStroke;
    private CursorTrailDrawItem? _lastRawBeforeSnap;
    private long _activePointerId = -1;
    private bool _seeded;
    private IDisposable? _laserTimer;

    /// <summary>Canvas width in logical pixels (default 440).</summary>
    public float Width { get; set; } = 440f;

    /// <summary>Canvas height in logical pixels (default 250).</summary>
    public float Height { get; set; } = 250f;

    /// <summary>Optional controlled active tool.</summary>
    public CursorTrailDrawTool? Tool { get; set; }

    /// <summary>Optional controlled ink id.</summary>
    public string? SelectedInkId { get; set; }

    /// <summary>Optional controlled shape-snapping toggle.</summary>
    public bool? IsSnapEnabled { get; set; }

    /// <summary>Base pen stroke width in logical pixels (default 3.2).</summary>
    public double PenSize { get; set; } = 3.2;

    /// <summary>How long laser trails linger before fading out (default 900ms).</summary>
    public TimeSpan LaserFade { get; set; } = TimeSpan.FromMilliseconds(900);

    /// <summary>Accessible name of the drawing board.</summary>
    public string Label { get; set; } = "Sketch board";

    /// <summary>Helper hint displayed beneath the canvas.</summary>
    public string Hint { get; set; } = "Draw freehand or sketch a rough circle, box, or line to snap";

    /// <summary>Available ink swatches; defaults to Ink, Accent, and Crimson.</summary>
    public IReadOnlyList<CursorTrailDrawInk>? Inks { get; set; }

    /// <summary>Invoked whenever strokes are added, snapped, reverted, undone, or cleared.</summary>
    public Action<CursorTrailDrawChange, CursorTrailDrawItem?, IReadOnlyList<CursorTrailDrawItem>>? OnItemsChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _laserTimer?.Dispose();
        _laserTimer = null;
    }

    protected override Node Build()
    {
        _ = _itemsVersion.Value;
        var tool = Tool ?? _tool.Value;
        string inkId = SelectedInkId ?? _inkId.Value;
        bool snap = IsSnapEnabled ?? _snapEnabled.Value;
        string? snapNotice = _snapNotice.Value;

        var tokens = ArcThemeManager.Tokens;
        var inks = Inks is { Count: > 0 } custom ? custom : s_defaultInks;
        float canvasW = MathF.Max(200f, Width);
        float canvasH = MathF.Max(140f, Height);

        if (!_seeded)
        {
            _seeded = true;
            SeedSampleSketch(canvasW, canvasH);
        }

        if (_laserTrail.Count > 0) EnsureLaserTimer();

        var surface = new DrawingSurface(ctx => PaintBoard(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, Inks is { Count: > 0 } cInks ? cInks : s_defaultInks))
        {
            Ref = _surfaceRef,
            Width = canvasW,
            Height = canvasH,
            AriaLabel = Label,
            Class = "block cursor-crosshair select-none",
            Style = FormattableString.Invariant($"width:{canvasW:0}px;height:{canvasH:0}px;"),
            OnPointerDown = e => HandlePointerDown(e, tool),
            OnPointerMove = e => HandlePointerMove(e, tool),
            OnPointerUp = e => HandlePointerUp(e, tool, inkId, snap),
            OnPointerCancel = e => HandlePointerUp(e, tool, inkId, snap),
        };
        surface.Attributes["data-slot"] = "arc-cursor-trail-draw-canvas";

        var stageChildren = new NodeList { surface };
        if (!string.IsNullOrEmpty(snapNotice) && _lastRawBeforeSnap is not null)
        {
            var keepBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-raised px-3 py-1 text-xs font-medium text-foreground shadow-raised hover:bg-surface-muted transition-colors cursor-pointer",
                OnClick = _ => KeepLastAsDrawn(),
                Children =
                [
                    new UIText(snapNotice),
                    new Span("Keep as drawn") { Class = "text-accent font-semibold" },
                ],
            };
            keepBtn.Attributes["type"] = "button";
            keepBtn.Attributes["data-slot"] = "arc-cursor-trail-draw-keep";

            stageChildren.Add(new Div
            {
                Class = "absolute bottom-2.5 left-1/2 -translate-x-1/2",
                Children = [keepBtn],
            });
        }

        var canvasFrame = new Div
        {
            Class = "relative overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Style = FormattableString.Invariant($"width:{canvasW:0}px;"),
            Children = stageChildren,
        };

        // Toolbar
        var penBtn = BuildToolButton("Pen", "arc-cursor-trail-draw-pen", ArcIcons.PenLine, tool == CursorTrailDrawTool.Pen, () => _tool.Value = CursorTrailDrawTool.Pen);
        var laserBtn = BuildToolButton("Laser", "arc-cursor-trail-draw-laser", ArcIcons.Highlighter, tool == CursorTrailDrawTool.Laser, () => _tool.Value = CursorTrailDrawTool.Laser);

        var snapBtn = new UIButton
        {
            AriaLabel = "Toggle shape snapping",
            Class = ArcSpecialParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-pill border px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                snap
                    ? "border-accent bg-accent-subtle text-accent"
                    : "border-border bg-surface text-secondary hover:bg-surface-muted"),
            OnClick = _ => _snapEnabled.Value = !snap,
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-3.5 pointer-events-none"),
                new UIText("Snap"),
            ],
        };
        snapBtn.Attributes["type"] = "button";
        snapBtn.Attributes["data-slot"] = "arc-cursor-trail-draw-snap";

        var swatches = new NodeList();
        for (int i = 0; i < inks.Count; i++)
        {
            var swatch = inks[i];
            bool active = string.Equals(inkId, swatch.Id, StringComparison.Ordinal);
            Color c = ResolveInkColor(swatch.Id, inks, tokens);
            var swBtn = new UIButton
            {
                Key = swatch.Id,
                AriaLabel = swatch.Label,
                Class = ArcSpecialParts.Cn(
                    "inline-flex size-6 items-center justify-center rounded-pill border transition-transform cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "scale-110 border-foreground ring-2 ring-focus-ring" : "border-border hover:scale-105"),
                OnClick = _ => _inkId.Value = swatch.Id,
                Children =
                [
                    new Div
                    {
                        Class = "size-3.5 rounded-pill",
                        Style = FormattableString.Invariant($"background-color:{ArcSpecialParts.CssColor(c)};"),
                    },
                ],
            };
            swBtn.Attributes["type"] = "button";
            swBtn.Attributes["data-slot"] = "arc-cursor-trail-draw-ink";
            swatches.Add(swBtn);
        }

        var undoBtn = new UIButton
        {
            AriaLabel = "Undo stroke",
            Disabled = _items.Count == 0,
            Class = "inline-flex size-8 items-center justify-center rounded-pill border border-border bg-surface text-foreground hover:bg-surface-muted disabled:opacity-40 disabled:pointer-events-none cursor-pointer",
            OnClick = _ => Undo(),
            Children = [ArcSpecialParts.Glyph(ArcIcons.Undo2, "size-3.5 pointer-events-none")],
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["data-slot"] = "arc-cursor-trail-draw-undo";

        var clearBtn = new UIButton
        {
            AriaLabel = "Clear board",
            Disabled = _items.Count == 0,
            Class = "inline-flex size-8 items-center justify-center rounded-pill border border-border bg-surface text-foreground hover:bg-danger-subtle hover:text-danger disabled:opacity-40 disabled:pointer-events-none cursor-pointer",
            OnClick = _ => Clear(),
            Children = [ArcSpecialParts.Glyph(ArcIcons.Trash2, "size-3.5 pointer-events-none")],
        };
        clearBtn.Attributes["type"] = "button";
        clearBtn.Attributes["data-slot"] = "arc-cursor-trail-draw-clear";

        var toolbar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Style = FormattableString.Invariant($"width:{canvasW:0}px;"),
            Children =
            [
                new Div { Class = "flex items-center gap-1.5", Children = [penBtn, laserBtn, snapBtn] },
                new Div { Class = "flex items-center gap-1.5", Children = [.. swatches] },
                new Div { Class = "flex items-center gap-1.5", Children = [undoBtn, clearBtn] },
            ],
        };

        var footer = new Div
        {
            Class = "flex items-center justify-between text-xs text-muted",
            Style = FormattableString.Invariant($"width:{canvasW:0}px;"),
            Children =
            [
                new UIText(Hint) { Class = "truncate" },
                new UIText(FormattableString.Invariant($"{_items.Count} {(_items.Count == 1 ? "mark" : "marks")}"))
                {
                    Class = "shrink-0 tabular-nums",
                },
            ],
        };

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = Label,
            Children = [toolbar, canvasFrame, footer],
        };
        return ArcSpecialParts.Style(
            root,
            "arc-cursor-trail-draw",
            "inline-flex flex-col gap-2.5 rounded-surface border border-border bg-surface-raised p-3.5 text-foreground shadow-raised",
            Class,
            Rest);
    }

    private static UIButton BuildToolButton(string text, string slot, AwAUI.Svg.SvgDocument icon, bool active, Action onClick)
    {
        var btn = new UIButton
        {
            Class = ArcSpecialParts.Cn(
                "inline-flex h-8 items-center gap-1.5 rounded-pill px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                active ? "bg-foreground text-background" : "border border-border bg-surface text-secondary hover:bg-surface-muted"),
            OnClick = _ => onClick(),
            Children = [ArcSpecialParts.Glyph(icon, "size-3.5 pointer-events-none"), new UIText(text)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private void SeedSampleSketch(float w, float h)
    {
        // A clean snapped circle on the left and an inviting freehand arc across the center
        var circlePts = BuildCirclePoints(w * 0.28f, h * 0.50f, MathF.Min(w, h) * 0.24f, 36);
        _items.Add(new CursorTrailDrawItem(ArcSpecialParts.NextId("draw"), CursorTrailDrawShape.Circle, "accent", PenSize, circlePts));

        var curve = new List<Point>(18);
        for (int i = 0; i < 18; i++)
        {
            float t = i / 17f;
            float x = w * (0.48f + t * 0.36f);
            float y = h * (0.58f - 0.24f * MathF.Sin(t * MathF.PI) + 0.06f * MathF.Sin(t * MathF.PI * 2.5f));
            curve.Add(new Point(x, y));
        }
        _items.Add(new CursorTrailDrawItem(ArcSpecialParts.NextId("draw"), CursorTrailDrawShape.Stroke, "ink", PenSize, curve));
    }

    private void Undo()
    {
        if (_items.Count == 0) return;
        var removed = _items[^1];
        _items.RemoveAt(_items.Count - 1);
        _lastRawBeforeSnap = null;
        _snapNotice.Value = null;
        _itemsVersion.Update(v => v + 1);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        OnItemsChanged?.Invoke(CursorTrailDrawChange.Undone, removed, _items.AsReadOnly());
    }

    private void Clear()
    {
        if (_items.Count == 0) return;
        _items.Clear();
        _lastRawBeforeSnap = null;
        _snapNotice.Value = null;
        _itemsVersion.Update(v => v + 1);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        OnItemsChanged?.Invoke(CursorTrailDrawChange.Cleared, null, _items.AsReadOnly());
    }

    private void KeepLastAsDrawn()
    {
        if (_items.Count == 0 || _lastRawBeforeSnap is null) return;
        var raw = _lastRawBeforeSnap;
        _items[^1] = raw;
        _lastRawBeforeSnap = null;
        _snapNotice.Value = null;
        _itemsVersion.Update(v => v + 1);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        OnItemsChanged?.Invoke(CursorTrailDrawChange.KeptAsDrawn, raw, _items.AsReadOnly());
    }

    private void HandlePointerDown(PointerEvent e, CursorTrailDrawTool tool)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        e.PreventDefault();
        _activePointerId = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        var pt = ToLocalPoint(e);
        if (tool == CursorTrailDrawTool.Laser)
        {
            _laserTrail.Add(new LaserPoint { Pos = pt, Age = 0.0 });
            EnsureLaserTimer();
        }
        else
        {
            _activeStroke = [pt];
            _snapNotice.Value = null;
            _lastRawBeforeSnap = null;
        }
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandlePointerMove(PointerEvent e, CursorTrailDrawTool tool)
    {
        if (e.PointerId != _activePointerId) return;
        var pt = ToLocalPoint(e);
        if (tool == CursorTrailDrawTool.Laser)
        {
            if (_laserTrail.Count == 0 || DistSq(_laserTrail[^1].Pos, pt) >= 4f)
            {
                _laserTrail.Add(new LaserPoint { Pos = pt, Age = 0.0 });
                EnsureLaserTimer();
                (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
            return;
        }
        if (_activeStroke is null) return;
        if (DistSq(_activeStroke[^1], pt) < 3f) return;
        _activeStroke.Add(pt);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandlePointerUp(PointerEvent e, CursorTrailDrawTool tool, string inkId, bool snap)
    {
        if (e.PointerId != _activePointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _activePointerId = -1;

        if (tool == CursorTrailDrawTool.Laser || _activeStroke is null)
        {
            _activeStroke = null;
            return;
        }

        var rawPoints = _activeStroke.ToArray();
        _activeStroke = null;
        if (rawPoints.Length < 2) return;

        var rawItem = new CursorTrailDrawItem(ArcSpecialParts.NextId("draw"), CursorTrailDrawShape.Stroke, inkId, PenSize, rawPoints);
        if (snap && TryRecognize(rawPoints, out var shape, out var snappedPoints))
        {
            var snapped = new CursorTrailDrawItem(rawItem.Id, shape, inkId, PenSize, snappedPoints);
            _items.Add(snapped);
            _lastRawBeforeSnap = rawItem;
            _snapNotice.Value = FormattableString.Invariant($"Snapped to {shape} ·");
            _itemsVersion.Update(v => v + 1);
            (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            OnItemsChanged?.Invoke(CursorTrailDrawChange.Snapped, snapped, _items.AsReadOnly());
        }
        else
        {
            _items.Add(rawItem);
            _lastRawBeforeSnap = null;
            _snapNotice.Value = null;
            _itemsVersion.Update(v => v + 1);
            (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            OnItemsChanged?.Invoke(CursorTrailDrawChange.Added, rawItem, _items.AsReadOnly());
        }
    }

    private void EnsureLaserTimer()
    {
        if (_laserTimer is not null || Root?.Clock is null) return;
        _laserTimer = Root.Clock.Schedule(s_laserTick, StepLaser);
    }

    private void StepLaser()
    {
        _laserTimer = null;
        if (!IsMounted) return;
        double dt = s_laserTick.TotalSeconds;
        double fadeSec = Math.Max(0.2, LaserFade.TotalSeconds);
        for (int i = _laserTrail.Count - 1; i >= 0; i--)
        {
            _laserTrail[i].Age += dt;
            if (_laserTrail[i].Age >= fadeSec) _laserTrail.RemoveAt(i);
        }
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (_laserTrail.Count > 0) EnsureLaserTimer();
    }

    private void PaintBoard(DrawingContext dc, Rect rect, ArcDesignTokens tokens, IReadOnlyList<CursorTrailDrawInk> inks)
    {
        // Subtle drafting dot pattern
        Color gridDot = ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.35f);
        for (float y = rect.Top + 18f; y < rect.Bottom - 8f; y += 22f)
        {
            for (float x = rect.Left + 18f; x < rect.Right - 8f; x += 22f)
            {
                ArcSpecialParts.DrawCircle(dc, x, y, 0.9f, gridDot);
            }
        }

        float ox = rect.Left;
        float oy = rect.Top;
        for (int i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            Color col = ResolveInkColor(item.InkId, inks, tokens);
            bool closed = item.Shape is CursorTrailDrawShape.Circle or CursorTrailDrawShape.Ellipse
                or CursorTrailDrawShape.Rectangle or CursorTrailDrawShape.Square
                or CursorTrailDrawShape.Triangle or CursorTrailDrawShape.Quad;
            DrawPolyline(dc, ox, oy, item.Points, col, (float)item.Width, closed);
        }

        if (_activeStroke is { Count: >= 2 })
        {
            string activeInk = SelectedInkId ?? _inkId.Peek();
            Color col = ResolveInkColor(activeInk, inks, tokens);
            DrawPolyline(dc, ox, oy, _activeStroke, col, (float)PenSize, closed: false);
        }

        if (_laserTrail.Count >= 2)
        {
            double fadeSec = Math.Max(0.2, LaserFade.TotalSeconds);
            for (int i = 1; i < _laserTrail.Count; i++)
            {
                var a = _laserTrail[i - 1];
                var b = _laserTrail[i];
                float life = (float)Math.Clamp(1.0 - b.Age / fadeSec, 0.0, 1.0);
                var p0 = new Point(ox + a.Pos.X, oy + a.Pos.Y);
                var p1 = new Point(ox + b.Pos.X, oy + b.Pos.Y);
                dc.DrawLine(p0, p1, ArcSpecialParts.WithAlpha(tokens.Danger, life * 0.32f), new Stroke(8f * life + 2f, StrokeCap.Round));
                dc.DrawLine(p0, p1, ArcSpecialParts.WithAlpha(tokens.Danger, life * 0.95f), new Stroke(2.6f * life + 0.8f, StrokeCap.Round));
            }
        }
    }

    private static void DrawPolyline(DrawingContext dc, float ox, float oy, IReadOnlyList<Point> pts, Color color, float width, bool closed)
    {
        if (pts.Count < 2) return;
        var pb = new PathBuilder();
        pb.MoveTo(ox + pts[0].X, oy + pts[0].Y);
        if (closed || pts.Count == 2)
        {
            for (int i = 1; i < pts.Count; i++) pb.LineTo(ox + pts[i].X, oy + pts[i].Y);
            if (closed) pb.Close();
        }
        else
        {
            for (int i = 1; i < pts.Count - 1; i++)
            {
                var cur = new Point(ox + pts[i].X, oy + pts[i].Y);
                var next = new Point(ox + pts[i + 1].X, oy + pts[i + 1].Y);
                pb.QuadTo(cur, new Point((cur.X + next.X) * 0.5f, (cur.Y + next.Y) * 0.5f));
            }
            pb.LineTo(ox + pts[^1].X, oy + pts[^1].Y);
        }
        dc.StrokePath(pb.ToPath(), color, new Stroke(MathF.Max(1.5f, width), StrokeCap.Round, StrokeJoin.Round));
    }

    private static bool TryRecognize(Point[] pts, out CursorTrailDrawShape shape, out IReadOnlyList<Point> result)
    {
        shape = CursorTrailDrawShape.Stroke;
        result = pts;
        if (pts.Length < 4) return false;

        float minX = pts[0].X, maxX = pts[0].X, minY = pts[0].Y, maxY = pts[0].Y;
        for (int i = 1; i < pts.Length; i++)
        {
            if (pts[i].X < minX) minX = pts[i].X;
            if (pts[i].X > maxX) maxX = pts[i].X;
            if (pts[i].Y < minY) minY = pts[i].Y;
            if (pts[i].Y > maxY) maxY = pts[i].Y;
        }
        float bw = maxX - minX;
        float bh = maxY - minY;
        float diag = MathF.Sqrt(bw * bw + bh * bh);
        if (diag < 28f) return false;

        // Straight line check
        Point p0 = pts[0], p1 = pts[^1];
        float chord = MathF.Sqrt(DistSq(p0, p1));
        if (chord > diag * 0.85f)
        {
            float maxDev = 0f;
            float dx = p1.X - p0.X, dy = p1.Y - p0.Y;
            for (int i = 1; i < pts.Length - 1; i++)
            {
                float d = MathF.Abs(dy * pts[i].X - dx * pts[i].Y + p1.X * p0.Y - p1.Y * p0.X) / MathF.Max(1f, chord);
                if (d > maxDev) maxDev = d;
            }
            if (maxDev < chord * 0.09f)
            {
                shape = CursorTrailDrawShape.Line;
                result = [p0, p1];
                return true;
            }
        }

        // Closed loop check (circle or rectangle)
        float endGap = MathF.Sqrt(DistSq(p0, p1));
        if (endGap < diag * 0.30f && bw > 22f && bh > 22f)
        {
            float cx = (minX + maxX) * 0.5f;
            float cy = (minY + maxY) * 0.5f;
            float rx = bw * 0.5f;
            float ry = bh * 0.5f;
            float ellipseErr = 0f;
            for (int i = 0; i < pts.Length; i++)
            {
                float nx = (pts[i].X - cx) / rx;
                float ny = (pts[i].Y - cy) / ry;
                ellipseErr += MathF.Abs(MathF.Sqrt(nx * nx + ny * ny) - 1f);
            }
            ellipseErr /= pts.Length;
            if (ellipseErr < 0.16f)
            {
                bool isCircle = MathF.Abs(rx - ry) / MathF.Max(rx, ry) < 0.18f;
                shape = isCircle ? CursorTrailDrawShape.Circle : CursorTrailDrawShape.Ellipse;
                float rAvg = (rx + ry) * 0.5f;
                result = BuildEllipsePoints(cx, cy, isCircle ? rAvg : rx, isCircle ? rAvg : ry, 36);
                return true;
            }

            // Box check: distance to nearest edge of bounding box
            float boxErr = 0f;
            for (int i = 0; i < pts.Length; i++)
            {
                float dEdge = MathF.Min(
                    MathF.Min(MathF.Abs(pts[i].X - minX), MathF.Abs(maxX - pts[i].X)),
                    MathF.Min(MathF.Abs(pts[i].Y - minY), MathF.Abs(maxY - pts[i].Y)));
                boxErr += dEdge;
            }
            boxErr /= pts.Length * MathF.Min(bw, bh);
            if (boxErr < 0.14f)
            {
                bool isSq = MathF.Abs(bw - bh) / MathF.Max(bw, bh) < 0.16f;
                shape = isSq ? CursorTrailDrawShape.Square : CursorTrailDrawShape.Rectangle;
                float side = (bw + bh) * 0.5f;
                float x0 = isSq ? cx - side * 0.5f : minX;
                float y0 = isSq ? cy - side * 0.5f : minY;
                float x1 = isSq ? cx + side * 0.5f : maxX;
                float y1 = isSq ? cy + side * 0.5f : maxY;
                result = [new Point(x0, y0), new Point(x1, y0), new Point(x1, y1), new Point(x0, y1)];
                return true;
            }
        }

        return false;
    }

    private static Point[] BuildCirclePoints(float cx, float cy, float r, int segments)
        => BuildEllipsePoints(cx, cy, r, r, segments);

    private static Point[] BuildEllipsePoints(float cx, float cy, float rx, float ry, int segments)
    {
        var pts = new Point[segments];
        for (int i = 0; i < segments; i++)
        {
            double a = i / (double)segments * Math.PI * 2.0;
            pts[i] = new Point(cx + (float)Math.Cos(a) * rx, cy + (float)Math.Sin(a) * ry);
        }
        return pts;
    }

    private static Color ResolveInkColor(string id, IReadOnlyList<CursorTrailDrawInk> inks, ArcDesignTokens tokens)
    {
        for (int i = 0; i < inks.Count; i++)
        {
            if (string.Equals(inks[i].Id, id, StringComparison.Ordinal) && inks[i].Color is { } inkColor)
            {
                return inkColor;
            }
        }
        if (string.Equals(id, "accent", StringComparison.OrdinalIgnoreCase)) return tokens.Accent;
        if (string.Equals(id, "red", StringComparison.OrdinalIgnoreCase)) return tokens.Danger;
        return tokens.Foreground;
    }

    private Point ToLocalPoint(PointerEvent e)
    {
        var el = _surfaceRef.Current ?? e.CurrentTarget;
        if (el is null) return e.Position;
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f) b = el.GetBoundingClientRect();
        return new Point(Math.Clamp(e.Position.X - b.Left, 0f, MathF.Max(0f, b.Width)),
                         Math.Clamp(e.Position.Y - b.Top, 0f, MathF.Max(0f, b.Height)));
    }

    private static float DistSq(Point a, Point b)
    {
        float dx = a.X - b.X;
        float dy = a.Y - b.Y;
        return dx * dx + dy * dy;
    }
}
