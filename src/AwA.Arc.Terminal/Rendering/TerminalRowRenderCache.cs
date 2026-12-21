using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Terminal;

/// <summary>
/// Content-hash keyed per-row render cache storing pre-built ASCII <see cref="GlyphRun"/> batches,
/// background spans, decorations, shaped non-ASCII cells, and custom glyph placements.
/// Unchanged and scrolled rows reuse their compiled <see cref="GlyphRun"/> arrays with zero per-frame
/// cell scanning, array allocation, or <see cref="TextEngine.CreateLayout"/> calls.
/// </summary>
public sealed class TerminalRowRenderCache
{
    internal readonly record struct BackgroundRun(int StartCol, int SpanCols, Color Color);

    internal readonly record struct AsciiGlyphBatch(int StartCol, GlyphRun Run, Color Color);

    internal readonly record struct ShapedCell(int Col, string Text, bool Bold, bool Italic, Color Color);

    internal readonly record struct CustomGlyphCell(int Col, uint Codepoint, Color Color, bool IsWide, bool IsExternal);

    internal readonly record struct DecorationRun(
        int StartCol,
        int SpanCols,
        UnderlineStyle Underline,
        Color UnderlineColor,
        StyleFlags Flags,
        Color Foreground);

    internal sealed class CompiledRow
    {
        public required ulong RowId { get; init; }
        public required ulong CacheKey { get; init; }
        public required BackgroundRun[] Backgrounds { get; init; }
        public required AsciiGlyphBatch[] AsciiBatches { get; init; }
        public required ShapedCell[] ShapedCells { get; init; }
        public required CustomGlyphCell[] CustomCells { get; init; }
        public required DecorationRun[] Decorations { get; init; }
        public required int FallbackCellsCount { get; init; }
        public required CustomGlyphCell[] FallbackCells { get; init; }
    }

    [ThreadStatic]
    private static List<ushort>? t_glyphScratch;
    [ThreadStatic]
    private static List<Point>? t_posScratch;
    [ThreadStatic]
    private static List<BackgroundRun>? t_bgRunsScratch;
    [ThreadStatic]
    private static List<AsciiGlyphBatch>? t_asciiBatchesScratch;
    [ThreadStatic]
    private static List<ShapedCell>? t_shapedCellsScratch;
    [ThreadStatic]
    private static List<CustomGlyphCell>? t_customCellsScratch;
    [ThreadStatic]
    private static List<CustomGlyphCell>? t_fallbackCellsScratch;
    [ThreadStatic]
    private static List<DecorationRun>? t_decorationsScratch;

    private readonly Dictionary<ulong, CompiledRow> _entries = new(64);
    private readonly int _maxEntries;

    private TerminalTextMetrics? _ownerMetrics;
    private TerminalPalette? _ownerPalette;
    private float _ownerCellWidth;
    private bool _ownerBoldIsBright;
    private double _ownerMinContrast;
    private bool _ownerCustomGlyphs;
    private bool _ownerHasExternalCustom;

    public TerminalRowRenderCache(int maxEntries = 512)
    {
        _maxEntries = maxEntries > 32 ? maxEntries : 512;
    }

    public long Hits { get; private set; }
    public long Misses { get; private set; }
    public int Count => _entries.Count;

    public void Clear()
    {
        _entries.Clear();
        _ownerMetrics = null;
        _ownerPalette = null;
    }

    internal CompiledRow GetOrBuild(
        RowSnapshot row,
        TerminalRowCache.CachedRow cachedRuns,
        TerminalPalette palette,
        CellMetrics metrics,
        TerminalTextMetrics? textMetrics,
        bool boldIsBright,
        double minimumContrastRatio,
        bool customGlyphs,
        Func<uint, bool>? isExternalCustomGlyph)
    {
        bool hasExternal = isExternalCustomGlyph is not null;
        if (!ReferenceEquals(_ownerMetrics, textMetrics)
            || !ReferenceEquals(_ownerPalette, palette)
            || MathF.Abs(_ownerCellWidth - metrics.CellWidth) > 0.0005f
            || _ownerBoldIsBright != boldIsBright
            || Math.Abs(_ownerMinContrast - minimumContrastRatio) > 0.0001
            || _ownerCustomGlyphs != customGlyphs
            || _ownerHasExternalCustom != hasExternal)
        {
            _entries.Clear();
            _ownerMetrics = textMetrics;
            _ownerPalette = palette;
            _ownerCellWidth = metrics.CellWidth;
            _ownerBoldIsBright = boldIsBright;
            _ownerMinContrast = minimumContrastRatio;
            _ownerCustomGlyphs = customGlyphs;
            _ownerHasExternalCustom = hasExternal;
        }

        ulong key = cachedRuns.ContentHash;
        if (_entries.TryGetValue(row.RowId, out var existing) && existing.CacheKey == key)
        {
            Hits++;
            return existing;
        }

        Misses++;
        var compiled = CompileRow(
            row, cachedRuns, metrics.CellWidth, textMetrics, customGlyphs, isExternalCustomGlyph, key);

        if (_entries.Count >= _maxEntries)
        {
            _entries.Clear();
        }
        _entries[row.RowId] = compiled;
        return compiled;
    }

    private static CompiledRow CompileRow(
        RowSnapshot row,
        TerminalRowCache.CachedRow cachedRuns,
        float cw,
        TerminalTextMetrics? textMetrics,
        bool customGlyphs,
        Func<uint, bool>? isExternalCustomGlyph,
        ulong cacheKey)
    {
        var glyphs = t_glyphScratch ??= new List<ushort>(128);
        var positions = t_posScratch ??= new List<Point>(128);
        var bgRuns = t_bgRunsScratch ??= new List<BackgroundRun>(16);
        var asciiBatches = t_asciiBatchesScratch ??= new List<AsciiGlyphBatch>(16);
        var shapedCells = t_shapedCellsScratch ??= new List<ShapedCell>(16);
        var customCells = t_customCellsScratch ??= new List<CustomGlyphCell>(16);
        var fallbackCells = t_fallbackCellsScratch ??= new List<CustomGlyphCell>(16);
        var decorations = t_decorationsScratch ??= new List<DecorationRun>(8);

        bgRuns.Clear();
        asciiBatches.Clear();
        shapedCells.Clear();
        customCells.Clear();
        fallbackCells.Clear();
        decorations.Clear();

        var runs = cachedRuns.Runs;
        for (int i = 0; i < runs.Length; i++)
        {
            var run = runs[i];
            if (run.HasCustomBackground && run.SpanCols > 0)
            {
                var bgColor = ToColor(run.Background);
                if (!bgColor.IsTransparent)
                {
                    bgRuns.Add(new BackgroundRun(run.StartCol, run.SpanCols, bgColor));
                }
            }

            if (run.Underline != UnderlineStyle.None
                || (run.Flags & (StyleFlags.Strikethrough | StyleFlags.Overline)) != 0)
            {
                decorations.Add(new DecorationRun(
                    run.StartCol,
                    run.SpanCols,
                    run.Underline,
                    ToColor(run.UnderlineColor),
                    run.Flags,
                    ToColor(run.Foreground)));
            }

            if ((run.Flags & StyleFlags.Invisible) != 0)
            {
                continue;
            }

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

            int endCol = Math.Min(row.Cells.Length, run.StartCol + run.SpanCols);
            for (int c = run.StartCol; c < endCol; c++)
            {
                ulong cell = row.Cells[c];
                var widthKind = TCell.Width(cell);
                if (widthKind is CellWidth.SpacerTail or CellWidth.SpacerHead) continue;

                bool hasGrapheme = TCell.HasGrapheme(cell);
                uint cp = hasGrapheme ? 0u : TCell.Codepoint(cell);
                if (!hasGrapheme && cp <= 0x20) continue;

                if (!hasExternal(isExternalCustomGlyph, hasGrapheme, cp))
                {
                    // Check built-in box/block glyphs
                    if (!hasGrapheme && customGlyphs && TerminalUnicode.IsBoxOrBlockGlyph(cp))
                    {
                        FlushAscii(asciiBatches, runFace, textMetrics, glyphs, positions, ref batchStartCol, fg);
                        customCells.Add(new CustomGlyphCell(c, cp, fg, widthKind == CellWidth.Wide, IsExternal: false));
                        continue;
                    }
                }
                else
                {
                    FlushAscii(asciiBatches, runFace, textMetrics, glyphs, positions, ref batchStartCol, fg);
                    customCells.Add(new CustomGlyphCell(c, cp, fg, widthKind == CellWidth.Wide, IsExternal: true));
                    continue;
                }

                if (textMetrics is not null)
                {
                    if (canAsciiFastPath
                        && !hasGrapheme
                        && cp >= 0x21 && cp <= 0x7E
                        && widthKind == CellWidth.Narrow)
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

                    FlushAscii(asciiBatches, runFace, textMetrics, glyphs, positions, ref batchStartCol, fg);
                    string? cellText = row.TextAt(c);
                    if (!string.IsNullOrEmpty(cellText))
                    {
                        shapedCells.Add(new ShapedCell(c, cellText, bold, italic, fg));
                    }
                    continue;
                }

                fallbackCells.Add(new CustomGlyphCell(c, cp, fg, widthKind == CellWidth.Wide, IsExternal: false));
            }

            FlushAscii(asciiBatches, runFace, textMetrics, glyphs, positions, ref batchStartCol, fg);
        }

        return new CompiledRow
        {
            RowId = row.RowId,
            CacheKey = cacheKey,
            Backgrounds = bgRuns.Count > 0 ? bgRuns.ToArray() : Array.Empty<BackgroundRun>(),
            AsciiBatches = asciiBatches.Count > 0 ? asciiBatches.ToArray() : Array.Empty<AsciiGlyphBatch>(),
            ShapedCells = shapedCells.Count > 0 ? shapedCells.ToArray() : Array.Empty<ShapedCell>(),
            CustomCells = customCells.Count > 0 ? customCells.ToArray() : Array.Empty<CustomGlyphCell>(),
            Decorations = decorations.Count > 0 ? decorations.ToArray() : Array.Empty<DecorationRun>(),
            FallbackCellsCount = fallbackCells.Count,
            FallbackCells = fallbackCells.Count > 0 ? fallbackCells.ToArray() : Array.Empty<CustomGlyphCell>(),
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool hasExternal(Func<uint, bool>? predicate, bool hasGrapheme, uint cp)
        => !hasGrapheme && predicate is not null && predicate(cp);

    private static void FlushAscii(
        List<AsciiGlyphBatch> batches,
        FontFace? face,
        TerminalTextMetrics? textMetrics,
        List<ushort> glyphs,
        List<Point> positions,
        ref int batchStartCol,
        Color fg)
    {
        if (glyphs.Count == 0 || face is null || textMetrics is null || batchStartCol < 0)
        {
            glyphs.Clear();
            positions.Clear();
            batchStartCol = -1;
            return;
        }

        var run = new GlyphRun(face, textMetrics.FontSize, glyphs.ToArray(), positions.ToArray());
        batches.Add(new AsciiGlyphBatch(batchStartCol, run, fg));
        glyphs.Clear();
        positions.Clear();
        batchStartCol = -1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Color ToColor(TerminalRgb rgb, float alpha = 1f)
        => new(rgb.R / 255f, rgb.G / 255f, rgb.B / 255f, alpha);
}

/// <summary>
/// High-performance batched renderer for terminal rows backed by <see cref="TerminalRowCache"/>,
/// <see cref="TerminalRowRenderCache"/>, <see cref="TerminalTextMetrics"/>, and <see cref="TerminalGlyphLayoutCache"/>.
/// Shared by <see cref="TerminalView"/> and custom AwAUI terminal hosts.
/// </summary>
public static class TerminalRowRenderer
{
    [ThreadStatic]
    private static List<TerminalRowRenderCache.CompiledRow>? t_compiledRowsScratch;
    [ThreadStatic]
    private static Dictionary<Color, List<Rect>>? t_bgBatchScratch;
    [ThreadStatic]
    private static List<List<Rect>>? t_bgPoolScratch;
    [ThreadStatic]
    private static List<LineSegment>? t_customLinesScratch;
    [ThreadStatic]
    private static List<Rect>? t_customRectsScratch;

    /// <summary>
    /// Draws all visible rows of <paramref name="frame"/> (backgrounds, decorations, ASCII glyph runs,
    /// shaped Unicode/CJK cells, built-in box/block glyphs, and optional external custom glyphs).
    /// </summary>
    public static void DrawRows(
        DrawingContext dc,
        Rect bounds,
        FrameSnapshot frame,
        CellMetrics metrics,
        float pad,
        TerminalRowCache rowCache,
        TerminalRowRenderCache renderCache,
        TerminalTextMetrics? textMetrics,
        TerminalGlyphLayoutCache? layoutCache,
        bool boldIsBright = false,
        double minimumContrastRatio = 1.0,
        bool customGlyphs = true,
        Func<uint, bool>? isExternalCustomGlyph = null,
        Action<DrawingContext, uint, Rect, Color>? drawExternalCustomGlyph = null)
    {
        var stats = default(TerminalView.TerminalRenderStats);
        DrawRowsCore(
            dc, bounds, frame, metrics, pad, rowCache, renderCache, textMetrics, layoutCache,
            boldIsBright, minimumContrastRatio, customGlyphs, isExternalCustomGlyph, drawExternalCustomGlyph, ref stats);
    }

    internal static void DrawRowsCore(
        DrawingContext dc,
        Rect bounds,
        FrameSnapshot frame,
        CellMetrics metrics,
        float pad,
        TerminalRowCache rowCache,
        TerminalRowRenderCache renderCache,
        TerminalTextMetrics? textMetrics,
        TerminalGlyphLayoutCache? layoutCache,
        bool boldIsBright,
        double minimumContrastRatio,
        bool customGlyphs,
        Func<uint, bool>? isExternalCustomGlyph,
        Action<DrawingContext, uint, Rect, Color>? drawExternalCustomGlyph,
        ref TerminalView.TerminalRenderStats stats)
    {
        var palette = frame.Palette;
        float ox = bounds.Left + pad;
        float oy = bounds.Top + pad;
        float cw = metrics.CellWidth;
        float ch = metrics.CellHeight;
        float baseline = metrics.Baseline;

        var compiledRows = t_compiledRowsScratch ??= new List<TerminalRowRenderCache.CompiledRow>(64);
        var bgBatches = t_bgBatchScratch ??= new Dictionary<Color, List<Rect>>(16);
        var bgPool = t_bgPoolScratch ??= new List<List<Rect>>(16);
        compiledRows.Clear();
        foreach (var list in bgBatches.Values)
        {
            list.Clear();
            bgPool.Add(list);
        }
        bgBatches.Clear();

        // 1. Resolve cached compiled rows and batch all custom background runs by color
        for (int r = 0; r < frame.Rows.Length; r++)
        {
            float rowY = oy + r * ch;
            if (rowY > bounds.Bottom) break;

            var row = frame.Rows[r];
            var cached = rowCache.GetOrBuild(row, palette, boldIsBright, minimumContrastRatio);
            var compiled = renderCache.GetOrBuild(
                row, cached, palette, metrics, textMetrics, boldIsBright, minimumContrastRatio, customGlyphs, isExternalCustomGlyph);
            compiledRows.Add(compiled);

            if (!(ch > 0f) || !(cw > 0f)) continue;
            var bgs = compiled.Backgrounds;
            for (int i = 0; i < bgs.Length; i++)
            {
                var bg = bgs[i];
                float runW = bg.SpanCols * cw;
                if (!(runW > 0f)) continue;
                if (!bgBatches.TryGetValue(bg.Color, out var bgList))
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
                    bgBatches[bg.Color] = bgList;
                }
                bgList.Add(new Rect(ox + bg.StartCol * cw, rowY, runW, ch));
            }
        }

        foreach (var (bgColor, bgList) in bgBatches)
        {
            if (bgList.Count > 0)
            {
                dc.FillRects(CollectionsMarshal.AsSpan(bgList), bgColor);
            }
        }

        var customLines = t_customLinesScratch ??= new List<LineSegment>(32);
        var customRects = t_customRectsScratch ??= new List<Rect>(32);

        // 2. Emit decorations, cached ASCII GlyphRuns, shaped Unicode/CJK cells, and custom glyphs
        for (int r = 0; r < compiledRows.Count; r++)
        {
            float rowY = oy + r * ch;
            var compiled = compiledRows[r];

            // Decorations
            var decs = compiled.Decorations;
            for (int i = 0; i < decs.Length; i++)
            {
                var d = decs[i];
                float runX = ox + d.StartCol * cw;
                float runW = d.SpanCols * cw;
                if (d.Underline != UnderlineStyle.None)
                {
                    TerminalView.DrawUnderline(dc, runX, rowY + metrics.UnderlineY, runW, d.Underline, d.UnderlineColor, metrics.StrokeThickness);
                }
                if ((d.Flags & StyleFlags.Strikethrough) != 0)
                {
                    dc.DrawLine(
                        new Point(runX, rowY + metrics.StrikethroughY),
                        new Point(runX + runW, rowY + metrics.StrikethroughY),
                        d.Foreground,
                        new Stroke(metrics.StrokeThickness));
                }
                if ((d.Flags & StyleFlags.Overline) != 0)
                {
                    dc.DrawLine(
                        new Point(runX, rowY + 1f),
                        new Point(runX + runW, rowY + 1f),
                        d.Foreground,
                        new Stroke(metrics.StrokeThickness));
                }
            }

            // Pre-built ASCII GlyphRun batches (zero allocations on cache hit)
            var batches = compiled.AsciiBatches;
            float baselineY = rowY + baseline;
            for (int i = 0; i < batches.Length; i++)
            {
                var b = batches[i];
                dc.DrawGlyphRun(b.Run, new Point(ox + b.StartCol * cw, baselineY), b.Color);
                stats.GlyphRunBatches++;
            }

            // Shaped Unicode / CJK / Grapheme cells (cached in TerminalGlyphLayoutCache)
            var shaped = compiled.ShapedCells;
            if (shaped.Length > 0 && textMetrics is not null)
            {
                for (int i = 0; i < shaped.Length; i++)
                {
                    var sc = shaped[i];
                    TerminalView.DrawShapedCell(dc, textMetrics, layoutCache, sc.Text, ox + sc.Col * cw, rowY, ch, sc.Bold, sc.Italic, sc.Color);
                    stats.ShapedLayoutDraws++;
                }
            }

            // Built-in box/block glyphs & external custom glyphs (e.g. RecordCircleGlyph)
            var customs = compiled.CustomCells;
            if (customs.Length > 0)
            {
                Color? batchColor = null;
                customLines.Clear();
                customRects.Clear();

                for (int i = 0; i < customs.Length; i++)
                {
                    var cc = customs[i];
                    float cellW = cc.IsWide ? cw * 2f : cw;
                    var cellRect = new Rect(ox + cc.Col * cw, rowY, cellW, ch);
                    if (cc.IsExternal)
                    {
                        drawExternalCustomGlyph?.Invoke(dc, cc.Codepoint, cellRect, cc.Color);
                        continue;
                    }

                    if (batchColor is { } cur && cur != cc.Color)
                    {
                        FlushCustomBatch(dc, customLines, customRects, cur, metrics.StrokeThickness);
                    }
                    batchColor = cc.Color;

                    if (!TerminalBuiltInGlyphs.TryAppendCustomGlyph(cc.Codepoint, cellRect, customLines, customRects))
                    {
                        FlushCustomBatch(dc, customLines, customRects, cc.Color, metrics.StrokeThickness);
                        TerminalBuiltInGlyphs.TryDrawCustomGlyph(dc, cc.Codepoint, cellRect, cc.Color, metrics.StrokeThickness);
                    }
                }

                if (batchColor is { } finalColor)
                {
                    FlushCustomBatch(dc, customLines, customRects, finalColor, metrics.StrokeThickness);
                }
            }

            // Headless fallback glyphs (when TextEngine is unavailable)
            var fallbacks = compiled.FallbackCells;
            for (int i = 0; i < fallbacks.Length; i++)
            {
                var fb = fallbacks[i];
                float cellW = fb.IsWide ? cw * 2f : cw;
                var cellRect = new Rect(ox + fb.Col * cw, rowY, cellW, ch);
                TerminalBuiltInGlyphs.DrawFallbackGlyph(dc, fb.Codepoint, cellRect, fb.Color, bold: false, italic: false);
                stats.FallbackGlyphDraws++;
            }
        }
    }

    private static void FlushCustomBatch(
        DrawingContext dc,
        List<LineSegment> lines,
        List<Rect> rects,
        Color color,
        float strokeThickness)
    {
        if (!color.IsTransparent)
        {
            if (rects.Count > 0)
            {
                dc.FillRects(CollectionsMarshal.AsSpan(rects), color);
            }
            if (lines.Count > 0)
            {
                dc.DrawLines(CollectionsMarshal.AsSpan(lines), color, new Stroke(MathF.Max(1f, strokeThickness)));
            }
        }
        lines.Clear();
        rects.Clear();
    }
}
