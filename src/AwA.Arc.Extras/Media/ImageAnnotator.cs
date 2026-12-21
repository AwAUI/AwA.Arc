using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Interactive <see cref="PageLayer"/> supporting rectangle, polygon, and point annotations with vertex editing,
/// auto-numbering badges, ReadOnly vs Edit mode, undo/redo stacks, and bidirectional selection sync.
/// </summary>
public sealed class ImageAnnotationLayer : PageLayer
{
    private const float VertexRadius = 5f;
    private const float VertexHitRadius = 10f;
    private const float PointRadius = 8f;
    private const float BadgeRadius = 10f;

    private static readonly Stroke s_strokeNormal = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_strokeSelected = new(2.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_strokeDraft = new(1.5f, StrokeCap.Round, StrokeJoin.Round, dashes: [4f, 3f]);
    private static readonly Stroke s_handleStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);

    private readonly List<ImageAnnotation> _annotations = new();
    private readonly Stack<ImageAnnotation[]> _undoStack = new();
    private readonly Stack<ImageAnnotation[]> _redoStack = new();
    private readonly List<AnnotationPoint> _draftPolygon = new();

    private AnnotationTool _tool = AnnotationTool.Select;
    private bool _readOnly;
    private string? _selectedId;
    private bool _showNumbers = true;

    // Active drag / draft state
    private int _draftPageIndex = -1;
    private AnnotationPoint _rectStart;
    private AnnotationPoint _rectEnd;
    private bool _isDrawingRect;

    private bool _draggingBody;
    private bool _draggingVertex;
    private int _dragAnnotationIndex = -1;
    private int _dragVertexIndex = -1;
    private int _dragPageIndex = -1;
    private AnnotationPoint _dragStartPt;
    private ImageAnnotation? _dragOrigin;
    private ImageAnnotation[]? _dragSnapshotBefore;

    /// <summary>Current annotations.</summary>
    public IReadOnlyList<ImageAnnotation> Annotations => _annotations;

    /// <summary>Active drawing or selection tool.</summary>
    public AnnotationTool Tool
    {
        get => _tool;
        set
        {
            if (_tool == value) return;
            _tool = value;
            CancelDraft();
            Invalidate();
        }
    }

    /// <summary>When true, disables creating, editing, or dragging annotations.</summary>
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            if (_readOnly == value) return;
            _readOnly = value;
            CancelDraft();
            Invalidate();
        }
    }

    /// <summary>Currently selected annotation ID, if any.</summary>
    public string? SelectedId
    {
        get => _selectedId;
        set
        {
            if (string.Equals(_selectedId, value, StringComparison.Ordinal)) return;
            _selectedId = value;
            SelectionChanged?.Invoke(_selectedId);
            Invalidate();
        }
    }

    /// <summary>Shows auto-numbering circular badges next to each annotation (default true).</summary>
    public bool ShowNumbers
    {
        get => _showNumbers;
        set
        {
            if (_showNumbers == value) return;
            _showNumbers = value;
            Invalidate();
        }
    }

    /// <summary>Default hex color assigned to newly drawn annotations.</summary>
    public string DefaultColorHex { get; set; } = "#2F6BFF";

    /// <summary>Default category assigned to newly drawn annotations.</summary>
    public string DefaultCategory { get; set; } = "Region";

    /// <summary>True when an undo snapshot is available.</summary>
    public bool CanUndo => _undoStack.Count > 0;

    /// <summary>True when a redo snapshot is available.</summary>
    public bool CanRedo => _redoStack.Count > 0;

    /// <summary>Number of vertices in the in-progress polygon draft.</summary>
    public int DraftPolygonPointCount => _draftPolygon.Count;

    /// <summary>Raised whenever the annotation list changes.</summary>
    public event Action<IReadOnlyList<ImageAnnotation>>? AnnotationsChanged;

    /// <summary>Raised whenever <see cref="SelectedId"/> changes.</summary>
    public event Action<string?>? SelectionChanged;

    /// <summary>Replaces all annotations without pushing onto undo history.</summary>
    public void SetAnnotations(IReadOnlyList<ImageAnnotation> items, bool resetHistory = false)
    {
        ArgumentNullException.ThrowIfNull(items);
        CancelDraft();
        _annotations.Clear();
        _annotations.AddRange(items);
        if (resetHistory)
        {
            _undoStack.Clear();
            _redoStack.Clear();
        }
        if (_selectedId is not null && FindIndex(_selectedId) < 0)
        {
            _selectedId = null;
            SelectionChanged?.Invoke(null);
        }
        Invalidate();
    }

    /// <summary>Adds a new annotation (auto-numbering if <see cref="ImageAnnotation.Number"/> &lt;= 0) with undo support.</summary>
    public ImageAnnotation AddAnnotation(ImageAnnotation annotation, bool select = true)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        PushUndoSnapshot();
        int num = annotation.Number > 0 ? annotation.Number : NextNumber();
        var item = annotation with { Number = num };
        _annotations.Add(item);
        if (select)
        {
            _selectedId = item.Id;
            SelectionChanged?.Invoke(_selectedId);
        }
        NotifyChanged();
        return item;
    }

    /// <summary>Updates an existing annotation with undo support.</summary>
    public bool UpdateAnnotation(ImageAnnotation updated)
    {
        ArgumentNullException.ThrowIfNull(updated);
        int idx = FindIndex(updated.Id);
        if (idx < 0) return false;
        PushUndoSnapshot();
        _annotations[idx] = updated;
        NotifyChanged();
        return true;
    }

    /// <summary>Removes an annotation by ID with undo support.</summary>
    public bool RemoveAnnotation(string id)
    {
        int idx = FindIndex(id);
        if (idx < 0) return false;
        PushUndoSnapshot();
        _annotations.RemoveAt(idx);
        if (string.Equals(_selectedId, id, StringComparison.Ordinal))
        {
            _selectedId = null;
            SelectionChanged?.Invoke(null);
        }
        NotifyChanged();
        return true;
    }

    /// <summary>Commits the in-progress polygon draft if it has at least 3 vertices.</summary>
    public ImageAnnotation? CompletePolygon()
    {
        if (_draftPolygon.Count < 3)
        {
            CancelDraft();
            return null;
        }
        var pts = _draftPolygon.ToArray();
        int page = Math.Max(0, _draftPageIndex);
        _draftPolygon.Clear();
        _draftPageIndex = -1;
        return AddAnnotation(new ImageAnnotation(
            Id: ArcParts.NextId("ann"),
            Number: 0,
            Kind: AnnotationShapeKind.Polygon,
            Points: pts,
            Label: "Polygon " + NextNumber().ToString(CultureInfo.InvariantCulture),
            Category: DefaultCategory,
            ColorHex: DefaultColorHex,
            PageIndex: page));
    }

    /// <summary>Cancels any in-progress rectangle or polygon draft.</summary>
    public void CancelDraft()
    {
        _draftPolygon.Clear();
        _isDrawingRect = false;
        _draggingBody = false;
        _draggingVertex = false;
        _dragAnnotationIndex = -1;
        _dragVertexIndex = -1;
        _dragOrigin = null;
        _dragSnapshotBefore = null;
        _draftPageIndex = -1;
        Invalidate();
    }

    /// <summary>Reverts the most recent annotation mutation.</summary>
    public bool Undo()
    {
        if (_undoStack.Count == 0) return false;
        CancelDraft();
        _redoStack.Push(_annotations.ToArray());
        var prev = _undoStack.Pop();
        _annotations.Clear();
        _annotations.AddRange(prev);
        if (_selectedId is not null && FindIndex(_selectedId) < 0)
        {
            _selectedId = null;
            SelectionChanged?.Invoke(null);
        }
        NotifyChanged();
        return true;
    }

    /// <summary>Re-applies the most recently undone annotation mutation.</summary>
    public bool Redo()
    {
        if (_redoStack.Count == 0) return false;
        CancelDraft();
        _undoStack.Push(_annotations.ToArray());
        var next = _redoStack.Pop();
        _annotations.Clear();
        _annotations.AddRange(next);
        if (_selectedId is not null && FindIndex(_selectedId) < 0)
        {
            _selectedId = null;
            SelectionChanged?.Invoke(null);
        }
        NotifyChanged();
        return true;
    }

    /// <summary>Exports current annotations as AOT-safe JSON.</summary>
    public string ExportJson(string? imageId = null) => ImageAnnotationSerializer.ToJson(_annotations, imageId);

    /// <summary>Imports annotations from AOT-safe JSON and resets undo/redo history.</summary>
    public void ImportJson(string json)
    {
        var doc = ImageAnnotationSerializer.FromJson(json);
        SetAnnotations(doc.Annotations ?? Array.Empty<ImageAnnotation>(), resetHistory: true);
        NotifyChanged();
    }

    /// <summary>Hit-tests a vertex index on <paramref name="annotation"/> in page coordinates.</summary>
    public static int HitTestVertex(ImageAnnotation annotation, Point pointInPage, float hitRadius = VertexHitRadius)
    {
        if (annotation.Points is null) return -1;
        for (int i = 0; i < annotation.Points.Count; i++)
        {
            var v = annotation.Points[i];
            float dx = pointInPage.X - v.X;
            float dy = pointInPage.Y - v.Y;
            if (dx * dx + dy * dy <= hitRadius * hitRadius) return i;
        }
        return -1;
    }

    /// <summary>Hit-tests annotations on <paramref name="pageIndex"/> (top-most first).</summary>
    public int HitTestAnnotation(int pageIndex, Point pointInPage)
    {
        for (int i = _annotations.Count - 1; i >= 0; i--)
        {
            var ann = _annotations[i];
            if (ann.PageIndex != pageIndex || ann.Points is null || ann.Points.Count == 0) continue;

            if (ann.Kind == AnnotationShapeKind.Point)
            {
                float dx = pointInPage.X - ann.Points[0].X;
                float dy = pointInPage.Y - ann.Points[0].Y;
                if (dx * dx + dy * dy <= (PointRadius + 6f) * (PointRadius + 6f)) return i;
            }
            else if (ann.Kind == AnnotationShapeKind.Rectangle)
            {
                var b = ann.Bounds();
                if (pointInPage.X >= b.Left - 3f && pointInPage.X <= b.Right + 3f
                    && pointInPage.Y >= b.Top - 3f && pointInPage.Y <= b.Bottom + 3f) return i;
            }
            else if (ann.Kind == AnnotationShapeKind.Polygon && PointInPolygon(pointInPage, ann.Points))
            {
                return i;
            }
        }
        return -1;
    }

    protected internal override void Render(DrawingContext context, in PageLayerContext page)
    {
        float scale = (float)Math.Max(0.05, page.Scale);
        float ox = page.PageBounds.X;
        float oy = page.PageBounds.Y;
        var tokens = ArcThemeManager.PeekTokens();
        var textEngine = CurrentTextEngine;

        for (int i = 0; i < _annotations.Count; i++)
        {
            var ann = _annotations[i];
            if (ann.PageIndex != page.PageIndex || ann.Points is null || ann.Points.Count == 0) continue;

            bool isSelected = string.Equals(_selectedId, ann.Id, StringComparison.Ordinal);
            Color color = ParseHexColor(ann.ColorHex, tokens.Accent);
            Color fill = ArcColor.WithOpacity(color, isSelected ? 0.28 : 0.16);
            var stroke = isSelected ? s_strokeSelected : s_strokeNormal;

            switch (ann.Kind)
            {
                case AnnotationShapeKind.Rectangle:
                {
                    var b = ann.Bounds();
                    var rect = new Rect(ox + b.X * scale, oy + b.Y * scale, b.Width * scale, b.Height * scale);
                    context.FillRect(rect, fill);
                    context.StrokeRect(rect, color, stroke);
                    if (isSelected && !_readOnly)
                    {
                        DrawVertexHandle(context, new Point(rect.Left, rect.Top), tokens.Surface, color);
                        DrawVertexHandle(context, new Point(rect.Right, rect.Top), tokens.Surface, color);
                        DrawVertexHandle(context, new Point(rect.Right, rect.Bottom), tokens.Surface, color);
                        DrawVertexHandle(context, new Point(rect.Left, rect.Bottom), tokens.Surface, color);
                    }
                    break;
                }

                case AnnotationShapeKind.Polygon when ann.Points.Count >= 2:
                {
                    var pb = new PathBuilder();
                    pb.MoveTo(ox + ann.Points[0].X * scale, oy + ann.Points[0].Y * scale);
                    for (int p = 1; p < ann.Points.Count; p++)
                    {
                        pb.LineTo(ox + ann.Points[p].X * scale, oy + ann.Points[p].Y * scale);
                    }
                    pb.Close();
                    var path = pb.ToPath();
                    context.FillPath(path, fill);
                    context.StrokePath(path, color, stroke);

                    if (isSelected && !_readOnly)
                    {
                        for (int p = 0; p < ann.Points.Count; p++)
                        {
                            DrawVertexHandle(context, new Point(ox + ann.Points[p].X * scale, oy + ann.Points[p].Y * scale), tokens.Surface, color);
                        }
                    }
                    break;
                }

                case AnnotationShapeKind.Point:
                {
                    var center = new Point(ox + ann.Points[0].X * scale, oy + ann.Points[0].Y * scale);
                    if (isSelected)
                    {
                        context.FillCircle(center, PointRadius + 4f, ArcColor.WithOpacity(color, 0.25));
                    }
                    context.FillCircle(center, PointRadius, color);
                    context.StrokeCircle(center, PointRadius, tokens.Surface, s_handleStroke);
                    break;
                }
            }

            if (_showNumbers)
            {
                var anchor = ann.BadgeAnchor();
                var badgeCenter = ann.Kind == AnnotationShapeKind.Point
                    ? new Point(ox + anchor.X * scale + 13f, oy + anchor.Y * scale - 11f)
                    : new Point(ox + anchor.X * scale + BadgeRadius * 0.6f, oy + anchor.Y * scale - BadgeRadius * 0.4f);
                DrawNumberBadge(context, textEngine, badgeCenter, ann.Number, color, Color.White);
            }
        }

        // Draw active rectangle / polygon draft
        if (_isDrawingRect && _draftPageIndex == page.PageIndex)
        {
            var color = ParseHexColor(DefaultColorHex, tokens.Accent);
            var r = NormalizeRect(_rectStart, _rectEnd);
            var screenR = new Rect(ox + r.X * scale, oy + r.Y * scale, r.Width * scale, r.Height * scale);
            context.FillRect(screenR, ArcColor.WithOpacity(color, 0.14));
            context.StrokeRect(screenR, color, s_strokeDraft);
        }
        else if (_draftPolygon.Count > 0 && _draftPageIndex == page.PageIndex)
        {
            var color = ParseHexColor(DefaultColorHex, tokens.Accent);
            var pb = new PathBuilder();
            pb.MoveTo(ox + _draftPolygon[0].X * scale, oy + _draftPolygon[0].Y * scale);
            for (int p = 1; p < _draftPolygon.Count; p++)
            {
                pb.LineTo(ox + _draftPolygon[p].X * scale, oy + _draftPolygon[p].Y * scale);
            }
            context.StrokePath(pb.ToPath(), color, s_strokeDraft);
            for (int p = 0; p < _draftPolygon.Count; p++)
            {
                DrawVertexHandle(context, new Point(ox + _draftPolygon[p].X * scale, oy + _draftPolygon[p].Y * scale), tokens.Surface, color);
            }
        }
    }

    protected internal override void OnPointerPressed(PageLayerPointerArgs e)
    {
        if (_readOnly)
        {
            int hit = HitTestAnnotation(e.PageIndex, e.PointInPage);
            if (hit >= 0)
            {
                SelectedId = _annotations[hit].Id;
                e.Handled = true;
            }
            else if (_selectedId is not null)
            {
                SelectedId = null;
            }
            return;
        }

        var pt = new AnnotationPoint(e.PointInPage.X, e.PointInPage.Y);

        switch (_tool)
        {
            case AnnotationTool.Point:
                e.Handled = true;
                AddAnnotation(new ImageAnnotation(
                    Id: ArcParts.NextId("ann"),
                    Number: 0,
                    Kind: AnnotationShapeKind.Point,
                    Points: [pt],
                    Label: "Point " + NextNumber().ToString(CultureInfo.InvariantCulture),
                    Category: DefaultCategory,
                    ColorHex: DefaultColorHex,
                    PageIndex: e.PageIndex));
                return;

            case AnnotationTool.Rectangle:
                e.Handled = true;
                _isDrawingRect = true;
                _draftPageIndex = e.PageIndex;
                _rectStart = pt;
                _rectEnd = pt;
                Invalidate();
                return;

            case AnnotationTool.Polygon:
                e.Handled = true;
                if (_draftPolygon.Count >= 3)
                {
                    var first = _draftPolygon[0];
                    float dx = pt.X - first.X;
                    float dy = pt.Y - first.Y;
                    if (dx * dx + dy * dy <= 144f || e.ClickCount >= 2)
                    {
                        CompletePolygon();
                        return;
                    }
                }
                if (_draftPolygon.Count == 0) _draftPageIndex = e.PageIndex;
                if (_draftPageIndex == e.PageIndex)
                {
                    _draftPolygon.Add(pt);
                    Invalidate();
                }
                return;

            default:
            {
                // Select tool: vertex handle drag on currently selected annotation first
                if (_selectedId is not null)
                {
                    int selIdx = FindIndex(_selectedId);
                    if (selIdx >= 0 && _annotations[selIdx].PageIndex == e.PageIndex)
                    {
                        var sel = _annotations[selIdx];
                        if (sel.Kind is AnnotationShapeKind.Polygon or AnnotationShapeKind.Rectangle)
                        {
                            int vIdx = HitTestVertex(sel, e.PointInPage);
                            if (vIdx >= 0)
                            {
                                e.Handled = true;
                                _draggingVertex = true;
                                _dragAnnotationIndex = selIdx;
                                _dragVertexIndex = vIdx;
                                _dragPageIndex = e.PageIndex;
                                _dragStartPt = pt;
                                _dragOrigin = sel;
                                _dragSnapshotBefore = _annotations.ToArray();
                                return;
                            }
                        }
                    }
                }

                int hitIdx = HitTestAnnotation(e.PageIndex, e.PointInPage);
                if (hitIdx >= 0)
                {
                    e.Handled = true;
                    SelectedId = _annotations[hitIdx].Id;
                    _draggingBody = true;
                    _dragAnnotationIndex = hitIdx;
                    _dragPageIndex = e.PageIndex;
                    _dragStartPt = pt;
                    _dragOrigin = _annotations[hitIdx];
                    _dragSnapshotBefore = _annotations.ToArray();
                    return;
                }

                if (_selectedId is not null)
                {
                    SelectedId = null;
                }
                return;
            }
        }
    }

    protected internal override void OnPointerMoved(PageLayerPointerArgs e)
    {
        if (_readOnly) return;
        var pt = new AnnotationPoint(e.PointInPage.X, e.PointInPage.Y);

        if (_isDrawingRect)
        {
            e.Handled = true;
            _rectEnd = pt;
            Invalidate();
            return;
        }

        if (_draggingVertex && _dragOrigin is not null && (uint)_dragAnnotationIndex < (uint)_annotations.Count)
        {
            e.Handled = true;
            var origin = _dragOrigin;
            if (origin.Kind == AnnotationShapeKind.Polygon)
            {
                var nextPts = new AnnotationPoint[origin.Points.Count];
                for (int i = 0; i < origin.Points.Count; i++) nextPts[i] = origin.Points[i];
                if ((uint)_dragVertexIndex < (uint)nextPts.Length) nextPts[_dragVertexIndex] = pt;
                _annotations[_dragAnnotationIndex] = origin with { Points = nextPts };
            }
            else if (origin.Kind == AnnotationShapeKind.Rectangle && origin.Points.Count >= 4)
            {
                int oppIdx = (_dragVertexIndex + 2) % 4;
                var opp = origin.Points[oppIdx];
                var r = NormalizeRect(opp, pt);
                _annotations[_dragAnnotationIndex] = origin with { Points = RectToCorners(r) };
            }
            Invalidate();
            return;
        }

        if (_draggingBody && _dragOrigin is not null && (uint)_dragAnnotationIndex < (uint)_annotations.Count)
        {
            e.Handled = true;
            float dx = pt.X - _dragStartPt.X;
            float dy = pt.Y - _dragStartPt.Y;
            var nextPts = new AnnotationPoint[_dragOrigin.Points.Count];
            for (int i = 0; i < _dragOrigin.Points.Count; i++)
            {
                nextPts[i] = new AnnotationPoint(_dragOrigin.Points[i].X + dx, _dragOrigin.Points[i].Y + dy);
            }
            _annotations[_dragAnnotationIndex] = _dragOrigin with { Points = nextPts };
            Invalidate();
        }
    }

    protected internal override void OnPointerReleased(PageLayerPointerArgs e)
    {
        if (_isDrawingRect)
        {
            e.Handled = true;
            _isDrawingRect = false;
            var r = NormalizeRect(_rectStart, new AnnotationPoint(e.PointInPage.X, e.PointInPage.Y));
            int page = Math.Max(0, _draftPageIndex);
            _draftPageIndex = -1;
            if (r.Width >= 4f && r.Height >= 4f)
            {
                AddAnnotation(new ImageAnnotation(
                    Id: ArcParts.NextId("ann"),
                    Number: 0,
                    Kind: AnnotationShapeKind.Rectangle,
                    Points: RectToCorners(r),
                    Label: "Rect " + NextNumber().ToString(CultureInfo.InvariantCulture),
                    Category: DefaultCategory,
                    ColorHex: DefaultColorHex,
                    PageIndex: page));
            }
            else
            {
                Invalidate();
            }
            return;
        }

        if (_draggingBody || _draggingVertex)
        {
            e.Handled = true;
            if (_dragSnapshotBefore is not null)
            {
                _undoStack.Push(_dragSnapshotBefore);
                _redoStack.Clear();
            }
            _draggingBody = false;
            _draggingVertex = false;
            _dragAnnotationIndex = -1;
            _dragVertexIndex = -1;
            _dragOrigin = null;
            _dragSnapshotBefore = null;
            NotifyChanged();
        }
    }

    protected internal override void OnPointerDragCancelled() => CancelDraft();

    private void PushUndoSnapshot()
    {
        _undoStack.Push(_annotations.ToArray());
        _redoStack.Clear();
    }

    private void NotifyChanged()
    {
        AnnotationsChanged?.Invoke(_annotations.ToArray());
        Invalidate();
    }

    private int FindIndex(string id)
    {
        for (int i = 0; i < _annotations.Count; i++)
        {
            if (string.Equals(_annotations[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private int NextNumber()
    {
        int max = 0;
        for (int i = 0; i < _annotations.Count; i++)
        {
            if (_annotations[i].Number > max) max = _annotations[i].Number;
        }
        return max + 1;
    }

    private static Rect NormalizeRect(AnnotationPoint a, AnnotationPoint b)
    {
        float x0 = MathF.Min(a.X, b.X);
        float y0 = MathF.Min(a.Y, b.Y);
        float x1 = MathF.Max(a.X, b.X);
        float y1 = MathF.Max(a.Y, b.Y);
        return new Rect(x0, y0, x1 - x0, y1 - y0);
    }

    internal static AnnotationPoint[] RectToCorners(Rect r) =>
    [
        new(r.Left, r.Top),
        new(r.Right, r.Top),
        new(r.Right, r.Bottom),
        new(r.Left, r.Bottom),
    ];

    private static bool PointInPolygon(Point pt, IReadOnlyList<AnnotationPoint> poly)
    {
        bool inside = false;
        int n = poly.Count;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            bool intersect = ((poly[i].Y > pt.Y) != (poly[j].Y > pt.Y))
                && (pt.X < (poly[j].X - poly[i].X) * (pt.Y - poly[i].Y) / ((poly[j].Y - poly[i].Y) + 1e-6f) + poly[i].X);
            if (intersect) inside = !inside;
        }
        return inside;
    }

    private static void DrawVertexHandle(DrawingContext dc, Point center, Color fill, Color stroke)
    {
        dc.FillCircle(center, VertexRadius, fill);
        dc.StrokeCircle(center, VertexRadius, stroke, s_handleStroke);
    }

    private static void DrawNumberBadge(DrawingContext dc, TextEngine? textEngine, Point center, int number, Color bg, Color fg)
    {
        dc.FillCircle(center, BadgeRadius, bg);
        dc.StrokeCircle(center, BadgeRadius, fg, new Stroke(1.25f));
        if (textEngine is not null)
        {
            string text = number.ToString(CultureInfo.InvariantCulture);
            var para = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontSize = 10f,
                    FontWeight = FontWeight.Bold,
                    Color = fg,
                },
                MaxLines = 1,
            };
            var layout = textEngine.CreateLayout(text, para, 28f);
            layout.Paint(dc, new Point(center.X - layout.Width * 0.5f, center.Y - layout.Height * 0.5f), new Paint(fg));
        }
    }

    private static Color ParseHexColor(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        string s = hex.Trim();
        if (s.StartsWith('#')) s = s[1..];
        if (s.Length == 6
            && byte.TryParse(s.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r)
            && byte.TryParse(s.AsSpan(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g)
            && byte.TryParse(s.AsSpan(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
        {
            return new Color(r / 255f, g / 255f, b / 255f, 1f);
        }
        return fallback;
    }
}

/// <summary>
/// Standalone image annotation workbench reusing <see cref="PageViewer"/> and <see cref="ImageAnnotationLayer"/>.
/// Supports image zoom/pan, rectangle / polygon / point drawing &amp; vertex editing, auto-numbering badges,
/// bidirectional selection sync with the annotation/result list, read-only vs edit mode, undo/redo,
/// AOT-safe JSON serialization, and an extensible side-by-side OCR / recognition comparison slot.
/// </summary>
public sealed partial class ImageAnnotator : Component
{
    private readonly ImageAnnotationLayer _layer = new();
    private readonly State<AnnotationTool> _tool = new(AnnotationTool.Select);
    private readonly State<string?> _selectedId = new((string?)null);
    private readonly State<int> _revision = new(0);

    private PageViewer? _viewer;
    private IReadOnlyList<ImageAnnotation>? _lastPropAnnotations;
    private string? _lastPropSelectedId;
    private bool _readyFired;

    public ImageAnnotator()
    {
        _layer.AnnotationsChanged += OnLayerAnnotationsChanged;
        _layer.SelectionChanged += OnLayerSelectionChanged;
    }

    // ---- Public Props ----

    /// <summary>Pages/images displayed in the embedded <see cref="PageViewer"/>.</summary>
    public IReadOnlyList<PageViewerPage> Pages { get; set; } = Array.Empty<PageViewerPage>();

    /// <summary>Optional on-demand <see cref="IPageSource"/> for the embedded <see cref="PageViewer"/>.</summary>
    public IPageSource? PageSource { get; set; }

    /// <summary>Controlled annotations list. Leave null for uncontrolled internal state.</summary>
    public IReadOnlyList<ImageAnnotation>? Annotations { get; set; }

    /// <summary>Initial uncontrolled annotations list.</summary>
    public IReadOnlyList<ImageAnnotation>? DefaultAnnotations { get; set; }

    /// <summary>Invoked whenever annotations change.</summary>
    public Action<IReadOnlyList<ImageAnnotation>>? AnnotationsChanged { get; set; }

    /// <summary>Controlled selected annotation ID.</summary>
    public string? SelectedAnnotationId { get; set; }

    /// <summary>Invoked whenever annotation selection changes (bidirectional canvas ↔ list sync).</summary>
    public Action<string?>? SelectedAnnotationIdChanged { get; set; }

    /// <summary>Disables creating, editing, or deleting annotations.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Height of the image viewport in logical pixels (default 420).</summary>
    public float ViewportHeight { get; set; } = 420f;

    /// <summary>Shows the annotation/result list sidebar (default true).</summary>
    public bool ShowAnnotationList { get; set; } = true;

    /// <summary>Shows auto-numbering badges on the canvas (default true).</summary>
    public bool ShowNumbers { get; set; } = true;

    /// <summary>Optional additional <see cref="PageLayer"/> overlays (e.g. <see cref="StampWatermarkLayer"/>).</summary>
    public IReadOnlyList<PageLayer>? ExtraLayers { get; set; }

    /// <summary>Optional static side-by-side OCR / recognition comparison slot.</summary>
    public Node? ComparisonSlot { get; set; }

    /// <summary>Optional reactive OCR / recognition comparison panel builder receiving the currently selected annotation.</summary>
    public Func<ImageAnnotation?, Node?>? ComparisonBuilder { get; set; }

    /// <summary>Heading text for the annotation list panel.</summary>
    public string ListTitle { get; set; } = "Annotations";

    /// <summary>Heading text for the optional OCR / comparison pane.</summary>
    public string ComparisonTitle { get; set; } = "Recognition Result";

    /// <summary>Invoked once when mounted for programmatic control or testing.</summary>
    public Action<ImageAnnotator>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Programmatic API ----

    /// <summary>Exposes the underlying <see cref="ImageAnnotationLayer"/>.</summary>
    public ImageAnnotationLayer Layer => _layer;

    /// <summary>Exposes the underlying <see cref="PageViewer"/> once mounted.</summary>
    public PageViewer? Viewer => _viewer;

    /// <summary>Active drawing tool.</summary>
    public AnnotationTool ActiveTool => _layer.Tool;

    /// <summary>True when Undo is available.</summary>
    public bool CanUndo => _layer.CanUndo;

    /// <summary>True when Redo is available.</summary>
    public bool CanRedo => _layer.CanRedo;

    public void SetTool(AnnotationTool tool)
    {
        _layer.Tool = tool;
        _tool.Value = tool;
    }

    public void Undo()
    {
        if (!ReadOnly) _layer.Undo();
    }

    public void Redo()
    {
        if (!ReadOnly) _layer.Redo();
    }

    public ImageAnnotation AddAnnotation(ImageAnnotation annotation) => _layer.AddAnnotation(annotation);

    public bool RemoveAnnotation(string id) => _layer.RemoveAnnotation(id);

    public void SelectAnnotation(string? id, bool scrollIntoView = true)
    {
        _layer.SelectedId = id;
        if (scrollIntoView && id is not null && _viewer is not null)
        {
            var ann = FindAnnotation(id);
            if (ann is not null)
            {
                _viewer.ScrollIntoView(ann.PageIndex, ann.Bounds(), animate: false);
            }
        }
    }

    public string ExportJson(string? imageId = null) => _layer.ExportJson(imageId);

    public void ImportJson(string json) => _layer.ImportJson(json);

    protected override void OnUnmount()
    {
        _layer.AnnotationsChanged -= OnLayerAnnotationsChanged;
        _layer.SelectionChanged -= OnLayerSelectionChanged;
        if (_viewer is not null)
        {
            _viewer.RemoveLayer(_layer);
            _viewer = null;
        }
    }

    protected override Node Build()
    {
        _ = _revision.Value;

        // Sync props into the layer without writing State<T> inside Build (zero AW1005)
        if (Annotations is not null && !ReferenceEquals(_lastPropAnnotations, Annotations))
        {
            _lastPropAnnotations = Annotations;
            _layer.SetAnnotations(Annotations);
        }
        else if (_lastPropAnnotations is null && DefaultAnnotations is not null && _layer.Annotations.Count == 0)
        {
            _lastPropAnnotations = DefaultAnnotations;
            _layer.SetAnnotations(DefaultAnnotations, resetHistory: true);
        }

        if (SelectedAnnotationId is not null && !string.Equals(_lastPropSelectedId, SelectedAnnotationId, StringComparison.Ordinal))
        {
            _lastPropSelectedId = SelectedAnnotationId;
            _layer.SelectedId = SelectedAnnotationId;
        }

        _layer.ReadOnly = ReadOnly;
        _layer.ShowNumbers = ShowNumbers;

        var activeTool = ReadOnly ? AnnotationTool.Select : _tool.Value;
        _layer.Tool = activeTool;

        var annotations = _layer.Annotations;
        string? selectedId = SelectedAnnotationId ?? _selectedId.Value ?? _layer.SelectedId;
        ImageAnnotation? selectedAnn = selectedId is not null ? FindAnnotation(selectedId) : null;

        var toolbar = BuildToolbar(activeTool, selectedAnn);

        var viewer = new PageViewer
        {
            Key = "annotator-viewer",
            Pages = Pages,
            PageSource = PageSource,
            ViewportHeight = ViewportHeight,
            ShowToolbar = true,
            OnReady = v =>
            {
                _viewer = v;
                v.AddLayer(_layer);
                if (ExtraLayers is not null)
                {
                    for (int i = 0; i < ExtraLayers.Count; i++) v.AddLayer(ExtraLayers[i]);
                }
                if (!_readyFired)
                {
                    _readyFired = true;
                    OnReady?.Invoke(this);
                }
            },
        };

        var mainChildren = new NodeList(3)
        {
            new Div { Class = "min-w-0 flex-1", Children = [viewer] },
        };

        if (ShowAnnotationList)
        {
            mainChildren.Add(BuildAnnotationListPanel(annotations, selectedId));
        }

        Node? comparisonNode = ComparisonBuilder is not null ? ComparisonBuilder(selectedAnn) : ComparisonSlot;
        if (comparisonNode is not null)
        {
            var compPanel = new Div
            {
                Role = Role.Region,
                AriaLabel = ComparisonTitle,
                Class = "flex w-64 shrink-0 flex-col gap-2 border-l border-border bg-surface-muted/40 p-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children =
                        [
                            ArcParts.Glyph(ArcIcons.ScanText, "size-3.5 text-secondary pointer-events-none"),
                            new UIText(ComparisonTitle) { Class = "text-xs font-semibold uppercase tracking-wide text-secondary" },
                        ],
                    },
                    comparisonNode,
                ],
            };
            compPanel.Attributes["data-slot"] = "arc-image-annotator-comparison";
            mainChildren.Add(compPanel);
        }

        var root = ArcParts.Style(
            new Div
            {
                Role = Role.Region,
                AriaLabel = "Image annotator",
                TabIndex = 0,
                OnKeyDown = HandleKeyDown,
                Children =
                [
                    toolbar,
                    new Div { Class = "flex min-w-0 flex-col lg:flex-row", Children = mainChildren },
                ],
            },
            "arc-image-annotator",
            "flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting outline-none",
            Class,
            Rest);
        root.Attributes["data-tool"] = activeTool.ToString().ToLowerInvariant();
        root.Attributes["data-readonly"] = ReadOnly ? "true" : "false";
        root.Attributes["data-count"] = annotations.Count.ToString(CultureInfo.InvariantCulture);
        if (selectedId is not null) root.Attributes["data-selected"] = selectedId;
        return root;
    }

    private Node BuildToolbar(AnnotationTool activeTool, ImageAnnotation? selectedAnn)
    {
        var tools = new NodeList(5)
        {
            BuildToolButton(AnnotationTool.Select, activeTool, "Select", ArcIcons.Move, "arc-annotator-tool-select", disabled: false),
            BuildToolButton(AnnotationTool.Rectangle, activeTool, "Rectangle", ArcIcons.Square, "arc-annotator-tool-rect", disabled: ReadOnly),
            BuildToolButton(AnnotationTool.Polygon, activeTool, "Polygon", ArcIcons.PenLine, "arc-annotator-tool-polygon", disabled: ReadOnly),
            BuildToolButton(AnnotationTool.Point, activeTool, "Point", ArcIcons.Plus, "arc-annotator-tool-point", disabled: ReadOnly),
        };

        if (!ReadOnly && _layer.DraftPolygonPointCount >= 3)
        {
            var finishBtn = new UIButton("Finish Polygon")
            {
                Class = "inline-flex h-7 items-center rounded-control bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer",
                OnClick = _ => _layer.CompletePolygon(),
            };
            finishBtn.Attributes["type"] = "button";
            finishBtn.Attributes["data-slot"] = "arc-annotator-finish-polygon";
            tools.Add(finishBtn);
        }

        var actions = new NodeList(4);
        if (ReadOnly)
        {
            var roBadge = new UIText("Read-only")
            {
                Class = "rounded-pill border border-border bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-secondary",
            };
            roBadge.Attributes["data-slot"] = "arc-annotator-readonly-badge";
            actions.Add(roBadge);
        }
        else
        {
            var undoBtn = ArcParts.IconButton(ArcIcons.Undo2, "Undo annotation", _ => Undo(), "size-7", disabled: !_layer.CanUndo);
            undoBtn.Attributes["data-slot"] = "arc-annotator-undo";
            actions.Add(undoBtn);

            var redoBtn = ArcParts.IconButton(ArcIcons.Redo2, "Redo annotation", _ => Redo(), "size-7", disabled: !_layer.CanRedo);
            redoBtn.Attributes["data-slot"] = "arc-annotator-redo";
            actions.Add(redoBtn);

            var delBtn = ArcParts.IconButton(
                ArcIcons.Trash2,
                "Delete selected annotation",
                _ => { if (selectedAnn is not null) _layer.RemoveAnnotation(selectedAnn.Id); },
                "size-7 hover:text-danger",
                disabled: selectedAnn is null);
            delBtn.Attributes["data-slot"] = "arc-annotator-delete";
            actions.Add(delBtn);
        }

        var bar = new Div
        {
            Role = Role.Toolbar,
            AriaLabel = "Annotation tools",
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border bg-surface-muted/40 px-3 py-2",
            Children =
            [
                new Div { Class = "flex flex-wrap items-center gap-1", Children = tools },
                new Div { Class = "flex items-center gap-1", Children = actions },
            ],
        };
        bar.Attributes["data-slot"] = "arc-image-annotator-toolbar";
        return bar;
    }

    private UIButton BuildToolButton(AnnotationTool tool, AnnotationTool activeTool, string label, AwAUI.Svg.SvgDocument icon, string slot, bool disabled)
    {
        bool active = tool == activeTool;
        var btn = new UIButton
        {
            Disabled = disabled,
            Class = ArcParts.Cn(
                "inline-flex h-7 items-center gap-1.5 rounded-control border px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40",
                active
                    ? "border-accent bg-accent text-accent-foreground"
                    : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ => SetTool(tool),
            Children =
            [
                ArcParts.Glyph(icon, "size-3.5 pointer-events-none"),
                new UIText(label),
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-pressed"] = active ? "true" : "false";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private Node BuildAnnotationListPanel(IReadOnlyList<ImageAnnotation> annotations, string? selectedId)
    {
        var listChildren = new NodeList(annotations.Count == 0 ? 1 : annotations.Count);
        if (annotations.Count == 0)
        {
            listChildren.Add(new UIText("No annotations yet.")
            {
                Class = "px-3 py-6 text-center text-xs text-muted",
            });
        }
        else
        {
            for (int i = 0; i < annotations.Count; i++)
            {
                var ann = annotations[i];
                bool selected = selectedId is not null && string.Equals(selectedId, ann.Id, StringComparison.Ordinal);

                var numBadge = new UIText(ann.Number.ToString(CultureInfo.InvariantCulture))
                {
                    Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-full text-[10px] font-bold text-white tabular-nums",
                    Style = "background-color: " + SanitizeHex(ann.ColorHex) + ";",
                };

                var labelChildren = new NodeList(2);
                if (selected && !ReadOnly)
                {
                    var labelInput = new UIInput
                    {
                        Value = ann.Label,
                        AriaLabel = "Annotation label " + ann.Number.ToString(CultureInfo.InvariantCulture),
                        Class = "h-6 w-full rounded-[5px] border border-accent bg-surface px-1.5 text-xs text-foreground outline-none",
                        OnClick = e => e.StopPropagation(),
                        OnInput = e => _layer.UpdateAnnotation(ann with { Label = e.Value ?? "" }),
                    };
                    labelInput.Attributes["data-slot"] = "arc-annotator-item-label-input";
                    labelChildren.Add(labelInput);
                }
                else
                {
                    labelChildren.Add(new UIText(string.IsNullOrWhiteSpace(ann.Label) ? ann.Kind.ToString() : ann.Label)
                    {
                        Class = "truncate text-xs font-medium text-foreground",
                    });
                }

                string meta = ann.Confidence is { } conf
                    ? string.Format(CultureInfo.InvariantCulture, "{0} · {1:0}%", ann.Kind, conf * 100.0)
                    : string.Format(CultureInfo.InvariantCulture, "{0} · P{1}", ann.Kind, ann.PageIndex + 1);
                labelChildren.Add(new UIText(meta) { Class = "truncate text-[10px] text-muted tabular-nums" });

                var rowChildren = new NodeList(3)
                {
                    numBadge,
                    new Div { Class = "flex min-w-0 flex-1 flex-col gap-0.5", Children = labelChildren },
                };
                if (!ReadOnly)
                {
                    var delBtn = ArcParts.IconButton(
                        ArcIcons.X,
                        "Delete annotation " + ann.Number.ToString(CultureInfo.InvariantCulture),
                        e =>
                        {
                            e.StopPropagation();
                            _layer.RemoveAnnotation(ann.Id);
                        },
                        "size-5 shrink-0");
                    delBtn.Attributes["data-slot"] = "arc-annotator-item-delete";
                    rowChildren.Add(delBtn);
                }

                var row = new Div
                {
                    Key = ann.Id,
                    Role = Role.ListItem,
                    TabIndex = 0,
                    Class = ArcParts.Cn(
                        "flex items-center gap-2 rounded-control border px-2.5 py-2 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        selected ? "border-accent bg-accent-subtle/60" : "border-border-subtle bg-surface hover:bg-surface-muted"),
                    OnClick = _ => SelectAnnotation(ann.Id),
                    OnKeyDown = e =>
                    {
                        if (e.Key is "Enter" or " ")
                        {
                            e.PreventDefault();
                            SelectAnnotation(ann.Id);
                        }
                    },
                    Children = rowChildren,
                };
                row.Attributes["data-slot"] = "arc-annotator-list-item";
                row.Attributes["data-id"] = ann.Id;
                row.Attributes["data-selected"] = selected ? "true" : "false";
                listChildren.Add(row);
            }
        }

        var list = new Div
        {
            Role = Role.List,
            AriaLabel = ListTitle,
            Class = "flex flex-col gap-1.5 overflow-y-auto",
            Children = listChildren,
        };

        var sidebar = new Div
        {
            Class = "flex w-full shrink-0 flex-col gap-2 border-t border-border bg-surface p-3 lg:w-60 lg:border-l lg:border-t-0",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new UIText(ListTitle) { Class = "text-xs font-semibold uppercase tracking-wide text-secondary" },
                        new UIText(annotations.Count.ToString(CultureInfo.InvariantCulture))
                        {
                            Class = "rounded-pill bg-surface-muted px-1.5 py-0.5 text-[10px] font-medium tabular-nums text-muted",
                        },
                    ],
                },
                list,
            ],
        };
        sidebar.Attributes["data-slot"] = "arc-image-annotator-list";
        return sidebar;
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (string.Equals(e.Target?.Tag, "input", StringComparison.OrdinalIgnoreCase)) return;

        bool mod = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (mod && e.Key is "z" or "Z" && !ReadOnly)
        {
            e.PreventDefault();
            if ((e.Modifiers & KeyModifiers.Shift) != 0) Redo();
            else Undo();
        }
        else if (e.Key == "Escape")
        {
            e.PreventDefault();
            _layer.CancelDraft();
            _layer.SelectedId = null;
        }
        else if (e.Key is "Delete" or "Backspace" && !ReadOnly && _layer.SelectedId is { } selId)
        {
            e.PreventDefault();
            _layer.RemoveAnnotation(selId);
        }
    }

    private void OnLayerAnnotationsChanged(IReadOnlyList<ImageAnnotation> next)
    {
        _revision.Value = _revision.Peek() + 1;
        AnnotationsChanged?.Invoke(next);
    }

    private void OnLayerSelectionChanged(string? id)
    {
        if (SelectedAnnotationId is null)
        {
            _selectedId.Value = id;
        }
        else
        {
            _revision.Value = _revision.Peek() + 1;
        }
        SelectedAnnotationIdChanged?.Invoke(id);
    }

    private ImageAnnotation? FindAnnotation(string id)
    {
        var list = _layer.Annotations;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal)) return list[i];
        }
        return null;
    }

    private static string SanitizeHex(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "#2F6BFF";
        string s = raw.Trim();
        if (s.StartsWith('#') && s.Length is 4 or 7 or 9) return s;
        return "#2F6BFF";
    }
}
