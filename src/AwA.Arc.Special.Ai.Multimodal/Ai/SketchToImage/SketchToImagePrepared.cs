using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A flattened open or closed polyline with its cumulative lengths: a pencil stroke or a brush sweep (1:1 port of
/// official <c>TKCode.Arc.SketchToImagePath</c>). It draws any leading part of itself segment by segment with a cached
/// stroke (progressive trimming without building a geometry per frame) and finds the point at a distance without allocating.
/// </summary>
internal sealed class SketchToImagePath
{
    private readonly Point[] _points;
    private readonly double[] _cumulative;

    public SketchToImagePath(IReadOnlyList<Point> points)
    {
        if (points.Count == 0)
        {
            _points = [default];
        }
        else
        {
            _points = new Point[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                _points[i] = points[i];
            }
        }

        _cumulative = new double[_points.Length];
        for (int i = 1; i < _points.Length; i++)
        {
            double dx = _points[i].X - _points[i - 1].X;
            double dy = _points[i].Y - _points[i - 1].Y;
            _cumulative[i] = _cumulative[i - 1] + Math.Sqrt(dx * dx + dy * dy);
        }
        Length = _cumulative[^1];

        var builder = new PathBuilder();
        builder.MoveTo(_points[0]);
        for (int i = 1; i < _points.Length; i++)
        {
            builder.LineTo(_points[i]);
        }
        Full = builder.ToPath();
    }

    /// <summary>The whole polyline as one cached geometry (a finished stroke).</summary>
    public VectorPath Full { get; }

    public double Length { get; }

    public Point Start => _points[0];

    public Point End => _points[^1];

    public int Count => _points.Length;

    public Point PointAt(double distance)
    {
        if (distance <= 0.0 || _points.Length == 1)
        {
            return _points[0];
        }
        if (distance >= Length)
        {
            return _points[^1];
        }
        int index = Array.BinarySearch(_cumulative, distance);
        if (index >= 0)
        {
            return _points[index];
        }
        index = ~index;
        Point a = _points[index - 1];
        Point b = _points[index];
        double span = _cumulative[index] - _cumulative[index - 1];
        double f = span <= 0.0 ? 0.0 : (distance - _cumulative[index - 1]) / span;
        return new Point((float)(a.X + (b.X - a.X) * f), (float)(a.Y + (b.Y - a.Y) * f));
    }

    /// <summary>Draws the first <paramref name="distance"/> units of the polyline. Round caps make the joints round. Zero heap allocations.</summary>
    public void Draw(DrawingContext dc, Color color, Stroke stroke, double distance)
    {
        if (distance <= 0.0 || color.IsTransparent)
        {
            return;
        }
        if (distance >= Length)
        {
            dc.StrokePath(Full, color, stroke);
            return;
        }
        for (int i = 1; i < _points.Length; i++)
        {
            if (_cumulative[i] <= distance)
            {
                dc.DrawLine(_points[i - 1], _points[i], color, stroke);
                continue;
            }
            dc.DrawLine(_points[i - 1], PointAt(distance), color, stroke);
            break;
        }
    }
}

/// <summary>One pencil stroke and its slot in the sketching stage (fractions of the stage).</summary>
internal sealed class SketchToImageStroke(SketchToImagePath path)
{
    public SketchToImagePath Path { get; } = path;

    /// <summary>Where the pen starts travelling here from the previous stroke's end.</summary>
    public double TravelStart { get; set; }

    public double Start { get; set; }

    public double End { get; set; }

    /// <summary>Where the pen comes from (the previous stroke's end; the stroke's own start for the first).</summary>
    public Point From { get; set; }
}

/// <summary>One shape of a region, ready to draw: its geometry, the flat color and brush stroke, and its finished paint.</summary>
internal sealed class SketchToImagePreparedShape
{
    public required VectorPath Geometry { get; init; }

    public Color? Flat { get; init; }

    /// <summary>The round brush stroke as wide as the region's sweep.</summary>
    public Stroke? BrushStroke { get; init; }

    public Paint? Finish { get; init; }
}

/// <summary>One region and its slot in the blocking stage (fractions of the stage).</summary>
internal sealed class SketchToImagePreparedRegion
{
    public required IReadOnlyList<SketchToImagePreparedShape> Shapes { get; init; }

    public required SketchToImagePath Sweep { get; init; }

    public double BrushWidth { get; init; }

    /// <summary>Everything the sweep covers: a finished region is drawn clipped to it, so finishing never fills more than the brush did.</summary>
    public Rect Swept { get; init; }

    public required Color Tip { get; init; }

    public double TravelStart { get; set; }

    public double Start { get; set; }

    public double End { get; set; }

    public Point From { get; set; }
}

/// <summary>
/// A <see cref="SketchToImageScene"/> made ready to draw once (1:1 port of official <c>TKCode.Arc.SketchToImagePrepared</c>):
/// strokes flattened with their time slots (by length, plus the pen's travel between them), each region's geometry,
/// brush strokes and zigzag sweep with its slot, the light, and pre-baked static <see cref="DisplayList"/>s for the
/// sharp vector photo, warm light layer, and static film grain. Built when the scene changes, never per frame.
/// </summary>
internal sealed class SketchToImagePrepared
{
    /// <summary>The share of the sketching stage the strokes take; the pen lifts away in the rest.</summary>
    public const double StrokesShare = 0.96;

    /// <summary>The share of the blocking stage the sweeps take; the brush lifts away in the rest.</summary>
    public const double SweepsShare = 0.97;

    /// <summary>A pen travel costs this much stroke length per unit of distance (and at least <see cref="MinTravel"/>).</summary>
    public const double TravelCost = 0.35;

    public const double MinTravel = 14.0;

    /// <summary>Shared static film grain display list (4,800 fine light &amp; dark specks from fixed seed 20261029 on 600 × 400).</summary>
    public static readonly DisplayList GrainList = BuildGrainList();

    private SketchToImagePrepared(
        SketchToImageScene scene,
        List<SketchToImageStroke> strokes,
        List<SketchToImagePreparedRegion> regions,
        Point light,
        DisplayList sharpPhotoList,
        DisplayList lightList,
        bool hasOpaqueBackdrop)
    {
        Scene = scene;
        Strokes = strokes;
        Regions = regions;
        Light = light;
        SharpPhotoList = sharpPhotoList;
        LightList = lightList;
        HasOpaqueBackdrop = hasOpaqueBackdrop;
    }

    public SketchToImageScene Scene { get; }

    public IReadOnlyList<SketchToImageStroke> Strokes { get; }

    public IReadOnlyList<SketchToImagePreparedRegion> Regions { get; }

    public Point Light { get; }

    /// <summary>Pre-baked 600 × 400 display list of all finished region shapes (zero recording cost per frame).</summary>
    public DisplayList SharpPhotoList { get; }

    /// <summary>Pre-baked 600 × 400 display list of the warm wash + radial glow at <see cref="Light"/>.</summary>
    public DisplayList LightList { get; }

    /// <summary>True if the finished vector photo has an opaque full-canvas backdrop so covered layers can be culled at Photo == 1.</summary>
    public bool HasOpaqueBackdrop { get; }

    public static SketchToImagePrepared From(SketchToImageScene scene)
    {
        var strokes = new List<SketchToImageStroke>();
        foreach (string line in scene.Lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }
            var contours = SketchToImageSvgPath.ParseContours(line);
            for (int c = 0; c < contours.Count; c++)
            {
                var pts = contours[c];
                if (pts.Count > 1)
                {
                    var path = new SketchToImagePath(pts);
                    if (path.Length > 0.01)
                    {
                        strokes.Add(new SketchToImageStroke(path));
                    }
                }
            }
        }
        ScheduleStrokes(strokes);

        var regions = new List<SketchToImagePreparedRegion>();
        bool hasOpaqueBackdrop = false;
        foreach (var region in scene.Regions)
        {
            var sweep = Sweep(region.Brush, out double width);
            var sharedBrushStroke = new Stroke((float)width, StrokeCap.Round, StrokeJoin.Round);
            var shapes = new List<SketchToImagePreparedShape>();
            Color? firstFill = null;

            foreach (var shape in region.Shapes)
            {
                if (string.IsNullOrWhiteSpace(shape.Data))
                {
                    continue;
                }
                VectorPath geometry = SketchToImageSvgPath.ParseVectorPath(shape.Data);
                if (geometry.IsEmpty)
                {
                    continue;
                }
                Color? flat = shape.Fill;
                firstFill ??= flat;

                Paint? finishPaint = null;
                if (shape.Finish is { } explicitBrush)
                {
                    finishPaint = new Paint(explicitBrush);
                }
                else if (shape.FinishFactory is { } factory)
                {
                    finishPaint = new Paint(factory(geometry.Bounds));
                }
                else if (flat is { } f)
                {
                    finishPaint = new Paint(f);
                }

                if (!hasOpaqueBackdrop && finishPaint is { HasValue: true } fp)
                {
                    var b = geometry.Bounds;
                    if (b.Left <= 0.5f && b.Top <= 0.5f
                        && b.Right >= SketchToImageScene.CanvasWidth - 0.5
                        && b.Bottom >= SketchToImageScene.CanvasHeight - 0.5)
                    {
                        if (fp.TryGetValue(out Color solidC) && solidC.A >= 0.995f)
                        {
                            hasOpaqueBackdrop = true;
                        }
                        else if (fp.TryGetValue(out Brush brush))
                        {
                            if ((brush is SolidColorBrush sb && sb.Color.A >= 0.995f)
                                || (brush is GradientBrush gb && gb.AllStopsOpaque))
                            {
                                hasOpaqueBackdrop = true;
                            }
                        }
                    }
                }

                shapes.Add(new SketchToImagePreparedShape
                {
                    Geometry = geometry,
                    Flat = flat,
                    BrushStroke = flat is null ? null : sharedBrushStroke,
                    Finish = finishPaint,
                });
            }

            Color tip = region.Tip ?? firstFill ?? Color.FromRgb(128, 128, 128);
            regions.Add(new SketchToImagePreparedRegion
            {
                Shapes = shapes,
                Sweep = sweep,
                BrushWidth = width,
                Swept = region.Brush.Inflate((float)(width * 0.5)),
                Tip = tip,
            });
        }
        ScheduleRegions(regions);

        Point light = scene.Light ?? new Point((float)(SketchToImageScene.CanvasWidth * 0.72), (float)(SketchToImageScene.CanvasHeight * 0.38));
        DisplayList sharpPhotoList = BuildSharpPhotoList(regions);
        DisplayList lightList = BuildLightList(light);

        return new SketchToImagePrepared(scene, strokes, regions, light, sharpPhotoList, lightList, hasOpaqueBackdrop);
    }

    private static DisplayList BuildSharpPhotoList(List<SketchToImagePreparedRegion> regions)
    {
        if (regions.Count == 0)
        {
            return DisplayList.Empty;
        }
        using var dc = new DrawingContext(256);
        for (int r = 0; r < regions.Count; r++)
        {
            var shapes = regions[r].Shapes;
            for (int s = 0; s < shapes.Count; s++)
            {
                var shape = shapes[s];
                if (shape.Finish is { HasValue: true } finish)
                {
                    dc.FillPath(shape.Geometry, finish);
                }
            }
        }
        return dc.Finish();
    }

    private static DisplayList BuildLightList(Point light)
    {
        using var dc = new DrawingContext(64);
        Color wash = Color.FromRgba(255, 170, 90, 22);
        dc.FillRect(new Rect(0f, 0f, (float)SketchToImageScene.CanvasWidth, (float)SketchToImageScene.CanvasHeight), wash);

        GradientStop[] stops =
        [
            new GradientStop(0f, Color.FromRgba(255, 214, 150, 150)),
            new GradientStop(0.45f, Color.FromRgba(255, 190, 120, 60)),
            new GradientStop(1f, Color.FromRgba(255, 180, 110, 0)),
        ];
        var glow = new RadialGradientBrush(light, 300f, stops);
        dc.FillCircle(light, 300f, new Paint(glow));
        return dc.Finish();
    }

    private static DisplayList BuildGrainList()
    {
        var random = new Random(20261029);
        VectorPath lightSpecks = BuildSpeckPath(random, 2400);
        VectorPath darkSpecks = BuildSpeckPath(random, 2400);

        using var dc = new DrawingContext(64);
        dc.FillPath(lightSpecks, Color.FromRgba(255, 248, 236, 70));
        dc.FillPath(darkSpecks, Color.FromRgba(24, 18, 30, 56));
        return dc.Finish();
    }

    private static VectorPath BuildSpeckPath(Random random, int count)
    {
        var builder = new PathBuilder();
        for (int i = 0; i < count; i++)
        {
            float x = (float)(random.NextDouble() * SketchToImageScene.CanvasWidth);
            float y = (float)(random.NextDouble() * SketchToImageScene.CanvasHeight);
            float s = (float)(0.6 + random.NextDouble() * 0.7);
            builder.MoveTo(x, y);
            builder.LineTo(x + s, y);
            builder.LineTo(x + s, y + s);
            builder.LineTo(x, y + s);
            builder.Close();
        }
        return builder.ToPath();
    }

    /// <summary>Gives each stroke a slot by its length and each gap a slot by the distance the pen travels.</summary>
    private static void ScheduleStrokes(List<SketchToImageStroke> strokes)
    {
        double cursor = 0.0;
        Point previous = strokes.Count > 0 ? strokes[0].Path.Start : default;
        for (int i = 0; i < strokes.Count; i++)
        {
            var stroke = strokes[i];
            double travel = cursor == 0.0 ? 0.0 : Math.Max(MinTravel, TravelCost * Distance(previous, stroke.Path.Start));
            stroke.From = previous;
            stroke.TravelStart = cursor;
            cursor += travel;
            stroke.Start = cursor;
            cursor += stroke.Path.Length;
            stroke.End = cursor;
            previous = stroke.Path.End;
        }
        double k = cursor > 0.0 ? StrokesShare / cursor : 0.0;
        for (int i = 0; i < strokes.Count; i++)
        {
            var stroke = strokes[i];
            stroke.TravelStart *= k;
            stroke.Start *= k;
            stroke.End *= k;
        }
    }

    private static void ScheduleRegions(List<SketchToImagePreparedRegion> regions)
    {
        double cursor = 0.0;
        Point previous = regions.Count > 0 ? regions[0].Sweep.Start : default;
        for (int i = 0; i < regions.Count; i++)
        {
            var region = regions[i];
            double travel = cursor == 0.0 ? 0.0 : Math.Max(MinTravel, TravelCost * Distance(previous, region.Sweep.Start));
            region.From = previous;
            region.TravelStart = cursor;
            cursor += travel;
            region.Start = cursor;
            cursor += region.Sweep.Length;
            region.End = cursor;
            previous = region.Sweep.End;
        }
        double k = cursor > 0.0 ? SweepsShare / cursor : 0.0;
        for (int i = 0; i < regions.Count; i++)
        {
            var region = regions[i];
            region.TravelStart *= k;
            region.Start *= k;
            region.End *= k;
        }
    }

    /// <summary>
    /// The path the round brush sweeps through a rectangle: horizontal passes back and forth, one per band, the brush a
    /// little wider than a band so the passes overlap. The passes run a few units past the sides so the caps cover the corners.
    /// </summary>
    internal static SketchToImagePath Sweep(Rect rect, out double width)
    {
        int rows = Math.Max(2, (int)Math.Ceiling((double)rect.Height / 44.0));
        double band = (double)rect.Height / rows;
        width = band * 1.4;
        var points = new List<Point>(rows * 2);
        for (int row = 0; row < rows; row++)
        {
            float y = (float)(rect.Top + band * (row + 0.5));
            var left = new Point(rect.Left + 2f, y);
            var right = new Point(rect.Right - 2f, y);
            points.Add(row % 2 == 0 ? left : right);
            points.Add(row % 2 == 0 ? right : left);
        }
        return new SketchToImagePath(points);
    }

    private static double Distance(Point a, Point b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}

/// <summary>
/// Full AOT-safe SVG 2 path data parser (<c>M L H V C S Q T A Z</c>, absolute &amp; relative, implicit repeats, arc flags)
/// producing exact <see cref="VectorPath"/> geometries and adaptively flattened contours for arc-length progressive stroke drawing.
/// </summary>
internal static class SketchToImageSvgPath
{
    public static VectorPath ParseVectorPath(string d)
    {
        var builder = new PathBuilder();
        ParseCore(d.AsSpan(), builder, contours: null);
        return builder.ToPath();
    }

    public static List<List<Point>> ParseContours(string d)
    {
        var contours = new List<List<Point>>();
        ParseCore(d.AsSpan(), builder: null, contours);
        return contours;
    }

    private static void ParseCore(ReadOnlySpan<char> d, PathBuilder? builder, List<List<Point>>? contours)
    {
        int pos = 0;
        SkipWsp(d, ref pos);
        if (pos >= d.Length) return;

        double cx = 0, cy = 0;
        double sx = 0, sy = 0;
        double lcx = 0, lcy = 0;
        char prev = '\0';
        char cmd = '\0';
        Span<double> a = stackalloc double[7];
        List<Point>? currentContour = null;

        while (true)
        {
            SkipWsp(d, ref pos);
            if (pos >= d.Length) break;

            char c = d[pos];
            if (IsCommand(c))
            {
                cmd = c;
                pos++;
            }
            else if (IsNumberStart(c) && cmd != '\0' && cmd is not ('Z' or 'z'))
            {
                if (cmd == 'M') cmd = 'L';
                else if (cmd == 'm') cmd = 'l';
            }
            else
            {
                break;
            }

            char upper = char.ToUpperInvariant(cmd);
            bool rel = cmd != upper;

            if (upper == 'Z')
            {
                builder?.Close();
                if (currentContour is { Count: > 0 })
                {
                    var closePt = new Point((float)sx, (float)sy);
                    var last = currentContour[^1];
                    if (MathF.Abs(last.X - closePt.X) > 1e-4f || MathF.Abs(last.Y - closePt.Y) > 1e-4f)
                    {
                        currentContour.Add(closePt);
                    }
                }
                cx = sx;
                cy = sy;
                prev = 'Z';
                continue;
            }

            int argc = upper switch
            {
                'M' or 'L' or 'T' => 2,
                'H' or 'V' => 1,
                'C' => 6,
                'S' or 'Q' => 4,
                'A' => 7,
                _ => 0,
            };

            bool firstSet = true;
            while (true)
            {
                if (!firstSet)
                {
                    int save = pos;
                    SkipCommaWsp(d, ref pos);
                    if (pos >= d.Length || !IsNumberStart(d[pos]))
                    {
                        pos = save;
                        break;
                    }
                    if (cmd == 'M') cmd = 'L';
                    else if (cmd == 'm') cmd = 'l';
                    upper = char.ToUpperInvariant(cmd);
                }
                else
                {
                    SkipWsp(d, ref pos);
                }

                bool ok = true;
                for (int i = 0; i < argc; i++)
                {
                    if (i > 0) SkipCommaWsp(d, ref pos);
                    if (upper == 'A' && i is 3 or 4)
                    {
                        if (pos >= d.Length || d[pos] is not ('0' or '1')) { ok = false; break; }
                        a[i] = d[pos] - '0';
                        pos++;
                        continue;
                    }
                    if (!TryScanDouble(d, ref pos, out double v))
                    {
                        ok = false;
                        break;
                    }
                    a[i] = v;
                }
                if (!ok) return;

                double ox = rel ? cx : 0.0;
                double oy = rel ? cy : 0.0;

                switch (upper)
                {
                    case 'M':
                        cx = sx = a[0] + ox;
                        cy = sy = a[1] + oy;
                        builder?.MoveTo((float)cx, (float)cy);
                        if (contours is not null)
                        {
                            currentContour = new List<Point>(16) { new Point((float)cx, (float)cy) };
                            contours.Add(currentContour);
                        }
                        break;
                    case 'L':
                        cx = a[0] + ox;
                        cy = a[1] + oy;
                        builder?.LineTo((float)cx, (float)cy);
                        currentContour?.Add(new Point((float)cx, (float)cy));
                        break;
                    case 'H':
                        cx = a[0] + ox;
                        builder?.LineTo((float)cx, (float)cy);
                        currentContour?.Add(new Point((float)cx, (float)cy));
                        break;
                    case 'V':
                        cy = a[0] + (rel ? cy : 0.0);
                        builder?.LineTo((float)cx, (float)cy);
                        currentContour?.Add(new Point((float)cx, (float)cy));
                        break;
                    case 'C':
                    {
                        double x1 = a[0] + ox, y1 = a[1] + oy;
                        lcx = a[2] + ox; lcy = a[3] + oy;
                        double x2 = a[4] + ox, y2 = a[5] + oy;
                        builder?.CubicTo(new Point((float)x1, (float)y1), new Point((float)lcx, (float)lcy), new Point((float)x2, (float)y2));
                        if (currentContour is not null) FlattenCubic(currentContour, cx, cy, x1, y1, lcx, lcy, x2, y2);
                        cx = x2; cy = y2;
                        break;
                    }
                    case 'S':
                    {
                        double x1 = prev is 'C' or 'S' ? 2.0 * cx - lcx : cx;
                        double y1 = prev is 'C' or 'S' ? 2.0 * cy - lcy : cy;
                        lcx = a[0] + ox; lcy = a[1] + oy;
                        double x2 = a[2] + ox, y2 = a[3] + oy;
                        builder?.CubicTo(new Point((float)x1, (float)y1), new Point((float)lcx, (float)lcy), new Point((float)x2, (float)y2));
                        if (currentContour is not null) FlattenCubic(currentContour, cx, cy, x1, y1, lcx, lcy, x2, y2);
                        cx = x2; cy = y2;
                        break;
                    }
                    case 'Q':
                    {
                        lcx = a[0] + ox; lcy = a[1] + oy;
                        double x2 = a[2] + ox, y2 = a[3] + oy;
                        builder?.QuadTo(new Point((float)lcx, (float)lcy), new Point((float)x2, (float)y2));
                        if (currentContour is not null) FlattenQuad(currentContour, cx, cy, lcx, lcy, x2, y2);
                        cx = x2; cy = y2;
                        break;
                    }
                    case 'T':
                    {
                        double qx = prev is 'Q' or 'T' ? 2.0 * cx - lcx : cx;
                        double qy = prev is 'Q' or 'T' ? 2.0 * cy - lcy : cy;
                        lcx = qx; lcy = qy;
                        double x2 = a[0] + ox, y2 = a[1] + oy;
                        builder?.QuadTo(new Point((float)qx, (float)qy), new Point((float)x2, (float)y2));
                        if (currentContour is not null) FlattenQuad(currentContour, cx, cy, qx, qy, x2, y2);
                        cx = x2; cy = y2;
                        break;
                    }
                    case 'A':
                    {
                        double ex = a[5] + ox, ey = a[6] + oy;
                        EmitArc(builder, currentContour, cx, cy, a[0], a[1], a[2], a[3] != 0.0, a[4] != 0.0, ex, ey);
                        cx = ex; cy = ey;
                        break;
                    }
                }

                prev = upper;
                firstSet = false;
            }
        }
    }

    private static void FlattenQuad(List<Point> dst, double x0, double y0, double x1, double y1, double x2, double y2)
    {
        double chord = Math.Sqrt((x2 - x0) * (x2 - x0) + (y2 - y0) * (y2 - y0));
        double hull = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0))
            + Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1));
        int steps = Math.Clamp((int)Math.Ceiling(Math.Max(hull, chord) / 4.0), 4, 32);
        for (int i = 1; i <= steps; i++)
        {
            double t = (double)i / steps;
            double mt = 1.0 - t;
            double x = mt * mt * x0 + 2.0 * mt * t * x1 + t * t * x2;
            double y = mt * mt * y0 + 2.0 * mt * t * y1 + t * t * y2;
            dst.Add(new Point((float)x, (float)y));
        }
    }

    private static void FlattenCubic(List<Point> dst, double x0, double y0, double x1, double y1, double x2, double y2, double x3, double y3)
    {
        double hull = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0))
            + Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1))
            + Math.Sqrt((x3 - x2) * (x3 - x2) + (y3 - y2) * (y3 - y2));
        int steps = Math.Clamp((int)Math.Ceiling(hull / 4.0), 6, 40);
        for (int i = 1; i <= steps; i++)
        {
            double t = (double)i / steps;
            double mt = 1.0 - t;
            double mt2 = mt * mt;
            double t2 = t * t;
            double x = mt2 * mt * x0 + 3.0 * mt2 * t * x1 + 3.0 * mt * t2 * x2 + t2 * t * x3;
            double y = mt2 * mt * y0 + 3.0 * mt2 * t * y1 + 3.0 * mt * t2 * y2 + t2 * t * y3;
            dst.Add(new Point((float)x, (float)y));
        }
    }

    /// <summary>Endpoint-to-center elliptical arc conversion (SVG 2 Appendix B.2.4/B.2.5) emitting exact cubic segments + flattened samples.</summary>
    private static void EmitArc(
        PathBuilder? builder,
        List<Point>? contour,
        double x1, double y1,
        double rx, double ry,
        double angleDeg,
        bool largeArc, bool sweep,
        double x2, double y2)
    {
        if (Math.Abs(x1 - x2) < 1e-7 && Math.Abs(y1 - y2) < 1e-7) return;
        rx = Math.Abs(rx);
        ry = Math.Abs(ry);
        if (rx < 1e-7 || ry < 1e-7)
        {
            builder?.LineTo((float)x2, (float)y2);
            contour?.Add(new Point((float)x2, (float)y2));
            return;
        }

        double phi = (angleDeg % 360.0) * Math.PI / 180.0;
        double cosPhi = Math.Cos(phi), sinPhi = Math.Sin(phi);
        double dx2 = (x1 - x2) * 0.5, dy2 = (y1 - y2) * 0.5;
        double x1p = cosPhi * dx2 + sinPhi * dy2;
        double y1p = -sinPhi * dx2 + cosPhi * dy2;

        double lambda = (x1p * x1p) / (rx * rx) + (y1p * y1p) / (ry * ry);
        if (lambda > 1.0)
        {
            double sl = Math.Sqrt(lambda);
            rx *= sl;
            ry *= sl;
        }

        double rx2 = rx * rx, ry2 = ry * ry;
        double num = rx2 * ry2 - rx2 * y1p * y1p - ry2 * x1p * x1p;
        double den = rx2 * y1p * y1p + ry2 * x1p * x1p;
        double coef = den > 0.0 ? Math.Sqrt(Math.Max(0.0, num / den)) : 0.0;
        if (largeArc == sweep) coef = -coef;
        double cxp = coef * (rx * y1p / ry);
        double cyp = coef * -(ry * x1p / rx);
        double cx = cosPhi * cxp - sinPhi * cyp + (x1 + x2) * 0.5;
        double cy = sinPhi * cxp + cosPhi * cyp + (y1 + y2) * 0.5;

        double ux = (x1p - cxp) / rx, uy = (y1p - cyp) / ry;
        double vx = (-x1p - cxp) / rx, vy = (-y1p - cyp) / ry;
        double theta1 = Math.Atan2(uy, ux);
        double dtheta = Math.Atan2(ux * vy - uy * vx, ux * vx + uy * vy);
        if (!sweep && dtheta > 0.0) dtheta -= 2.0 * Math.PI;
        else if (sweep && dtheta < 0.0) dtheta += 2.0 * Math.PI;

        if (!double.IsFinite(cx) || !double.IsFinite(cy) || !double.IsFinite(dtheta))
        {
            builder?.LineTo((float)x2, (float)y2);
            contour?.Add(new Point((float)x2, (float)y2));
            return;
        }

        int segments = Math.Max(1, (int)Math.Ceiling(Math.Abs(dtheta) / (Math.PI * 0.5) - 1e-7));
        double step = dtheta / segments;
        double t = 4.0 / 3.0 * Math.Tan(step * 0.25);
        double a0 = theta1;
        double cos0 = Math.Cos(a0), sin0 = Math.Sin(a0);
        double px = x1, py = y1;

        for (int i = 0; i < segments; i++)
        {
            double a1 = a0 + step;
            double cos1 = Math.Cos(a1), sin1 = Math.Sin(a1);
            Point c1 = Map(cos0 - t * sin0, sin0 + t * cos0);
            Point c2 = Map(cos1 + t * sin1, sin1 - t * cos1);
            Point end = i == segments - 1 ? new Point((float)x2, (float)y2) : Map(cos1, sin1);
            builder?.CubicTo(c1, c2, end);
            if (contour is not null)
            {
                FlattenCubic(contour, px, py, c1.X, c1.Y, c2.X, c2.Y, end.X, end.Y);
            }
            px = end.X;
            py = end.Y;
            a0 = a1;
            cos0 = cos1;
            sin0 = sin1;
        }

        Point Map(double mx, double my)
        {
            double ex = mx * rx, ey = my * ry;
            return new Point((float)(cosPhi * ex - sinPhi * ey + cx), (float)(sinPhi * ex + cosPhi * ey + cy));
        }
    }

    private static bool IsCommand(char c) => c is 'M' or 'm' or 'L' or 'l' or 'H' or 'h' or 'V' or 'v'
        or 'C' or 'c' or 'S' or 's' or 'Q' or 'q' or 'T' or 't' or 'A' or 'a' or 'Z' or 'z';

    private static bool IsNumberStart(char c) => (c >= '0' && c <= '9') || c is '+' or '-' or '.';

    private static void SkipWsp(ReadOnlySpan<char> s, ref int pos)
    {
        while (pos < s.Length && s[pos] is ' ' or '\t' or '\r' or '\n') pos++;
    }

    private static void SkipCommaWsp(ReadOnlySpan<char> s, ref int pos)
    {
        SkipWsp(s, ref pos);
        if (pos < s.Length && s[pos] == ',')
        {
            pos++;
            SkipWsp(s, ref pos);
        }
    }

    private static bool TryScanDouble(ReadOnlySpan<char> s, ref int pos, out double value)
    {
        SkipWsp(s, ref pos);
        int start = pos;
        if (pos < s.Length && s[pos] is '+' or '-') pos++;

        bool hasDigits = false;
        while (pos < s.Length && s[pos] >= '0' && s[pos] <= '9') { pos++; hasDigits = true; }
        if (pos < s.Length && s[pos] == '.')
        {
            pos++;
            while (pos < s.Length && s[pos] >= '0' && s[pos] <= '9') { pos++; hasDigits = true; }
        }
        if (!hasDigits)
        {
            pos = start;
            value = 0.0;
            return false;
        }
        if (pos < s.Length && s[pos] is 'e' or 'E')
        {
            int expSave = pos;
            pos++;
            if (pos < s.Length && s[pos] is '+' or '-') pos++;
            bool expDigits = false;
            while (pos < s.Length && s[pos] >= '0' && s[pos] <= '9') { pos++; expDigits = true; }
            if (!expDigits) pos = expSave;
        }
        return double.TryParse(s[start..pos], NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
    }
}
