using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Arc-length-parameterized polyline path for <see cref="ReasoningTree"/> edges and the winning path,
/// supporting cached full <see cref="VectorPath"/> strokes and arbitrary sub-range slicing <c>[from, to]</c>
/// for draw-in, retraction, and leading-head sheen rendering.
/// </summary>
internal sealed class ReasoningTreePath
{
    private readonly List<Point> _points = new(32);
    private readonly List<double> _lengths = new(32);
    private VectorPath? _fullPath;

    public double Length => _lengths.Count == 0 ? 0.0 : _lengths[^1];
    public IReadOnlyList<Point> Points => _points;
    public Point Start => _points.Count == 0 ? default : _points[0];
    public Point End => _points.Count == 0 ? default : _points[^1];

    public ReasoningTreePath Clear()
    {
        _points.Clear();
        _lengths.Clear();
        _fullPath = null;
        return this;
    }

    public ReasoningTreePath MoveTo(Point point)
    {
        if (_points.Count > 0)
        {
            Clear();
        }
        Add(point);
        return this;
    }

    public ReasoningTreePath LineTo(Point point)
    {
        Add(point);
        return this;
    }

    public ReasoningTreePath CubicTo(Point control1, Point control2, Point end, int samples = 24)
    {
        var start = End;
        for (int i = 1; i <= samples; i++)
        {
            double t = i / (double)samples;
            double u = 1.0 - t;
            double x = u * u * u * start.X + 3.0 * u * u * t * control1.X + 3.0 * u * t * t * control2.X + t * t * t * end.X;
            double y = u * u * u * start.Y + 3.0 * u * u * t * control1.Y + 3.0 * u * t * t * control2.Y + t * t * t * end.Y;
            Add(new Point((float)x, (float)y));
        }
        return this;
    }

    /// <summary>
    /// Circular arc around <paramref name="center"/> from <paramref name="startDegrees"/> sweeping
    /// <paramref name="sweepDegrees"/> (0° = 12 o'clock, clockwise), matching official <c>ExplainerPath.ArcTo</c>.
    /// </summary>
    public ReasoningTreePath ArcTo(Point center, double radius, double startDegrees, double sweepDegrees, double degreesPerPiece = 15.0)
    {
        int pieces = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweepDegrees) / Math.Max(0.25, degreesPerPiece)));
        for (int i = 0; i <= pieces; i++)
        {
            var point = OnCircle(center, radius, startDegrees + sweepDegrees * i / pieces);
            if (i == 0 && _points.Count > 0 && Near(point, End))
            {
                continue;
            }
            Add(point);
        }
        return this;
    }

    public static Point OnCircle(Point center, double radius, double degrees)
    {
        double radians = degrees * Math.PI / 180.0;
        return new Point(
            (float)(center.X + radius * Math.Sin(radians)),
            (float)(center.Y - radius * Math.Cos(radians)));
    }

    public VectorPath FullPath
    {
        get
        {
            if (_fullPath is { } cached)
            {
                return cached;
            }
            var pb = new PathBuilder();
            if (_points.Count > 0)
            {
                pb.MoveTo(_points[0].X, _points[0].Y);
                for (int i = 1; i < _points.Count; i++)
                {
                    pb.LineTo(_points[i].X, _points[i].Y);
                }
            }
            _fullPath = pb.ToPath();
            return _fullPath;
        }
    }

    /// <summary>Builds a partial <see cref="VectorPath"/> between <paramref name="fromDistance"/> and <paramref name="toDistance"/>.</summary>
    public VectorPath? Slice(double fromDistance, double toDistance)
    {
        if (_points.Count < 2 || Length <= 0.01)
        {
            return null;
        }
        double start = Math.Clamp(fromDistance, 0.0, Length);
        double end = Math.Clamp(toDistance, 0.0, Length);
        if (end - start <= 0.05)
        {
            return null;
        }
        if (start <= 0.05 && end >= Length - 0.05)
        {
            return FullPath;
        }

        int startSeg = Segment(start);
        var pb = new PathBuilder();
        var p0 = InterpolateSegment(startSeg, start);
        pb.MoveTo(p0.X, p0.Y);

        for (int i = startSeg + 1; i < _points.Count; i++)
        {
            double segEnd = _lengths[i];
            if (segEnd < end)
            {
                pb.LineTo(_points[i].X, _points[i].Y);
            }
            else
            {
                var pEnd = InterpolateSegment(i - 1, end);
                pb.LineTo(pEnd.X, pEnd.Y);
                break;
            }
        }
        return pb.ToPath();
    }

    private Point InterpolateSegment(int segIndex, double distance)
    {
        double from = _lengths[segIndex];
        double span = _lengths[segIndex + 1] - from;
        double t = span > 1e-6 ? Math.Clamp((distance - from) / span, 0.0, 1.0) : 0.0;
        var a = _points[segIndex];
        var b = _points[segIndex + 1];
        return new Point((float)(a.X + (b.X - a.X) * t), (float)(a.Y + (b.Y - a.Y) * t));
    }

    private int Segment(double distance)
    {
        int lo = 0;
        int hi = _lengths.Count - 2;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (_lengths[mid] <= distance)
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return lo;
    }

    private void Add(Point point)
    {
        if (_points.Count == 0)
        {
            _points.Add(point);
            _lengths.Add(0.0);
        }
        else
        {
            var last = _points[^1];
            double dx = point.X - last.X;
            double dy = point.Y - last.Y;
            _points.Add(point);
            _lengths.Add(_lengths[^1] + Math.Sqrt(dx * dx + dy * dy));
        }
        _fullPath = null;
    }

    private static bool Near(Point a, Point b) => Math.Abs(a.X - b.X) < 0.01f && Math.Abs(a.Y - b.Y) < 0.01f;
}

/// <summary>
/// Pure geometry of the <see cref="ReasoningTree"/> stage ported 1:1 from official <c>TKCode.Arc.ReasoningTreeLayout</c>.
/// Two layouts chosen by the stage's own width:
/// <list type="bullet">
/// <item>Wide (620px and up): four columns (Question 19%, Depths 1–3 each 22.5%, three 4.5% gaps) under 18px headers.</item>
/// <item>Narrow (&lt; 620px): vertical outline in DFS pre-order, indented 16px per depth with rounded elbows.</item>
/// </list>
/// </summary>
internal static class ReasoningTreeLayout
{
    public const double WideBreakpoint = 620.0;
    public const double CompactCardWidth = 520.0;
    public const double TinyCardWidth = 306.0;

    public const double HeaderHeight = 18.0;
    public const double ContentTop = 30.0;
    public const double ThoughtHeight = 54.0;
    public const double RootHeight = 84.0;
    public const double Pitch = 62.0;

    public const double QuestionShare = 0.19;
    public const double DepthShare = 0.225;
    public const double GapShare = 0.045;

    public const double NarrowRootHeight = 62.0;
    public const double NarrowRowHeight = 44.0;
    public const double NarrowPitch = 50.0;
    public const double NarrowFirstRow = 68.0;
    public const double NarrowIndent = 16.0;
    public const double ElbowInset = 9.0;
    public const double ElbowRadius = 4.5;

    private const double Epsilon = 0.001;

    public static bool IsWide(double width) => width >= WideBreakpoint;

    public static (double X, double Width) Column(int depth, double width)
    {
        if (depth <= 0)
        {
            return (0.0, QuestionShare * width);
        }
        double x = QuestionShare * width + depth * GapShare * width + (depth - 1) * DepthShare * width;
        return (x, DepthShare * width);
    }

    public static double WideHeight(ReasoningTreeModel model, IEnumerable<ReasoningTreeResult> results)
    {
        int rows = 0;
        foreach (var result in results)
        {
            for (int depth = 1; depth <= ReasoningTreeModel.MaxDepth; depth++)
            {
                int count = 0;
                foreach (var node in model.Nodes)
                {
                    if (node.Depth == depth && result.IsShown(node.Index))
                    {
                        count++;
                    }
                }
                rows = Math.Max(rows, count);
            }
        }
        return Math.Max(ContentTop + rows * Pitch - (Pitch - ThoughtHeight), ContentTop + RootHeight);
    }

    public static Rect[] Wide(ReasoningTreeModel model, ReasoningTreeResult result, double width, double height)
    {
        var nodes = model.Nodes;
        double[] y = new double[nodes.Count];
        var rects = new Rect[nodes.Count];
        var root = Column(0, width);
        double contentCenter = (ContentTop + height) / 2.0;
        y[0] = contentCenter - RootHeight / 2.0;

        for (int depth = 1; depth <= ReasoningTreeModel.MaxDepth; depth++)
        {
            foreach (var parent in nodes)
            {
                if (parent.Depth != depth - 1 || parent.Children.Count == 0)
                {
                    continue;
                }
                double center = y[parent.Index] + HeightOf(parent) / 2.0;
                var shownChildren = parent.Children.Where(result.IsShown).ToList();
                for (int i = 0; i < shownChildren.Count; i++)
                {
                    y[shownChildren[i]] = center + (i - (shownChildren.Count - 1) / 2.0) * Pitch - ThoughtHeight / 2.0;
                }
                var hidden = parent.Children.Where(c => !result.IsShown(c)).ToList();
                for (int i = 0; i < hidden.Count; i++)
                {
                    y[hidden[i]] = center + (i - (hidden.Count - 1) / 2.0) * Pitch - ThoughtHeight / 2.0;
                }
            }

            var column = ShownColumn(model, result, y, depth);
            if (column.Count == 0)
            {
                continue;
            }
            double[] before = column.Select(i => y[i]).ToArray();
            double top = ContentTop;
            double bottom = height - ThoughtHeight;
            for (int i = 0; i < column.Count; i++)
            {
                double floor = i == 0 ? top : Math.Max(top, y[column[i - 1]] + Pitch);
                y[column[i]] = Math.Max(y[column[i]], floor);
            }
            for (int i = column.Count - 1; i >= 0; i--)
            {
                double ceiling = i == column.Count - 1 ? bottom : Math.Min(bottom, y[column[i + 1]] - Pitch);
                y[column[i]] = Math.Min(y[column[i]], ceiling);
            }
            bool moved = false;
            for (int i = 0; i < column.Count; i++)
            {
                moved |= Math.Abs(before[i] - y[column[i]]) > Epsilon;
            }
            if (!moved)
            {
                continue;
            }
            for (int level = depth - 1; level >= 1; level--)
            {
                if (!Recenter(model, result, y, level, height))
                {
                    break;
                }
            }
        }

        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            var (x, w) = node.Depth == 0 ? root : Column(node.Depth, width);
            rects[i] = new Rect((float)x, (float)y[i], (float)w, (float)HeightOf(node));
        }
        return rects;
    }

    public static void WideEdge(ReasoningTreePath path, Rect parent, Rect child)
    {
        var from = new Point(parent.Right, parent.Center.Y);
        var to = new Point(child.Left, child.Center.Y);
        float mid = (from.X + to.X) * 0.5f;
        path.Clear().MoveTo(from).CubicTo(new Point(mid, from.Y), new Point(mid, to.Y), to, 24);
    }

    public static void WidePath(ReasoningTreePath path, IReadOnlyList<Rect> chain)
    {
        path.Clear();
        if (chain.Count < 2)
        {
            return;
        }
        path.MoveTo(new Point(chain[0].Right, chain[0].Center.Y));
        for (int i = 1; i < chain.Count; i++)
        {
            var from = new Point(chain[i - 1].Right, chain[i - 1].Center.Y);
            var to = new Point(chain[i].Left, chain[i].Center.Y);
            float mid = (from.X + to.X) * 0.5f;
            path.CubicTo(new Point(mid, from.Y), new Point(mid, to.Y), to, 24);
            if (i < chain.Count - 1)
            {
                path.LineTo(new Point(chain[i].Right, chain[i].Center.Y));
            }
        }
    }

    public static double NarrowHeight(ReasoningTreeResult result) =>
        NarrowRootHeight + NarrowPitch * result.ShownThoughtCount;

    public static int[] OutlineOrder(ReasoningTreeModel model, ReasoningTreeResult result)
    {
        var order = new List<int>();
        Visit(model, result, 0, order);
        return order.ToArray();
    }

    public static Rect NarrowRect(ReasoningTreeNodeData node, int row, double width)
    {
        if (node.Depth == 0)
        {
            return new Rect(0f, 0f, (float)width, (float)NarrowRootHeight);
        }
        double x = NarrowIndent * node.Depth;
        return new Rect((float)x, (float)(NarrowFirstRow + row * NarrowPitch), (float)Math.Max(0.0, width - x), (float)NarrowRowHeight);
    }

    public static void NarrowPath(ReasoningTreePath path, IReadOnlyList<Rect> chain)
    {
        path.Clear();
        if (chain.Count < 2)
        {
            return;
        }
        double r = ElbowRadius;
        path.MoveTo(new Point((float)(chain[0].X + ElbowInset), chain[0].Bottom));
        for (int i = 1; i < chain.Count; i++)
        {
            var parent = chain[i - 1];
            var child = chain[i];
            double x = parent.X + ElbowInset;
            double cy = child.Center.Y;
            path.LineTo(new Point((float)x, (float)(cy - r)));
            path.ArcTo(new Point((float)(x + r), (float)(cy - r)), r, 270.0, -90.0, 15.0);
            path.LineTo(new Point(child.X, (float)cy));
            if (i < chain.Count - 1)
            {
                path.LineTo(new Point((float)(child.X + ElbowInset), (float)cy));
            }
        }
    }

    private static double HeightOf(ReasoningTreeNodeData node) => node.Depth == 0 ? RootHeight : ThoughtHeight;

    private static List<int> ShownColumn(ReasoningTreeModel model, ReasoningTreeResult result, double[] y, int depth)
    {
        var column = new List<int>();
        foreach (var node in model.Nodes)
        {
            if (node.Depth == depth && result.IsShown(node.Index))
            {
                column.Add(node.Index);
            }
        }
        column.Sort((a, b) =>
        {
            int byY = y[a].CompareTo(y[b]);
            return byY != 0 ? byY : a.CompareTo(b);
        });
        return column;
    }

    private static bool Recenter(ReasoningTreeModel model, ReasoningTreeResult result, double[] y, int level, double height)
    {
        var column = ShownColumn(model, result, y, level);
        bool moved = false;
        for (int i = 0; i < column.Count; i++)
        {
            var node = model.Nodes[column[i]];
            var children = node.Children.Where(result.IsShown).ToList();
            if (children.Count == 0)
            {
                continue;
            }
            double center = children.Average(c => y[c] + ThoughtHeight / 2.0);
            double target = center - ThoughtHeight / 2.0;
            if (Math.Abs(target - y[node.Index]) <= Epsilon)
            {
                continue;
            }
            bool fits = target >= ContentTop - Epsilon && target <= height - ThoughtHeight + Epsilon;
            if (i > 0)
            {
                fits &= target >= y[column[i - 1]] + Pitch - Epsilon;
            }
            if (i < column.Count - 1)
            {
                fits &= target <= y[column[i + 1]] - Pitch + Epsilon;
            }
            if (fits)
            {
                y[node.Index] = target;
                moved = true;
            }
        }
        return moved;
    }

    private static void Visit(ReasoningTreeModel model, ReasoningTreeResult result, int index, List<int> order)
    {
        if (!result.IsShown(index))
        {
            return;
        }
        order.Add(index);
        foreach (int child in model.Nodes[index].Children)
        {
            Visit(model, result, child, order);
        }
    }
}
