using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="LiveVisitors"/> shows or says, in English by default (1:1 port of official
/// <c>TKCode.Arc.LiveVisitorsLabels</c>). Replace the whole object to localize or reword; counts, times and sentences
/// are format functions.
/// </summary>
public sealed class LiveVisitorsLabels
{
    private static readonly Dictionary<string, string> s_countries = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AR"] = "Argentina", ["AU"] = "Australia", ["AT"] = "Austria", ["BE"] = "Belgium", ["BR"] = "Brazil",
        ["CA"] = "Canada", ["CH"] = "Switzerland", ["CL"] = "Chile", ["CN"] = "China", ["CO"] = "Colombia",
        ["CZ"] = "Czechia", ["DE"] = "Germany", ["DK"] = "Denmark", ["EG"] = "Egypt", ["ES"] = "Spain",
        ["FI"] = "Finland", ["FR"] = "France", ["GB"] = "United Kingdom", ["UK"] = "United Kingdom", ["GR"] = "Greece",
        ["HK"] = "Hong Kong", ["ID"] = "Indonesia", ["IE"] = "Ireland", ["IL"] = "Israel", ["IN"] = "India",
        ["IT"] = "Italy", ["JP"] = "Japan", ["KE"] = "Kenya", ["KR"] = "South Korea", ["MX"] = "Mexico",
        ["MY"] = "Malaysia", ["NG"] = "Nigeria", ["NL"] = "Netherlands", ["NO"] = "Norway", ["NZ"] = "New Zealand",
        ["PH"] = "Philippines", ["PL"] = "Poland", ["PT"] = "Portugal", ["SE"] = "Sweden", ["SG"] = "Singapore",
        ["TH"] = "Thailand", ["TR"] = "Türkiye", ["TW"] = "Taiwan", ["UA"] = "Ukraine", ["AE"] = "United Arab Emirates",
        ["US"] = "United States", ["VN"] = "Vietnam", ["ZA"] = "South Africa",
    };

    /// <summary>The English defaults.</summary>
    public static LiveVisitorsLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static LiveVisitorsLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static LiveVisitorsLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static LiveVisitorsLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new LiveVisitorsLabels
        {
            Title = ArcLocalization.Text(localization, "arc.LiveVisitors.Title", d.Title),
            Live = ArcLocalization.Text(localization, "arc.LiveVisitors.Live", d.Live),
            Paused = ArcLocalization.Text(localization, "arc.LiveVisitors.Paused", d.Paused),
            Connecting = ArcLocalization.Text(localization, "arc.LiveVisitors.Connecting", d.Connecting),
            Reconnecting = ArcLocalization.Text(localization, "arc.LiveVisitors.Reconnecting", d.Reconnecting),
            Offline = ArcLocalization.Text(localization, "arc.LiveVisitors.Offline", d.Offline),
            NoData = ArcLocalization.Text(localization, "arc.LiveVisitors.NoData", d.NoData),
            People = count => count == 1
                ? ArcLocalization.Text(localization, "arc.LiveVisitors.PeopleOne", "person on the site now")
                : ArcLocalization.Text(localization, "arc.LiveVisitors.People", "people on the site now"),
            PagesHeading = ArcLocalization.Text(localization, "arc.LiveVisitors.PagesHeading", d.PagesHeading),
            EventsHeading = ArcLocalization.Text(localization, "arc.LiveVisitors.EventsHeading", d.EventsHeading),
            NoPages = ArcLocalization.Text(localization, "arc.LiveVisitors.NoPages", d.NoPages),
            NoEvents = ArcLocalization.Text(localization, "arc.LiveVisitors.NoEvents", d.NoEvents),
            Pause = ArcLocalization.Text(localization, "arc.LiveVisitors.Pause", d.Pause),
            Resume = ArcLocalization.Text(localization, "arc.LiveVisitors.Resume", d.Resume),
            PausedAnnouncement = ArcLocalization.Text(localization, "arc.LiveVisitors.PausedAnnouncement", d.PausedAnnouncement),
            ResumedAnnouncement = ArcLocalization.Text(localization, "arc.LiveVisitors.ResumedAnnouncement", d.ResumedAnnouncement),
            SimulatedAnnouncement = ArcLocalization.Text(localization, "arc.LiveVisitors.SimulatedAnnouncement", d.SimulatedAnnouncement),
            PageSentence = (path, count) =>
            {
                string number = count.ToString("N0", CultureInfo.InvariantCulture);
                return count == 1
                    ? ArcLocalization.Text(localization, "arc.LiveVisitors.PageSentenceOne", "{0}, {1} person", path, number)
                    : ArcLocalization.Text(localization, "arc.LiveVisitors.PageSentence", "{0}, {1} people", path, number);
            },
            Ago = ago =>
            {
                long seconds = (long)Math.Max(0, Math.Floor(ago.TotalSeconds));
                return seconds switch
                {
                    < 5 => ArcLocalization.Text(localization, "arc.LiveVisitors.AgoNow", "now"),
                    < 60 => ArcLocalization.Text(localization, "arc.LiveVisitors.AgoSeconds", "{0}s", seconds),
                    < 3600 => ArcLocalization.Text(localization, "arc.LiveVisitors.AgoMinutes", "{0}m", seconds / 60),
                    < 86400 => ArcLocalization.Text(localization, "arc.LiveVisitors.AgoHours", "{0}h", seconds / 3600),
                    _ => ArcLocalization.Text(localization, "arc.LiveVisitors.AgoDays", "{0}d", seconds / 86400),
                };
            },
            AgoSpoken = ago =>
            {
                long seconds = (long)Math.Max(0, Math.Floor(ago.TotalSeconds));
                return seconds switch
                {
                    < 5 => ArcLocalization.Text(localization, "arc.LiveVisitors.AgoSpokenNow", "just now"),
                    < 60 => seconds == 1
                        ? ArcLocalization.Text(localization, "arc.LiveVisitors.AgoSpokenSecondOne", "{0} second ago", seconds)
                        : ArcLocalization.Text(localization, "arc.LiveVisitors.AgoSpokenSeconds", "{0} seconds ago", seconds),
                    < 3600 => seconds / 60 == 1
                        ? ArcLocalization.Text(localization, "arc.LiveVisitors.AgoSpokenMinuteOne", "{0} minute ago", seconds / 60)
                        : ArcLocalization.Text(localization, "arc.LiveVisitors.AgoSpokenMinutes", "{0} minutes ago", seconds / 60),
                    < 86400 => seconds / 3600 == 1
                        ? ArcLocalization.Text(localization, "arc.LiveVisitors.AgoSpokenHourOne", "{0} hour ago", seconds / 3600)
                        : ArcLocalization.Text(localization, "arc.LiveVisitors.AgoSpokenHours", "{0} hours ago", seconds / 3600),
                    _ => seconds / 86400 == 1
                        ? ArcLocalization.Text(localization, "arc.LiveVisitors.AgoSpokenDayOne", "{0} day ago", seconds / 86400)
                        : ArcLocalization.Text(localization, "arc.LiveVisitors.AgoSpokenDays", "{0} days ago", seconds / 86400),
                };
            },
            CountryName = code =>
            {
                string name = s_countries.TryGetValue(code ?? string.Empty, out string? found) ? found : code ?? string.Empty;
                return ArcLocalization.Text(localization, "arc.LiveVisitors.CountryName", "{0}", name);
            },
            EventSentence = (label, city, country, ago) =>
            {
                var parts = new List<string>(4);
                if (!string.IsNullOrEmpty(label)) parts.Add(label);
                if (!string.IsNullOrEmpty(city)) parts.Add(city);
                if (!string.IsNullOrEmpty(country)) parts.Add(country);
                if (!string.IsNullOrEmpty(ago)) parts.Add(ago);
                return parts.Count switch
                {
                    0 => string.Empty,
                    1 => parts[0],
                    2 => ArcLocalization.Text(localization, "arc.LiveVisitors.EventSentenceTwo", "{0}, {1}", parts[0], parts[1]),
                    3 => ArcLocalization.Text(localization, "arc.LiveVisitors.EventSentenceThree", "{0}, {1}, {2}", parts[0], parts[1], parts[2]),
                    _ => ArcLocalization.Text(localization, "arc.LiveVisitors.EventSentence", "{0}, {1}, {2}, {3}",
                        parts[0], parts[1], parts[2], parts[3]),
                };
            },
        };
    }

    /// <summary>The accessible name of the card.</summary>
    public string Title { get; init; } = "Live visitors";

    /// <summary>The status while connected.</summary>
    public string Live { get; init; } = "Live";

    /// <summary>The status while paused.</summary>
    public string Paused { get; init; } = "Paused";

    /// <summary>The status before the stream connects.</summary>
    public string Connecting { get; init; } = "Connecting";

    /// <summary>The status after the connection dropped.</summary>
    public string Reconnecting { get; init; } = "Reconnecting";

    /// <summary>The status while offline.</summary>
    public string Offline { get; init; } = "Offline";

    /// <summary>The status word when the card has no data and no simulation.</summary>
    public string NoData { get; init; } = "No data";

    /// <summary>The words after the number, pluralized from the count ("people on the site now").</summary>
    public Func<int, string> People { get; init; } = static count =>
        count == 1 ? "person on the site now" : "people on the site now";

    /// <summary>The heading of the pages list.</summary>
    public string PagesHeading { get; init; } = "Top pages";

    /// <summary>The heading of the conversions ticker.</summary>
    public string EventsHeading { get; init; } = "Signups and upgrades";

    /// <summary>The pages list when no page has anyone on it.</summary>
    public string NoPages { get; init; } = "No one on a page yet";

    /// <summary>The ticker before the first conversion.</summary>
    public string NoEvents { get; init; } = "No signups yet";

    /// <summary>The pause button's name and tooltip while live (it names the action).</summary>
    public string Pause { get; init; } = "Pause live updates";

    /// <summary>The pause button's name and tooltip while paused.</summary>
    public string Resume { get; init; } = "Resume live updates";

    /// <summary>Said politely when the person pauses.</summary>
    public string PausedAnnouncement { get; init; } = "Live updates paused";

    /// <summary>Said politely when the person resumes.</summary>
    public string ResumedAnnouncement { get; init; } = "Live updates resumed";

    /// <summary>Said politely when the card plays a simulated stream.</summary>
    public string SimulatedAnnouncement { get; init; } = "Showing a simulated stream of visitors";

    /// <summary>A page row as read by screen readers ("/pricing, 24 people").</summary>
    public Func<string, int, string> PageSentence { get; init; } = static (path, count) =>
        path + ", " + count.ToString("N0", CultureInfo.InvariantCulture) + (count == 1 ? " person" : " people");

    /// <summary>The short time in the ticker's right column ("now", "12s", "3m", "2h", "4d").</summary>
    public Func<TimeSpan, string> Ago { get; init; } = static ago =>
    {
        long seconds = (long)Math.Max(0, Math.Floor(ago.TotalSeconds));
        return seconds switch
        {
            < 5 => "now",
            < 60 => seconds.ToString(CultureInfo.InvariantCulture) + "s",
            < 3600 => (seconds / 60).ToString(CultureInfo.InvariantCulture) + "m",
            < 86400 => (seconds / 3600).ToString(CultureInfo.InvariantCulture) + "h",
            _ => (seconds / 86400).ToString(CultureInfo.InvariantCulture) + "d",
        };
    };

    /// <summary>The time in words for screen readers ("just now", "12 seconds ago", "3 minutes ago").</summary>
    public Func<TimeSpan, string> AgoSpoken { get; init; } = static ago =>
    {
        long seconds = (long)Math.Max(0, Math.Floor(ago.TotalSeconds));
        static string Unit(long n, string unit) =>
            n.ToString(CultureInfo.InvariantCulture) + " " + unit + (n == 1 ? string.Empty : "s") + " ago";
        return seconds switch
        {
            < 5 => "just now",
            < 60 => Unit(seconds, "second"),
            < 3600 => Unit(seconds / 60, "minute"),
            < 86400 => Unit(seconds / 3600, "hour"),
            _ => Unit(seconds / 86400, "day"),
        };
    };

    /// <summary>A country spelled out from its ISO alpha-2 code ("DE" → "Germany"); unknown codes are read as given.</summary>
    public Func<string, string> CountryName { get; init; } = static code =>
        s_countries.TryGetValue(code ?? string.Empty, out string? name) ? name : code ?? string.Empty;

    /// <summary>
    /// An event row as one sentence, from its label, city, spelled-out country and spoken time
    /// ("Signed up, Berlin, Germany, 12 seconds ago").
    /// </summary>
    public Func<string, string, string, string, string> EventSentence { get; init; } = static (label, city, country, ago) =>
    {
        var sb = new StringBuilder(64);
        AppendPart(sb, label);
        AppendPart(sb, city);
        AppendPart(sb, country);
        AppendPart(sb, ago);
        return sb.ToString();
    };

    private static void AppendPart(StringBuilder sb, string? part)
    {
        if (string.IsNullOrEmpty(part))
        {
            return;
        }
        if (sb.Length > 0)
        {
            sb.Append(", ");
        }
        sb.Append(part);
    }
}
