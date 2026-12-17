using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Tailwind;
using AwAUI.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Terminal;

public enum TerminalCursorBlink
{
    Off,
    On,
    Program,
}

public enum TerminalUnfocusedCursorStyle
{
    None,
    Hollow,
    Solid,
}

/// <summary>
/// Interactive VT100/ANSI/xterm terminal view component for AwAUI backed by <see cref="ITerminalBackend"/>
/// (defaulting to a built-in pure-managed <see cref="ManagedVtBackend"/>). Supports SGR 16/256/TrueColor,
/// native GPU/AwAUI.Text monospace rendering with ASCII <see cref="GlyphRun"/> batching and full Unicode/CJK shaping,
/// row caching, box-drawing custom glyphs, cursor shapes, decorations, selection, search highlights,
/// keyboard encoding, and IME composition preview.
/// </summary>
public sealed partial class TerminalView : Component
{
    [ThreadStatic]
    private static List<ushort>? t_glyphScratch;
    [ThreadStatic]
    private static List<Point>? t_posScratch;
    [ThreadStatic]
    private static List<Rect>? t_rectScratch;
    [ThreadStatic]
    private static List<LineSegment>? t_lineScratch;
    [ThreadStatic]
    private static List<TerminalRowCache.CachedRow>? t_cachedRowsScratch;
    [ThreadStatic]
    private static Dictionary<Color, List<Rect>>? t_bgBatchScratch;
    [ThreadStatic]
    private static List<List<Rect>>? t_bgPoolScratch;
    [ThreadStatic]
    private static List<LineSegment>? t_customLinesScratch;
    [ThreadStatic]
    private static List<Rect>? t_customRectsScratch;

    internal struct TerminalRenderStats
    {
        public int GlyphRunBatches;
        public int ShapedLayoutDraws;
        public int FallbackGlyphDraws;
    }

    private readonly State<int> _revision = new(0);
    private readonly State<string?> _localImeText = new((string?)null);
    private readonly Ref<Element> _surfaceRef = new();
    private readonly TerminalRowCache _rowCache = new();
    private readonly TerminalGlyphLayoutCache _glyphLayoutCache = new();
    private ManagedVtBackend? _ownedBackend;
    private ITerminalBackend? _subscribedBackend;
    private TerminalTextMetrics? _resolvedTextMetrics;
    private string? _cachedFontFamily;
    private bool _selecting;
    private ViewportPoint _dragAnchor;
    private ViewportPoint _lastDragPt;
    private int _lastCols = -1;
    private int _lastRows = -1;
    private int _lastReportedCols = -1;
    private int _lastReportedRows = -1;
    private Rect _lastMeasuredContentBox;
    private bool? _nativeFocused;
    private int _buildCount;
    private int _paintVersion;
    private readonly Action<DrawingSurfacePaintContext> _drawTerminal;

    internal int BuildCount => _buildCount;
    internal int LastGlyphRunBatchCount { get; private set; }
    internal int LastShapedLayoutDrawCount { get; private set; }
    internal int LastFallbackGlyphDrawCount { get; private set; }
    internal bool UsedRealTextMetrics => _resolvedTextMetrics is not null;
    internal int CachedGlyphLayoutCount => _glyphLayoutCache.Count;

    public TerminalView()
    {
        _drawTerminal = PaintTerminalSurface;
    }

    public ITerminalBackend? Backend { get; set; }
    public float FontSize { get; set; } = 13f;
    public string FontFamily { get; set; } = "ui-monospace, SFMono-Regular, Menlo, monospace";
    public double LineHeight { get; set; } = 1.25;
    public bool BoldIsBright { get; set; }
    public bool TextBlink { get; set; } = true;
    public bool CustomGlyphs { get; set; } = true;
    public double MinimumContrastRatio { get; set; } = 1.0;
    public TerminalCursorBlink CursorBlink { get; set; } = TerminalCursorBlink.Program;
    public TerminalUnfocusedCursorStyle UnfocusedCursorStyle { get; set; } = TerminalUnfocusedCursorStyle.Hollow;
    public float CursorBarWidth { get; set; } = 2f;
    public Color? CursorTextColor { get; set; }
    public IReadOnlyList<CellSpan>? HoveredLink { get; set; }
    public Color? LinkForeground { get; set; }
    public bool IsFocused { get; set; } = true;
    public string? ImeCompositionText { get; set; }
    public float Width { get; set; } = 720f;
    public float Height { get; set; } = 400f;
    public float Padding { get; set; } = 8f;
    public bool ShowHeader { get; set; }

    /// <summary>
    /// When <see langword="true"/> (default), wraps the terminal in a rounded panel border.
    /// Set to <see langword="false"/> to embed flat and borderless inside IDE panels.
    /// </summary>
    public bool ShowBorder { get; set; } = true;

    /// <summary>
    /// When <see langword="true"/> (or when <see cref="Width"/>/<see cref="Height"/> is <see cref="float.NaN"/> or &lt;= 0),
    /// expands the terminal surface to fill its parent container dynamically.
    /// </summary>
    public bool FillContainer { get; set; }

    /// <summary>
    /// Raised whenever the measured terminal grid dimensions <c>(cols, rows)</c> derived from the surface content box
    /// and real font <see cref="CellMetrics"/> change.
    /// </summary>
    public Action<int, int>? OnViewportSizeChanged { get; set; }

    public Action<byte[]>? OnData { get; set; }
    public Action<string>? OnTitleChanged { get; set; }
    public Action? OnBell { get; set; }
    public Action<string>? OnLinkClick { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public TerminalRowCache RowCache => _rowCache;

    public ITerminalBackend ActiveBackend => Backend ?? (_ownedBackend ??= new ManagedVtBackend());

    public CellMetrics Metrics => ResolveTextMetrics()?.CellMetrics ?? CellMetrics.FromFont(FontSize, LineHeight);

    protected override void OnUnmount()
    {
        Unsubscribe();
        _glyphLayoutCache.Clear();
        _resolvedTextMetrics = null;
        _cachedFontFamily = null;
        _nativeFocused = null;
        _ownedBackend?.Dispose();
        _ownedBackend = null;
    }

    /// <summary>Focuses the terminal surface so keyboard input routes into <see cref="OnData"/>.</summary>
    public void FocusTerminal()
    {
        _surfaceRef.Current?.Focus();
    }

    /// <summary>Sends a keyboard event through the backend encoder and emits encoded bytes to <see cref="OnData"/>.</summary>
    public byte[] HandleKeyInput(TerminalKeyEvent keyEvent)
    {
        var bytes = ActiveBackend.EncodeKey(keyEvent);
        if (bytes.Length > 0)
        {
            OnData?.Invoke(bytes);
        }
        return bytes;
    }

    /// <summary>Updates the active IME preedit composition string.</summary>
    public void UpdateImeComposition(string? preedit)
    {
        _localImeText.Value = preedit;
    }

    /// <summary>Commits IME text directly into the terminal input stream.</summary>
    public byte[] CommitImeText(string text)
    {
        if (string.IsNullOrEmpty(text)) return [];
        _localImeText.Value = null;
        var bytes = System.Text.Encoding.UTF8.GetBytes(text);
        OnData?.Invoke(bytes);
        _revision.Value = _revision.Peek() + 1;
        return bytes;
    }

    private TerminalTextMetrics? ResolveTextMetrics(TextEngine? engineOverride = null)
    {
        var engine = engineOverride ?? (_surfaceRef.Current as DrawingSurfaceElement)?.TextEngine ?? Root?.TextEngine;
        if (engine is null)
        {
            return null;
        }

        float fs = Math.Clamp(FontSize, 8f, 48f);
        double lh = Math.Clamp(LineHeight, 0.9, 2.5);
        if (_resolvedTextMetrics is { } cached
            && ReferenceEquals(cached.Engine, engine)
            && string.Equals(_cachedFontFamily, FontFamily, StringComparison.Ordinal)
            && MathF.Abs(cached.FontSize - fs) < 0.001f
            && Math.Abs(cached.LineHeightRatio - lh) < 0.0001)
        {
            return cached;
        }

        _cachedFontFamily = FontFamily;
        _resolvedTextMetrics = TerminalTextMetrics.GetOrCreate(engine, FontFamily, fs, lh);
        return _resolvedTextMetrics;
    }

    private void SyncSubscription(ITerminalBackend backend)
    {
        if (ReferenceEquals(_subscribedBackend, backend)) return;
        Unsubscribe();
        _subscribedBackend = backend;
        backend.FrameChanged += OnBackendFrameChanged;
        backend.TitleChanged += OnBackendTitleChanged;
        backend.Bell += OnBackendBell;
    }

    private void Unsubscribe()
    {
        if (_subscribedBackend is not null)
        {
            _subscribedBackend.FrameChanged -= OnBackendFrameChanged;
            _subscribedBackend.TitleChanged -= OnBackendTitleChanged;
            _subscribedBackend.Bell -= OnBackendBell;
            _subscribedBackend = null;
        }
    }

    private void OnBackendFrameChanged(object? sender, EventArgs e)
    {
        if (_surfaceRef.Current is DrawingSurfaceElement surf
            && _subscribedBackend is { } b
            && b.Columns == _lastCols
            && b.Rows == _lastRows)
        {
            surf.InvalidatePaint();
            return;
        }
        _revision.Value = _revision.Peek() + 1;
    }

    private void InvalidateSurface()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement surf)
        {
            surf.InvalidatePaint();
        }
    }

    private void OnSurfaceFocusChanged(bool focused)
    {
        if (_nativeFocused == focused) return;
        _nativeFocused = focused;
        InvalidateSurface();
    }

    private void OnSurfaceContentBoxChanged(Rect contentBox, float _)
    {
        _lastMeasuredContentBox = contentBox;
        var metrics = ResolveTextMetrics()?.CellMetrics ?? CellMetrics.FromFont(FontSize, LineHeight);
        ReportViewportSizeIfChanged(contentBox, metrics);
    }

    private void ReportViewportSizeIfChanged(Rect contentBox, CellMetrics metrics)
    {
        if (contentBox.Width <= 0f || contentBox.Height <= 0f) return;
        float pad = Math.Clamp(Padding, 0f, 32f);
        float innerW = MathF.Max(0f, contentBox.Width - pad * 2f);
        float innerH = MathF.Max(0f, contentBox.Height - pad * 2f);
        int cols = Math.Max(1, (int)MathF.Floor(innerW / MathF.Max(1f, metrics.CellWidth)));
        int rows = Math.Max(1, (int)MathF.Floor(innerH / MathF.Max(1f, metrics.CellHeight)));
        if (cols == _lastReportedCols && rows == _lastReportedRows) return;
        _lastReportedCols = cols;
        _lastReportedRows = rows;
        OnViewportSizeChanged?.Invoke(cols, rows);
    }

    private void PaintTerminalSurface(DrawingSurfacePaintContext ctx)
    {
        var backend = ActiveBackend;
        var textMetrics = ResolveTextMetrics(ctx.TextEngine);
        var metrics = textMetrics?.CellMetrics ?? CellMetrics.FromFont(FontSize, LineHeight);
        float pad = Math.Clamp(Padding, 0f, 32f);
        var frame = backend.CaptureFrame();
        string? imeText = _localImeText.Peek() ?? ImeCompositionText;
        bool effectiveFocused = IsFocused && (_nativeFocused ?? true);
        var stats = default(TerminalRenderStats);

        DrawTerminal(
            ctx.DrawingContext, ctx.ContentBox, frame, metrics, pad, _rowCache, BoldIsBright, MinimumContrastRatio,
            CustomGlyphs, effectiveFocused, UnfocusedCursorStyle, MathF.Max(1f, CursorBarWidth), CursorTextColor,
            HoveredLink, LinkForeground, imeText, textMetrics, _glyphLayoutCache, ref stats);

        LastGlyphRunBatchCount = stats.GlyphRunBatches;
        LastShapedLayoutDrawCount = stats.ShapedLayoutDraws;
        LastFallbackGlyphDrawCount = stats.FallbackGlyphDraws;
    }

    private void OnBackendTitleChanged(object? sender, string title)
    {
        OnTitleChanged?.Invoke(title);
    }

    private void OnBackendBell(object? sender, EventArgs e)
    {
        OnBell?.Invoke();
    }

    protected override Node Build()
    {
        _buildCount++;
        _paintVersion++;
        _ = _revision.Value;
        _ = _localImeText.Value;
        var backend = ActiveBackend;
        SyncSubscription(backend);
        _lastCols = backend.Columns;
        _lastRows = backend.Rows;

        var metrics = Metrics;
        float pad = Math.Clamp(Padding, 0f, 32f);
        if (_lastMeasuredContentBox.Width > 0f && _lastMeasuredContentBox.Height > 0f)
        {
            ReportViewportSizeIfChanged(_lastMeasuredContentBox, metrics);
        }

        bool fill = FillContainer || float.IsNaN(Width) || Width <= 0f || float.IsNaN(Height) || Height <= 0f;
        float? fixedWidth = (!FillContainer && !float.IsNaN(Width) && Width > 0f) ? Math.Clamp(Width, 160f, 2400f) : null;
        float? fixedHeight = (!FillContainer && !float.IsNaN(Height) && Height > 0f) ? Math.Clamp(Height, 80f, 1600f) : null;

        string surfaceStyle = (fixedWidth, fixedHeight) switch
        {
            ({ } w, { } h) => string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", w, h),
            ({ } w, null) => string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: 100%;", w),
            (null, { } h) => string.Format(CultureInfo.InvariantCulture, "width: 100%; height: {0:0.##}px;", h),
            _ => "width: 100%; height: 100%;",
        };

        var surface = new DrawingSurface(_drawTerminal)
        {
            Ref = _surfaceRef,
            TabIndex = 0,
            Width = fixedWidth,
            Height = fixedHeight,
            PaintVersion = _paintVersion,
            Style = surfaceStyle,
            Class = fill
                ? "block flex-1 w-full h-full min-w-0 min-h-0 cursor-text select-none outline-none"
                : "block cursor-text select-none outline-none",
            OnContentBoxChanged = OnSurfaceContentBoxChanged,
            OnPointerDown = e => OnSurfacePointerDown(e, backend, pad),
            OnPointerMove = e => OnSurfacePointerMove(e, backend, pad),
            OnPointerUp = _ => _selecting = false,
            OnPointerCancel = _ => _selecting = false,
            OnKeyDown = e => OnSurfaceKeyDown(e),
            OnFocus = _ => OnSurfaceFocusChanged(true),
            OnBlur = _ => OnSurfaceFocusChanged(false),
        };
        surface.Attributes["data-slot"] = "arc-terminal-surface";

        var children = new NodeList(2);
        if (ShowHeader)
        {
            string headerText = string.IsNullOrWhiteSpace(backend.Title)
                ? $"Terminal ({backend.Columns}×{backend.Rows})"
                : backend.Title;
            var header = new Div
            {
                Class = "flex items-center justify-between border-b border-border bg-surface-muted/80 px-3 py-1.5 text-xs font-medium text-secondary",
                Children =
                [
                    new UIText(headerText),
                    new UIText($"{backend.Columns}×{backend.Rows}"),
                ],
            };
            header.Attributes["data-slot"] = "arc-terminal-header";
            children.Add(header);
        }

        children.Add(surface);

        var root = new Div
        {
            Children = children,
        };
        root.Attributes["data-slot"] = "arc-terminal";
        root.Attributes["data-cols"] = backend.Columns.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-rows"] = backend.Rows.ToString(CultureInfo.InvariantCulture);
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        string baseRootClass = fill
            ? "flex flex-col w-full h-full min-w-0 min-h-0 overflow-hidden"
            : "inline-flex flex-col overflow-hidden";
        if (ShowBorder)
        {
            baseRootClass += " rounded-panel border border-border shadow-resting";
        }
        root.Class = TailwindMerge.Cn(baseRootClass, root.Class.Text, Class);
        return root;
    }

    private ViewportPoint HitTestCell(PointerEvent e, CellMetrics metrics, float pad, ITerminalBackend backend)
    {
        float lx = e.Position.X;
        float ly = e.Position.Y;
        if (_surfaceRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            lx -= rect.Left;
            ly -= rect.Top;
        }
        int col = Math.Clamp((int)((lx - pad) / MathF.Max(1f, metrics.CellWidth)), 0, Math.Max(0, backend.Columns - 1));
        int row = Math.Clamp((int)((ly - pad) / MathF.Max(1f, metrics.CellHeight)), 0, Math.Max(0, backend.Rows - 1));
        return new ViewportPoint(col, row);
    }

    private void OnSurfacePointerDown(PointerEvent e, ITerminalBackend backend, float pad)
    {
        _surfaceRef.Current?.Focus();
        var pt = HitTestCell(e, Metrics, pad, backend);
        var frame = backend.CaptureFrame();
        if ((uint)pt.Row < (uint)frame.Rows.Length && (uint)pt.Column < (uint)frame.Rows[pt.Row].Cells.Length)
        {
            ulong cell = frame.Rows[pt.Row].Cells[pt.Column];
            int styleIdx = TCell.StyleIndex(cell);
            if (TCell.Hyperlink(cell) && (uint)styleIdx < (uint)frame.Rows[pt.Row].Styles.Length)
            {
                string? url = frame.LinkOf(frame.Rows[pt.Row].Styles[styleIdx]);
                if (!string.IsNullOrEmpty(url))
                {
                    OnLinkClick?.Invoke(url);
                }
            }
        }

        _selecting = true;
        _dragAnchor = pt;
        _lastDragPt = pt;
        backend.ClearSelection();
    }

    private void OnSurfacePointerMove(PointerEvent e, ITerminalBackend backend, float pad)
    {
        if (!_selecting) return;
        var pt = HitTestCell(e, Metrics, pad, backend);
        if (pt == _lastDragPt) return;
        _lastDragPt = pt;
        backend.Select(SelectionRequest.Range(_dragAnchor, pt));
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        // Let OS/workbench Meta (Cmd) shortcuts bubble without injecting raw characters into the shell.
        if ((e.Modifiers & KeyModifiers.Meta) != 0) return;

        var mods = TerminalKeyModifiers.None;
        if ((e.Modifiers & KeyModifiers.Shift) != 0) mods |= TerminalKeyModifiers.Shift;
        if ((e.Modifiers & KeyModifiers.Alt) != 0) mods |= TerminalKeyModifiers.Alt;
        if ((e.Modifiers & KeyModifiers.Control) != 0) mods |= TerminalKeyModifiers.Control;
        if ((e.Modifiers & KeyModifiers.Meta) != 0) mods |= TerminalKeyModifiers.Meta;

        var bytes = HandleKeyInput(new TerminalKeyEvent(e.Key, mods, e.Text));
        if (bytes.Length > 0)
        {
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    private static Color ToColor(TerminalRgb rgb, float alpha = 1f)
        => new(rgb.R / 255f, rgb.G / 255f, rgb.B / 255f, alpha);

    internal static void DrawTerminal(
        DrawingContext dc,
        Rect bounds,
        FrameSnapshot frame,
        CellMetrics metrics,
        float pad,
        TerminalRowCache rowCache,
        bool boldIsBright,
        double minContrast,
        bool customGlyphs,
        bool isFocused,
        TerminalUnfocusedCursorStyle unfocusedStyle,
        float cursorBarWidth,
        Color? cursorTextColor,
        IReadOnlyList<CellSpan>? hoveredLink,
        Color? linkForeground,
        string? imeCompositionText,
        TerminalTextMetrics? textMetrics,
        TerminalGlyphLayoutCache? layoutCache,
        ref TerminalRenderStats stats)
    {
        var palette = frame.Palette;
        dc.FillRect(bounds, ToColor(palette.Background));

        float ox = bounds.Left + pad;
        float oy = bounds.Top + pad;
        float cw = metrics.CellWidth;
        float ch = metrics.CellHeight;

        var glyphs = t_glyphScratch ??= new List<ushort>(128);
        var positions = t_posScratch ??= new List<Point>(128);
        var cachedRows = t_cachedRowsScratch ??= new List<TerminalRowCache.CachedRow>(64);
        var bgBatches = t_bgBatchScratch ??= new Dictionary<Color, List<Rect>>(16);
        var bgPool = t_bgPoolScratch ??= new List<List<Rect>>(16);
        cachedRows.Clear();
        foreach (var list in bgBatches.Values)
        {
            list.Clear();
            bgPool.Add(list);
        }
        bgBatches.Clear();

        // 0. Collect cached rows and batch non-overlapping custom background runs by color
        for (int r = 0; r < frame.Rows.Length; r++)
        {
            float rowY = oy + r * ch;
            if (rowY > bounds.Bottom) break;

            var row = frame.Rows[r];
            var cached = rowCache.GetOrBuild(row, palette, boldIsBright, minContrast);
            cachedRows.Add(cached);

            if (!(ch > 0f) || !(cw > 0f)) continue;
            foreach (var run in cached.Runs)
            {
                if (!run.HasCustomBackground || run.SpanCols <= 0) continue;
                float runX = ox + run.StartCol * cw;
                float runW = run.SpanCols * cw;
                if (!(runW > 0f)) continue;
                var bgColor = ToColor(run.Background);
                if (bgColor.IsTransparent) continue;
                if (!bgBatches.TryGetValue(bgColor, out var bgList))
                {
                    if (bgPool.Count > 0)
                    {
                        int last = bgPool.Count - 1;
                        bgList = bgPool[last];
                        bgPool.RemoveAt(last);
                    }
                    else
                    {
                        bgList = new List<Rect>(32);
                    }
                    bgBatches[bgColor] = bgList;
                }
                bgList.Add(new Rect(runX, rowY, runW, ch));
            }
        }

        foreach (var (bgColor, bgList) in bgBatches)
        {
            if (bgList.Count > 0)
            {
                dc.FillRects(CollectionsMarshal.AsSpan(bgList), bgColor);
            }
        }

        // 1. Decorations + glyph pass
        for (int r = 0; r < cachedRows.Count; r++)
        {
            float rowY = oy + r * ch;
            var row = frame.Rows[r];
            var cached = cachedRows[r];

            foreach (var run in cached.Runs)
            {
                float runX = ox + run.StartCol * cw;
                float runW = run.SpanCols * cw;

                // Decorations: underline / strikethrough / overline
                if (run.Underline != UnderlineStyle.None)
                {
                    DrawUnderline(dc, runX, rowY + metrics.UnderlineY, runW, run.Underline, ToColor(run.UnderlineColor), metrics.StrokeThickness);
                }

                if ((run.Flags & StyleFlags.Strikethrough) != 0)
                {
                    dc.DrawLine(
                        new Point(runX, rowY + metrics.StrikethroughY),
                        new Point(runX + runW, rowY + metrics.StrikethroughY),
                        ToColor(run.Foreground),
                        new Stroke(metrics.StrokeThickness));
                }

                if ((run.Flags & StyleFlags.Overline) != 0)
                {
                    dc.DrawLine(
                        new Point(runX, rowY + 1f),
                        new Point(runX + runW, rowY + 1f),
                        ToColor(run.Foreground),
                        new Stroke(metrics.StrokeThickness));
                }

                if ((run.Flags & StyleFlags.Invisible) != 0) continue;

                Color fg = ToColor(run.Foreground);
                bool bold = (run.Flags & StyleFlags.Bold) != 0;
                bool italic = (run.Flags & StyleFlags.Italic) != 0;

                FontFace? runFace = null;
                ushort[]? runAsciiTable = null;
                bool canAsciiFastPath = textMetrics is not null
                    && textMetrics.TryGetFaceAndAsciiTable(bold, italic, out runFace, out runAsciiTable);

                glyphs.Clear();
                positions.Clear();
                int batchStartCol = -1;
                var customLines = t_customLinesScratch ??= new List<LineSegment>(32);
                var customRects = t_customRectsScratch ??= new List<Rect>(32);
                customLines.Clear();
                customRects.Clear();

                int endCol = Math.Min(row.Cells.Length, run.StartCol + run.SpanCols);
                for (int c = run.StartCol; c < endCol; c++)
                {
                    ulong cell = row.Cells[c];
                    var widthKind = TCell.Width(cell);
                    if (widthKind == CellWidth.SpacerTail) continue;
                    uint cp = TCell.Codepoint(cell);
                    if (cp <= 0x20) continue;

                    float cellW = widthKind == CellWidth.Wide ? cw * 2f : cw;
                    var cellRect = new Rect(ox + c * cw, rowY, cellW, ch);

                    if (customGlyphs && TerminalUnicode.IsBoxOrBlockGlyph(cp) &&
                        (TerminalBuiltInGlyphs.TryAppendCustomGlyph(cp, cellRect, customLines, customRects) ||
                         TerminalBuiltInGlyphs.TryDrawCustomGlyph(dc, cp, cellRect, fg, metrics.StrokeThickness)))
                    {
                        FlushAsciiBatch(dc, runFace, textMetrics, glyphs, positions, ref batchStartCol, ox, cw, rowY + metrics.Baseline, fg, ref stats);
                        continue;
                    }

                    if (textMetrics is not null)
                    {
                        if (canAsciiFastPath
                            && cp >= 0x21 && cp <= 0x7E
                            && widthKind == CellWidth.Narrow
                            && !TCell.HasGrapheme(cell))
                        {
                            ushort gid = runAsciiTable![(int)cp];
                            if (gid != 0)
                            {
                                if (batchStartCol < 0) batchStartCol = c;
                                glyphs.Add(gid);
                                positions.Add(new Point((c - batchStartCol) * cw, 0f));
                                continue;
                            }
                        }

                        FlushAsciiBatch(dc, runFace, textMetrics, glyphs, positions, ref batchStartCol, ox, cw, rowY + metrics.Baseline, fg, ref stats);
                        string? cellText = row.TextAt(c);
                        if (!string.IsNullOrEmpty(cellText))
                        {
                            DrawShapedCell(dc, textMetrics, layoutCache, cellText, ox + c * cw, rowY, ch, bold, italic, fg);
                            stats.ShapedLayoutDraws++;
                        }
                        continue;
                    }

                    TerminalBuiltInGlyphs.DrawFallbackGlyph(dc, cp, cellRect, fg, bold, italic);
                    stats.FallbackGlyphDraws++;
                }

                FlushAsciiBatch(dc, runFace, textMetrics, glyphs, positions, ref batchStartCol, ox, cw, rowY + metrics.Baseline, fg, ref stats);
                if (!fg.IsTransparent)
                {
                    if (customRects.Count > 0)
                    {
                        dc.FillRects(CollectionsMarshal.AsSpan(customRects), fg);
                    }
                    if (customLines.Count > 0)
                    {
                        dc.DrawLines(CollectionsMarshal.AsSpan(customLines), fg, new Stroke(MathF.Max(1f, metrics.StrokeThickness)));
                    }
                }
            }
        }

        // 2. Search highlights
        if (frame.Search is { } search)
        {
            var rectBatch = t_rectScratch ??= new List<Rect>(64);
            rectBatch.Clear();
            foreach (var span in search.Matches)
            {
                float rw = (span.EndColumn - span.StartColumn + 1) * cw;
                if (rw > 0f && ch > 0f)
                    rectBatch.Add(new Rect(ox + span.StartColumn * cw, oy + span.Row * ch, rw, ch));
            }
            if (rectBatch.Count > 0)
                dc.FillRects(CollectionsMarshal.AsSpan(rectBatch), new Color(0.95f, 0.78f, 0.22f, 0.32f));

            rectBatch.Clear();
            foreach (var span in search.Selected)
            {
                float rw = (span.EndColumn - span.StartColumn + 1) * cw;
                if (rw > 0f && ch > 0f)
                    rectBatch.Add(new Rect(ox + span.StartColumn * cw, oy + span.Row * ch, rw, ch));
            }
            if (rectBatch.Count > 0)
                dc.FillRects(CollectionsMarshal.AsSpan(rectBatch), new Color(0.98f, 0.52f, 0.16f, 0.55f));
        }

        // 3. Selection overlay
        if (frame.Selection.Length > 0)
        {
            var rectBatch = t_rectScratch ??= new List<Rect>(64);
            rectBatch.Clear();
            foreach (var span in frame.Selection)
            {
                float rw = (span.EndColumn - span.StartColumn + 1) * cw;
                if (rw > 0f && ch > 0f)
                    rectBatch.Add(new Rect(ox + span.StartColumn * cw, oy + span.Row * ch, rw, ch));
            }
            if (rectBatch.Count > 0)
                dc.FillRects(CollectionsMarshal.AsSpan(rectBatch), ToColor(palette.SelectionBackground, 0.38f));
        }

        // 4. Hovered link underlines
        if (hoveredLink is { Count: > 0 })
        {
            var lineBatch = t_lineScratch ??= new List<LineSegment>(16);
            lineBatch.Clear();
            var linkColor = linkForeground ?? ToColor(palette.Colors[12]);
            foreach (var span in hoveredLink)
            {
                float lx = ox + span.StartColumn * cw;
                float lw = (span.EndColumn - span.StartColumn + 1) * cw;
                float ly = oy + span.Row * ch + metrics.UnderlineY;
                if (lw > 0f)
                    lineBatch.Add(new LineSegment(new Point(lx, ly), new Point(lx + lw, ly)));
            }
            if (lineBatch.Count > 0)
                dc.DrawLines(CollectionsMarshal.AsSpan(lineBatch), linkColor, new Stroke(metrics.StrokeThickness));
        }

        // 5. Cursor
        if (frame.Cursor.Visible)
        {
            var cursorColor = ToColor(palette.Cursor);
            bool hasUnderCell = (uint)frame.Cursor.Row < (uint)frame.Rows.Length
                && (uint)frame.Cursor.Column < (uint)frame.Rows[frame.Cursor.Row].Cells.Length;
            ulong underCell = hasUnderCell ? frame.Rows[frame.Cursor.Row].Cells[frame.Cursor.Column] : 0UL;
            var underWidth = hasUnderCell ? TCell.Width(underCell) : CellWidth.Narrow;
            float cursorCellW = underWidth == CellWidth.Wide ? cw * 2f : cw;
            var cellRect = new Rect(ox + frame.Cursor.Column * cw, oy + frame.Cursor.Row * ch, cursorCellW, ch);

            if (!isFocused)
            {
                if (unfocusedStyle == TerminalUnfocusedCursorStyle.Hollow)
                {
                    dc.StrokeRect(cellRect, cursorColor, new Stroke(1f));
                }
                else if (unfocusedStyle == TerminalUnfocusedCursorStyle.Solid)
                {
                    dc.FillRect(cellRect, new Color(cursorColor.R, cursorColor.G, cursorColor.B, 0.5f));
                }
            }
            else
            {
                switch (frame.Cursor.Style)
                {
                    case CursorStyle.Bar:
                        dc.FillRect(new Rect(cellRect.Left, cellRect.Top, cursorBarWidth, ch), cursorColor);
                        break;
                    case CursorStyle.Underline:
                        dc.FillRect(new Rect(cellRect.Left, cellRect.Bottom - MathF.Max(2f, metrics.StrokeThickness * 1.5f), cursorCellW, MathF.Max(2f, metrics.StrokeThickness * 1.5f)), cursorColor);
                        break;
                    default:
                        dc.FillRect(cellRect, cursorColor);
                        if (hasUnderCell && underWidth != CellWidth.SpacerTail)
                        {
                            uint underCp = TCell.Codepoint(underCell);
                            if (underCp > 0x20)
                            {
                                var curRow = frame.Rows[frame.Cursor.Row];
                                int styleIdx = TCell.StyleIndex(underCell);
                                var style = (uint)styleIdx < (uint)curRow.Styles.Length ? curRow.Styles[styleIdx] : ResolvedStyle.Default;
                                bool underBold = (style.Flags & StyleFlags.Bold) != 0;
                                bool underItalic = (style.Flags & StyleFlags.Italic) != 0;
                                var textCol = cursorTextColor ?? ToColor(palette.Background);
                                DrawSingleCell(
                                    dc, curRow, frame.Cursor.Column, underCell, underCp, cellRect, metrics,
                                    textMetrics, layoutCache, customGlyphs, textCol, underBold, underItalic, ref stats);
                            }
                        }
                        break;
                }
            }
        }

        // 6. IME composition preview pill at cursor
        if (!string.IsNullOrEmpty(imeCompositionText))
        {
            float ix = ox + frame.Cursor.Column * cw;
            float iy = oy + frame.Cursor.Row * ch;
            var imeFg = ToColor(palette.Foreground);
            TextLayout? imeLayout = textMetrics is not null
                ? BuildOrGetShapedLayout(textMetrics, layoutCache, imeCompositionText, bold: false, italic: false, imeFg)
                : null;
            float iw = imeLayout is not null
                ? MathF.Max(cw * 2f, imeLayout.Width + 6f)
                : MathF.Max(cw * 2f, imeCompositionText.Length * cw + 6f);
            var imeRect = new Rect(ix, iy, iw, ch);
            dc.FillRect(imeRect, ToColor(palette.Colors[4], 0.92f));
            if (imeLayout is not null)
            {
                imeLayout.Paint(dc, new Point(ix + 3f, iy + MathF.Max(0f, (ch - imeLayout.Height) * 0.5f)));
                stats.ShapedLayoutDraws++;
            }
            dc.DrawLine(new Point(imeRect.Left, imeRect.Bottom - 1f), new Point(imeRect.Right, imeRect.Bottom - 1f), imeFg, new Stroke(1.5f));
        }

        // 7. Scrollbar indicator when scrollback exists
        if (frame.Scrollbar.TotalRows > frame.Scrollbar.VisibleRows)
        {
            float trackH = MathF.Max(16f, bounds.Height - 8f);
            float thumbH = MathF.Max(18f, trackH * ((float)frame.Scrollbar.VisibleRows / frame.Scrollbar.TotalRows));
            float maxOff = MathF.Max(1f, frame.Scrollbar.TotalRows - frame.Scrollbar.VisibleRows);
            float thumbY = bounds.Top + 4f + (trackH - thumbH) * (frame.Scrollbar.Offset / maxOff);
            dc.FillRect(new Rect(bounds.Right - 6f, thumbY, 4f, thumbH), new Color(1f, 1f, 1f, 0.28f));
        }
    }

    private static void FlushAsciiBatch(
        DrawingContext dc,
        FontFace? face,
        TerminalTextMetrics? textMetrics,
        List<ushort> glyphs,
        List<Point> positions,
        ref int batchStartCol,
        float ox,
        float cw,
        float baselineY,
        Color fg,
        ref TerminalRenderStats stats)
    {
        if (glyphs.Count == 0 || face is null || textMetrics is null || batchStartCol < 0)
        {
            glyphs.Clear();
            positions.Clear();
            batchStartCol = -1;
            return;
        }

        var run = new GlyphRun(face, textMetrics.FontSize, glyphs.ToArray(), positions.ToArray());
        dc.DrawGlyphRun(run, new Point(ox + batchStartCol * cw, baselineY), fg);
        stats.GlyphRunBatches++;
        glyphs.Clear();
        positions.Clear();
        batchStartCol = -1;
    }

    private static void DrawSingleCell(
        DrawingContext dc,
        RowSnapshot row,
        int col,
        ulong cell,
        uint cp,
        Rect cellRect,
        CellMetrics metrics,
        TerminalTextMetrics? textMetrics,
        TerminalGlyphLayoutCache? layoutCache,
        bool customGlyphs,
        Color fg,
        bool bold,
        bool italic,
        ref TerminalRenderStats stats)
    {
        if (customGlyphs && TerminalUnicode.IsBoxOrBlockGlyph(cp) &&
            TerminalBuiltInGlyphs.TryDrawCustomGlyph(dc, cp, cellRect, fg, metrics.StrokeThickness))
        {
            return;
        }

        if (textMetrics is not null)
        {
            if (cp >= 0x21 && cp <= 0x7E
                && TCell.Width(cell) == CellWidth.Narrow
                && !TCell.HasGrapheme(cell)
                && textMetrics.TryGetFaceAndAsciiTable(bold, italic, out var face, out var table)
                && face is not null
                && table is not null)
            {
                ushort gid = table[(int)cp];
                if (gid != 0)
                {
                    var run = new GlyphRun(face, textMetrics.FontSize, [gid], [Point.Zero]);
                    dc.DrawGlyphRun(run, new Point(cellRect.Left, cellRect.Top + metrics.Baseline), fg);
                    stats.GlyphRunBatches++;
                    return;
                }
            }

            string? text = row.TextAt(col);
            if (!string.IsNullOrEmpty(text))
            {
                DrawShapedCell(dc, textMetrics, layoutCache, text, cellRect.Left, cellRect.Top, metrics.CellHeight, bold, italic, fg);
                stats.ShapedLayoutDraws++;
            }
            return;
        }

        TerminalBuiltInGlyphs.DrawFallbackGlyph(dc, cp, cellRect, fg, bold, italic);
        stats.FallbackGlyphDraws++;
    }

    private static void DrawShapedCell(
        DrawingContext dc,
        TerminalTextMetrics textMetrics,
        TerminalGlyphLayoutCache? layoutCache,
        string text,
        float x,
        float rowY,
        float cellHeight,
        bool bold,
        bool italic,
        Color fg)
    {
        var layout = BuildOrGetShapedLayout(textMetrics, layoutCache, text, bold, italic, fg);
        float y = rowY + MathF.Max(0f, (cellHeight - layout.Height) * 0.5f);
        layout.Paint(dc, new Point(x, y));
    }

    private static TextLayout BuildOrGetShapedLayout(
        TerminalTextMetrics textMetrics,
        TerminalGlyphLayoutCache? layoutCache,
        string text,
        bool bold,
        bool italic,
        Color fg)
    {
        if (layoutCache is not null)
        {
            return layoutCache.GetOrBuild(textMetrics, text, bold, italic, fg);
        }

        var lineHeight = AwAUI.Text.LineHeight.Pixels(textMetrics.CellMetrics.CellHeight);
        var style = new TextStyle
        {
            FontFamilies = textMetrics.FontFamilies,
            FontSize = textMetrics.FontSize,
            FontWeight = bold ? FontWeight.Bold : FontWeight.Normal,
            FontStyle = italic ? FontStyle.Italic : FontStyle.Normal,
            LineHeight = lineHeight,
            Color = fg,
        };
        var pb = new ParagraphBuilder(new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            LineHeight = lineHeight,
            WhiteSpace = WhiteSpace.Pre,
        }, textMetrics.Engine);
        pb.PushStyle(style);
        pb.AddText(text);
        pb.Pop();
        var layout = pb.Build();
        layout.Layout(float.PositiveInfinity);
        return layout;
    }

    private static void DrawUnderline(DrawingContext dc, float x, float y, float width, UnderlineStyle style, Color color, float thickness)
    {
        if (!(width > 0f) || !float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(width)) return;
        var stroke = new Stroke(thickness);
        switch (style)
        {
            case UnderlineStyle.Double:
            {
                Span<LineSegment> segs =
                [
                    new LineSegment(new Point(x, y - 1f), new Point(x + width, y - 1f)),
                    new LineSegment(new Point(x, y + 1.5f), new Point(x + width, y + 1.5f)),
                ];
                dc.DrawLines(segs, color, stroke);
                break;
            }
            case UnderlineStyle.Curly:
            {
                const float step = 3f;
                int maxPoints = (int)MathF.Ceiling(width / step) + 2;
                Point[]? rented = maxPoints > 128 ? ArrayPool<Point>.Shared.Rent(maxPoints) : null;
                Span<Point> points = rented is not null ? rented.AsSpan(0, maxPoints) : stackalloc Point[128];
                try
                {
                    points[0] = new Point(x, y - 1.2f);
                    int count = 1;
                    bool down = true;
                    float endX = x + width;
                    for (float px = x + step; px < endX + step && count < points.Length; px += step)
                    {
                        points[count++] = new Point(MathF.Min(endX, px), down ? y + 1.2f : y - 1.2f);
                        down = !down;
                    }
                    if (count >= 2) dc.DrawPolyline(points[..count], color, stroke);
                }
                finally
                {
                    if (rented is not null) ArrayPool<Point>.Shared.Return(rented);
                }
                break;
            }
            case UnderlineStyle.Dotted:
            {
                int maxDots = (int)MathF.Ceiling(width / 3f) + 1;
                Rect[]? rented = maxDots > 64 ? ArrayPool<Rect>.Shared.Rent(maxDots) : null;
                Span<Rect> dots = rented is not null ? rented.AsSpan(0, maxDots) : stackalloc Rect[64];
                try
                {
                    int count = 0;
                    float endX = x + width;
                    for (float px = x; px < endX && count < dots.Length; px += 3f)
                    {
                        dots[count++] = new Rect(px, y - 0.5f, 1.5f, thickness);
                    }
                    if (count > 0) dc.FillRects(dots[..count], color);
                }
                finally
                {
                    if (rented is not null) ArrayPool<Rect>.Shared.Return(rented);
                }
                break;
            }
            case UnderlineStyle.Dashed:
            {
                int maxDashes = (int)MathF.Ceiling(width / 6f) + 1;
                LineSegment[]? rented = maxDashes > 64 ? ArrayPool<LineSegment>.Shared.Rent(maxDashes) : null;
                Span<LineSegment> dashes = rented is not null ? rented.AsSpan(0, maxDashes) : stackalloc LineSegment[64];
                try
                {
                    int count = 0;
                    float endX = x + width;
                    for (float px = x; px < endX && count < dashes.Length; px += 6f)
                    {
                        float next = MathF.Min(endX, px + 3.5f);
                        if (next > px) dashes[count++] = new LineSegment(new Point(px, y), new Point(next, y));
                    }
                    if (count > 0) dc.DrawLines(dashes[..count], color, stroke);
                }
                finally
                {
                    if (rented is not null) ArrayPool<LineSegment>.Shared.Return(rented);
                }
                break;
            }
            default:
                dc.DrawLine(new Point(x, y), new Point(x + width, y), color, stroke);
                break;
        }
    }
}
