using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure arithmetic and formatting helpers for <see cref="AgentPlan"/> (1:1 port of <c>TKCode.Arc.AgentPlanFormat</c>):
/// step and total durations, run position, finished count, progress fraction, and rolling number splitting.
/// </summary>
public static class AgentPlanFormat
{
    private const int FirstSentinel = 7_000_001;
    private const int SecondSentinel = 8_000_002;

    /// <summary>"23s" under a minute; "1m 07s" from a minute on (two-digit seconds); whole seconds, rounded half up.</summary>
    public static string Duration(TimeSpan duration)
    {
        long total = Math.Max(0L, (long)Math.Floor(duration.TotalMilliseconds / 1000.0 + 0.5));
        if (total < 60)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{total}s");
        }
        long minutes = total / 60;
        long seconds = total % 60;
        return string.Create(CultureInfo.InvariantCulture, $"{minutes}m {seconds:00}s");
    }

    /// <summary>
    /// Resolves a step's structured <see cref="TimeSpan"/> from <see cref="AgentPlanStep.Elapsed"/> or parses
    /// legacy string durations such as <c>"23s"</c>, <c>"1.2s"</c>, or <c>"1m 07s"</c>.
    /// </summary>
    public static TimeSpan? ResolveDuration(AgentPlanStep step)
    {
        if (step.Elapsed is { } elapsed)
        {
            return elapsed;
        }
        return ParseDuration(step.Duration);
    }

    /// <summary>Parses a compact duration string (<c>"23s"</c>, <c>"1.2s"</c>, <c>"1m 07s"</c>, <c>"450ms"</c>) or returns null.</summary>
    public static TimeSpan? ParseDuration(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        ReadOnlySpan<char> span = text.AsSpan().Trim();
        if (span.EndsWith("ms", StringComparison.OrdinalIgnoreCase)
            && double.TryParse(span[..^2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double ms)
            && double.IsFinite(ms) && ms >= 0)
        {
            return TimeSpan.FromMilliseconds(ms);
        }

        int mIdx = span.IndexOf('m');
        if (mIdx > 0 && (mIdx + 1 >= span.Length || span[mIdx + 1] != 's'))
        {
            if (double.TryParse(span[..mIdx].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double mins)
                && double.IsFinite(mins) && mins >= 0)
            {
                ReadOnlySpan<char> rest = span[(mIdx + 1)..].Trim();
                double secs = 0;
                if (rest.Length > 0)
                {
                    if (rest.EndsWith("s", StringComparison.OrdinalIgnoreCase))
                    {
                        rest = rest[..^1].Trim();
                    }
                    if (!double.TryParse(rest, NumberStyles.Float, CultureInfo.InvariantCulture, out secs) || !double.IsFinite(secs) || secs < 0)
                    {
                        return null;
                    }
                }
                return TimeSpan.FromSeconds(mins * 60.0 + secs);
            }
        }

        if (span.EndsWith("s", StringComparison.OrdinalIgnoreCase)
            && double.TryParse(span[..^1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds)
            && double.IsFinite(seconds) && seconds >= 0)
        {
            return TimeSpan.FromSeconds(seconds);
        }

        return null;
    }

    /// <summary>Formats one step's trailing duration text, using <paramref name="labels"/> when <see cref="AgentPlanStep.Elapsed"/> is set.</summary>
    public static string FormatStepDuration(AgentPlanStep step, AgentPlanLabels labels)
    {
        if (step.Elapsed is { } elapsed)
        {
            return labels.Duration(elapsed);
        }
        return step.Duration ?? string.Empty;
    }

    /// <summary>The total time: the sum of the done steps' durations (skipped and failed steps do not count).</summary>
    public static TimeSpan Total(IEnumerable<AgentPlanStep> steps)
    {
        TimeSpan total = TimeSpan.Zero;
        foreach (var step in steps)
        {
            if (step.State == AgentPlanStepState.Done && ResolveDuration(step) is { } duration)
            {
                total += duration;
            }
        }
        return total;
    }

    /// <summary>Count of steps that are <see cref="AgentPlanStepState.Done"/> or <see cref="AgentPlanStepState.Skipped"/>.</summary>
    public static int Finished(IReadOnlyList<AgentPlanStep> steps)
    {
        int count = 0;
        for (int i = 0; i < steps.Count; i++)
        {
            if (steps[i].State is AgentPlanStepState.Done or AgentPlanStepState.Skipped)
            {
                count++;
            }
        }
        return count;
    }

    /// <summary>Done and skipped steps over all steps (0 for an empty plan).</summary>
    public static double Progress(IReadOnlyList<AgentPlanStep> steps)
        => steps.Count == 0 ? 0.0 : Finished(steps) / (double)steps.Count;

    /// <summary>
    /// The 1-based position the run is at: the first step that is not done or skipped (the active or failed step,
    /// or the next one to start); the count once every step is finished; 1 for an empty plan.
    /// </summary>
    public static int Position(IReadOnlyList<AgentPlanStep> steps)
    {
        for (int i = 0; i < steps.Count; i++)
        {
            if (steps[i].State is not (AgentPlanStepState.Done or AgentPlanStepState.Skipped))
            {
                return i + 1;
            }
        }
        return Math.Max(1, steps.Count);
    }

    /// <summary>The index of the first failed step, or -1.</summary>
    public static int FailedIndex(IReadOnlyList<AgentPlanStep> steps)
    {
        for (int i = 0; i < steps.Count; i++)
        {
            if (steps[i].State == AgentPlanStepState.Failed)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// Splits <paramref name="text"/> around the first occurrence of <paramref name="number"/> written in the current
    /// culture, so the number can roll while the surrounding words stay; Number is -1 when not found.
    /// </summary>
    public static (string Before, int Number, string After) SplitOne(string text, int number)
    {
        string digits = number.ToString(CultureInfo.CurrentCulture);
        int at = text.IndexOf(digits, StringComparison.Ordinal);
        return at < 0 ? (text, -1, string.Empty) : (text[..at], number, text[(at + digits.Length)..]);
    }

    /// <summary>
    /// Splits a two-number text such as <c>"3 of 7"</c> into its words and numbers (in the order the format writes them),
    /// by probing sentinel numbers. Returns null when the format does not write both numbers plainly.
    /// </summary>
    public static (string[] Words, bool FirstComesFirst)? SplitTwo(Func<int, int, string> format)
    {
        string probe = format(FirstSentinel, SecondSentinel);
        string a = FirstSentinel.ToString(CultureInfo.CurrentCulture);
        string b = SecondSentinel.ToString(CultureInfo.CurrentCulture);
        int ia = probe.IndexOf(a, StringComparison.Ordinal);
        int ib = probe.IndexOf(b, StringComparison.Ordinal);
        if (ia < 0 || ib < 0)
        {
            return null;
        }
        bool firstFirst = ia < ib;
        var (i1, l1, i2, l2) = firstFirst ? (ia, a.Length, ib, b.Length) : (ib, b.Length, ia, a.Length);
        return ([probe[..i1], probe[(i1 + l1)..i2], probe[(i2 + l2)..]], firstFirst);
    }
}
