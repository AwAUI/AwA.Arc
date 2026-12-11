using System;
using System.Globalization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="MeetingSummary"/> shows or announces, in English by default.
/// Replace the whole object to localize or customize wording.
/// </summary>
public sealed class MeetingSummaryLabels
{
    private static readonly CultureInfo s_english = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>The English defaults.</summary>
    public static MeetingSummaryLabels Default { get; } = new();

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
    internal string DueDateOnly(DateOnly due) => due.ToString("MMM d", s_english);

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
