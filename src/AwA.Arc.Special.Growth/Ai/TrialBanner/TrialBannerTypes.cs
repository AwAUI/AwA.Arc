using System;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>How a <see cref="TrialBanner"/> is drawn.</summary>
public enum TrialBannerVariant
{
    /// <summary>A slim row for the top of an app: the ring, two lines of copy and the actions.</summary>
    Banner,

    /// <summary>A sidebar card (up to 340 px wide) with the list of what the workspace loses.</summary>
    Card,

    /// <summary>A compact header pill that opens the card in a popover.</summary>
    Pill,
}

/// <summary>Lifecycle status of a workspace trial in <see cref="TrialBanner"/>.</summary>
public enum TrialStatus
{
    /// <summary>Days left before the warning starts: the accent ring and the days in the copy.</summary>
    Active,

    /// <summary>The last days (<see cref="TrialBanner.WarnAt"/>): the warning tone, and the copy names the end day.</summary>
    Warning,

    /// <summary>The trial has ended: a lock in place of the ring, and the copy says what the workspace lost.</summary>
    Expired,

    /// <summary>A payment method is on file: a check in a full ring and a Manage billing action.</summary>
    Upgraded,
}

/// <summary>What a <see cref="TrialBanner"/> becomes after it is dismissed or snoozed.</summary>
public enum TrialBannerCollapse
{
    /// <summary>It folds into the trial pill, which opens the banner again.</summary>
    Pill,

    /// <summary>It renders nothing.</summary>
    None,
}

/// <summary>The snooze choices of a <see cref="TrialBanner"/>.</summary>
public enum TrialSnoozeOption
{
    /// <summary>Until the start of tomorrow.</summary>
    Tomorrow,

    /// <summary>Until the start of the day three days from today (offered while more than three days are left).</summary>
    ThreeDays,

    /// <summary>Until the first day of the warning (offered while the warning has not started).</summary>
    UntilWarning,
}

/// <summary>
/// Feature highlighted as expiring at the end of the trial.
/// Backward-compatible with <c>new TrialFeature(label, detail)</c> while supporting optional <see cref="Id"/> and 24×24 <see cref="Icon"/>.
/// </summary>
public sealed record TrialFeature(
    string Label,
    string? Detail = null,
    string? Id = null,
    SvgDocument? Icon = null);

/// <summary>The arguments of <see cref="TrialBanner.OnSnoozed"/>: the chosen option and when the snooze ends.</summary>
public sealed record TrialSnoozedEventArgs(TrialSnoozeOption Option, DateTimeOffset Until);

/// <summary>Where the add-payment action is.</summary>
internal enum TrialBillingPhase
{
    Idle,
    Busy,
    Failed,
}

/// <summary>Which face the stage is currently showing.</summary>
internal enum TrialBannerFace
{
    None,
    Banner,
    Card,
    Pill,
}
