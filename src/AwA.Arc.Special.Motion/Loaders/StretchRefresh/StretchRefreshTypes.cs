using System;
using AwAUI.Localization;

namespace AwA.Arc.Special;

/// <summary>Where a <see cref="StretchRefresh"/> is in its pull and refresh cycle.</summary>
public enum StretchRefreshState
{
    /// <summary>At rest: the sheet covers the well.</summary>
    Idle,

    /// <summary>Being pulled, not yet far enough to refresh on release.</summary>
    Pulling,

    /// <summary>Pulled past <see cref="StretchRefresh.Threshold"/>: letting go starts a refresh.</summary>
    Armed,

    /// <summary>The refresh work is running; the line runs back and forth.</summary>
    Refreshing,

    /// <summary>The work finished; the result shows until the sheet has settled again.</summary>
    Done,

    /// <summary>The work failed; the error label shows until the sheet has settled again.</summary>
    Failed,
}

/// <summary>What started a refresh of a <see cref="StretchRefresh"/>.</summary>
public enum StretchRefreshTrigger
{
    /// <summary>A mouse, pen or touch pull released past the threshold.</summary>
    Pull,

    /// <summary>A wheel or trackpad pull at the top of the feed that went idle past the threshold.</summary>
    Wheel,

    /// <summary>The refresh button (pointer, Enter or Space).</summary>
    Button,

    /// <summary>A call to <see cref="StretchRefresh.RefreshAsync"/>.</summary>
    Code,
}

/// <summary>Data of a refresh start notification.</summary>
public sealed class StretchRefreshStartedEventArgs : EventArgs
{
    public StretchRefreshStartedEventArgs(StretchRefreshTrigger trigger)
    {
        Trigger = trigger;
    }

    /// <summary>What started the refresh.</summary>
    public StretchRefreshTrigger Trigger { get; }
}

/// <summary>Data of a refresh completion notification.</summary>
public sealed class StretchRefreshCompletedEventArgs : EventArgs
{
    public StretchRefreshCompletedEventArgs(StretchRefreshTrigger trigger, string resultText, Exception? error)
    {
        Trigger = trigger;
        ResultText = resultText;
        Error = error;
    }

    /// <summary>What started the refresh.</summary>
    public StretchRefreshTrigger Trigger { get; }

    /// <summary>The text the indicator shows and the status region announces: the handler's result, or the done or error label.</summary>
    public string ResultText { get; }

    /// <summary>The exception the refresh handler threw, or null when it succeeded.</summary>
    public Exception? Error { get; }

    /// <summary>True when the refresh handler threw.</summary>
    public bool IsFailed => Error is not null;
}

/// <summary>
/// Every word a <see cref="StretchRefresh"/> shows or announces, in English by default. Replace the instance (or set its
/// properties before the control is shown) to translate or reword.
/// </summary>
public sealed class StretchRefreshLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static StretchRefreshLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static StretchRefreshLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static StretchRefreshLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new StretchRefreshLabels();
        return new StretchRefreshLabels
        {
            PullHint = ArcLocalization.Text(localization, "arc.StretchRefresh.PullHint", d.PullHint),
            ReleaseHint = ArcLocalization.Text(localization, "arc.StretchRefresh.ReleaseHint", d.ReleaseHint),
            Refreshing = ArcLocalization.Text(localization, "arc.StretchRefresh.Refreshing", d.Refreshing),
            Done = ArcLocalization.Text(localization, "arc.StretchRefresh.Done", d.Done),
            Error = ArcLocalization.Text(localization, "arc.StretchRefresh.Error", d.Error),
            RefreshButton = ArcLocalization.Text(localization, "arc.StretchRefresh.RefreshButton", d.RefreshButton),
        };
    }

    /// <summary>The hint under the line while pulling: "Pull to refresh".</summary>
    public string PullHint { get; set; } = "Pull to refresh";

    /// <summary>The hint once the pull is past the threshold: "Release to refresh".</summary>
    public string ReleaseHint { get; set; } = "Release to refresh";

    /// <summary>Shown and announced while the refresh runs: "Refreshing".</summary>
    public string Refreshing { get; set; } = "Refreshing";

    /// <summary>The result when the refresh handler returns no text: "Up to date".</summary>
    public string Done { get; set; } = "Up to date";

    /// <summary>The result when the refresh handler throws: "Couldn’t refresh".</summary>
    public string Error { get; set; } = "Couldn’t refresh";

    /// <summary>The accessible name of the refresh button: "Refresh".</summary>
    public string RefreshButton { get; set; } = "Refresh";
}

/// <summary>The leading mark of a <see cref="StretchRefreshActivity"/> row.</summary>
public enum StretchRefreshActivityTone
{
    /// <summary>A neutral receipt glyph (a payment, an invoice).</summary>
    Neutral,

    /// <summary>A green circled check (a passing build, a finished job).</summary>
    Success,

    /// <summary>A red circled cross (a failed build, a rejected payment).</summary>
    Danger,

    /// <summary>A round avatar for <see cref="StretchRefreshActivity.Actor"/> (a generated OKLCH gradient).</summary>
    Person,
}

/// <summary>
/// One entry of an activity feed, shown by <see cref="StretchRefreshActivityRow"/> (the default row
/// <see cref="StretchRefresh"/> uses when it has no <see cref="StretchRefresh.ItemTemplate"/>): a sentence
/// "<b>Actor</b> action <b>Target</b>", an optional quote and 4:3 photo, a meta line ("Billing · 12 min ago") and an unread dot.
/// </summary>
public sealed record StretchRefreshActivity(
    string Id,
    string Actor,
    string Action,
    string? Target = null,
    string? Meta = null,
    string? Quote = null,
    StretchRefreshActivityTone Tone = StretchRefreshActivityTone.Person,
    bool IsUnread = false,
    int AvatarSeed = 0,
    int? PhotoSeed = null)
{
    public StretchRefreshActivity() : this("", "", "")
    {
    }

    /// <summary>The sentence as plain text ("Priya Okafor merged Fix duplicate invoice emails").</summary>
    public string Sentence => string.IsNullOrEmpty(Target)
        ? $"{Actor} {Action}".Trim()
        : $"{Actor} {Action} {Target}".Trim();
}
