using System;

namespace AwA.Arc.Gestures;

/// <summary>Options for <see cref="MomentumProjector.SelectSnapPoint"/>. Reused from TKCode.Arc.Core.</summary>
public readonly record struct SnapProjection
{
    public TimeSpan Horizon { get; init; }
    public double DecayRate { get; init; }
    public int FromIndex { get; init; }
    public double FlickVelocity { get; init; }

    public static SnapProjection Linear(TimeSpan horizon, int fromIndex = -1, double flickVelocity = 0)
        => new() { Horizon = horizon, FromIndex = fromIndex, FlickVelocity = flickVelocity };

    public static SnapProjection Decay(double rate = MomentumProjector.DefaultDecayRate, int fromIndex = -1,
                                       double flickVelocity = 0)
        => new() { DecayRate = rate, FromIndex = fromIndex, FlickVelocity = flickVelocity };
}

/// <summary>Release physics: where a flick comes to rest and which snap point it selects.</summary>
public static class MomentumProjector
{
    public const double DefaultDecayRate = 0.99;

    public static double Project(double velocity, double rate = DefaultDecayRate)
    {
        if (rate <= 0 || rate >= 1)
        {
            throw new ArgumentOutOfRangeException(nameof(rate), "The decay rate must be in (0, 1).");
        }
        return velocity / 1000 * rate / (1 - rate);
    }

    public static double Project(double velocity, TimeSpan horizon) => velocity * horizon.TotalSeconds;

    public static double ProjectedPosition(double position, double velocity, in SnapProjection options)
        => position + (options.DecayRate > 0 ? Project(velocity, options.DecayRate) : Project(velocity, options.Horizon));

    public static int NearestIndex(ReadOnlySpan<double> points, double position)
    {
        var best = -1;
        var bestDistance = double.PositiveInfinity;
        for (var i = 0; i < points.Length; i++)
        {
            var distance = Math.Abs(points[i] - position);
            if (distance < bestDistance)
            {
                best = i;
                bestDistance = distance;
            }
        }
        return best;
    }

    public static int SelectSnapPoint(ReadOnlySpan<double> points, double position, double velocity, in SnapProjection options)
    {
        var projected = ProjectedPosition(position, velocity, options);
        var target = NearestIndex(points, projected);
        var from = options.FromIndex;
        if (target < 0 || target != from || from < 0 || from >= points.Length || options.FlickVelocity <= 0 ||
            Math.Abs(velocity) <= options.FlickVelocity)
        {
            return target;
        }
        var origin = points[from];
        var next = from;
        var nextDistance = double.PositiveInfinity;
        for (var i = 0; i < points.Length; i++)
        {
            var delta = (points[i] - origin) * Math.Sign(velocity);
            if (delta > 0 && delta < nextDistance)
            {
                next = i;
                nextDistance = delta;
            }
        }
        return next;
    }
}
