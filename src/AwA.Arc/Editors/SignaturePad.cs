using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Freehand vector signature pad rendered on a retained <see cref="DrawingSurface"/> with smooth quadratic curves, Undo, and Clear controls.</summary>
public sealed partial class SignaturePad : Component
{
    private static readonly float[] s_guideDashes = [4f, 4f];
    private static readonly Stroke s_guideStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter, dashes: s_guideDashes);

    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _placeholderRef = new();
    private readonly State<Point[][]> _strokes = new(Array.Empty<Point[]>());
    private List<Point>? _activeStroke;
    private long _activePointerId = -1;

    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private int _paintVersion;
    private int _buildCount;
    private int _paintCount;

    // Last rendered visual state for retained DrawingSurface
    private Color _inkColor;
    private Color _guideColor;
    private float _strokeWidth = 2.5f;
    private ArcDesignTokens? _lastTokens;
    private Point[][]? _lastBuiltStrokes;
    private float _lastBuiltStrokeWidth = float.NaN;

    // Cached VectorPaths for completed strokes, active stroke & guide line (O(1) history replay on every PointerMove)
    private Point[][]? _cachedStrokesRef;
    private float _cachedOx = float.NaN;
    private float _cachedOy = float.NaN;
    private readonly List<VectorPath?> _cachedStrokePaths = new();
    private VectorPath? _activeStrokePath;
    private int _activeStrokePathCount;
    private float _activeStrokePathOx = float.NaN;
    private float _activeStrokePathOy = float.NaN;
    private Rect _cachedGuideBox;
    private VectorPath? _cachedGuidePath;

    /// <summary>Canvas width in logical pixels (default 420).</summary>
    public float Width { get; set; } = 420;

    /// <summary>Canvas height in logical pixels (default 160).</summary>
    public float Height { get; set; } = 160;

    /// <summary>Freehand ink stroke width in logical pixels (default 2.5).</summary>
    public float StrokeWidth { get; set; } = 2.5f;

    /// <summary>Invoked whenever strokes are added, undone, or cleared.</summary>
    public Action? OnChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Number of committed freehand strokes currently recorded.</summary>
    public int StrokeCount => _strokes.Peek().Length;

    /// <summary>Whether the signature pad currently has no ink.</summary>
    public bool IsEmpty => _strokes.Peek().Length == 0 && (_activeStroke is null || _activeStroke.Count == 0);

    // Internal inspection hooks for zero-DOM-rebuild verification
    internal int BuildCount => _buildCount;
    internal int PaintCount => _paintCount;

    protected override void OnUnmount()
    {
        _activeStroke = null;
        _activeStrokePath = null;
        _activeStrokePathCount = 0;
        _cachedStrokePaths.Clear();
        _cachedGuidePath = null;
        _cachedStrokesRef = null;
        _lastBuiltStrokes = null;
        _lastTokens = null;
        _drawDelegate = null;
    }

    /// <summary>Clears all recorded strokes.</summary>
    public void Clear()
    {
        bool hadActive = _activeStroke is { Count: > 0 };
        _activeStroke = null;
        _activeStrokePath = null;
        _activeStrokePathCount = 0;
        _activePointerId = -1;
        _cachedStrokePaths.Clear();
        _cachedStrokesRef = null;
        if (_strokes.Peek().Length == 0)
        {
            if (hadActive)
            {
                _placeholderRef.Current?.SetStyleOverride("opacity", null);
                InvalidateSurfacePaint();
            }
            return;
        }
        _strokes.Value = Array.Empty<Point[]>();
        InvalidateSurfacePaint();
        OnChanged?.Invoke();
    }

    /// <summary>Removes the most recently drawn stroke.</summary>
    public void Undo()
    {
        var current = _strokes.Peek();
        if (current.Length == 0)
        {
            return;
        }
        Point[][] next;
        if (current.Length == 1)
        {
            next = Array.Empty<Point[]>();
        }
        else
        {
            next = new Point[current.Length - 1][];
            Array.Copy(current, next, next.Length);
        }

        if (ReferenceEquals(_cachedStrokesRef, current) && _cachedStrokePaths.Count == current.Length)
        {
            _cachedStrokePaths.RemoveAt(_cachedStrokePaths.Count - 1);
            _cachedStrokesRef = next;
        }
        else
        {
            _cachedStrokePaths.Clear();
            _cachedStrokesRef = null;
        }

        _strokes.Value = next;
        InvalidateSurfacePaint();
        OnChanged?.Invoke();
    }

    protected override Node Build()
    {
        _buildCount++;
        var strokes = _strokes.Value;
        var tokens = ArcThemeManager.Tokens;
        var inkColor = tokens.Foreground;
        var guideColor = tokens.BorderStrong;
        float strokeWidth = Math.Max(0.5f, StrokeWidth);
        float canvasW = Math.Max(80f, Width);
        float canvasH = Math.Max(60f, Height);

        _inkColor = inkColor;
        _guideColor = guideColor;
        _strokeWidth = strokeWidth;

        if (!ReferenceEquals(_lastTokens, tokens)
            || !ReferenceEquals(_lastBuiltStrokes, strokes)
            || !_lastBuiltStrokeWidth.Equals(strokeWidth))
        {
            _lastTokens = tokens;
            _lastBuiltStrokes = strokes;
            _lastBuiltStrokeWidth = strokeWidth;
            _paintVersion++;
        }

        bool hasActive = _activeStroke is { Count: > 0 };
        bool hasInk = strokes.Length > 0 || hasActive;

        _drawDelegate ??= PaintCanvas;
        var surface = new DrawingSurface(_drawDelegate)
        {
            Key = "signature-surface",
            Ref = _surfaceRef,
            Width = canvasW,
            Height = canvasH,
            PaintVersion = _paintVersion,
            AlwaysRepaint = false,
            ClipToBounds = true,
            AriaLabel = "Signature canvas",
            Class = "block cursor-crosshair select-none",
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "width: {0:0.##}px; height: {1:0.##}px;",
                canvasW,
                canvasH),
            OnPointerDown = HandlePointerDown,
            OnPointerMove = HandlePointerMove,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerUp,
        };

        var canvasWrapperChildren = new NodeList { surface };
        if (strokes.Length == 0)
        {
            canvasWrapperChildren.Add(new Div
            {
                Key = "signature-placeholder",
                Ref = _placeholderRef,
                Class = "pointer-events-none absolute inset-0 flex items-center justify-center",
                Style = hasActive ? "opacity: 0;" : null,
                Children =
                [
                    new UIText("Sign here") { Class = "text-sm font-medium text-muted select-none" },
                ],
            });
        }

        var canvasWrapper = new Div
        {
            Class = "relative overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", canvasW),
            Children = canvasWrapperChildren,
        };
        canvasWrapper.Attributes["data-slot"] = "arc-signature-canvas";

        var undoButton = new UIButton
        {
            Disabled = strokes.Length == 0,
            Class = "inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 disabled:pointer-events-none cursor-pointer",
            OnClick = _ => Undo(),
            Children =
            [
                ArcParts.Glyph(ArcIcons.Undo2, "size-3.5 pointer-events-none"),
                new UIText("Undo"),
            ],
        };
        undoButton.Attributes["type"] = "button";

        var clearButton = new UIButton
        {
            Disabled = !hasInk,
            Class = "inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 disabled:pointer-events-none cursor-pointer",
            OnClick = _ => Clear(),
            Children =
            [
                ArcParts.Glyph(ArcIcons.Eraser, "size-3.5 pointer-events-none"),
                new UIText("Clear"),
            ],
        };
        clearButton.Attributes["type"] = "button";

        int displayCount = strokes.Length + (hasActive ? 1 : 0);
        var toolbar = new Div
        {
            Class = "flex items-center justify-between gap-2",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", canvasW),
            Children =
            [
                new UIText(hasInk
                    ? string.Format(CultureInfo.InvariantCulture, "{0} stroke{1}", displayCount, displayCount == 1 ? "" : "s")
                    : "Draw with mouse, touch, or pen")
                {
                    Class = "text-xs text-muted tabular-nums",
                },
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children = [undoButton, clearButton],
                },
            ],
        };

        var root = new Div
        {
            Class = ArcParts.Cn("inline-flex flex-col gap-2.5", Class),
            Children = [canvasWrapper, toolbar],
        };
        root.Attributes["data-slot"] = "arc-signature-pad";
        return root;
    }

    private void InvalidateSurfacePaint()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }
        e.PreventDefault();
        _activePointerId = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        var pt = ToLocalPoint(e);
        _activeStroke = new List<Point>(64) { pt };
        _activeStrokePath = null;
        _activeStrokePathCount = 0;
        _placeholderRef.Current?.SetStyleOverride("opacity", "0");
        InvalidateSurfacePaint();
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (_activeStroke is null || e.PointerId != _activePointerId)
        {
            return;
        }
        var pt = ToLocalPoint(e);
        var last = _activeStroke[_activeStroke.Count - 1];
        float dx = pt.X - last.X;
        float dy = pt.Y - last.Y;
        if (dx * dx + dy * dy < 1.5f)
        {
            return;
        }
        _activeStroke.Add(pt);
        InvalidateSurfacePaint();
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (_activeStroke is null || e.PointerId != _activePointerId)
        {
            return;
        }
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        var finished = _activeStroke.ToArray();
        VectorPath? promotedPath = _activeStrokePath is not null
            && _activeStrokePathCount == finished.Length
            && _activeStrokePathOx.Equals(_cachedOx)
            && _activeStrokePathOy.Equals(_cachedOy)
            ? _activeStrokePath
            : null;

        _activeStroke = null;
        _activeStrokePath = null;
        _activeStrokePathCount = 0;
        _activePointerId = -1;

        if (finished.Length > 0)
        {
            var prev = _strokes.Peek();
            var next = new Point[prev.Length + 1][];
            Array.Copy(prev, next, prev.Length);
            next[prev.Length] = finished;

            if (ReferenceEquals(_cachedStrokesRef, prev) && _cachedStrokePaths.Count == prev.Length && !float.IsNaN(_cachedOx))
            {
                _cachedStrokePaths.Add(promotedPath ?? (finished.Length >= 2 ? BuildStrokePath(_cachedOx, _cachedOy, finished) : null));
                _cachedStrokesRef = next;
            }
            else
            {
                _cachedStrokesRef = null;
            }

            _strokes.Value = next;
            InvalidateSurfacePaint();
            OnChanged?.Invoke();
        }
    }

    private Point ToLocalPoint(PointerEvent e)
    {
        var el = _surfaceRef.Current ?? e.CurrentTarget;
        if (el is null)
        {
            return e.Position;
        }
        var bounds = el.BoundingRect;
        if (!bounds.IsFinite || bounds.Width <= 0f)
        {
            bounds = el.GetBoundingClientRect();
        }
        float x = Math.Clamp(e.Position.X - bounds.Left, 0f, Math.Max(0f, bounds.Width));
        float y = Math.Clamp(e.Position.Y - bounds.Top, 0f, Math.Max(0f, bounds.Height));
        return new Point(x, y);
    }

    private void PaintCanvas(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;
        var dc = ctx.DrawingContext;
        var contentBox = ctx.ContentBox;
        var strokes = _strokes.Peek();
        var activeStroke = _activeStroke;
        var inkColor = _inkColor;
        var guideColor = _guideColor;
        float strokeWidth = _strokeWidth;

        // Baseline guide line (cached by contentBox)
        if (_cachedGuidePath is null || _cachedGuideBox != contentBox)
        {
            _cachedGuideBox = contentBox;
            float guideY = contentBox.Top + contentBox.Height * 0.78f;
            float marginX = Math.Min(24f, contentBox.Width * 0.08f);
            var guideBuilder = new PathBuilder();
            guideBuilder.MoveTo(contentBox.Left + marginX, guideY);
            guideBuilder.LineTo(contentBox.Right - marginX, guideY);
            _cachedGuidePath = guideBuilder.ToPath();
        }
        dc.StrokePath(_cachedGuidePath, ArcColor.WithOpacity(guideColor, 0.55), s_guideStroke);

        // Cache completed stroke VectorPaths so drawing a new stroke never re-tessellates history
        float ox = contentBox.Left;
        float oy = contentBox.Top;
        if (!ReferenceEquals(_cachedStrokesRef, strokes) || !_cachedOx.Equals(ox) || !_cachedOy.Equals(oy) || _cachedStrokePaths.Count != strokes.Length)
        {
            _cachedStrokesRef = strokes;
            _cachedOx = ox;
            _cachedOy = oy;
            _cachedStrokePaths.Clear();
            if (_cachedStrokePaths.Capacity < strokes.Length)
            {
                _cachedStrokePaths.Capacity = strokes.Length;
            }
            for (int i = 0; i < strokes.Length; i++)
            {
                _cachedStrokePaths.Add(strokes[i].Length >= 2 ? BuildStrokePath(ox, oy, strokes[i]) : null);
            }
        }

        var pen = new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round);
        for (int i = 0; i < strokes.Length; i++)
        {
            var path = _cachedStrokePaths[i];
            if (path is not null)
            {
                dc.StrokePath(path, inkColor, pen);
            }
            else if (strokes[i].Length == 1)
            {
                dc.FillCircle(new Point(ox + strokes[i][0].X, oy + strokes[i][0].Y), strokeWidth * 0.5f, inkColor);
            }
        }

        if (activeStroke is { Count: > 0 })
        {
            if (activeStroke.Count == 1)
            {
                dc.FillCircle(new Point(ox + activeStroke[0].X, oy + activeStroke[0].Y), strokeWidth * 0.5f, inkColor);
            }
            else
            {
                if (_activeStrokePath is null
                    || _activeStrokePathCount != activeStroke.Count
                    || !_activeStrokePathOx.Equals(ox)
                    || !_activeStrokePathOy.Equals(oy))
                {
                    _activeStrokePath = BuildStrokePath(ox, oy, activeStroke);
                    _activeStrokePathCount = activeStroke.Count;
                    _activeStrokePathOx = ox;
                    _activeStrokePathOy = oy;
                }
                dc.StrokePath(_activeStrokePath, inkColor, pen);
            }
        }
    }

    private static VectorPath BuildStrokePath(float ox, float oy, IReadOnlyList<Point> points)
    {
        var pb = new PathBuilder();
        pb.MoveTo(ox + points[0].X, oy + points[0].Y);

        if (points.Count == 2)
        {
            pb.LineTo(ox + points[1].X, oy + points[1].Y);
        }
        else
        {
            for (int i = 1; i < points.Count - 1; i++)
            {
                var curr = new Point(ox + points[i].X, oy + points[i].Y);
                var next = new Point(ox + points[i + 1].X, oy + points[i + 1].Y);
                var mid = new Point((curr.X + next.X) * 0.5f, (curr.Y + next.Y) * 0.5f);
                pb.QuadTo(curr, mid);
            }
            var last = points[points.Count - 1];
            pb.LineTo(ox + last.X, oy + last.Y);
        }

        return pb.ToPath();
    }
}
