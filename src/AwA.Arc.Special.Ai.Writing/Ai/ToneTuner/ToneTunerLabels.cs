using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="ToneTuner"/> shows or says, in English by default. Replace the whole object to localize or
/// reword; counts and announcements are format functions.
/// </summary>
public sealed class ToneTunerLabels
{
    /// <summary>The English defaults.</summary>
    public static ToneTunerLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ToneTunerLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ToneTunerLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ToneTunerLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new ToneTunerLabels
        {
            Voice = ArcLocalization.Text(localization, "arc.ToneTuner.Voice", d.Voice),
            Formality = ArcLocalization.Text(localization, "arc.ToneTuner.Formality", d.Formality),
            Detail = ArcLocalization.Text(localization, "arc.ToneTuner.Detail", d.Detail),
            FormalityLevels = new[]
            {
                ArcLocalization.Text(localization, "arc.ToneTuner.FormalityLevelCasual", "Casual"),
                ArcLocalization.Text(localization, "arc.ToneTuner.FormalityLevelBalanced", "Balanced"),
                ArcLocalization.Text(localization, "arc.ToneTuner.FormalityLevelFormal", "Formal"),
            },
            DetailLevels = new[]
            {
                ArcLocalization.Text(localization, "arc.ToneTuner.DetailLevelBrief", "Brief"),
                ArcLocalization.Text(localization, "arc.ToneTuner.DetailLevelStandard", "Standard"),
                ArcLocalization.Text(localization, "arc.ToneTuner.DetailLevelDetailed", "Detailed"),
            },
            VoiceName = voice => voice switch
            {
                ToneVoice.Friendly => ArcLocalization.Text(localization, "arc.ToneTuner.VoiceNameFriendly", "Friendly"),
                ToneVoice.Confident => ArcLocalization.Text(localization, "arc.ToneTuner.VoiceNameConfident", "Confident"),
                ToneVoice.Empathetic => ArcLocalization.Text(localization, "arc.ToneTuner.VoiceNameEmpathetic", "Empathetic"),
                _ => ArcLocalization.Text(localization, "arc.ToneTuner.VoiceNameNeutral", "Neutral"),
            },
            Changes = ArcLocalization.Text(localization, "arc.ToneTuner.Changes", d.Changes),
            Reset = ArcLocalization.Text(localization, "arc.ToneTuner.Reset", d.Reset),
            Copy = ArcLocalization.Text(localization, "arc.ToneTuner.Copy", d.Copy),
            Copied = ArcLocalization.Text(localization, "arc.ToneTuner.Copied", d.Copied),
            OriginalDraft = ArcLocalization.Text(localization, "arc.ToneTuner.OriginalDraft", d.OriginalDraft),
            Rewriting = model => string.IsNullOrWhiteSpace(model)
                ? ArcLocalization.Text(localization, "arc.ToneTuner.RewritingNoModel", "Rewriting")
                : ArcLocalization.Text(localization, "arc.ToneTuner.Rewriting", "Rewriting with {0}", model),
            Rewritten = ArcLocalization.Text(localization, "arc.ToneTuner.Rewritten", d.Rewritten),
            Failed = ArcLocalization.Text(localization, "arc.ToneTuner.Failed", d.Failed),
            Retry = ArcLocalization.Text(localization, "arc.ToneTuner.Retry", d.Retry),
            ChangedWords = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ToneTuner.ChangedWordsOne", "1 word changed")
                : ArcLocalization.Text(localization, "arc.ToneTuner.ChangedWords", "{0} words changed", count),
            Settings = (value, labels) =>
            {
                string f = value.F < labels.FormalityLevels.Count
                    ? labels.FormalityLevels[value.F]
                    : value.F.ToString(CultureInfo.InvariantCulture);
                string detail = value.D < labels.DetailLevels.Count
                    ? labels.DetailLevels[value.D]
                    : value.D.ToString(CultureInfo.InvariantCulture);
                string text = ArcLocalization.Text(localization, "arc.ToneTuner.SettingsPair", "{0} · {1}", f, detail);
                return value.Voice == ToneVoice.Neutral
                    ? text
                    : ArcLocalization.Text(localization, "arc.ToneTuner.SettingsWithVoice", "{0} · {1}", text, labels.VoiceName(value.Voice));
            },
            Landed = (settings, simulated) => simulated
                ? ArcLocalization.Text(localization, "arc.ToneTuner.LandedSimulated",
                    "Rewritten: {0}. Sample rewrite, nothing was sent.", settings)
                : ArcLocalization.Text(localization, "arc.ToneTuner.Landed", "Rewritten: {0}.", settings),
            BackToOriginal = ArcLocalization.Text(localization, "arc.ToneTuner.BackToOriginal", d.BackToOriginal),
            FailedAnnouncement = reason => string.IsNullOrWhiteSpace(reason)
                ? ArcLocalization.Text(localization, "arc.ToneTuner.FailedAnnouncementNoReason",
                    "Couldn't rewrite. Press Retry to try again.")
                : ArcLocalization.Text(localization, "arc.ToneTuner.FailedAnnouncement",
                    "Couldn't rewrite: {0} Press Retry to try again.", reason),
        };
    }

    /// <summary>The name of the voice chip group.</summary>
    public string Voice { get; init; } = "Voice";

    /// <summary>The formality slider's label.</summary>
    public string Formality { get; init; } = "Formality";

    /// <summary>The detail slider's label.</summary>
    public string Detail { get; init; } = "Detail";

    /// <summary>The three formality levels, spoken and shown instead of a number.</summary>
    public IReadOnlyList<string> FormalityLevels { get; init; } = ["Casual", "Balanced", "Formal"];

    /// <summary>The three detail levels, spoken and shown instead of a number.</summary>
    public IReadOnlyList<string> DetailLevels { get; init; } = ["Brief", "Standard", "Detailed"];

    /// <summary>The name of each voice (the default chips' text and the status settings).</summary>
    public Func<ToneVoice, string> VoiceName { get; init; } = static voice => voice switch
    {
        ToneVoice.Friendly => "Friendly",
        ToneVoice.Confident => "Confident",
        ToneVoice.Empathetic => "Empathetic",
        _ => "Neutral",
    };

    /// <summary>The Changes switch.</summary>
    public string Changes { get; init; } = "Changes";

    /// <summary>The Reset action button.</summary>
    public string Reset { get; init; } = "Reset";

    /// <summary>The Copy button.</summary>
    public string Copy { get; init; } = "Copy";

    /// <summary>The Copy button after it copied.</summary>
    public string Copied { get; init; } = "Copied";

    /// <summary>The status while the original draft shows.</summary>
    public string OriginalDraft { get; init; } = "Original draft";

    /// <summary>The status while a rewrite runs, from the model's name.</summary>
    public Func<string, string> Rewriting { get; init; } = static model =>
        string.IsNullOrWhiteSpace(model) ? "Rewriting" : "Rewriting with " + model;

    /// <summary>The status once a rewrite landed.</summary>
    public string Rewritten { get; init; } = "Rewritten";

    /// <summary>The status when a rewrite failed.</summary>
    public string Failed { get; init; } = "Couldn't rewrite";

    /// <summary>The Retry button next to a failed status.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>The header's count of words that differ from the original.</summary>
    public Func<int, string> ChangedWords { get; init; } = static count =>
        count == 1 ? "1 word changed" : count.ToString(CultureInfo.InvariantCulture) + " words changed";

    /// <summary>The settings after the status ("Formal · Detailed · Friendly"); the voice is left out while neutral.</summary>
    public Func<ToneSettings, ToneTunerLabels, string> Settings { get; init; } = static (value, labels) =>
    {
        string f = value.F < labels.FormalityLevels.Count
            ? labels.FormalityLevels[value.F]
            : value.F.ToString(CultureInfo.InvariantCulture);
        string d = value.D < labels.DetailLevels.Count
            ? labels.DetailLevels[value.D]
            : value.D.ToString(CultureInfo.InvariantCulture);
        string text = f + " · " + d;
        return value.Voice == ToneVoice.Neutral ? text : text + " · " + labels.VoiceName(value.Voice);
    };

    /// <summary>What the live region says when a rewrite lands: the settings, and whether it was simulated.</summary>
    public Func<string, bool, string> Landed { get; init; } = static (settings, simulated) =>
        simulated
            ? "Rewritten: " + settings + ". Sample rewrite, nothing was sent."
            : "Rewritten: " + settings + ".";

    /// <summary>What the live region says when the original draft comes back.</summary>
    public string BackToOriginal { get; init; } = "Showing the original draft.";

    /// <summary>What the live region says when a rewrite fails, from the error's message (may be empty).</summary>
    public Func<string, string> FailedAnnouncement { get; init; } = static reason =>
        string.IsNullOrWhiteSpace(reason)
            ? "Couldn't rewrite. Press Retry to try again."
            : "Couldn't rewrite: " + reason + " Press Retry to try again.";
}
