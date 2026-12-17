using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Gestures;

namespace AwA.Arc.Blocks;

public enum LayoutMorphMode
{
    Grid,
    Masonry,
    List,
    Stack,
    Carousel,
    Helix,
}

internal enum LayoutMorphCaption
{
    None = -1,
    Compact = 0,
    Row = 1,
    Detail = 2,
    Sheet = 3,
}

internal struct LayoutMorphPose
{
    public double X, Y, Z;
    public double RotY, RotX, RotZ;
    public double Width, Height, Radius;
    public double MediaX, MediaY, MediaWidth, MediaHeight, MediaRadius;
    public double Opacity;
    public double PullY, PullZ;
    public LayoutMorphCaption Caption;
    public bool UsesCamera;

    public readonly ShowpiecePoint Center => new(X, Y);

    public static LayoutMorphPose Lerp(in LayoutMorphPose a, in LayoutMorphPose b, double t)
    {
        var p = b;
        p.X = a.X + (b.X - a.X) * t;
        p.Y = a.Y + (b.Y - a.Y) * t;
        p.Z = a.Z + (b.Z - a.Z) * t;
        p.RotY = a.RotY + ShowpieceProjection.WrapAngle(b.RotY - a.RotY) * t;
        p.RotX = a.RotX + (b.RotX - a.RotX) * t;
        p.RotZ = a.RotZ + (b.RotZ - a.RotZ) * t;
        p.Width = a.Width + (b.Width - a.Width) * t;
        p.Height = a.Height + (b.Height - a.Height) * t;
        p.Radius = a.Radius + (b.Radius - a.Radius) * t;
        p.MediaX = a.MediaX + (b.MediaX - a.MediaX) * t;
        p.MediaY = a.MediaY + (b.MediaY - a.MediaY) * t;
        p.MediaWidth = a.MediaWidth + (b.MediaWidth - a.MediaWidth) * t;
        p.MediaHeight = a.MediaHeight + (b.MediaHeight - a.MediaHeight) * t;
        p.MediaRadius = a.MediaRadius + (b.MediaRadius - a.MediaRadius) * t;
        p.Opacity = a.Opacity + (b.Opacity - a.Opacity) * t;
        return p;
    }
}

internal struct LayoutMorphCamera
{
    public double Radius, Tilt, TranslateY, FocusY;
    public static LayoutMorphCamera Identity => default;

    public readonly ShowpieceTransform3D Transform =>
        ShowpieceTransform3D.Translation(0, FocusY, Radius)
            .Then(ShowpieceTransform3D.RotationX(Tilt))
            .Then(ShowpieceTransform3D.Translation(0, TranslateY, -Radius));

    public static LayoutMorphCamera Lerp(in LayoutMorphCamera a, in LayoutMorphCamera b, double t) => new()
    {
        Radius = a.Radius + (b.Radius - a.Radius) * t,
        Tilt = a.Tilt + (b.Tilt - a.Tilt) * t,
        TranslateY = a.TranslateY + (b.TranslateY - a.TranslateY) * t,
        FocusY = a.FocusY + (b.FocusY - a.FocusY) * t,
    };
}

internal readonly struct LayoutMorphMetrics
{
    public LayoutMorphMetrics(double width, double height)
    {
        Width = Math.Max(1, width);
        Height = Math.Max(1, height);
        IsNarrow = Width < LayoutMorphEngine.NarrowWidth;
        IsDense = Width < LayoutMorphEngine.DenseWidth;
        Pad = IsDense ? 14 : 24;
        Gap = IsDense ? 8 : 14;
        Perspective = LayoutMorphEngine.PerspectiveFor(Width);
    }

    public double Width { get; }
    public double Height { get; }
    public bool IsNarrow { get; }
    public bool IsDense { get; }
    public double Pad { get; }
    public double Gap { get; }
    public double Perspective { get; }
    public double InnerWidth => Width - 2 * Pad;
    public double InnerHeight => Height - 2 * Pad;
}

internal readonly record struct LayoutMorphGridShape(int Columns, int Rows, double CardWidth, double CardHeight, bool IsCaptioned);
internal readonly record struct LayoutMorphSheetLayout(double Left, double Top, double Right, double Bottom, bool IsStacked);

internal static class LayoutMorphEngine
{
    public const double NarrowWidth = 720;
    public const double DenseWidth = 520;
    public const double DefaultStaggerSeconds = 0.330;
    public const double CaptionedGridMinCell = 112;
    public const double CaptionHeight = 40;
    public const double MasonryMinColumn = 106;
    public const double ListRowHeight = 56;
    public const double ListRowGap = 8;
    public const double CarouselFadeStart = 0.80;
    public const double CarouselFadeEnd = 1.15;
    public const int HelixCardsPerTurn = 10;
    public const double HelixTilt = -0.24;
    public const double HelixBackOpacity = 0.72;
    public const double OpenDimOpacity = 0.12;
    public const double OpenRecede = 360;
    public const double FlightLiftPerPixel = 0.1;
    public const double FlightTiltPerPixel = 6.2e-5;
    public const double FlightShapeScale = Math.E / 10.0;
    public const double SnapHorizon = 0.245;

    public static double PerspectiveFor(double width) => Math.Clamp(1.15 * width, 900, 1500);

    public static int DefaultFront(LayoutMorphMode mode, int count)
    {
        if (count <= 0) return 0;
        return mode == LayoutMorphMode.Helix ? (count - 1) / 2 : Math.Min(2, count - 1);
    }

    public static void Arrange(
        LayoutMorphMode mode, in LayoutMorphMetrics m, ReadOnlySpan<double> aspects, double front,
        Span<LayoutMorphPose> poses, out LayoutMorphCamera camera, out double scrollRange)
    {
        camera = LayoutMorphCamera.Identity;
        scrollRange = 0;
        if (poses.Length == 0) return;

        switch (mode)
        {
            case LayoutMorphMode.Masonry: ArrangeMasonry(m, aspects, poses); break;
            case LayoutMorphMode.List: scrollRange = ArrangeList(m, poses); break;
            case LayoutMorphMode.Stack: ArrangeStack(m, poses); break;
            case LayoutMorphMode.Carousel: ArrangeCarousel(m, front, poses); break;
            case LayoutMorphMode.Helix: camera = ArrangeHelix(m, front, poses); break;
            default: ArrangeGrid(m, poses); break;
        }
    }

    private static LayoutMorphPose Card(double cx, double cy, double w, double h, double radius) => new()
    {
        X = cx, Y = cy, Width = w, Height = h, Radius = radius,
        Opacity = 1, UsesCamera = true, Caption = LayoutMorphCaption.None,
        MediaX = 1, MediaY = 1, MediaWidth = Math.Max(0, w - 2), MediaHeight = Math.Max(0, h - 2),
        MediaRadius = Math.Max(0, radius - 1),
    };

    public static LayoutMorphGridShape GridShape(in LayoutMorphMetrics m, int count)
    {
        count = Math.Max(1, count);
        double p = m.Pad, g = m.Gap;
        int rows8 = (count + 7) / 8;
        double cell8 = Math.Min(Math.Floor((m.Width - 2 * p - 7 * g) / 8),
            Math.Floor((m.Height - 2 * p - (rows8 - 1) * g) / rows8) - CaptionHeight);
        if (cell8 >= CaptionedGridMinCell)
            return new LayoutMorphGridShape(8, rows8, cell8, cell8 + CaptionHeight, true);

        int bestCols = 6, bestRows = 1;
        double best = double.NegativeInfinity;
        for (int cols = 6; cols >= 3; cols--)
        {
            int rows = (count + cols - 1) / cols;
            double cell = Math.Min(Math.Floor((m.Width - 2 * p - (cols - 1) * g) / cols),
                Math.Floor((m.Height - 2 * p - (rows - 1) * g) / rows));
            if (cell > best) { best = cell; bestCols = cols; bestRows = rows; }
        }
        best = Math.Max(16, best);
        return new LayoutMorphGridShape(bestCols, bestRows, best, best, false);
    }

    private static void ArrangeGrid(in LayoutMorphMetrics m, Span<LayoutMorphPose> poses)
    {
        int n = poses.Length;
        var shape = GridShape(m, n);
        double g = m.Gap;
        int cols = Math.Min(shape.Columns, n);
        int rows = (n + shape.Columns - 1) / shape.Columns;
        double w = shape.CardWidth, h = shape.CardHeight;
        double left = -(cols * w + (cols - 1) * g) / 2;
        double top = -(rows * h + (rows - 1) * g) / 2;
        double radius = shape.IsCaptioned ? 16 : m.IsDense ? 10 : 12;
        for (int i = 0; i < n; i++)
        {
            int col = i % shape.Columns;
            int row = i / shape.Columns;
            var pose = Card(left + col * (w + g) + w / 2, top + row * (h + g) + h / 2, w, h, radius);
            if (shape.IsCaptioned)
            {
                pose.MediaX = 6; pose.MediaY = 6;
                pose.MediaWidth = w - 12; pose.MediaHeight = w - 12;
                pose.MediaRadius = 11;
                pose.Caption = LayoutMorphCaption.Compact;
            }
            poses[i] = pose;
        }
    }

    private static int MasonryColumns(in LayoutMorphMetrics m)
    {
        if (m.IsDense) return 4;
        if ((m.InnerWidth - 7 * m.Gap) / 8 >= MasonryMinColumn) return 8;
        return (m.InnerWidth - 5 * m.Gap) / 6 >= MasonryMinColumn ? 6 : 5;
    }

    private static void ArrangeMasonry(in LayoutMorphMetrics m, ReadOnlySpan<double> aspects, Span<LayoutMorphPose> poses)
    {
        int n = poses.Length;
        int cols = MasonryColumns(m);
        double g = m.Gap;
        double cw = (m.InnerWidth - (cols - 1) * g) / cols;
        Span<double> heights = stackalloc double[cols];
        Span<int> colOf = n <= 256 ? stackalloc int[n] : new int[n];
        Span<double> offOf = n <= 256 ? stackalloc double[n] : new double[n];
        for (int i = 0; i < n; i++)
        {
            int j = 0;
            for (int k = 1; k < cols; k++) if (heights[k] < heights[j] - 1e-9) j = k;
            colOf[i] = j;
            offOf[i] = heights[j];
            heights[j] += cw * Aspect(aspects, i) + g;
        }
        double tallest = 0;
        for (int k = 0; k < cols; k++) tallest = Math.Max(tallest, heights[k] - g);
        double s = tallest > m.InnerHeight && tallest > 0 && m.InnerHeight > 0 ? m.InnerHeight / tallest : 1;
        double top = -tallest * s / 2;
        double left = -m.Width / 2 + m.Pad;
        double radius = m.IsDense ? 10 : 12;
        for (int i = 0; i < n; i++)
        {
            double h = cw * Aspect(aspects, i) * s;
            poses[i] = Card(left + colOf[i] * (cw + g) + cw / 2, top + offOf[i] * s + h / 2, cw, h, radius);
        }
    }

    private static double Aspect(ReadOnlySpan<double> aspects, int i)
    {
        double a = i < aspects.Length ? aspects[i] : 1;
        return double.IsFinite(a) && a > 0 ? Math.Clamp(a, 0.25, 4) : 1;
    }

    private static double ArrangeList(in LayoutMorphMetrics m, Span<LayoutMorphPose> poses)
    {
        int n = poses.Length;
        int cols = Math.Clamp((int)Math.Floor((m.Width - 34) / 304), 1, 3);
        int rows = (n + cols - 1) / cols;
        double g = m.Gap;
        double w = (m.InnerWidth - (cols - 1) * g) / cols;
        double content = rows * ListRowHeight + (rows - 1) * ListRowGap;
        bool fits = content <= m.InnerHeight + 0.01;
        double top = fits ? -content / 2 : -m.Height / 2 + m.Pad;
        double left = -m.Width / 2 + m.Pad;
        for (int i = 0; i < n; i++)
        {
            int col = i / rows;
            int row = i % rows;
            var pose = Card(left + col * (w + g) + w / 2, top + row * (ListRowHeight + ListRowGap) + ListRowHeight / 2, w, ListRowHeight, 14);
            pose.MediaX = 6; pose.MediaY = 6;
            pose.MediaWidth = 44; pose.MediaHeight = 44;
            pose.MediaRadius = 9;
            pose.Caption = LayoutMorphCaption.Row;
            poses[i] = pose;
        }
        return fits ? 0 : content - m.InnerHeight;
    }

    public static ShowpieceSize StackCardSize(in LayoutMorphMetrics m)
    {
        double w = Math.Round(Math.Clamp(0.19 * m.Width, 96, 200));
        return new ShowpieceSize(w, Math.Round(1.36 * w));
    }

    private static double StackHalfAngle(in LayoutMorphMetrics m)
    {
        var size = StackCardSize(m);
        double radius = 2.3 * size.Height;
        double k = m.Pad + (m.IsDense ? 0.8 : 0.5) * size.Width;
        double room = (m.Width / 2 - k) / radius;
        if (room >= Math.Sin(0.65)) return 0.65;
        return Math.Max(0.05, Math.Asin(Math.Clamp(room, 0, 1)));
    }

    private static void ArrangeStack(in LayoutMorphMetrics m, Span<LayoutMorphPose> poses)
    {
        int n = poses.Length;
        var size = StackCardSize(m);
        double w = size.Width, h = size.Height;
        double radius = 2.3 * h;
        double half = StackHalfAngle(m);
        double top = double.PositiveInfinity, bottom = double.NegativeInfinity;
        for (int i = 0; i < n; i++)
        {
            double theta = n == 1 ? 0 : -half + 2 * half * i / (n - 1);
            double cy = -radius * Math.Cos(theta);
            top = Math.Min(top, cy - h / 2);
            bottom = Math.Max(bottom, cy + h / 2 * Math.Cos(theta) + w / 2 * Math.Abs(Math.Sin(theta)));
        }
        double c = -(top + bottom) / 2;
        for (int i = 0; i < n; i++)
        {
            double theta = n == 1 ? 0 : -half + 2 * half * i / (n - 1);
            var pose = Card(radius * Math.Sin(theta), c - radius * Math.Cos(theta), w, h, 14);
            pose.RotZ = theta;
            pose.Z = 0.8 * i;
            pose.PullY = 60;
            pose.PullZ = 36;
            poses[i] = pose;
        }
    }

    public static ShowpieceSize CarouselCardSize(in LayoutMorphMetrics m)
    {
        double w = Math.Round(Math.Clamp(0.3 * m.Width, 210, 320));
        return new ShowpieceSize(w, w + 76);
    }

    public static double CarouselRadius(in LayoutMorphMetrics m) => Math.Max(720, 1.1 * m.Width);
    public static double CarouselStep(in LayoutMorphMetrics m) => (CarouselCardSize(m).Width + 1.6 * m.Gap) / CarouselRadius(m);

    public static double CarouselOpacity(double angle)
    {
        double x = Math.Clamp((CarouselFadeEnd - Math.Abs(angle)) / (CarouselFadeEnd - CarouselFadeStart), 0, 1);
        return x * x * (3 - 2 * x);
    }

    private static void ArrangeCarousel(in LayoutMorphMetrics m, double front, Span<LayoutMorphPose> poses)
    {
        int n = poses.Length;
        var size = CarouselCardSize(m);
        double w = size.Width, h = size.Height;
        double radius = CarouselRadius(m);
        double step = (w + 1.6 * m.Gap) / radius;
        for (int i = 0; i < n; i++)
        {
            double phi = (i - front) * step;
            var pose = Card(radius * Math.Sin(phi), 0, w, h, 22);
            pose.Z = radius * (Math.Cos(phi) - 1);
            pose.RotY = phi;
            pose.MediaX = 8; pose.MediaY = 8;
            pose.MediaWidth = w - 16; pose.MediaHeight = w - 16;
            pose.MediaRadius = 15;
            pose.Caption = LayoutMorphCaption.Detail;
            pose.Opacity = CarouselOpacity(phi);
            poses[i] = pose;
        }
    }

    public static ShowpieceSize HelixCardSize(in LayoutMorphMetrics m)
    {
        double w = Math.Round(Math.Clamp(0.15 * m.Width, 66, 160));
        return new ShowpieceSize(w, Math.Round(1.3 * w));
    }

    public static double HelixRadius(in LayoutMorphMetrics m) => (HelixCardSize(m).Width + m.Gap) / (2 * Math.Sin(Math.PI / HelixCardsPerTurn));
    public static double HelixStep(in LayoutMorphMetrics m) => 0.15 * (HelixCardSize(m).Height + m.Gap);
    public static double HelixAngleStep => 2 * Math.PI / HelixCardsPerTurn;
    public static bool IsHelixBack(double angle) => Math.Abs(ShowpieceProjection.WrapAngle(angle)) > Math.PI / 2 + 1e-9;

    private static LayoutMorphCamera ArrangeHelix(in LayoutMorphMetrics m, double front, Span<LayoutMorphPose> poses)
    {
        int n = poses.Length;
        var size = HelixCardSize(m);
        double w = size.Width, h = size.Height;
        double radius = HelixRadius(m);
        double step = HelixStep(m);
        double mid = (n - 1) / 2.0;
        double cardRadius = m.IsDense ? 9 : 12;
        for (int i = 0; i < n; i++)
        {
            double theta = (i - front) * HelixAngleStep;
            var pose = Card(radius * Math.Sin(theta), (i - mid) * step, w, h, cardRadius);
            pose.Z = radius * (Math.Cos(theta) - 1);
            pose.RotY = theta;
            pose.PullZ = 28;
            pose.Opacity = IsHelixBack(theta) ? HelixBackOpacity : 1;
            poses[i] = pose;
        }
        return new LayoutMorphCamera
        {
            Radius = radius,
            Tilt = HelixTilt,
            TranslateY = radius * Math.Sin(HelixTilt),
            FocusY = -(front - mid) * step,
        };
    }

    public static double ArcPerCard(LayoutMorphMode mode, in LayoutMorphMetrics m) => mode switch
    {
        LayoutMorphMode.Carousel => CarouselRadius(m) * CarouselStep(m),
        LayoutMorphMode.Helix => HelixRadius(m) * HelixAngleStep,
        _ => 0,
    };

    public static double SnapFront(double front, double velocityPx, double arcPerCard) =>
        arcPerCard > 0 ? Math.Round(front - velocityPx * SnapHorizon / arcPerCard) : Math.Round(front);

    public static double StretchFront(double raw, int count, double arcPerCard, double dimension)
    {
        if (count <= 0 || !(arcPerCard > 0)) return raw;
        return RubberBand.Clamp(raw * arcPerCard, 0, (count - 1) * arcPerCard, dimension) / arcPerCard;
    }

    public static LayoutMorphPose OpenPose(in LayoutMorphMetrics m, bool hero, out LayoutMorphSheetLayout sheet)
    {
        LayoutMorphPose pose;
        if (m.IsNarrow)
        {
            double w = Math.Max(120, m.Width - 24);
            double h = Math.Max(160, m.Height - 24);
            pose = Card(0, 0, w, h, 24);
            pose.MediaX = 8; pose.MediaY = 8;
            pose.MediaWidth = w - 16; pose.MediaHeight = Math.Round(0.45 * h);
            pose.MediaRadius = 18;
            sheet = new LayoutMorphSheetLayout(20, 8 + pose.MediaHeight + 14, 20, 20, true);
        }
        else if (hero)
        {
            double w = Math.Max(480, m.Width - 100);
            double h = Math.Max(320, m.Height - 40);
            pose = Card(0, 0, w, h, 28);
            pose.MediaX = 8; pose.MediaY = 8;
            pose.MediaWidth = Math.Max(w * 0.44, w - 340);
            pose.MediaHeight = h - 16;
            pose.MediaRadius = 20;
            sheet = new LayoutMorphSheetLayout(8 + pose.MediaWidth + 24, 28, 28, 28, false);
        }
        else
        {
            double w = Math.Min(640, m.Width - 40);
            double h = Math.Min(380, m.Height - 40);
            pose = Card(0, 0, w, h, 28);
            pose.MediaX = 20; pose.MediaY = 20;
            pose.MediaWidth = 200; pose.MediaHeight = Math.Min(240, h - 40);
            pose.MediaRadius = 16;
            sheet = new LayoutMorphSheetLayout(242, 24, 28, 28, false);
        }
        pose.Caption = LayoutMorphCaption.Sheet;
        pose.UsesCamera = false;
        return pose;
    }

    public static void StaggerDelays(ReadOnlySpan<ShowpiecePoint> starts, ShowpiecePoint origin, double total, Span<double> delays)
    {
        double max = 0;
        for (int i = 0; i < starts.Length; i++)
        {
            double d = (starts[i] - origin).Length;
            delays[i] = d;
            if (d > max) max = d;
        }
        for (int i = 0; i < starts.Length; i++)
            delays[i] = max > 1e-9 && total > 0 ? total * delays[i] / max : 0;
    }

    public static double FlightLift(double travel, double velocity) => FlightLiftPerPixel * travel * FlightShapeScale * Math.Max(0, velocity);
    public static double FlightTilt(double dx, double velocity) => FlightTiltPerPixel * dx * FlightShapeScale * Math.Max(0, velocity);

    public static ShowpieceTransform3D CardTransform(
        in LayoutMorphPose pose, double lift, double flightLift, double flightTilt,
        in LayoutMorphCamera camera, double scrollY, double recede)
    {
        var t = ShowpieceTransform3D.Translation(-pose.Width / 2, -pose.Height / 2, 0);
        if (lift > 0 && (pose.PullY != 0 || pose.PullZ != 0))
            t = t.Then(ShowpieceTransform3D.Translation(0, -pose.PullY * lift, pose.PullZ * lift));
        double rotZ = pose.RotZ + flightTilt;
        if (rotZ != 0) t = t.Then(ShowpieceTransform3D.RotationZ(rotZ));
        if (pose.RotX != 0) t = t.Then(ShowpieceTransform3D.RotationX(pose.RotX));
        if (pose.RotY != 0) t = t.Then(ShowpieceTransform3D.RotationY(pose.RotY));
        t = t.Then(ShowpieceTransform3D.Translation(pose.X, pose.Y, pose.Z + flightLift));
        if (pose.UsesCamera)
        {
            if (camera.Radius != 0 || camera.Tilt != 0 || camera.TranslateY != 0 || camera.FocusY != 0)
                t = t.Then(camera.Transform);
            if (scrollY != 0 || recede != 0)
                t = t.Then(ShowpieceTransform3D.Translation(0, scrollY, -recede));
        }
        return t;
    }

    public static LayoutMorphPose Bake(in LayoutMorphPose pose, in LayoutMorphCamera camera, double scrollY, double recede)
    {
        if (!pose.UsesCamera) return pose;
        var world = ShowpieceTransform3D.RotationZ(pose.RotZ)
            .Then(ShowpieceTransform3D.RotationX(pose.RotX))
            .Then(ShowpieceTransform3D.RotationY(pose.RotY))
            .Then(ShowpieceTransform3D.Translation(pose.X, pose.Y, pose.Z))
            .Then(camera.Transform)
            .Then(ShowpieceTransform3D.Translation(0, scrollY, -recede));
        var baked = pose;
        baked.X = world.Tx;
        baked.Y = world.Ty;
        baked.Z = world.Tz;
        baked.RotX = Math.Asin(Math.Clamp(-world.M23, -1, 1));
        baked.RotZ = Math.Atan2(world.M21, world.M22);
        baked.RotY = Math.Atan2(world.M13, world.M33);
        baked.UsesCamera = false;
        return baked;
    }

    public static ShowpieceMatrix3x3 ScreenMatrix(in ShowpieceTransform3D plane, double perspective, ShowpieceSize stage)
    {
        var m = ShowpieceProjection.PlaneMatrix(plane, perspective);
        return ShowpieceProjection.Multiply(m, ShowpieceProjection.ScaleThenTranslate(1, new ShowpieceVector(stage.Width / 2, stage.Height / 2)));
    }

    /// <summary>Official "Harbor Lane spring edit" 24-card collection (14 desk pieces + 10 designers interleaved).</summary>
    public static IReadOnlyList<MorphCardItem> CreateHarborLaneSpringEdit()
    {
        var designers = CreateDesigners();
        var pieces = CreatePieces();
        var covers = pieces.Where(p => p.VisualKind == "cover").GetEnumerator();
        var scenes = pieces.Where(p => p.VisualKind != "cover").GetEnumerator();
        var dEnum = designers.GetEnumerator();

        const string order = "tmpmtmtpmtmpmtmtpmtmtpmt";
        var result = new List<MorphCardItem>(24);
        foreach (char k in order)
        {
            switch (k)
            {
                case 't': if (covers.MoveNext()) result.Add(covers.Current); break;
                case 'p': if (scenes.MoveNext()) result.Add(scenes.Current); break;
                default: if (dEnum.MoveNext()) result.Add(dEnum.Current); break;
            }
        }
        return result;
    }

    public static IReadOnlyList<MorphCardItem> CreatePieces() =>
    [
        new("slate-desk-pad", "Slate & leather desk pad", "By Gabriel Costa", "$64", "A wide leather pad over a slate felt back. It warms with use and keeps the desk quiet.", 0, 1.05, "cover", "Add to bag"),
        new("cork-riser", "Cork monitor riser", "By Priya Anand", "$88", "Lifts a screen to eye level and folds flat for the bag. The cork grips without feet.", 1, 0.85, "cover", "Add to bag"),
        new("ink-pen-tray", "Ink pen tray", "By Yuki Aoyama", "$36", "A shallow tray for pens and a clip or two, folded from one sheet and blackened by hand.", 2, 1.25, "cover", "Add to bag"),
        new("cloth-notebook", "Cloth-bound notebook", "By Rohan Mehta", "$26", "Sewn signatures lie flat on the desk; linen over board outside, cream dot grid inside.", 3, 1.35, "cover", "Add to bag"),
        new("felt-sleeve", "Felt laptop sleeve", "By Leila Haddad", "$72", "Thick wool felt with a leather tab, sized for a fourteen-inch laptop and its charger.", 4, 0.90, "cover", "Add to bag"),
        new("maple-card-holder", "Maple card holder", "By Tomasz Wrona", "$28", "A small block of oiled maple that keeps forty cards upright.", 5, 1.15, "cover", "Add to bag"),
        new("brass-page-weight", "Brass page weight", "By Yuki Aoyama", "$54", "A heavy brass bar that keeps a book open at the page and darkens with handling.", 0, 0.80, "cover", "Add to bag"),
        new("sage-planter", "Sage glass planter", "By Camille Laurent", "$46", "A small pot of sage-green glass for a desk plant; every one comes out a little different.", 1, 1.30, "cover", "Add to bag"),
        new("walnut-book-stand", "Walnut book stand", "By Kwame Boateng", "$98", "Holds a cookbook or a sketchbook open at a gentle angle and folds flat behind the screen.", 2, 1.10, "cover", "Add to bag"),
        new("halo-floor-lamp", "Halo floor lamp", "By Noah Fischer", "$320", "A thin steel stem and a shallow shade that throws a soft ring of light over a reading chair.", 3, 1.40, "lamp", "Add to bag"),
        new("bentwood-chair", "Bentwood task chair", "By Kwame Boateng", "$540", "A light, steam-bent chair whose curved back follows the shoulders through a long day.", 4, 1.25, "chair", "Add to bag"),
        new("pour-over-set", "Glass pour-over set", "By Camille Laurent", "$96", "A cone, a carafe and two small cups in heat-proof glass for a slow cup between meetings.", 5, 1.15, "pourover", "Add to bag"),
        new("birch-standing-desk", "Birch standing desk", "By Tomasz Wrona", "$1,180", "A birch top on two quiet motors that rise from sitting to standing in twelve seconds.", 0, 0.90, "desk", "Add to bag"),
        new("dawn-print", "Dawn print 40 × 50", "By Ingrid Solberg", "$84", "Three bands of early colour over a pale sun, printed on cotton rag and signed on the back.", 1, 1.35, "print", "Add to bag"),
    ];

    public static IReadOnlyList<MorphCardItem> CreateDesigners() =>
    [
        new("priya-anand", "Priya Anand", "Product designer, Pune", "1 piece", "Designs desk accessories that fold flat and ship without foam.", 0, 1.25, "portrait", "Follow"),
        new("tomasz-wrona", "Tomasz Wrona", "Joiner, Gdansk", "2 pieces", "Builds furniture from birch and maple in a two-person workshop by the harbour.", 1, 1.15, "portrait", "Follow"),
        new("leila-haddad", "Leila Haddad", "Textile artist, Tunis", "1 piece", "Felts and weaves wool from small farms into covers, sleeves and soft cases.", 2, 1.35, "portrait", "Follow"),
        new("noah-fischer", "Noah Fischer", "Lighting designer, Basel", "1 piece", "Makes lamps that light the page and leave the rest of the room dim.", 3, 1.10, "portrait", "Follow"),
        new("yuki-aoyama", "Yuki Aoyama", "Metalsmith, Osaka", "2 pieces", "Folds, files and patinates steel and brass into small things for the desk.", 4, 1.30, "portrait", "Follow"),
        new("gabriel-costa", "Gabriel Costa", "Leatherworker, Porto", "1 piece", "Cuts and stitches vegetable-tanned leather by hand, one hide at a time.", 5, 1.20, "portrait", "Follow"),
        new("ingrid-solberg", "Ingrid Solberg", "Printmaker, Bergen", "1 piece", "Prints bands of northern light in small, signed editions.", 0, 1.40, "portrait", "Follow"),
        new("kwame-boateng", "Kwame Boateng", "Furniture designer, Accra", "2 pieces", "Designs chairs and stands that bend and fold instead of being screwed together.", 1, 1.05, "portrait", "Follow"),
        new("camille-laurent", "Camille Laurent", "Glass artist, Lyon", "2 pieces", "Blows small batches of glass in soft greens and smoke for the kitchen and the desk.", 2, 1.30, "portrait", "Follow"),
        new("rohan-mehta", "Rohan Mehta", "Bookbinder, Jaipur", "1 piece", "Sews and binds notebooks with cloth covers that open flat on any page.", 3, 1.15, "portrait", "Follow"),
    ];
}
