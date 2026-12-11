using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure number, time, axis, and EMA smoothing formatters of <see cref="TrainingRun"/>
/// (1:1 port of official <c>TKCode.Arc.TrainingRunFormat</c>).
/// </summary>
internal static class TrainingRunFormat
{
    private static readonly CultureInfo s_invariant = CultureInfo.InvariantCulture;

    /// <summary>The weight of the train curve's exponential smoothing (debiased, as TensorBoard does).</summary>
    public const double SmoothingWeight = 0.8;

    /// <summary>"0.812".</summary>
    public static string Loss(double value) => value.ToString("0.000", s_invariant);

    /// <summary>"2,400".</summary>
    public static string Count(int value) => value.ToString("N0", s_invariant);

    /// <summary>
    /// Splits a learning rate into a mantissa with two decimals and a power of ten: 0.000184 is (1.84, -4).
    /// Zero and values that are not finite give (0, 0).
    /// </summary>
    public static (double Mantissa, int Exponent) Scientific(double value)
    {
        if (!double.IsFinite(value) || value == 0.0)
        {
            return (0.0, 0);
        }
        int exponent = (int)Math.Floor(Math.Log10(Math.Abs(value)));
        double mantissa = Math.Round(value / Math.Pow(10.0, exponent), 2, MidpointRounding.AwayFromZero);
        if (Math.Abs(mantissa) >= 10.0)
        {
            mantissa /= 10.0;
            exponent++;
        }
        return (mantissa, exponent);
    }

    /// <summary>"1.84e-4".</summary>
    public static string LearningRate(double value)
    {
        var (mantissa, exponent) = Scientific(value);
        return mantissa.ToString("0.00", s_invariant) + Exponent(exponent);
    }

    /// <summary>"e-4".</summary>
    public static string Exponent(int exponent) => "e" + exponent.ToString(s_invariant);

    /// <summary>
    /// The two parts of a time: (value, unit) pairs, the larger first. Under a minute only the seconds ("42s"),
    /// under an hour minutes and seconds ("12m 4s"), then hours and minutes ("1h 4m"). Negative times read as zero.
    /// </summary>
    public static (long Big, TrainingRunTimeUnit BigUnit, long Small, TrainingRunTimeUnit SmallUnit) Parts(TimeSpan time)
    {
        long total = Math.Max(0L, (long)Math.Floor(time.TotalSeconds));
        if (total >= 3600L)
        {
            return (total / 3600L, TrainingRunTimeUnit.Hours, (total / 60L) % 60L, TrainingRunTimeUnit.Minutes);
        }
        if (total >= 60L)
        {
            return (total / 60L, TrainingRunTimeUnit.Minutes, total % 60L, TrainingRunTimeUnit.Seconds);
        }
        return (0L, TrainingRunTimeUnit.None, total, TrainingRunTimeUnit.Seconds);
    }

    /// <summary>The time as text with the labels' units: "42s", "12m 4s", "1h 4m".</summary>
    public static string Time(TimeSpan time, TrainingRunLabels labels)
    {
        var (big, bigUnit, small, smallUnit) = Parts(time);
        string tail = small.ToString(s_invariant) + Unit(smallUnit, labels);
        return bigUnit == TrainingRunTimeUnit.None
            ? tail
            : big.ToString(s_invariant) + Unit(bigUnit, labels) + " " + tail;
    }

    /// <summary>The label of a unit.</summary>
    public static string Unit(TrainingRunTimeUnit unit, TrainingRunLabels labels) => unit switch
    {
        TrainingRunTimeUnit.Hours => labels.HoursUnit,
        TrainingRunTimeUnit.Minutes => labels.MinutesUnit,
        TrainingRunTimeUnit.Seconds => labels.SecondsUnit,
        _ => string.Empty,
    };

    /// <summary>
    /// The smoothed train curve: an exponential moving average with <paramref name="weight"/>,
    /// debiased so the first values are not pulled toward zero. Writes one value per input into <paramref name="smoothed"/>.
    /// </summary>
    public static void Smooth(IReadOnlyList<double> raw, List<double> smoothed, double weight = SmoothingWeight)
    {
        smoothed.Clear();
        double last = 0.0;
        double debias = 1.0;
        for (int i = 0; i < raw.Count; i++)
        {
            last = last * weight + (1.0 - weight) * raw[i];
            debias *= weight;
            smoothed.Add(last / (1.0 - debias));
        }
    }

    /// <summary>
    /// The top of the fixed loss axis from the first samples: the largest of them with 8% headroom,
    /// rounded up to a step of 0.1 below 1, 0.2 below 5, otherwise 1. Never below 0.1.
    /// </summary>
    public static double AxisTop(double largest)
    {
        if (!double.IsFinite(largest) || largest <= 0.0)
        {
            return 1.0;
        }
        double top = largest * 1.08;
        double step = top < 1.0 ? 0.1 : top < 5.0 ? 0.2 : 1.0;
        return Math.Max(0.1, Math.Ceiling(top / step - 1e-9) * step);
    }

    /// <summary>An axis label: "2.4", "1.2", "0".</summary>
    public static string AxisLabel(double value) => value.ToString(value >= 10.0 ? "0" : "0.#", s_invariant);

    /// <summary>The 1-based epoch a step falls in, clamped to the run.</summary>
    public static int EpochOf(int step, int totalSteps, int epochs)
    {
        if (epochs <= 1 || totalSteps <= 0)
        {
            return 1;
        }
        double perEpoch = (double)totalSteps / epochs;
        return Math.Clamp((int)Math.Floor(step / perEpoch) + 1, 1, epochs);
    }

    /// <summary>Lowercase semantic status key for <c>data-status</c>.</summary>
    public static string StatusKey(TrainingRunStatus status) => status switch
    {
        TrainingRunStatus.Queued => "queued",
        TrainingRunStatus.Running => "running",
        TrainingRunStatus.Paused => "paused",
        TrainingRunStatus.Completed => "completed",
        TrainingRunStatus.Failed => "failed",
        TrainingRunStatus.Cancelled => "cancelled",
        _ => "queued",
    };
}

/// <summary>A unit of a <see cref="TrainingRunFormat.Parts"/> time.</summary>
internal enum TrainingRunTimeUnit
{
    None,
    Hours,
    Minutes,
    Seconds,
}
