using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using StreamMark.AwAUI.Extensions;

namespace StreamMark.RaTeX;

/// <summary>
/// RaTeX 显示列表对应的 <see cref="MathLayout"/>。排版数据不可变、可跨线程共享；
/// AwAUI 绘制图元（<see cref="GlyphRun"/> / <see cref="VectorPath"/> / 矩形）在首次按某个字号绘制时构建并缓存。
/// </summary>
public sealed class RaTeXMathLayout : MathLayout
{
    /// <summary>传给 RaTeX 的默认颜色哨兵：带此颜色的条目在绘制时使用 foreground 画刷。</summary>
    internal static readonly DisplayColor DefaultColorSentinel = new(0.0123f, 0.0456f, 0.0789f, 1f);

    private const int MaxCachedSizes = 4;

    private readonly List<(double FontSize, DrawOp[] Ops)> _plans = new(MaxCachedSizes);

    public RaTeXMathLayout(DisplayList displayList)
    {
        DisplayList = displayList ?? throw new ArgumentNullException(nameof(displayList));
    }

    public DisplayList DisplayList { get; }

    public override double Width => DisplayList.Width;
    public override double Ascent => DisplayList.Height;
    public override double Descent => DisplayList.Depth;

    public override void Draw(DrawingContext context, Point origin, double fontSize, Brush foreground)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (fontSize <= 0 || DisplayList.Items.Count == 0) return;

        var ops = GetPlan(fontSize);
        var defaultPaint = new Paint(foreground);
        context.Save();
        context.Translate(origin.X, origin.Y);
        try
        {
            foreach (var op in ops)
            {
                switch (op)
                {
                    case GlyphOp g:
                        context.DrawGlyphRun(g.Run, Point.Zero, g.Paint ?? defaultPaint);
                        break;
                    case RectOp r:
                        context.FillRect(r.Rect, r.Paint ?? defaultPaint);
                        break;
                    case PathOp p when p.Stroke is not null:
                        context.StrokePath(p.Path, p.Paint ?? defaultPaint, p.Stroke);
                        break;
                    case PathOp p:
                        context.FillPath(p.Path, p.Paint ?? defaultPaint);
                        break;
                }
            }
        }
        finally
        {
            context.Restore();
        }
    }

    private DrawOp[] GetPlan(double fontSize)
    {
        lock (_plans)
        {
            foreach (var (size, cached) in _plans)
            {
                if (size == fontSize) return cached;
            }
            var ops = BuildPlan(fontSize);
            if (_plans.Count == MaxCachedSizes)
            {
                _plans.RemoveAt(0);
            }
            _plans.Add((fontSize, ops));
            return ops;
        }
    }

    private DrawOp[] BuildPlan(double em)
    {
        var ops = new List<DrawOp>(DisplayList.Items.Count);
        var batch = new GlyphBatch();
        foreach (var item in DisplayList.Items)
        {
            switch (item.Type)
            {
                case "GlyphPath":
                    if (KaTeXFonts.Resolve(item.Font, item.CharCode) is not { } glyph) continue;
                    var size = (float)(em * (item.Scale > 0 ? item.Scale : 1));
                    var color = ColorFor(item.Color);
                    var x = (float)(item.X * em);
                    var y = (float)(item.Y * em);
                    if (!batch.TryAppend(glyph, size, color, x, y))
                    {
                        batch.Flush(ops);
                        batch.Start(glyph, size, color, x, y);
                    }
                    break;
                case "Line":
                    batch.Flush(ops);
                    AddLine(ops, item, em);
                    break;
                case "Rect":
                    batch.Flush(ops);
                    if (item.Width > 0 && item.Height > 0)
                    {
                        ops.Add(new RectOp(PaintFor(item.Color),
                            new Rect((float)(item.X * em), (float)(item.Y * em), (float)(item.Width * em), (float)(item.Height * em))));
                    }
                    break;
                case "Path":
                    batch.Flush(ops);
                    AddPath(ops, item, em);
                    break;
            }
        }
        batch.Flush(ops);
        return ops.ToArray();
    }

    private static void AddLine(List<DrawOp> ops, DisplayItem item, double em)
    {
        if (item.Width <= 0) return;
        var paint = PaintFor(item.Color);
        var t = (float)Math.Max(item.Thickness * em, 1.0);
        var x = (float)(item.X * em);
        var top = (float)(item.Y * em) - t / 2f;
        var width = (float)(item.Width * em);
        if (item.Dashed == true)
        {
            var dash = MathF.Max(4f * t, 2f);
            for (var cx = x; cx < x + width; cx += 2f * dash)
            {
                ops.Add(new RectOp(paint, new Rect(cx, top, MathF.Min(dash, x + width - cx), t)));
            }
        }
        else
        {
            ops.Add(new RectOp(paint, new Rect(x, top, width, t)));
        }
    }

    private static void AddPath(List<DrawOp> ops, DisplayItem item, double em)
    {
        var commands = item.Commands;
        if (commands is null || commands.Count == 0) return;
        var paint = PaintFor(item.Color);
        if (item.Fill)
        {
            var start = 0;
            for (var i = 1; i <= commands.Count; i++)
            {
                if (i == commands.Count || commands[i].Type == "MoveTo")
                {
                    if (BuildPath(commands, start, i, item.X, item.Y, em) is { } path)
                    {
                        ops.Add(new PathOp(paint, path, null));
                    }
                    start = i;
                }
            }
        }
        else if (BuildPath(commands, 0, commands.Count, item.X, item.Y, em) is { } path)
        {
            var thickness = (float)Math.Max(em * 0.0375, 0.75);
            ops.Add(new PathOp(paint, path, new Stroke(thickness, StrokeCap.Round, StrokeJoin.Round)));
        }
    }

    private static VectorPath? BuildPath(IReadOnlyList<PathCommand> commands, int start, int end, double ox, double oy, double em)
    {
        var pb = new PathBuilder { FillRule = FillRule.EvenOdd };
        var any = false;
        var open = false;
        Point P(double x, double y) => new((float)((ox + x) * em), (float)((oy + y) * em));
        for (var i = start; i < end; i++)
        {
            var c = commands[i];
            switch (c.Type)
            {
                case "MoveTo":
                    pb.MoveTo(P(c.X, c.Y));
                    open = true;
                    break;
                case "LineTo" when open:
                    pb.LineTo(P(c.X, c.Y));
                    any = true;
                    break;
                case "CubicTo" when open:
                    pb.CubicTo(P(c.X1, c.Y1), P(c.X2, c.Y2), P(c.X, c.Y));
                    any = true;
                    break;
                case "QuadTo" when open:
                    pb.QuadTo(P(c.X1, c.Y1), P(c.X, c.Y));
                    any = true;
                    break;
                case "Close" when open:
                    pb.Close();
                    open = false;
                    break;
            }
        }
        return any ? pb.ToPath() : null;
    }

    private static Color? ColorFor(DisplayColor? color)
    {
        if (color is not { } c || IsSentinel(c)) return null;
        return new Color(Math.Clamp(c.R, 0f, 1f), Math.Clamp(c.G, 0f, 1f), Math.Clamp(c.B, 0f, 1f), Math.Clamp(c.A, 0f, 1f));
    }

    private static Paint? PaintFor(DisplayColor? color) =>
        ColorFor(color) is { } c ? new Paint(c) : (Paint?)null;

    private static bool IsSentinel(DisplayColor c)
    {
        var s = DefaultColorSentinel;
        return Math.Abs(c.R - s.R) < 1e-4 && Math.Abs(c.G - s.G) < 1e-4 && Math.Abs(c.B - s.B) < 1e-4;
    }

    private abstract class DrawOp(Paint? paint)
    {
        public Paint? Paint { get; } = paint;
    }

    private sealed class GlyphOp(Paint? paint, GlyphRun run) : DrawOp(paint)
    {
        public GlyphRun Run { get; } = run;
    }

    private sealed class RectOp(Paint? paint, Rect rect) : DrawOp(paint)
    {
        public Rect Rect { get; } = rect;
    }

    private sealed class PathOp(Paint? paint, VectorPath path, Stroke? stroke) : DrawOp(paint)
    {
        public VectorPath Path { get; } = path;
        public Stroke? Stroke { get; } = stroke;
    }

    /// <summary>把同字体、同字号、同颜色的连续字形合并成一个 AwAUI <see cref="GlyphRun"/>。</summary>
    private sealed class GlyphBatch
    {
        private readonly List<ushort> _glyphs = [];
        private readonly List<Point> _positions = [];
        private FontFace? _face;
        private float _size;
        private Color? _color;

        public bool TryAppend(ResolvedGlyph glyph, float size, Color? color, float x, float y)
        {
            if (_face is null || !ReferenceEquals(_face, glyph.Face) || _size != size || _color != color)
            {
                return false;
            }
            _glyphs.Add(glyph.GlyphIndex);
            _positions.Add(new Point(x, y));
            return true;
        }

        public void Start(ResolvedGlyph glyph, float size, Color? color, float x, float y)
        {
            _face = glyph.Face;
            _size = size;
            _color = color;
            _glyphs.Add(glyph.GlyphIndex);
            _positions.Add(new Point(x, y));
        }

        public void Flush(List<DrawOp> ops)
        {
            if (_face is null || _glyphs.Count == 0)
            {
                _face = null;
                _glyphs.Clear();
                _positions.Clear();
                return;
            }
            var run = new GlyphRun(_face, _size, _glyphs.ToArray(), _positions.ToArray());
            ops.Add(new GlyphOp(_color is { } c ? new Paint(c) : (Paint?)null, run));
            _face = null;
            _glyphs.Clear();
            _positions.Clear();
        }
    }
}
