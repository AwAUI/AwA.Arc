using System;
using System.Linq;

namespace AwA.Arc.Blocks;

internal readonly record struct ExplodedComposition(double Tilt, double Turn, double Gap)
{
    public static readonly ExplodedComposition Wide = new(60, -40, 136);
    public static readonly ExplodedComposition Tall = new(62, -20, 150);
}

internal readonly record struct ExplodedBounds(double MinX, double MaxX, double MinY, double MaxY, double MaxAnchorX)
{
    public double Height => MaxY - MinY;
    public double CenterY => (MinY + MaxY) / 2;
    public bool IsEmpty => MaxX < MinX || MaxY < MinY;
}

internal readonly record struct ExplodedFit(double FlatScale, double ExplodedScale, ShowpieceVector ExplodedOffset)
{
    public double ScaleAt(double tilt) => FlatScale + (ExplodedScale - FlatScale) * tilt;
    public ShowpieceVector OffsetAt(double tilt) => ExplodedOffset * tilt;
}

internal sealed record ExplodedDemoWeek(int[] Bars, double TotalKm, int ChangePercent, double[] SessionKm);

internal static class ExplodedViewProgress
{
    public const double TiltOpenStart = 0.04;
    public const double TiltOpenLength = 0.18;
    public const double TiltCloseStart = 0.84;
    public const double TiltCloseLength = 0.14;
    public const double SpreadOpenStart = 0.08;
    public const double SpreadOpenLength = 0.20;
    public const double SpreadCloseStart = 0.80;
    public const double SpreadCloseLength = 0.15;

    public const double LayersStart = 0.28;
    public const double LayersEnd = 0.80;

    public const double LabelStart = 0.45;
    public const double LabelStagger = 0.28;
    public const double LabelLength = 0.22;
    public const double OutlineOpacity = 0.9;
    public const double RestingDepthStep = 0.5;

    public static double Smoothstep(double u)
    {
        if (u <= 0) return 0;
        if (u >= 1) return 1;
        return u * u * (3 - 2 * u);
    }

    public static double Tilt(double progress) =>
        Math.Min(Smoothstep((progress - TiltOpenStart) / TiltOpenLength), 1 - Smoothstep((progress - TiltCloseStart) / TiltCloseLength));

    public static double Spread(double progress) =>
        Math.Min(Smoothstep((progress - SpreadOpenStart) / SpreadOpenLength), 1 - Smoothstep((progress - SpreadCloseStart) / SpreadCloseLength));

    public static double LabelDraw(int index, int count, double spread)
    {
        double start = LabelStart + (count > 1 ? LabelStagger * index / (count - 1) : 0);
        return Math.Clamp((spread - start) / LabelLength, 0, 1);
    }

    public static int StopCount(int layers) => Math.Max(0, layers) + 2;

    public static int StopAt(double progress, int layers)
    {
        if (layers <= 0) return progress >= LayersEnd ? 1 : 0;
        if (progress < LayersStart) return 0;
        if (progress >= LayersEnd) return layers + 1;
        double share = (LayersEnd - LayersStart) / layers;
        int stop = (int)Math.Floor((progress - LayersStart) / share + 1e-9) + 1;
        return Math.Clamp(stop, 1, layers);
    }

    public static double StopProgress(int stop, int layers)
    {
        if (stop <= 0 || layers <= 0) return stop <= 0 ? 0 : 1;
        if (stop > layers) return 1;
        return LayersStart + (LayersEnd - LayersStart) / layers * (stop - 0.5);
    }

    public static int LayerAt(int stop, int layers) => stop >= 1 && stop <= layers ? stop - 1 : -1;

    public static (double Tilt, double Spread) Pose(double progress, int layers, bool discrete)
    {
        if (!discrete) return (Tilt(progress), Spread(progress));
        return LayerAt(StopAt(progress, layers), layers) >= 0 ? (1, 1) : (0, 0);
    }

    public static double LayerDepth(int index, int count, double gap, double spread) =>
        (index - (count - 1) / 2.0) * gap * spread + RestingDepthStep * index;
}

internal static class ExplodedViewGeometry
{
    public const double DefaultPerspective = 2400;
    public const double FitHeight = 0.88;
    public const double FitWidth = 0.94;
    public const double FlatHeight = 0.84;
    public const double FlatMaxScale = 1.10;
    public const double LabelRoom = 3.5;

    public static ShowpiecePoint Project(double x, double y, double z, double tiltDegrees, double turnDegrees, double perspective)
    {
        double turn = ShowpieceProjection.Radians(turnDegrees);
        double tilt = ShowpieceProjection.Radians(tiltDegrees);
        double cosB = Math.Cos(turn), sinB = Math.Sin(turn);
        double cosA = Math.Cos(tilt), sinA = Math.Sin(tilt);
        double x1 = x * cosB - y * sinB;
        double y1 = x * sinB + y * cosB;
        double y2 = y1 * cosA - z * sinA;
        double z2 = y1 * sinA + z * cosA;
        double f = ShowpieceProjection.PerspectiveScale(z2, perspective);
        return new ShowpiecePoint(x1 * f, y2 * f);
    }

    public static ShowpieceMatrix3x3 LayerMatrix(ShowpieceSize layer, double z, double tiltDegrees, double turnDegrees, double perspective, double scale, ShowpiecePoint origin)
    {
        var plane = ShowpieceTransform3D.Translation(-layer.Width / 2, -layer.Height / 2, z)
            .Then(ShowpieceTransform3D.RotationZ(ShowpieceProjection.Radians(turnDegrees)))
            .Then(ShowpieceTransform3D.RotationX(ShowpieceProjection.Radians(tiltDegrees)));
        return ShowpieceProjection.Multiply(
            ShowpieceProjection.PlaneMatrix(plane, perspective),
            ShowpieceProjection.ScaleThenTranslate(scale, new ShowpieceVector(origin.X, origin.Y)));
    }

    public static ExplodedBounds MeasureExploded(ShowpieceSize layer, int count, ExplodedComposition composition, double perspective, Func<int, double> anchorFromBottom)
    {
        if (count <= 0 || layer.Width <= 0 || layer.Height <= 0)
            return new ExplodedBounds(0, -1, 0, -1, 0);

        double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;
        double maxAnchor = double.MinValue;
        double hw = layer.Width / 2, hh = layer.Height / 2;

        for (int i = 0; i < count; i++)
        {
            double z = ExplodedViewProgress.LayerDepth(i, count, composition.Gap, 1);
            for (int c = 0; c < 4; c++)
            {
                var p = Project(c is 0 or 3 ? -hw : hw, c < 2 ? -hh : hh, z, composition.Tilt, composition.Turn, perspective);
                if (p.X < minX) minX = p.X;
                if (p.X > maxX) maxX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.Y > maxY) maxY = p.Y;
            }
            var anchor = Project(hw, hh - anchorFromBottom(i), z, composition.Tilt, composition.Turn, perspective);
            if (anchor.X > maxAnchor) maxAnchor = anchor.X;
        }
        return new ExplodedBounds(minX, maxX, minY, maxY, maxAnchor);
    }

    public static ExplodedFit Fit(ShowpieceSize stage, ShowpieceSize layer, in ExplodedBounds bounds, double widestLabel)
    {
        double flat = layer.Height > 0 ? Math.Min(FlatMaxScale, FlatHeight * stage.Height / layer.Height) : 1;
        flat = Math.Max(0, flat);
        if (bounds.IsEmpty || bounds.Height <= 0) return new ExplodedFit(flat, flat, default);

        double room = widestLabel > 0 ? widestLabel + LabelRoom : 0;
        double span = bounds.MaxAnchorX - bounds.MinX;
        double byHeight = FitHeight * stage.Height / bounds.Height;
        double byWidth = span > 0 ? (FitWidth * stage.Width - room) / span : byHeight;
        double scale = Math.Max(0, Math.Min(byHeight, byWidth));
        double left = bounds.MinX * scale;
        double right = bounds.MaxAnchorX * scale + room;
        return new ExplodedFit(flat, scale, new ShowpieceVector(-(right + left) / 2, -bounds.CenterY * scale));
    }

    public static ShowpiecePoint ToStage(ShowpiecePoint projected, ShowpiecePoint stageCenter, in ExplodedFit fit, double tilt)
    {
        double s = fit.ScaleAt(tilt);
        var t = fit.OffsetAt(tilt);
        return new ShowpiecePoint(stageCenter.X + t.X + s * projected.X, stageCenter.Y + t.Y + s * projected.Y);
    }

    public static ExplodedDemoWeek GenerateWeek(uint seed = 0x5EED)
    {
        var rng = new ShowpieceSeed(seed);
        var bars = new int[7];
        for (int i = 0; i < 7; i++) bars[i] = (int)Math.Round(14 + 78 * Math.Pow(rng.NextDouble(), 1.4));
        int peak = Array.IndexOf(bars, bars.Max());
        (bars[peak], bars[5]) = (bars[5], bars[peak]);
        bars[5] = 92;
        double total = Math.Round(bars.Sum() / 92.0 * 9.4, 1);
        int change = (int)Math.Round(4 + 8 * rng.NextDouble());
        double[] sessions = [Math.Round(total * 0.16, 1), Math.Round(total * 0.21, 1), Math.Round(total * 0.38, 1)];
        return new ExplodedDemoWeek(bars, total, change, sessions);
    }
}
