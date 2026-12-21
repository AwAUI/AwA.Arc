using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="ProviderStatus"/> shows or says, in English by default (1:1 port of official
/// <c>TKCode.Arc.ProviderStatusLabels</c>). Replace the whole object to localize or reword; numbers, dates and
/// sentences that carry values are format functions.
/// </summary>
public sealed class ProviderStatusLabels
{
    /// <summary>The English defaults.</summary>
    public static ProviderStatusLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ProviderStatusLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ProviderStatusLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ProviderStatusLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        var labels = new ProviderStatusLabels
        {
            Operational = ArcLocalization.Text(localization, "arc.ProviderStatus.Operational", d.Operational),
            Degraded = ArcLocalization.Text(localization, "arc.ProviderStatus.Degraded", d.Degraded),
            Outage = ArcLocalization.Text(localization, "arc.ProviderStatus.Outage", d.Outage),
            NoData = ArcLocalization.Text(localization, "arc.ProviderStatus.NoData", d.NoData),
            Today = ArcLocalization.Text(localization, "arc.ProviderStatus.Today", d.Today),
            Investigating = ArcLocalization.Text(localization, "arc.ProviderStatus.Investigating", d.Investigating),
            Identified = ArcLocalization.Text(localization, "arc.ProviderStatus.Identified", d.Identified),
            Monitoring = ArcLocalization.Text(localization, "arc.ProviderStatus.Monitoring", d.Monitoring),
            Resolved = ArcLocalization.Text(localization, "arc.ProviderStatus.Resolved", d.Resolved),
            ProviderColumn = ArcLocalization.Text(localization, "arc.ProviderStatus.ProviderColumn", d.ProviderColumn),
            StatusColumn = ArcLocalization.Text(localization, "arc.ProviderStatus.StatusColumn", d.StatusColumn),
            LatencyColumn = ArcLocalization.Text(localization, "arc.ProviderStatus.LatencyColumn", d.LatencyColumn),
            HistoryColumn = ArcLocalization.Text(localization, "arc.ProviderStatus.HistoryColumn", d.HistoryColumn),
            UptimeColumn = ArcLocalization.Text(localization, "arc.ProviderStatus.UptimeColumn", d.UptimeColumn),
            HistoryColumnForDays = days => days == ProviderStatusFormat.WindowDays
                ? ArcLocalization.Text(localization, "arc.ProviderStatus.HistoryColumn", d.HistoryColumn)
                : ArcLocalization.Text(localization, "arc.ProviderStatus.HistoryColumnDays", "Last {0} days", days),
            Summary = (operational, degraded, outage) =>
            {
                if (degraded == 0 && outage == 0)
                {
                    return operational == 1
                        ? ArcLocalization.Text(localization, "arc.ProviderStatus.Operational", d.Operational)
                        : ArcLocalization.Text(localization, "arc.ProviderStatus.SummaryAllOperational", "All systems operational");
                }
                var parts = new List<string>(3);
                if (outage > 0)
                {
                    parts.Add(outage == 1
                        ? ArcLocalization.Text(localization, "arc.ProviderStatus.SummaryOutageOne", "1 outage")
                        : ArcLocalization.Text(localization, "arc.ProviderStatus.SummaryOutages", "{0} outages", outage));
                }
                if (degraded > 0)
                {
                    parts.Add(ArcLocalization.Text(localization, "arc.ProviderStatus.SummaryDegraded", "{0} degraded", degraded));
                }
                if (operational > 0)
                {
                    parts.Add(ArcLocalization.Text(
                        localization, "arc.ProviderStatus.SummaryOperational", "{0} operational", operational));
                }
                return string.Join(
                    ArcLocalization.Text(localization, "arc.ProviderStatus.SummarySeparator", " · "), parts);
            },
            NextCheck = seconds => ArcLocalization.Text(
                localization, "arc.ProviderStatus.NextCheck", "Next check in {0}s", seconds),
            NextCheckShort = seconds => ArcLocalization.Text(
                localization, "arc.ProviderStatus.NextCheckShort", "{0}s", seconds),
            RetryIn = seconds => ArcLocalization.Text(
                localization, "arc.ProviderStatus.RetryIn", "Retry in {0}s", seconds),
            Checking = ArcLocalization.Text(localization, "arc.ProviderStatus.Checking", d.Checking),
            CheckNow = ArcLocalization.Text(localization, "arc.ProviderStatus.CheckNow", d.CheckNow),
            Retry = ArcLocalization.Text(localization, "arc.ProviderStatus.Retry", d.Retry),
            Checked = summary => ArcLocalization.Text(
                localization, "arc.ProviderStatus.Checked", "Checked. {0}.", summary),
            RefreshFailed = ArcLocalization.Text(localization, "arc.ProviderStatus.RefreshFailed", d.RefreshFailed),
            StatusPage = ArcLocalization.Text(localization, "arc.ProviderStatus.StatusPage", d.StatusPage),
            Simulated = ArcLocalization.Text(localization, "arc.ProviderStatus.Simulated", d.Simulated),
            SampleFootnote = ArcLocalization.Text(localization, "arc.ProviderStatus.SampleFootnote", d.SampleFootnote),
            NoProviders = ArcLocalization.Text(localization, "arc.ProviderStatus.NoProviders", d.NoProviders),
            Loading = ArcLocalization.Text(localization, "arc.ProviderStatus.Loading", d.Loading),
            Latency = ms => ms < 1000.0
                ? ArcLocalization.Text(
                    localization, "arc.ProviderStatus.LatencyMs", "{0} ms",
                    Math.Round(ms).ToString("0", CultureInfo.InvariantCulture))
                : ArcLocalization.Text(
                    localization, "arc.ProviderStatus.LatencySeconds", "{0} s",
                    (ms / 1000.0).ToString("0.00", CultureInfo.InvariantCulture)),
            LatencyNarrow = latency => ArcLocalization.Text(
                localization, "arc.ProviderStatus.LatencyNarrow", "p50 {0}", latency),
            Missing = ArcLocalization.Text(localization, "arc.ProviderStatus.Missing", d.Missing),
            Percent = value => value >= 100.0
                ? ArcLocalization.Text(localization, "arc.ProviderStatus.PercentFull", "100%")
                : ArcLocalization.Text(
                    localization, "arc.ProviderStatus.Percent", "{0}%",
                    (Math.Floor(value * 100.0) / 100.0).ToString("0.00", CultureInfo.InvariantCulture)),
            DayUptime = percent => ArcLocalization.Text(
                localization, "arc.ProviderStatus.DayUptime", "{0} uptime", percent),
            DayIncidents = (count, duration) =>
            {
                if (count <= 0 && string.IsNullOrWhiteSpace(duration))
                {
                    return string.Empty;
                }
                if (count <= 0)
                {
                    return duration!;
                }
                string countText = count == 1
                    ? ArcLocalization.Text(localization, "arc.ProviderStatus.DayIncidentsOne", "1 incident")
                    : ArcLocalization.Text(localization, "arc.ProviderStatus.DayIncidents", "{0} incidents", count);
                return string.IsNullOrWhiteSpace(duration)
                    ? countText
                    : ArcLocalization.Text(
                        localization, "arc.ProviderStatus.DayIncidentsWithDuration", "{0} · {1}", countText, duration);
            },
            Date = date => date.ToString(
                ArcLocalization.Text(localization, "arc.ProviderStatus.Date", "MMM d"), CultureInfo.InvariantCulture),
            Time = at => ArcLocalization.Text(
                localization, "arc.ProviderStatus.Time", "{0} UTC",
                at.UtcDateTime.ToString("HH:mm", CultureInfo.InvariantCulture)),
            BarName = (name, uptime, degraded, outage) =>
                FormatBarName(localization, name, uptime, degraded, outage, ProviderStatusFormat.WindowDays),
            Day = (date, health, uptime, note) => string.IsNullOrEmpty(note)
                ? ArcLocalization.Text(localization, "arc.ProviderStatus.Day", "{0}: {1}, {2}", date, health, uptime)
                : ArcLocalization.Text(
                    localization, "arc.ProviderStatus.DayWithNote", "{0}: {1}, {2}. {3}", date, health, uptime, note),
            IncidentRow = (name, health, title) => ArcLocalization.Text(
                localization, "arc.ProviderStatus.IncidentRow", "{0}, {1}, {2}", name, health, title),
            Updates = ArcLocalization.Text(localization, "arc.ProviderStatus.Updates", d.Updates),
        };
        labels._barNameForDays = (name, uptime, degraded, outage, days) =>
            FormatBarName(localization, name, uptime, degraded, outage, days);
        return labels;
    }

    private Func<string, string, int, int, int, string>? _barNameForDays;

    private static string FormatBarName(
        LocalizationManager localization,
        string name,
        string uptime,
        int degraded,
        int outage,
        int days)
    {
        string text = days == ProviderStatusFormat.WindowDays
            ? ArcLocalization.Text(
                localization, "arc.ProviderStatus.BarName", "{0}, last 30 days: {1} uptime", name, uptime)
            : ArcLocalization.Text(
                localization, "arc.ProviderStatus.BarNameDays", "{0}, last {1} days: {2} uptime", name, days, uptime);
        if (degraded > 0)
        {
            text += degraded == 1
                ? ArcLocalization.Text(localization, "arc.ProviderStatus.BarNameDegradedOne", ", 1 degraded day")
                : ArcLocalization.Text(
                    localization, "arc.ProviderStatus.BarNameDegraded", ", {0} degraded days", degraded);
        }
        if (outage > 0)
        {
            text += outage == 1
                ? ArcLocalization.Text(localization, "arc.ProviderStatus.BarNameOutageOne", ", 1 day with an outage")
                : ArcLocalization.Text(
                    localization, "arc.ProviderStatus.BarNameOutage", ", {0} days with an outage", outage);
        }
        return text + ArcLocalization.Text(
            localization, "arc.ProviderStatus.BarNameHint", ". Use the arrow keys to read each day.");
    }

    /// <summary>The health label of a working provider.</summary>
    public string Operational { get; init; } = "Operational";

    /// <summary>The health label of a slow or partly failing provider.</summary>
    public string Degraded { get; init; } = "Degraded";

    /// <summary>The health label of a failing provider.</summary>
    public string Outage { get; init; } = "Outage";

    /// <summary>A day without data.</summary>
    public string NoData { get; init; } = "No data";

    /// <summary>The last day of the bar.</summary>
    public string Today { get; init; } = "Today";

    /// <summary>The incident stage "Investigating".</summary>
    public string Investigating { get; init; } = "Investigating";

    /// <summary>The incident stage "Identified".</summary>
    public string Identified { get; init; } = "Identified";

    /// <summary>The incident stage "Monitoring".</summary>
    public string Monitoring { get; init; } = "Monitoring";

    /// <summary>The incident stage "Resolved".</summary>
    public string Resolved { get; init; } = "Resolved";

    /// <summary>The column over the names (wide cards).</summary>
    public string ProviderColumn { get; init; } = "Provider";

    /// <summary>The column over the health labels.</summary>
    public string StatusColumn { get; init; } = "Status";

    /// <summary>The column over the median latency.</summary>
    public string LatencyColumn { get; init; } = "p50";

    /// <summary>The column over the uptime bars (default 30 days).</summary>
    public string HistoryColumn { get; init; } = "Last 30 days";

    /// <summary>Formats the history column header for custom window lengths (e.g. 30 or 90 days).</summary>
    public Func<int, string>? HistoryColumnForDays { get; init; }

    /// <summary>The column over the uptime percentage.</summary>
    public string UptimeColumn { get; init; } = "Uptime";

    /// <summary>The header's summary from the counts of operational, degraded and failing providers.</summary>
    public Func<int, int, int, string> Summary { get; init; } = static (operational, degraded, outage) =>
    {
        if (degraded == 0 && outage == 0)
        {
            return operational == 1 ? "Operational" : "All systems operational";
        }
        var parts = new List<string>(3);
        if (outage > 0)
        {
            parts.Add(outage == 1 ? "1 outage" : FormattableString.Invariant($"{outage} outages"));
        }
        if (degraded > 0)
        {
            parts.Add(FormattableString.Invariant($"{degraded} degraded"));
        }
        if (operational > 0)
        {
            parts.Add(FormattableString.Invariant($"{operational} operational"));
        }
        return string.Join(" · ", parts);
    };

    /// <summary>The countdown beside the ring, from the seconds left ("Next check in 6s").</summary>
    public Func<int, string> NextCheck { get; init; } = static seconds => FormattableString.Invariant($"Next check in {seconds}s");

    /// <summary>The countdown on narrow cards ("6s").</summary>
    public Func<int, string> NextCheckShort { get; init; } = static seconds => FormattableString.Invariant($"{seconds}s");

    /// <summary>The countdown after a failed check ("Retry in 6s").</summary>
    public Func<int, string> RetryIn { get; init; } = static seconds => FormattableString.Invariant($"Retry in {seconds}s");

    /// <summary>The label while a check runs.</summary>
    public string Checking { get; init; } = "Checking";

    /// <summary>The refresh button's name.</summary>
    public string CheckNow { get; init; } = "Check now";

    /// <summary>The refresh button's name after a failed check.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>Said after a successful check, from the new summary.</summary>
    public Func<string, string> Checked { get; init; } = static summary => $"Checked. {summary}.";

    /// <summary>Shown when a check fails with an exception that has no message.</summary>
    public string RefreshFailed { get; init; } = "Couldn’t reach the status feeds. Showing the last results.";

    /// <summary>The link at the end of an open incident.</summary>
    public string StatusPage { get; init; } = "Status page";

    /// <summary>Said when a simulation stands in for a real action, such as opening a status page.</summary>
    public string Simulated { get; init; } = "Simulated, no requests were sent";

    /// <summary>The footnote while a simulation plays and no <see cref="ProviderStatus.Footnote"/> is set.</summary>
    public string SampleFootnote { get; init; } = "Sample data from a simulation, not live status.";

    /// <summary>The header's summary while the card has no providers.</summary>
    public string NoProviders { get; init; } = "No providers";

    /// <summary>The name of the skeleton shown while loading.</summary>
    public string Loading { get; init; } = "Loading providers";

    /// <summary>The median latency: "412 ms" under a second, "1.92 s" from a second.</summary>
    public Func<double, string> Latency { get; init; } = static ms => ms < 1000.0
        ? Math.Round(ms).ToString("0", CultureInfo.InvariantCulture) + " ms"
        : (ms / 1000.0).ToString("0.00", CultureInfo.InvariantCulture) + " s";

    /// <summary>The latency on narrow cards, where it sits under the name ("p50 412 ms").</summary>
    public Func<string, string> LatencyNarrow { get; init; } = static latency => "p50 " + latency;

    /// <summary>Shown for a missing latency or uptime.</summary>
    public string Missing { get; init; } = "–";

    /// <summary>An uptime percentage: "99.61%", "100%".</summary>
    public Func<double, string> Percent { get; init; } = static value => value >= 100.0
        ? "100%"
        : (Math.Floor(value * 100.0) / 100.0).ToString("0.00", CultureInfo.InvariantCulture) + "%";

    /// <summary>A day's uptime in its tooltip ("99.94% uptime").</summary>
    public Func<string, string> DayUptime { get; init; } = static percent => percent + " uptime";

    /// <summary>Optional day tooltip incident summary ("1 incident · 38 min").</summary>
    public Func<int, string?, string> DayIncidents { get; init; } = static (count, duration) =>
    {
        if (count <= 0 && string.IsNullOrWhiteSpace(duration))
        {
            return string.Empty;
        }
        if (count <= 0)
        {
            return duration!;
        }
        string countText = count == 1 ? "1 incident" : FormattableString.Invariant($"{count} incidents");
        return string.IsNullOrWhiteSpace(duration) ? countText : $"{countText} · {duration}";
    };

    /// <summary>A day's date: "Oct 28".</summary>
    public Func<DateOnly, string> Date { get; init; } = static date => date.ToString("MMM d", CultureInfo.InvariantCulture);

    /// <summary>An update's time from <see cref="ProviderStatusUpdate.At"/>: "14:32 UTC".</summary>
    public Func<DateTimeOffset, string> Time { get; init; } = static at => at.UtcDateTime.ToString("HH:mm", CultureInfo.InvariantCulture) + " UTC";

    /// <summary>
    /// The uptime bar's name, from the provider, its uptime (already formatted, or <see cref="Missing"/>) and the
    /// counts of degraded and failing days.
    /// </summary>
    public Func<string, string, int, int, string> BarName { get; init; } = static (name, uptime, degraded, outage) =>
    {
        var text = $"{name}, last 30 days: {uptime} uptime";
        if (degraded > 0)
        {
            text += degraded == 1 ? ", 1 degraded day" : FormattableString.Invariant($", {degraded} degraded days");
        }
        if (outage > 0)
        {
            text += outage == 1 ? ", 1 day with an outage" : FormattableString.Invariant($", {outage} days with an outage");
        }
        return text + ". Use the arrow keys to read each day.";
    };

    /// <summary>What a day says to a screen reader, from its date, health and uptime (and note, or null).</summary>
    public Func<string, string, string, string?, string> Day { get; init; } = static (date, health, uptime, note) =>
        string.IsNullOrEmpty(note) ? $"{date}: {health}, {uptime}" : $"{date}: {health}, {uptime}. {note}";

    /// <summary>The name of an incident row's button, from the provider, its health and the incident's title.</summary>
    public Func<string, string, string, string> IncidentRow { get; init; } = static (name, health, title) => $"{name}, {health}, {title}";

    /// <summary>The name of the list of updates.</summary>
    public string Updates { get; init; } = "Incident updates";

    /// <summary>The health word of <paramref name="health"/>.</summary>
    public string HealthText(ProviderStatusHealth health) => health switch
    {
        ProviderStatusHealth.Degraded => Degraded,
        ProviderStatusHealth.Outage => Outage,
        _ => Operational,
    };

    /// <summary>The word of <paramref name="stage"/>.</summary>
    public string StageText(ProviderStatusStage stage) => stage switch
    {
        ProviderStatusStage.Identified => Identified,
        ProviderStatusStage.Monitoring => Monitoring,
        ProviderStatusStage.Resolved => Resolved,
        _ => Investigating,
    };

    /// <summary>Resolves the history column header for <paramref name="days"/>.</summary>
    internal string ResolveHistoryColumn(int days)
    {
        if (HistoryColumnForDays is not null)
        {
            return HistoryColumnForDays(days);
        }
        return days == ProviderStatusFormat.WindowDays
            ? HistoryColumn
            : FormattableString.Invariant($"Last {days} days");
    }

    /// <summary>Resolves the bar's accessible name, respecting custom <paramref name="days"/> windows.</summary>
    internal string ResolveBarName(string name, string uptime, int degraded, int outage, int days)
    {
        if (_barNameForDays is not null)
        {
            return _barNameForDays(name, uptime, degraded, outage, days);
        }
        string text = BarName(name, uptime, degraded, outage);
        if (days != ProviderStatusFormat.WindowDays && text.Contains("last 30 days", StringComparison.Ordinal))
        {
            text = text.Replace("last 30 days", FormattableString.Invariant($"last {days} days"), StringComparison.Ordinal);
        }
        return text;
    }
}
