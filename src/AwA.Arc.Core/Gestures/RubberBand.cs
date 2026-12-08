using System;

namespace AwA.Arc.Gestures;

/// <summary>
/// Resistance past a bound (iOS/Arc rubber-band curve). Reused directly from TKCode.Arc.Core.
/// </summary>
public static class RubberBand
{
    public const double DefaultFactor = 0.55;

    public static double Apply(double overflow, double dimension, double factor = DefaultFactor)
    {
        if (dimension <= 0 || factor <= 0 || overflow == 0 || double.IsNaN(overflow))
        {
            return 0;
        }
        var x = Math.Abs(overflow);
        var stretch = (1 - 1 / (x * factor / dimension + 1)) * dimension;
        return Math.CopySign(stretch, overflow);
    }

    public static double Invert(double stretch, double dimension, double factor = DefaultFactor)
    {
        if (dimension <= 0 || factor <= 0 || stretch == 0 || double.IsNaN(stretch))
        {
            return 0;
        }
        var s = Math.Min(Math.Abs(stretch), dimension * (1 - 1e-6));
        var x = (1 / (1 - s / dimension) - 1) * dimension / factor;
        return Math.CopySign(x, stretch);
    }

    public static double Clamp(double value, double min, double max, double dimension, double factor = DefaultFactor)
    {
        if (value < min)
        {
            return min + Apply(value - min, dimension, factor);
        }
        if (value > max)
        {
            return max + Apply(value - max, dimension, factor);
        }
        return value;
    }

    public static double Sqrt(double overflow) => overflow == 0 ? 0 : Math.CopySign(Math.Sqrt(Math.Abs(overflow)), overflow);
}
