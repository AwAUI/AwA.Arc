using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using AwAUI;

namespace AwA.Arc.Planning;

/// <summary>Zoom granularity for <see cref="GanttChart"/>.</summary>
public enum GanttZoomLevel
{
    Hour,
    Day,
    Week,
    Month,
    Quarter,
}

/// <summary>Dependency relationship type used by Critical Path calculation in <see cref="GanttChart"/>.</summary>
public enum GanttDependencyType
{
    FinishToStart,
    StartToStart,
    FinishToFinish,
    StartToFinish,
}

/// <summary>Immutable task or milestone descriptor accepted by <see cref="GanttChart"/>.</summary>
public sealed record GanttTask(
    string Id,
    string Title,
    DateTimeOffset Start,
    DateTimeOffset End,
    double Progress = 0.0,
    string? ParentId = null,
    bool IsMilestone = false,
    bool IsSummary = false,
    Color? Color = null,
    DateTimeOffset? BaselineStart = null,
    DateTimeOffset? BaselineEnd = null,
    string? Assignee = null,
    string? WbsCode = null,
    bool Collapsed = false,
    bool ReadOnly = false,
    object? Metadata = null)
{
    /// <summary>Effective duration clamped to zero for milestones.</summary>
    public TimeSpan Duration => IsMilestone ? TimeSpan.Zero : (End > Start ? End - Start : TimeSpan.Zero);
}

/// <summary>Directed scheduling dependency linking two tasks in <see cref="GanttChart"/>.</summary>
public sealed record GanttDependency(
    string Id,
    string FromTaskId,
    string ToTaskId,
    GanttDependencyType Type = GanttDependencyType.FinishToStart,
    TimeSpan Lag = default);

/// <summary>
/// Configurable working calendar defining working weekdays, holiday dates, working hours,
/// and whether non-working days are skipped when measuring or snapping task durations.
/// </summary>
public sealed record GanttWorkingCalendar
{
    private static readonly FrozenSet<DayOfWeek> s_monToFri = new HashSet<DayOfWeek>
    {
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
    }.ToFrozenSet();

    /// <summary>Standard Monday–Friday 09:00–17:00 calendar.</summary>
    public static GanttWorkingCalendar Default { get; } = new();

    public IReadOnlySet<DayOfWeek> WorkingDays { get; init; } = s_monToFri;
    public IReadOnlySet<DateOnly> Holidays { get; init; } = FrozenSet<DateOnly>.Empty;
    public int WorkStartHour { get; init; } = 9;
    public int WorkEndHour { get; init; } = 17;
    public bool SkipNonWorkingDays { get; init; } = true;

    /// <summary>Returns true when <paramref name="date"/> is a working weekday and not a holiday.</summary>
    public bool IsWorkingDay(DateOnly date)
    {
        if (Holidays.Contains(date)) return false;
        return WorkingDays.Contains(date.DayOfWeek);
    }

    /// <summary>Returns true when the date part of <paramref name="instant"/> is a working day.</summary>
    public bool IsWorkingDay(DateTimeOffset instant) => IsWorkingDay(DateOnly.FromDateTime(instant.Date));

    /// <summary>Returns <paramref name="date"/> if it is a working day, otherwise advances to the next working day.</summary>
    public DateOnly NextWorkingDay(DateOnly date)
    {
        if (WorkingDays.Count == 0) return date;
        var cursor = date;
        for (int i = 0; i < 3660; i++)
        {
            if (IsWorkingDay(cursor)) return cursor;
            cursor = cursor.AddDays(1);
        }
        return date;
    }

    /// <summary>Returns <paramref name="date"/> if it is a working day, otherwise moves backward to the previous working day.</summary>
    public DateOnly PreviousWorkingDay(DateOnly date)
    {
        if (WorkingDays.Count == 0) return date;
        var cursor = date;
        for (int i = 0; i < 3660; i++)
        {
            if (IsWorkingDay(cursor)) return cursor;
            cursor = cursor.AddDays(-1);
        }
        return date;
    }

    /// <summary>Adds signed working days to <paramref name="start"/>, skipping weekends and holidays.</summary>
    public DateOnly AddWorkingDays(DateOnly start, int workingDays)
    {
        if (!SkipNonWorkingDays || WorkingDays.Count == 0)
        {
            return start.AddDays(workingDays);
        }
        var cursor = workingDays >= 0 ? NextWorkingDay(start) : PreviousWorkingDay(start);
        if (workingDays == 0) return cursor;

        int step = workingDays > 0 ? 1 : -1;
        int remaining = Math.Abs(workingDays);
        while (remaining > 0)
        {
            cursor = cursor.AddDays(step);
            if (IsWorkingDay(cursor))
            {
                remaining--;
            }
        }
        return cursor;
    }

    /// <summary>Counts working days in the half-open interval [<paramref name="start"/>, <paramref name="endExclusive"/>).</summary>
    public int CountWorkingDays(DateOnly start, DateOnly endExclusive)
    {
        if (endExclusive <= start) return 0;
        if (!SkipNonWorkingDays || WorkingDays.Count == 0)
        {
            return endExclusive.DayNumber - start.DayNumber;
        }
        int count = 0;
        for (var d = start; d < endExclusive; d = d.AddDays(1))
        {
            if (IsWorkingDay(d)) count++;
        }
        return count;
    }

    /// <summary>
    /// Computes effective working duration between <paramref name="start"/> and <paramref name="end"/>
    /// (excluding non-working days when <see cref="SkipNonWorkingDays"/> is true).
    /// </summary>
    public TimeSpan EffectiveDuration(DateTimeOffset start, DateTimeOffset end)
    {
        if (end <= start) return TimeSpan.Zero;
        if (!SkipNonWorkingDays || WorkingDays.Count == 0) return end - start;

        var startDate = DateOnly.FromDateTime(start.Date);
        var endDate = DateOnly.FromDateTime(end.Date);
        if (startDate == endDate)
        {
            return IsWorkingDay(startDate) ? end - start : TimeSpan.Zero;
        }

        double totalDays = 0;
        var cursor = startDate;
        while (cursor <= endDate)
        {
            if (IsWorkingDay(cursor))
            {
                var dayStart = new DateTimeOffset(cursor.ToDateTime(TimeOnly.MinValue), start.Offset);
                var dayEnd = dayStart.AddDays(1);
                var s = start > dayStart ? start : dayStart;
                var e = end < dayEnd ? end : dayEnd;
                if (e > s) totalDays += (e - s).TotalDays;
            }
            cursor = cursor.AddDays(1);
        }
        return TimeSpan.FromDays(totalDays);
    }

    /// <summary>
    /// Advances from <paramref name="start"/> by <paramref name="workingDuration"/>, skipping non-working days when enabled.
    /// </summary>
    public DateTimeOffset AddWorkingDuration(DateTimeOffset start, TimeSpan workingDuration)
    {
        if (!SkipNonWorkingDays || WorkingDays.Count == 0 || workingDuration == TimeSpan.Zero)
        {
            return start + workingDuration;
        }

        int wholeDays = (int)Math.Floor(Math.Abs(workingDuration.TotalDays));
        var remainder = TimeSpan.FromDays(Math.Abs(workingDuration.TotalDays) - wholeDays);
        int sign = workingDuration >= TimeSpan.Zero ? 1 : -1;

        var startDate = DateOnly.FromDateTime(start.Date);
        var snappedDate = sign > 0 ? NextWorkingDay(startDate) : PreviousWorkingDay(startDate);
        var movedDate = AddWorkingDays(snappedDate, sign * wholeDays);
        var result = new DateTimeOffset(movedDate.ToDateTime(TimeOnly.FromTimeSpan(start.TimeOfDay)), start.Offset);
        if (remainder > TimeSpan.Zero)
        {
            result = result.Add(sign > 0 ? remainder : -remainder);
            while (!IsWorkingDay(DateOnly.FromDateTime(result.Date)))
            {
                result = result.AddDays(sign);
            }
        }
        return result;
    }

    /// <summary>Snaps a moved task range to working days when <see cref="SkipNonWorkingDays"/> is enabled.</summary>
    public (DateTimeOffset Start, DateTimeOffset End) SnapRange(DateTimeOffset newStart, TimeSpan originalEffectiveDuration)
    {
        if (!SkipNonWorkingDays || WorkingDays.Count == 0)
        {
            return (newStart, newStart + originalEffectiveDuration);
        }
        var d = NextWorkingDay(DateOnly.FromDateTime(newStart.Date));
        var start = new DateTimeOffset(d.ToDateTime(TimeOnly.FromTimeSpan(newStart.TimeOfDay)), newStart.Offset);
        var end = originalEffectiveDuration <= TimeSpan.Zero
            ? start
            : AddWorkingDuration(start, originalEffectiveDuration);
        return (start, end);
    }
}

/// <summary>Output of Critical Path Method (CPM) analysis.</summary>
public sealed record GanttCriticalPathResult(
    IReadOnlySet<string> CriticalTaskIds,
    IReadOnlySet<string> CriticalDependencyIds,
    IReadOnlyDictionary<string, TimeSpan> TotalFloat,
    IReadOnlyDictionary<string, DateTimeOffset> EarliestStart,
    IReadOnlyDictionary<string, DateTimeOffset> EarliestFinish,
    IReadOnlyDictionary<string, DateTimeOffset> LatestStart,
    IReadOnlyDictionary<string, DateTimeOffset> LatestFinish,
    bool HasCycle,
    IReadOnlyList<string> CycleTaskIds,
    TimeSpan ProjectDuration);

/// <summary>Flattened visible row produced by WBS tree traversal.</summary>
public sealed record GanttRow(
    GanttTask Task,
    int Depth,
    string WbsCode,
    bool HasChildren,
    bool IsCollapsed,
    DateTimeOffset EffectiveStart,
    DateTimeOffset EffectiveEnd,
    double EffectiveProgress,
    bool IsCritical,
    TimeSpan TotalFloat);

/// <summary>Virtual viewport row index range (inclusive start, exclusive end).</summary>
public readonly record struct GanttRowRange(int StartIndex, int EndIndexExclusive)
{
    public int Count => Math.Max(0, EndIndexExclusive - StartIndex);
}

/// <summary>Virtual viewport column/tick index range (inclusive start, exclusive end).</summary>
public readonly record struct GanttColumnRange(int StartIndex, int EndIndexExclusive, DateTimeOffset Origin)
{
    public int Count => Math.Max(0, EndIndexExclusive - StartIndex);
}

/// <summary>Event payload emitted when a task is moved, resized, or has progress edited.</summary>
public sealed record GanttTaskChangeEvent(
    GanttTask Task,
    DateTimeOffset PreviousStart,
    DateTimeOffset PreviousEnd,
    double PreviousProgress,
    string ChangeKind);

/// <summary>Event payload emitted when the user creates a dependency by dragging between task ports.</summary>
public sealed record GanttDependencyCreateEvent(
    string FromTaskId,
    string ToTaskId,
    GanttDependencyType Type);
