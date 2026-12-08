using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Commands;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Shapes headline text via AwAUI's <see cref="TextEngine"/> / <see cref="TextLayout"/>, extracts exact OpenType /
/// TrueType glyph outlines via <see cref="FontFace.GetOutline(ushort, in FontVariation, PathBuilder, in Matrix3x2)"/>,
/// and computes the 4×4 supersampled non-zero-winding coverage mask (<c>CoverageSamples = 4</c> of 16 samples per cell)
/// matching official <c>TKCode.Arc.SandText</c> 1:1.
/// </summary>
internal sealed class SandTextGlyphSampler
{
    private static readonly Paint MaskPaint = new(Color.Black);
    private static readonly Vector2[] SyntheticBoldOffsets =
    [
        new(1f, 0f),
        new(0.5f, -0.5f),
        new(0.5f, 0.5f),
    ];

    private readonly struct Edge
    {
        public readonly float X0, Y0, X1, Y1;
        public readonly int Dir; // +1 downward (Y0 < Y1), -1 upward (Y0 > Y1)

        public Edge(float x0, float y0, float x1, float y1, int dir)
        {
            X0 = x0;
            Y0 = y0;
            X1 = x1;
            Y1 = y1;
            Dir = dir;
        }
    }

    private readonly struct Crossing
    {
        public readonly float X;
        public readonly int Dir;

        public Crossing(float x, int dir)
        {
            X = x;
            Dir = dir;
        }
    }

    private readonly struct PlacedGlyph
    {
        public readonly VectorPath Outline;
        public readonly float OriginX;
        public readonly float OffsetY;

        public PlacedGlyph(VectorPath outline, float originX, float offsetY)
        {
            Outline = outline;
            OriginX = originX;
            OffsetY = offsetY;
        }
    }

    private readonly PathBuilder _pathBuilder = new();
    private readonly List<PlacedGlyph> _glyphs = [];
    private readonly List<Edge> _edges = [];
    private readonly List<Crossing> _crossings = [];
    private byte[] _rowCounts = [];

    /// <summary>Measures the natural single-line advance width of <paramref name="text"/> at <paramref name="em"/>.</summary>
    public static double MeasureNaturalWidth(
        TextEngine textEngine,
        string? text,
        IReadOnlyList<string>? fontFamilies,
        FontWeight fontWeight,
        FontStyle fontStyle,
        double em)
    {
        if (string.IsNullOrEmpty(text) || em <= 0)
        {
            return 0;
        }
        var layout = CreateLayout(textEngine, text, fontFamilies, fontWeight, fontStyle, em);
        return layout?.Width ?? 0;
    }

    /// <summary>
    /// Fills <paramref name="mask"/> (<paramref name="columns"/> × <paramref name="rows"/>) with exact 4×4 supersampled
    /// glyph coverage: text centered on its advance width, shrunk to 94% of the grid width when too wide, baseline
    /// <c>0.515 em</c> above the bottom raised by a third of the deepest descender, and each cell marked when at least
    /// 4 of its 16 sub-samples lie inside a glyph outline.
    /// </summary>
    public void BuildMask(
        TextEngine textEngine,
        string? text,
        IReadOnlyList<string>? fontFamilies,
        FontWeight fontWeight,
        FontStyle fontStyle,
        double em,
        double grain,
        int columns,
        int rows,
        Span<bool> mask)
    {
        int cells = columns * rows;
        mask.Slice(0, cells).Clear();

        if (string.IsNullOrEmpty(text) || em <= 0 || columns <= 0 || rows <= 0)
        {
            return;
        }

        var layout = CreateLayout(textEngine, text, fontFamilies, fontWeight, fontStyle, em);
        if (layout is null)
        {
            return;
        }

        double gridWidth = columns * grain;
        double gridHeight = rows * grain;

        if (layout.Width > gridWidth * SandText.FitShare && layout.Width > 0)
        {
            em *= gridWidth * SandText.FitShare / layout.Width;
            layout = CreateLayout(textEngine, text, fontFamilies, fontWeight, fontStyle, em);
            if (layout is null)
            {
                return;
            }
        }

        _glyphs.Clear();
        double left = (gridWidth - layout.Width) * 0.5;
        double descent = 0.0;

        using (var dc = new DrawingContext(64))
        {
            layout.PaintGlyphMask(dc, Point.Zero, MaskPaint);
            var list = dc.Finish();
            var reader = list.GetReader();
            while (reader.MoveNext())
            {
                if (reader.Op != DrawOp.DrawGlyphRun)
                {
                    continue;
                }
                var cmd = reader.Read<DrawGlyphRunCmd>();
                var run = reader.GetGlyphRun(cmd);
                if (run.IsEmpty || run.Face.Metrics.UnitsPerEm <= 0)
                {
                    continue;
                }
                var face = run.Face;
                float scale = run.Size / face.Metrics.UnitsPerEm;
                var glyphMatrix = run.IsSyntheticOblique
                    ? new Matrix3x2(scale, 0f, -GlyphRun.SyntheticObliqueSkew * scale, scale, 0f, 0f)
                    : Matrix3x2.CreateScale(scale);
                float boldExtent = run.IsSyntheticBold ? GlyphRun.GetSyntheticBoldExtent(run.Size) : 0f;
                var glyphIds = run.Glyphs;
                var positions = run.Positions;

                for (int i = 0; i < run.Count; i++)
                {
                    ushort gid = glyphIds[i];
                    var pos = positions[i];
                    _pathBuilder.Clear();
                    if (!face.GetOutline(gid, run.Variation, _pathBuilder, glyphMatrix))
                    {
                        continue;
                    }
                    if (boldExtent > 0f)
                    {
                        for (int b = 0; b < SyntheticBoldOffsets.Length; b++)
                        {
                            var o = SyntheticBoldOffsets[b];
                            face.GetOutline(gid, run.Variation, _pathBuilder,
                                glyphMatrix * Matrix3x2.CreateTranslation(o.X * boldExtent, o.Y * boldExtent));
                        }
                    }

                    var outline = _pathBuilder.ToPath();
                    if (outline.IsEmpty || outline.Bounds.Width <= 0f || outline.Bounds.Height <= 0f)
                    {
                        continue;
                    }

                    float gx = (float)left + cmd.Origin.X + pos.X;
                    float gy = pos.Y;
                    _glyphs.Add(new PlacedGlyph(outline, gx, gy));
                    descent = Math.Max(descent, outline.Bounds.Bottom + gy);
                }
            }
        }

        double baseline = gridHeight - SandText.BaselineFromBottomEm * em - descent * SandText.DescentLift;

        if (_glyphs.Count == 0)
        {
            // Platform/font has no vector outlines: fall back to filling cap height to baseline (matches TKCode.Arc).
            FillBox(left, baseline - 0.7 * em, left + layout.Width, baseline, grain, columns, rows, mask);
            return;
        }

        float flatness = MathF.Max(0.08f, (float)grain * 0.12f);
        for (int i = 0; i < _glyphs.Count; i++)
        {
            var g = _glyphs[i];
            SampleGlyph(g.Outline, g.OriginX, (float)(baseline + g.OffsetY), (float)grain, flatness, columns, rows, mask);
        }
        _glyphs.Clear();
    }

    private static TextLayout? CreateLayout(
        TextEngine textEngine,
        string text,
        IReadOnlyList<string>? fontFamilies,
        FontWeight fontWeight,
        FontStyle fontStyle,
        double em)
    {
        if (string.IsNullOrEmpty(text) || em <= 0)
        {
            return null;
        }
        var style = new ParagraphStyle
        {
            MaxLines = 1,
            TextStyle = new TextStyle
            {
                FontFamilies = fontFamilies is { Count: > 0 } ? fontFamilies : Array.Empty<string>(),
                FontSize = (float)em,
                FontWeight = fontWeight,
                FontStyle = fontStyle,
                LetterSpacing = (float)(SandText.TrackingEm * em),
                Color = Color.Black,
            },
        };
        return textEngine.CreateLayout(text, style, float.PositiveInfinity);
    }

    /// <summary>
    /// Rasterizes one glyph outline into <paramref name="mask"/> using exact 4×4 supersampled non-zero winding
    /// scanlines (<c>inside >= CoverageSamples</c>, i.e. ≥ 4 of 16 sub-samples inside).
    /// </summary>
    private void SampleGlyph(
        VectorPath outline,
        float originX,
        float baseline,
        float grain,
        float flatness,
        int columns,
        int rows,
        Span<bool> mask)
    {
        _edges.Clear();
        FlattenPathToEdges(outline, flatness, _edges);
        if (_edges.Count == 0)
        {
            return;
        }

        var bounds = outline.Bounds;
        int c0 = Math.Max(0, (int)MathF.Floor((originX + bounds.Left) / grain));
        int c1 = Math.Min(columns - 1, (int)MathF.Ceiling((originX + bounds.Right) / grain));
        int r0 = Math.Max(0, (int)MathF.Floor((baseline + bounds.Top) / grain));
        int r1 = Math.Min(rows - 1, (int)MathF.Ceiling((baseline + bounds.Bottom) / grain));
        if (c0 > c1 || r0 > r1)
        {
            return;
        }

        int spanCols = c1 - c0 + 1;
        if (_rowCounts.Length < spanCols)
        {
            _rowCounts = new byte[Math.Max(spanCols, 64)];
        }

        float invGrain = 1f / grain;
        float quarterGrain = grain * 0.25f;

        for (int row = r0; row <= r1; row++)
        {
            Array.Clear(_rowCounts, 0, spanCols);
            float rowTop = row * grain - baseline;

            for (int sy = 0; sy < 4; sy++)
            {
                float sampleY = rowTop + (sy + 0.5f) * quarterGrain;
                _crossings.Clear();

                for (int e = 0; e < _edges.Count; e++)
                {
                    var edge = _edges[e];
                    if (edge.Dir > 0)
                    {
                        if (sampleY < edge.Y0 || sampleY >= edge.Y1) continue;
                    }
                    else
                    {
                        if (sampleY < edge.Y1 || sampleY >= edge.Y0) continue;
                    }

                    float t = (sampleY - edge.Y0) / (edge.Y1 - edge.Y0);
                    float x = edge.X0 + t * (edge.X1 - edge.X0);
                    _crossings.Add(new Crossing(x, edge.Dir));
                }

                int count = _crossings.Count;
                if (count < 2)
                {
                    continue;
                }

                // Insertion sort crossings by X (tiny list: typically 2–8 entries per glyph scanline).
                for (int i = 1; i < count; i++)
                {
                    var key = _crossings[i];
                    int j = i - 1;
                    while (j >= 0 && _crossings[j].X > key.X)
                    {
                        _crossings[j + 1] = _crossings[j];
                        j--;
                    }
                    _crossings[j + 1] = key;
                }

                int winding = 0;
                for (int i = 0; i < count - 1; i++)
                {
                    winding += _crossings[i].Dir;
                    if (winding == 0)
                    {
                        continue;
                    }

                    float xStart = _crossings[i].X + originX;
                    float xEnd = _crossings[i + 1].X + originX;
                    if (xEnd <= xStart)
                    {
                        continue;
                    }

                    // Sample centers lie at (c + (sx + 0.5) / 4) * grain = (k + 0.5) * (grain / 4), where k = c * 4 + sx.
                    int kStart = (int)MathF.Ceiling(xStart * 4f * invGrain - 0.5f);
                    int kEnd = (int)MathF.Floor(xEnd * 4f * invGrain - 0.5f);
                    int kMin = c0 * 4;
                    int kMax = c1 * 4 + 3;
                    if (kStart < kMin) kStart = kMin;
                    if (kEnd > kMax) kEnd = kMax;

                    for (int k = kStart; k <= kEnd; k++)
                    {
                        _rowCounts[(k >> 2) - c0]++;
                    }
                }
            }

            int rowOffset = row * columns;
            for (int c = c0; c <= c1; c++)
            {
                if (_rowCounts[c - c0] >= SandText.CoverageSamples)
                {
                    mask[rowOffset + c] = true;
                }
            }
        }
    }

    private static void FlattenPathToEdges(VectorPath path, float flatness, List<Edge> edges)
    {
        var verbs = path.Verbs;
        var points = path.Points;
        int pi = 0;
        Point start = default;
        Point cur = default;
        bool hasSubpath = false;

        for (int vi = 0; vi < verbs.Length; vi++)
        {
            switch (verbs[vi])
            {
                case PathVerb.Move:
                    if (hasSubpath)
                    {
                        AddEdge(edges, cur, start);
                    }
                    start = cur = points[pi++];
                    hasSubpath = true;
                    break;

                case PathVerb.Line:
                {
                    var p1 = points[pi++];
                    AddEdge(edges, cur, p1);
                    cur = p1;
                    break;
                }

                case PathVerb.Quad:
                {
                    var c = points[pi++];
                    var p1 = points[pi++];
                    FlattenQuad(edges, cur, c, p1, flatness, 0);
                    cur = p1;
                    break;
                }

                case PathVerb.Cubic:
                {
                    var c1 = points[pi++];
                    var c2 = points[pi++];
                    var p1 = points[pi++];
                    FlattenCubic(edges, cur, c1, c2, p1, flatness, 0);
                    cur = p1;
                    break;
                }

                case PathVerb.Close:
                    if (hasSubpath)
                    {
                        AddEdge(edges, cur, start);
                        cur = start;
                        hasSubpath = false;
                    }
                    break;
            }
        }

        if (hasSubpath)
        {
            AddEdge(edges, cur, start);
        }
    }

    private static void FlattenQuad(List<Edge> edges, Point p0, Point c, Point p1, float flatness, int depth)
    {
        if (depth >= 8)
        {
            AddEdge(edges, p0, p1);
            return;
        }
        float mx = 0.5f * (p0.X + p1.X);
        float my = 0.5f * (p0.Y + p1.Y);
        float dx = c.X - mx;
        float dy = c.Y - my;
        if (dx * dx + dy * dy <= flatness * flatness * 4f)
        {
            AddEdge(edges, p0, p1);
            return;
        }
        var q0 = new Point(0.5f * (p0.X + c.X), 0.5f * (p0.Y + c.Y));
        var q1 = new Point(0.5f * (c.X + p1.X), 0.5f * (c.Y + p1.Y));
        var mid = new Point(0.5f * (q0.X + q1.X), 0.5f * (q0.Y + q1.Y));
        FlattenQuad(edges, p0, q0, mid, flatness, depth + 1);
        FlattenQuad(edges, mid, q1, p1, flatness, depth + 1);
    }

    private static void FlattenCubic(List<Edge> edges, Point p0, Point c1, Point c2, Point p1, float flatness, int depth)
    {
        if (depth >= 8)
        {
            AddEdge(edges, p0, p1);
            return;
        }
        float d1x = 3f * c1.X - 2f * p0.X - p1.X;
        float d1y = 3f * c1.Y - 2f * p0.Y - p1.Y;
        float d2x = 3f * c2.X - 2f * p1.X - p0.X;
        float d2y = 3f * c2.Y - 2f * p1.Y - p0.Y;
        float maxD2 = MathF.Max(d1x * d1x + d1y * d1y, d2x * d2x + d2y * d2y);
        if (maxD2 <= 16f * flatness * flatness)
        {
            AddEdge(edges, p0, p1);
            return;
        }
        var p01 = new Point(0.5f * (p0.X + c1.X), 0.5f * (p0.Y + c1.Y));
        var p12 = new Point(0.5f * (c1.X + c2.X), 0.5f * (c1.Y + c2.Y));
        var p23 = new Point(0.5f * (c2.X + p1.X), 0.5f * (c2.Y + p1.Y));
        var p012 = new Point(0.5f * (p01.X + p12.X), 0.5f * (p01.Y + p12.Y));
        var p123 = new Point(0.5f * (p12.X + p23.X), 0.5f * (p12.Y + p23.Y));
        var mid = new Point(0.5f * (p012.X + p123.X), 0.5f * (p012.Y + p123.Y));
        FlattenCubic(edges, p0, p01, p012, mid, flatness, depth + 1);
        FlattenCubic(edges, mid, p123, p23, p1, flatness, depth + 1);
    }

    private static void AddEdge(List<Edge> edges, Point a, Point b)
    {
        if (a.Y == b.Y)
        {
            return;
        }
        int dir = a.Y < b.Y ? 1 : -1;
        edges.Add(new Edge(a.X, a.Y, b.X, b.Y, dir));
    }

    private static void FillBox(
        double left,
        double top,
        double right,
        double bottom,
        double grain,
        int columns,
        int rows,
        Span<bool> mask)
    {
        int c0 = Math.Max(0, (int)Math.Floor(left / grain));
        int c1 = Math.Min(columns - 1, (int)Math.Ceiling(right / grain) - 1);
        int r0 = Math.Max(0, (int)Math.Floor(top / grain));
        int r1 = Math.Min(rows - 1, (int)Math.Ceiling(bottom / grain) - 1);
        for (int row = r0; row <= r1; row++)
        {
            int rowOffset = row * columns;
            for (int col = c0; col <= c1; col++)
            {
                mask[rowOffset + col] = true;
            }
        }
    }
}
