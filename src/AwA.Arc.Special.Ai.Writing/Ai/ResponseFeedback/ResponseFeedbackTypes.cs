using System;
using System.Collections.Generic;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>Rating chosen in <see cref="ResponseFeedback"/> and <see cref="FeedbackActions"/>.</summary>
public enum FeedbackRating
{
    /// <summary>Not rated (or cleared by pressing the active thumb again).</summary>
    None,

    /// <summary>Thumbs up: a good response.</summary>
    Up,

    /// <summary>Thumbs down: a bad response.</summary>
    Down,
}

/// <summary>
/// Which part of the feedback a <see cref="FeedbackSubmission"/> carries
/// (1:1 port of official <c>TKCode.Arc.FeedbackStage</c>).
/// </summary>
public enum FeedbackStage
{
    /// <summary>A thumb press: the rating alone (<see cref="FeedbackRating.None"/> when cleared).</summary>
    Rating,

    /// <summary>The reasons and optional note submitted from the panel, with the rating they belong to.</summary>
    Details,
}

/// <summary>
/// Submission payload emitted by <see cref="ResponseFeedback"/> and <see cref="FeedbackActions"/>.
/// Backward-compatible 4-argument record constructor plus 5-argument <see cref="FeedbackStage"/> overload.
/// </summary>
public sealed record FeedbackSubmission(
    string? MessageId,
    FeedbackRating Rating,
    IReadOnlyList<string> Reasons,
    string? Comment)
{
    /// <summary>Whether this submission came from a thumb press or the details panel.</summary>
    public FeedbackStage Stage { get; init; } = FeedbackStage.Details;

    /// <summary>Creates a submission with an explicit <see cref="FeedbackStage"/>.</summary>
    public FeedbackSubmission(
        string? messageId,
        FeedbackStage stage,
        FeedbackRating rating,
        IReadOnlyList<string> reasons,
        string? comment)
        : this(messageId, rating, reasons, comment)
    {
        Stage = stage;
    }
}

/// <summary>
/// Every word <see cref="FeedbackActions"/> and <see cref="ResponseFeedback"/> show or announce,
/// in English by default (1:1 port of official <c>TKCode.Arc.ResponseFeedbackLabels</c>).
/// Replace the whole object to localize or reword.
/// </summary>
public sealed class ResponseFeedbackLabels
{
    /// <summary>The English defaults.</summary>
    public static ResponseFeedbackLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ResponseFeedbackLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ResponseFeedbackLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ResponseFeedbackLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new ResponseFeedbackLabels
        {
            GoodResponse = ArcLocalization.Text(localization, "arc.ResponseFeedback.GoodResponse", d.GoodResponse),
            BadResponse = ArcLocalization.Text(localization, "arc.ResponseFeedback.BadResponse", d.BadResponse),
            NegativeTitle = ArcLocalization.Text(localization, "arc.ResponseFeedback.NegativeTitle", d.NegativeTitle),
            PositiveTitle = ArcLocalization.Text(localization, "arc.ResponseFeedback.PositiveTitle", d.PositiveTitle),
            Other = ArcLocalization.Text(localization, "arc.ResponseFeedback.Other", d.Other),
            OtherPlaceholder = ArcLocalization.Text(localization, "arc.ResponseFeedback.OtherPlaceholder", d.OtherPlaceholder),
            Submit = ArcLocalization.Text(localization, "arc.ResponseFeedback.Submit", d.Submit),
            Send = ArcLocalization.Text(localization, "arc.ResponseFeedback.Send", d.Send),
            Skip = ArcLocalization.Text(localization, "arc.ResponseFeedback.Skip", d.Skip),
            Cancel = ArcLocalization.Text(localization, "arc.ResponseFeedback.Cancel", d.Cancel),
            Close = ArcLocalization.Text(localization, "arc.ResponseFeedback.Close", d.Close),
            TryAgain = ArcLocalization.Text(localization, "arc.ResponseFeedback.TryAgain", d.TryAgain),
            Note = ArcLocalization.Text(localization, "arc.ResponseFeedback.Note", d.Note),
            Thanks = ArcLocalization.Text(localization, "arc.ResponseFeedback.Thanks", d.Thanks),
            ThanksMessage = ArcLocalization.Text(localization, "arc.ResponseFeedback.ThanksMessage", d.ThanksMessage),
            SimulatedThanks = ArcLocalization.Text(localization, "arc.ResponseFeedback.SimulatedThanks", d.SimulatedThanks),
            SendFailed = ArcLocalization.Text(localization, "arc.ResponseFeedback.SendFailed", d.SendFailed),
            RatingFailed = ArcLocalization.Text(localization, "arc.ResponseFeedback.RatingFailed", d.RatingFailed),
            Sending = ArcLocalization.Text(localization, "arc.ResponseFeedback.Sending", d.Sending),
            RatedUp = ArcLocalization.Text(localization, "arc.ResponseFeedback.RatedUp", d.RatedUp),
            RatedDown = ArcLocalization.Text(localization, "arc.ResponseFeedback.RatedDown", d.RatedDown),
            RatingCleared = ArcLocalization.Text(localization, "arc.ResponseFeedback.RatingCleared", d.RatingCleared),
            Simulated = ArcLocalization.Text(localization, "arc.ResponseFeedback.Simulated", d.Simulated),
            CopyReply = ArcLocalization.Text(localization, "arc.ResponseFeedback.CopyReply", d.CopyReply),
            Copied = ArcLocalization.Text(localization, "arc.ResponseFeedback.Copied", d.Copied),
            Regenerate = ArcLocalization.Text(localization, "arc.ResponseFeedback.Regenerate", d.Regenerate),
            Share = ArcLocalization.Text(localization, "arc.ResponseFeedback.Share", d.Share),
            Undo = ArcLocalization.Text(localization, "arc.ResponseFeedback.Undo", d.Undo),
        };
    }

    /// <summary>The thumbs up button's accessible name and tooltip.</summary>
    public string GoodResponse { get; init; } = "Good response";

    /// <summary>The thumbs down button's accessible name and tooltip.</summary>
    public string BadResponse { get; init; } = "Bad response";

    /// <summary>The panel's title after a thumbs down; it also names the reasons group.</summary>
    public string NegativeTitle { get; init; } = "What went wrong?";

    /// <summary>The follow-up row's title after a thumbs up; it also names the reasons group.</summary>
    public string PositiveTitle { get; init; } = "What was good?";

    /// <summary>The reason that moves focus to the note and changes its placeholder.</summary>
    public string Other { get; init; } = "Other";

    /// <summary>The note's placeholder while <see cref="Other"/> is selected.</summary>
    public string OtherPlaceholder { get; init; } = "Tell us what went wrong";

    /// <summary>Sends the reasons and the note after a thumbs down.</summary>
    public string Submit { get; init; } = "Submit";

    /// <summary>Sends the chips of the follow-up row after a thumbs up.</summary>
    public string Send { get; init; } = "Send";

    /// <summary>Closes the follow-up row after a thumbs up without sending.</summary>
    public string Skip { get; init; } = "Skip";

    /// <summary>Closes the panel without sending.</summary>
    public string Cancel { get; init; } = "Cancel";

    /// <summary>The accessible name and tooltip of the panel's close button.</summary>
    public string Close { get; init; } = "Close";

    /// <summary>Takes the place of Submit or Send after a failed send, and retries a failed rating in the row.</summary>
    public string TryAgain { get; init; } = "Try again";

    /// <summary>The note field's accessible name.</summary>
    public string Note { get; init; } = "Details";

    /// <summary>The first line of the thank-you state.</summary>
    public string Thanks { get; init; } = "Thanks for your feedback";

    /// <summary>The second line of the thank-you state when the feedback was sent.</summary>
    public string ThanksMessage { get; init; } = "It helps improve future replies.";

    /// <summary>The second line of the thank-you state when the send was simulated (no handler).</summary>
    public string SimulatedThanks { get; init; } = "Preview only: nothing was sent.";

    /// <summary>The error next to the actions when the details could not be sent.</summary>
    public string SendFailed { get; init; } = "Couldn't send feedback.";

    /// <summary>The error in the row when the rating could not be saved.</summary>
    public string RatingFailed { get; init; } = "Couldn't save rating.";

    /// <summary>Announced while a send is in flight.</summary>
    public string Sending { get; init; } = "Sending feedback";

    /// <summary>Announced after a thumbs up.</summary>
    public string RatedUp { get; init; } = "Rated as a good response";

    /// <summary>Announced after a thumbs down.</summary>
    public string RatedDown { get; init; } = "Rated as a bad response";

    /// <summary>Announced when the rating is cleared.</summary>
    public string RatingCleared { get; init; } = "Rating cleared";

    /// <summary>Added to an announcement when the send was simulated.</summary>
    public string Simulated { get; init; } = "Nothing was sent: this is a preview.";

    /// <summary>The copy action of <see cref="ResponseFeedback"/>.</summary>
    public string CopyReply { get; init; } = "Copy reply";

    /// <summary>The copied state label of <see cref="ResponseFeedback"/>.</summary>
    public string Copied { get; init; } = "Copied";

    /// <summary>The regenerate action of <see cref="ResponseFeedback"/>.</summary>
    public string Regenerate { get; init; } = "Regenerate";

    /// <summary>The optional share action of <see cref="ResponseFeedback"/>.</summary>
    public string Share { get; init; } = "Share";

    /// <summary>The undo action shown inside the thank-you state.</summary>
    public string Undo { get; init; } = "Undo";
}
