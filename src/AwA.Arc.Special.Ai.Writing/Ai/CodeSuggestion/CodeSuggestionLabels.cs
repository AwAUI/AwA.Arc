using System;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="CodeSuggestion"/> shows or announces, in English by default
/// (1:1 port of official <c>TKCode.Arc.CodeSuggestionLabels</c>). Replace the whole object to localize or reword.
/// </summary>
public sealed class CodeSuggestionLabels
{
    /// <summary>The English defaults.</summary>
    public static CodeSuggestionLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static CodeSuggestionLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static CodeSuggestionLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static CodeSuggestionLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new CodeSuggestionLabels
        {
            CardName = instruction => ArcLocalization.Text(localization, "arc.CodeSuggestion.CardName", "Code suggestion: {0}", instruction),
            CodeName = file => ArcLocalization.Text(localization, "arc.CodeSuggestion.CodeName", "{0}", file),
            Reading = file => ArcLocalization.Text(localization, "arc.CodeSuggestion.Reading", "Reading {0}", file),
            Writing = ArcLocalization.Text(localization, "arc.CodeSuggestion.Writing", d.Writing),
            ToReview = count => count == 1
                ? ArcLocalization.Text(localization, "arc.CodeSuggestion.ToReviewOne", "1 change to review")
                : ArcLocalization.Text(localization, "arc.CodeSuggestion.ToReview", "{0} changes to review", count),
            Applied = (accepted, total) => accepted == total
                ? (total == 1
                    ? ArcLocalization.Text(localization, "arc.CodeSuggestion.AppliedOne", "Applied 1 change")
                    : ArcLocalization.Text(localization, "arc.CodeSuggestion.AppliedAll", "Applied all {0} changes", total))
                : ArcLocalization.Text(localization, "arc.CodeSuggestion.AppliedPartial", "Applied {0} of {1} changes", accepted, total),
            RejectedAll = total => total == 1
                ? ArcLocalization.Text(localization, "arc.CodeSuggestion.RejectedAllOne", "Rejected the change")
                : ArcLocalization.Text(localization, "arc.CodeSuggestion.RejectedAll", "Rejected all {0} changes", total),
            NoChanges = ArcLocalization.Text(localization, "arc.CodeSuggestion.NoChanges", d.NoChanges),
            Accept = ArcLocalization.Text(localization, "arc.CodeSuggestion.Accept", d.Accept),
            Reject = ArcLocalization.Text(localization, "arc.CodeSuggestion.Reject", d.Reject),
            Undo = ArcLocalization.Text(localization, "arc.CodeSuggestion.Undo", d.Undo),
            AcceptHunk = summary => ArcLocalization.Text(localization, "arc.CodeSuggestion.AcceptHunk", "Accept {0}", summary),
            RejectHunk = summary => ArcLocalization.Text(localization, "arc.CodeSuggestion.RejectHunk", "Reject {0}", summary),
            Change = number => ArcLocalization.Text(localization, "arc.CodeSuggestion.Change", "change {0}", number),
            AcceptAll = ArcLocalization.Text(localization, "arc.CodeSuggestion.AcceptAll", d.AcceptAll),
            RejectAll = ArcLocalization.Text(localization, "arc.CodeSuggestion.RejectAll", d.RejectAll),
            AcceptAllHintMac = ArcLocalization.Text(localization, "arc.CodeSuggestion.AcceptAllHintMac", d.AcceptAllHintMac),
            AcceptAllHint = ArcLocalization.Text(localization, "arc.CodeSuggestion.AcceptAllHint", d.AcceptAllHint),
            Stop = ArcLocalization.Text(localization, "arc.CodeSuggestion.Stop", d.Stop),
            Regenerate = ArcLocalization.Text(localization, "arc.CodeSuggestion.Regenerate", d.Regenerate),
            Retry = ArcLocalization.Text(localization, "arc.CodeSuggestion.Retry", d.Retry),
            CopyCode = ArcLocalization.Text(localization, "arc.CodeSuggestion.CopyCode", d.CopyCode),
            CopiedCode = ArcLocalization.Text(localization, "arc.CodeSuggestion.CopiedCode", d.CopiedCode),
            UnifiedView = ArcLocalization.Text(localization, "arc.CodeSuggestion.UnifiedView", d.UnifiedView),
            SplitView = ArcLocalization.Text(localization, "arc.CodeSuggestion.SplitView", d.SplitView),
            Removed = ArcLocalization.Text(localization, "arc.CodeSuggestion.Removed", d.Removed),
            Added = ArcLocalization.Text(localization, "arc.CodeSuggestion.Added", d.Added),
            Counts = (added, removed) => added == 1
                ? ArcLocalization.Text(localization, "arc.CodeSuggestion.CountsOne", "1 line added, {0} removed", removed)
                : ArcLocalization.Text(localization, "arc.CodeSuggestion.Counts", "{0} lines added, {1} removed", added, removed),
            AcceptedAnnouncement = summary => ArcLocalization.Text(localization, "arc.CodeSuggestion.AcceptedAnnouncement", "Accepted: {0}.", summary),
            RejectedAnnouncement = summary => ArcLocalization.Text(localization, "arc.CodeSuggestion.RejectedAnnouncement", "Rejected: {0}.", summary),
            UndoneAnnouncement = summary => ArcLocalization.Text(localization, "arc.CodeSuggestion.UndoneAnnouncement", "Reopened: {0}.", summary),
            Simulated = ArcLocalization.Text(localization, "arc.CodeSuggestion.Simulated", d.Simulated),
        };
    }

    /// <summary>The card's accessible name, from the instruction: "Code suggestion: Add retry with backoff".</summary>
    public Func<string, string> CardName { get; init; } = instruction => "Code suggestion: " + instruction;

    /// <summary>The code area's accessible name, from the file name.</summary>
    public Func<string, string> CodeName { get; init; } = file => file;

    /// <summary>The status while the model reads the file: "Reading fetch-invoice.ts".</summary>
    public Func<string, string> Reading { get; init; } = file => "Reading " + file;

    /// <summary>The status while the hunks stream in.</summary>
    public string Writing { get; init; } = "Writing changes";

    /// <summary>The status while hunks wait for a decision: "3 changes to review".</summary>
    public Func<int, string> ToReview { get; init; } = count => count == 1 ? "1 change to review" : count + " changes to review";

    /// <summary>The status once every hunk is decided and some were kept, from the accepted and total counts.</summary>
    public Func<int, int, string> Applied { get; init; } = (accepted, total) => accepted == total
        ? total == 1 ? "Applied 1 change" : "Applied all " + total + " changes"
        : "Applied " + accepted + " of " + total + " changes";

    /// <summary>The status once every hunk was rejected, from the total.</summary>
    public Func<int, string> RejectedAll { get; init; } = total => total == 1 ? "Rejected the change" : "Rejected all " + total + " changes";

    /// <summary>The status of a finished suggestion with no hunks.</summary>
    public string NoChanges { get; init; } = "No changes";

    /// <summary>The Accept button under a hunk.</summary>
    public string Accept { get; init; } = "Accept";

    /// <summary>The Reject button under a hunk.</summary>
    public string Reject { get; init; } = "Reject";

    /// <summary>The Undo button for a decided hunk.</summary>
    public string Undo { get; init; } = "Undo";

    /// <summary>The Accept button's accessible name, from the hunk's summary: "Accept Retry 429 and 5xx with backoff".</summary>
    public Func<string, string> AcceptHunk { get; init; } = summary => "Accept " + summary;

    /// <summary>The Reject button's accessible name, from the hunk's summary.</summary>
    public Func<string, string> RejectHunk { get; init; } = summary => "Reject " + summary;

    /// <summary>What a hunk without a summary is called, from its position: "change 2".</summary>
    public Func<int, string> Change { get; init; } = number => "change " + number;

    /// <summary>The footer's Accept all.</summary>
    public string AcceptAll { get; init; } = "Accept all";

    /// <summary>The footer's Reject all.</summary>
    public string RejectAll { get; init; } = "Reject all";

    /// <summary>The shortcut hint on Accept all on macOS.</summary>
    public string AcceptAllHintMac { get; init; } = "⌘↵";

    /// <summary>The shortcut hint on Accept all elsewhere.</summary>
    public string AcceptAllHint { get; init; } = "Ctrl ↵";

    /// <summary>The Stop button while the model reads or writes.</summary>
    public string Stop { get; init; } = "Stop";

    /// <summary>The Regenerate button once the review is done.</summary>
    public string Regenerate { get; init; } = "Regenerate";

    /// <summary>The Retry button of a failed suggestion.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>The Copy patched code button's accessible name.</summary>
    public string CopyCode { get; init; } = "Copy patched code";

    /// <summary>The Copy button's accessible name right after copying.</summary>
    public string CopiedCode { get; init; } = "Copied patched code";

    /// <summary>The Unified diff mode label.</summary>
    public string UnifiedView { get; init; } = "Unified";

    /// <summary>The Split diff mode label.</summary>
    public string SplitView { get; init; } = "Split";

    /// <summary>The hidden word before a pending removed line.</summary>
    public string Removed { get; init; } = "Removed:";

    /// <summary>The hidden word before a pending added line.</summary>
    public string Added { get; init; } = "Added:";

    /// <summary>The name of the tab's counts, from the lines added and removed: "4 lines added, 1 removed".</summary>
    public Func<int, int, string> Counts { get; init; } = (added, removed) =>
        (added == 1 ? "1 line added, " : added + " lines added, ") + removed + " removed";

    /// <summary>Said after a hunk is accepted, from its summary: "Accepted: Add retry limits.".</summary>
    public Func<string, string> AcceptedAnnouncement { get; init; } = summary => "Accepted: " + summary + ".";

    /// <summary>Said after a hunk is rejected, from its summary.</summary>
    public Func<string, string> RejectedAnnouncement { get; init; } = summary => "Rejected: " + summary + ".";

    /// <summary>Said after a hunk decision is undone.</summary>
    public Func<string, string> UndoneAnnouncement { get; init; } = summary => "Reopened: " + summary + ".";

    /// <summary>Added to the result when the built-in sample finishes.</summary>
    public string Simulated { get; init; } = "Simulated, nothing was written to disk.";
}
