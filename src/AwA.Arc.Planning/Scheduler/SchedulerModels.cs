using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI;

namespace AwA.Arc.Planning;

/// <summary>Display mode supported by <see cref="Scheduler"/>.</summary>
public enum SchedulerView
{
    Day,
    WorkWeek,
    Week,
    Month,
    Agenda,
    ResourceTimeline,
}

/// <summary>Recurrence frequency matching RFC 5545 RRULE semantics.</summary>
public enum SchedulerRecurrenceFrequency
{
    Daily,
    Weekly,
    Monthly,
    Yearly,
}

/// <summary>Scope chosen when editing or deleting a recurring event occurrence.</summary>
public enum SchedulerEditScope
{
    Single,
    Series,
}

/// <summary>
/// RFC 5545 RRULE-style recurrence descriptor supporting frequency, interval, count/until,
/// weekday masks (<see cref="ByDay"/>), day-of-month (<see cref="ByMonthDay"/>), and excluded dates (<see cref="Exceptions"/>).
/// </summary>
public sealed record SchedulerRecurrenceRule(
    SchedulerRecurrenceFrequency Frequency,
    int Interval = 1,
    int? Count = null,
    DateTimeOffset? Until = null,
    IReadOnlyList<DayOfWeek>? ByDay = null,
    int? ByMonthDay = null,
    IReadOnlyList<DateOnly>? Exceptions = null)
{
    /// <summary>Formats this rule as an RFC 5545 RRULE string (without <c>RRULE:</c> prefix).</summary>
    public string ToRRuleString()
    {
        var sb = new StringBuilder(64);
        sb.Append("FREQ=").Append(Frequency switch
        {
            SchedulerRecurrenceFrequency.Daily => "DAILY",
            SchedulerRecurrenceFrequency.Weekly => "WEEKLY",
            SchedulerRecurrenceFrequency.Monthly => "MONTHLY",
            _ => "YEARLY",
        });

        int interval = Math.Max(1, Interval);
        if (interval > 1)
        {
            sb.Append(";INTERVAL=").Append(interval.ToString(CultureInfo.InvariantCulture));
        }
        if (Count is { } c && c > 0)
        {
            sb.Append(";COUNT=").Append(c.ToString(CultureInfo.InvariantCulture));
        }
        if (Until is { } u)
        {
            sb.Append(";UNTIL=").Append(u.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture));
        }
        if (ByDay is { Count: > 0 } days)
        {
            sb.Append(";BYDAY=");
            for (int i = 0; i < days.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(days[i] switch
                {
                    DayOfWeek.Monday => "MO",
                    DayOfWeek.Tuesday => "TU",
                    DayOfWeek.Wednesday => "WE",
                    DayOfWeek.Thursday => "TH",
                    DayOfWeek.Friday => "FR",
                    DayOfWeek.Saturday => "SA",
                    _ => "SU",
                });
            }
        }
        if (ByMonthDay is { } dom and >= 1 and <= 31)
        {
            sb.Append(";BYMONTHDAY=").Append(dom.ToString(CultureInfo.InvariantCulture));
        }
        return sb.ToString();
    }

    /// <summary>Parses an RRULE string (with or without leading <c>RRULE:</c>).</summary>
    public static SchedulerRecurrenceRule? ParseRRule(string? rrule, IReadOnlyList<DateOnly>? exceptions = null)
    {
        if (string.IsNullOrWhiteSpace(rrule)) return null;
        ReadOnlySpan<char> span = rrule.AsSpan().Trim();
        if (span.StartsWith("RRULE:", StringComparison.OrdinalIgnoreCase))
        {
            span = span.Slice(6);
        }

        SchedulerRecurrenceFrequency? freq = null;
        int interval = 1;
        int? count = null;
        DateTimeOffset? until = null;
        List<DayOfWeek>? byDay = null;
        int? byMonthDay = null;

        foreach (var partRange in span.Split(';'))
        {
            var part = span[partRange].Trim();
            int eq = part.IndexOf('=');
            if (eq <= 0) continue;
            var key = part.Slice(0, eq).Trim();
            var val = part.Slice(eq + 1).Trim();

            if (key.Equals("FREQ", StringComparison.OrdinalIgnoreCase))
            {
                if (val.Equals("DAILY", StringComparison.OrdinalIgnoreCase)) freq = SchedulerRecurrenceFrequency.Daily;
                else if (val.Equals("WEEKLY", StringComparison.OrdinalIgnoreCase)) freq = SchedulerRecurrenceFrequency.Weekly;
                else if (val.Equals("MONTHLY", StringComparison.OrdinalIgnoreCase)) freq = SchedulerRecurrenceFrequency.Monthly;
                else if (val.Equals("YEARLY", StringComparison.OrdinalIgnoreCase)) freq = SchedulerRecurrenceFrequency.Yearly;
            }
            else if (key.Equals("INTERVAL", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedInterval))
            {
                interval = Math.Max(1, parsedInterval);
            }
            else if (key.Equals("COUNT", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedCount))
            {
                count = Math.Max(1, parsedCount);
            }
            else if (key.Equals("UNTIL", StringComparison.OrdinalIgnoreCase))
            {
                if (DateTimeOffset.TryParseExact(val, "yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dtUtc))
                {
                    until = dtUtc;
                }
                else if (DateTimeOffset.TryParseExact(val, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dOnly))
                {
                    until = dOnly.AddDays(1).AddTicks(-1);
                }
            }
            else if (key.Equals("BYDAY", StringComparison.OrdinalIgnoreCase))
            {
                byDay = [];
                foreach (var dRange in val.Split(','))
                {
                    var dTok = val[dRange].Trim();
                    DayOfWeek? dow = dTok.Length >= 2 ? dTok.Slice(dTok.Length - 2).ToString().ToUpperInvariant() switch
                    {
                        "MO" => DayOfWeek.Monday,
                        "TU" => DayOfWeek.Tuesday,
                        "WE" => DayOfWeek.Wednesday,
                        "TH" => DayOfWeek.Thursday,
                        "FR" => DayOfWeek.Friday,
                        "SA" => DayOfWeek.Saturday,
                        "SU" => DayOfWeek.Sunday,
                        _ => null,
                    } : null;
                    if (dow is { } validDow && !byDay.Contains(validDow)) byDay.Add(validDow);
                }
            }
            else if (key.Equals("BYMONTHDAY", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedDom))
            {
                byMonthDay = Math.Clamp(parsedDom, 1, 31);
            }
        }

        if (freq is null) return null;
        return new SchedulerRecurrenceRule(freq.Value, interval, count, until, byDay, byMonthDay, exceptions);
    }
}

/// <summary>Room, person, or asset lane displayed in <see cref="SchedulerView.ResourceTimeline"/>.</summary>
public sealed record SchedulerResource(
    string Id,
    string Name,
    string? Group = null,
    Color? Color = null,
    int Capacity = 1);

/// <summary>Unified event model consumed across all <see cref="Scheduler"/> views.</summary>
public sealed record SchedulerEvent(
    string Id,
    string Title,
    DateTimeOffset Start,
    DateTimeOffset End,
    bool IsAllDay = false,
    string? ResourceId = null,
    Color? Color = null,
    string? Description = null,
    string? Location = null,
    SchedulerRecurrenceRule? Recurrence = null,
    string? SeriesId = null,
    DateTimeOffset? OriginalStart = null,
    bool ReadOnly = false,
    object? Metadata = null);

/// <summary>Concrete expanded occurrence rendered inside a date range.</summary>
public sealed record SchedulerEventOccurrence(
    SchedulerEvent SourceEvent,
    string OccurrenceId,
    DateTimeOffset Start,
    DateTimeOffset End,
    bool IsRecurring,
    DateTimeOffset OriginalOccurrenceStart,
    bool HasConflict = false,
    int ConflictCount = 0);

/// <summary>Detected overlap conflict between two concurrent occurrences.</summary>
public sealed record SchedulerConflict(
    string OccurrenceAId,
    string OccurrenceBId,
    string? ResourceId,
    DateTimeOffset OverlapStart,
    DateTimeOffset OverlapEnd);

/// <summary>Cluster layout assignment for overlapping timed events.</summary>
public readonly record struct SchedulerClusterSlot(
    SchedulerEventOccurrence Occurrence,
    int ColumnIndex,
    int ColumnCount);

/// <summary>Payload emitted when an event is moved or resized (including cross-resource drag and single vs series edit).</summary>
public sealed record SchedulerEventChangeEvent(
    SchedulerEvent SourceEvent,
    SchedulerEventOccurrence Occurrence,
    DateTimeOffset NewStart,
    DateTimeOffset NewEnd,
    string? NewResourceId,
    SchedulerEditScope Scope,
    string ChangeKind);
