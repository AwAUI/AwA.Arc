using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="MeetingSummary"/> shows or announces, in English by default.
/// Replace the whole object to localize or customize wording.
/// </summary>
public sealed class MeetingSummaryLabels
{
    private static readonly CultureInfo s_english = global::AwA.Arc.ArcCulture.Get("en-US");

    private readonly CultureInfo _culture = s_english;
    private readonly string _dueDateFormat = "MMM d";

    /// <summary>The English defaults.</summary>
    public static MeetingSummaryLabels Default { get; } = new();

    /// <summary>Creates labels using the English defaults.</summary>
    public MeetingSummaryLabels()
    {
    }

    private MeetingSummaryLabels(CultureInfo culture, string dueDateFormat)
    {
        _culture = culture;
        _dueDateFormat = dueDateFormat;
    }

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static MeetingSummaryLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static MeetingSummaryLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static MeetingSummaryLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        var culture = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        var dueDateFormat = ArcLocalization.Text(localization, "arc.MeetingSummary.DueDateFormat", "MMM d");
        return new MeetingSummaryLabels(culture, dueDateFormat)
        {
            Summary = ArcLocalization.Text(localization, "arc.MeetingSummary.Summary", d.Summary),
            Decisions = ArcLocalization.Text(localization, "arc.MeetingSummary.Decisions", d.Decisions),
            ActionItems = ArcLocalization.Text(localization, "arc.MeetingSummary.ActionItems", d.ActionItems),
            Summarizing = ArcLocalization.Text(localization, "arc.MeetingSummary.Summarizing", d.Summarizing),
            ErrorTitle = ArcLocalization.Text(localization, "arc.MeetingSummary.ErrorTitle", d.ErrorTitle),
            ErrorFallback = ArcLocalization.Text(localization, "arc.MeetingSummary.ErrorFallback", d.ErrorFallback),
            TryAgain = ArcLocalization.Text(localization, "arc.MeetingSummary.TryAgain", d.TryAgain),
            EmptyTitle = ArcLocalization.Text(localization, "arc.MeetingSummary.EmptyTitle", d.EmptyTitle),
            EmptyText = ArcLocalization.Text(localization, "arc.MeetingSummary.EmptyText", d.EmptyText),
            Regenerate = ArcLocalization.Text(localization, "arc.MeetingSummary.Regenerate", d.Regenerate),
            Copy = ArcLocalization.Text(localization, "arc.MeetingSummary.Copy", d.Copy),
            Copied = ArcLocalization.Text(localization, "arc.MeetingSummary.Copied", d.Copied),
            SummarizedBy = model => ArcLocalization.Text(localization, "arc.MeetingSummary.SummarizedBy", "Summarized by {0}", model),
            Words = words => ArcLocalization.Text(localization, "arc.MeetingSummary.Words", "{0} words", words.ToString("N0", culture)),
            Duration = minutes => minutes < 60
                ? ArcLocalization.Text(localization, "arc.MeetingSummary.DurationMinutes", "{0} min", minutes.ToString(culture))
                : ArcLocalization.Text(localization, "arc.MeetingSummary.DurationHours", "{0} h {1} min",
                    (minutes / 60).ToString(culture), (minutes % 60).ToString("00", culture)),
            StartsAt = at => ArcLocalization.Text(localization, "arc.MeetingSummary.StartsAt", "{0} · {1}",
                at.ToString(ArcLocalization.Text(localization, "arc.MeetingSummary.StartsAtDateFormat", "ddd, MMM d"), culture),
                at.ToString(ArcLocalization.Text(localization, "arc.MeetingSummary.StartsAtTimeFormat", "h:mm tt"), culture)),
            Due = due => ArcLocalization.Text(localization, "arc.MeetingSummary.Due", "Due {0}",
                due.ToString(ArcLocalization.Text(localization, "arc.MeetingSummary.DueDateFormat", "MMM d"), culture)),
            Attendees = ArcLocalization.Text(localization, "arc.MeetingSummary.Attendees", d.Attendees),
            ShowQuote = time => ArcLocalization.Text(localization, "arc.MeetingSummary.ShowQuote", "Show quote at {0}", time),
            UnknownSpeaker = ArcLocalization.Text(localization, "arc.MeetingSummary.UnknownSpeaker", d.UnknownSpeaker),
            Check = text => ArcLocalization.Text(localization, "arc.MeetingSummary.Check", "Done: {0}", text),
            SendTo = (text, target) => ArcLocalization.Text(localization, "arc.MeetingSummary.SendTo", "Send “{0}” to {1}", text, target),
            SendToShort = target => ArcLocalization.Text(localization, "arc.MeetingSummary.SendToShort", "Send to {0}", target),
            Sent = ArcLocalization.Text(localization, "arc.MeetingSummary.Sent", d.Sent),
            Retry = ArcLocalization.Text(localization, "arc.MeetingSummary.Retry", d.Retry),
            AnnounceSummarizing = ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceSummarizing", d.AnnounceSummarizing),
            AnnounceReady = (points, decisions, items) =>
            {
                string pointWord = points == 1
                    ? ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceReadyPointOne", "point")
                    : ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceReadyPoint", "points");
                string decisionWord = decisions == 1
                    ? ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceReadyDecisionOne", "decision")
                    : ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceReadyDecision", "decisions");
                string itemWord = items == 1
                    ? ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceReadyItemOne", "item")
                    : ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceReadyItem", "items");
                return ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceReady",
                    "Summary ready: {0} {1}, {2} {3}, {4} action {5}.",
                    points, pointWord, decisions, decisionWord, items, itemWord);
            },
            AnnounceEmpty = ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceEmpty", d.AnnounceEmpty),
            AnnounceError = ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceError", d.AnnounceError),
            AnnounceChecked = (text, done) => done
                ? ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceCheckedDone", "Done: {0}", text)
                : ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceCheckedNotDone", "Not done: {0}", text),
            AnnounceSent = (target, reference) => reference is null
                ? ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceSent", "Sent to {0}.", target)
                : ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceSentAs", "Sent to {0} as {1}.", target, reference),
            AnnounceSimulated = ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceSimulated", d.AnnounceSimulated),
            AnnounceFailed = target => ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceFailed", "Couldn't send to {0}.", target),
            AnnounceCopied = ArcLocalization.Text(localization, "arc.MeetingSummary.AnnounceCopied", d.AnnounceCopied),
        };
    }

    /// <summary>The Summary section heading.</summary>
    public string Summary { get; init; } = "Summary";

    /// <summary>The Decisions section heading.</summary>
    public string Decisions { get; init; } = "Decisions";

    /// <summary>The Action items section heading.</summary>
    public string ActionItems { get; init; } = "Action items";

    /// <summary>The shimmering label of the summarizing pass.</summary>
    public string Summarizing { get; init; } = "Summarizing transcript";

    /// <summary>The error state title.</summary>
    public string ErrorTitle { get; init; } = "Couldn't summarize this meeting";

    /// <summary>The error state fallback message when <see cref="MeetingSummary.ErrorText"/> is null.</summary>
    public string ErrorFallback { get; init; } = "Something went wrong while reading the transcript.";

    /// <summary>The error state retry button label.</summary>
    public string TryAgain { get; init; } = "Try again";

    /// <summary>The empty / no-transcript state title.</summary>
    public string EmptyTitle { get; init; } = "No transcript to summarize";

    /// <summary>The empty / no-transcript state description.</summary>
    public string EmptyText { get; init; } = "Nobody spoke long enough to take notes. Recordings shorter than a minute are skipped.";

    /// <summary>The regenerate button label / tooltip.</summary>
    public string Regenerate { get; init; } = "Regenerate summary";

    /// <summary>The copy button label / tooltip.</summary>
    public string Copy { get; init; } = "Copy notes";

    /// <summary>The copied confirmation label.</summary>
    public string Copied { get; init; } = "Copied";

    /// <summary>The footer credit with the model name ("Summarized by Claude Sonnet 4").</summary>
    public Func<string, string> SummarizedBy { get; init; } = static model => "Summarized by " + model;

    /// <summary>The transcript word count in the footer ("4,812 words").</summary>
    public Func<int, string> Words { get; init; } = static words => words.ToString("N0", s_english) + " words";

    /// <summary>The call duration in the header ("34 min", "1 h 05 min").</summary>
    public Func<int, string> Duration { get; init; } = static minutes => minutes < 60
        ? minutes.ToString(s_english) + " min"
        : (minutes / 60).ToString(s_english) + " h " + (minutes % 60).ToString("00", s_english) + " min";

    /// <summary>The start time in the header ("Tue, Oct 28 · 2:00 PM").</summary>
    public Func<DateTime, string> StartsAt { get; init; } = static at =>
        at.ToString("ddd, MMM d", s_english) + " · " + at.ToString("h:mm tt", s_english);

    /// <summary>A structured due date under an action item ("Due Oct 31").</summary>
    public Func<DateOnly, string> Due { get; init; } = static due => "Due " + due.ToString("MMM d", s_english);

    /// <summary>Formats a <see cref="DateOnly"/> without the "Due " prefix for compact storage ("Oct 31").</summary>
    internal string DueDateOnly(DateOnly due) => due.ToString(_dueDateFormat, _culture);

    /// <summary>Accessible name of the attendee stack.</summary>
    public string Attendees { get; init; } = "Attendees";

    /// <summary>A timestamp button's accessible name ("Show quote at 12:04").</summary>
    public Func<string, string> ShowQuote { get; init; } = static time => "Show quote at " + time;

    /// <summary>The quote card's speaker line when the speaker is unknown.</summary>
    public string UnknownSpeaker { get; init; } = "Speaker";

    /// <summary>A checkbox's accessible name.</summary>
    public Func<string, string> Check { get; init; } = static text => "Done: " + text;

    /// <summary>A send button's accessible name.</summary>
    public Func<string, string, string> SendTo { get; init; } = static (text, target) => "Send “" + text + "” to " + target;

    /// <summary>A send button's short tooltip.</summary>
    public Func<string, string> SendToShort { get; init; } = static target => "Send to " + target;

    /// <summary>The sent chip label when the send returned no reference.</summary>
    public string Sent { get; init; } = "Sent";

    /// <summary>The label of a failed send button.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>Announced when summarizing starts.</summary>
    public string AnnounceSummarizing { get; init; } = "Summarizing the meeting.";

    /// <summary>Announced when notes are ready.</summary>
    public Func<int, int, int, string> AnnounceReady { get; init; } = static (points, decisions, items) =>
        FormattableString.Invariant($"Summary ready: {points} {(points == 1 ? "point" : "points")}, {decisions} {(decisions == 1 ? "decision" : "decisions")}, {items} action {(items == 1 ? "item" : "items")}.");

    /// <summary>Announced when notes are empty.</summary>
    public string AnnounceEmpty { get; init; } = "No transcript to summarize.";

    /// <summary>Announced when summarizing failed.</summary>
    public string AnnounceError { get; init; } = "Couldn't summarize this meeting.";

    /// <summary>Announced when an item is checked or unchecked.</summary>
    public Func<string, bool, string> AnnounceChecked { get; init; } = static (text, done) =>
        (done ? "Done: " : "Not done: ") + text;

    /// <summary>Announced when an item was sent.</summary>
    public Func<string, string?, string> AnnounceSent { get; init; } = static (target, reference) =>
        reference is null ? "Sent to " + target + "." : "Sent to " + target + " as " + reference + ".";

    /// <summary>Appended to the sent announcement when the send was simulated.</summary>
    public string AnnounceSimulated { get; init; } = "Simulated, nothing was sent.";

    /// <summary>Announced when a send failed.</summary>
    public Func<string, string> AnnounceFailed { get; init; } = static target => "Couldn't send to " + target + ".";

    /// <summary>Announced when notes were copied.</summary>
    public string AnnounceCopied { get; init; } = "Copied notes to clipboard.";
}
