using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="SourceCards"/> and <see cref="SourceCitation"/> show or say, in English by default
/// (1:1 port of official <c>TKCode.Arc.SourceCardsLabels</c>). Replace the whole object to localize or reword.
/// </summary>
public sealed class SourceCardsLabels
{
    /// <summary>The English defaults.</summary>
    public static SourceCardsLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static SourceCardsLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static SourceCardsLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static SourceCardsLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new SourceCardsLabels
        {
            List = ArcLocalization.Text(localization, "arc.SourceCards.List", d.List),
            Searching = ArcLocalization.Text(localization, "arc.SourceCards.Searching", d.Searching),
            Progress = (count, total) => total is { } t
                ? ArcLocalization.Text(localization, "arc.SourceCards.Progress", "{0} of {1}", count, t)
                : count > 0
                    ? ArcLocalization.Text(localization, "arc.SourceCards.ProgressFound", "{0} found", count)
                    : string.Empty,
            Count = count => count == 1
                ? ArcLocalization.Text(localization, "arc.SourceCards.CountOne", "1 source")
                : ArcLocalization.Text(localization, "arc.SourceCards.Count", "{0} sources", count),
            Duration = time =>
            {
                if (time < TimeSpan.Zero)
                {
                    time = TimeSpan.Zero;
                }
                long ms = Math.Max(0, (long)Math.Round(time.TotalMilliseconds, MidpointRounding.AwayFromZero));
                long tenths = (ms + 50) / 100;
                if (tenths < 600)
                {
                    string seconds = (tenths / 10).ToString(CultureInfo.InvariantCulture) + "." +
                        (tenths % 10).ToString(CultureInfo.InvariantCulture);
                    return ArcLocalization.Text(localization, "arc.SourceCards.DurationSeconds", "{0}s", seconds);
                }
                long totalSeconds = Math.Max(0, (long)Math.Floor(time.TotalMilliseconds / 1000.0 + 0.5));
                return ArcLocalization.Text(localization, "arc.SourceCards.DurationMinutes", "{0}m {1}s",
                    totalSeconds / 60, totalSeconds % 60);
            },
            Failed = ArcLocalization.Text(localization, "arc.SourceCards.Failed", d.Failed),
            Empty = ArcLocalization.Text(localization, "arc.SourceCards.Empty", d.Empty),
            Retry = ArcLocalization.Text(localization, "arc.SourceCards.Retry", d.Retry),
            SearchAgain = ArcLocalization.Text(localization, "arc.SourceCards.SearchAgain", d.SearchAgain),
            ShowAll = ArcLocalization.Text(localization, "arc.SourceCards.ShowAll", d.ShowAll),
            ShowLess = ArcLocalization.Text(localization, "arc.SourceCards.ShowLess", d.ShowLess),
            More = count => ArcLocalization.Text(localization, "arc.SourceCards.More", "+{0} more", count),
            CardName = (number, title, domain, opensLink) => opensLink
                ? ArcLocalization.Text(localization, "arc.SourceCards.CardNameOpens",
                    "{0}: {1}, {2}, opens in your browser", number, title, domain)
                : ArcLocalization.Text(localization, "arc.SourceCards.CardName",
                    "{0}: {1}, {2}", number, title, domain),
            StackName = (count, sites) => count == 1
                ? ArcLocalization.Text(localization, "arc.SourceCards.StackNameOne",
                    "{0} more source: {1}. Show all", count, sites)
                : ArcLocalization.Text(localization, "arc.SourceCards.StackName",
                    "{0} more sources: {1}. Show all", count, sites),
            CitationName = (number, title, domain) => title is null
                ? ArcLocalization.Text(localization, "arc.SourceCards.CitationNameNoTitle", "Source {0}", number)
                : ArcLocalization.Text(localization, "arc.SourceCards.CitationName",
                    "Source {0}: {1}, {2}", number, title, domain),
            Busy = ArcLocalization.Text(localization, "arc.SourceCards.Busy", d.Busy),
            AnnounceSearching = query => string.IsNullOrWhiteSpace(query)
                ? ArcLocalization.Text(localization, "arc.SourceCards.AnnounceSearchingNoQuery", "Searching")
                : ArcLocalization.Text(localization, "arc.SourceCards.AnnounceSearching", "Searching for {0}", query),
            AnnounceFound = count => count == 1
                ? ArcLocalization.Text(localization, "arc.SourceCards.AnnounceFoundOne", "1 source found")
                : ArcLocalization.Text(localization, "arc.SourceCards.AnnounceFound", "{0} sources found", count),
            AnnounceFailed = error => string.IsNullOrWhiteSpace(error)
                ? ArcLocalization.Text(localization, "arc.SourceCards.AnnounceFailedNoDetail", "Search failed")
                : ArcLocalization.Text(localization, "arc.SourceCards.AnnounceFailed", "Search failed. {0}", error),
            AnnounceSimulated = ArcLocalization.Text(localization, "arc.SourceCards.AnnounceSimulated", d.AnnounceSimulated),
        };
    }

    /// <summary>The accessible name of the list of cards.</summary>
    public string List { get; init; } = "Sources";

    /// <summary>The status word while the search runs.</summary>
    public string Searching { get; init; } = "Searching";

    /// <summary>
    /// The count while the search runs, from the sources so far and the expected total:
    /// "3 of 7"; "3 found" when the total is not known; empty before the first.
    /// </summary>
    public Func<int, int?, string> Progress { get; init; } = (count, total) => total is { } t
        ? string.Create(CultureInfo.InvariantCulture, $"{count} of {t}")
        : count > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{count} found")
            : string.Empty;

    /// <summary>The count once the search is done: "1 source", "7 sources".</summary>
    public Func<int, string> Count { get; init; } = count => count == 1
        ? "1 source"
        : string.Create(CultureInfo.InvariantCulture, $"{count} sources");

    /// <summary>The time after the count when done: "2.1s", "1m 5s".</summary>
    public Func<TimeSpan, string> Duration { get; init; } = SourceCardsFormat.Duration;

    /// <summary>The status word of a failed search.</summary>
    public string Failed { get; init; } = "Search failed";

    /// <summary>The status word of a search that found nothing.</summary>
    public string Empty { get; init; } = "No sources found";

    /// <summary>The button after a failed search.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>The button after a search that found nothing.</summary>
    public string SearchAgain { get; init; } = "Search again";

    /// <summary>The toggle that opens the stack.</summary>
    public string ShowAll { get; init; } = "Show all";

    /// <summary>The toggle that closes it again.</summary>
    public string ShowLess { get; init; } = "Show less";

    /// <summary>The stack's count: "+4 more".</summary>
    public Func<int, string> More { get; init; } = count =>
        string.Create(CultureInfo.InvariantCulture, $"+{count} more");

    /// <summary>
    /// A card's name from its number, title and domain, and whether it opens a link:
    /// "2: Request: text() method, webref.example, opens in your browser".
    /// </summary>
    public Func<int, string, string, bool, string> CardName { get; init; } = (number, title, domain, opensLink) =>
        opensLink
            ? string.Create(CultureInfo.InvariantCulture, $"{number}: {title}, {domain}, opens in your browser")
            : string.Create(CultureInfo.InvariantCulture, $"{number}: {title}, {domain}");

    /// <summary>The stack's name from the hidden count and their sites: "4 more sources: WebRef, DevAnswers. Show all".</summary>
    public Func<int, string, string> StackName { get; init; } = (count, sites) =>
        string.Create(CultureInfo.InvariantCulture, $"{count} more {(count == 1 ? "source" : "sources")}: {sites}. Show all");

    /// <summary>
    /// A citation's name from its number and its source's title and domain (null before the source arrived):
    /// "Source 2: Request: text() method, webref.example".
    /// </summary>
    public Func<int, string?, string?, string> CitationName { get; init; } = (number, title, domain) =>
        title is null
            ? string.Create(CultureInfo.InvariantCulture, $"Source {number}")
            : string.Create(CultureInfo.InvariantCulture, $"Source {number}: {title}, {domain}");

    /// <summary>What the list reports while it fills (its busy state).</summary>
    public string Busy { get; init; } = "Loading sources";

    /// <summary>Said once when a search starts: "Searching for webhook signature verification".</summary>
    public Func<string?, string> AnnounceSearching { get; init; } = query =>
        string.IsNullOrWhiteSpace(query) ? "Searching" : "Searching for " + query;

    /// <summary>Said once when the search is done: "7 sources found".</summary>
    public Func<int, string> AnnounceFound { get; init; } = count => count == 1
        ? "1 source found"
        : string.Create(CultureInfo.InvariantCulture, $"{count} sources found");

    /// <summary>Said once when the search failed, with its detail: "Search failed. The provider timed out."</summary>
    public Func<string?, string> AnnounceFailed { get; init; } = error =>
        string.IsNullOrWhiteSpace(error) ? "Search failed" : "Search failed. " + error;

    /// <summary>Said when the self-playing sample starts.</summary>
    public string AnnounceSimulated { get; init; } = "This search is simulated; card clicks open nothing.";
}
