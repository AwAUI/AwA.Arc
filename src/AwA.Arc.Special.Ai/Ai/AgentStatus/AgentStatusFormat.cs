using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure duration and number formatting functions for <see cref="AgentStatus"/> (1:1 port of official
/// <c>TKCode.Arc.AgentStatusFormat</c> + <c>AiDuration</c>). All rounding is half away from zero and invariant-culture.
/// </summary>
public static class AgentStatusFormat
{
    private static readonly CultureInfo s_invariant = CultureInfo.InvariantCulture;
    private const long TenthsPerMinute = 600;

    /// <summary>Whole seconds, rounded down (never negative).</summary>
    public static long WholeSecondsFloor(TimeSpan span)
        => Math.Max(0, (long)Math.Floor(span.TotalMilliseconds / 1000.0));

    /// <summary>Whole seconds, rounded half up (never negative).</summary>
    public static long WholeSecondsRounded(TimeSpan span)
        => Math.Max(0, (long)Math.Floor(span.TotalMilliseconds / 1000.0 + 0.5));

    /// <summary>The elapsed timer: whole seconds (floor) as m:ss, h:mm:ss from an hour on ("0:03", "2:20", "1:02:07").</summary>
    public static string Timer(TimeSpan elapsed)
    {
        long totalSeconds = WholeSecondsFloor(elapsed);
        long h = totalSeconds / 3600;
        long m = totalSeconds / 60 % 60;
        long s = totalSeconds % 60;
        return h > 0
            ? string.Create(s_invariant, $"{h}:{m:00}:{s:00}")
            : string.Create(s_invariant, $"{totalSeconds / 60}:{s:00}");
    }

    /// <summary>A run's total, rounded to whole seconds: "13s", "2m 23s", "1m 0s", from an hour on "1h 4m".</summary>
    public static string Total(TimeSpan duration)
    {
        long seconds = WholeSecondsRounded(duration);
        if (seconds < 60)
        {
            return string.Create(s_invariant, $"{seconds}s");
        }
        if (seconds < 3600)
        {
            return string.Create(s_invariant, $"{seconds / 60}m {seconds % 60}s");
        }
        return string.Create(s_invariant, $"{seconds / 3600}h {seconds / 60 % 60}m");
    }

    /// <summary>A run's total in words for screen readers: "14 seconds", "2 minutes 23 seconds", "1 minute".</summary>
    public static string TotalSpoken(TimeSpan duration)
    {
        long totalSeconds = WholeSecondsRounded(duration);
        long h = totalSeconds / 3600;
        long m = totalSeconds / 60 % 60;
        long s = totalSeconds % 60;
        var parts = new List<string>(3);
        if (h > 0) parts.Add(Plural(h, "hour"));
        if (m > 0) parts.Add(Plural(m, "minute"));
        if (s > 0 || parts.Count == 0) parts.Add(Plural(s, "second"));
        return string.Join(" ", parts);
    }

    /// <summary>
    /// A finished step's duration: tenths of a second rounded half up from milliseconds ("1.9s", "1.5s" for 1499ms,
    /// "0.0s" for 40ms); from a minute on uses <see cref="Total"/>.
    /// </summary>
    public static string StepDuration(TimeSpan duration)
    {
        long ms = Math.Max(0, (long)Math.Round(duration.TotalMilliseconds, MidpointRounding.AwayFromZero));
        long tenths = (ms + 50) / 100;
        return tenths >= TenthsPerMinute
            ? Total(duration)
            : string.Create(s_invariant, $"{tenths / 10}.{tenths % 10}s");
    }

    /// <summary>A running or waiting step's time: whole seconds (floor), no minutes ("0s", "1s", "129s").</summary>
    public static string LiveStepDuration(TimeSpan elapsed)
        => string.Create(s_invariant, $"{WholeSecondsFloor(elapsed)}s");

    private static string Plural(long n, string unit)
        => string.Create(s_invariant, $"{n} {unit}{(n == 1 ? string.Empty : "s")}");
}
