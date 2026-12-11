using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>One cell of an uptime bar: a day of the window, real or padded.</summary>
internal readonly record struct ProviderStatusDayCell(
    DateOnly Date,
    string? DateLabel,
    double? Uptime,
    ProviderStatusHealth? Health,
    string? Note,
    int IncidentCount = 0,
    string? IncidentDuration = null)
{
    /// <summary>True when the day has no data (padding, a gap or a null uptime without a health).</summary>
    public bool IsEmpty => Health is null;

    /// <summary>Formats the day's date heading ("Today", custom DateLabel, or formatted Date).</summary>
    public string FormatDate(bool isToday, ProviderStatusLabels labels)
    {
        if (DateLabel is { Length: > 0 } custom && Date == default)
        {
            return custom;
        }
        if (isToday)
        {
            return labels.Today;
        }
        if (Date != default)
        {
            return labels.Date(Date);
        }
        return DateLabel ?? string.Empty;
    }
}

/// <summary>
/// Pure rules of <see cref="ProviderStatus"/> (1:1 port of official <c>TKCode.Arc.ProviderStatusFormat</c>):
/// the 30/90-day window, derived health, uptime averages, counts, and incident update ordering.
/// </summary>
internal static class ProviderStatusFormat
{
    /// <summary>Default number of days the uptime bar shows.</summary>
    public const int WindowDays = 30;

    /// <summary>Extended window length for 90-day uptime history.</summary>
    public const int ExtendedWindowDays = 90;

    /// <summary>Below this uptime a day is degraded.</summary>
    public const double DegradedBelow = 99.9;

    /// <summary>Below this uptime a day is an outage.</summary>
    public const double OutageBelow = 99.0;

    /// <summary>A day's health: its own, or derived from its uptime; null when it has neither.</summary>
    public static ProviderStatusHealth? HealthOf(ProviderStatusDay day)
    {
        if (day.Health is { } health)
        {
            return health;
        }
        if (day.Uptime is not { } uptime || !double.IsFinite(uptime))
        {
            return null;
        }
        return uptime < OutageBelow ? ProviderStatusHealth.Outage
            : uptime < DegradedBelow ? ProviderStatusHealth.Degraded
            : ProviderStatusHealth.Operational;
    }

    /// <summary>
    /// The <paramref name="windowDays"/> days ending on the last day of <paramref name="days"/> (or on
    /// <paramref name="today"/> without days), oldest first. A date with no entry is No data, so short or gappy
    /// histories still fill the bar. Also supports legacy label-only days where <see cref="ProviderStatusDay.Date"/>
    /// is unset (<c>default</c>).
    /// </summary>
    public static ProviderStatusDayCell[] Window(IReadOnlyList<ProviderStatusDay>? days, DateOnly today, int windowDays = WindowDays)
    {
        int count = Math.Clamp(windowDays, 7, 180);
        var cells = new ProviderStatusDayCell[count];

        bool hasExplicitDates = false;
        if (days is { Count: > 0 })
        {
            for (int i = 0; i < days.Count; i++)
            {
                if (days[i].Date != default)
                {
                    hasExplicitDates = true;
                    break;
                }
            }
        }

        if (days is { Count: > 0 } && !hasExplicitDates)
        {
            // Legacy AwA.Arc label-only days (e.g. "Day 1" .. "Day 30"): align tail to window end.
            int take = Math.Min(count, days.Count);
            int pad = count - take;
            int srcStart = days.Count - take;
            for (int i = 0; i < pad; i++)
            {
                cells[i] = new ProviderStatusDayCell(default, null, null, null, null);
            }
            for (int i = 0; i < take; i++)
            {
                var d = days[srcStart + i];
                double? u = d.Uptime is { } uv && double.IsFinite(uv) ? Math.Clamp(uv, 0.0, 100.0) : null;
                cells[pad + i] = new ProviderStatusDayCell(
                    default,
                    d.DateLabel,
                    u,
                    HealthOf(d),
                    d.Note,
                    d.IncidentCount,
                    d.IncidentDuration);
            }
            return cells;
        }

        var last = today;
        if (days is { Count: > 0 } && days[^1].Date != default)
        {
            last = days[^1].Date;
        }
        if (last < DateOnly.MinValue.AddDays(count))
        {
            last = DateOnly.MinValue.AddDays(count);
        }
        var first = last.AddDays(-(count - 1));
        var byDate = new Dictionary<DateOnly, ProviderStatusDay>(count);
        if (days is not null)
        {
            for (int i = Math.Max(0, days.Count - count * 2); i < days.Count; i++)
            {
                var day = days[i];
                if (day.Date >= first && day.Date <= last)
                {
                    byDate[day.Date] = day;
                }
            }
        }
        for (int i = 0; i < count; i++)
        {
            var date = first.AddDays(i);
            cells[i] = byDate.TryGetValue(date, out var day)
                ? new ProviderStatusDayCell(
                    date,
                    day.DateLabel,
                    day.Uptime is { } u && double.IsFinite(u) ? Math.Clamp(u, 0.0, 100.0) : null,
                    HealthOf(day),
                    day.Note,
                    day.IncidentCount,
                    day.IncidentDuration)
                : new ProviderStatusDayCell(date, null, null, null, null);
        }
        return cells;
    }

    /// <summary>The mean uptime of the days with data, or null when none has any.</summary>
    public static double? Average(ProviderStatusDayCell[] cells)
    {
        double sum = 0.0;
        int count = 0;
        for (int i = 0; i < cells.Length; i++)
        {
            if (cells[i].Uptime is { } uptime)
            {
                sum += uptime;
                count++;
            }
        }
        return count == 0 ? null : sum / count;
    }

    /// <summary>How many days of the window are degraded and how many are outages.</summary>
    public static (int Degraded, int Outage) Counts(ProviderStatusDayCell[] cells)
    {
        int degraded = 0;
        int outage = 0;
        for (int i = 0; i < cells.Length; i++)
        {
            var h = cells[i].Health;
            if (h == ProviderStatusHealth.Degraded)
            {
                degraded++;
            }
            else if (h == ProviderStatusHealth.Outage)
            {
                outage++;
            }
        }
        return (degraded, outage);
    }

    /// <summary>How many providers are operational, degraded and failing.</summary>
    public static (int Operational, int Degraded, int Outage) Health(IReadOnlyList<ProviderStatusItem> providers)
    {
        int operational = 0;
        int degraded = 0;
        int outage = 0;
        for (int i = 0; i < providers.Count; i++)
        {
            switch (providers[i].Health)
            {
                case ProviderStatusHealth.Degraded:
                    degraded++;
                    break;
                case ProviderStatusHealth.Outage:
                    outage++;
                    break;
                default:
                    operational++;
                    break;
            }
        }
        return (operational, degraded, outage);
    }

    /// <summary>
    /// The updates newest first: by time when both have one, otherwise by stage (Resolved last posted), then the later one
    /// in the list first.
    /// </summary>
    public static List<ProviderStatusUpdate> Newest(ProviderStatusIncident incident)
    {
        var updates = incident.Updates;
        var indexed = new List<(ProviderStatusUpdate Update, int Index)>(updates.Count);
        for (int i = 0; i < updates.Count; i++)
        {
            indexed.Add((updates[i], i));
        }
        indexed.Sort(static (a, b) =>
        {
            if (a.Update.At is { } at && b.Update.At is { } bt && at != bt)
            {
                return bt.CompareTo(at);
            }
            if (a.Update.Stage != b.Update.Stage)
            {
                return b.Update.Stage.CompareTo(a.Update.Stage);
            }
            return b.Index.CompareTo(a.Index);
        });
        var result = new List<ProviderStatusUpdate>(indexed.Count);
        for (int i = 0; i < indexed.Count; i++)
        {
            result.Add(indexed[i].Update);
        }
        return result;
    }

    /// <summary>Whether the incident's newest update says it is over.</summary>
    public static bool IsResolved(ProviderStatusIncident incident)
    {
        var newest = Newest(incident);
        return newest.Count > 0 && newest[0].Stage == ProviderStatusStage.Resolved;
    }

    /// <summary>The time shown for an update: its preformatted text, its time, or nothing.</summary>
    public static string TimeOf(ProviderStatusUpdate update, ProviderStatusLabels labels) =>
        !string.IsNullOrEmpty(update.AtText)
            ? update.AtText
            : (update.At is { } at ? labels.Time(at) : string.Empty);

    /// <summary>The latency text of a provider.</summary>
    public static string Latency(double? ms, ProviderStatusLabels labels) =>
        ms is { } value && double.IsFinite(value) && value >= 0.0 ? labels.Latency(value) : labels.Missing;

    /// <summary>The window uptime text.</summary>
    public static string Uptime(double? percent, ProviderStatusLabels labels) =>
        percent is { } value ? labels.Percent(value) : labels.Missing;

    /// <summary>The first letter of a name for its monogram.</summary>
    public static string Monogram(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (char.IsLetterOrDigit(c))
            {
                return char.ToUpperInvariant(c).ToString();
            }
        }
        return name.Trim()[..1];
    }
}
