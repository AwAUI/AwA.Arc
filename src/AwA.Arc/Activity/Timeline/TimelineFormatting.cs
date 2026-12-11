using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc;

/// <summary>A relative time label: short form shown ("Now", "9m", "2h") and long form read aloud.</summary>
public readonly record struct TimelineRelativeTime(string Short, string Long);

/// <summary>A grouped day bucket of timeline events.</summary>
internal readonly record struct TimelineDayGroup(
    DateOnly Day,
    string Label,
    IReadOnlyList<TimelineEvent> Events);

/// <summary>
/// 1:1 port of TKCode.Arc <c>ActivityTime</c> and day-grouping engine: relative/absolute timestamps,
/// calendar day labels ("Today", "Yesterday", "Monday, October 19"), newest-first sorting, and category extraction.
/// </summary>
public static class TimelineFormatting
{
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>Arc's default locale (en-US).</summary>
    public static CultureInfo DefaultCulture => s_enUs;

    /// <summary>Converts <paramref name="at"/> into <paramref name="zone"/>.</summary>
    public static DateTimeOffset InZone(DateTimeOffset at, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(at, zone);

    /// <summary>The calendar day of <paramref name="at"/> in <paramref name="zone"/>.</summary>
    public static DateOnly DayOf(DateTimeOffset at, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(InZone(at, zone).DateTime);

    /// <summary>
    /// Official TKCode.Arc relative label: under 1m -&gt; "Now" / "just now", under 1h -&gt; "9m" / "9 minutes ago",
    /// else "2h" / "2 hours ago". Future timestamps clamp to "Now".
    /// </summary>
    public static TimelineRelativeTime Relative(DateTimeOffset at, DateTimeOffset now)
    {
        long minutes = (long)Math.Max(0, Math.Floor((now - at).TotalMinutes));
        if (minutes < 1)
        {
            return new TimelineRelativeTime("Now", "just now");
        }
        if (minutes < 60)
        {
            return new TimelineRelativeTime($"{minutes}m", $"{minutes} {(minutes == 1 ? "minute" : "minutes")} ago");
        }
        long hours = minutes / 60;
        return new TimelineRelativeTime($"{hours}h", $"{hours} {(hours == 1 ? "hour" : "hours")} ago");
    }

    /// <summary>Clock time ("9:41 AM" in en-US).</summary>
    public static string Clock(DateTimeOffset at, TimeZoneInfo zone, CultureInfo? culture = null)
    {
        culture ??= s_enUs;
        return InZone(at, zone).ToString(culture.DateTimeFormat.ShortTimePattern, culture);
    }

    /// <summary>Weekday, month and day ("Monday, October 20").</summary>
    public static string WeekdayMonthDay(DateTimeOffset at, TimeZoneInfo zone, CultureInfo? culture = null)
    {
        culture ??= s_enUs;
        var local = InZone(at, zone);
        return $"{local.ToString("dddd", culture)}, {local.ToString(culture.DateTimeFormat.MonthDayPattern, culture)}";
    }

    /// <summary>Full date and time ("Monday, October 20, 9:41 AM").</summary>
    public static string Full(DateTimeOffset at, TimeZoneInfo zone, CultureInfo? culture = null) =>
        $"{WeekdayMonthDay(at, zone, culture)}, {Clock(at, zone, culture)}";

    /// <summary>Arc day heading: "Today", "Yesterday", or "Monday, October 19".</summary>
    public static string FormatDayLabel(
        DateOnly day,
        DateTimeOffset newestInDay,
        DateOnly today,
        DateOnly yesterday,
        TimeZoneInfo zone,
        CultureInfo? culture = null)
    {
        if (day == today)
        {
            return "Today";
        }
        if (day == yesterday)
        {
            return "Yesterday";
        }
        return WeekdayMonthDay(newestInDay, zone, culture);
    }

    /// <summary>
    /// Formats both the visible time column label and the full accessible/tooltip timestamp.
    /// Matches TKCode.Arc: within 12 hours today uses relative ("Now", "9m", "2h"), otherwise clock time.
    /// </summary>
    public static (string Label, string Full) FormatTimeLabels(
        DateTimeOffset at,
        DateOnly eventDay,
        DateOnly today,
        DateTimeOffset now,
        TimeZoneInfo zone,
        CultureInfo? culture,
        TimelineTimestampFormat format)
    {
        string clock = Clock(at, zone, culture);
        string full = $"{WeekdayMonthDay(at, zone, culture)}, {clock}";
        bool recentToday = eventDay == today && (now - at) < TimeSpan.FromHours(12);

        return format switch
        {
            TimelineTimestampFormat.Absolute => (clock, full),
            TimelineTimestampFormat.Both => recentToday
                ? ($"{Relative(at, now).Short} · {clock}", $"{Relative(at, now).Long}, {full}")
                : (clock, full),
            _ => recentToday
                ? (Relative(at, now).Short, $"{Relative(at, now).Long}, {full}")
                : (clock, full),
        };
    }

    /// <summary>Extracts up to 2 uppercase initials from an actor name.</summary>
    public static string ExtractInitials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }
        ReadOnlySpan<char> span = name.AsSpan().Trim();
        char first = char.ToUpperInvariant(span[0]);
        int lastSpace = span.LastIndexOf(' ');
        if (lastSpace > 0 && lastSpace + 1 < span.Length)
        {
            char second = char.ToUpperInvariant(span[lastSpace + 1]);
            return string.Create(2, (first, second), static (dst, state) =>
            {
                dst[0] = state.first;
                dst[1] = state.second;
            });
        }
        return first.ToString();
    }

    /// <summary>Extracts distinct non-empty category names in stable order of first appearance.</summary>
    public static IReadOnlyList<string> ExtractCategories(IReadOnlyList<TimelineEvent> events)
    {
        if (events.Count == 0)
        {
            return Array.Empty<string>();
        }
        List<string>? result = null;
        HashSet<string>? seen = null;
        for (int i = 0; i < events.Count; i++)
        {
            string? cat = events[i].Category;
            if (string.IsNullOrWhiteSpace(cat))
            {
                continue;
            }
            seen ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (seen.Add(cat))
            {
                result ??= new List<string>(4);
                result.Add(cat);
            }
        }
        return result ?? (IReadOnlyList<string>)Array.Empty<string>();
    }

    /// <summary>
    /// Filters by optional category, sorts newest-first (when <paramref name="sortNewestFirst"/> is true),
    /// and optionally partitions into calendar-day groups.
    /// </summary>
    internal static List<TimelineDayGroup> BuildGroups(
        IReadOnlyList<TimelineEvent> source,
        string? selectedCategory,
        bool sortNewestFirst,
        bool groupByDay,
        DateTimeOffset now,
        TimeZoneInfo zone,
        CultureInfo culture)
    {
        var filtered = new List<(TimelineEvent Item, int Index)>(source.Count);
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        bool filterCat = !string.IsNullOrWhiteSpace(selectedCategory);

        for (int i = 0; i < source.Count; i++)
        {
            var ev = source[i];
            if (ev is null)
            {
                continue;
            }
            string id = string.IsNullOrEmpty(ev.Id) ? $"__row_{i}" : ev.Id;
            if (!seenIds.Add(id))
            {
                continue;
            }
            if (filterCat && !string.Equals(ev.Category, selectedCategory, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            filtered.Add((ev, i));
        }

        if (filtered.Count == 0)
        {
            return new List<TimelineDayGroup>(0);
        }

        if (sortNewestFirst)
        {
            filtered.Sort(static (a, b) =>
            {
                int byTime = b.Item.At.CompareTo(a.Item.At);
                return byTime != 0 ? byTime : a.Index.CompareTo(b.Index);
            });
        }

        if (!groupByDay)
        {
            var flat = new List<TimelineEvent>(filtered.Count);
            for (int i = 0; i < filtered.Count; i++)
            {
                flat.Add(filtered[i].Item);
            }
            return new List<TimelineDayGroup>(1)
            {
                new(default, string.Empty, flat),
            };
        }

        DateOnly today = DayOf(now, zone);
        DateOnly yesterday = DayOf(now.AddHours(-24), zone);
        var groups = new List<TimelineDayGroup>(4);
        DateOnly currentDay = default;
        DateTimeOffset newestInDay = default;
        List<TimelineEvent>? currentBucket = null;

        for (int i = 0; i < filtered.Count; i++)
        {
            var ev = filtered[i].Item;
            DateOnly evDay = DayOf(ev.At, zone);
            if (currentBucket is null || evDay != currentDay)
            {
                if (currentBucket is not null)
                {
                    groups.Add(new TimelineDayGroup(
                        currentDay,
                        FormatDayLabel(currentDay, newestInDay, today, yesterday, zone, culture),
                        currentBucket));
                }
                currentDay = evDay;
                newestInDay = ev.At;
                currentBucket = new List<TimelineEvent>(4);
            }
            currentBucket.Add(ev);
        }

        if (currentBucket is not null)
        {
            groups.Add(new TimelineDayGroup(
                currentDay,
                FormatDayLabel(currentDay, newestInDay, today, yesterday, zone, culture),
                currentBucket));
        }

        return groups;
    }
}
