using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Planning;

/// <summary>
/// Pure, AOT-safe scheduling math for <see cref="Scheduler"/>:
/// RRULE recurrence expansion, overlap cluster packing, real-time resource/global conflict detection,
/// and single-vs-series recurrence mutation helpers.
/// </summary>
public static class SchedulerEngine
{
    private const int MaxGeneratedPerSeries = 2000;

    /// <summary>Expands all events (including recurring RRULE series) intersecting [<paramref name="rangeStart"/>, <paramref name="rangeEnd"/>).</summary>
    public static List<SchedulerEventOccurrence> ExpandOccurrences(
        IReadOnlyList<SchedulerEvent> events,
        DateTimeOffset rangeStart,
        DateTimeOffset rangeEnd)
    {
        var result = new List<SchedulerEventOccurrence>(events.Count);
        for (int i = 0; i < events.Count; i++)
        {
            var ev = events[i];
            var duration = ev.End > ev.Start ? ev.End - ev.Start : TimeSpan.FromMinutes(30);
            if (ev.Recurrence is null)
            {
                if (ev.End > rangeStart && ev.Start < rangeEnd)
                {
                    result.Add(new SchedulerEventOccurrence(
                        ev, ev.Id, ev.Start, ev.Start + duration, false, ev.OriginalStart ?? ev.Start));
                }
                continue;
            }

            ExpandSeries(ev, ev.Recurrence, duration, rangeStart, rangeEnd, result);
        }

        result.Sort(static (a, b) =>
        {
            int cmp = a.Start.CompareTo(b.Start);
            if (cmp != 0) return cmp;
            cmp = b.End.CompareTo(a.End);
            return cmp != 0 ? cmp : string.Compare(a.OccurrenceId, b.OccurrenceId, StringComparison.Ordinal);
        });
        return result;
    }

    private static void ExpandSeries(
        SchedulerEvent ev,
        SchedulerRecurrenceRule rule,
        TimeSpan duration,
        DateTimeOffset rangeStart,
        DateTimeOffset rangeEnd,
        List<SchedulerEventOccurrence> output)
    {
        int interval = Math.Max(1, rule.Interval);
        var effectiveEnd = rule.Until is { } u && u < rangeEnd ? u : rangeEnd;
        HashSet<DateOnly>? exceptions = null;
        if (rule.Exceptions is { Count: > 0 } exc)
        {
            exceptions = new HashSet<DateOnly>(exc);
        }

        int emittedTotal = 0;
        int safety = 0;
        int maxCount = rule.Count ?? int.MaxValue;

        void TryAdd(DateTimeOffset start)
        {
            if (rule.Until is { } until && start > until) return;
            emittedTotal++;
            var date = DateOnly.FromDateTime(start.Date);
            if (exceptions is not null && exceptions.Contains(date)) return;
            var end = start + duration;
            if (end > rangeStart && start < rangeEnd)
            {
                string occId = string.Concat(ev.Id, "@", start.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture));
                output.Add(new SchedulerEventOccurrence(ev, occId, start, end, true, start));
            }
        }

        switch (rule.Frequency)
        {
            case SchedulerRecurrenceFrequency.Daily:
            {
                var cursor = ev.Start;
                while (cursor <= effectiveEnd && emittedTotal < maxCount && safety++ < MaxGeneratedPerSeries)
                {
                    TryAdd(cursor);
                    cursor = cursor.AddDays(interval);
                }
                break;
            }
            case SchedulerRecurrenceFrequency.Weekly:
            {
                var allowedDays = rule.ByDay is { Count: > 0 } bd
                    ? bd
                    : [ev.Start.DayOfWeek];
                // Start at Monday/Sunday of the event's week
                int diffToSun = (int)ev.Start.DayOfWeek;
                var weekAnchor = ev.Start.AddDays(-diffToSun);
                while (weekAnchor <= effectiveEnd && emittedTotal < maxCount && safety++ < MaxGeneratedPerSeries)
                {
                    for (int offset = 0; offset < 7 && emittedTotal < maxCount; offset++)
                    {
                        var candidate = weekAnchor.AddDays(offset);
                        if (candidate < ev.Start) continue;
                        if (candidate > effectiveEnd) break;
                        if (rule.Until is { } until && candidate > until) return;
                        if (ContainsDay(allowedDays, candidate.DayOfWeek))
                        {
                            TryAdd(candidate);
                        }
                    }
                    weekAnchor = weekAnchor.AddDays(7 * interval);
                }
                break;
            }
            case SchedulerRecurrenceFrequency.Monthly:
            {
                int targetDay = rule.ByMonthDay is { } dom ? Math.Clamp(dom, 1, 31) : ev.Start.Day;
                var baseDate = ev.Start;
                int step = 0;
                while (emittedTotal < maxCount && safety++ < MaxGeneratedPerSeries)
                {
                    var monthAnchor = new DateTime(baseDate.Year, baseDate.Month, 1, baseDate.Hour, baseDate.Minute, baseDate.Second, DateTimeKind.Unspecified)
                        .AddMonths(step * interval);
                    int dim = DateTime.DaysInMonth(monthAnchor.Year, monthAnchor.Month);
                    int day = Math.Min(targetDay, dim);
                    var candidate = new DateTimeOffset(monthAnchor.Year, monthAnchor.Month, day, baseDate.Hour, baseDate.Minute, baseDate.Second, baseDate.Offset);
                    step++;
                    if (candidate < ev.Start) continue;
                    if (candidate > effectiveEnd) break;
                    TryAdd(candidate);
                }
                break;
            }
            case SchedulerRecurrenceFrequency.Yearly:
            {
                int step = 0;
                while (emittedTotal < maxCount && safety++ < MaxGeneratedPerSeries)
                {
                    int year = ev.Start.Year + step * interval;
                    step++;
                    if (year > 9999) break;
                    int dim = DateTime.DaysInMonth(year, ev.Start.Month);
                    int day = Math.Min(ev.Start.Day, dim);
                    var candidate = new DateTimeOffset(year, ev.Start.Month, day, ev.Start.Hour, ev.Start.Minute, ev.Start.Second, ev.Start.Offset);
                    if (candidate > effectiveEnd) break;
                    TryAdd(candidate);
                }
                break;
            }
        }
    }

    private static bool ContainsDay(IReadOnlyList<DayOfWeek> days, DayOfWeek target)
    {
        for (int i = 0; i < days.Count; i++)
        {
            if (days[i] == target) return true;
        }
        return false;
    }

    /// <summary>
    /// Detects overlapping timed occurrences in real time (scoped per resource when resources are used,
    /// respecting each resource's <see cref="SchedulerResource.Capacity"/>), and annotates each occurrence.
    /// </summary>
    public static (List<SchedulerEventOccurrence> Annotated, List<SchedulerConflict> Conflicts) DetectConflicts(
        IReadOnlyList<SchedulerEventOccurrence> occurrences,
        IReadOnlyList<SchedulerResource>? resources = null)
    {
        var capacityByRes = new Dictionary<string, int>(StringComparer.Ordinal);
        if (resources is not null)
        {
            for (int i = 0; i < resources.Count; i++)
            {
                capacityByRes[resources[i].Id] = Math.Max(1, resources[i].Capacity);
            }
        }

        var conflicts = new List<SchedulerConflict>();
        var conflictCounts = new Dictionary<string, int>(StringComparer.Ordinal);

        // Group timed events by resource key (empty string for shared/unassigned lane)
        var byLane = new Dictionary<string, List<SchedulerEventOccurrence>>(StringComparer.Ordinal);
        for (int i = 0; i < occurrences.Count; i++)
        {
            var occ = occurrences[i];
            if (occ.SourceEvent.IsAllDay) continue;
            string lane = occ.SourceEvent.ResourceId ?? "";
            if (!byLane.TryGetValue(lane, out var list))
            {
                list = [];
                byLane[lane] = list;
            }
            list.Add(occ);
        }

        foreach (var kv in byLane)
        {
            int cap = kv.Key.Length > 0 && capacityByRes.TryGetValue(kv.Key, out int c) ? c : 1;
            var laneList = kv.Value;
            laneList.Sort(static (a, b) => a.Start.CompareTo(b.Start));

            for (int i = 0; i < laneList.Count; i++)
            {
                var a = laneList[i];
                int concurrent = 1;
                var overlapping = new List<SchedulerEventOccurrence>();
                for (int j = 0; j < laneList.Count; j++)
                {
                    if (i == j) continue;
                    var b = laneList[j];
                    if (b.Start < a.End && a.Start < b.End)
                    {
                        concurrent++;
                        if (j > i) overlapping.Add(b);
                    }
                }
                if (concurrent > cap)
                {
                    for (int k = 0; k < overlapping.Count; k++)
                    {
                        var b = overlapping[k];
                        var os = a.Start > b.Start ? a.Start : b.Start;
                        var oe = a.End < b.End ? a.End : b.End;
                        conflicts.Add(new SchedulerConflict(a.OccurrenceId, b.OccurrenceId, kv.Key.Length > 0 ? kv.Key : null, os, oe));
                        conflictCounts[a.OccurrenceId] = conflictCounts.GetValueOrDefault(a.OccurrenceId) + 1;
                        conflictCounts[b.OccurrenceId] = conflictCounts.GetValueOrDefault(b.OccurrenceId) + 1;
                    }
                }
            }
        }

        var annotated = new List<SchedulerEventOccurrence>(occurrences.Count);
        for (int i = 0; i < occurrences.Count; i++)
        {
            var occ = occurrences[i];
            int count = conflictCounts.GetValueOrDefault(occ.OccurrenceId);
            annotated.Add(count > 0 ? occ with { HasConflict = true, ConflictCount = count } : occ);
        }
        return (annotated, conflicts);
    }

    /// <summary>Packs overlapping occurrences into side-by-side column indices within each cluster.</summary>
    public static List<SchedulerClusterSlot> LayoutOverlapClusters(IReadOnlyList<SchedulerEventOccurrence> occurrences)
    {
        if (occurrences.Count == 0) return [];
        var sorted = new List<SchedulerEventOccurrence>(occurrences);
        sorted.Sort(static (a, b) =>
        {
            int cmp = a.Start.CompareTo(b.Start);
            return cmp != 0 ? cmp : b.End.CompareTo(a.End);
        });

        var result = new List<SchedulerClusterSlot>(sorted.Count);
        var cluster = new List<SchedulerEventOccurrence>();
        DateTimeOffset clusterEnd = DateTimeOffset.MinValue;

        void FlushCluster()
        {
            if (cluster.Count == 0) return;
            var colEnds = new List<DateTimeOffset>();
            var assigned = new int[cluster.Count];
            for (int i = 0; i < cluster.Count; i++)
            {
                var item = cluster[i];
                int placed = -1;
                for (int c = 0; c < colEnds.Count; c++)
                {
                    if (colEnds[c] <= item.Start)
                    {
                        colEnds[c] = item.End;
                        placed = c;
                        break;
                    }
                }
                if (placed < 0)
                {
                    placed = colEnds.Count;
                    colEnds.Add(item.End);
                }
                assigned[i] = placed;
            }
            int colCount = Math.Max(1, colEnds.Count);
            for (int i = 0; i < cluster.Count; i++)
            {
                result.Add(new SchedulerClusterSlot(cluster[i], assigned[i], colCount));
            }
            cluster.Clear();
        }

        for (int i = 0; i < sorted.Count; i++)
        {
            var occ = sorted[i];
            if (cluster.Count > 0 && occ.Start >= clusterEnd)
            {
                FlushCluster();
            }
            cluster.Add(occ);
            if (occ.End > clusterEnd) clusterEnd = occ.End;
        }
        FlushCluster();
        return result;
    }

    /// <summary>
    /// Applies a single-occurrence or series-wide edit to a recurring event list cleanly.
    /// For <see cref="SchedulerEditScope.Single"/>, adds the occurrence date to the master's
    /// <see cref="SchedulerRecurrenceRule.Exceptions"/> and inserts a detached override event.
    /// </summary>
    public static List<SchedulerEvent> ApplyOccurrenceEdit(
        IReadOnlyList<SchedulerEvent> events,
        SchedulerEventOccurrence occurrence,
        DateTimeOffset newStart,
        DateTimeOffset newEnd,
        string? newResourceId,
        SchedulerEditScope scope,
        string? detachedId = null)
    {
        var next = new List<SchedulerEvent>(events.Count + 1);
        var master = occurrence.SourceEvent;
        var deltaStart = newStart - occurrence.Start;
        var deltaEnd = newEnd - occurrence.End;

        if (!occurrence.IsRecurring || scope == SchedulerEditScope.Series)
        {
            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                if (string.Equals(ev.Id, master.Id, StringComparison.Ordinal))
                {
                    next.Add(ev with
                    {
                        Start = ev.Start + deltaStart,
                        End = ev.End + deltaEnd,
                        ResourceId = newResourceId,
                    });
                }
                else
                {
                    next.Add(ev);
                }
            }
            return next;
        }

        // Single-instance override: add exception to master + insert detached instance
        var exDate = DateOnly.FromDateTime(occurrence.OriginalOccurrenceStart.Date);
        for (int i = 0; i < events.Count; i++)
        {
            var ev = events[i];
            if (string.Equals(ev.Id, master.Id, StringComparison.Ordinal) && ev.Recurrence is { } rule)
            {
                var excList = rule.Exceptions is not null ? new List<DateOnly>(rule.Exceptions) : new List<DateOnly>(1);
                if (!excList.Contains(exDate)) excList.Add(exDate);
                next.Add(ev with { Recurrence = rule with { Exceptions = excList } });
            }
            else
            {
                next.Add(ev);
            }
        }
        next.Add(master with
        {
            Id = detachedId ?? PlanningParts.NextId("sched-ex"),
            SeriesId = master.Id,
            OriginalStart = occurrence.OriginalOccurrenceStart,
            Start = newStart,
            End = newEnd,
            ResourceId = newResourceId,
            Recurrence = null,
        });
        return next;
    }

    /// <summary>Computes the visible date window for any <see cref="SchedulerView"/>.</summary>
    public static (DateTimeOffset Start, DateTimeOffset End, List<DateOnly> Days) ComputeVisibleRange(
        DateOnly anchor,
        SchedulerView view,
        DayOfWeek weekStart = DayOfWeek.Monday)
    {
        var days = new List<DateOnly>();
        DateOnly start;
        switch (view)
        {
            case SchedulerView.Day:
            case SchedulerView.ResourceTimeline:
                start = anchor;
                days.Add(anchor);
                break;
            case SchedulerView.WorkWeek:
                start = StartOfWeek(anchor, DayOfWeek.Monday);
                for (int i = 0; i < 5; i++) days.Add(start.AddDays(i));
                break;
            case SchedulerView.Week:
                start = StartOfWeek(anchor, weekStart);
                for (int i = 0; i < 7; i++) days.Add(start.AddDays(i));
                break;
            case SchedulerView.Month:
                var firstOfMonth = new DateOnly(anchor.Year, anchor.Month, 1);
                start = StartOfWeek(firstOfMonth, weekStart);
                for (int i = 0; i < 42; i++) days.Add(start.AddDays(i));
                break;
            case SchedulerView.Agenda:
            default:
                start = anchor;
                for (int i = 0; i < 14; i++) days.Add(start.AddDays(i));
                break;
        }

        var rs = new DateTimeOffset(days[0].ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var re = new DateTimeOffset(days[^1].AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        return (rs, re, days);
    }

    private static DateOnly StartOfWeek(DateOnly date, DayOfWeek weekStart)
    {
        int diff = ((int)date.DayOfWeek - (int)weekStart + 7) % 7;
        return date.AddDays(-diff);
    }
}
