using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>Visual content type of a <see cref="StampWatermarkItem"/>.</summary>
public enum StampKind
{
    Text,
    Image,
    Svg,
}

/// <summary>Multi-page placement rule for a <see cref="StampWatermarkItem"/>.</summary>
public enum StampPageRule
{
    AllPages,
    SinglePage,
    PageRange,
}

/// <summary>Display vs interactive editing mode for <see cref="StampWatermarkLayer"/>.</summary>
public enum StampLayerMode
{
    Edit,
    Preview,
}

/// <summary>Interactive manipulation handle hit-tested on the selected stamp.</summary>
public enum StampHandle
{
    None,
    Body,
    TopLeft,
    TopRight,
    BottomRight,
    BottomLeft,
    Rotate,
}

/// <summary>Immutable descriptor for one stamp or watermark drawn on a <see cref="PageViewer"/> page.</summary>
public sealed record StampWatermarkItem(
    string Id,
    StampKind Kind,
    float X,
    float Y,
    float Width = 144f,
    float Height = 56f,
    float RotationDegrees = -18f,
    float Opacity = 0.72f,
    StampPageRule PageRule = StampPageRule.AllPages,
    int PageIndex = 0,
    int PageRangeStart = 0,
    int PageRangeEnd = 0,
    string? PageRangeExpression = null,
    bool Locked = false,
    string? Text = null,
    Bitmap? Image = null,
    SvgDocument? Svg = null,
    Color? Tint = null,
    float FontSize = 18f,
    string? PresetId = null)
{
    /// <summary>Center point of the stamp in page DIPs.</summary>
    public Point Center => new(X + Width * 0.5f, Y + Height * 0.5f);

    /// <summary>Returns true when this stamp should appear on zero-based <paramref name="pageIndex"/>.</summary>
    public bool MatchesPage(int pageIndex)
    {
        if (pageIndex < 0) return false;
        return PageRule switch
        {
            StampPageRule.AllPages => true,
            StampPageRule.SinglePage => pageIndex == PageIndex,
            StampPageRule.PageRange => !string.IsNullOrWhiteSpace(PageRangeExpression)
                ? MatchesRangeExpression(pageIndex + 1, PageRangeExpression!)
                : pageIndex >= Math.Min(PageRangeStart, PageRangeEnd) && pageIndex <= Math.Max(PageRangeStart, PageRangeEnd),
            _ => false,
        };
    }

    private static bool MatchesRangeExpression(int oneBasedPage, string expression)
    {
        var tokens = expression.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (int i = 0; i < tokens.Length; i++)
        {
            string tok = tokens[i];
            int dash = tok.IndexOf('-', StringComparison.Ordinal);
            if (dash > 0)
            {
                if (int.TryParse(tok.AsSpan(0, dash).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int start)
                    && int.TryParse(tok.AsSpan(dash + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int end))
                {
                    if (oneBasedPage >= Math.Min(start, end) && oneBasedPage <= Math.Max(start, end))
                    {
                        return true;
                    }
                }
            }
            else if (int.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out int single) && single == oneBasedPage)
            {
                return true;
            }
        }
        return false;
    }
}

/// <summary>Built-in text and SVG stamp/watermark presets for <see cref="StampWatermarkLayer"/>.</summary>
public static class StampPresets
{
    private static SvgDocument? s_officialSeal;
    private static SvgDocument? s_approvedBadge;
    private static SvgDocument? s_warningSeal;

    public static SvgDocument OfficialSealSvg => s_officialSeal ??= SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 120 120\" fill=\"none\" stroke=\"currentColor\">" +
        "<circle cx=\"60\" cy=\"60\" r=\"52\" stroke-width=\"4\"/>" +
        "<circle cx=\"60\" cy=\"60\" r=\"42\" stroke-width=\"1.5\" stroke-dasharray=\"4 3\"/>" +
        "<path d=\"M60 28 L67 49 L89 49 L71 62 L78 83 L60 70 L42 83 L49 62 L31 49 L53 49 Z\" fill=\"currentColor\" stroke=\"none\"/>" +
        "</svg>");

    public static SvgDocument ApprovedBadgeSvg => s_approvedBadge ??= SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 140 56\" fill=\"none\" stroke=\"currentColor\">" +
        "<rect x=\"4\" y=\"4\" width=\"132\" height=\"48\" rx=\"8\" stroke-width=\"3.5\"/>" +
        "<rect x=\"10\" y=\"10\" width=\"120\" height=\"36\" rx=\"4\" stroke-width=\"1.2\"/>" +
        "<path d=\"M28 29 L38 38 L56 19\" stroke-width=\"4\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>" +
        "</svg>");

    public static SvgDocument WarningSealSvg => s_warningSeal ??= SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 120 104\" fill=\"none\" stroke=\"currentColor\">" +
        "<path d=\"M60 8 L112 96 H8 Z\" stroke-width=\"4\" stroke-linejoin=\"round\"/>" +
        "<line x1=\"60\" y1=\"36\" x2=\"60\" y2=\"68\" stroke-width=\"5\" stroke-linecap=\"round\"/>" +
        "<circle cx=\"60\" cy=\"82\" r=\"3.5\" fill=\"currentColor\" stroke=\"none\"/>" +
        "</svg>");

    /// <summary>Creates a preset red <c>CONFIDENTIAL</c> watermark stamp.</summary>
    public static StampWatermarkItem Confidential(float x = 120f, float y = 200f, StampPageRule rule = StampPageRule.AllPages, int pageIndex = 0)
        => new(ArcParts.NextId("stamp"), StampKind.Text, x, y, 180f, 54f, -22f, 0.45f, rule, pageIndex, Text: "CONFIDENTIAL", Tint: Rgba(220, 38, 38, 255), FontSize: 18f, PresetId: "confidential");

    /// <summary>Creates a preset green <c>APPROVED</c> text stamp.</summary>
    public static StampWatermarkItem Approved(float x = 120f, float y = 160f, StampPageRule rule = StampPageRule.SinglePage, int pageIndex = 0)
        => new(ArcParts.NextId("stamp"), StampKind.Text, x, y, 152f, 48f, -12f, 0.85f, rule, pageIndex, Text: "APPROVED", Tint: Rgba(22, 163, 74, 255), FontSize: 19f, PresetId: "approved");

    /// <summary>Creates a preset slate <c>DRAFT</c> watermark stamp.</summary>
    public static StampWatermarkItem Draft(float x = 140f, float y = 220f, StampPageRule rule = StampPageRule.AllPages, int pageIndex = 0)
        => new(ArcParts.NextId("stamp"), StampKind.Text, x, y, 136f, 48f, -24f, 0.35f, rule, pageIndex, Text: "DRAFT", Tint: Rgba(100, 116, 139, 255), FontSize: 22f, PresetId: "draft");

    /// <summary>Creates a preset circular official SVG seal stamp.</summary>
    public static StampWatermarkItem OfficialSeal(float x = 220f, float y = 320f, StampPageRule rule = StampPageRule.SinglePage, int pageIndex = 0)
        => new(ArcParts.NextId("stamp"), StampKind.Svg, x, y, 96f, 96f, -8f, 0.82f, rule, pageIndex, Svg: OfficialSealSvg, Tint: Rgba(185, 28, 28, 255), PresetId: "official-seal");

    /// <summary>Creates a preset approval SVG badge stamp.</summary>
    public static StampWatermarkItem ApprovedBadge(float x = 180f, float y = 320f, StampPageRule rule = StampPageRule.SinglePage, int pageIndex = 0)
        => new(ArcParts.NextId("stamp"), StampKind.Svg, x, y, 140f, 56f, -6f, 0.88f, rule, pageIndex, Svg: ApprovedBadgeSvg, Tint: Rgba(21, 128, 61, 255), PresetId: "approved-badge");

    /// <summary>Creates a preset warning SVG seal stamp.</summary>
    public static StampWatermarkItem WarningSeal(float x = 180f, float y = 240f, StampPageRule rule = StampPageRule.AllPages, int pageIndex = 0)
        => new(ArcParts.NextId("stamp"), StampKind.Svg, x, y, 88f, 76f, 0f, 0.72f, rule, pageIndex, Svg: WarningSealSvg, Tint: Rgba(217, 119, 6, 255), PresetId: "warning-seal");

    /// <summary>Returns all built-in stamp presets positioned for quick insertion.</summary>
    public static IReadOnlyList<StampWatermarkItem> All(int pageIndex = 0) =>
    [
        Confidential(pageIndex: pageIndex),
        Approved(pageIndex: pageIndex),
        Draft(pageIndex: pageIndex),
        OfficialSeal(pageIndex: pageIndex),
        ApprovedBadge(pageIndex: pageIndex),
        WarningSeal(pageIndex: pageIndex),
    ];

    private static Color Rgba(byte r, byte g, byte b, byte a) => new(r / 255f, g / 255f, b / 255f, a / 255f);
}

/// <summary>
/// Interactive <see cref="PageLayer"/> overlay providing draggable, corner-resizable, rotatable, lockable text/image/SVG
/// stamps and watermarks with opacity control, multi-page placement rules (<c>AllPages</c>/<c>SinglePage</c>/<c>PageRange</c>),
/// built-in presets, and Preview vs Edit mode. 100% NativeAOT-safe.
/// </summary>
public sealed class StampWatermarkLayer : PageLayer
{
    private const float RotateStemLength = 24f;
    private const float HandleRadius = 6f;
    private const float HandleHitRadius = 11f;
    private const float MinWidth = 28f;
    private const float MinHeight = 18f;

    private static readonly float[] s_selectDashes = [4f, 3f];
    private static readonly Stroke s_selectStroke = new(1.25f, StrokeCap.Butt, StrokeJoin.Miter, dashes: s_selectDashes);
    private static readonly Stroke s_handleStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_borderOuter = new(2.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_borderInner = new(1f, StrokeCap.Round, StrokeJoin.Round);

    private readonly List<StampWatermarkItem> _items = new();
    private readonly Dictionary<(SvgDocument, Color, int, int), DisplayList> _svgCache = new();
    private StampLayerMode _mode = StampLayerMode.Edit;
    private string? _selectedId;

    // Active drag state
    private bool _dragging;
    private StampHandle _activeHandle;
    private int _dragItemIndex = -1;
    private int _dragPageIndex = -1;
    private Point _dragStartPage;
    private StampWatermarkItem? _dragOrigin;
    private float _dragStartAngleRad;

    /// <summary>Current stamp and watermark items.</summary>
    public IReadOnlyList<StampWatermarkItem> Items => _items;

    /// <summary>Interactive editing mode (<see cref="StampLayerMode.Edit"/> or <see cref="StampLayerMode.Preview"/>).</summary>
    public StampLayerMode Mode
    {
        get => _mode;
        set
        {
            if (_mode == value) return;
            _mode = value;
            CancelDrag();
            Invalidate();
        }
    }

    /// <summary>Currently selected stamp ID, if any.</summary>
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

    /// <summary>Raised whenever items are added, removed, moved, resized, rotated, locked, or replaced.</summary>
    public event Action<IReadOnlyList<StampWatermarkItem>>? ItemsChanged;

    /// <summary>Raised whenever <see cref="SelectedId"/> changes.</summary>
    public event Action<string?>? SelectionChanged;

    /// <summary>Replaces all items with <paramref name="items"/>.</summary>
    public void SetItems(IReadOnlyList<StampWatermarkItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _items.Clear();
        _items.AddRange(items);
        if (_selectedId is not null && FindIndex(_selectedId) < 0)
        {
            _selectedId = null;
            SelectionChanged?.Invoke(null);
        }
        NotifyItemsChanged();
    }

    /// <summary>Adds a stamp/watermark item and optionally selects it.</summary>
    public void AddItem(StampWatermarkItem item, bool select = true)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
        if (select)
        {
            _selectedId = item.Id;
            SelectionChanged?.Invoke(_selectedId);
        }
        NotifyItemsChanged();
    }

    /// <summary>Removes the item with the given <paramref name="id"/>.</summary>
    public bool RemoveItem(string id)
    {
        int idx = FindIndex(id);
        if (idx < 0) return false;
        _items.RemoveAt(idx);
        if (string.Equals(_selectedId, id, StringComparison.Ordinal))
        {
            _selectedId = null;
            SelectionChanged?.Invoke(null);
        }
        NotifyItemsChanged();
        return true;
    }

    /// <summary>Updates an existing item by matching <see cref="StampWatermarkItem.Id"/>.</summary>
    public bool UpdateItem(StampWatermarkItem updated)
    {
        ArgumentNullException.ThrowIfNull(updated);
        int idx = FindIndex(updated.Id);
        if (idx < 0) return false;
        _items[idx] = updated;
        NotifyItemsChanged();
        return true;
    }

    /// <summary>Toggles the locked state of the specified item.</summary>
    public bool ToggleLock(string id)
    {
        int idx = FindIndex(id);
        if (idx < 0) return false;
        _items[idx] = _items[idx] with { Locked = !_items[idx].Locked };
        NotifyItemsChanged();
        return true;
    }

    /// <summary>Hit-tests a page-coordinate point against items visible on <paramref name="pageIndex"/> (top-most first).</summary>
    public int HitTestItem(int pageIndex, Point pointInPage)
    {
        for (int i = _items.Count - 1; i >= 0; i--)
        {
            var item = _items[i];
            if (!item.MatchesPage(pageIndex)) continue;
            var local = WorldToLocal(item, pointInPage);
            if (MathF.Abs(local.X) <= item.Width * 0.5f + 4f && MathF.Abs(local.Y) <= item.Height * 0.5f + 4f)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Hit-tests manipulation handles of <paramref name="item"/> in page DIPs.</summary>
    public StampHandle HitTestHandle(StampWatermarkItem item, Point pointInPage, float scale = 1f)
    {
        var local = WorldToLocal(item, pointInPage);
        float hw = item.Width * 0.5f;
        float hh = item.Height * 0.5f;
        float invScale = scale > 0.1f ? 1f / scale : 1f;
        float hitR = HandleHitRadius * invScale;

        // Rotate handle lollipop above top edge
        if (Distance(local, new Point(0f, -hh - RotateStemLength * invScale)) <= hitR) return StampHandle.Rotate;
        if (Distance(local, new Point(-hw, -hh)) <= hitR) return StampHandle.TopLeft;
        if (Distance(local, new Point(hw, -hh)) <= hitR) return StampHandle.TopRight;
        if (Distance(local, new Point(hw, hh)) <= hitR) return StampHandle.BottomRight;
        if (Distance(local, new Point(-hw, hh)) <= hitR) return StampHandle.BottomLeft;
        if (MathF.Abs(local.X) <= hw + 3f * invScale && MathF.Abs(local.Y) <= hh + 3f * invScale) return StampHandle.Body;
        return StampHandle.None;
    }

    protected internal override void Render(DrawingContext context, in PageLayerContext page)
    {
        float scale = (float)Math.Max(0.05, page.Scale);
        var tokens = ArcThemeManager.PeekTokens();
        var textEngine = CurrentTextEngine;

        for (int i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            if (!item.MatchesPage(page.PageIndex)) continue;

            float opacity = Math.Clamp(item.Opacity, 0f, 1f);
            if (opacity <= 0.005f) continue;

            float cx = page.PageBounds.X + (item.X + item.Width * 0.5f) * scale;
            float cy = page.PageBounds.Y + (item.Y + item.Height * 0.5f) * scale;
            float drawW = Math.Max(4f, item.Width * scale);
            float drawH = Math.Max(4f, item.Height * scale);
            float rad = item.RotationDegrees * (MathF.PI / 180f);
            Color baseTint = item.Tint ?? tokens.Danger;
            Color ink = ArcColor.WithOpacity(baseTint, opacity);

            context.Save();
            var xform = Matrix3x2.CreateRotation(rad) * Matrix3x2.CreateTranslation(cx, cy);
            context.Transform(in xform);

            var localRect = new Rect(-drawW * 0.5f, -drawH * 0.5f, drawW, drawH);
            switch (item.Kind)
            {
                case StampKind.Image when item.Image is { IsDisposed: false } bmp:
                    context.DrawImage(bmp, new Rect(0f, 0f, bmp.Width, bmp.Height), localRect, ImageSampling.Linear);
                    break;

                case StampKind.Svg when item.Svg is { } svg:
                    DrawCachedSvg(context, svg, localRect, ink);
                    break;

                default:
                    DrawTextStamp(context, textEngine, item, localRect, scale, ink);
                    break;
            }

            // Selection chrome & handles (only in Edit mode)
            if (_mode == StampLayerMode.Edit && string.Equals(_selectedId, item.Id, StringComparison.Ordinal))
            {
                Color accent = item.Locked ? tokens.TextMuted : tokens.Accent;
                context.StrokeRect(new Rect(localRect.X - 2f, localRect.Y - 2f, localRect.Width + 4f, localRect.Height + 4f), accent, s_selectStroke);

                if (!item.Locked)
                {
                    DrawHandle(context, new Point(localRect.Left, localRect.Top), tokens.Surface, accent);
                    DrawHandle(context, new Point(localRect.Right, localRect.Top), tokens.Surface, accent);
                    DrawHandle(context, new Point(localRect.Right, localRect.Bottom), tokens.Surface, accent);
                    DrawHandle(context, new Point(localRect.Left, localRect.Bottom), tokens.Surface, accent);

                    // Rotation stem + handle
                    var stemStart = new Point(0f, localRect.Top - 2f);
                    var rotCenter = new Point(0f, localRect.Top - RotateStemLength);
                    var stem = new PathBuilder();
                    stem.MoveTo(stemStart);
                    stem.LineTo(rotCenter);
                    context.StrokePath(stem.ToPath(), accent, s_handleStroke);
                    DrawHandle(context, rotCenter, accent, tokens.Surface);
                }
            }

            context.Restore();
        }
    }

    protected internal override void OnPointerPressed(PageLayerPointerArgs e)
    {
        if (_mode != StampLayerMode.Edit) return;

        // First test handles on currently selected stamp
        if (_selectedId is not null)
        {
            int selIdx = FindIndex(_selectedId);
            if (selIdx >= 0)
            {
                var sel = _items[selIdx];
                if (sel.MatchesPage(e.PageIndex))
                {
                    var handle = HitTestHandle(sel, e.PointInPage);
                    if (handle != StampHandle.None)
                    {
                        e.Handled = true;
                        if (sel.Locked) return;
                        BeginDrag(selIdx, e.PageIndex, handle, e.PointInPage, sel);
                        return;
                    }
                }
            }
        }

        int hitIdx = HitTestItem(e.PageIndex, e.PointInPage);
        if (hitIdx >= 0)
        {
            var item = _items[hitIdx];
            SelectedId = item.Id;
            e.Handled = true;
            if (!item.Locked)
            {
                BeginDrag(hitIdx, e.PageIndex, StampHandle.Body, e.PointInPage, item);
            }
            return;
        }

        if (_selectedId is not null)
        {
            SelectedId = null;
        }
    }

    protected internal override void OnPointerMoved(PageLayerPointerArgs e)
    {
        if (!_dragging || _mode != StampLayerMode.Edit || _dragOrigin is null || (uint)_dragItemIndex >= (uint)_items.Count)
        {
            return;
        }
        e.Handled = true;
        var origin = _dragOrigin;
        StampWatermarkItem updated;

        switch (_activeHandle)
        {
            case StampHandle.Body:
            {
                float dx = e.PointInPage.X - _dragStartPage.X;
                float dy = e.PointInPage.Y - _dragStartPage.Y;
                updated = origin with { X = origin.X + dx, Y = origin.Y + dy };
                break;
            }
            case StampHandle.Rotate:
            {
                var center = origin.Center;
                float angleNow = MathF.Atan2(e.PointInPage.Y - center.Y, e.PointInPage.X - center.X);
                float deltaDeg = (angleNow - _dragStartAngleRad) * (180f / MathF.PI);
                updated = origin with { RotationDegrees = origin.RotationDegrees + deltaDeg };
                break;
            }
            default:
            {
                var localNow = WorldToLocal(origin, e.PointInPage);
                float newW = MathF.Max(MinWidth, MathF.Abs(localNow.X) * 2f);
                float newH = MathF.Max(MinHeight, MathF.Abs(localNow.Y) * 2f);
                var center = origin.Center;
                updated = origin with
                {
                    Width = newW,
                    Height = newH,
                    X = center.X - newW * 0.5f,
                    Y = center.Y - newH * 0.5f,
                };
                break;
            }
        }

        _items[_dragItemIndex] = updated;
        Invalidate();
    }

    protected internal override void OnPointerReleased(PageLayerPointerArgs e)
    {
        if (!_dragging) return;
        e.Handled = true;
        CancelDrag();
        NotifyItemsChanged();
    }

    protected internal override void OnPointerDragCancelled()
    {
        CancelDrag();
    }

    private void BeginDrag(int itemIndex, int pageIndex, StampHandle handle, Point startPage, StampWatermarkItem origin)
    {
        _dragging = true;
        _dragItemIndex = itemIndex;
        _dragPageIndex = pageIndex;
        _activeHandle = handle;
        _dragStartPage = startPage;
        _dragOrigin = origin;
        var center = origin.Center;
        _dragStartAngleRad = MathF.Atan2(startPage.Y - center.Y, startPage.X - center.X);
    }

    private void CancelDrag()
    {
        _dragging = false;
        _dragItemIndex = -1;
        _dragPageIndex = -1;
        _activeHandle = StampHandle.None;
        _dragOrigin = null;
    }

    private void NotifyItemsChanged()
    {
        ItemsChanged?.Invoke(_items.ToArray());
        Invalidate();
    }

    private int FindIndex(string id)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private void DrawCachedSvg(DrawingContext dc, SvgDocument svg, Rect target, Color ink)
    {
        var key = (svg, ink, Math.Max(1, (int)MathF.Round(target.Width)), Math.Max(1, (int)MathF.Round(target.Height)));
        if (!_svgCache.TryGetValue(key, out var list))
        {
            if (_svgCache.Count > 64) _svgCache.Clear();
            list = svg.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = ink, ClipToViewport = false });
            _svgCache[key] = list;
        }
        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    private static void DrawTextStamp(DrawingContext dc, TextEngine? textEngine, StampWatermarkItem item, Rect localRect, float scale, Color ink)
    {
        var outer = new RoundRect(localRect, 6f);
        dc.FillRoundRect(outer, ArcColor.WithOpacity(ink, 0.08));
        dc.StrokeRoundRect(outer, ink, s_borderOuter);

        if (localRect.Width > 16f && localRect.Height > 14f)
        {
            var inner = new Rect(localRect.X + 4f, localRect.Y + 4f, localRect.Width - 8f, localRect.Height - 8f);
            dc.StrokeRoundRect(new RoundRect(inner, 3f), ArcColor.WithOpacity(ink, 0.72), s_borderInner);
        }

        string label = string.IsNullOrWhiteSpace(item.Text) ? "STAMP" : item.Text!;
        if (textEngine is not null)
        {
            var para = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontSize = Math.Max(8f, item.FontSize * scale),
                    FontWeight = FontWeight.Bold,
                    Color = ink,
                },
                MaxLines = 1,
                Ellipsis = ParagraphStyle.HorizontalEllipsis,
            };
            var layout = textEngine.CreateLayout(label, para, Math.Max(12f, localRect.Width - 12f));
            var origin = new Point(-layout.Width * 0.5f, -layout.Height * 0.5f);
            layout.Paint(dc, origin, new Paint(ink));
        }
    }

    private static void DrawHandle(DrawingContext dc, Point center, Color fill, Color stroke)
    {
        dc.FillCircle(center, HandleRadius, fill);
        dc.StrokeCircle(center, HandleRadius, stroke, s_handleStroke);
    }

    private static Point WorldToLocal(StampWatermarkItem item, Point world)
    {
        var c = item.Center;
        float dx = world.X - c.X;
        float dy = world.Y - c.Y;
        float rad = -item.RotationDegrees * (MathF.PI / 180f);
        float cos = MathF.Cos(rad);
        float sin = MathF.Sin(rad);
        return new Point(dx * cos - dy * sin, dx * sin + dy * cos);
    }

    private static float Distance(Point a, Point b)
    {
        float dx = a.X - b.X;
        float dy = a.Y - b.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}
